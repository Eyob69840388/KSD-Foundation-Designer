using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// R1 audit W04 (gate 4): numerical benchmarks for the INACTIVE eccentric punching candidate (CES 149 Eq. 6.51).
    /// Independent references:
    /// (1) the auditor's oracle values for probe D1 (audit/r1/02-Findings-Register.md, AUD-R1-001): 0.8501 / 1.0346 / 1.0542;
    /// (2) a closed-form hand calculation of β at a = 2d.
    /// RC06 itself must remain BLOCKED for these cases (gate 4 not approved).
    /// </summary>
    public class R1Audit_EccentricPunchingCandidateTests
    {
        private static (EccentricPunchingCandidate.Result c, CalculationRecord rc06) D1(double n, double h, double mTop)
        {
            var m = R1AuditFixture.Model(R1AuditFixture.Act(0.6, h, n, mTop));
            var r = m.Design();
            var loads = r.Loads.Single(l => l.LoadCaseId == "ULS1");
            var col = new ColumnFootprint(Length.Metres(0.4), Length.Metres(0.4), Length.Metres(0), Length.Metres(0));
            var c = EccentricPunchingCandidate.Evaluate(loads, col, r.ActualLayout!.ToSlabReinforcement(), Stress.Megapascals(30), R1AuditFixture.TestProfile);
            return (c, R1AuditFixture.Uls(r, ConcentricPunching.CheckId));
        }

        [Theory]
        [InlineData(2100, 75, -45, 0.8501)]
        [InlineData(2500, 150, -90, 1.0346)]
        [InlineData(2550, 150, -90, 1.0542)]
        public void D1_candidate_reproduces_independent_oracle_and_RC06_agrees(double n, double h, double mTop, double oracleU)
        {
            var (c, rc06) = D1(n, h, mTop);
            Assert.True(c.InScope, c.OutOfScopeReason);
            Assert.Equal(mTop, c.My, 9);                          // M_y at the slab top = applied column-top moment (base moment cancelled by H·h)
            Assert.True(Math.Abs(c.U - oracleU) <= 1e-3, $"candidate U {c.U} vs oracle {oracleU}");
            Assert.True(c.Beta > 1);
            Assert.True(Math.Abs(rc06.Result.Utilization!.Value.Value - oracleU) <= 1e-4);  // R1-T2: RC06 now evaluates these cases
        }

        [Fact]
        public void Beta_closed_form_at_2d_hand_calculation()
        {
            // c1 = c2 = 0.4 m, d = 0.524 m, a = 2d = 1.048 m, V_red = 1000 kN, M = 100 kN·m, k = 0.60 (Table 6.1, c1/c2 = 1)
            double a = 1.048, c = 0.4;
            double W = c * c / 2 + c * c + 4 * c * 0.524 + 16 * 0.524 * 0.524 + 2 * Math.PI * 0.524 * c; // Eq. 6.41 at 2d
            Assert.Equal(W, EccentricPunchingCandidate.W(c, c, a), 12);
            double u = 4 * c + 2 * Math.PI * a;
            double expectedBeta = 1 + 0.6 * 100 * u / (1000 * W);
            EccentricPunchingCandidate.UtilizationAt(a, c, c, 0.524, 0.5, 1000, 0, 0, 0, 0, 100, out var beta, out var vred, out _, out _);
            Assert.Equal(1000, vred, 9);
            Assert.Equal(expectedBeta, beta, 12);
        }

        [Theory]
        [InlineData(0.25, 0.45)]
        [InlineData(0.5, 0.45)]
        [InlineData(0.75, 0.525)]
        [InlineData(1.0, 0.60)]
        [InlineData(1.5, 0.65)]
        [InlineData(2.0, 0.70)]
        [InlineData(3.0, 0.80)]
        [InlineData(5.0, 0.80)]
        public void Table_6_1_k_interpolation(double ratio, double k) => Assert.Equal(k, EccentricPunchingCandidate.K(ratio, 1.0), 12);

        [Fact]
        public void Biaxial_is_linear_sum_of_axis_terms_and_concentric_gives_beta_one()
        {
            double a = 0.5, cx = 0.6, cy = 0.4;
            EccentricPunchingCandidate.UtilizationAt(a, cx, cy, 0.5, 0.5, 1500, 0, 0, 0, 0, 0, out var b0, out _, out _, out _);
            Assert.Equal(1.0, b0, 15);
            EccentricPunchingCandidate.UtilizationAt(a, cx, cy, 0.5, 0.5, 1500, 0, 0, 0, 0, 80, out var bY, out _, out _, out _);
            EccentricPunchingCandidate.UtilizationAt(a, cx, cy, 0.5, 0.5, 1500, 0, 0, 0, 60, 0, out var bX, out _, out _, out _);
            EccentricPunchingCandidate.UtilizationAt(a, cx, cy, 0.5, 0.5, 1500, 0, 0, 0, 60, 80, out var bXY, out _, out _, out _);
            Assert.Equal(1 + (bX - 1) + (bY - 1), bXY, 12);
            EccentricPunchingCandidate.UtilizationAt(a, cx, cy, 0.5, 0.5, 1500, 0, 0, 0, -60, -80, out var bNeg, out _, out _, out _);
            Assert.Equal(bXY, bNeg, 12);
        }

        [Fact]
        public void Concentric_candidate_equals_RC06()
        {
            var (c, rc06) = D1(2100, 0, 0);
            Assert.Equal(CheckStatus.NotVerified, rc06.Result.Status);       // U unchanged; overhang/h = 2.17 > 2.0 (R1-T8, P5; PASS before)
            Assert.Contains("FEM required", rc06.Result.Reason);
            Assert.Equal(1.0, c.Beta, 12);
            Assert.Equal(rc06.Result.Utilization!.Value.Value, c.U, 9);
        }

        [Fact]
        public void Partial_contact_is_out_of_candidate_scope()
        {
            var (c, rc06) = D1(600, 0, 600);   // e = 1.0 m > L/6 = 0.5 m at the base
            Assert.False(c.InScope);
            Assert.Contains("EP-5", c.OutOfScopeReason);
            Assert.Equal(CheckStatus.Blocked, rc06.Result.Status);
        }
    }
}
