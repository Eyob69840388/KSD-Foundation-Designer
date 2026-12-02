using System;
using System.IO;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Persistence;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Ksd.Persistence.Tests
{
    /// <summary>D7: SQLite persistence (P1-01/P1-02): migrations, immutability, transactions, traceability.</summary>
    public sealed class D7_PersistenceTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "ksd-db-" + Guid.NewGuid().ToString("N"));
        private string Db => Path.Combine(_dir, "ksd.sqlite");
        private string Cs => $"Data Source={Db};Pooling=False";

        public D7_PersistenceTests() { Directory.CreateDirectory(_dir); }
        public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

        private static readonly CodeProfile Profile = EthEc2015.Seed();

        private (KsdStore Store, string Project, string Snapshot) Setup()
        {
            var s = new KsdStore(Cs);
            var p = s.CreateProject("Test project");
            var snap = s.AddSnapshot(p, "actions", "{\"supports\":[1,2]}");
            s.RegisterProfile(Profile);
            return (s, p, snap.Id);
        }

        // ------------------------------------------------------------------ migrations
        [Fact]
        public void Fresh_database_is_migrated_to_current_version_and_reopen_is_idempotent()
        {
            using (var s = new KsdStore(Cs)) Assert.Equal(KsdStore.CurrentSchemaVersion, s.SchemaVersion);
            using (var s = new KsdStore(Cs)) Assert.Equal(KsdStore.CurrentSchemaVersion, s.SchemaVersion);
        }

        [Fact]
        public void Altered_applied_migration_is_detected()
        {
            using (new KsdStore(Cs)) { }
            var tampered = new[] { new Migration(1, "initial schema", KsdStore.Migrations[0].Sql + "\n-- edited") };
            var ex = Assert.Throws<InvalidOperationException>(() => new KsdStore(Cs, tampered));
            Assert.Contains("checksum mismatch", ex.Message);
        }

        [Fact]
        public void Database_newer_than_build_is_rejected()
        {
            var plus = KsdStore.Migrations.Concat(new[] { new Migration(2, "future", "CREATE TABLE future_table (x INTEGER);") }).ToArray();
            using (var s = new KsdStore(Cs, plus)) Assert.Equal(2, s.SchemaVersion);
            Assert.Throws<InvalidOperationException>(() => new KsdStore(Cs));
        }

        [Fact]
        public void Failing_migration_rolls_back_completely()
        {
            using (new KsdStore(Cs)) { }
            var bad = KsdStore.Migrations.Concat(new[] { new Migration(2, "bad", "CREATE TABLE ok_part (x INTEGER); CREATE TABLE project (dup INTEGER);") }).ToArray();
            Assert.ThrowsAny<SqliteException>(() => new KsdStore(Cs, bad));
            using (var s = new KsdStore(Cs))
            {
                Assert.Equal(1, s.SchemaVersion);
                Assert.Throws<SqliteException>(() => s.ExecuteRaw("INSERT INTO ok_part VALUES (1)"));   // table was rolled back
            }
        }

        // ------------------------------------------------------------------ snapshots and change detection
        [Fact]
        public void Snapshots_are_content_addressed_and_changes_are_detected()
        {
            using var s = new KsdStore(Cs);
            var p = s.CreateProject("P");
            Assert.True(s.HasChanged(p, "actions", "A"));
            var a1 = s.AddSnapshot(p, "actions", "A");
            Assert.True(a1.IsNew);
            Assert.False(s.HasChanged(p, "actions", "A"));
            var a2 = s.AddSnapshot(p, "actions", "A");
            Assert.False(a2.IsNew);
            Assert.Equal(a1.Id, a2.Id);
            Assert.True(s.HasChanged(p, "actions", "B"));
            var b = s.AddSnapshot(p, "actions", "B");
            Assert.NotEqual(a1.Id, b.Id);
            Assert.Equal("A", s.GetSnapshotPayload(a1.Id, out var sha));
            Assert.Equal(a1.Sha256, sha);
        }

        [Fact]
        public void Snapshots_and_profiles_are_immutable_at_database_level()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                Assert.Throws<SqliteException>(() => s.ExecuteRaw($"UPDATE source_snapshot SET payload='x' WHERE id='{snap}'"));
                Assert.Throws<SqliteException>(() => s.ExecuteRaw($"DELETE FROM source_snapshot WHERE id='{snap}'"));
                Assert.Throws<SqliteException>(() => s.ExecuteRaw($"UPDATE code_profile SET version='x' WHERE hash='{Profile.Hash}'"));
                Assert.Throws<SqliteException>(() => s.ExecuteRaw($"DELETE FROM code_profile WHERE hash='{Profile.Hash}'"));
                s.RegisterProfile(Profile);   // idempotent
            }
        }

        [Fact]
        public void Snapshot_corruption_is_detected_on_read()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                s.ExecuteRaw("DROP TRIGGER snapshot_no_update");   // simulate out-of-band tampering
                s.ExecuteRaw($"UPDATE source_snapshot SET payload='tampered' WHERE id='{snap}'");
                Assert.Throws<InvalidOperationException>(() => s.GetSnapshotPayload(snap, out _));
            }
        }

        // ------------------------------------------------------------------ revisions, results, immutability
        [Fact]
        public void Revision_workflow_and_traceability()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var rev = s.CreateRevision(p, snap, Profile.Hash, "ksd-core 0.0.1-p0-01");
                s.AddResults(rev, new[]
                {
                    (CheckResult.Evaluate("SHEAR-X", 201.0, 234.1), "CES 149 §6.2.2"),
                    (CheckResult.Evaluate("PUNCH-FACE", 4.0, 3.5904, CheckBasis.Screening), "CES 149 §6.4.5(3)"),
                });
                var results = s.GetResults(rev);
                Assert.Equal(2, results.Count);
                Assert.Equal("PASS", results[0].Status);
                Assert.Equal(201.0 / 234.1, results[0].Utilization!.Value, 15);    // unrounded round trip
                Assert.Equal("FAIL", results[1].Status);
                Assert.Equal("Screening", results[1].Basis);

                var t = s.Trace(results[0].Id);
                Assert.Equal(snap, t.SnapshotId);
                Assert.Equal(Profile.Hash, t.ProfileHash);
                Assert.Equal("ETH-EC-2015", t.ProfileId);
                Assert.Equal("ksd-core 0.0.1-p0-01", t.EngineVersion);
                Assert.Equal(64, t.SnapshotSha256.Length);

                s.Approve(rev, "Product Owner");
                Assert.Equal("Approved", s.GetRevision(rev).Status);
            }
        }

        [Fact]
        public void Approved_revisions_and_results_are_immutable_and_history_is_preserved()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var r1 = s.CreateRevision(p, snap, Profile.Hash, "e1");
                s.AddResults(r1, new[] { (CheckResult.Evaluate("A", 1, 2), "c") });
                s.Approve(r1, "PO");

                Assert.Throws<SqliteException>(() => s.AddResults(r1, new[] { (CheckResult.Evaluate("B", 1, 2), "c") }));
                Assert.Throws<SqliteException>(() => s.ExecuteRaw($"UPDATE design_revision SET engine_version='x' WHERE id='{r1}'"));
                Assert.Throws<SqliteException>(() => s.ExecuteRaw($"DELETE FROM design_revision WHERE id='{r1}'"));
                Assert.Throws<SqliteException>(() => s.ExecuteRaw("UPDATE check_result SET status='PASS'"));
                Assert.Throws<SqliteException>(() => s.ExecuteRaw("DELETE FROM check_result"));
                Assert.Throws<InvalidOperationException>(() => s.Approve(r1, "PO"));

                var snap2 = s.AddSnapshot(p, "actions", "{\"supports\":[1,2,3]}").Id;
                var r2 = s.CreateRevision(p, snap2, Profile.Hash, "e2", parentId: r1);   // edit = descendant revision
                var hist = s.GetHistory(p);
                Assert.Equal(new[] { r1, r2 }, hist.Select(h => h.Id));
                Assert.Equal(r1, hist[1].ParentId);
                Assert.Equal("Approved", hist[0].Status);
                Assert.Single(s.GetResults(r1));
            }
        }

        [Fact]
        public void Draft_revision_permits_only_the_approval_transition()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var r = s.CreateRevision(p, snap, Profile.Hash, "e1");
                Assert.Throws<SqliteException>(() => s.ExecuteRaw($"UPDATE design_revision SET profile_hash='{new string('0', 64)}' WHERE id='{r}'"));
                Assert.Throws<SqliteException>(() => s.ExecuteRaw($"UPDATE design_revision SET status='Approved' WHERE id='{r}'"));   // approver missing (CHECK)
            }
        }

        [Fact]
        public void Transaction_failure_rolls_back_all_rows()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var r = s.CreateRevision(p, snap, Profile.Hash, "e1");
                Assert.Throws<SqliteException>(() => s.AddRawResults(r, new (string, string, double?)[]
                {
                    ("OK-1", "PASS", 0.5),
                    ("OK-2", "PASS", 0.7),
                    ("BAD", "MAYBE", 0.1),     // violates status CHECK
                }));
                Assert.Empty(s.GetResults(r));
                Assert.Throws<SqliteException>(() => s.AddRawResults(r, new (string, string, double?)[] { ("NEG", "FAIL", -1.0) }));
                Assert.Empty(s.GetResults(r));
            }
        }

        [Fact]
        public void Referential_integrity_is_enforced()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                Assert.Throws<SqliteException>(() => s.CreateRevision(p, "missing", Profile.Hash, "e"));
                Assert.Throws<SqliteException>(() => s.CreateRevision(p, snap, new string('a', 64), "e"));      // unknown profile
                var other = s.CreateProject("Other");
                Assert.Throws<SqliteException>(() => s.CreateRevision(other, snap, Profile.Hash, "e"));          // snapshot of another project
                var r = s.CreateRevision(p, snap, Profile.Hash, "e");
                var otherSnap = s.AddSnapshot(other, "actions", "x").Id;
                Assert.Throws<SqliteException>(() => s.CreateRevision(other, otherSnap, Profile.Hash, "e", parentId: r)); // parent of another project
                Assert.Throws<SqliteException>(() => s.CreateProject(""));
            }
        }

        [Fact]
        public void Data_survives_reopen()
        {
            string rev;
            var (s, p, snap) = Setup();
            using (s)
            {
                rev = s.CreateRevision(p, snap, Profile.Hash, "e1");
                s.AddResults(rev, new[] { (CheckResult.Evaluate("A", 0.999999, 1.0), "c") });
            }
            using var s2 = new KsdStore(Cs);
            var res = s2.GetResults(rev).Single();
            Assert.Equal("PASS", res.Status);
            Assert.Equal(0.999999, res.Utilization!.Value);
        }
    }
}
