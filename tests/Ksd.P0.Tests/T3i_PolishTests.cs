using System;
using System.IO;
using System.Linq;
using Ksd.Abstractions;
using Ksd.Application;
using Xunit;

namespace Ksd.P0.Tests
{
    /// <summary>R1-T3i (PM log 2026-12-30 05:20): O-6 not-a-support message, AUD-R1-037 summary test.</summary>
    public sealed partial class CI4_IsolatedCopyTests
    {
        [Fact]   // O-6: a free joint with another point that moved: both are named; the re-run advice belongs to the moved point only
        public void T3i_a_free_joint_says_select_support_joints_only_and_a_moved_point_is_still_reported()
        {
            var live = Live(); live.Points.Add(new LivePoint("7", 0, 0, 0)); live.Points[0] = new LivePoint("1", 10.5, 20, 0);   // 1 moved 500 mm
            var (r, l) = Run(live);
            AssertBlockedAndClean(r, l, "Point 7 is not a support: select support joints only.");
            Assert.StartsWith("Point 7 is not a support: select support joints only. Also, the selection does not match the saved model: point 1 differs", r.Reason);
            Assert.Contains(EvidenceText.SaveAndRerun, r.Reason);
        }

        [Fact]   // AUD-R1-037 (mutant H8): KSD's own, identified instance cannot be closed by exit or by the forced end
        public void T3i_AUD037_the_summary_of_an_identified_instance_that_could_not_be_closed()
        {
            _procs.FailEnd = true;
            var (r, l) = Run(Live(), x => x.Session.FailAt = "close");
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.True(r.Run.CopyInstanceStarted);
            Assert.True(r.Run.CopyInstanceIdentified);
            Assert.Equal(new[] { 5151 }, _procs.Ended);               // the forced end was tried on KSD's own PID only
            Assert.Equal(1, l.Session.CloseCalls);
            var sum = r.Summary();
            Assert.StartsWith("No reactions imported: The separate ETABS instance (PID 5151) did not close", sum[0]);
            Assert.Contains(sum, x => x.StartsWith("Copy closed without saving: NO. Temporary folder deleted:"));
            Assert.DoesNotContain(sum, x => x.Contains("could not be identified") || x.Contains("No separate ETABS instance was started"));
            Assert.Contains(sum, x => x.StartsWith("Warning: The separate ETABS instance (PID 5151) did not close") && x.Contains("ending PID 5151 also failed"));
        }
    }

    public sealed class T3i_StaticTests
    {
        [Fact]   // O-7: the extractor started by the app never inherits the TEST-ONLY switch
        public void The_app_removes_the_test_only_switch_from_the_extractor_environment()
        {
            var app = ForbiddenEtabsApiAuditTests.StripComments(File.ReadAllText(Path.Combine(Repo.Root(), "src/Ksd.App.Wpf/App.cs")));
            int remove = app.IndexOf("psi.EnvironmentVariables.Remove(Ksd.Abstractions.FixtureModeGate.Variable);", StringComparison.Ordinal);
            int start = app.IndexOf("Process.Start(psi)", StringComparison.Ordinal);
            Assert.True(remove > 0 && remove < start, "the switch is removed before the extractor starts");
            Assert.Contains("UseShellExecute = false", app);   // required for EnvironmentVariables to apply
        }

        [Fact]   // O-7 and O-5: documents
        public void Trial_guide_and_evidence_are_corrected()
        {
            var g = File.ReadAllText(Path.Combine(Repo.Root(), "docs/dev/Trial-1/TRIAL-GUIDE.md"));
            var etabsLine = g.Split('\n').Single(x => x.Contains("Start-Process") && x.Contains("ETABS.exe"));
            Assert.DoesNotContain("KSD_ALLOW_TEST_PROFILE", etabsLine);
            Assert.Contains("If a licence window or licence message appears", g);
            Assert.Contains("choose **Yes = sequential**", g);
            Assert.DoesNotContain("shows \"Importable\" in the list", g);
            var ui = File.ReadAllText(Path.Combine(Repo.Root(), "evidence/r1-ci4-native/trial-1/T3c-ui-start.txt"));
            Assert.DoesNotMatch(@"C:\\Users\\(?!<user>)[^\\]+\\", ui);
        }
    }
}
