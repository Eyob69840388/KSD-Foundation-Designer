using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Engineering.Concrete;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>CR-T1: versioned table-valued code parameters with row-level provenance and pending/verified status.</summary>
    public class B11A_TableParameterTests
    {
        private static readonly CodeProfile Seed = EthEc2015.Seed();
        private static CheckDefinition Rc09 => CheckDefinitionRegistry.Controlled.TryGet("RC09-INTERFACE-SHEAR", out var d) ? d : throw new InvalidOperationException();

        /// <summary>TEST ONLY: scalar candidates for P01..P42 except P31/P32, plus a c/μ table with one fixture row for "rough".
        /// The fixture row is not controlled evidence; it exists only to show that the gate resolves a selected row.</summary>
        private static CodeProfile TestProfile(SourceType roughType = SourceType.ControlledVerified)
        {
            var pars = Seed.Parameters.Select(p => p.Resolution != ParameterResolution.Unresolved || p.Id == "P31" || p.Id == "P32" ? p
                : new ParameterRecord(p.Id, p.Name, p.CandidateValues.FirstOrDefault(), p.Unit, p.Standard, p.Clause, SourceType.ProjectDefault, "TEST ONLY candidate"));
            ParameterTableRow Row(string k, double v) => k == "rough"
                ? new ParameterTableRow(k, v, roughType, "TEST ONLY fixture row (not controlled evidence)")
                : new ParameterTableRow(k, null, SourceType.PendingVerification, "pending");
            var tables = Seed.Tables.Where(t => t.Id == "P18" || t.Id == "P22").Concat(new[]
            {
                new ParameterTable("P31", "c", "-", "test", "§6.2.5(2)", "roughness category", "test-1", new[] { Row("smooth", 0.35), Row("rough", 0.45) }),
                new ParameterTable("P32", "mu", "-", "test", "§6.2.5(2)", "roughness category", "test-1", new[] { Row("smooth", 0.6), Row("rough", 0.7) }),
            });
            return new CodeProfile(Seed.ProfileId, "test-crt1", Seed.Jurisdiction, pars, tables);
        }

        private static CheckResult Rc09Result(string? rough) =>
            CheckResult.Evaluate("RC09-INTERFACE-SHEAR", 0.4, 1.0).WithParameterKeys(rough == null ? new Dictionary<string, string>()
                : new Dictionary<string, string> { ["P31"] = rough, ["P32"] = rough });

        [Fact]
        public void Seed_tables_exist_versioned_and_every_row_is_pending_without_value_or_candidate()
        {
            Assert.Equal("0.2.3-draft", Seed.Version);   // EV-04 A: P10 candidate set changed (0.5 only) → 0.2.1; R1-T3a: P43/P44 added (AUD-R1-018) → 0.2.2; R1-T3e: P45/P46 added (AUD-R1-005) → 0.2.3. Old revisions keep theirs
            Assert.Equal(new[] { "P18", "P22", "P31", "P32" }, Seed.Tables.Select(t => t.Id));
            foreach (var t in Seed.Tables)
            {
                Assert.False(string.IsNullOrWhiteSpace(t.Version));
                Assert.False(string.IsNullOrWhiteSpace(t.Clause));
                Assert.All(t.Rows, r =>
                {
                    Assert.Null(r.Value);
                    Assert.Equal(SourceType.PendingVerification, r.SourceType);
                    Assert.Equal(ParameterResolution.Unresolved, r.Resolution);
                    Assert.False(string.IsNullOrWhiteSpace(r.Provenance));
                });
            }
            Assert.Equal(4, Seed.GetTable("P31").Rows.Count);
        }

        [Fact]
        public void Pending_row_blocks_and_names_the_row_missing_key_blocks()
        {
            var g = ProfileGate.Apply(CheckDefinitionRegistry.Controlled, Rc09Result("rough"), Seed);
            Assert.Equal(CheckStatus.Blocked, g.Status);
            Assert.Contains("P31[rough]", g.UnresolvedParameters);
            Assert.Contains("P32[rough]", g.UnresolvedParameters);

            var noKey = ProfileGate.Apply(CheckDefinitionRegistry.Controlled, Rc09Result(null), TestProfile());
            Assert.Equal(CheckStatus.Blocked, noKey.Status);
            Assert.Contains("P31[no key]", noKey.UnresolvedParameters);
        }

        [Fact]
        public void Verified_row_resolves_other_rows_and_unknown_keys_stay_blocked()
        {
            var p = TestProfile();
            var ok = ProfileGate.Apply(Rc09, Rc09Result("Rough "), p);   // normalized key
            Assert.Empty(ok.UnresolvedParameters);
            Assert.NotEqual(CheckStatus.Blocked, ok.Status);   // NOT VERIFIED here only because other (scalar) parameters are provisional
            Assert.DoesNotContain(ok.ProvisionalParameters, x => x.StartsWith("P31") || x.StartsWith("P32"));

            var smooth = ProfileGate.Apply(Rc09, Rc09Result("smooth"), p);
            Assert.Equal(CheckStatus.Blocked, smooth.Status);
            Assert.Contains("P31[smooth]", smooth.UnresolvedParameters);

            var unknown = ProfileGate.Apply(Rc09, Rc09Result("indented"), p);   // no nearest-row fallback
            Assert.Equal(CheckStatus.Blocked, unknown.Status);
            Assert.Contains("P31[indented]", unknown.UnresolvedParameters);

            var provisional = ProfileGate.Apply(Rc09, Rc09Result("rough"), TestProfile(SourceType.PublicObserved));
            Assert.Equal(CheckStatus.NotVerified, provisional.Status);
            Assert.Contains("P31[rough]", provisional.ProvisionalParameters);
        }

        [Fact]
        public void Keyed_parameter_lookup_reads_only_the_selected_row()
        {
            var p = TestProfile();
            Assert.True(Params.TryGet(p, new[] { "P01", "P31", "P32" }, new Dictionary<string, string> { ["P31"] = "rough", ["P32"] = "rough" }, out var v, out var why));
            Assert.Null(why);
            Assert.Equal(0.45, v["P31"]);
            Assert.Equal(0.7, v["P32"]);
            Assert.False(Params.TryGet(p, new[] { "P31" }, new Dictionary<string, string> { ["P31"] = "smooth" }, out _, out why));
            Assert.Contains("P31[smooth]", why);
            Assert.False(Params.TryGet(p, new[] { "P31" }, out _, out why));
            Assert.Contains("P31[no key]", why);
        }

        [Fact]
        public void Row_rules_reject_activation_without_evidence_and_duplicates()
        {
            Assert.Throws<ArgumentException>(() => new ParameterTableRow("rough", 0.45, SourceType.PendingVerification, "x"));
            Assert.Throws<ArgumentException>(() => new ParameterTableRow("rough", 0.45, SourceType.ControlledVerified, ""));
            Assert.Throws<ArgumentException>(() => new ParameterTableRow("rough", null, SourceType.ControlledVerified, "evidence"));
            Assert.Throws<ArgumentException>(() => new ParameterTableRow("rough", 0.45, SourceType.Override, "eng"));
            Assert.Throws<ArgumentException>(() => new ParameterTable("P31", "c", "-", "s", "c", "k", "1",
                new[] { new ParameterTableRow("Rough", null, SourceType.PendingVerification, "p"), new ParameterTableRow("rough ", null, SourceType.PendingVerification, "p") }));
            Assert.Throws<ArgumentException>(() => new ParameterTable("P31", "c", "-", "s", "c", "k", "", new[] { new ParameterTableRow("a", null, SourceType.PendingVerification, "p") }));
        }

        [Fact]
        public void Canonical_and_hash_are_unchanged_without_tables_and_track_row_changes()
        {
            var plain = new CodeProfile(Seed.ProfileId, Seed.Version, Seed.Jurisdiction, Seed.Parameters);
            var empty = new CodeProfile(Seed.ProfileId, Seed.Version, Seed.Jurisdiction, Seed.Parameters, Array.Empty<ParameterTable>());
            Assert.Equal(plain.Canonical, empty.Canonical);
            Assert.Equal(plain.Hash, empty.Hash);
            Assert.DoesNotContain("table=", plain.Canonical);
            Assert.NotEqual(plain.Hash, Seed.Hash);
            Assert.Contains("P31[rough]|", Seed.Canonical);

            Assert.NotEqual(TestProfile().Hash, TestProfile(SourceType.PublicObserved).Hash);   // row status is hashed
            Assert.Equal(TestProfile().Hash, TestProfile().Hash);
            // Confirm() preserves the tables
            var conf = Seed.Parameters.First(x => x.RequiresEngineerConfirmation);
            Assert.Equal(4, Seed.Confirm(conf.Id, new EngineerConfirmation("Eng", DateTime.UtcNow, "test"), "0.2.1-test").Tables.Count);
        }
    }
}
