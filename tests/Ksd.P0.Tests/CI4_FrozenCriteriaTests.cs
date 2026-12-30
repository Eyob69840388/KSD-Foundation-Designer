using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Infrastructure.Local;
using Xunit;

namespace Ksd.P0.Tests
{
    /// <summary>
    /// R1-CI4 against the auditor's frozen criteria (audit/r1/13-CI4-Frozen-References.md at 7343bb6): G2 live guard, G3, C3 to C5, K1 to K8,
    /// F1 to F16 with invariants I1 to I6, M1/M2, and the two modes of the PM log 19:30 entry (AUD-R1-033).
    /// </summary>
    public sealed partial class CI4_IsolatedCopyTests
    {
        private const int LivePid = 4242, CopyPid = 5151;

        // ================================================================== G2.2: recording fake of the live API (allowlist, not denylist)
        /// <summary>The G1 allowlist as it maps onto <see cref="ILiveModelReads"/>.</summary>
        internal static readonly string[] LiveAllowlist = { "GetModelFilename", "GetModelIsLocked", "GetPresentUnits", "GetCaseStatus", "GetSelected", "GetCoordCartesian" };

        /// <summary>
        /// A recording proxy of the live session: EVERY member call is recorded; any member outside the allowlist fails the test at once.
        /// If a member is ever added to <see cref="ILiveModelReads"/> (for example a Set…SelectedForOutput or a JointReact) and called on the
        /// live path, this proxy throws and the guard tests fail.
        /// </summary>
        public class RecordingLive : DispatchProxy
        {
            public List<string> Calls = new List<string>();
            public List<string> Violations = new List<string>();
            public string Path = ""; public bool Locked = true; public string Units = "kN_m_C";
            public (string Name, double X, double Y, double Z)[] Points = { ("1", 0, 0, 0) };
            public int[] Types = { 1 };
            public string? FailMember; public bool Throw;

            protected override object? Invoke(MethodInfo? m, object?[]? a)
            {
                var name = m!.Name; Calls.Add(name);
                if (!LiveAllowlist.Contains(name)) { Violations.Add(name); throw new InvalidOperationException("G1 VIOLATION: live member " + name + " is not allowlisted"); }
                if (FailMember == name && Throw) throw new System.Runtime.InteropServices.COMException("injected live failure at " + name);
                bool fail = FailMember == name;
                switch (name)
                {
                    case "GetModelFilename": return Path;
                    case "GetModelIsLocked": return Locked;
                    case "GetPresentUnits": return Units;
                    case "GetCaseStatus":
                        a![0] = 2; a[1] = new[] { "Dead", "Live" }; a[2] = new[] { 4, 4 }; return fail ? 1 : 0;
                    case "GetSelected":
                        a![0] = Points.Length; a[1] = Points.Select((p, i) => i < Types.Length ? Types[i] : 1).ToArray(); a[2] = Points.Select(p => p.Name).ToArray(); return fail ? 1 : 0;
                    case "GetCoordCartesian":
                        var pt = Points.First(p => p.Name == (string)a![0]!); a[1] = pt.X; a[2] = pt.Y; a[3] = pt.Z; return fail ? 1 : 0;
                }
                throw new InvalidOperationException("unhandled " + name);
            }

            public static (ILiveModelReads Api, RecordingLive Rec) Create(string path)
            {
                var api = Create<ILiveModelReads, RecordingLive>();
                var rec = (RecordingLive)(object)api; rec.Path = path;
                return (api, rec);
            }
        }

        private void AssertOnlyAllowlisted(RecordingLive rec)
        {
            Assert.Empty(rec.Violations);
            Assert.All(rec.Calls, c => Assert.Contains(c, LiveAllowlist));
            Assert.NotEmpty(rec.Calls);
        }

