using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Infrastructure.Local;
using Xunit;

namespace Ksd.P0.Tests
{
    /// <summary>
    /// R1-T3g (PM log 2026-12-29 20:50). AUD-R1-034 (HIGH): OpenFile only on a positively identified new instance; ApplicationExit(false) and
    /// the forced end only on such an instance, never on the live PID or an unknown one; otherwise BLOCKED, references released without exit.
    /// P1 to P3 are the auditor's probe cases (evidence/dr15/AuditorCI4Probe.cs), which failed at aba1466. AUD-R1-035: the two missing tests.
    /// </summary>
    public sealed partial class CI4_IsolatedCopyTests
    {
        private static string Calls(FakeLauncher l) => string.Join(",", l.Session.Calls) + $" | CloseCalls={l.Session.CloseCalls}";

        /// <summary>The AUD-R1-034 outcome: BLOCKED with the PM's message, nothing opened, no exit, no forced end, references released, folder gone.</summary>
        private void AssertReleasedNotExited(IsolatedCopyResult r, FakeLauncher l, string why)
        {
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.StartsWith("Copy instance could not be identified; nothing was opened; close any extra ETABS yourself", r.Reason);
            Assert.Contains(why, r.Reason);
            Assert.True(!l.Session.Calls.Contains("open"), "OpenFile on an unidentified instance: " + Calls(l));
            Assert.True(l.Session.CloseCalls == 0, "ApplicationExit(false) on an unidentified instance: " + Calls(l));
            Assert.Equal(new[] { "release" }, l.Session.Calls);
            Assert.Empty(_procs.Ended);
            Assert.Null(r.Snapshot);
            Assert.Contains(r.Run.Warnings, w => w.StartsWith(IsolatedCopyExtraction.UnidentifiedMessage));
            AssertNoRunFolderLeft(); AssertOriginalUntouched();
        }

        [Fact]   // auditor P1: the started instance has the live PID
        public void AUD_P1_an_instance_with_the_live_pid_is_never_exited()
        {
            var (r, l) = Run(Live(), x => x.Session.ProcessId = 4242);
            AssertReleasedNotExited(r, l, "it reports the live PID 4242");
        }

        [Fact]   // auditor P2: PID unknown (at aba1466: OpenFile, the full read and a PASS)
        public void AUD_P2_an_unidentified_instance_gets_no_OpenFile()
        {
            var (r, l) = Run(Live(), x => x.Session.ProcessId = null);
            AssertReleasedNotExited(r, l, "its process ID is unknown");
        }

        [Fact]   // auditor P3: PID unknown and the instance would show the original model
        public void AUD_P3_unidentified_instance_showing_the_original_model_is_not_exited()
        {
            var (r, l) = Run(Live(), x => { x.Session.ProcessId = null; x.Session.ReportedPath = _model; });
            AssertReleasedNotExited(r, l, "its process ID is unknown");
        }

        [Fact]
        public void A_pid_that_existed_before_the_start_is_not_new()
        {
            _procs.Ids = () => new[] { 4242, 5151 };   // 5151 was already running (e.g. another ETABS of the engineer's)
            var (r, l) = Run(Live());
            AssertReleasedNotExited(r, l, "PID 5151 already existed before the start");
        }

        [Fact]
        public void Two_new_etabs_processes_or_a_different_new_one_are_not_a_positive_identification()
        {
            int calls = 0;
            _procs.Ids = () => ++calls == 1 ? new[] { 4242 } : new[] { 4242, 5151, 6161 };
            var (r, l) = Run(Live());
            AssertReleasedNotExited(r, l, "not exactly PID 5151");
            calls = 0;
            _procs.Ids = () => ++calls == 1 ? new[] { 4242 } : new[] { 4242, 6161 };
            var (r2, l2) = Run(Live());
            AssertReleasedNotExited(r2, l2, "not exactly PID 5151");
        }

        [Fact]
        public void An_unknown_live_pid_means_the_new_instance_cannot_be_told_apart()
        {
            var live = Live(); live.LiveProcessId = null;
            var (r, l) = Run(live);
            AssertReleasedNotExited(r, l, "the live ETABS process ID is unknown");
        }

