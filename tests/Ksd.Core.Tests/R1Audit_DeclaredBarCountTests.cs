using System;
using System.Linq;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Pipeline;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>R1-T7 (AUD-R1-027): RC12 §9.8.2.2 uses the bars of the declared layout, not a second count from the equivalent spacing W/n.</summary>
    public sealed class R1Audit_DeclaredBarCountTests
    {
        private static (double As, double PerMetre) Run(double w, double phi, double s)
        {
            var act = R1AuditFixture.Act(0.6, 0, 1500, 0); var m = R1AuditFixture.Model(act); m.B = Length.Metres(w); m.L = Length.Metres(w);
            m.Layout = new ReinforcementLayout(Length.Millimetres(600), new FaceReinforcement(Length.Millimetres(60), new BarLayer(phi, s), new BarLayer(phi, s), LayerDirection.X));
            foreach (var c in m.Combinations) { c.Input.L = m.L; c.Input.B = m.B; }
            var r = m.Design();
            return (r[Detailing.AnchorageCheckId]!.Details.First(d => d.LoadCaseId == "ULS1" && d.Location.StartsWith("bottom bars spanning X, +", StringComparison.Ordinal)).Value("A_s"),
                r.ActualLayout!.Bottom.BarsX.SpacingMm);
        }

        [Fact]   // register acceptance: width 3.72 m, Ø12@100, cover 60: 36 bars, A_s 4072 mm² (3958 mm² with 35 bars before)
        public void The_declared_36_bars_are_used()
        {
            var (a, s) = Run(3.72, 12, 100);
            Assert.Equal(36 * Math.PI * 36, a, 6); Assert.Equal(4072, Math.Round(a));
            Assert.True(s < 2 * 60 + 12);
        }

        [Fact]   // where W/n ≥ 2c + φ the second count gave the same number, so nothing changes; everywhere RC12 now agrees with W/n
        public void No_change_where_the_equivalent_spacing_is_at_least_2c_plus_phi()
        {
            int same = 0, corrected = 0;
            foreach (var w in new[] { 1.5, 1.83, 2.2, 2.9, 3.0, 3.72, 4.1 }) foreach (var phi in new[] { 12.0, 16, 25 }) foreach (var s in new[] { 100.0, 125, 150, 200, 250 })
            {
                var (a, eq) = Run(w, phi, s); double bar = Math.PI * phi * phi / 4, before = (Math.Floor((w * 1000 - 120 - phi) / eq + 1e-9) + 1) * bar;
                Assert.Equal(w * 1000 / eq * bar, a, 6);
                if (eq >= 120 + phi) { Assert.Equal(before, a, 6); same++; } else if (Math.Abs(before - a) > 1) { Assert.True(a > before); corrected++; }
            }
            Assert.True(same > 20 && corrected > 5, $"{same} / {corrected}");
        }
    }
}
