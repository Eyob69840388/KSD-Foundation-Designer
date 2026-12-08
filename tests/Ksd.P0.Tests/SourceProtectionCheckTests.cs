using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Infrastructure.Fake;
using Ksd.Infrastructure.Local;
using Xunit;

namespace Ksd.P0.Tests
{
    /// <summary>
    /// Contract tests of the P0-01 source-protection check with the fake adapter (FD-04 T19, T42),
    /// including regressions for PM review #4 findings F1–F6 (tagged in test names).
    /// </summary>
    public sealed class SourceProtectionCheckTests : IDisposable
    {
        private readonly string _dir;
        private readonly string _fixture;

        public SourceProtectionCheckTests()
        {
            _dir = Path.Combine(Path.GetTempPath(), "ksd-p0-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _fixture = Path.Combine(_dir, "P0-01-fixture.EDB");
            File.WriteAllBytes(_fixture, new byte[] { 1, 2, 3, 4, 5 });
        }

        public void Dispose()
        {
            try { Directory.Delete(_dir, true); } catch (IOException) { }
        }

        private SourceIdentity Id(string? path = null, bool? locked = true, string units = "kN_m_C",
            string version = "22.7.0", double versionNumber = 22.7) =>
            new SourceIdentity("ETABS", version, versionNumber, path ?? _fixture, locked, units, DateTime.UtcNow);

        private SourceProtectionReport Run(FakeSourceReader reader, FakeProcessObserver? procs = null,
            IFileIdentityResolver? resolver = null, string? fixture = null) =>
            new SourceProtectionCheck(reader, new Sha256FileFingerprinter(),
                    procs ?? new FakeProcessObserver().Then(4242), resolver ?? new FileIdentityResolver())
                .Run(fixture ?? _fixture);

        // ------------------------------------------------------------------ baseline behaviour
        [Fact]
        public void Unchanged_fixture_and_state_passes_with_narrowed_claim()
        {
            var reader = new FakeSourceReader().Then(Id()).Then(Id());
            var r = Run(reader);
            Assert.Equal(Verdict.Pass, r.Verdict);
            Assert.Equal(r.FingerprintBefore!.Sha256, r.FingerprintAfter!.Sha256);
            Assert.Equal(1, reader.DetachCalls);
            Assert.Empty(r.MissingEvidence);
            Assert.Contains("NOT covered", r.Summary);                           // F5 narrowed claim
            Assert.StartsWith("NOT VERIFIED", r.ResultsAvailability);            // F1 lock != results
        }

        [Fact]
        public void Modified_fixture_file_fails()
        {
            var reader = new FakeSourceReader().Then(Id()).Then(Id());
            int calls = 0;
            reader.OnIdentify = () => { if (++calls == 2) File.AppendAllText(_fixture, "x"); };
            var r = Run(reader);
            Assert.Equal(Verdict.Fail, r.Verdict);
            Assert.Contains("content changed", r.Summary);
        }

        [Theory]
        [InlineData("IsLocked")]
        [InlineData("PresentUnits")]
        [InlineData("VersionNumber")]
        public void Selected_metadata_change_fails(string field)
        {
            var second = field switch
            {
                "IsLocked" => Id(locked: false),
                "PresentUnits" => Id(units: "N_mm_C"),
                _ => Id(versionNumber: 22.5),
            };
            var r = Run(new FakeSourceReader().Then(Id()).Then(second));
            Assert.Equal(Verdict.Fail, r.Verdict);
            Assert.Contains(field, r.Summary);
        }

        [Fact]
        public void Identify_api_failure_is_blocked_and_surfaces_return_code()
        {
            var r = Run(new FakeSourceReader().ThenFailure("GetVersion returned non-zero."));
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("rc=1", r.Summary);
        }

        [Fact]
        public void Missing_fixture_is_blocked_before_attach()
        {
            File.Delete(_fixture);
            var reader = new FakeSourceReader().Then(Id());
            var r = Run(reader);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Equal(0, reader.AttachCalls);
        }

        [Fact]
        public void Evidence_json_contains_verdict_hashes_scope_and_identities()
        {
            var r = Run(new FakeSourceReader().Then(Id()).Then(Id()));
            var json = EvidenceJson.Serialize(r, new Dictionary<string, string?> { ["machineName"] = "TEST" });
            Assert.Contains("\"verdict\": \"PASS\"", json);
            Assert.Contains(r.FingerprintBefore!.Sha256, json);
            Assert.Contains("\"isLocked\": true", json);
            Assert.Contains("\"claimScope\"", json);
            Assert.Contains("\"resultsAvailability\"", json);
            Assert.Contains("\"identityKey\"", json);
            Assert.Contains("\"declaredIdentity\"", json);
            Assert.Contains("\"missingEvidence\": []", json);
        }

        // ------------------------------------------------------------------ F1 locked fixture gate
        [Fact]
        public void F1_unlocked_fixture_is_blocked_not_passed()
        {
            var reader = new FakeSourceReader().Then(Id(locked: false)).Then(Id(locked: false));
            var r = Run(reader);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("not locked", r.PrimaryReason);
            Assert.Equal(1, reader.IdentifyCalls);        // no second read once the gate fails
            Assert.NotNull(r.FingerprintAfter);           // post-evidence still captured
        }

        [Fact]
        public void F1_unknown_lock_state_is_blocked()
        {
            var r = Run(new FakeSourceReader().Then(Id(locked: null)));
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("lock state unknown", r.PrimaryReason);
        }

        // ------------------------------------------------------------------ F2 evidence on failure paths
        [Fact]
        public void F2_attach_failure_still_records_post_evidence_and_detaches()
        {
            var reader = new FakeSourceReader(OperationResult<bool>.Failure("No running ETABS instance.", "etabs-attach", true));
            var r = Run(reader);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Equal(0, reader.IdentifyCalls);
            Assert.Equal(1, reader.DetachCalls);
            Assert.NotNull(r.FingerprintBefore);
            Assert.NotNull(r.FingerprintAfter);
            Assert.NotEmpty(r.ProcessesAfter);
            Assert.Contains("Attach to running instance failed", r.PrimaryReason);
            Assert.Contains("model identity (first read)", r.MissingEvidence);
        }

        [Fact]
        public void F2_identify_failure_preserves_primary_reason_and_captures_post_evidence()
        {
            var reader = new FakeSourceReader().ThenFailure("GetModelFilename failed");
            var r = Run(reader);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("Identify failed", r.PrimaryReason);
            Assert.NotNull(r.FingerprintAfter);
            Assert.Equal(1, reader.DetachCalls);
        }

        [Fact]
        public void F2_log_snapshot_includes_detach_and_post_observation()
        {
            var r = Run(new FakeSourceReader(OperationResult<bool>.Failure("x", "etabs-attach")));
            Assert.Contains(r.Log, l => l.StartsWith("Detached"));
            Assert.Contains(r.Log, l => l.StartsWith("Fixture SHA-256 after"));
            Assert.Contains(r.Log, l => l.StartsWith("ETABS processes after"));
        }

        [Fact]
        public void F2_unexpected_exception_is_contained_blocked_and_detached()
        {
            var reader = new FakeSourceReader().Then(Id());
            reader.ThrowOnIdentify = new InvalidOperationException("RPC server unavailable");
            var r = Run(reader);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("InvalidOperationException", r.PrimaryReason);
            Assert.Equal(1, reader.DetachCalls);
            Assert.NotNull(r.FingerprintAfter);
        }

        [Fact]
        public void F2_detach_exception_is_recorded_and_prevents_pass()
        {
            var reader = new FakeSourceReader().Then(Id()).Then(Id());
            reader.ThrowOnDetach = new InvalidCastException("RCW already released");
            var r = Run(reader);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains(r.SecondaryFindings, f => f.Contains("Detach raised"));
        }

        [Fact]
        public void F2_demonstrated_change_after_an_early_block_escalates_to_fail_and_keeps_primary()
        {
            var reader = new FakeSourceReader().Then(Id(locked: false));
            reader.OnIdentify = () => File.AppendAllText(_fixture, "x");   // file altered during session
            var r = Run(reader);
            Assert.Equal(Verdict.Fail, r.Verdict);
            Assert.Contains("content changed", r.PrimaryReason);
            Assert.Contains(r.SecondaryFindings, f => f.StartsWith("Earlier blocking reason") && f.Contains("not locked"));
        }

        // ------------------------------------------------------------------ F4 canonical identity / instances
        [Fact]
        public void F4_relative_fixture_path_is_blocked_before_attach()
        {
            var reader = new FakeSourceReader().Then(Id());
            var r = Run(reader, fixture: "P0-01-fixture.EDB");
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Equal(0, reader.AttachCalls);
            Assert.Contains("absolute", r.PrimaryReason);
        }

        [Fact]
        public void F4_wrong_model_is_blocked_without_second_read()
        {
            var other = Path.Combine(_dir, "RealBuilding.EDB");
            File.WriteAllBytes(other, new byte[] { 9 });
            var reader = new FakeSourceReader().Then(Id(path: other));
            var r = Run(reader);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Equal(1, reader.IdentifyCalls);
            Assert.Equal(1, reader.DetachCalls);
            Assert.Contains("is not the declared fixture", r.PrimaryReason);
        }

        [Fact]
        public void F4_unsaved_or_unresolvable_model_path_is_blocked()
        {
            var r1 = Run(new FakeSourceReader().Then(new SourceIdentity("ETABS", "22.7.0", 22.7, null, true, "kN_m_C", DateTime.UtcNow)));
            Assert.Equal(Verdict.Blocked, r1.Verdict);
            var r2 = Run(new FakeSourceReader().Then(Id(path: Path.Combine(_dir, "missing.EDB"))));
            Assert.Equal(Verdict.Blocked, r2.Verdict);
            Assert.Contains("could not be resolved", r2.PrimaryReason);
        }

        [Fact]
        public void F4_alias_to_same_physical_file_is_accepted_via_file_id()
        {
            // Simulates D:\KSD\fixture.EDB opened in ETABS as Z:\fixture.EDB (subst/mapped drive).
            const string declared = @"D:\KSD\fixture.EDB", alias = @"Z:\fixture.EDB";
            var resolver = new FakeFileIdentityResolver()
                .Map(declared, @"D:\KSD\fixture.EDB", "1A2B3C4D", "0001000000001234")
                .Map(alias, @"D:\KSD\fixture.EDB", "1A2B3C4D", "0001000000001234");
            var check = new SourceProtectionCheck(new FakeSourceReader().Then(Id(path: alias)).Then(Id(path: alias)),
                new StaticFingerprinter(), new FakeProcessObserver().Then(4242), resolver);
            Assert.Equal(Verdict.Pass, check.Run(declared).Verdict);
        }

        [Fact]
        public void F4_same_looking_path_but_different_file_id_is_blocked()
        {
            const string declared = @"D:\KSD\fixture.EDB", model = @"D:\KSD\.\fixture.EDB";
            var resolver = new FakeFileIdentityResolver()
                .Map(declared, @"D:\KSD\fixture.EDB", "1A2B3C4D", "0001000000001234")
                .Map(model, @"D:\KSD\fixture.EDB", "1A2B3C4D", "0001000000009999");   // e.g. replaced file
            var check = new SourceProtectionCheck(new FakeSourceReader().Then(Id(path: model)),
                new StaticFingerprinter(), new FakeProcessObserver().Then(4242), resolver);
            var r = check.Run(declared);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("is not the declared fixture", r.PrimaryReason);
        }

        [Fact]
        public void F4_symbolic_link_fixture_is_refused_on_portable_resolver()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return; // Windows path uses final-path resolution
            var link = Path.Combine(_dir, "link.EDB");
            File.CreateSymbolicLink(link, _fixture);
            var reader = new FakeSourceReader().Then(Id(path: link));
            var r = Run(reader, fixture: link);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Equal(0, reader.AttachCalls);
            Assert.Contains("symbolic link", r.PrimaryReason);
        }

