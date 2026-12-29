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
    /// EV-04C-R02: observation-only output-selection diagnostic (STUB-BASED). These tests prove the diagnostic records raw state,
    /// stays read-only for "probe", is gated like the transaction and never yields a snapshot. They prove nothing about ETABS.
    /// </summary>
    public sealed class EV04C_R02_DiagnosticTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "ksd-r02-" + Guid.NewGuid().ToString("N"));
        private readonly string _fixture;
        private static readonly bool[] Fixed = { true, true, true, true, true, true };

        public EV04C_R02_DiagnosticTests()
        {
            Directory.CreateDirectory(_dir);
            _fixture = Path.Combine(_dir, "B06-F01-R02.EDB");
            File.WriteAllBytes(_fixture, new byte[] { 9, 8, 7 });
        }

        public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

        private string Sha => new Sha256FileFingerprinter().Fingerprint(_fixture).Value!.Sha256;

        /// <summary>I02 starting state as logged: Results.Setup reports all cases on, combos off; display selection empty.</summary>
        private static FakeOutputPort I02LikePort()
        {
            var p = new FakeOutputPort();
            foreach (var c in new[] { "Dead", "Live", "Modal", "~LLRF" }) p.Cases[c] = true;
            foreach (var c in new[] { "ULS1", "SLS1", "ENV1" }) p.Combos[c] = false;
            return p;
        }

        private FakeSourceReader Reader(FakeOutputPort port)
        {
            var r = new FakeSourceReader().Then(new SourceIdentity("ETABS", "22.7.0", 22.7, _fixture, true, "N_mm_C", DateTime.UtcNow));
            r.Supports.Add(new SourceSupport("1", 0, 0, 0, Fixed, false));
            r.Combinations.Add(new SourceCombination("ULS1", SourceComboType.LinearAdditive, "0"));
            r.Rows.Add(new SourceReactionRow("1", "ULS1", "", 0, -75, 0, 2100, 0, -225, 0));
            r.Rows.Add(new SourceReactionRow("1", "Dead", "", 0, 0, 0, 1000, 0, 0, 0));
            r.Output = port;
            return r;
        }

        private ReactionExtractionResult Run(FakeSourceReader r, string steps, out ReactionExtraction ex, string? sha = null)
        {
            var auth = OutputSelectionAuthorization.Create("1", _fixture, sha ?? Sha, out _)!;
            var req = new ControlledOutputRequest(auth, null, null) { DiagnosticSteps = OutputDiagnosticStep.Parse(steps, out _) };
            ex = new ReactionExtraction(r, new Sha256FileFingerprinter(), new FakeProcessObserver().Then(77), new FileIdentityResolver(), "stub");
            return ex.Run(_fixture, null, req);
        }

        [Theory]
        [InlineData("probe", 1)]
        [InlineData("set:combo:ULS1=on; probe ;set:case:Dead=off", 3)]
        [InlineData("SET:COMBO:My Combo=OFF", 1)]
        public void Steps_parse(string text, int count)
        {
            var s = OutputDiagnosticStep.Parse(text, out var err);
            Assert.Null(err);
            Assert.Equal(count, s!.Count);
        }

        [Theory]
        [InlineData("")]
        [InlineData("set:combo:ULS1")]
        [InlineData("set:pattern:Dead=on")]
        [InlineData("set:combo:ULS1=yes")]
        [InlineData("deselect-all")]
        public void Invalid_steps_are_rejected(string text)
        {
            Assert.Null(OutputDiagnosticStep.Parse(text, out var err));
            Assert.False(string.IsNullOrEmpty(err));
        }

        [Fact]
        public void Probe_only_is_a_read_only_control_with_no_set_call()
        {
            var port = I02LikePort();
            var x = Run(Reader(port), "probe", out var ex);
            Assert.Equal(0, port.SetCalls);
            Assert.Equal(0, ex.Diagnostic!.SetCalls);
            Assert.Equal(2, ex.Diagnostic.Observations.Count);                 // initial + after probe
            Assert.Null(x.Snapshot);                                           // a diagnostic never yields a snapshot
            Assert.Equal(Verdict.Pass, x.Verdict);                             // source protection only
        }

        [Fact]
        public void Divergence_between_setup_flags_and_display_selection_is_recorded_raw()
        {
            var port = I02LikePort();                                          // display lists empty, Setup says cases on
            Run(Reader(port), "probe", out var ex);
            var o = ex.Diagnostic!.Observations[0];
            Assert.True(o.SetupFlags!["case:Dead"]);
            Assert.Empty(o.DisplayCases!);
            Assert.Empty(o.DisplayCombos!);
            Assert.Contains("case:~LLRF=on", o.Describe());                    // enumeration includes the hidden case
            Assert.Equal(0, o.ReadReturnCode);                                 // the FAKE follows the Setup flags; ETABS did not in I02 R3 (rc 1)
            Assert.True(o.ReadRowsByCase!.ContainsKey("Dead"));
        }

        [Fact]
        public void Set_steps_are_observed_after_each_step_and_nothing_is_restored()
        {
            var port = I02LikePort();
            Run(Reader(port), "set:combo:ULS1=on;set:combo:ULS1=off;set:combo:ULS1=on", out var ex);
            var d = ex.Diagnostic!;
            Assert.Equal(3, d.SetCalls);
            Assert.Equal(4, d.Observations.Count);
            Assert.False(d.Observations[0].SetupFlags!["combo:ULS1"]);
            Assert.True(d.Observations[1].SetupFlags!["combo:ULS1"]);
            Assert.False(d.Observations[2].SetupFlags!["combo:ULS1"]);
            Assert.True(port.Combos["ULS1"]);                                  // deliberately NOT restored (copy is discarded unsaved)
            Assert.Contains(d.Log, l => l.Contains("nothing was restored"));
        }

        [Fact]
        public void A_failed_step_stops_the_run_and_is_reported()
        {
            var port = I02LikePort(); port.FailSet = ("ULS1", true);
            var x = Run(Reader(port), "set:combo:ULS1=on;set:combo:SLS1=on", out var ex);
            Assert.Contains("Step 1", ex.Diagnostic!.Failure);
            Assert.Equal(1, ex.Diagnostic.SetCalls);
            Assert.NotEqual(Verdict.Pass, x.Verdict);
        }

        [Fact]
        public void Display_read_failure_is_reported_not_hidden()
        {
            var port = I02LikePort(); port.FailDisplay = true;
            Run(Reader(port), "probe", out var ex);
            Assert.Contains("display selection read returned 1", ex.Diagnostic!.Observations[0].DisplayError);
        }

        [Fact]
        public void Diagnostic_is_refused_for_a_model_that_is_not_the_registered_copy()
        {
            var port = I02LikePort(); var r = Reader(port);
            var x = Run(r, "set:combo:ULS1=on", out var ex, sha: new string('a', 64));
            Assert.Equal(Verdict.Blocked, x.Verdict);
            Assert.Null(ex.Diagnostic);
            Assert.Equal(0, r.GrantCalls);
            Assert.Equal(0, port.SetCalls);
        }

        [Fact]
        public void Display_selection_is_only_ever_read_never_written()
        {
            var root = Repo.Root();
            var files = new[] { "src", "tools" }.SelectMany(d => Directory.GetFiles(Path.Combine(root, d), "*.cs", SearchOption.AllDirectories))
                .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar));
            var bad = files.Where(f => Regex.IsMatch(File.ReadAllText(f),
                @"\.\s*(Set\w*SelectedForDisplay|SetTableForEditing\w*|ApplyEditedTables|SetLoadCasesSelectedForDisplay|SetLoadCombinationsSelectedForDisplay)\s*\(")).ToArray();
            Assert.Empty(bad);
            var users = files.Where(f => Regex.IsMatch(File.ReadAllText(f), @"\.\s*DatabaseTables\s*\.")).Select(Path.GetFileName).ToArray();
            Assert.Empty(users);   // R1-CI4: the diagnostic display-selection getters stay on research/ev-04c-r02; no production code reads or writes it
        }
    }
}
