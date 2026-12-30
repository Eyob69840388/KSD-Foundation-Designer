using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Infrastructure.Local;
using Xunit;

namespace Ksd.P0.Tests
{
    /// <summary>
    /// R1-CI4 (option C, PM log 2026-12-29 19:10): isolated-copy extraction, cloud tests with a fake ETABS instance and the real local file
    /// store on a temporary folder. The fake instance behaves as R02 observed: a copy without its companion result files opens unlocked (D5b);
    /// rows come only for items selected for output on the copy.
    /// </summary>
    public sealed partial class CI4_IsolatedCopyTests : IDisposable
    {
        private static readonly bool[] Fixed = { true, true, true, true, true, true };
        private static readonly string[] Extensions = { ".EDB", ".$et", ".ebk", ".ico", ".K_0", ".LOG", ".msh", ".OUT", ".Y", ".Y$$", ".Y00", ".Y_", ".Y_1" };
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "ksd-ci4-" + Guid.NewGuid().ToString("N"));
        private readonly string _model;
        private readonly string _runs;
        private Dictionary<string, (string Sha, long Len, DateTime Time)> _originalState = new Dictionary<string, (string, long, DateTime)>();

        public CI4_IsolatedCopyTests()
        {
            Directory.CreateDirectory(Path.Combine(_dir, "model"));
            _runs = Path.Combine(_dir, "temp-KSD");
            _model = Path.Combine(_dir, "model", "B06-F01-EV04.EDB");
            int k = 0;
            foreach (var e in Extensions)
            {
                var f = Path.ChangeExtension(_model, e);
                File.WriteAllBytes(f, new byte[] { (byte)k, 1, 2, (byte)(k * 7) });
                File.SetLastWriteTimeUtc(f, e.StartsWith(".Y") ? new DateTime(2026, 12, 10, 17, 6, 19, DateTimeKind.Utc) : new DateTime(2026, 12, 8, 17, 24, 46, DateTimeKind.Utc));
                k++;
            }
            File.WriteAllText(Path.Combine(_dir, "model", "B06-F01-EV04-old.EDB"), "another model");   // not part of <name>.*
            File.WriteAllText(Path.Combine(_dir, "model", "Other.EDB"), "another model");
            _originalState = Snapshot();
        }

        public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

        private Dictionary<string, (string, long, DateTime)> Snapshot() =>
            Directory.GetFiles(Path.Combine(_dir, "model")).ToDictionary(f => f, f =>
            {
                var fp = new Sha256FileFingerprinter().Fingerprint(f).Value!;
                return (fp.Sha256, fp.Length, fp.LastWriteUtc);
            });

        private void AssertOriginalUntouched() => Assert.Equal(_originalState, Snapshot());

        private void AssertNoRunFolderLeft() =>
            Assert.True(!Directory.Exists(_runs) || Directory.GetDirectories(_runs).Length == 0, "a per-run folder was left behind");

        private LiveSelection Live(string units = "kN_m_C", double x = 10, double y = 20, double z = 0, string point = "1", bool locked = true) => new LiveSelection
        {
            ModelPath = _model, LiveProcessId = 4242, Locked = locked, PresentUnits = units, ReadUtc = DateTime.UtcNow,
            Points = { new LivePoint(point, x, y, z) },
            CaseStatus = { new CaseRunStatus("Dead", 4), new CaseRunStatus("Live", 4), new CaseRunStatus("Modal", 4) },
        };

        // ------------------------------------------------------------------ fakes
        internal sealed class FakeSession : IIsolatedEtabsSession
        {
            public string? FailAt; public string? ThrowAt; public bool? ForceLocked; public int Status = 4; public string Units = "kN_m_C";
            public bool NoRows; public double JX = 10, JY = 20, JZ = 0, J2X = 16, J2Y = 20, J2Z = 0, CopyFactor = 1; public Action? DuringReactions; public string? ReportedPath; public Func<string, string>? MapReported;
            public readonly List<string> Calls = new List<string>();
            public string? Opened; public bool Closed; public int CloseCalls; public TimeSpan CloseDelay = TimeSpan.Zero;
            public HashSet<string> Selected = new HashSet<string>();
            public int? ProcessId { get; set; } = 5151;

            private OperationResult<T> Step<T>(string name, Func<T> ok)
            {
                Calls.Add(name);
                if (ThrowAt == name) throw new InvalidOperationException("injected exception at " + name);
                if (FailAt == name) return OperationResult<T>.Failure("injected failure at " + name, "test", apiReturnCode: 1);
                return OperationResult<T>.Success(ok());
            }

            public OperationResult<bool> OpenCopy(string copyModelPath) => Step("open", () => { Opened = copyModelPath; return File.Exists(copyModelPath); });

            public OperationResult<SourceIdentity> Identify() => Step("identify", () =>
            {
                // R02 D5b: without its result files the copy opens unlocked
                bool complete = File.Exists(Path.ChangeExtension(Opened!, ".Y")) && File.Exists(Path.ChangeExtension(Opened!, ".Y_1"));
                return new SourceIdentity("ETABS", "22.7.0", 22.7, ReportedPath ?? MapReported?.Invoke(Opened!) ?? Opened, ForceLocked ?? complete, Units, DateTime.UtcNow);
            });

