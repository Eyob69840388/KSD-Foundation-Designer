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

        // Test-only registry (custom registries can only be constructed in test assemblies).
        private static readonly CheckDefinitionRegistry TestRegistry = new CheckDefinitionRegistry("TEST-REG-1", new[]
        {
            new CheckDefinition("SHEAR-X", "CES 149 §6.2.2", new[] { "P03", "P07", "P08" }),
            new CheckDefinition("PUNCH-FACE", "CES 149 §6.4.5(3)", new[] { "P03", "P10" }),
            new CheckDefinition("STEEL-GRADE", "Project default", new[] { "P05" }),
            new CheckDefinition("COVER", "Project default", new[] { "P05" }),
        }, new[] { new MandatoryCheckSet("TEST-SET", new[] { "STEEL-GRADE", "COVER" }, "test") });

        /// <summary>Raw SQL on a SEPARATE connection: test-only tampering capability (not part of the production API).</summary>
        private int Raw(string sql)
        {
            using var cn = new SqliteConnection(Cs);
            cn.Open();
            using (var p = cn.CreateCommand()) { p.CommandText = "PRAGMA foreign_keys = ON;"; p.ExecuteNonQuery(); }
            using var c = cn.CreateCommand();
            c.CommandText = sql;
            return c.ExecuteNonQuery();
        }

        private (KsdStore Store, string Project, string Snapshot) Setup()
        {
            var s = new KsdStore(Cs, null, TestRegistry);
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
            Assert.Equal(5, KsdStore.CurrentSchemaVersion);
        }

        [Fact]
        public void Version_1_database_upgrades_to_version_2()
        {
            using (var s = new KsdStore(Cs, new[] { KsdStore.Migrations[0] })) Assert.Equal(1, s.SchemaVersion);
            using (var s = new KsdStore(Cs)) Assert.Equal(5, s.SchemaVersion);
        }

        [Fact]
        public void Altered_applied_migration_is_detected()
        {
            using (new KsdStore(Cs)) { }
            var tampered = new[] { new Migration(1, "initial schema", KsdStore.Migrations[0].Sql + "\n-- edited"), KsdStore.Migrations[1], KsdStore.Migrations[2], KsdStore.Migrations[3], KsdStore.Migrations[4] };
            var ex = Assert.Throws<InvalidOperationException>(() => new KsdStore(Cs, tampered));
            Assert.Contains("checksum mismatch", ex.Message);
        }

        [Fact]
        public void Database_newer_than_build_is_rejected()
        {
            var plus = KsdStore.Migrations.Concat(new[] { new Migration(6, "future", "CREATE TABLE future_table (x INTEGER);") }).ToArray();
            using (var s = new KsdStore(Cs, plus)) Assert.Equal(6, s.SchemaVersion);
            Assert.Throws<InvalidOperationException>(() => new KsdStore(Cs));
        }

        [Fact]
        public void Failing_migration_rolls_back_completely()
        {
            using (new KsdStore(Cs)) { }
            var bad = KsdStore.Migrations.Concat(new[] { new Migration(6, "bad", "CREATE TABLE ok_part (x INTEGER); CREATE TABLE project (dup INTEGER);") }).ToArray();
            Assert.ThrowsAny<SqliteException>(() => new KsdStore(Cs, bad));
            using (var s = new KsdStore(Cs)) Assert.Equal(5, s.SchemaVersion);
            Assert.Throws<SqliteException>(() => Raw("INSERT INTO ok_part VALUES (1)"));   // table was rolled back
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
            Assert.Equal("A", s.GetSnapshotPayload(a1.Id, out var sha));
            Assert.Equal(a1.Sha256, sha);
        }

        [Fact]
        public void A_B_A_sequence_tracks_the_current_input_and_keeps_deduplication()
        {
            using var s = new KsdStore(Cs);
            var p = s.CreateProject("P");
            var a = s.AddSnapshot(p, "actions", "A");
            var b = s.AddSnapshot(p, "actions", "B");
            Assert.Equal(b.Id, s.GetCurrentSnapshotId(p, "actions"));
            var a2 = s.AddSnapshot(p, "actions", "A");               // back to A
            Assert.False(a2.IsNew);                                   // immutable content deduplicated
            Assert.Equal(a.Id, a2.Id);
            Assert.Equal(a.Id, s.GetCurrentSnapshotId(p, "actions")); // current state is A again
            Assert.False(s.HasChanged(p, "actions", "A"));            // was wrongly "changed" before the fix
            Assert.True(s.HasChanged(p, "actions", "B"));
            Assert.Equal(new[] { a.Id, b.Id, a.Id }, s.GetInputHistory(p, "actions"));
            s.AddSnapshot(p, "actions", "A");                         // no-op re-add does not add history
            Assert.Equal(3, s.GetInputHistory(p, "actions").Count);
        }

        [Fact]
        public void Snapshots_and_profiles_are_immutable_at_database_level()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                Assert.Throws<SqliteException>(() => Raw($"UPDATE source_snapshot SET payload='x' WHERE id='{snap}'"));
                Assert.Throws<SqliteException>(() => Raw($"DELETE FROM source_snapshot WHERE id='{snap}'"));
                Assert.Throws<SqliteException>(() => Raw($"UPDATE code_profile SET version='x' WHERE hash='{Profile.Hash}'"));
                Assert.Throws<SqliteException>(() => Raw($"DELETE FROM code_profile WHERE hash='{Profile.Hash}'"));
                Assert.Throws<SqliteException>(() => Raw("UPDATE input_state_history SET kind='x'"));
                Assert.Throws<SqliteException>(() => Raw("DELETE FROM input_state_history"));
                s.RegisterProfile(Profile);   // idempotent
            }
        }

        [Fact]
        public void Insert_or_replace_cannot_bypass_immutability()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var rev = s.CreateRevision(p, snap, Profile.Hash, "e1");
                s.AddResults(rev, Profile, new[] { CheckResult.Evaluate("STEEL-GRADE", 1, 2) });
                s.Approve(rev, "PO");
                var resId = s.GetResults(rev).Single().Id;
                var hash = Profile.Hash;
                Assert.Throws<SqliteException>(() => Raw(
                    $"INSERT OR REPLACE INTO source_snapshot(id, project_id, kind, payload, sha256, created_utc) VALUES ('{snap}','{p}','actions','evil','{new string('b', 64)}','t')"));
                Assert.Throws<SqliteException>(() => Raw(
                    $"INSERT OR REPLACE INTO code_profile(hash, profile_id, version, canonical, created_utc) VALUES ('{hash}','ETH-EC-2015','x','evil','t')"));
                Assert.Throws<SqliteException>(() => Raw(
                    $"INSERT OR REPLACE INTO design_revision(id, project_id, snapshot_id, profile_hash, engine_version, status, created_utc) VALUES ('{rev}','{p}','{snap}','{hash}','evil','Draft','t')"));
                Assert.Throws<SqliteException>(() => Raw(
                    $"INSERT OR REPLACE INTO check_result(id, revision_id, check_id, status, basis, reason, clause_ref, created_utc) VALUES ({resId},'{rev}','STEEL-GRADE','PASS','Final','evil','','t')"));
                Assert.Throws<SqliteException>(() => Raw(
                    $"REPLACE INTO source_snapshot(id, project_id, kind, payload, sha256, created_utc) VALUES ('{snap}','{p}','actions','evil','{new string('c', 64)}','t')"));
                // nothing changed
                Assert.Equal("{\"supports\":[1,2]}", s.GetSnapshotPayload(snap, out _));
                Assert.Equal("e1", s.GetRevision(rev).EngineVersion);
                Assert.Equal("Approved", s.GetRevision(rev).Status);
                Assert.NotEqual("evil", s.GetResults(rev).Single().Reason);
            }
        }

        [Fact]
        public void Snapshot_corruption_is_detected_on_read()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                Raw("DROP TRIGGER snapshot_no_update");   // simulate out-of-band tampering
                Raw($"UPDATE source_snapshot SET payload='tampered' WHERE id='{snap}'");
                Assert.Throws<InvalidOperationException>(() => s.GetSnapshotPayload(snap, out _));
            }
        }

        // ------------------------------------------------------------------ gated results, approval vs compliance
        [Fact]
        public void Persisted_results_pass_through_the_profile_gate_using_definition_requirements()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var rev = s.CreateRevision(p, snap, Profile.Hash, "ksd-core 0.0.1");
                s.AddResults(rev, Profile, new[]
                {
                    CheckResult.Evaluate("SHEAR-X", 201.0, 234.1),                          // computed PASS, provisional params
                    CheckResult.Evaluate("PUNCH-FACE", 2.0, 4.488),                          // computed PASS, P10 pending
                    CheckResult.Evaluate("STEEL-GRADE", 1, 2),                              // resolved project default only
                });
                var r = s.GetResults(rev);
                Assert.Equal("NOT VERIFIED", r[0].Status);
                Assert.Equal("PASS", r[0].ComputedStatus);
                Assert.Equal("P03,P07,P08", r[0].RequiredParameters);
                Assert.Equal("P03,P07,P08", r[0].ProvisionalParameters);
                Assert.Equal(201.0 / 234.1, r[0].Utilization!.Value, 15);
                Assert.Equal("BLOCKED", r[1].Status);
                Assert.Equal("PASS", r[1].ComputedStatus);
                Assert.Equal("P10", r[1].UnresolvedParameters);
                Assert.Equal("CES 149 §6.4.5(3)", r[1].ClauseRef);
                Assert.Equal("PASS", r[2].Status);                                                        // only resolved parameters
                Assert.DoesNotContain(r.Take(2), x => x.Status == "PASS");
            }
        }

        [Fact]
        public void Unknown_check_is_stored_blocked_and_wrong_profile_is_rejected()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var rev = s.CreateRevision(p, snap, Profile.Hash, "e1");
                s.AddResults(rev, Profile, new[] { CheckResult.Evaluate("NOT-A-DEFINED-CHECK", 1, 2) });
                var r = s.GetResults(rev).Single();
                Assert.Equal("BLOCKED", r.Status);
                Assert.Equal("PASS", r.ComputedStatus);                       // computed result retained, not final
                Assert.Contains("No controlled check definition", r.Reason);
                var other = EthEc2015.Seed("9.9.9");
                s.RegisterProfile(other);
                var rev2 = s.CreateRevision(p, snap, Profile.Hash, "e2");
                Assert.Throws<InvalidOperationException>(() => s.AddResults(rev2, other, new[] { CheckResult.Evaluate("STEEL-GRADE", 1, 2) }));
                Assert.Empty(s.GetResults(rev2));
            }
        }

        [Fact]
        public void Approval_does_not_imply_engineering_compliance()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var rev = s.CreateRevision(p, snap, Profile.Hash, "e1");
                s.AddResults(rev, Profile, new[]
                {
                    CheckResult.Evaluate("PUNCH-FACE", 2.0, 4.488),
                    CheckResult.Evaluate("STEEL-GRADE", 1, 2),
                });
                s.Approve(rev, "PO");
                var c = s.GetComplianceSummary(rev, "TEST-SET");
                Assert.True(c.RevisionApproved);
                Assert.False(c.AllChecksPass);
                Assert.Equal(1, c.Blocked);
                Assert.Equal(1, c.Pass);
                Assert.Contains("does not mean", c.Note);
                Assert.Equal("BLOCKED", s.GetResults(rev)[0].Status);   // approval changed no status
            }
        }

        [Fact]
        public void Compliance_requires_at_least_one_result()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var rev = s.CreateRevision(p, snap, Profile.Hash, "e1");
                s.Approve(rev, "PO");
                Assert.False(s.GetComplianceSummary(rev, "TEST-SET").AllChecksPass);
            }
        }

        // ------------------------------------------------------------------ compliance completeness (PM review of 479fa66)
        [Fact]
        public void All_passing_results_are_not_compliance_without_a_defined_mandatory_set()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var rev = s.CreateRevision(p, snap, Profile.Hash, "e1");
                s.AddResults(rev, Profile, new[] { CheckResult.Evaluate("STEEL-GRADE", 1, 2), CheckResult.Evaluate("COVER", 1, 2) });
                Assert.All(s.GetResults(rev), r => Assert.Equal("PASS", r.Status));
                var none = s.GetComplianceSummary(rev, null);
                Assert.Equal(CheckStatus.NotVerified, none.Verdict);
                Assert.False(none.AllChecksPass);
                var undefined = s.GetComplianceSummary(rev, "F01-ISOLATED-COLUMN");
                Assert.Equal(CheckStatus.NotVerified, undefined.Verdict);
                Assert.False(undefined.MandatorySetDefined);
                var ok = s.GetComplianceSummary(rev, "TEST-SET");             // positive path with a defined set
                Assert.Equal(CheckStatus.Pass, ok.Verdict);
                Assert.True(ok.AllChecksPass);
            }
        }

        [Fact]
        public void Missing_mandatory_check_prevents_compliance()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var rev = s.CreateRevision(p, snap, Profile.Hash, "e1");
                s.AddResults(rev, Profile, new[] { CheckResult.Evaluate("STEEL-GRADE", 1, 2) });   // COVER missing
                var c = s.GetComplianceSummary(rev, "TEST-SET");
                Assert.Equal(CheckStatus.NotVerified, c.Verdict);
                Assert.Equal(new[] { "COVER" }, c.MissingMandatoryChecks);
                Assert.False(c.AllChecksPass);
            }
        }

        [Fact]
        public void Legacy_result_without_gate_evidence_prevents_compliance_and_is_not_upgraded()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var rev = s.CreateRevision(p, snap, Profile.Hash, "e1");
                s.AddResults(rev, Profile, new[] { CheckResult.Evaluate("STEEL-GRADE", 1, 2) });
                // legacy-style row (pre-gate schema columns empty): inserted raw, as an old database would hold it
                Raw($"INSERT INTO check_result(revision_id, check_id, status, utilization, basis, reason, clause_ref, created_utc) " +
                    $"VALUES ('{rev}','COVER','PASS',0.5,'Final','legacy','','t')");
                var c = s.GetComplianceSummary(rev, "TEST-SET");
                Assert.Equal(CheckStatus.NotVerified, c.Verdict);
                Assert.Equal(new[] { "COVER" }, c.ResultsWithoutGateEvidence);
                var legacy = s.GetResults(rev).Single(r => r.CheckId == "COVER");
                Assert.Equal("PASS", legacy.Status);                                  // preserved, not modified
                Assert.Null(legacy.ComputedStatus);
                Assert.Null(legacy.DefinitionRegistryVersion);
            }
        }

        [Fact]
        public void Unknown_check_or_changed_requirements_prevent_compliance()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var rev = s.CreateRevision(p, snap, Profile.Hash, "e1");
                s.AddResults(rev, Profile, new[] { CheckResult.Evaluate("STEEL-GRADE", 1, 2), CheckResult.Evaluate("COVER", 1, 2), CheckResult.Evaluate("UNDEFINED-X", 1, 2) });
                var c = s.GetComplianceSummary(rev, "TEST-SET");
                Assert.Equal(CheckStatus.Blocked, c.Verdict);              // the unknown check is stored BLOCKED
                Assert.Contains("UNDEFINED-X", c.UnknownChecks);
            }
            // same database read with a registry whose COVER definition now requires more parameters
            var changedRegistry = new CheckDefinitionRegistry("TEST-REG-2", new[]
            {
                new CheckDefinition("STEEL-GRADE", "Project default", new[] { "P05" }),
                new CheckDefinition("COVER", "Project default", new[] { "P05", "P13" }),
            }, new[] { new MandatoryCheckSet("TEST-SET", new[] { "STEEL-GRADE", "COVER" }, "test") });
            using var s2 = new KsdStore(Cs, null, changedRegistry);
            var p2 = s2.CreateProject("P2");
            var snap2 = s2.AddSnapshot(p2, "actions", "x").Id;
            var rev2 = s2.CreateRevision(p2, snap2, Profile.Hash, "e1");
            Raw($"INSERT INTO check_result(revision_id, check_id, status, utilization, basis, reason, clause_ref, created_utc, computed_status, required_parameters, definition_registry_version) " +
                $"VALUES ('{rev2}','STEEL-GRADE','PASS',0.5,'Final','r','',  't','PASS','P05','TEST-REG-1')");
            Raw($"INSERT INTO check_result(revision_id, check_id, status, utilization, basis, reason, clause_ref, created_utc, computed_status, required_parameters, definition_registry_version) " +
                $"VALUES ('{rev2}','COVER','PASS',0.5,'Final','r','','t','PASS','P05','TEST-REG-1')");
            var c2 = s2.GetComplianceSummary(rev2, "TEST-SET");
            Assert.Equal(CheckStatus.NotVerified, c2.Verdict);
            Assert.Contains("COVER", c2.ChangedRequirements);
        }

        [Fact]
        public void Controlled_registry_defines_no_mandatory_set_yet_so_compliance_is_not_verified()
        {
            using var s = new KsdStore(Cs);   // controlled registry
            var p = s.CreateProject("P");
            var snap = s.AddSnapshot(p, "actions", "x").Id;
            s.RegisterProfile(Profile);
            var rev = s.CreateRevision(p, snap, Profile.Hash, "e1");
            s.AddResults(rev, Profile, new[] { CheckResult.Evaluate("RC04-ONE-WAY-SHEAR", 201.0, 234.1) });
            var r = s.GetResults(rev).Single();
            Assert.Equal("NOT VERIFIED", r.Status);                    // provisional P03/P07/P08
            Assert.Equal("P03,P07,P08", r.RequiredParameters);
            Assert.Equal(CheckDefinitionRegistry.Controlled.Version, r.DefinitionRegistryVersion);
            Assert.Equal(CheckStatus.NotVerified, s.GetComplianceSummary(rev, "F01").Verdict);
        }

        // ------------------------------------------------------------------ Batch 03: calculation traceability
        [Fact]
        public void Calculations_are_stored_gated_with_load_case_location_and_trace()
        {
            using var s = new KsdStore(Cs);   // controlled registry
            var p = s.CreateProject("B03");
            var snap = s.AddSnapshot(p, "actions", "{\"lc\":\"ULS-1\"}").Id;
            s.RegisterProfile(Profile);
            var rev = s.CreateRevision(p, snap, Profile.Hash, "ksd-core batch-03");
            var trace = new[] { new TraceEntry("V_Ed", 603.0, "kN", "∫ q dA", "FD-03 ETD-05"), new TraceEntry("U", 0.8586, "-", "V/VRd", "D1") };
            s.AddCalculations(rev, Profile, new[]
            {
                new CalculationRecord(CheckResult.Evaluate("RC04-ONE-WAY-SHEAR", 603.0, 702.3), "ULS-1", "X+ section at x = 0.83 m", trace),
                new CalculationRecord(CheckResult.Evaluate("RC07-PUNCHING-FACE", 2.1635, null, blockedReason: "PD-1"), "ULS-1", "loaded face", new TraceEntry[0]),
            });
            var r = s.GetResults(rev);
            Assert.Equal("NOT VERIFIED", r[0].Status);           // provisional parameters
            Assert.Equal("PASS", r[0].ComputedStatus);
            Assert.Equal("ULS-1", r[0].LoadCaseId);
            Assert.Equal("X+ section at x = 0.83 m", r[0].Location);
            Assert.Contains("\"symbol\":\"V_Ed\"", r[0].TraceJson);
            Assert.Contains("\"value\":603", r[0].TraceJson);
            Assert.Equal("BLOCKED", r[1].Status);
            Assert.Equal(CheckDefinitionRegistry.Controlled.Version, r[0].DefinitionRegistryVersion);
            var t = s.Trace(r[0].Id);
            Assert.Equal(Profile.Hash, t.ProfileHash);
            Assert.Equal("ksd-core batch-03", t.EngineVersion);
            Assert.Throws<SqliteException>(() => Raw($"UPDATE check_result SET trace_json='[]' WHERE id={r[0].Id}"));
            var c = s.GetComplianceSummary(rev, "F01");
            Assert.Equal(CheckStatus.Blocked, c.Verdict);          // face check BLOCKED (PD-1); also no mandatory set defined
            Assert.False(c.MandatorySetDefined);
            Assert.False(c.AllChecksPass);
        }

        [Fact]
        public void Multi_section_check_stores_one_gated_governing_row_and_immutable_section_details()
        {
            using var s = new KsdStore(Cs);
            var p = s.CreateProject("B03C");
            var snap = s.AddSnapshot(p, "actions", "{\"lc\":\"ULS-1\"}").Id;
            s.RegisterProfile(Profile);
            var rev = s.CreateRevision(p, snap, Profile.Hash, "ksd-core batch-03c");
            CalculationRecord Sec(string loc, double v, double vrd) => new CalculationRecord(CheckResult.Evaluate("RC04-ONE-WAY-SHEAR", v, vrd), "ULS-1", loc,
                new[] { new TraceEntry("V_Ed", v, "kN", "∫ q dA", "FD-03 ETD-05"), new TraceEntry("V_Rd,c", vrd, "kN", "Eq. 6.2", "CES 149") });
            var secs = new[] { Sec("X+ section", 603.0, 702.3), Sec("X− section", 603.0, 702.3), Sec("Y+ section", 621.0, 689.7), Sec("Y− section", 621.0, 689.7) };
            // four records with the same check ID cannot go through AddCalculations (one row per check ID) — and nothing is written
            Assert.ThrowsAny<SqliteException>(() => s.AddCalculations(rev, Profile, secs));
            Assert.Empty(s.GetResults(rev));
            // governing must be one of the details, with the same check ID
            Assert.Throws<ArgumentException>(() => s.AddCalculationSet(rev, Profile, Sec("other", 1, 2), secs));
            long id = s.AddCalculationSet(rev, Profile, secs[2], secs);
            var r = Assert.Single(s.GetResults(rev));
            Assert.Equal(id, r.Id);
            Assert.Equal("NOT VERIFIED", r.Status);          // gated (provisional parameters)
            Assert.Equal("PASS", r.ComputedStatus);
            Assert.Equal("Y+ section", r.Location);
            Assert.Equal("ULS-1", r.LoadCaseId);
            var d = s.GetDetails(id);
            Assert.Equal(4, d.Count);
            Assert.Equal(new[] { "X+ section", "X− section", "Y+ section", "Y− section" }, d.Select(x => x.Location));
            Assert.Equal(new[] { false, false, true, false }, d.Select(x => x.Governing));
            Assert.All(d, x => Assert.Equal("ULS-1", x.LoadCaseId));
            Assert.Equal(621.0 / 689.7, d[2].Utilization!.Value, 12);
            Assert.Equal(secs[1].TraceJson(), d[1].TraceJson);
            Assert.Throws<SqliteException>(() => Raw($"UPDATE check_result_detail SET location='x' WHERE result_id={id}"));
            Assert.Throws<SqliteException>(() => Raw($"DELETE FROM check_result_detail WHERE result_id={id}"));
            Assert.Throws<SqliteException>(() => Raw($"INSERT OR REPLACE INTO check_result_detail(result_id, seq, governing, load_case, location, computed_status, reason, trace_json) VALUES ({id}, 0, 0, 'x', 'x', 'PASS', 'x', '[]')"));
            Assert.Throws<SqliteException>(() => Raw($"INSERT INTO check_result_detail(result_id, seq, governing, load_case, location, computed_status, reason, trace_json) VALUES ({id}, 9, 1, 'x', 'x', 'PASS', 'x', '[]')"));  // second governing
            s.Approve(rev, "Eng");
            Assert.Throws<SqliteException>(() => Raw($"INSERT INTO check_result_detail(result_id, seq, governing, load_case, location, computed_status, reason, trace_json) VALUES ({id}, 8, 0, 'x', 'x', 'PASS', 'x', '[]')"));  // approved revision
            Assert.Equal(4, s.GetDetails(id).Count);
        }

        // ------------------------------------------------------------------ revisions, immutability, history
        [Fact]
        public void Revision_workflow_and_traceability()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var rev = s.CreateRevision(p, snap, Profile.Hash, "ksd-core 0.0.1-p0-01");
                s.AddResults(rev, Profile, new[] { CheckResult.Evaluate("SHEAR-X", 201.0, 234.1) });
                var t = s.Trace(s.GetResults(rev)[0].Id);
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
                s.AddResults(r1, Profile, new[] { CheckResult.Evaluate("STEEL-GRADE", 1, 2) });
                s.Approve(r1, "PO");

                Assert.Throws<SqliteException>(() => s.AddResults(r1, Profile, new[] { CheckResult.Evaluate("SHEAR-X", 1, 2) }));
                Assert.Throws<SqliteException>(() => Raw($"UPDATE design_revision SET engine_version='x' WHERE id='{r1}'"));
                Assert.Throws<SqliteException>(() => Raw($"DELETE FROM design_revision WHERE id='{r1}'"));
                Assert.Throws<SqliteException>(() => Raw("UPDATE check_result SET status='PASS'"));
                Assert.Throws<SqliteException>(() => Raw("DELETE FROM check_result"));
                Assert.Throws<InvalidOperationException>(() => s.Approve(r1, "PO"));

                var snap2 = s.AddSnapshot(p, "actions", "{\"supports\":[1,2,3]}").Id;
                var r2 = s.CreateRevision(p, snap2, Profile.Hash, "e2", parentId: r1);
                var hist = s.GetHistory(p);
                Assert.Equal(new[] { r1, r2 }, hist.Select(h => h.Id));
                Assert.Equal(r1, hist[1].ParentId);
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
                Assert.Throws<SqliteException>(() => Raw($"UPDATE design_revision SET profile_hash='{new string('0', 64)}' WHERE id='{r}'"));
                Assert.Throws<SqliteException>(() => Raw($"UPDATE design_revision SET status='Approved' WHERE id='{r}'"));   // approver missing
            }
        }

        [Fact]
        public void Transaction_failure_rolls_back_all_rows()
        {
            var (s, p, snap) = Setup();
            using (s)
            {
                var r = s.CreateRevision(p, snap, Profile.Hash, "e1");
                // third row duplicates the first check ID -> unique/guard violation -> whole batch rolled back
                Assert.Throws<SqliteException>(() => s.AddResults(r, Profile, new[]
                {
                    CheckResult.Evaluate("STEEL-GRADE", 1, 2),
                    CheckResult.Evaluate("SHEAR-X", 1, 2),
                    CheckResult.Evaluate("STEEL-GRADE", 1, 3),
                }));
                Assert.Empty(s.GetResults(r));
                Assert.Throws<SqliteException>(() => Raw(
                    $"INSERT INTO check_result(revision_id, check_id, status, utilization, basis, reason, clause_ref, created_utc) VALUES ('{r}','X','MAYBE',0.1,'Final','r','','t')"));
                Assert.Throws<SqliteException>(() => Raw(
                    $"INSERT INTO check_result(revision_id, check_id, status, utilization, basis, reason, clause_ref, created_utc) VALUES ('{r}','Y','FAIL',-1,'Final','r','','t')"));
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
                Assert.Throws<SqliteException>(() => s.CreateRevision(p, snap, new string('a', 64), "e"));
                var other = s.CreateProject("Other");
                Assert.Throws<SqliteException>(() => s.CreateRevision(other, snap, Profile.Hash, "e"));
                var r = s.CreateRevision(p, snap, Profile.Hash, "e");
                var otherSnap = s.AddSnapshot(other, "actions", "x").Id;
                Assert.Throws<SqliteException>(() => s.CreateRevision(other, otherSnap, Profile.Hash, "e", parentId: r));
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
                s.AddResults(rev, Profile, new[] { CheckResult.Evaluate("STEEL-GRADE", 0.999999, 1.0) });
            }
            using var s2 = new KsdStore(Cs, null, TestRegistry);
            var res = s2.GetResults(rev).Single();
            Assert.Equal("PASS", res.Status);
            Assert.Equal(0.999999, res.Utilization!.Value);
        }

        [Fact]
        public void Raw_sql_is_not_part_of_the_production_api()
        {
            var pub = typeof(KsdStore).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static)
                .Select(m => m.Name).ToArray();
            Assert.DoesNotContain("ExecuteRaw", pub);
            Assert.DoesNotContain("AddRawResults", pub);
            Assert.DoesNotContain(pub, n => n.Contains("Raw"));
        }
    }
}