        [Fact]
        public void G2_the_live_interface_exposes_exactly_the_allowlisted_reads_and_nothing_else()
        {
            var members = typeof(ILiveModelReads).GetMembers().Select(x => x.Name).OrderBy(x => x).ToArray();
            Assert.Equal(LiveAllowlist.OrderBy(x => x).ToArray(), members);
            Assert.DoesNotContain(members, x => x.StartsWith("Set") || x.Contains("React") || x.Contains("Select" + "edForOutput"));
            // the extraction never receives the live interface: it gets only the data the plug-in read (type separation, G2.1)
            foreach (var t in new[] { typeof(IsolatedCopyExtraction), typeof(IsolatedCopyOptions) })
                foreach (var mm in t.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
                {
                    var types = mm switch
                    {
                        MethodBase mb => mb.GetParameters().Select(p => p.ParameterType),
                        FieldInfo f => new[] { f.FieldType },
                        PropertyInfo p => new[] { p.PropertyType },
                        _ => Enumerable.Empty<Type>(),
                    };
                    Assert.DoesNotContain(typeof(ILiveModelReads), types);
                }
        }

        [Theory]
        [InlineData(null, false)]                    // happy path
        [InlineData("GetModelFilename", true)]
        [InlineData("GetModelIsLocked", true)]
        [InlineData("GetPresentUnits", true)]
        [InlineData("GetCaseStatus", false)]
        [InlineData("GetCaseStatus", true)]
        [InlineData("GetSelected", false)]
        [InlineData("GetSelected", true)]
        [InlineData("GetCoordCartesian", false)]
        [InlineData("GetCoordCartesian", true)]
        public void G2_guard_the_live_session_receives_only_allowlisted_calls_on_the_happy_path_and_every_failure_path(string? failAt, bool throws)
        {
            foreach (var mode in new[] { ExtractionMode.Parallel, ExtractionMode.Sequential })
            {
                var (api, rec) = RecordingLive.Create(_model);
                rec.Points = new[] { ("1", 10.0, 20.0, 0.0) };
                rec.FailMember = failAt; rec.Throw = throws;
                var live = LiveSessionReader.Read(api, LivePid, DateTime.UtcNow);
                AssertOnlyAllowlisted(rec);
                Assert.Equal(failAt == null ? 0 : 1, live.Errors.Count);
                _procs = new FakeProcesses();
                var (r, l) = Run(live, options: Fast(new IsolatedCopyOptions { Mode = mode }));
                Assert.Equal(failAt == null ? Verdict.Pass : Verdict.Blocked, r.Verdict);
                if (failAt != null) { Assert.Contains("could not read the live session", r.Reason); Assert.Equal(0, l.Starts); }
                // the run itself makes no further live call (it has no handle) and ends nothing
                AssertOnlyAllowlisted(rec);
                Assert.Empty(_procs.Ended);
            }
        }

        [Fact]
        public void G2_guard_a_non_point_selection_is_ignored_and_only_points_are_read()
        {
            var (api, rec) = RecordingLive.Create(_model);
            rec.Points = new[] { ("1", 10.0, 20.0, 0.0), ("F12", 0.0, 0.0, 0.0) };
            rec.Types = new[] { 1, 2 };   // 2 = frame
            var live = LiveSessionReader.Read(api, LivePid, DateTime.UtcNow);
            Assert.Equal(new[] { "1" }, live.Points.Select(p => p.Name));
            Assert.Equal(1, rec.Calls.Count(c => c == "GetCoordCartesian"));
            AssertOnlyAllowlisted(rec);
        }

        // ================================================================== G3
        [Theory]
        [InlineData("outside")]
        [InlineData("original")]
        [InlineData("sibling")]
        [InlineData("empty")]
        public void G3_a_copy_whose_path_is_not_inside_this_run_folder_is_blocked_before_any_set_or_results_call(string where)
        {
            var (r, l) = Run(Live(), x => x.Session.ReportedPath = where switch
            {
                "outside" => Path.Combine(Path.GetTempPath(), "elsewhere", "B06-F01-EV04.EDB"),
                "original" => _model,
                "sibling" => Path.Combine(_runs, "run-other", "B06-F01-EV04.EDB"),
                _ => "",
            });
            AssertBlockedAndClean(r, l, "is not inside this run's folder");
            Assert.Equal(new[] { "open", "identify", "close" }, l.Session.Calls);   // 0 Set, 0 Results calls
            Assert.Empty(l.Session.Selected);
        }

        [Fact]
        public void G3_I6_the_live_process_is_never_ended_even_when_the_copy_reports_the_live_pid()
        {
            var (r, l) = Run(Live(), x => { x.Session.ProcessId = LivePid; x.Session.FailAt = "close"; });
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Empty(_procs.Ended);
        }

        // ================================================================== C3, C4
        [Fact]
        public void C3_a_copy_that_differs_from_its_original_is_blocked_before_any_instance_starts()
        {
            var store = new InjectingStore(new LocalModelFileStore(_runs)) { CorruptCopyAt = 7 };
            var (r, l) = Run(Live(), store: store);
            AssertBlockedAndClean(r, l, "differs from the original (partial copy)");
            Assert.Equal(0, l.Starts);
            AssertNoRunFolderLeft();
        }

        [Fact]
        public void C4_the_store_never_deletes_the_KSD_root_itself_or_anything_but_a_direct_run_folder()
        {
            var store = new LocalModelFileStore(_runs);
            var run = store.CreateRunFolder("run-c4").Value!;
            var nested = Directory.CreateDirectory(Path.Combine(run, "inner")).FullName;
            File.WriteAllText(Path.Combine(_runs, "keep.txt"), "x");
            Assert.False(store.DeleteFolder(_runs).IsSuccess);
            Assert.False(store.DeleteFolder(_runs + Path.DirectorySeparatorChar).IsSuccess);
            Assert.False(store.DeleteFolder(nested).IsSuccess);
            Assert.False(store.DeleteFolder(Path.Combine(_runs, "..")).IsSuccess);
            Assert.False(store.DeleteFolder(_dir).IsSuccess);
            Assert.True(Directory.Exists(nested));
            Assert.True(File.Exists(Path.Combine(_runs, "keep.txt")));
            Assert.True(store.DeleteFolder(run).IsSuccess);
            Assert.True(Directory.Exists(_runs));
            // a new run id each run; an existing folder is never reused or emptied
            Directory.CreateDirectory(Path.Combine(_runs, "run-x"));
            File.WriteAllText(Path.Combine(_runs, "run-x", "f"), "keep");
            Assert.False(store.CreateRunFolder("run-x").IsSuccess);
            Assert.True(File.Exists(Path.Combine(_runs, "run-x", "f")));
            var ids = Enumerable.Range(0, 3).Select(_ => Run(Live()).R.Run.RunId).ToArray();
            Assert.Equal(3, ids.Distinct().Count());
        }

        // ================================================================== K1 to K8 (frozen: support "1" at (0, 0, 0))
        private LiveSelection K(params (string Name, double X, double Y, double Z)[] pts)
        {
            var l = Live(x: 0, y: 0, z: 0);
            l.Points.Clear();
            foreach (var p in pts) l.Points.Add(new LivePoint(p.Name, p.X, p.Y, p.Z));
            return l;
        }

        private (IsolatedCopyResult R, FakeLauncher L) RunK(LiveSelection live, Action<FakeSession>? s = null) =>
            Run(live, x => { x.Session.JX = 0; x.Session.JY = 0; x.Session.JZ = 0; s?.Invoke(x.Session); });

        [Fact] public void K1_same_point_proceeds() => Assert.Equal(Verdict.Pass, RunK(K(("1", 0, 0, 0))).R.Verdict);
        [Fact] public void K2_point_0_001_m_off_proceeds() => Assert.Equal(Verdict.Pass, RunK(K(("1", 0.001, 0, 0))).R.Verdict);

        [Fact]
        public void K3_point_0_0011_m_off_is_blocked_naming_point_1_and_the_difference()
        {
            var (r, l) = RunK(K(("1", 0.0011, 0, 0)));
            AssertBlockedAndClean(r, l, "point 1 differs");
            Assert.Contains("ΔX -1.1 mm", r.Reason);
            Assert.Empty(l.Session.Selected);
        }

        [Fact]
        public void K4_z_off_by_0_5_m_is_blocked()
        {
            var (r, l) = RunK(K(("1", 0, 0, 0.5)));
            AssertBlockedAndClean(r, l, "ΔZ -500 mm");
        }

        [Fact]
        public void K5_point_7_not_in_the_copy_is_blocked_naming_7()
        {
            var (r, l) = RunK(K(("7", 0, 0, 0)));
            AssertBlockedAndClean(r, l, "Point 7 is not a support: select support joints only.");   // R1-T3i (O-6): wording; still names 7
        }

        [Fact]
        public void K6_nothing_selected_is_blocked_select_the_support_points()
        {
            var (r, l) = RunK(K());
            AssertBlockedAndClean(r, l, "select the support points");
            Assert.Equal(0, l.Starts);
        }

        [Fact]
        public void K7_two_points_with_2_moved_10_mm_is_blocked_with_no_partial_import()
        {
            var (r, l) = RunK(K(("1", 0, 0, 0), ("2", 16.010, 20, 0)));
            AssertBlockedAndClean(r, l, "point 2 differs");
            Assert.DoesNotContain("point 1", r.Reason);
            Assert.Empty(l.Session.Selected);
            Assert.DoesNotContain("reactions", l.Session.Calls);
        }

        [Fact]
        public void K8_kN_m_C_live_against_N_mm_C_copy_proceeds_and_units_are_read_before_and_after_unchanged()
        {
            var (r, l) = RunK(K(("1", 0, 0, 0), ("2", 16, 20, 0)), s => { s.Units = "N_mm_C"; s.CopyFactor = 1000; });
            Assert.True(r.Verdict == Verdict.Pass, r.Reason);
            Assert.Equal(2, l.Session.Calls.Count(c => c == "identify"));   // units read before and after the read
            Assert.Equal("N_mm_C", r.Snapshot!.Identity.PresentUnits);
        }

        // ================================================================== F1 to F16 with I1 to I6, both modes
        public static IEnumerable<object[]> FailurePaths()
        {
            var f = new[] { "F1", "F2", "F3", "F3t", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F10z", "F11", "F12", "F12t", "F13", "F14", "F15", "F16" };
            foreach (var x in f) { yield return new object[] { x, ExtractionMode.Parallel }; yield return new object[] { x, ExtractionMode.Sequential }; }
        }

        private static IsolatedCopyOptions Fast(IsolatedCopyOptions o)
        {
            o.StartTimeout = TimeSpan.FromSeconds(5); o.CloseTimeout = TimeSpan.FromSeconds(5); o.PollInterval = TimeSpan.FromMilliseconds(5);
            o.SequentialWaitTimeout = TimeSpan.FromSeconds(5);
            return o;
        }

        [Theory]
        [MemberData(nameof(FailurePaths))]
        public void F_every_failure_path_keeps_the_invariants_I1_to_I6(string f, ExtractionMode mode)
        {
            var store = new InjectingStore(new LocalModelFileStore(_runs));
            var cts = new CancellationTokenSource();
            var o = Fast(new IsolatedCopyOptions { Mode = mode, Cancel = cts.Token });
            if (mode == ExtractionMode.Sequential) _procs.Counts = new Queue<int>(new[] { 1, 1, 0 });
            var live = Live();
            Action<FakeLauncher> s = x => { };
            switch (f)
            {
                case "F1": store.FailCopyAt = 4; break;
                case "F2": store.FailAt = "create"; break;
                case "F3": s = x => x.FailStart = true; break;
                case "F3t": s = x => x.StartDelay = TimeSpan.FromMilliseconds(600); o.StartTimeout = TimeSpan.FromMilliseconds(100); break;
                case "F4": s = x => x.Session.FailAt = "open"; break;
                case "F5": s = x => x.Session.ReportedPath = _model; break;
                case "F6": s = x => x.Session.ForceLocked = false; break;
                case "F7": s = x => x.Session.Status = 3; break;
                case "F8": live = Live(x: 10.01); break;
                case "F9": s = x => x.Session.FailAt = "select"; break;
                case "F10": s = x => x.Session.FailAt = "reactions"; break;
                case "F10z": s = x => x.Session.NoRows = true; break;   // JointReact rc 0 with 0 rows
                case "F11": o.WriteSnapshot = _ => OperationResult<bool>.Failure("injected write failure", "test"); break;
                case "F12": s = x => x.Session.FailAt = "close"; break;
                case "F12t": s = x => x.Session.CloseDelay = TimeSpan.FromMilliseconds(600); o.CloseTimeout = TimeSpan.FromMilliseconds(100); break;
                case "F13": store.FailAt = "delete"; break;
                case "F14": s = x => x.Session.DuringReactions = () => File.AppendAllText(Path.ChangeExtension(_model, ".LOG"), "x"); break;
                case "F15": s = x => x.Session.DuringReactions = () => cts.Cancel(); break;
                case "F16": s = x => x.Session.ThrowAt = "supports"; break;
            }
            var (r, l) = Run(live, s, store, options: o);

            bool pass = f == "F13";   // F13: the import is complete; the folder's full path is reported (I2)
            Assert.Equal(pass ? Verdict.Pass : Verdict.Blocked, r.Verdict);
            if (!pass) { Assert.False(string.IsNullOrWhiteSpace(r.Reason)); Assert.Null(r.Snapshot); Assert.Null(r.SnapshotJson); }   // I4
            // I1: started -> exactly one ApplicationExit(false), or the own PID ended under F12; never started -> nothing closed
            bool started = l.Starts > 0 && !l.FailStart && f != "F3t";
            if (started) Assert.Equal(1, l.Session.CloseCalls);
            else if (f != "F3t") Assert.Equal(0, l.Session.CloseCalls);
            if (f == "F12" || f == "F12t") { Assert.Equal(new[] { CopyPid }, _procs.Ended); Assert.True(r.Run.CopyForcedEnd); }
            else Assert.Empty(_procs.Ended);
            Assert.DoesNotContain(LivePid, _procs.Ended);                                                        // I6
            // I2: the folder is deleted, or its full path is reported
            if (f == "F13") { Assert.NotNull(r.UndeletedFolder); Assert.Contains(r.Run.Warnings, w => w.Contains(r.UndeletedFolder!)); }
            else AssertNoRunFolderLeft();
            // I3: originals re-hashed also on failure
            if (f == "F14") { Assert.True(r.SourceChanged); Assert.StartsWith("SOURCE CHANGED", r.Reason); }
            else { Assert.False(r.SourceChanged); AssertOriginalUntouched(); }
            if (f == "F10z") Assert.Contains("no reaction rows", r.Reason);
            if (f is "F3" or "F3t") Assert.Equal(mode == ExtractionMode.Parallel, r.SecondInstanceFailed);
            // AUD-R1-034 (T3g): a late start was never identified as KSD's own instance: its references are released, it is never exited
            if (f == "F3t") { Thread.Sleep(1500); Assert.Equal(0, l.Session.CloseCalls); Assert.Equal(1, l.Session.Releases); Assert.DoesNotContain("open", l.Session.Calls); }
            if (f == "F15") Assert.Contains("Cancelled by the engineer", r.Reason);
            if (f == "F11") Assert.Contains("could not be written", r.Reason);
            Assert.Equal(mode, r.Run.Mode);
        }

        [Fact]
        public void F3_a_licence_refusal_thrown_by_the_start_is_blocked_and_offers_the_sequential_mode()
        {
            var (r, l) = Run(Live(), x => x.ThrowStart = true);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("injected licence refusal", r.Reason);
            Assert.Equal(0, l.Session.CloseCalls);    // never started: nothing to close (I1)
            AssertOriginalUntouched();
            Assert.Contains("sequential mode", r.Reason);
            Assert.True(r.SecondInstanceFailed);
            AssertNoRunFolderLeft();
        }

        // ================================================================== 19:30 sequential mode
        [Fact]
        public void Sequential_mode_waits_for_the_engineer_to_close_etabs_never_closes_it_and_then_reads_the_copy()
        {
            _procs.Counts = new Queue<int>(new[] { 2, 1, 1, 0 });
            var (r, l) = Run(Live(), options: Fast(new IsolatedCopyOptions { Mode = ExtractionMode.Sequential, ModeChoice = "sequential: chosen by the engineer" }));
            Assert.True(r.Verdict == Verdict.Pass, r.Reason);
            Assert.Empty(_procs.Ended);
            Assert.Equal(0, _procs.Counts.Count);
            Assert.Contains(r.Log, x => x.StartsWith("Sequential mode: no ETABS of yours is open"));
            Assert.Contains(r.Run.Describe(), x => x.StartsWith("Mode: sequential (sequential: chosen by the engineer)."));
            Assert.Contains("\"mode\": \"Sequential\"", r.SnapshotJson);
            Assert.Equal(1, l.Session.CloseCalls);
        }

        [Fact]
        public void Sequential_mode_times_out_blocked_when_etabs_stays_open_with_nothing_copied_or_started()
        {
            _procs.Counts = new Queue<int>(new[] { 1 });
            var o = Fast(new IsolatedCopyOptions { Mode = ExtractionMode.Sequential });
            o.SequentialWaitTimeout = TimeSpan.FromMilliseconds(100);
            var (r, l) = Run(Live(), options: o);
            AssertBlockedAndClean(r, l, "KSD never closes it");
            Assert.Equal(0, l.Starts);
            Assert.Empty(_procs.Ended);
            Assert.False(Directory.Exists(_runs) && Directory.GetDirectories(_runs).Length > 0);
        }

        [Fact]
        public void Sequential_mode_can_be_cancelled_while_waiting()
        {
            _procs.Counts = new Queue<int>(new[] { 1 });
            var cts = new CancellationTokenSource(150);
            var o = Fast(new IsolatedCopyOptions { Mode = ExtractionMode.Sequential, Cancel = cts.Token });
            o.SequentialWaitTimeout = TimeSpan.FromSeconds(30);
            var (r, l) = Run(Live(), options: o);
            AssertBlockedAndClean(r, l, "Cancelled by the engineer");
            Assert.Equal(0, l.Starts);
        }

        [Fact]
        public void Parallel_mode_does_not_wait_for_the_engineer_and_records_the_default_choice()
        {
            _procs.Counts = new Queue<int>(new[] { 1 });   // the engineer's ETABS stays open
            var (r, _) = Run(Live());
            Assert.True(r.Verdict == Verdict.Pass, r.Reason);
            Assert.Equal(1, _procs.Counts.Count);           // never asked
            Assert.Contains(r.Run.Describe(), x => x.StartsWith("Mode: parallel (parallel (default))."));
        }
    }
}

namespace Ksd.P0.Tests
{
    /// <summary>R1-CI4, frozen G2.4: static scan of src, tools and project files.</summary>
    public sealed class CI4_StaticScanTests
    {
        [Fact]
        public void G2_4_only_the_plugin_wrapper_implements_the_live_interface_and_nothing_attaches_to_a_running_etabs()
        {
            var root = Repo.Root();
            var files = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(Path.Combine(root, "tools"), "*.cs", SearchOption.AllDirectories))
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
                .ToArray();
            var implementers = files.Where(f => System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(f), @":\s*ILiveModelReads\b")).Select(Path.GetFileName).ToArray();
            Assert.Equal(new[] { "cPlugin.cs" }, implementers);
            // the live model object (cSapModel) appears only in the plug-in; the copy session reaches its own instance by ApplicationStart
            var sapUsers = files.Where(f => File.ReadAllText(f).Contains("cSapModel")).Select(Path.GetFileName).OrderBy(x => x).ToArray();
            Assert.DoesNotContain("IsolatedCopyExtraction.cs", sapUsers);
            foreach (var f in files.Where(f => Path.GetFileName(f) == "EtabsIsolatedCopySession.cs"))
            {
                var code = ForbiddenEtabsApiAuditTests.StripComments(File.ReadAllText(f));
                Assert.DoesNotMatch(@"GetObject\s*\(|GetObjectProcess|AttachToInstance", code);
                Assert.DoesNotMatch(@"GetProcessesByName|\.Kill\s*\(", code);   // never by name; the own-PID end is in the local process port
            }
            // the forced end lives in one place and ends one PID only
            var killers = files.Where(f => System.Text.RegularExpressions.Regex.IsMatch(ForbiddenEtabsApiAuditTests.StripComments(File.ReadAllText(f)), @"\.Kill\s*\(")).Select(Path.GetFileName).ToArray();
            Assert.Equal(new[] { "IsolatedCopyFiles.cs" }, killers);
            var local = File.ReadAllText(files.Single(f => Path.GetFileName(f) == "IsolatedCopyFiles.cs"));
            Assert.Contains("Process.GetProcessById(processId)", local);
            // no production project (src, the Extract tool, the plug-in) references the research or probe tooling
            foreach (var proj in Directory.GetFiles(Path.Combine(root, "src"), "*.csproj", SearchOption.AllDirectories)
                         .Concat(new[] { "tools/Ksd.Etabs.Extract/Ksd.Etabs.Extract.csproj", "tools/Ksd.Etabs.Plugin/Ksd.Etabs.Plugin.csproj" }.Select(x => Path.Combine(root, x))))
                Assert.DoesNotMatch(@"(?i)research|ev-04c-r02|probe", File.ReadAllText(proj));
        }
    }
}
