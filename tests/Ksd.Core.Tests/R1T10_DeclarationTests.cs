using System;
using Ksd.Abstractions;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Ksd.Integration.Import;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>R1-T10 (PO decision P8): CI-5 acknowledgement, CI-7 combination type for RC11, CI-10 stem weight declaration.</summary>
    public sealed class R1T10_DeclarationTests
    {
        private static F01ColumnFootingModel Model(SlsCombinationType type, bool? stem, double my = 0, double? gk = null, double foundingDepth = 1.5)
        {
            var m = R1AuditFixture.Model(R1AuditFixture.Act(0, 0, 2100, my));
            FoundationLoadInput L(string lc, double g, double n, double mo)
            {
                var i = R1AuditFixture.Load(lc, g, R1AuditFixture.Act(0, 0, n, mo));
                i.StructuralActionIncludesStemWeight = stem; i.FoundingDepth = Length.Metres(foundingDepth);
                if (gk.HasValue) { i.ColumnPermanentCharacteristicKN = gk; i.ColumnPermanentProvenance = "test"; }
                return i;
            }
            m.Combinations = new[] { new FootingCombination(L("SLS1", 1.0, 1500, 0), DesignSituation.SLS, type), new FootingCombination(L("ULS1", 1.35, 2100, my), DesignSituation.ULS) };
            return m;
        }

        private static CheckStatus Status(FootingDesignResult r, string id) => r.Summary.Rows.Single(x => x.CheckId == id).Status;

        // ---- CI-5
        [Fact]
        public void Two_unmapped_combinations_give_two_open_items_and_no_final_pass()
        {
            var snap = B6.Snap("kN_m_C", new[] { new SourceSupport("1", 10, 20, 0, B6.Fixed, false) }, new[] { B6.Lin("ULS1"), B6.Lin("ULS2"), B6.Lin("SLS1") },
                new[] { new SourceReactionRow("1", "ULS1", "", 0, 0, 0, 2700, 0, 0, 0) });
            var maps = new[] { B6.Map("ULS1", DesignSituation.ULS) };
            var imp = ReactionImport.Map(snap, B6.F01(), maps);
            Assert.Equal(new[] { "SLS1", "ULS2" }, imp.Findings.Where(f => f.Severity == ImportSeverity.OpenItem).Select(f => f.Combination).OrderBy(x => x));
            Assert.False(imp.Complete); Assert.False(imp.Blocked);

            var m = R1AuditFixture.Model(R1AuditFixture.Act(0, 0, 2100, 0)); m.Combinations = Array.Empty<FootingCombination>();
            ReactionImport.ApplyTo(imp, m);
            Assert.False(m.ImportComplete);
            Assert.Contains(m.ImportFindings, f => f.Contains("ULS2"));

            var ok = ReactionImport.Map(snap, B6.Ack(B6.F01(), "SLS1", "ULS2"), maps);
            Assert.True(ok.Complete); Assert.DoesNotContain(ok.Findings, f => f.Severity == ImportSeverity.OpenItem);
            Assert.Equal(2, ok.Findings.Count(f => f.Severity == ImportSeverity.Excluded && f.Message.Contains("Acknowledged by engineer")));

            Assert.Single(ReactionImport.Map(snap, B6.Ack(B6.F01(), "SLS1"), maps).Findings, f => f.Severity == ImportSeverity.OpenItem);
        }

        [Fact]
        public void An_acknowledgement_from_another_snapshot_is_blocked_and_needs_a_name()
        {
            var imp = ReactionImport.Map(B6.C04(), B6.Ack(B6.F01(), "ENV", "UNSEL", "GONE"), new[] { B6.Map("ULS1", DesignSituation.ULS), B6.Map("SLS1", DesignSituation.SLS, 1) });
            Assert.True(imp.Blocked); Assert.Contains(imp.Findings, f => f.Severity == ImportSeverity.Blocked && f.Message.Contains("GONE"));
            Assert.Throws<ArgumentException>(() => new UnmappedAcknowledgement(new[] { "ENV" }, " ", DateTime.UtcNow));
        }

        // ---- CI-7
        [Theory]
        [InlineData(SlsCombinationType.NotDeclared)]
        [InlineData(SlsCombinationType.Characteristic)]
        [InlineData(SlsCombinationType.Frequent)]
        public void Crack_width_needs_a_quasi_permanent_combination(SlsCombinationType type)
        {
            var r = Model(type, true).Design();
            Assert.Equal(CheckStatus.NotVerified, Status(r, Detailing.CrackCheckId));
            Assert.Contains(r[Detailing.CrackCheckId]!.Details.SelectMany(d => d.Result.MissingInputs), x => x.Contains("quasi-permanent"));
            Assert.DoesNotContain(r[Detailing.CrackCheckId]!.Details, d => d.LoadCaseId == "SLS1");
            // the SLS bearing check is not affected
            Assert.Equal(Model(SlsCombinationType.QuasiPermanent, true).Design()[GeotechnicalChecks.BearingSls]!.Governing.Result.Utilization!.Value.Value,
                r[GeotechnicalChecks.BearingSls]!.Governing.Result.Utilization!.Value.Value, 12);
        }

        [Fact]
        public void Crack_width_uses_only_the_quasi_permanent_combination()
        {
            var m = Model(SlsCombinationType.QuasiPermanent, true);
            m.Combinations = m.Combinations.Append(new FootingCombination(R1AuditFixture.Load("SLS-CHAR", 1.0, R1AuditFixture.Act(0, 0, 1900, 0)), DesignSituation.SLS, SlsCombinationType.Characteristic)).ToArray();
            var r = m.Design();
            Assert.Equal(new[] { "SLS1" }, r[Detailing.CrackCheckId]!.Details.Select(d => d.LoadCaseId).Distinct());
            Assert.Equal(new[] { "SLS-CHAR", "SLS1" }, r[GeotechnicalChecks.BearingSls]!.Details.Select(d => d.LoadCaseId).Distinct().OrderBy(x => x, StringComparer.Ordinal));
            var same = m.WithGeometry(m.L, m.B, m.Thickness, m.Layout).Design();       // sizing keeps the type
            Assert.Equal(new[] { "SLS1" }, same[Detailing.CrackCheckId]!.Details.Select(d => d.LoadCaseId).Distinct());
        }

        // ---- CI-10
        [Fact]
        public void An_undeclared_stem_weight_gives_open_items_with_the_same_utilization()
        {
            var open = Model(SlsCombinationType.QuasiPermanent, null).Design(); var declared = Model(SlsCombinationType.QuasiPermanent, true).Design();
            foreach (var id in new[] { GeotechnicalChecks.BearingUls, GeotechnicalChecks.Sliding, ConcentricPunching.FaceCheckId, Detailing.LocalBearingCheckId })
            {
                var a = open[id]!.Governing; var b = declared[id]!.Governing;
                Assert.NotEqual(CheckStatus.Pass, a.Result.Status);
                Assert.Contains(FootingPipeline.StemWeightItem, a.Result.MissingInputs);
                Assert.DoesNotContain(FootingPipeline.StemWeightItem, b.Result.MissingInputs);
                Assert.Equal(b.Result.Utilization?.Value ?? -1, a.Result.Utilization?.Value ?? -1, 12);
            }
            var flat = Model(SlsCombinationType.QuasiPermanent, null, foundingDepth: 0.6).Design();     // no stem below ground: nothing to declare
            Assert.DoesNotContain(flat.Summary.Rows.SelectMany(r => flat[r.CheckId]?.Details.SelectMany(d => d.Result.MissingInputs) ?? Array.Empty<string>()), x => x == FootingPipeline.StemWeightItem);
        }

        [Fact]
        public void A_stem_weight_added_by_KSD_changes_the_vertical_force_but_not_the_split_of_G_k()
        {
            var with = Model(SlsCombinationType.QuasiPermanent, false, 120, 1600).Design(); var without = Model(SlsCombinationType.QuasiPermanent, true, 120, 1600).Design();
            double stem = 1.35 * 25 * 0.4 * 0.4 * 0.9;
            double V(FootingDesignResult r) => R1AuditFixture.Uls(r, GeotechnicalChecks.Sliding).Value("V'_d");
            Assert.Equal(V(without) + stem, V(with), 9);
            // G_k excludes the stem weight, so the minimum force at the interface stays the same: 1600 + min(0, 2100 − 1.35·1600) = 1540 kN
            double N(FootingDesignResult r) => R1AuditFixture.Uls(r, RestrictedDomain.InterfaceShearCheckId).Value("N_min");
            Assert.Equal(1540, N(without), 9); Assert.Equal(1540, N(with), 9);
        }
    }
}