        [Fact]
        public void F4_multiple_etabs_instances_are_blocked_without_attach()
        {
            var reader = new FakeSourceReader().Then(Id());
            var r = Run(reader, new FakeProcessObserver().Then(4242, 5151));
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Equal(0, reader.AttachCalls);
            Assert.Contains("ambiguous", r.PrimaryReason);
        }

        // Batch 11A-C1 (Windows rerun): --etabs-pid selects one instance; other running instances must not block it.
        [Fact]
        public void C1_selected_pid_among_several_instances_attaches_and_tracks_only_that_process()
        {
            var reader = new FakeSourceReader().Then(Id()).Then(Id());
            var r = new SourceProtectionCheck(reader, new Sha256FileFingerprinter(),
                new FakeProcessObserver().Then(4242, 5151, 6161), new FileIdentityResolver(), selectedProcessId: 5151).Run(_fixture);
            Assert.Equal(Verdict.Pass, r.Verdict);
            Assert.Equal(1, reader.AttachCalls);
            Assert.Contains(r.Log, l => l.Contains("Operator-selected ETABS process") && l.Contains("2 other instance(s)"));
            Assert.Contains(r.Log, l => l.StartsWith("Adapter after attach: "));       // attach method recorded in evidence
        }

        [Fact]
        public void C1_selected_pid_not_running_is_blocked_without_attach()
        {
            var reader = new FakeSourceReader().Then(Id());
            var r = new SourceProtectionCheck(reader, new Sha256FileFingerprinter(),
                new FakeProcessObserver().Then(4242, 5151), new FileIdentityResolver(), selectedProcessId: 7777).Run(_fixture);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Equal(0, reader.AttachCalls);
            Assert.Contains("PID 7777", r.PrimaryReason);
            Assert.Contains("4242, 5151", r.PrimaryReason);
        }

