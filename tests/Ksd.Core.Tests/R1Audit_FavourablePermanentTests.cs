using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>R1 audit CI-6 (AUD-R1-005): γ_G,inf on the GT02 sliding resistance side. Default 1.0 since R1-T10 (option (a), PO decision P7).</summary>
    public class R1Audit_FavourablePermanentTests
    {
        private static CalculationRecord Gt02(double? gInf)
        {
            var m = R1AuditFixture.Model(R1AuditFixture.Act(0, 75, 2100, 270));
            var uls = R1AuditFixture.Load("ULS1", 1.35, R1AuditFixture.Act(0, 75, 2100, 270));
            uls.FavourablePermanentFactor = gInf;
            m.Combinations = new[] { m.Combinations[0], new FootingCombination(uls, DesignSituation.ULS) };
            return R1AuditFixture.Uls(m.Design(), GeotechnicalChecks.Sliding);
        }

        [Fact]
        public void Default_is_gamma_G_inf_1_row88_U_0_07884()
        {
            var r = Gt02(null);
            Assert.Equal(2475.58, r.Value("V'_d"), 2);
            Assert.Equal(1.0, r.Value("gamma_G,inf"));
            Assert.Equal(Gt02(1.0).Result.Utilization!.Value.Value, r.Result.Utilization!.Value.Value, 12);
            Assert.Equal(75 / (r.Value("V'_d,fav") * 0.4), r.Result.Utilization!.Value.Value, 12);
        }

        [Fact]
        public void Favourable_flag_row88_gives_audit_expected_U_0_078838()
        {
            var r = Gt02(1.0);
            // dV = 0.35·(3·3·0.6·25 + (9 − 0.16)·0.9·18) = 0.35·278.208 = 97.3728 kN → V'_fav = 2378.208 kN
            Assert.Equal(0.35 * 278.208, r.Value("dV'_fav"), 6);
            Assert.Equal(2378.208, r.Value("V'_d,fav"), 2);
            // Audit acceptance formula U = 75/(V'_fav·0.4); the audit's printed 0.078838 is that formula rounded with a 3e-6 slip
            // (75/(2378.208·0.4) = 0.0788409); recorded in docs/eng/R1-corrections/W07-PO-Decision-Solutions.md.
            Assert.Equal(75 / (r.Value("V'_d,fav") * 0.4), r.Result.Utilization!.Value.Value, 12);
            Assert.True(Math.Abs(r.Result.Utilization!.Value.Value - 0.078838) < 5e-6);
        }

        [Fact]
        public void A_combination_factor_below_1_is_kept()
        {
            var m = R1AuditFixture.Model(R1AuditFixture.Act(0, 75, 2100, 270));
            m.Combinations = new[] { m.Combinations[0], new FootingCombination(R1AuditFixture.Load("ULS1", 0.9, R1AuditFixture.Act(0, 75, 2100, 270)), DesignSituation.ULS) };
            var r = R1AuditFixture.Uls(m.Design(), GeotechnicalChecks.Sliding);
            Assert.Equal(0.9, r.Value("gamma_G,inf")); Assert.Equal(0, r.Value("dV'_fav"), 12);
        }

        [Fact]
        public void Favourable_factor_above_combination_factor_is_rejected()
        {
            var la = FoundationLoadAccounting.Evaluate(WithG(1.5));
            Assert.False(la.IsValid);
            Assert.Contains("γ_G,inf", la.Detail);
            static FoundationLoadInput WithG(double g) { var i = R1AuditFixture.Load("ULS1", 1.35, R1AuditFixture.Act(0, 75, 2100, 270)); i.FavourablePermanentFactor = g; return i; }
        }
    }
}

namespace Ksd.Core.Tests
{
    /// <summary>R1 audit CI-10 (AUD-R1-012): opt-in stem/pedestal weight declaration. Default unchanged.</summary>
    public class R1Audit_PedestalWeightTests
    {
        private static Ksd.Engineering.Loads.LoadAccountingResult La(bool? includes)
        {
            var i = R1AuditFixture.Load("ULS1", 1.35, R1AuditFixture.Act(0, 0, 2100, 0));
            i.Stem = new Ksd.Engineering.Loads.StemFootprint(Ksd.Domain.Units.Length.Metres(0.4), Ksd.Domain.Units.Length.Metres(0.4), Ksd.Domain.Units.Length.Metres(0), Ksd.Domain.Units.Length.Metres(0));
            i.StructuralActionIncludesStemWeight = includes;
            return Ksd.Engineering.Loads.FoundationLoadAccounting.Evaluate(i);
        }

        [Fact]
        public void Default_null_is_unchanged()
        {
            var r = La(null);
            Assert.True(r.IsValid);
            Assert.DoesNotContain(r.Contributions, c => c.Name == Ksd.Engineering.Loads.FoundationLoadAccounting.StemWeightName);
            Assert.Equal(2100, r.ColumnLoadKN, 9);
        }

        [Fact]
        public void Declared_not_included_adds_3_6_kN_characteristic_to_resultant_and_column_force()
        {
            var r0 = La(null);
            var r = La(false);
            var st = Assert.Single(r.Contributions, c => c.Name == Ksd.Engineering.Loads.FoundationLoadAccounting.StemWeightName);
            Assert.Equal(25 * 0.16 * 0.9, st.CharacteristicKN, 12);           // audit: 3.6 kN for 0.4 × 0.4 × 0.9 m
            Assert.True(st.AddedToResultant);
            Assert.Equal(r0.EffectiveVerticalKN + 1.35 * 3.6, r.EffectiveVerticalKN, 9);
            Assert.Equal(2100 + 1.35 * 3.6, r.ColumnLoadKN, 9);
        }

        [Fact]
        public void Declared_included_is_reported_not_added_and_stays_in_column_force()
        {
            var r0 = La(null);
            var r = La(true);
            var st = Assert.Single(r.Contributions, c => c.Name == Ksd.Engineering.Loads.FoundationLoadAccounting.StemWeightName);
            Assert.False(st.AddedToResultant);
            Assert.Equal(r0.EffectiveVerticalKN, r.EffectiveVerticalKN, 9);
            Assert.Equal(2100, r.ColumnLoadKN, 9);
        }
    }
}