            public OperationResult<IReadOnlyList<CaseRunStatus>> ReadCaseStatus() => Step<IReadOnlyList<CaseRunStatus>>("status", () =>
                new[] { new CaseRunStatus("Dead", 4), new CaseRunStatus("Live", 4), new CaseRunStatus("Modal", Status), new CaseRunStatus("~LLRF", 4) });

            public OperationResult<IReadOnlyList<SourceSupport>> ReadSupports() => Step<IReadOnlyList<SourceSupport>>("supports", () =>
                new[] { new SourceSupport("1", JX * CopyFactor, JY * CopyFactor, JZ * CopyFactor, Fixed, false), new SourceSupport("2", J2X * CopyFactor, J2Y * CopyFactor, J2Z * CopyFactor, Fixed, false) });

            public OperationResult<IReadOnlyList<SourceCombination>> ReadCombinations() => Step<IReadOnlyList<SourceCombination>>("combos", () =>
                new[] { new SourceCombination("ULS1", SourceComboType.LinearAdditive, "0"), new SourceCombination("SLS1", SourceComboType.LinearAdditive, "0"), new SourceCombination("ENV1", SourceComboType.Envelope, "1") });

            // R1-T3j: case types and combination items (ENV1 = ULS1 + SLS1, nested). Tests change these to add nonlinear content.
            public Dictionary<string, string> CaseTypes = new Dictionary<string, string>
                { ["Dead"] = "LinearStatic", ["Live"] = "LinearStatic", ["Modal"] = "Modal", ["~LLRF"] = "Modal" };
            public Dictionary<string, SourceComboItem[]> ComboItems = new Dictionary<string, SourceComboItem[]>
            {
                ["ULS1"] = new[] { new SourceComboItem("Dead", false), new SourceComboItem("Live", false) },
                ["SLS1"] = new[] { new SourceComboItem("Dead", false), new SourceComboItem("Live", false) },
                ["ENV1"] = new[] { new SourceComboItem("ULS1", true), new SourceComboItem("SLS1", true) },
            };
            public List<string> ItemCalls = new List<string>(); public HashSet<string> FailItems = new HashSet<string>();
            public OperationResult<IReadOnlyList<SourceLoadCase>> ReadLoadCaseTypes() => Step<IReadOnlyList<SourceLoadCase>>("casetypes", () =>
                CaseTypes.Select(kv => new SourceLoadCase(kv.Key, kv.Value)).ToArray());
            public OperationResult<IReadOnlyList<SourceComboItem>> ReadCombinationItems(string combination)
            {
                ItemCalls.Add(combination);
                if (FailItems.Contains(combination)) return OperationResult<IReadOnlyList<SourceComboItem>>.Failure("injected GetCaseList failure", "test", apiReturnCode: 1);
                return OperationResult<IReadOnlyList<SourceComboItem>>.Success(ComboItems.TryGetValue(combination, out var it) ? it : new SourceComboItem[0]);
            }

            public OperationResult<bool> SelectForOutput(IReadOnlyCollection<string> cases, IReadOnlyCollection<string> combinations) => Step("select", () =>
            {
                foreach (var c in cases.Concat(combinations)) Selected.Add(c);
                return true;
            });

            public OperationResult<IReadOnlyList<SourceReactionRow>> ReadReactions(IReadOnlyList<string> supportNames) => Step<IReadOnlyList<SourceReactionRow>>("reactions", () =>
            {
                DuringReactions?.Invoke();
                var all = new List<SourceReactionRow>
                {
                    new SourceReactionRow("1", "SLS1", "", 0, -50, 0, 1500, 0, -150, 0),
                    new SourceReactionRow("1", "ULS1", "", 0, -75, 0, 2100, 0, -225, 0),
                    new SourceReactionRow("1", "ENV1", "Max", 0, 0, 0, 2100, 0, 270, 0),
                    new SourceReactionRow("1", "Dead", "", 0, -30, 0, 1000, 0, -90, 0),
                    new SourceReactionRow("2", "ULS1", "", 0, 0, 0, 2000, 0, 0, 0),
                };
                return NoRows ? new SourceReactionRow[0] : all.Where(r => Selected.Contains(r.LoadCase) && supportNames.Contains(r.SupportName)).ToArray();
            });

            public OperationResult<bool> CloseWithoutSaving()
            {
                CloseCalls++;
                if (CloseDelay > TimeSpan.Zero) Thread.Sleep(CloseDelay);
                var r = Step("close", () => true);
                if (r.IsSuccess) Closed = true;
                return r;
            }

            public int Releases;
            public void ReleaseWithoutExit() { Releases++; Calls.Add("release"); }   // AUD-R1-034: references only, no exit
        }

        internal sealed class FakeLauncher : IIsolatedEtabsLauncher
        {
            public FakeSession Session = new FakeSession();
            public bool FailStart; public int Starts; public TimeSpan StartDelay = TimeSpan.Zero; public bool ThrowStart;
            public string Description => "fake isolated ETABS instance";
            public OperationResult<IIsolatedEtabsSession> Start()
            {
                Starts++;
                if (StartDelay > TimeSpan.Zero) Thread.Sleep(StartDelay);
                if (ThrowStart) throw new System.Runtime.InteropServices.COMException("injected licence refusal");
                return FailStart ? OperationResult<IIsolatedEtabsSession>.Failure("injected failure at start", "test") : OperationResult<IIsolatedEtabsSession>.Success(Session);
            }
        }