        [Fact]
        public void A_process_list_that_fails_after_the_start_blocks_without_exit_and_one_that_fails_before_starts_nothing()
        {
            int calls = 0;
            _procs.Ids = () => ++calls == 1 ? new[] { 4242 } : throw new InvalidOperationException("access denied");
            var (r, l) = Run(Live());
            AssertReleasedNotExited(r, l, "could not be listed after the start");
            _procs.Ids = () => throw new InvalidOperationException("access denied");
            var (r2, l2) = Run(Live());
            Assert.Equal(Verdict.Blocked, r2.Verdict);
            Assert.Contains("could not be listed before the start", r2.Reason);
            Assert.Equal(0, l2.Starts);
            AssertNoRunFolderLeft(); AssertOriginalUntouched();
        }

        [Fact]
        public void A_positively_identified_instance_is_opened_read_and_exited_once_and_the_log_says_so()
        {
            var (r, l) = Run(Live());
            Assert.Equal(Verdict.Pass, r.Verdict);
            Assert.Equal(1, l.Session.CloseCalls);
            Assert.Equal(0, l.Session.Releases);
            Assert.Equal("open", l.Session.Calls.First());
            Assert.Contains(r.Log, x => x.Contains("positively identified: new PID 5151"));
            Assert.True(_procs.IdCalls >= 2, "the ETABS processes are listed before and after the start");
        }

        [Fact]   // the forced end (F12) needs the positive identification too: the live PID unknown is not enough to end a process
        public void No_forced_end_and_no_exit_unless_identified()
        {
            var live = Live(); live.LiveProcessId = null;
            var (r, l) = Run(live, x => { x.Session.FailAt = "close"; });
            Assert.Empty(_procs.Ended);
            Assert.Equal(0, l.Session.CloseCalls);
        }

        // ------------------------------------------------------------------ AUD-R1-035
        [Fact]   // C3: a copy corrupted at the same length is caught by its hash, not by its size
        public void AUD035_a_copy_corrupted_at_the_same_length_is_refused()
        {
            var store = new InjectingStore(new LocalModelFileStore(_runs)) { CorruptSameLengthAt = 0 };
            var (r, l) = Run(Live(), store: store);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("differs from the original", r.Reason);
            Assert.Equal(0, l.Starts);
            Assert.Null(r.Snapshot);
            AssertNoRunFolderLeft(); AssertOriginalUntouched();
        }

        [Fact]   // G3: a sibling folder whose name extends the run folder's name ("run-x" vs "run-x2") is outside the run folder
        public void AUD035_a_sibling_folder_whose_name_extends_the_run_folder_is_outside_it()
        {
            string? sibling = null;
            var (r, l) = Run(Live(), x => x.Session.MapReported = opened =>
            {
                var dir = Path.GetDirectoryName(opened)!;
                sibling = Path.Combine(dir + "2", Path.GetFileName(opened));
                return sibling;
            });
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("not inside this run's folder", r.Reason);
            Assert.NotNull(sibling);
            Assert.Equal(new[] { "open", "identify", "close" }, l.Session.Calls);   // identified instance: exited after the G3 refusal
            Assert.Null(r.Snapshot);
        }
    }
}