        [Fact]
        public void C1_selected_pid_restarted_during_check_fails()
        {
            var reader = new FakeSourceReader().Then(Id()).Then(Id());
            var procs = new FakeProcessObserver()
                .Then(new ProcessObservation(4242, "ETABS", FakeProcessObserver.EtabsPath, new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds(4242)),
                      new ProcessObservation(5151, "ETABS", FakeProcessObserver.EtabsPath, new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds(5151)))
                .Then(new ProcessObservation(4242, "ETABS", FakeProcessObserver.EtabsPath, new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds(4242)),
                      FakeProcessObserver.Restarted(5151));
            var r = new SourceProtectionCheck(reader, new Sha256FileFingerprinter(), procs, new FileIdentityResolver(), selectedProcessId: 5151).Run(_fixture);
            Assert.Equal(Verdict.Fail, r.Verdict);
            Assert.Contains("no longer running with the same identity", r.PrimaryReason);
        }

        [Fact]
        public void F4_no_running_instance_is_blocked_without_attach()
        {
            var reader = new FakeSourceReader().Then(Id());
            var r = Run(reader, new FakeProcessObserver().Then(Array.Empty<int>()));
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Equal(0, reader.AttachCalls);
        }

        // ------------------------------------------------------------------ F6 process identity
        [Fact]
        public void F6_restart_with_reused_pid_fails()
        {
            var procs = new FakeProcessObserver().Then(4242).Then(FakeProcessObserver.Restarted(4242));
            var r = Run(new FakeSourceReader().Then(Id()).Then(Id()), procs);
            Assert.Equal(Verdict.Fail, r.Verdict);
            Assert.Contains("terminated or restarted", r.PrimaryReason);
        }