        internal sealed class InjectingStore : IModelFileStore
        {
            private readonly IModelFileStore _inner; private int _lists;
            public string? FailAt; public int FailCopyAt = -1; public int CorruptCopyAt = -1; public int CorruptSameLengthAt = -1; private int _copies;
            public InjectingStore(IModelFileStore inner) { _inner = inner; }
            public OperationResult<IReadOnlyList<string>> ListModelFileSet(string modelPath) =>
                FailAt == (++_lists == 1 ? "list" : "listAfter") ? OperationResult<IReadOnlyList<string>>.Failure("injected list failure", "test") : _inner.ListModelFileSet(modelPath);
            public OperationResult<string> CreateRunFolder(string runId) => FailAt == "create" ? OperationResult<string>.Failure("injected create failure", "test") : _inner.CreateRunFolder(runId);
            public OperationResult<long> CopyInto(string sourceFile, string folder)
            {
                int k = _copies++;
                if (k == FailCopyAt) return OperationResult<long>.Failure("injected copy failure", "test");
                var r = _inner.CopyInto(sourceFile, folder);
                if (k == CorruptCopyAt) File.AppendAllText(Path.Combine(folder, Path.GetFileName(sourceFile)), "torn");   // C3: a copy that differs
                if (k == CorruptSameLengthAt)                                                                                 // AUD-R1-035: same length, one byte changed
                {
                    var c = Path.Combine(folder, Path.GetFileName(sourceFile));
                    var b = File.ReadAllBytes(c); b[b.Length / 2] ^= 0xFF; File.WriteAllBytes(c, b);
                }
                return r;
            }
            public OperationResult<bool> DeleteFolder(string folder) => FailAt == "delete" ? OperationResult<bool>.Failure("injected delete failure", "test") : _inner.DeleteFolder(folder);
        }

        private sealed class Memory : IMemoryProbe { public double? Gb = 3.2; public double? FreePhysicalGb() => Gb; }

        /// <summary>Records every forced end; counts the engineer's ETABS from a script (sequential mode).</summary>
        internal sealed class FakeProcesses : IEtabsProcesses
        {
            public Queue<int> Counts = new Queue<int>(); public int Last; public List<int> Ended = new List<int>(); public bool FailEnd;
            public int CountInUserSession() { if (Counts.Count > 0) Last = Counts.Dequeue(); return Last; }
            /// <summary>AUD-R1-034: the ETABS process IDs; by default the live 4242, plus the started instance's PID once it has started.</summary>
            public Func<IReadOnlyCollection<int>>? Ids; public int IdCalls; public FakeLauncher? Launcher;
            public IReadOnlyCollection<int> EtabsProcessIds()
            {
                IdCalls++;
                if (Ids != null) return Ids();
                var l = Launcher!;
                return l.Starts == 0 || l.Session.ProcessId == null ? new[] { 4242 } : new[] { 4242, l.Session.ProcessId.Value };
            }
            public OperationResult<bool> EndProcess(int processId)
            {
                Ended.Add(processId);
                return FailEnd ? OperationResult<bool>.Failure("injected end failure", "test") : OperationResult<bool>.Success(true);
            }
        }

        internal FakeProcesses _procs = new FakeProcesses();

