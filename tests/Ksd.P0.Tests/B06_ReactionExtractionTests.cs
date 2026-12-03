using System;
using System.IO;
using System.Linq;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Infrastructure.Fake;
using Ksd.Infrastructure.Local;
using Xunit;

namespace Ksd.P0.Tests
{
    /// <summary>
    /// Batch 06 STUB-BASED tests: reaction extraction inside the P0-01 protected session with the fake adapter.
    /// No ETABS is involved; these prove the orchestration and gates, not the CSI API.
    /// </summary>
    public sealed class B06_ReactionExtractionTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "ksd-b06-" + Guid.NewGuid().ToString("N"));
        private readonly string _fixture;

        public B06_ReactionExtractionTests()
        {
            Directory.CreateDirectory(_dir);
            _fixture = Path.Combine(_dir, "B06-F01.EDB");
            File.WriteAllBytes(_fixture, new byte[] { 9, 8, 7 });
        }

        public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

        private SourceIdentity Id(bool? locked = true) => new SourceIdentity("ETABS", "22.7.0", 22.7, _fixture, locked, "kN_m_C", DateTime.UtcNow);

        private static readonly bool[] Fixed = { true, true, true, true, true, true };

        private FakeSourceReader Reader(bool? locked = true)
        {
            var r = new FakeSourceReader().Then(Id(locked));
            r.Supports.Add(new SourceSupport("1", 0, 0, 0, Fixed, false));
            r.Supports.Add(new SourceSupport("2", 6, 0, 0, Fixed, false));
            r.Supports.Add(new SourceSupport("9", 3, 3, 3, new bool[6], false));   // free joint, not a support
            r.Combinations.Add(new SourceCombination("ULS1", SourceComboType.LinearAdditive, "0"));
            r.Combinations.Add(new SourceCombination("ENV", SourceComboType.Envelope, "1"));
            r.Rows.Add(new SourceReactionRow("1", "ULS1", "", 0, -10, 0, 2700, 0, -50, 0));
            r.Rows.Add(new SourceReactionRow("2", "ULS1", "", 0, 0, 0, 1500, 0, 0, 0));
            return r;
        }

        private ReactionExtractionResult Run(FakeSourceReader r, string[]? supports = null) =>
            new ReactionExtraction(r, new Sha256FileFingerprinter(), new FakeProcessObserver().Then(77), new FileIdentityResolver(), "stub")
                .Run(_fixture, supports);

        [Fact]
        public void Protected_extraction_returns_a_hashed_stub_snapshot()
        {
            var x = Run(Reader());
            Assert.Equal(Verdict.Pass, x.Verdict);
            Assert.Equal("stub", x.Snapshot!.Origin);
            Assert.Equal(2, x.Snapshot.Supports.Count);                     // only restrained joints
            Assert.Equal(2, x.Snapshot.Rows.Count);
            Assert.Equal(x.Snapshot.FileBefore!.Sha256, x.Snapshot.FileAfter!.Sha256);
            Assert.Contains("\"schema\": \"ksd.etabs-reactions/1\"", x.SnapshotJson);
            Assert.Contains("\"origin\": \"stub\"", x.SnapshotJson);
            Assert.Equal(64, x.SnapshotSha256!.Length);
            Assert.Equal(x.SnapshotSha256, ReactionSnapshotJson.Sha256(ReactionSnapshotJson.Serialize(x.Snapshot)));   // deterministic
            Assert.Contains(x.Protection.Log, l => l.Contains("output selection not changed"));
        }

        [Fact]
        public void Selected_supports_only_and_unknown_support_blocks()
        {
            var x = Run(Reader(), new[] { "1" });
            Assert.Single(x.Snapshot!.Supports);
            Assert.All(x.Snapshot.Rows, r => Assert.Equal("1", r.SupportName));
            var y = Run(Reader(), new[] { "9" });
            Assert.Equal(Verdict.Blocked, y.Verdict);
            Assert.Null(y.Snapshot);
            Assert.Contains("not restrained", y.Protection.PrimaryReason);
        }

        [Fact]
        public void Unlocked_model_read_failure_and_file_change_give_no_snapshot()
        {
            var unlocked = Run(Reader(locked: false));
            Assert.Equal(Verdict.Blocked, unlocked.Verdict);
            Assert.Null(unlocked.Snapshot);

            var r = Reader(); r.FailReads = "JointReact returned 1";
            var failed = Run(r);
            Assert.Equal(Verdict.Blocked, failed.Verdict);
            Assert.Null(failed.Snapshot);
            Assert.Contains("JointReact returned 1", failed.Protection.PrimaryReason);

            var w = Reader(); w.OnRead = () => File.AppendAllText(_fixture, "x");
            var changed = Run(w);
            Assert.Equal(Verdict.Fail, changed.Verdict);                    // demonstrated change during the read
            Assert.Null(changed.Snapshot);
        }
    }
}
