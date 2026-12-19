using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Xunit;
using V = Ksd.Engineering.Pipeline.AnalyticalApplicabilityCandidate.Verdict;

namespace Ksd.Core.Tests
{
    /// <summary>R1-T8 (gate 5, PO decision P5): overhang/h ≤ 2.0 for the rigid-footing method, peak pressure × 1.07 in the bearing checks, NOT VERIFIED outside.</summary>
    public sealed class R1Audit_AnalyticalDomainTests
    {
        private static FootingDesignResult Design(double side, double h, double n = 1500, double my = 0, CodeProfile? profile = null)
        {
            var m = R1AuditFixture.Model(R1AuditFixture.Act(h, 0, n, my), R1AuditFixture.Act(h, 0, n / 1.4, my / 1.4)); m.L = m.B = Length.Metres(side); m.Thickness = Length.Metres(h);
            m.Layout = new ReinforcementLayout(Length.Metres(h), new FaceReinforcement(Length.Millimetres(60), new BarLayer(16, 125), new BarLayer(16, 125), LayerDirection.X));
            foreach (var c in m.Combinations) { c.Input.L = m.L; c.Input.B = m.B; c.Input.Thickness = m.Thickness; }
            if (profile != null) m.Profile = profile;
            return m.Design();
        }

        [Theory]   // column 0.4 m: overhang = side/2 − 0.2
        [InlineData(2.8, 0.6, true)]       // 1.2/0.6 = 2.0 exactly: inside
        [InlineData(2.0, 0.4, true)]       // 0.8/0.4 = 2.0 exactly
        [InlineData(2.802, 0.6, false)]    // 2.0017
        [InlineData(3.0, 0.6, false)]      // rows 3.3 and 8.8: 2.167
        public void The_limit_itself_is_inside(double side, double h, bool inside)
        {
            var r = Design(side, h);
            Assert.Equal(inside ? V.WithinCandidateDomain : V.OutsideCandidateDomain, r.Domain.Verdict);
            Assert.Null(r.Domain.RelativeStiffness);                                                  // K_r is not part of the decision
            Assert.Equal(!inside, r[Flexure.CheckId]!.Details.Any(d => d.Result.MissingInputs.Any(x => x.Contains("FEM required"))));
        }

        [Fact]
        public void Outside_the_pressure_checks_are_not_verified_and_nothing_else_changes()
        {
            var r = Design(3.0, 0.6);
            foreach (var s in r.Sets)
                foreach (var d in s.Details.Where(d => d.Result.Utilization.HasValue))
                {
                    bool note = d.Result.Reason?.Contains("FEM required") == true;
                    if (!AnalyticalDomain.PressureChecks.Contains(s.CheckId)) { Assert.False(note, s.CheckId); continue; }
                    if (d.Result.Utilization!.Value.Value > 1) Assert.Equal(CheckStatus.Fail, d.Result.Status);       // a computed failure stays visible
                    else { Assert.Equal(CheckStatus.NotVerified, d.Result.Status); Assert.True(note, s.CheckId); }
                }
            Assert.Contains(r[ConcentricPunching.FaceCheckId]!.Details, d => d.Result.Status == CheckStatus.Pass);    // RC07 takes N, not the soil pressure
            Assert.Contains(Design(2.8, 0.6)[ConcentricPunching.CheckId]!.Details, d => d.Result.Status == CheckStatus.Pass);
            // row 8.8: RC04 stays FAIL
            Assert.Equal(CheckStatus.Fail, R1AuditFixture.Uls(R1AuditFixture.Model(R1AuditFixture.Act(0.6, 75, 2100, 225)).Design(), OneWayShear.CheckId).Result.Status);
        }

        [Fact]
        public void Blocked_by_an_unresolved_parameter_is_not_softened()
        {
            CheckStatus S(double side) => Design(side, 0.6, profile: EthEc2015.Seed()).Summary.Rows.Single(x => x.CheckId == GeotechnicalChecks.BearingUls).Status;
            Assert.Equal(CheckStatus.Blocked, S(2.8)); Assert.Equal(CheckStatus.Blocked, S(3.0));
        }

        [Fact]
        public void The_peak_factor_is_applied_once_and_only_to_the_allowable_pressure_check()
        {
            var r = Design(2.8, 0.6, my: 60); var l = r.Loads.Single(x => x.LoadCaseId == "SLS1"); var sls = r[GeotechnicalChecks.BearingSls]!.Governing;
            double peak = l.Contact!.MaxPressure.Kilopascal;
            Assert.Equal(peak, sls.Value("p'_max"), 9);                                               // the solution itself is unchanged
            Assert.Equal(1.07 * peak, sls.Value("q_gross,max"), 9);
            Assert.Equal(1.07 * peak / 250, sls.Result.Utilization!.Value.Value, 9);
            var uls = r.Loads.Single(x => x.LoadCaseId == "ULS1");
            Assert.Equal(uls.EffectiveVerticalKN, r[GeotechnicalChecks.BearingUls]!.Governing.Value("V_d"), 9);          // effective area: no peak pressure in the check
            foreach (var d in r.Sets.SelectMany(s => s.Details)) Assert.Equal(d.Result.CheckId == GeotechnicalChecks.BearingSls ? 1 : 0, d.Trace.Count(t => t.Symbol == "k_p"));
            // structural demand from the unfactored pressure: total upward force on one side of the column face
            var fx = r[Flexure.CheckId]!.Details.First(d => d.LoadCaseId == "ULS1" && d.Location.StartsWith("X"));
            var direct = Flexure.Evaluate(uls, new ColumnFootprint(Length.Metres(0.4), Length.Metres(0.4), Length.Metres(0), Length.Metres(0)), r.ActualLayout!, Stress.Megapascals(30), R1AuditFixture.TestProfile)
                .Flexure.Details.First(d => d.Location == fx.Location);
            Assert.Equal(direct.Result.Utilization!.Value.Value, fx.Result.Utilization!.Value.Value, 12);
        }
    }
}