        internal (IsolatedCopyResult R, FakeLauncher L) Run(LiveSelection live, Action<FakeLauncher>? setup = null, InjectingStore? store = null, double? memory = 3.2,
            IReadOnlyCollection<string>? cases = null, IsolatedCopyOptions? options = null)
        {
            var l = new FakeLauncher(); setup?.Invoke(l);
            _procs.Launcher = l;
            var x = new IsolatedCopyExtraction(store ?? new InjectingStore(new LocalModelFileStore(_runs)), new Sha256FileFingerprinter(), l, new Memory { Gb = memory }, _procs,
                () => "run-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            var o = options ?? new IsolatedCopyOptions();
            if (cases != null) o.Cases = cases;
            if (options == null) { o.StartTimeout = TimeSpan.FromSeconds(5); o.CloseTimeout = TimeSpan.FromSeconds(5); o.PollInterval = TimeSpan.FromMilliseconds(5); }
            return (x.Run(live, o), l);
        }

        private void AssertBlockedAndClean(IsolatedCopyResult r, FakeLauncher l, string reasonPart)
        {
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains(reasonPart, r.Reason);
            Assert.Null(r.Snapshot); Assert.Null(r.SnapshotJson);
            if (l.Starts > 0 && !l.FailStart) Assert.True(l.Session.CloseCalls >= 1, "the copy was not closed");
            AssertOriginalUntouched();
        }

        // ------------------------------------------------------------------ happy path
        [Fact]
        public void Happy_path_copies_the_complete_file_set_reads_the_copy_closes_unsaved_deletes_and_verifies_the_original()
        {
            var (r, l) = Run(Live());
            Assert.True(r.Verdict == Verdict.Pass, r.Reason);
            var s = l.Session;
            Assert.Equal(new[] { "open", "identify", "status", "supports", "combos", "casetypes", "select", "reactions", "identify", "close" }, s.Calls);   // R1-T3j: + casetypes
            Assert.True(s.Closed);
            // the copy, not the original, was opened, in its own per-run folder under the KSD temp root
            Assert.NotEqual(_model, s.Opened);
            Assert.StartsWith(_runs, s.Opened);
            Assert.Equal(Path.GetFileName(_model), Path.GetFileName(s.Opened));
            Assert.Equal(new[] { "ULS1", "SLS1", "ENV1" }.OrderBy(x => x), s.Selected.OrderBy(x => x));
            AssertNoRunFolderLeft();
            AssertOriginalUntouched();
            // the snapshot names the original model, carries only the selected point and the requested items, and the run evidence
            var snap = r.Snapshot!;
            Assert.Equal(_model, snap.Identity.ModelPath);
            Assert.Equal("1", Assert.Single(snap.Supports).Name);
            Assert.Equal(new[] { "ENV1", "SLS1", "ULS1" }, snap.Rows.Select(x => x.LoadCase).OrderBy(x => x).ToArray());
            Assert.DoesNotContain(snap.Rows, x => x.LoadCase == "Dead" || x.SupportName == "2");
            Assert.Equal(snap.FileBefore!.Sha256, snap.FileAfter!.Sha256);
            var run = r.Run;
            Assert.Equal(Extensions.Length, run.FileCount);                   // <name>.* only: not B06-F01-EV04-old.EDB or Other.EDB
            Assert.Equal(Extensions.Length * 4L, run.FolderBytes);
            Assert.True(run.CopyClosedWithoutSaving && run.TempFolderDeleted && run.OriginalUnchanged && !run.MemoryWarning);
            Assert.Equal(4242, run.LiveProcessId); Assert.Equal(5151, run.CopyProcessId);
            Assert.True(run.CopyMs >= 0 && run.OpenMs >= 0 && run.ExtractMs >= 0 && run.TotalMs >= run.CopyMs);
            Assert.Contains("\"isolatedCopy\": {\"runId\": ", r.SnapshotJson);
            Assert.Equal(ReactionSnapshotJson.Sha256(r.SnapshotJson!), r.SnapshotSha256);
            Assert.Contains(run.Describe(), x => x.StartsWith("Copy: 13 files, 52 bytes"));
            // frozen M2: run-id, mode and the original .EDB hash in the summary; the snapshot names the original and the method
            Assert.Equal(_originalState[_model].Item1, run.OriginalEdbSha256);
            Assert.Contains(run.Describe(), x => x.StartsWith("Mode: parallel (parallel (default)). Original model: " + _model + ", .EDB SHA-256 " + run.OriginalEdbSha256));
            Assert.Contains(snap.Identity.Notes, n => n.StartsWith("Read from a disposable copy (isolated-copy method"));
            Assert.Empty(_procs.Ended);
        }

        [Fact]
        public void Requested_load_cases_are_selected_and_read_on_the_copy_too()
        {
            var (r, l) = Run(Live(), cases: new[] { "Dead" });
            Assert.True(r.Verdict == Verdict.Pass, r.Reason);
            Assert.Contains("Dead", l.Session.Selected);
            Assert.Contains(r.Snapshot!.Rows, x => x.LoadCase == "Dead");
            var (r2, _) = Run(Live(), cases: new[] { "Snow" });
            Assert.Contains("Requested load cases not in the model: Snow", r2.Reason);
        }

        [Fact]
        public void A_snapshot_without_an_isolated_run_is_serialized_exactly_as_before()
        {
            var (r, _) = Run(Live());
            var snap = r.Snapshot!;
            snap.IsolatedRun = null;
            Assert.DoesNotContain("isolatedCopy", ReactionSnapshotJson.Serialize(snap));
        }

        // ------------------------------------------------------------------ gates
        [Fact]
        public void A_not_analysed_copy_is_blocked_and_cleaned_up()
        {
            var (r, l) = Run(Live(), x => x.Session.ForceLocked = false);
            AssertBlockedAndClean(r, l, "opened unlocked: not analysed");
            Assert.Contains(EvidenceText.SaveAndRerun, r.Reason);
            Assert.DoesNotContain("select", l.Session.Calls);
            AssertNoRunFolderLeft();
            var (r2, l2) = Run(Live(), x => x.Session.Status = 3);              // a case not finished
            AssertBlockedAndClean(r2, l2, "cases not finished: Modal (status 3)");
            AssertNoRunFolderLeft();
        }

        [Fact]
        public void A_missing_companion_file_makes_the_copy_open_unlocked_and_blocks()
        {
            File.Delete(Path.ChangeExtension(_model, ".Y_1"));
            _originalState = Snapshot();
            var (r, l) = Run(Live());
            AssertBlockedAndClean(r, l, "a companion result file may be missing");
            Assert.Equal(Extensions.Length - 1, r.Run.FileCount);
            AssertNoRunFolderLeft();
        }

        [Fact]
        public void A_model_without_result_files_warns_may_and_is_blocked_by_the_lock_check_on_the_copy()   // frozen C5, C6
        {
            foreach (var e in Extensions.Where(e => e.StartsWith(".Y"))) File.Delete(Path.ChangeExtension(_model, e));
            _originalState = Snapshot();
            var (r, l) = Run(Live());
            AssertBlockedAndClean(r, l, "The copy opened unlocked: not analysed");
            Assert.Contains(r.Run.Warnings, w => w.Contains("it may not be analysed"));
            Assert.Equal(1, l.Starts);
            AssertNoRunFolderLeft();
        }

        [Fact]
        public void An_edb_newer_than_its_results_gives_a_warning_and_the_lock_check_decides()
        {
            File.SetLastWriteTimeUtc(_model, new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc));
            _originalState = Snapshot();
            var (r, _) = Run(Live());
            Assert.True(r.Verdict == Verdict.Pass, r.Reason);
            Assert.Contains(r.Run.Warnings, w => w.StartsWith("The .EDB was saved after its newest result file") && w.Contains("may be out of date"));
        }

