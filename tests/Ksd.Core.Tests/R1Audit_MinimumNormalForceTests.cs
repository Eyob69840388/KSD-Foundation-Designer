using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// AUD-R1-020: RC09 σ_n comes from the minimum normal force acting with the shear (CES 149 §6.2.5(1)), not the combination's factored N.
    /// Fixture: column 0.4 × 0.4 m, C30/37, rough joint (TEST-ONLY c 0.40, μ 0.7), cap 0.5 ν f_cd = 4.488 MPa. Action at the slab top.
    /// f_ctk,0.05 = 0.7·0.3·30^(2/3) as in the auditor's WP2 probe, so c·f_ctd = 0.4·0.85·f_ctk/1.5 = 0.459588 MPa.
    /// </summary>
    public sealed class R1Audit_MinimumNormalForceTests
    {
        private static readonly double Fctk = 0.7 * 0.3 * Math.Pow(30, 2.0 / 3), Cohesion = 0.4 * 0.85 * Fctk / 1.5;

        private static CalculationRecord Rc09(double n, double h, double my, double? gk, double gammaG = 1.35, string? source = "column load take-down", double mx = 0)
        {
            var act = R1AuditFixture.Act(0.6, h, n, my, mx: mx);
            var i = R1AuditFixture.Load("ULS1", gammaG, act);
            i.ColumnPermanentCharacteristicKN = gk; i.ColumnPermanentProvenance = source;
            var det = R1AuditFixture.Det(); det.CharacteristicTensileStrength5MPa = Fctk;
            return RestrictedDomain.InterfaceShear(FoundationLoadAccounting.Evaluate(i), act,
                new ColumnFootprint(Length.Metres(0.4), Length.Metres(0.4), Length.Metres(0), Length.Metres(0)), Stress.Megapascals(30), det,
                new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "test" }, R1AuditFixture.TestProfile);
        }

        /// <summary>The pre-fix basis (σ_n from the full N): the same N stated as permanent in a γ_G = 1.0 combination.</summary>
        private static CalculationRecord Before(double n, double h, double my, double mx = 0) => Rc09(n, h, my, n, 1.0, mx: mx);

        private static double U(CalculationRecord r) => r.Result.Utilization!.Value.Value;

        [Fact]
        public void Auditor_WP2C_case_permanent_only_at_135_is_21_percent_higher_than_before()
        {
            // N 1000 = 1.35·G_k, H 150: N_min = 740.741; σ_n = 4.62963; v_Rdi = 0.459588 + 3.240741 = 3.700329 (audit 3.7003); U 0.2534 vs 0.2089
            var r = Rc09(1000, 150, 0, 1000 / 1.35);
            Assert.Equal(1000 / 1.35, r.Value("N_min"), 9);
            Assert.Equal(Cohesion + 0.7 * 1000e3 / 1.35 / 160000, r.Value("v_Rdi"), 9);
            Assert.Equal(0.2534, U(r), 4);
            Assert.Equal(0.2089, U(Before(1000, 150, 0)), 4);
            Assert.Equal(1.213, U(r) / U(Before(1000, 150, 0)), 3);
        }

        [Theory]
        [InlineData(null, "source")]
        [InlineData(740.0, null)]
        [InlineData(740.0, " ")]
        public void Unknown_split_takes_sigma_n_zero_and_the_trace_says_why(double? gk, string? source)
        {
            var r = Rc09(1000, 150, 0, gk, source: source);
            Assert.Equal(0.0, r.Value("sigma_n"), 12);
            Assert.Equal(Cohesion, r.Value("v_Rdi"), 9);
            Assert.Equal(0.9375 / Cohesion, U(r), 9);
            Assert.Equal(CheckStatus.Fail, r.Result.Status);
            Assert.Contains(gk == null ? "not known" : "without provenance", r.Trace.Single(t => t.Symbol == "N_min").Expression);
        }

        [Theory]
        [InlineData(1000, 500, 1.35, 500)]     // variable compression 325 ignored
        [InlineData(1000, 1000, 1.35, 650)]    // variable part −350 (uplift) acts with the shear: kept
        [InlineData(900, 1000, 0.9, 900)]      // γ_G < 1: the combination's own permanent force is the minimum
        [InlineData(1000, 1000, 1.0, 1000)]
        public void N_min_drops_variable_compression_and_keeps_variable_tension(double n, double gk, double gammaG, double expected)
        {
            var r = Rc09(n, 60, 0, gk, gammaG);
            Assert.Equal(expected, r.Value("N_min"), 9);
            Assert.Equal(expected * 1000 / 160000, r.Value("sigma_n"), 9);
        }

        [Fact]
        public void Joint_that_opens_under_N_min_loses_cohesion()
        {
            // M 60: e = 0.060 ≤ c/6 with N 1000, but 0.081 > c/6 with N_min 740.741 → c = 0, U = H/(μ·N_min)
            Assert.Equal(0.40, Before(1000, 150, 60).Value("c"), 12);
            var r = Rc09(1000, 150, 60, 1000 / 1.35);
            Assert.Equal(0.0, r.Value("c"), 12);
            Assert.Equal(150 / (0.7 * 1000 / 1.35), U(r), 9);
        }

        [Fact]
        public void No_compression_only_equilibrium_under_N_min_is_blocked()
        {
            Assert.NotEqual(CheckStatus.Blocked, Before(1000, 60, 180).Result.Status);      // e = 0.18 m inside the joint with N
            var r = Rc09(1000, 60, 180, 1000 / 1.35);                                        // e = 0.243 m outside it with N_min
            Assert.Equal(CheckStatus.Blocked, r.Result.Status);
            Assert.Contains("Joint tension", r.Result.Reason);
            var t = Rc09(100, 60, 0, 300);                                                   // N_min = 300 + (100 − 405) = −5
            Assert.Equal(CheckStatus.Blocked, t.Result.Status);
            Assert.Contains("N_min", t.Result.Reason);
        }

        [Fact]
        public void Open_joint_with_unknown_split_has_no_resistance_and_is_blocked()
        {
            var r = Rc09(2100, 75, 225, null);                                               // row 8.8 interface action (was U 0.14997)
            Assert.Equal(CheckStatus.Blocked, r.Result.Status);
            Assert.Contains("AUD-R1-020", r.Result.Reason);
            Assert.Equal(0.0, r.Value("v_Rdi"), 12);
        }

        [Fact]
        public void Never_less_conservative_than_the_combination_N_basis()
        {
            int compared = 0;
            foreach (var n in new[] { 150.0, 600, 1000, 2100, 4000 })
                foreach (var h in new[] { 0.0, 60, 150 })
                    foreach (var (mx, my) in new[] { (0.0, 0.0), (0.0, 0.05), (0.03, 0.03), (0.0, 0.1), (-0.05, 0.05), (0.0, 0.15), (0.0, 0.25) })
                        foreach (var gammaG in new[] { 0.9, 1.0, 1.35 })
                            foreach (var f in new double?[] { null, 0.2, 0.5, 1 / 1.35, 1.0, 1.2 })
                            {
                                var before = Before(n, h, my * n, mx * n); var now = Rc09(n, h, my * n, f * n, gammaG, mx: mx * n);
                                if (now.Result.Status == CheckStatus.Blocked) continue;
                                Assert.NotEqual(CheckStatus.Blocked, before.Result.Status);
                                Assert.True(U(now) >= U(before) * (1 - 1e-12), $"N {n} H {h} M {mx},{my} γ {gammaG} G/N {f}: {U(now)} < {U(before)}");
                                compared++;
                            }
            Assert.True(compared > 500, compared.ToString());
        }

        [Fact]
        public void Permanent_part_must_be_finite_and_changes_no_other_check()
        {
            var bad = R1AuditFixture.Load("ULS1", 1.35, R1AuditFixture.Act(0.6, 75, 2100, 0)); bad.ColumnPermanentCharacteristicKN = double.NaN;
            Assert.False(FoundationLoadAccounting.Evaluate(bad).IsValid);
            var a = R1AuditFixture.Model(R1AuditFixture.Act(0.6, 75, 2100, 0)); var b = R1AuditFixture.Model(R1AuditFixture.Act(0.6, 75, 2100, 0));
            b.Combinations[1].Input.ColumnPermanentCharacteristicKN = 1500; b.Combinations[1].Input.ColumnPermanentProvenance = "test";
            string All(FootingDesignResult r) => string.Join("|", r.Sets.Where(s => s.CheckId != RestrictedDomain.InterfaceShearCheckId).OrderBy(s => s.CheckId, StringComparer.Ordinal)
                .SelectMany(s => s.Details).Select(d => d.Result.CheckId + d.Location + d.Result.Status + d.Result.Utilization));
            Assert.Equal(All(a.Design()), All(b.Design()));
        }
    }
}