        [Fact]
        public void F6_attached_instance_disappearing_fails()
        {
            var procs = new FakeProcessObserver().Then(4242).Then(Array.Empty<int>());
            var r = Run(new FakeSourceReader().Then(Id()).Then(Id()), procs);
            Assert.Equal(Verdict.Fail, r.Verdict);
        }

        [Fact]
        public void F6_unrelated_new_instance_makes_result_blocked_not_pass()
        {
            var procs = new FakeProcessObserver().Then(4242).Then(4242, 5151);
            var r = Run(new FakeSourceReader().Then(Id()).Then(Id()), procs);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains(r.SecondaryFindings, f => f.Contains("not controlled"));
        }

        [Fact]
        public void F6_incomplete_process_identity_is_blocked_without_attach()
        {
            var reader = new FakeSourceReader().Then(Id());
            var r = Run(reader, new FakeProcessObserver().Then(FakeProcessObserver.Unreadable(4242)));
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Equal(0, reader.AttachCalls);
            Assert.Contains("identity incomplete", r.PrimaryReason);
        }

        [Fact]
        public void F6_identity_key_distinguishes_pid_reuse()
        {
            var a = new FakeProcessObserver().Then(4242).FindProgramProcesses()[0];
            var b = FakeProcessObserver.Restarted(4242);
            Assert.Equal(a.ProcessId, b.ProcessId);
            Assert.NotEqual(a.IdentityKey, b.IdentityKey);
        }