        [Theory]
        [InlineData(false, "The live model is not locked")]
        public void A_live_model_that_is_not_locked_is_blocked_before_any_copy(bool locked, string reason)
        {
            var (r, l) = Run(Live(locked: locked));
            AssertBlockedAndClean(r, l, reason);
            Assert.Equal(0, l.Starts);
            Assert.False(Directory.Exists(_runs));
        }

        [Fact]
        public void A_live_case_that_is_not_finished_or_a_plugin_read_error_blocks_before_any_copy()
        {
            var live = Live(); live.CaseStatus.Add(new CaseRunStatus("Wind", 1));
            var (r, l) = Run(live);
            AssertBlockedAndClean(r, l, "Live model: cases not finished: Wind (status 1)");
            Assert.Equal(0, l.Starts);
            var live2 = Live(); live2.Errors.Add("SelectObj.GetSelected rc=1");
            var (r2, l2) = Run(live2);
            AssertBlockedAndClean(r2, l2, "could not read the live session: SelectObj.GetSelected rc=1");
            Assert.Equal(0, l2.Starts);
        }

        [Fact]
        public void No_selected_point_or_an_unsaved_model_is_blocked()
        {
            var live = Live(); live.Points.Clear();
            Assert.Contains("select the support points", Run(live).R.Reason);
            var unsaved = Live(); unsaved.ModelPath = "";
            Assert.Contains("never saved", Run(unsaved).R.Reason);
            AssertOriginalUntouched();
        }

        // ------------------------------------------------------------------ consistency of the selection
        [Fact]
        public void A_selected_point_that_is_not_a_support_of_the_saved_model_is_blocked()
        {
            var (r, l) = Run(Live(point: "7"));
            // R1-T3i (O-6, PM log 2026-12-30 05:20 item 3): a free joint is a selection error; re-running the analysis does not help
            AssertBlockedAndClean(r, l, "Point 7 is not a support: select support joints only.");
            Assert.DoesNotContain("re-run the analysis", r.Reason);
            Assert.DoesNotContain("select", l.Session.Calls);
            AssertNoRunFolderLeft();
        }

        [Theory]
        [InlineData(10.0011, 20, 0, false)]   // moved 1.1 mm in X
        [InlineData(10, 19.998, 0, false)]    // moved 2 mm in Y
        [InlineData(10, 20, 0.5, false)]      // moved 500 mm in Z
        [InlineData(10.0009, 19.9991, 0.0009, true)]   // within 1 mm
        public void A_moved_point_is_blocked_and_a_point_within_1_mm_is_accepted(double x, double y, double z, bool pass)
        {
            var (r, l) = Run(Live(x: x, y: y, z: z));
            if (pass) { Assert.True(r.Verdict == Verdict.Pass, r.Reason); return; }
            AssertBlockedAndClean(r, l, "point 1 differs between the live session and the saved model by");
            AssertNoRunFolderLeft();
        }

        [Fact]
        public void Coordinates_are_compared_in_metres_whatever_the_present_units()
        {
            Assert.True(Run(Live(units: "kN_mm_C", x: 10000, y: 20000, z: 0)).R.Verdict == Verdict.Pass);
            Assert.True(Run(Live(units: "kip_ft_F", x: 10 / 0.3048, y: 20 / 0.3048)).R.Verdict == Verdict.Pass);
            Assert.Contains("ΔX -2 mm", Run(Live(units: "kN_mm_C", x: 10002, y: 20000)).R.Reason);   // copy minus live
            Assert.Contains("are not recognised", Run(Live(units: "Unverified_Stub")).R.Reason);
            Assert.Null(LiveSelectionFile.MetresPerLengthUnit("kN_m"));
            Assert.Equal(0.0254, LiveSelectionFile.MetresPerLengthUnit("lb_in_F"));
            Assert.Equal(0.01, LiveSelectionFile.MetresPerLengthUnit("kN_cm_C"));
        }

        // ------------------------------------------------------------------ memory
        [Fact]
        public void Low_memory_gives_a_warning_and_does_not_block()
        {
            var (r, _) = Run(Live(), memory: 1.1);
            Assert.True(r.Verdict == Verdict.Pass, r.Reason);
            Assert.True(r.Run.MemoryWarning);
            Assert.Contains(r.Run.Warnings, w => w.StartsWith("Free memory is 1.10 GB, below 2.5 GB") && w.Contains("sequential mode"));
            Assert.Contains(r.Run.Describe(), d => d.StartsWith("Warning: Free memory is 1.10 GB"));
            Assert.True(Run(Live(), memory: 2.49).R.Run.MemoryWarning);          // frozen M1: strictly below 2.5 GB
            Assert.False(Run(Live(), memory: 2.5).R.Run.MemoryWarning);
            Assert.False(Run(Live(), memory: null).R.Run.MemoryWarning);           // unknown: no warning, recorded as unknown
        }

        // ------------------------------------------------------------------ injected failures at every step
        public static IEnumerable<object[]> SessionSteps() =>
            new[] { "open", "identify", "status", "supports", "combos", "casetypes", "select", "reactions" }.SelectMany(s => new[] { new object[] { s, false }, new object[] { s, true } });

