using System;
using System.Linq;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// R1 audit CI-8 / AUD-R1-007: A_s,min benchmark evidence on the verified engine formula basis
    /// f_ctm = 0.30·f_ck^(2/3) (CES 149 Table 3.1 expression), A_s,min = max(0.26·f_ctm/f_yk, 0.0013)·b_t·d.
    /// The tabulated-f_ctm values in the earlier EV-04 benchmark rows are NOT the engine basis (see
    /// evidence/ev-04/ev04_benchmarks.py, rows B.As,min[formula] vs B.As,min[table]); table vs formula is a PO decision.
    /// </summary>
    public class R1Audit_MinimumReinforcementTests
    {
        private static double AsMin(double fck)
        {
            var lay = R1AuditFixture.Model(R1AuditFixture.Act(0, 0, 1000, 0)).Layout;
            var set = Detailing.ReinforcementLimits(lay, Length.Metres(3), Length.Metres(3), Stress.Megapascals(fck), R1AuditFixture.TestProfile, "(layout)");
            var x = set.Details.Single(d => d.Location.StartsWith("bottom bars spanning X (A_s,min)"));
            Assert.Equal(532, x.Value("d"), 9);
            Assert.Equal(3000, x.Value("b_t"), 0);
            return x.Value("A_s,min");
        }

        [Fact]
        public void C25_b3000_d532_matches_formula_benchmark_2128_71()
        {
            double v = AsMin(25);
            Assert.True(Math.Abs(v - 2128.71) / 2128.71 <= 0.005, $"A_s,min {v} vs formula benchmark 2128.71");
            Assert.True(Math.Abs(v - 2157.79) / 2157.79 > 0.005, "engine must not be on the tabulated f_ctm basis");
        }

        [Theory]
        [InlineData(20)]
        [InlineData(25)]
        [InlineData(30)]
        [InlineData(35)]
        public void Engine_equals_closed_form_across_grades(double fck)
        {
            double fctm = 0.30 * Math.Pow(fck, 2.0 / 3.0);
            double expected = Math.Max(0.26 * fctm / 500.0, 0.0013) * 3000 * 532;
            Assert.Equal(expected, AsMin(fck), 6);
        }
    }
}
