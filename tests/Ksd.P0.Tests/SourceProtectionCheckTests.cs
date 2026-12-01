using System;
using System.IO;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Infrastructure.Fake;
using Ksd.Infrastructure.Local;
using Xunit;

namespace Ksd.P0.Tests
{
    /// <summary>Contract tests of the P0-01 source-protection check using the fake adapter (FD-04 T19, T42).</summary>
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

        private SourceIdentity Id(string? path = null, bool? locked = true, string units = "kN_m_C", string version = "22.7.0") =>
            new SourceIdentity("ETABS", version, 22.7, path ?? _fixture, locked, units, DateTime.UtcNow);

        private SourceProtectionReport Run(FakeSourceReader reader, FakeProcessObserver? procs = null) =>
            new SourceProtectionCheck(reader, new Sha256FileFingerprinter(), procs ?? new FakeProcessObserver().Then(4242))
                .Run(_fixture);

        [Fact]
        public void Unchanged_fixture_and_state_passes()
        {
            var reader = new FakeSourceReader().Then(Id()).Then(Id());
            var r = Run(reader);
            Assert.Equal(Verdict.Pass, r.Verdict);
            Assert.Equal(r.FingerprintBefore!.Sha256, r.FingerprintAfter!.Sha256);
            Assert.Equal(1, reader.DetachCalls);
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

        [Fact]
        public void Lock_state_change_fails()
        {
            var r = Run(new FakeSourceReader().Then(Id(locked: true)).Then(Id(locked: false)));
            Assert.Equal(Verdict.Fail, r.Verdict);
            Assert.Contains("IsLocked", r.Summary);
        }

        [Fact]
        public void Display_units_change_fails()
        {
            var r = Run(new FakeSourceReader().Then(Id(units: "kN_m_C")).Then(Id(units: "N_mm_C")));
            Assert.Equal(Verdict.Fail, r.Verdict);
            Assert.Contains("PresentUnits", r.Summary);
        }

        [Fact]
        public void Wrong_model_attached_is_blocked_without_second_read()
        {
            var reader = new FakeSourceReader().Then(Id(path: @"C:\Projects\RealBuilding.EDB"));
            var r = Run(reader);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Equal(1, reader.IdentifyCalls);   // aborted immediately
            Assert.Equal(1, reader.DetachCalls);     // still detaches
        }

        [Fact]
        public void Unsaved_model_is_blocked()
        {
            var r = Run(new FakeSourceReader().Then(new SourceIdentity("ETABS", "22.7.0", 22.7, null, false, "kN_m_C", DateTime.UtcNow)));
            Assert.Equal(Verdict.Blocked, r.Verdict);
        }

        [Fact]
        public void Attach_failure_is_blocked()
        {
            var reader = new FakeSourceReader(OperationResult<bool>.Failure("No running ETABS instance.", "etabs-attach", true));
            var r = Run(reader);
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Equal(0, reader.IdentifyCalls);
        }

        [Fact]
        public void Identify_api_failure_is_blocked_and_surfaces_return_code()
        {
            var r = Run(new FakeSourceReader().ThenFailure("GetVersion returned non-zero."));
            Assert.Equal(Verdict.Blocked, r.Verdict);
            Assert.Contains("rc=1", r.Summary);
        }

        [Fact]
        public void Process_started_or_terminated_during_check_fails()
        {
            var procs = new FakeProcessObserver().Then(4242).Then(4242, 5151);
            var r = Run(new FakeSourceReader().Then(Id()).Then(Id()), procs);
            Assert.Equal(Verdict.Fail, r.Verdict);
            Assert.Contains("process set changed", r.Summary);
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
        public void Path_comparison_is_case_and_separator_insensitive()
        {
            Assert.True(SourceProtectionCheck.SamePath(@"D:\KSD\Fixture.EDB", "d:/ksd/fixture.edb"));
            Assert.False(SourceProtectionCheck.SamePath(@"D:\KSD\Fixture.EDB", @"D:\KSD\Other.EDB"));
            Assert.False(SourceProtectionCheck.SamePath(null, @"D:\KSD\Fixture.EDB"));
        }

        [Fact]
        public void Evidence_json_contains_verdict_and_hashes()
        {
            var r = Run(new FakeSourceReader().Then(Id()).Then(Id()));
            var json = EvidenceJson.Serialize(r, new System.Collections.Generic.Dictionary<string, string?> { ["machineName"] = "TEST" });
            Assert.Contains("\"verdict\": \"PASS\"", json);
            Assert.Contains(r.FingerprintBefore!.Sha256, json);
            Assert.Contains("\"isLocked\": true", json);
        }
    }

    public sealed class FingerprintTests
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
    }
}