        [Theory]
        [MemberData(nameof(SessionSteps))]
        public void A_failure_at_any_step_on_the_copy_closes_it_unsaved_deletes_the_folder_and_leaves_the_original(string step, bool exception)
        {
            var (r, l) = Run(Live(), x => { if (exception) x.Session.ThrowAt = step; else x.Session.FailAt = step; });
            AssertBlockedAndClean(r, l, exception ? "injected exception at " + step : "injected failure at " + step);
            Assert.True(l.Session.Closed);
            Assert.Equal("close", l.Session.Calls.Last());
            Assert.True(r.Run.TempFolderDeleted);
            Assert.Equal(1, l.Session.CloseCalls);                                // I1: ApplicationExit(false) exactly once
            Assert.Empty(_procs.Ended);                                           // I6
            AssertNoRunFolderLeft();
        }

        [Theory]
        [InlineData("list")]
        [InlineData("create")]
        public void A_file_failure_before_the_copy_starts_nothing(string at)
        {
            var store = new InjectingStore(new LocalModelFileStore(_runs)) { FailAt = at };
            var (r, l) = Run(Live(), store: store);
            AssertBlockedAndClean(r, l, "injected " + at + " failure");
            Assert.Equal(0, l.Starts);
            AssertNoRunFolderLeft();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        [InlineData(12)]
        public void A_copy_failure_part_way_deletes_the_partial_folder_and_starts_nothing(int failAt)
        {
            var store = new InjectingStore(new LocalModelFileStore(_runs)) { FailCopyAt = failAt };
            var (r, l) = Run(Live(), store: store);
            AssertBlockedAndClean(r, l, "injected copy failure");
            Assert.Equal(0, l.Starts);
            Assert.True(r.Run.TempFolderDeleted);
            AssertNoRunFolderLeft();
        }

        [Fact]
        public void A_start_failure_deletes_the_folder()
        {
            var (r, l) = Run(Live(), x => x.FailStart = true);
            AssertBlockedAndClean(r, l, "injected failure at start");
            AssertNoRunFolderLeft();
        }

        [Fact]
        public void A_close_failure_blocks_even_after_a_good_read_and_says_how_to_close_it()
        {
            // frozen F12: ApplicationExit(false) failed -> KSD ends its OWN copy instance by PID, never the live one; nothing is imported
            var (r, l) = Run(Live(), x => x.Session.FailAt = "close");
            AssertBlockedAndClean(r, l, "did not close");
            Assert.Equal(new[] { 5151 }, _procs.Ended);
            Assert.True(r.Run.CopyForcedEnd);
            Assert.Contains("ended that process", r.Reason);
            // and when even that fails, the engineer is told how to close it
            _procs = new FakeProcesses { FailEnd = true };
            (r, l) = Run(Live(), x => x.Session.FailAt = "close");
            AssertBlockedAndClean(r, l, "did not close");
            Assert.Contains("answer No to saving", r.Reason);
            Assert.False(r.Run.CopyClosedWithoutSaving);
            Assert.Contains("(PID 5151)", r.Reason);
            Assert.DoesNotContain(4242, _procs.Ended);
        }

        [Fact]
        public void A_folder_that_cannot_be_deleted_is_reported_and_the_import_still_passes()
        {
            var store = new InjectingStore(new LocalModelFileStore(_runs)) { FailAt = "delete" };
            var (r, _) = Run(Live(), store: store);
            Assert.True(r.Verdict == Verdict.Pass, r.Reason);
            Assert.False(r.Run.TempFolderDeleted);
            Assert.NotNull(r.UndeletedFolder);
            Assert.Contains(r.Run.Warnings, w => w.Contains("could not be deleted") && w.Contains(r.UndeletedFolder!));
            Assert.Contains("Temporary folder deleted: NO", string.Join("\n", r.Run.Describe()));
            AssertOriginalUntouched();
        }

        [Fact]
        public void A_failed_check_of_the_original_after_the_run_is_blocked()
        {
            var store = new InjectingStore(new LocalModelFileStore(_runs)) { FailAt = "listAfter" };
            var (r, l) = Run(Live(), store: store);
            AssertBlockedAndClean(r, l, "SOURCE CHANGED: the model's files could not be listed after the run");
            Assert.True(r.SourceChanged);
            AssertNoRunFolderLeft();
        }

        [Fact]
        public void An_original_that_changes_during_the_run_raises_the_source_changed_alarm_and_no_snapshot()
        {
            var (r, l) = Run(Live(), x => x.Session.DuringReactions = () => File.SetLastWriteTimeUtc(_model, DateTime.UtcNow));
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.True(r.SourceChanged);
            Assert.StartsWith("SOURCE CHANGED: B06-F01-EV04.EDB changed during the run", r.Reason);
            Assert.Null(r.Snapshot);
            Assert.True(l.Session.Closed);
            AssertNoRunFolderLeft();
            var (r2, _) = Run(Live(), x => x.Session.DuringReactions = () => File.WriteAllText(Path.ChangeExtension(_model, ".new"), "x"));
            Assert.Contains("file set changed (added: B06-F01-EV04.NEW", r2.Reason, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void An_instance_that_reports_another_model_or_the_live_process_is_refused_before_any_read()
        {
            var (r, l) = Run(Live(), x => x.Session.ReportedPath = _model);       // the original, not the copy
            AssertBlockedAndClean(r, l, "not inside this run's folder");
            Assert.Equal(new[] { "open", "identify", "close" }, l.Session.Calls);
            var (r2, l2) = Run(Live(), x => x.Session.ProcessId = 4242);          // the live ETABS process
            // AUD-R1-034 (T3g): released without ApplicationExit, nothing opened (before T3g: "close", i.e. ApplicationExit(false) on the live PID)
            Assert.Equal(Verdict.Blocked, r2.Verdict);
            Assert.StartsWith(IsolatedCopyExtraction.UnidentifiedMessage, r2.Reason);
            Assert.Contains("it reports the live PID 4242", r2.Reason);
            Assert.Equal(new[] { "release" }, l2.Session.Calls);
            Assert.Equal(0, l2.Session.CloseCalls);
            Assert.Empty(_procs.Ended);
            AssertNoRunFolderLeft(); AssertOriginalUntouched();
        }

        // ------------------------------------------------------------------ guard: nothing reaches the live session
        [Fact]
        public void The_extraction_has_no_handle_on_the_live_session_only_data_read_by_the_plugin()
        {
            var publicParams = typeof(IsolatedCopyExtraction).GetConstructors().SelectMany(c => c.GetParameters())
                .Concat(typeof(IsolatedCopyExtraction).GetMethods().Where(m => m.DeclaringType == typeof(IsolatedCopyExtraction)).SelectMany(m => m.GetParameters()))
                .Select(p => p.ParameterType).ToArray();
            Assert.DoesNotContain(publicParams, t => typeof(IReactionReader).IsAssignableFrom(t) || typeof(ISourceReader).IsAssignableFrom(t) || typeof(IOutputSelectionPort).IsAssignableFrom(t));
            Assert.Contains(typeof(LiveSelection), publicParams);                 // the live session arrives as data only
            Assert.DoesNotContain(typeof(LiveSelection).GetProperties(), p => typeof(Delegate).IsAssignableFrom(p.PropertyType) || p.PropertyType.IsInterface);
            // the only session that can select for output is one the extraction itself started, after it opened the copy
            var (r, l) = Run(Live());
            Assert.True(r.Verdict == Verdict.Pass, r.Reason);
            Assert.True(l.Session.Calls.IndexOf("select") > l.Session.Calls.IndexOf("identify"));
            Assert.StartsWith(_runs, l.Session.Opened);
        }

        [Fact]
        public void The_live_selection_file_round_trips_and_rejects_malformed_input()
        {
            var live = Live(); live.Errors.Add("a\tb");
            var text = LiveSelectionFile.Write(live);
            var back = LiveSelectionFile.Parse(text);
            Assert.Equal(text, LiveSelectionFile.Write(back));
            Assert.Equal(_model, back.ModelPath); Assert.Equal(4242, back.LiveProcessId); Assert.True(back.Locked);
            Assert.Equal("1", Assert.Single(back.Points).Name); Assert.Equal(3, back.CaseStatus.Count);
            Assert.Throws<FormatException>(() => LiveSelectionFile.Parse("ksd.live-selection/2\n"));
            Assert.Throws<FormatException>(() => LiveSelectionFile.Parse(LiveSelectionFile.Schema + "\npoint\t1\t2\n"));
            Assert.Throws<FormatException>(() => LiveSelectionFile.Parse(LiveSelectionFile.Schema + "\nsetSomething\t1\n"));
            Assert.Throws<ArgumentException>(() => LiveSelectionFile.Write(new LiveSelection { ModelPath = "a\tb" }));
        }

        // ------------------------------------------------------------------ local file store
        [Fact]
        public void The_local_store_lists_name_dot_star_only_never_overwrites_and_deletes_only_its_own_run_folders()
        {
            var store = new LocalModelFileStore(_runs);
            var set = store.ListModelFileSet(_model).Value!;
            Assert.Equal(Extensions.Length, set.Count);
            Assert.DoesNotContain(set, f => f.EndsWith("-old.EDB") || f.EndsWith("Other.EDB"));
            var folder = store.CreateRunFolder("r1").Value!;
            Assert.False(store.CreateRunFolder("r1").IsSuccess);                 // never reuses a folder
            Assert.False(store.CreateRunFolder("..").IsSuccess);
            Assert.True(store.CopyInto(_model, folder).IsSuccess);
            Assert.False(store.CopyInto(_model, folder).IsSuccess);              // never overwrites
            Assert.False(store.DeleteFolder(Path.Combine(_dir, "model")).IsSuccess);   // outside the KSD temp root: refused
            Assert.True(store.DeleteFolder(folder).IsSuccess);
            Assert.False(Directory.Exists(folder));
            AssertOriginalUntouched();
        }

        private static class EvidenceText { public const string SaveAndRerun = IsolatedCopyExtraction.SaveAndRerun; }
    }

    /// <summary>R1-CI4: static audit of the only site that starts ETABS, opens a file, selects for output and exits: the separate instance on the copy.</summary>
    public sealed class IsolatedCopyAuditTests
    {
        private static string Code(string rel) => File.ReadAllText(Path.Combine(Repo.Root(), rel));
        private const string Site = "src/Ksd.Infrastructure.Etabs/EtabsIsolatedCopySession.cs";

        [Fact]
        public void The_copy_instance_is_never_saved_never_attached_and_opens_only_the_copy()
        {
            var code = ForbiddenEtabsApiAuditTests.StripComments(Code(Site));
            var exits = Regex.Matches(code, @"ApplicationExit\s*\(([^)]*)\)").Cast<Match>().Select(m => m.Groups[1].Value.Trim()).ToArray();
            Assert.NotEmpty(exits);
            Assert.All(exits, a => Assert.Equal("false", a));                     // FileSave = false, always
            Assert.DoesNotMatch(@"\b(GetObject|GetObjectProcess)\s*\(", code);    // never attaches to a running ETABS
            Assert.DoesNotMatch(@"\.\s*(Save|SaveAs|SetModelIsLocked|RunAnalysis|Unlock|DeleteResults|SetRunCaseFlag|SetPresentUnits|DeselectAllCasesAndCombosForOutput|NewBlank|InitializeNewModel)\s*\(", code);
            Assert.DoesNotMatch(@"DatabaseTables|SelectObj", code);
            var opens = Regex.Matches(code, @"OpenFile\s*\(([^)]*)\)").Cast<Match>().Select(m => m.Groups[1].Value.Trim()).ToArray();
            Assert.Equal(new[] { "copyModelPath" }, opens);
            // the setters sit only in SelectForOutput and always select (true); nothing is deselected
            int a = code.IndexOf("public OperationResult<bool> SelectForOutput(", StringComparison.Ordinal);
            int b = code.IndexOf("public OperationResult<IReadOnlyList<SourceReactionRow>> ReadReactions(", StringComparison.Ordinal);
            Assert.True(a > 0 && b > a);
            var setters = Regex.Matches(code, @"\.\s*Set(Case|Combo)SelectedForOutput\s*\(([^)]*)\)").Cast<Match>().ToArray();
            Assert.Equal(2, setters.Length);
            Assert.All(setters, m => { Assert.InRange(m.Index, a, b); Assert.EndsWith(", true", m.Groups[2].Value.Trim()); });
        }

        [Fact]
        public void The_copy_instance_uses_only_allowlisted_csi_members_each_tagged()
        {
            var code = ForbiddenEtabsApiAuditTests.StripComments(Code(Site));
            var allowed = new[]
            {
                "helper.CreateObjectProgID", "app.ApplicationStart", "app.ApplicationExit", "_app.SapModel",
                "_model.File.OpenFile", "_model.GetVersion", "_model.GetModelFilename", "_model.GetModelIsLocked", "_model.GetPresentUnits",
                "_model.Analyze.GetCaseStatus", "_model.PointObj.GetNameList", "_model.PointObj.GetRestraint", "_model.PointObj.GetCoordCartesian",
                "_model.PointObj.GetLocalAxes", "_model.RespCombo.GetNameList", "_model.RespCombo.GetTypeOAPI",
                "_model.RespCombo.GetCaseList", "_model.LoadCases.GetNameList", "_model.LoadCases.GetTypeOAPI",   // R1-T3j, read only
                "_model.Results.Setup.SetCaseSelectedForOutput", "_model.Results.Setup.SetComboSelectedForOutput", "_model.Results.JointReact",
            };
            var used = Regex.Matches(code, @"\b(helper|app|_app|_model)\s*\.\s*([A-Za-z_]\w*(?:\s*\.\s*[A-Za-z_]\w*)*)").Cast<Match>()
                .Select(m => m.Groups[1].Value + "." + Regex.Replace(m.Groups[2].Value, @"\s", "")).Distinct().ToArray();
            var outside = used.Except(allowed).ToArray();
            Assert.True(outside.Length == 0, "outside the allowlist: " + string.Join(", ", outside));
            var raw = Code(Site).Split('\n');
            var untagged = raw.Where(l => Regex.IsMatch(l, @"\b(helper|app|_app|_model)\s*\.\s*(CreateObjectProgID|ApplicationStart|ApplicationExit|SapModel|File|GetVersion|GetModelFilename|GetModelIsLocked|GetPresentUnits|Analyze|PointObj|RespCombo|Results|LoadCases)\b|new\s+Helper\s*\("))
                .Where(l => !l.Contains("[UNVERIFIED-API]")).ToArray();
            Assert.True(untagged.Length == 0, "untagged: " + string.Join(" | ", untagged.Select(l => l.Trim())));
        }

        [Fact]
        public void The_isolated_mode_of_the_tool_uses_the_copy_launcher_and_never_attaches()
        {
            var tool = ForbiddenEtabsApiAuditTests.StripComments(Code("tools/Ksd.Etabs.Extract/Program.cs"));
            int a = tool.IndexOf("private static int RunIsolatedCopy(", StringComparison.Ordinal);
            Assert.True(a > 0);
            var body = tool.Substring(a);
            Assert.Contains("new EtabsIsolatedCopyLauncher()", body);
            Assert.Contains("new LocalModelFileStore()", body);
            Assert.DoesNotContain("EtabsSourceReader", body);
            Assert.DoesNotContain("--etabs-pid\")", body.Replace("args.Contains(\"--etabs-pid\")", ""));   // refused, never used
            // the UI runs only the isolated mode, and never kills the tool (it must clean up)
            var ui = ForbiddenEtabsApiAuditTests.StripComments(Code("src/Ksd.App.Wpf/App.cs"));
            Assert.Contains("--isolated-copy --live", ui);
            Assert.DoesNotContain("--fixture", ui);
            Assert.DoesNotMatch(@"\.Kill\s*\(", ui);
        }
    }
}
