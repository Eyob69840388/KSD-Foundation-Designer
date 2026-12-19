using System;
using System.Linq;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// R1 audit CI-8 / AUD-R1-007: A_s,min = max(0.26·f_ctm/f_yk, 0.0013)·b_t·d. Since R1-T10 (PO decision P8) f_ctm is the tabulated value of
    /// EN 1992-1-1 Table 3.1 for the listed grades (evidence/ev-04/ev04_benchmarks.py, row B.As,min[table]); the formula remains for other grades.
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
        public void C25_b3000_d532_matches_table_benchmark_2157_79()
        {
            double v = AsMin(25);
            Assert.True(Math.Abs(v - 2157.79) / 2157.79 <= 0.005, $"A_s,min {v} vs table benchmark 2157.79");
            Assert.True(Math.Abs(v - 2128.71) / 2128.71 > 0.005, "engine must not be on the formula basis for a listed grade");
        }

        [Theory]
        [InlineData(20, 2.2)]
        [InlineData(25, 2.6)]
        [InlineData(30, 2.9)]
        [InlineData(35, 3.2)]
        [InlineData(40, 3.5)]
        [InlineData(45, 3.8)]
        [InlineData(50, 4.1)]
        [InlineData(28, 2.766263)]   // not a listed grade: 0.30·28^(2/3)
        public void Engine_equals_table_3_1_across_grades(double fck, double table)
        {
            double fctm = fck == 28 ? 0.30 * Math.Pow(fck, 2.0 / 3.0) : table;
            Assert.Equal(table, ConcreteStrength.Fctm(fck), 5);
            double expected = Math.Max(0.26 * fctm / 500.0, 0.0013) * 3000 * 532;
            Assert.Equal(expected, AsMin(fck), 6);
        }
    }
}