namespace Ksd.P0.Tests
{
    /// <summary>R1-T3g item 4 (DR-15 O-1): the Batch 06 --fixture mode of the shipped extraction tool is TEST-ONLY.</summary>
    public sealed class T3g_FixtureGateTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("0")]
        [InlineData("true")]
        [InlineData(" 1")]
        public void The_fixture_mode_is_refused_unless_the_test_only_profile_is_active(string? value)
        {
            var r = FixtureModeGate.Check(n => n == "KSD_ALLOW_TEST_PROFILE" ? value : "1");
            Assert.Equal(FixtureModeGate.Refusal, r);
            Assert.Contains("TEST-ONLY", r);
            Assert.Contains("--isolated-copy", r);
            Assert.Contains("KSD_ALLOW_TEST_PROFILE=1", r);
        }

        [Fact]
        public void The_fixture_mode_is_allowed_with_the_test_only_switch()
        {
            Assert.Null(FixtureModeGate.Check(n => n == "KSD_ALLOW_TEST_PROFILE" ? "1" : null));
            Assert.Equal("KSD_ALLOW_TEST_PROFILE", FixtureModeGate.Variable);
        }

        [Fact]
        public void The_tool_checks_the_gate_before_it_attaches_and_exits_64()
        {
            var tool = ForbiddenEtabsApiAuditTests.StripComments(File.ReadAllText(Path.Combine(Repo.Root(), "tools/Ksd.Etabs.Extract/Program.cs")));
            int gate = tool.IndexOf("FixtureModeGate.Check(Environment.GetEnvironmentVariable)", StringComparison.Ordinal);
            int attach = tool.IndexOf("new EtabsSourceReader(", StringComparison.Ordinal);
            int run = tool.IndexOf("extraction.Run(fixture", StringComparison.Ordinal);
            Assert.True(gate > 0 && gate < attach && gate < run, "the TEST-ONLY gate runs before the attached reader is created");
            Assert.Matches(@"if \(refused != null\) \{ Console\.Error\.WriteLine\(refused\); return 64; \}", tool);
            Assert.Contains("if (fixture != null)", tool.Substring(0, gate));
        }
    }
}

namespace Ksd.P0.Tests
{
    /// <summary>R1-T3h item 4 (PM log 2026-12-30 00:10): a run that imported nothing says "No reactions imported: &lt;reason&gt;" and keeps the run details.</summary>
    public sealed partial class CI4_IsolatedCopyTests
    {
        [Fact]
        public void T3h_a_blocked_run_says_no_reactions_imported_and_keeps_the_details()
        {
            var live = Live(); live.Points.Clear();   // as native B4: nothing selected, nothing copied, no instance started
            var (r, _) = Run(live);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            var sum = r.Summary();
            Assert.StartsWith("No reactions imported: " + r.Reason, sum[0]);
            Assert.DoesNotContain(sum, l => l.Contains("Reactions read from a disposable copy"));
            Assert.Contains(sum, l => l.StartsWith("No separate ETABS instance was started."));
            Assert.DoesNotContain(sum, l => l.Contains("Copy closed without saving: NO"));
            Assert.Contains(sum, l => l.StartsWith("Mode: "));                 // run details kept
            Assert.Contains(sum, l => l.StartsWith("Copy: 0 files"));
        }

        [Fact]
        public void T3h_an_unidentified_instance_is_described_as_released_not_closed()
        {
            var (r, _) = Run(Live(), x => x.Session.ProcessId = null);
            var sum = r.Summary();
            Assert.StartsWith("No reactions imported: Copy instance could not be identified", sum[0]);
            Assert.Contains(sum, l => l.StartsWith("The separate ETABS instance could not be identified: KSD released it without closing it"));
        }

        [Fact]
        public void T3h_a_run_blocked_after_the_copy_was_opened_reports_the_close_and_a_pass_is_unchanged()
        {
            var (r, _) = Run(Live(), x => x.Session.ReportedPath = _model);   // G3 refusal on an identified instance
            var sum = r.Summary();
            Assert.StartsWith("No reactions imported: ", sum[0]);
            Assert.Contains(sum, l => l.StartsWith("Copy closed without saving: yes."));
            var (p, _) = Run(Live());
            Assert.Equal(Verdict.Pass, p.Verdict);
            Assert.StartsWith("Reactions read from a disposable copy (run ", p.Summary()[0]);
            Assert.Equal(p.Run.Describe(), p.Summary());
        }

        [Fact]
        public void T3h_the_tool_prints_and_writes_the_summary_not_the_bare_run_record()
        {
            var tool = ForbiddenEtabsApiAuditTests.StripComments(File.ReadAllText(Path.Combine(Repo.Root(), "tools/Ksd.Etabs.Extract/Program.cs")));
            Assert.DoesNotContain("result.Run.Describe()", tool);
            Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(tool, @"result\.Summary\(\)").Count);
        }
    }
}
