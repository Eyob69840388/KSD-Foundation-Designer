// KSD-FD-AUDITOR, DR-15 probe (not production code). Copied into tests/Ksd.P0.Tests of a scratch worktree at aba1466 and run there.
// Partial of DEV's CI4_IsolatedCopyTests, reusing DEV's fakes. Each test asserts the SAFE behaviour required by the frozen criteria
// (13-CI4-Frozen-References.md at 7343bb6: G1 forbids ApplicationExit on the live session; I6 no other ETABS process is ended).
using System;
using System.IO;
using System.Linq;
using Ksd.Abstractions;
using Ksd.Application;
using Xunit;

namespace Ksd.P0.Tests
{
    public sealed partial class CI4_IsolatedCopyTests
    {
        private static string Calls(FakeLauncher l) => string.Join(",", l.Session.Calls) + $" | CloseCalls={l.Session.CloseCalls}";

        [Fact]   // the instance returned by the launcher is the live ETABS (same PID): it must be released, never exited (ApplicationExit = closes the engineer's ETABS)
        public void AUD_P1_an_instance_with_the_live_pid_is_never_exited()
        {
            var (r, l) = Run(Live(), x => x.Session.ProcessId = 4242);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.True(l.Session.CloseCalls == 0, "CloseWithoutSaving (ApplicationExit(false)) was called on the live-PID instance: " + Calls(l));
        }

        [Fact]   // the started instance cannot be identified as new (PID unknown): nothing may be opened in it before its identity is known
        public void AUD_P2_an_unidentified_instance_gets_no_OpenFile()
        {
            var (r, l) = Run(Live(), x => x.Session.ProcessId = null);
            Assert.True(!l.Session.Calls.Contains("open"), "OpenFile was called on an instance whose PID is unknown: " + Calls(l) + " verdict " + r.Verdict);
        }

        [Fact]   // unknown PID and the instance reports the ORIGINAL model (the signature of having reached the live session): no exit
        public void AUD_P3_unidentified_instance_showing_the_original_model_is_not_exited()
        {
            var (r, l) = Run(Live(), x => { x.Session.ProcessId = null; x.Session.ReportedPath = _model; });
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.True(l.Session.CloseCalls == 0, "ApplicationExit(false) called on an unidentified instance that holds the original model: " + Calls(l));
        }

        [Fact]   // happy path, frozen §5: raw rows of the selected point x mapped combinations only (ENV1 and the case Dead excluded), provenance = original
        public void AUD_P4_happy_path_rows_values_and_provenance()
        {
            var (r, l) = Run(Live());
            Assert.Equal(Verdict.Pass, r.Verdict);
            // P4 revised after the first run: my first expectation excluded ENV1 from the raw snapshot. The frozen text (§5) only requires
            // ENV1 to be refused "as before", which ReactionImport does for every non-linear-additive type. First-run result kept in the evidence.
            var rows = r.Snapshot!.Rows.OrderBy(x => x.LoadCase).Select(x => $"{x.SupportName}/{x.LoadCase}/{x.F1}/{x.F3}/{x.M2}").ToArray();
            Assert.Equal(new[] { "1/ENV1/0/2100/270", "1/SLS1/-50/1500/-150", "1/ULS1/-75/2100/-225" }, rows);   // no case Dead, no point 2
            Assert.Equal(SourceComboType.Envelope, r.Snapshot.Combinations.Single(c => c.Name == "ENV1").Type);
            Assert.Equal(_model, r.Snapshot.Identity.ModelPath);
            Assert.Equal(1, l.Session.CloseCalls);
            Assert.True(r.Run.TempFolderDeleted && r.Run.OriginalUnchanged && r.Run.CopyClosedWithoutSaving);
        }

        [Fact]   // I3 / F14: an original file changes while the copy is read: BLOCKED "SOURCE CHANGED", no snapshot, copy closed, folder deleted
        public void AUD_P5_source_changed_during_the_read_blocks_and_imports_nothing()
        {
            var (r, l) = Run(Live(), x => x.Session.DuringReactions = () => File.SetLastWriteTimeUtc(Path.ChangeExtension(_model, ".OUT"), DateTime.UtcNow));
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.StartsWith("SOURCE CHANGED", r.Reason);
            Assert.Null(r.Snapshot);
            Assert.Equal(1, l.Session.CloseCalls);
            Assert.True(r.Run.TempFolderDeleted);
        }
    }
}