        // ------------------------------------------------------------------ batch-01 QA regressions
        [Fact]
        public void QA_identity_with_file_id_on_one_side_only_fails_closed()
        {
            var withId = new FileIdentity("a", @"D:\KSD\fixture.EDB", "win32-file-id", "1A2B3C4D", "0001");
            var pathOnly = new FileIdentity("b", @"D:\KSD\fixture.EDB", "canonical-path", null, null);
            Assert.False(withId.SameFileAs(pathOnly));
            Assert.False(pathOnly.SameFileAs(withId));
        }

        [Fact]
        public void QA_mixed_identity_methods_block_the_check()
        {
            const string declared = @"D:\KSD\fixture.EDB";
            var resolver = new DelegateResolver(p => p == declared
                ? new FileIdentity(p, declared, "win32-file-id", "1A2B3C4D", "0001")
                : new FileIdentity(p, declared, "canonical-path", null, null));
            var reader = new FakeSourceReader().Then(Id(path: @"D:\KSD\.\fixture.EDB"));
            var r = new SourceProtectionCheck(reader, new StaticFingerprinter(), new FakeProcessObserver().Then(4242), resolver).Run(declared);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("Identity methods differ", r.PrimaryReason);
            Assert.Equal(1, reader.IdentifyCalls);
        }

        [Fact]
        public void QA_fingerprinter_exception_after_session_is_recorded_not_escaped()
        {
            var fp = new ThrowingFingerprinter(throwOnCall: 2);
            var r = new SourceProtectionCheck(new FakeSourceReader().Then(Id()).Then(Id()), fp,
                new FakeProcessObserver().Then(4242), new FileIdentityResolver()).Run(_fixture);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("fixture SHA-256 after", r.MissingEvidence);
            Assert.Contains(r.Log, l => l.Contains("fingerprint (after) failed") && l.Contains("InvalidOperationException"));
        }

        [Fact]
        public void QA_process_observer_exception_after_session_is_recorded_not_escaped()
        {
            var procs = new ThrowingProcessObserver(throwOnCall: 2);
            var reader = new FakeSourceReader().Then(Id()).Then(Id());
            var r = new SourceProtectionCheck(reader, new Sha256FileFingerprinter(), procs, new FileIdentityResolver()).Run(_fixture);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("ETABS process observation (after)", r.MissingEvidence);
            Assert.NotNull(r.FingerprintAfter);
            Assert.Equal(1, reader.DetachCalls);
        }

        [Fact]
        public void QA_process_observer_exception_before_session_blocks_without_attach()
        {
            var reader = new FakeSourceReader().Then(Id());
            var r = new SourceProtectionCheck(reader, new Sha256FileFingerprinter(), new ThrowingProcessObserver(throwOnCall: 1),
                new FileIdentityResolver()).Run(_fixture);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Equal(0, reader.AttachCalls);
            Assert.Contains("ETABS process observation (before)", r.MissingEvidence);
        }

        [Fact]
        public void QA_resolver_exception_is_recorded_and_blocks()
        {
            var reader = new FakeSourceReader().Then(Id());
            var r = new SourceProtectionCheck(reader, new Sha256FileFingerprinter(), new FakeProcessObserver().Then(4242),
                new DelegateResolver(_ => throw new NotSupportedException("boom"))).Run(_fixture);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("NotSupportedException", r.PrimaryReason);
            Assert.Equal(0, reader.AttachCalls);
        }

        private sealed class DelegateResolver : IFileIdentityResolver
        {
            private readonly Func<string, FileIdentity> _f;
            public DelegateResolver(Func<string, FileIdentity> f) { _f = f; }
            public OperationResult<FileIdentity> Resolve(string path) => OperationResult<FileIdentity>.Success(_f(path));
        }

