using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Infrastructure.Fake;
using Ksd.Infrastructure.Local;
using Xunit;

namespace Ksd.P0.Tests
{
    /// <summary>
    /// EV-04C-I02 Task 1: controlled output-selection transaction (STUB-BASED; the live ETABS evidence is the Windows row 8 rerun).
    /// The fake simulates the hypothesised ETABS behaviour: only items selected for output return rows; nothing selected → rc 1.
    /// </summary>
    public sealed class EV04C_I02_OutputSelectionTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "ksd-i02-" + Guid.NewGuid().ToString("N"));
        private readonly string _fixture;
        private static readonly bool[] Fixed = { true, true, true, true, true, true };

        public EV04C_I02_OutputSelectionTests()
        {
            Directory.CreateDirectory(_dir);
            _fixture = Path.Combine(_dir, "B06-F01-EV04.EDB");
            File.WriteAllBytes(_fixture, new byte[] { 1, 2, 3, 4 });
        }

        public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

        private string Sha => new Sha256FileFingerprinter().Fingerprint(_fixture).Value!.Sha256;

        private OutputSelectionAuthorization Auth(string? path = null, string? sha = null) =>
            OutputSelectionAuthorization.Create("1", path ?? _fixture, sha ?? Sha, out _)!;

        /// <summary>Original selection: Dead case on, ENV1 combo on, SLS1/ULS1 off (nothing required selected → baseline rc 1 for ULS1).</summary>
        private FakeSourceReader Reader(FakeOutputPort? port = null)
        {
            var r = new FakeSourceReader().Then(new SourceIdentity("ETABS", "22.7.0", 22.7, _fixture, true, "kN_m_C", DateTime.UtcNow));
            r.Supports.Add(new SourceSupport("1", 0, 0, 0, Fixed, false));
            r.Combinations.Add(new SourceCombination("ENV1", SourceComboType.Envelope, "1"));
            r.Combinations.Add(new SourceCombination("SLS1", SourceComboType.LinearAdditive, "0"));
            r.Combinations.Add(new SourceCombination("ULS1", SourceComboType.LinearAdditive, "0"));
            r.Rows.Add(new SourceReactionRow("1", "SLS1", "", 0, -50, 0, 1500, 0, 180, 0));
            r.Rows.Add(new SourceReactionRow("1", "ULS1", "", 0, -75, 0, 2100, 0, 270, 0));
            r.Rows.Add(new SourceReactionRow("1", "ENV1", "Max", 0, 0, 0, 2100, 0, 270, 0));
            r.Output = port ?? Port();
            return r;
        }

        private static FakeOutputPort Port(bool deadOn = false, bool envOn = false)
        {
            var p = new FakeOutputPort();
            p.Cases["Dead"] = deadOn; p.Cases["Live"] = false;
            p.Combos["ENV1"] = envOn; p.Combos["SLS1"] = false; p.Combos["ULS1"] = false;
            return p;
        }

        private ReactionExtractionResult Run(FakeSourceReader r, ControlledOutputRequest? req, out ReactionExtraction ex)
        {
            ex = new ReactionExtraction(r, new Sha256FileFingerprinter(), new FakeProcessObserver().Then(77), new FileIdentityResolver(), "stub");
            return ex.Run(_fixture, null, req);
        }

        private ControlledOutputRequest Req(params string[] combos) => new ControlledOutputRequest(Auth(), null, combos);

        [Fact]
        public void Without_authorization_the_default_path_never_touches_the_selection_and_reproduces_rc1()
        {
            var r = Reader();
            var x = Run(r, null, out _);
            Assert.Equal(Verdict.Blocked, x.Verdict);
            Assert.Contains("JointReact returned 1", x.Protection.PrimaryReason);
            Assert.Equal(0, r.GrantCalls);
            Assert.Equal(0, r.Output!.SetCalls);
        }

        [Fact]
        public void Authorized_transaction_selects_only_required_items_extracts_concurrent_rows_and_restores()
        {
            var port = Port(deadOn: true, envOn: true);
            var r = Reader(port);
            var x = Run(r, Req("SLS1", "ULS1"), out var ex);
            Assert.Equal(Verdict.Pass, x.Verdict);
            var tx = ex.OutputSelection!;
            Assert.True(tx.Captured && tx.Changed && tx.RestoreVerified && tx.Accepted);
            Assert.Equal(0, tx.BaselineReadReturnCode);                                   // baseline read with the original selection (ENV1 only)
            // only the required combinations were selected during the read: ENV1 rows absent, SLS1/ULS1 present
            Assert.Equal(new[] { "SLS1", "ULS1" }, x.Snapshot!.Rows.Select(s => s.LoadCase).OrderBy(s => s).ToArray());
            var uls = x.Snapshot.Rows.Single(s => s.LoadCase == "ULS1");
            Assert.Equal((-75.0, 2100.0, 270.0), (uls.F1, uls.F3, uls.M2));                // row 3.3 benchmark vector (stub data)
            // original restored exactly
            Assert.True(port.Cases["Dead"]); Assert.False(port.Cases["Live"]);
            Assert.True(port.Combos["ENV1"]); Assert.False(port.Combos["SLS1"]); Assert.False(port.Combos["ULS1"]);
            Assert.DoesNotContain(port.Calls, c => c.Contains("DeselectAll"));
            Assert.Contains(x.Protection.Log, l => l.Contains("Captured Results.Setup output flags restored and read back"));
            Assert.Contains(x.Protection.Log, l => l.Contains("Not covered by this read-back"));               // EV-04C-R02: scope stated
            Assert.DoesNotContain(x.Protection.Log, l => l.Contains("Original output selection restored and verified"));
        }

        [Fact]
        public void Baseline_rc_is_recorded_so_the_cause_is_diagnosed_not_assumed()
        {
            var r = Reader();
            Run(r, Req("ULS1"), out var ex);
            Assert.Equal(1, ex.OutputSelection!.BaselineReadReturnCode);                  // rc 1 with the original (empty) selection
            Assert.True(ex.OutputSelection.Accepted);                                     // stub behaviour only: rows once ULS1 is selected
        }

        [Fact]
        public void Read_failure_with_verified_selection_reports_another_cause_with_diagnostics_and_still_restores()
        {
            var port = Port(envOn: true); var r = Reader(port); r.FailReactions = "JointReact returned 1";
            var x = Run(r, Req("ULS1"), out var ex);
            Assert.Equal(Verdict.Blocked, x.Verdict);
            Assert.Null(x.Snapshot);
            Assert.Contains("The cause is NOT established", ex.OutputSelection!.Failure);       // EV-04C-R02: no unsupported causal claim
            Assert.DoesNotContain("therefore not the cause", ex.OutputSelection.Failure);
            Assert.Contains("run status", ex.OutputSelection.Failure);
            Assert.True(ex.OutputSelection.RestoreVerified);
            Assert.True(port.Combos["ENV1"]); Assert.False(port.Combos["ULS1"]);
        }

        [Fact]
        public void Injected_failure_after_selection_restores_the_original_selection()
        {
            var port = Port(deadOn: true, envOn: true);
            var req = Req("SLS1", "ULS1"); req.InjectFailureAfterSelection = true;
            var x = Run(Reader(port), req, out var ex);
            Assert.Equal(Verdict.Blocked, x.Verdict);
            Assert.Null(x.Snapshot);
            Assert.True(ex.OutputSelection!.Changed && ex.OutputSelection.RestoreVerified && !ex.OutputSelection.RestorationFailed);
            Assert.Contains("injected failure", ex.OutputSelection.Failure);
            // EV-04C-R02: the injected path makes no ETABS read and no causal statement, and carries no results diagnostics
            Assert.Contains("says nothing about the cause", ex.OutputSelection.Failure);
            Assert.DoesNotContain("therefore not the cause", ex.OutputSelection.Failure);
            Assert.DoesNotContain("run status", ex.OutputSelection.Failure);
            Assert.True(port.Cases["Dead"]); Assert.True(port.Combos["ENV1"]); Assert.False(port.Combos["SLS1"]); Assert.False(port.Combos["ULS1"]);
        }

        [Fact]
        public void Capture_failure_aborts_without_any_change()
        {
            foreach (var p in new[] { new Action<FakeOutputPort>(q => q.FailNamesFor = OutputItemKind.LoadCase), q => q.FailGetFor = "SLS1" })
            {
                var port = Port(); p(port); var r = Reader(port);
                var x = Run(r, Req("ULS1"), out var ex);
                Assert.Equal(Verdict.Blocked, x.Verdict);
                Assert.False(ex.OutputSelection!.Captured);
                Assert.Equal(0, port.SetCalls);
                Assert.Contains("nothing was changed", ex.OutputSelection.Failure);
            }
        }

        [Fact]
        public void Unknown_required_item_aborts_before_any_change()
        {
            var port = Port(); var x = Run(Reader(port), Req("ULS9"), out var ex);
            Assert.Equal(Verdict.Blocked, x.Verdict);
            Assert.Equal(0, port.SetCalls);
            Assert.Contains("do not exist", ex.OutputSelection!.Failure);
        }

        [Fact]
        public void Selection_failure_part_way_is_restored_in_finally()
        {
            var port = Port(envOn: true); port.FailSet = ("ULS1", true);
            var x = Run(Reader(port), Req("SLS1", "ULS1"), out var ex);
            Assert.Equal(Verdict.Blocked, x.Verdict);
            Assert.True(ex.OutputSelection!.RestoreVerified);
            Assert.True(port.Combos["ENV1"]); Assert.False(port.Combos["SLS1"]);           // partial change (ENV1 off, SLS1 on) undone
        }

        [Fact]
        public void Exception_during_selection_is_restored_in_finally()
        {
            var port = Port(envOn: true); port.ThrowOnSetFor = "SLS1";
            var x = Run(Reader(port), Req("SLS1", "ULS1"), out var ex);
            Assert.Null(x.Snapshot);
            Assert.True(ex.OutputSelection!.RestoreVerified);
            Assert.True(port.Combos["ENV1"]);
        }

        [Fact]
        public void Restoration_failure_is_a_FAIL_and_the_snapshot_is_not_accepted()
        {
            var port = Port(envOn: true); port.FailSet = ("ENV1", true);                  // cannot switch ENV1 back on
            var x = Run(Reader(port), Req("ULS1"), out var ex);
            Assert.Equal(Verdict.Fail, x.Verdict);
            Assert.Null(x.Snapshot); Assert.Null(x.SnapshotJson);
            Assert.True(ex.OutputSelection!.RestorationFailed);
            Assert.Null(ex.OutputSelection.Rows);
            Assert.Contains("NOT restored", x.Protection.PrimaryReason);
        }

        [Fact]
        public void Restoration_verification_mismatch_is_a_FAIL()
        {
            var port = Port(envOn: true); port.IgnoreSet = ("ENV1", true);                 // restore call returns 0 but ENV1 stays off
            var x = Run(Reader(port), Req("ULS1"), out var ex);
            Assert.Equal(Verdict.Fail, x.Verdict);
            Assert.True(ex.OutputSelection!.RestorationFailed);
        }

        [Fact]
        public void Authorization_requires_env_flag_absolute_edb_and_sha256_and_registered_identity()
        {
            Assert.Null(OutputSelectionAuthorization.Create(null, _fixture, Sha, out var r1)); Assert.Contains(OutputSelectionAuthorization.EnvironmentVariable, r1);
            Assert.Null(OutputSelectionAuthorization.Create("true", _fixture, Sha, out _));
            Assert.Null(OutputSelectionAuthorization.Create("1", "relative.EDB", Sha, out _));
            Assert.Null(OutputSelectionAuthorization.Create("1", Path.Combine(_dir, "x.ksdproj"), Sha, out _));
            Assert.Null(OutputSelectionAuthorization.Create("1", _fixture, "abc", out _));
            Assert.True(Auth().TestOnly);

            // wrong registered hash → refused before the grant, nothing changed
            var port = Port(); var r = Reader(port);
            var wrong = new ControlledOutputRequest(Auth(sha: new string('0', 64)), null, new[] { "ULS1" });
            var x = Run(r, wrong, out var ex);
            Assert.Equal(Verdict.Blocked, x.Verdict);
            Assert.Contains("differs from the registered", x.Protection.PrimaryReason);
            Assert.Equal(0, r.GrantCalls); Assert.Equal(0, port.SetCalls); Assert.Null(ex.OutputSelection);

            // a different registered model → refused
            var other = Path.Combine(_dir, "Real-Project.EDB"); File.WriteAllBytes(other, new byte[] { 5 });
            var y = Run(Reader(Port()), new ControlledOutputRequest(Auth(path: other, sha: new Sha256FileFingerprinter().Fingerprint(other).Value!.Sha256), null, new[] { "ULS1" }), out _);
            Assert.Contains("is not the registered disposable model", y.Protection.PrimaryReason);

            // grant refused by the reader → nothing changed
            var refused = Reader(); refused.Output = null;
            var z = Run(refused, Req("ULS1"), out _);
            Assert.Contains("refused", z.Protection.PrimaryReason);
        }

        [Fact]
        public void Saved_file_and_lock_state_are_verified_by_the_protected_session()
        {
            var r = Reader(); r.Output!.ReadRequiresSelection = true;
            r.OnRead = () => File.AppendAllText(_fixture, "x");                          // simulated save during the transaction
            var x = Run(r, Req("ULS1"), out _);
            Assert.Equal(Verdict.Fail, x.Verdict);
            Assert.Null(x.Snapshot);
            var unlocked = new FakeSourceReader().Then(new SourceIdentity("ETABS", "22.7.0", 22.7, _fixture, false, "kN_m_C", DateTime.UtcNow));
            unlocked.Output = Port();
            var u = Run(unlocked, Req("ULS1"), out _);
            Assert.Equal(Verdict.Blocked, u.Verdict);
            Assert.Equal(0, unlocked.Output.SetCalls);                                     // lock gate before any selection change
        }
    }

    /// <summary>EV-04C-I02: static audit of the single controlled output-selection site; real-model paths stay strictly read-only.</summary>
    public sealed class OutputSelectionAuditTests
    {
        private static string Code(string rel) => File.ReadAllText(Path.Combine(Repo.Root(), rel));
        private static string Strip(string code) => Regex.Replace(Regex.Replace(code, @"/\*.*?\*/", "", RegexOptions.Singleline), @"//[^\n]*", "");
        private const string Site = "src/Ksd.Infrastructure.Etabs/EtabsSourceReader.OutputSelection.cs";

        [Fact]
        public void Output_selection_setters_exist_only_at_the_gated_site_and_deselect_all_is_never_used()
        {
            var root = Repo.Root();
            var files = new[] { "src", "tools" }.SelectMany(d => Directory.GetFiles(Path.Combine(root, d), "*.cs", SearchOption.AllDirectories))
                .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)).ToArray();
            var setters = files.Where(f => Regex.IsMatch(Strip(File.ReadAllText(f)), @"\.\s*Set(Case|Combo)SelectedForOutput\s*\(")).Select(f => Path.GetFileName(f)).ToArray();
            Assert.Equal(new[] { Path.GetFileName(Site) }, setters);
            Assert.DoesNotContain(files, f => Regex.IsMatch(Strip(File.ReadAllText(f)), @"DeselectAllCasesAndCombosForOutput\s*\("));
            var site = Code(Site);
            Assert.Contains("Environment.GetEnvironmentVariable(OutputSelectionAuthorization.EnvironmentVariable) != \"1\"", site);
            Assert.Contains("authorization.RegisteredModelPath", site);
            int gate = site.IndexOf("GetEnvironmentVariable", StringComparison.Ordinal), port = site.IndexOf("new EtabsOutputPort(", StringComparison.Ordinal);
            Assert.True(gate > 0 && port > gate, "the port must be created only after the gate");
        }

        [Fact]
        public void Gated_site_uses_only_its_allowlisted_csi_members_and_tags_them()
        {
            var site = Strip(Code(Site));
            var allowed = new[] { "GetModelFilename", "LoadCases.GetNameList", "RespCombo.GetNameList", "Analyze.GetCaseStatus",
                "Results.Setup.GetCaseSelectedForOutput", "Results.Setup.GetComboSelectedForOutput", "Results.Setup.SetCaseSelectedForOutput", "Results.Setup.SetComboSelectedForOutput",
                // EV-04C-R02 diagnostic: read-only display-selection getters
                "DatabaseTables.GetLoadCasesSelectedForDisplay", "DatabaseTables.GetLoadCombinationsSelectedForDisplay" };
            var used = Regex.Matches(site, @"\b_model\s*\.\s*([A-Za-z_]\w*(?:\s*\.\s*[A-Za-z_]\w*)*)").Cast<Match>()
                .Select(m => Regex.Replace(m.Groups[1].Value, @"\s", "")).Distinct().ToArray();
            Assert.NotEmpty(used);
            Assert.True(used.All(u => allowed.Contains(u)), "outside the allowlist: " + string.Join(", ", used.Except(allowed)));
            var untagged = Code(Site).Split('\n').Where(l => Regex.IsMatch(l, @"\b_model\s*\.") && !l.TrimStart().StartsWith("//") && !l.Contains("[UNVERIFIED-API]")).ToArray();
            Assert.True(untagged.Length == 0, "untagged: " + string.Join(" | ", untagged.Select(l => l.Trim())));
            Assert.DoesNotMatch(@"\.\s*(Save|SetModelIsLocked|RunAnalysis|Unlock|DeleteResults|SetRunCaseFlag)\s*\(", site);
        }

        [Fact]
        public void Only_the_extract_tool_requests_the_transaction_never_the_plugin_ui_or_smoke_tool()
        {
            var root = Repo.Root();
            foreach (var d in new[] { "tools/Ksd.Etabs.Plugin", "tools/Ksd.P0.Smoke", "src/Ksd.App.Wpf", "src/Ksd.Presentation", "src/Ksd.Integration" })
            {
                var dir = Path.Combine(root, d);
                if (!Directory.Exists(dir)) continue;
                foreach (var f in Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)))
                {
                    var c = Strip(File.ReadAllText(f));
                    Assert.DoesNotContain("ControlledOutputRequest", c);
                    Assert.DoesNotContain("GrantOutputSelection", c);
                    Assert.DoesNotContain("OutputSelectionAuthorization", c);
                }
            }
            Assert.Contains("ControlledOutputRequest", Code("tools/Ksd.Etabs.Extract/Program.cs"));
        }
    }
}
