using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// AUD-R1-022: RC10 uses the loaded area that is effective under N and the joint moment, min(A_comp, A_eff).
    /// R1-T5 (PO decision P3) adds the §6.7 enhancement k = √(A_c1/A_c0) ≤ 3. Here k = 1 + h/c = 1 + 0.6/0.4 = 2.5, so U = U(DR-04)/2.5.
    /// Reference values: the auditor's DR-04 part B (audit/r1/evidence/delta/dr04-joint-ae04c7d.md on the audit branch);
    /// column 0.4 × 0.4 m, C30/37 (f_cd = 17 MPa, A_c0·f_cd = 2720 kN), action at the slab top.
    /// </summary>
    public sealed class R1Audit_LocalBearingMomentTests
    {
        private static CalculationRecord Rc10(double n, double my, double mx = 0, double? gk = null, double gammaG = 1.35, double cx = 0.4, double cy = 0.4, double z = 0.6, double h = 0)
        {
            var i = R1AuditFixture.Load("ULS1", gammaG, R1AuditFixture.Act(z, h, n, my, mx: mx));
            i.ColumnPermanentCharacteristicKN = gk; i.ColumnPermanentProvenance = "test";
            return Detailing.LocalBearing(FoundationLoadAccounting.Evaluate(i), new ColumnFootprint(Length.Metres(cx), Length.Metres(cy), Length.Metres(0), Length.Metres(0)),
                Stress.Megapascals(30), R1AuditFixture.TestProfile);
        }

        private static double U(CalculationRecord r) => r.Result.Utilization!.Value.Value;

        [Theory]   // auditor: e/c, A_comp/A_c0, U on A_comp, U on A_eff
        [InlineData(2100, 225, 0.696, 1.108597, 1.662896)]      // row 8.8: 1.662896 before T5, 0.665158 now
        [InlineData(2100, 0, 1.000, 0.772059, 0.772059)]
        [InlineData(2100, 140, 1.000, 0.772059, 1.158088)]
        [InlineData(2100, 300, 0.429, 1.801471, 2.702206)]
        [InlineData(2600, 390, 0.375, 2.549020, 3.823529)]
        [InlineData(600, 90, 0.375, 0.588235, 0.882353)]
        public void DR04_part_B_the_more_conservative_basis_governs(double n, double m, double compShare, double uComp, double uEff)
        {
            var r = Rc10(n, m);
            Assert.Equal(2.5, r.Value("k_c"), 12);
            Assert.Equal(uEff / 2.5, U(r), 6);
            Assert.True(U(r) >= uComp / 2.5 - 1e-6);
            Assert.Equal(uEff / 2.5 > 1 ? CheckStatus.Fail : CheckStatus.NotVerified, r.Result.Status);      // RC10 stays a screening check: never PASS
            if (m == 0) { Assert.Equal(6800, r.Value("F_Rdu"), 9); return; }
            Assert.Equal(compShare, r.Value("A_comp") / 0.16, 3);
            Assert.Equal(uComp, n / (r.Value("A_comp") * 17000), 6);
            Assert.Contains(r.Result.MissingInputs, x => x.Contains("AUD-R1-020"));            // G_k not declared: open item, never a final PASS
        }

        [Fact]
        public void Utilization_rises_with_the_moment_at_constant_N()
        {
            double last = 0;
            for (int m = 0; m <= 410; m += 10) { double u = U(Rc10(2100, m)); Assert.True(u > last, $"M {m}: {u} <= {last}"); last = u; }
        }

        [Theory]
        [InlineData(600, 120, 0)]      // e = c/2: on the edge
        [InlineData(600, 150, 0)]
        [InlineData(600, 0, -150)]
        [InlineData(600, 110, 125)]    // inside about y, outside about x
        public void Resultant_on_or_outside_the_joint_is_blocked(double n, double my, double mx)
        {
            var r = Rc10(n, my, mx);
            Assert.Equal(CheckStatus.Blocked, r.Result.Status);
            Assert.Contains("Joint tension", r.Result.Reason);
            Assert.Contains("AUD-R1-022", r.Result.Reason);
        }

        [Fact]
        public void Rectangular_biaxial_joint_uses_the_right_axis_and_the_smaller_area()
        {
            // 0.3 × 0.6, N 1000, M_y 50 (e_x 0.05), M_x 60 (e_y 0.06): A_eff = (0.3 − 0.10)(0.6 − 0.12) = 0.096 m²
            var r = Rc10(1000, 50, 60, cx: 0.3, cy: 0.6);
            Assert.Equal(0.096, r.Value("A_eff"), 12);
            Assert.Equal(1 + 0.6 / 0.48, r.Value("k_c"), 12);                                          // the longer side limits the depth rule
            Assert.Equal(1000 / (0.096 * 17000 * 2.25), U(r), 9);
            foreach (var (cx, cy) in new[] { (0.4, 0.4), (0.3, 0.6), (0.25, 0.8) })
                foreach (var sx in new[] { -0.45, -0.2, 0.0, 0.1, 0.3, 0.45 })
                    foreach (var sy in new[] { -0.4, 0.0, 0.15, 0.45 })
                    {
                        var b = Rc10(900, sx * cx * 900, sy * cy * 900, cx: cx, cy: cy);
                        Assert.NotEqual(CheckStatus.Blocked, b.Result.Status);
                        Assert.True(U(b) >= 900 / (cx * cy * 17000) / 3 * (1 - 1e-12));                   // never below the 3.0 cap on the full area
                        if (sx == 0 && sy == 0) continue;
                        Assert.Equal(Math.Min(b.Value("A_comp"), b.Value("A_eff")) * 17000 * b.Value("k_c"), b.Value("F_Rdu"), 6);
                    }
        }

        [Fact]
        public void Joint_state_is_the_one_RC09_uses_and_the_moment_is_taken_at_the_joint()
        {
            // row 8.8 as stated at the founding plane: (H 75, M 270) at z = 0 → 225 kN·m at the joint
            var act = R1AuditFixture.Act(0, 75, 2100, 270); var m = R1AuditFixture.Model(act);
            var i = m.Combinations[1].Input; i.PermanentFactor = 1.0; i.ColumnPermanentCharacteristicKN = 2100; i.ColumnPermanentProvenance = "test";
            var d = m.Design(); var rc09 = R1AuditFixture.Uls(d, RestrictedDomain.InterfaceShearCheckId); var rc10 = R1AuditFixture.Uls(d, Detailing.LocalBearingCheckId);
            Assert.Equal(225, rc10.Value("M_y,int"), 9);
            Assert.Equal(rc09.Value("A_comp") / 1e6, rc10.Value("A_comp"), 12);
            Assert.Equal(1.662896 / 2.5, U(rc10), 6);
            Assert.Equal(CheckStatus.NotVerified, rc10.Result.Status);                          // was FAIL at 1.6629; P01/P03 stay provisional
        }

        [Fact]
        public void Declared_split_also_evaluates_the_minimum_normal_force_and_keeps_the_worse_state()
        {
            // N 2100, M 225, G_k 1000: N_min = 1000, e = 0.225 m ≥ c/2 → no compression-only equilibrium
            Assert.Equal(CheckStatus.Blocked, Rc10(2100, 225, gk: 1000).Result.Status);
            // N 1000, M 120, G_k 700: N_comb e 0.12 → 1000/(0.16·0.4·17000) = 0.919118; N_min 700, e 0.171429 → 700/(0.0571429·0.4·17000·2.5) = 0.720588
            var r = Rc10(1000, 120, gk: 700);
            Assert.Equal(700 / ((0.4 - 2 * 120.0 / 700) * 0.4 * 17000 * 2.5), U(r), 9);
            Assert.Equal(700, r.Value("N_Ed"), 9);
            Assert.Equal(1000, r.Value("N_comb"), 9);
            // small moment: the larger force governs
            Assert.Equal(1000, Rc10(1000, 10, gk: 700).Value("N_Ed"), 9);
            // no declared split: evaluated with the combination, and the open item says so
            Assert.Contains(Rc10(1000, 120).Result.MissingInputs, x => x.Contains("minimum normal force is not evaluated"));
            Assert.Equal(CheckStatus.Blocked, Rc10(100, 5, gk: 300).Result.Status);              // N_min = 300 + (100 − 405) < 0 with a moment
            Assert.Equal(CheckStatus.NotVerified, Rc10(100, 0, gk: 300).Result.Status);          // no moment: as before
        }

        private static double K(double L, double B, double h, double cx, double cy, double x0, double y0, double n, double my, double mx)
        {
            var i = R1AuditFixture.Load("ULS1", 1.35, R1AuditFixture.Act(h, 0, n, my, mx: mx)); i.L = Length.Metres(L); i.B = Length.Metres(B); i.Thickness = Length.Metres(h);
            i.StructuralAction = new Ksd.Engineering.Actions.PointAction(new Ksd.Engineering.Actions.Point3(x0, y0, h), i.StructuralAction.F, i.StructuralAction.M, "t");
            i.FoundingDepth = Length.Metres(Math.Max(1.5, h));
            return Detailing.LocalBearing(FoundationLoadAccounting.Evaluate(i), new ColumnFootprint(Length.Metres(cx), Length.Metres(cy), Length.Metres(x0), Length.Metres(y0)),
                Stress.Megapascals(30), R1AuditFixture.TestProfile).Value("k_c");
        }

        [Theory]   // Fig. 6.29: one scale, concentric with the line of action; every limit governs once
        [InlineData(3, 3, 1.0, 0.4, 0.4, 0, 0, 0, 0, 3)]                        // cap: 1 + 1.0/0.4 = 3.5
        [InlineData(3, 3, 0.6, 0.4, 0.6, 0, 0, 0, 0, 2)]                        // depth, longer side: 1 + 0.6/0.6
        [InlineData(3, 0.8, 0.6, 0.4, 0.4, 0, 0, 0, 0, 2)]                      // plan: 0.8/0.4
        [InlineData(3, 3, 0.6, 0.4, 0.4, 1.2, 0, 0, 0, 1.5)]                    // column 0.1 m from the edge: (3 − 2.4)/0.4
        [InlineData(3, 3, 0.6, 0.4, 0.4, 1.2, 0, 50, 0, 0.5 / 0.3)]            // +M_y moves the load 0.05 m towards that edge: b_1 0.3, (3 − 2.5)/0.3
        [InlineData(3, 3, 0.6, 0.4, 0.4, 1.2, 0, -50, 0, 0.7 / 0.3)]           // −M_y moves it away: (3 − 2.3)/0.3
        [InlineData(3, 3, 0.6, 0.4, 0.4, 0, 1.2, 0, -50, 0.5 / 0.3)]           // −M_x moves it towards +y
        [InlineData(3, 1.5, 0.6, 3, 0.25, 0, 0, 0, 0, 1)]                       // wall over the full length: a similar, larger area does not fit
        public void Distribution_area_limits(double L, double B, double h, double cx, double cy, double x0, double y0, double my, double mx, double k) =>
            Assert.Equal(k, K(L, B, h, cx, cy, x0, y0, 1000, my, mx), 9);
    }
}