        private sealed class ThrowingFingerprinter : IFileFingerprinter
        {
            private readonly int _throwOn; private int _n;
            private readonly Sha256FileFingerprinter _inner = new Sha256FileFingerprinter();
            public ThrowingFingerprinter(int throwOnCall) { _throwOn = throwOnCall; }
            public OperationResult<FileFingerprint> Fingerprint(string path) =>
                ++_n == _throwOn ? throw new InvalidOperationException("disk vanished") : _inner.Fingerprint(path);
        }

        private sealed class ThrowingProcessObserver : IProcessObserver
        {
            private readonly int _throwOn; private int _n;
            private readonly FakeProcessObserver _inner = new FakeProcessObserver().Then(4242);
            public ThrowingProcessObserver(int throwOnCall) { _throwOn = throwOnCall; }
            public IReadOnlyList<ProcessObservation> FindProgramProcesses() =>
                ++_n == _throwOn ? throw new System.ComponentModel.Win32Exception(5, "Access is denied") : _inner.FindProgramProcesses();
        }

        [Theory]
        [InlineData(@"C:\a\b.EDB", true)]
        [InlineData(@"\\server\share\b.EDB", true)]
        [InlineData("b.EDB", false)]
        [InlineData(@"a\b.EDB", false)]
        [InlineData("", false)]
        public void Absolute_path_rule(string path, bool expected) =>
            Assert.Equal(expected, SourceProtectionCheck.IsAbsolute(path));

        /// <summary>Fingerprinter returning a constant (for tests whose paths are synthetic Windows paths).</summary>
        private sealed class StaticFingerprinter : IFileFingerprinter
        {
            public OperationResult<FileFingerprint> Fingerprint(string path) =>
                OperationResult<FileFingerprint>.Success(new FileFingerprint(path, 5, new string('a', 64), DateTime.UnixEpoch));
        }
    }

    public sealed class FingerprintAndIdentityTests
    {
        [Fact]
        public void Sha256_matches_known_vector()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, "abc");
                var fp = new Sha256FileFingerprinter().Fingerprint(path);
                Assert.True(fp.IsSuccess);
                Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", fp.Value!.Sha256);
                Assert.Equal(3, fp.Value.Length);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void File_open_for_writing_by_another_handle_can_still_be_hashed()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, "abc");
                using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    var fp = new Sha256FileFingerprinter().Fingerprint(path);
                    Assert.True(fp.IsSuccess, fp.ToString());
                }
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void Missing_file_is_a_typed_failure()
        {
            var fp = new Sha256FileFingerprinter().Fingerprint(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".EDB"));
            Assert.False(fp.IsSuccess);
            Assert.Equal("fixture", fp.AffectedScope);
        }

        [Fact]
        public void Portable_resolver_canonicalises_dot_segments()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ksd-id-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(dir, "sub"));
            var file = Path.Combine(dir, "f.EDB");
            File.WriteAllText(file, "x");
            try
            {
                var res = new FileIdentityResolver();
                var a = res.Resolve(file);
                var b = res.Resolve(Path.Combine(dir, "sub", "..", "f.EDB"));
                Assert.True(a.IsSuccess && b.IsSuccess);
                Assert.True(a.Value!.SameFileAs(b.Value!));
            }
            finally { Directory.Delete(dir, true); }
        }

        [Fact]
        public void System_process_observer_returns_complete_identity_for_a_live_process()
        {
            using var self = System.Diagnostics.Process.GetCurrentProcess();
            var seen = new SystemProcessObserver(self.ProcessName).FindProgramProcesses();
            var me = Assert.Single(seen, p => p.ProcessId == self.Id);
            Assert.True(me.IdentityComplete, me.IdentityKey);
            Assert.Equal(me.IdentityKey, new SystemProcessObserver(self.ProcessName).FindProgramProcesses()
                .Single(p => p.ProcessId == self.Id).IdentityKey);   // stable across observations
        }

        [Fact]
        public void File_id_comparison_takes_precedence_over_path()
        {
            var x = new FileIdentity("a", @"C:\a.EDB", "win32-file-id", "0001", "AA");
            var y = new FileIdentity("b", @"C:\other.EDB", "win32-file-id", "0001", "AA");   // hard link
            var z = new FileIdentity("c", @"C:\a.EDB", "win32-file-id", "0001", "BB");       // replaced file
            Assert.True(x.SameFileAs(y));
            Assert.False(x.SameFileAs(z));
        }
    }
}
