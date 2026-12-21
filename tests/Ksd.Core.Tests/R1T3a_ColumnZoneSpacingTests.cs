using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Optimization;
using Ksd.Engineering.Pipeline;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// R1-T3a (AUD-R1-018, PM conservative default, PO to confirm): bottom bars crossing the column zone (column face + d on each side)
    /// are spaced at most min(2h, 250 mm), CES 149 / EN 1992-1-1 §9.3.1.1(3). Elsewhere the limits are unchanged.
    /// </summary>
    public sealed class R1T3a_ColumnZoneSpacingTests
    {
        private static readonly DetailingInput Dg = new DetailingInput { AggregateSizeMm = 20 };
        private static CalculationRecord[] Zone(CalculationSet s) => s.Details.Where(d => d.Location.Contains("column zone")).ToArray();
        private static CalculationRecord[] Other(CalculationSet s) => s.Details.Where(d => !d.Location.Contains("column zone")).ToArray();

        [Fact]
        public void Parameters_are_pending_in_the_seed_and_2_and_250_in_the_test_profiles()
        {
            foreach (var (id, v) in new[] { ("P43", 2.0), ("P44", 250.0) })
            {
                var seed = B3.Seed.Get(id);
                Assert.Null(seed.Value); Assert.Equal(SourceType.PendingVerification, seed.SourceType); Assert.Equal("§9.3.1.1(3)", seed.Clause);
                Assert.Equal(v, B7.Profile.ValueOf(id));
            }
            Assert.True(CheckDefinitionRegistry.Controlled.TryGet(Detailing.SpacingCheckId, out var def));
            Assert.Contains("P43", def.RequiredParameterIds); Assert.Contains("P44", def.RequiredParameterIds);
            // seed profile: the zone limit cannot be evaluated, so RC12-SPACING is BLOCKED naming the parameters
            var blocked = Detailing.Spacing(B5.Lay(600, 60, 16, 150), B5.L3, B5.L3, Dg, "L", B3.Seed, B3.Col(0.5)).Governing.Result;
            Assert.Equal(CheckStatus.Blocked, blocked.Status); Assert.Contains("P43", blocked.Reason);
        }

        [Theory]   // declared bottom layout above the zone limit: FAIL with the clause; U = s / min(2h, 250)
        [InlineData(600, 300, 250)]
        [InlineData(600, 400, 250)]   // within the general limit min(3h, 400) = 400, so PASS before T3a
        [InlineData(100, 220, 200)]   // 2h governs
        public void Bottom_bars_above_the_zone_limit_fail(double h, double s, double smaxCol)
        {
            var set = Detailing.Spacing(B5.Lay(h, 30, 10, s), B5.L3, B5.L3, Dg, "L", B7.Profile, B3.Col(0.5));
            var zone = Zone(set);
            Assert.Equal(2, zone.Length);
            foreach (var z in zone)
            {
                Assert.Equal(CheckStatus.Fail, z.Result.Status);
                B3.U(z.Result.Utilization!.Value.Value, s / smaxCol);
                Assert.Equal(smaxCol, z.Value("s_max,col"), 12);
                Assert.Contains("§9.3.1.1(3)", z.Location);
                Assert.Contains(z.Trace, t => t.Symbol == "s_max,col" && t.Source.Contains("§9.3.1.1(3)") && t.Source.Contains("AUD-R1-018"));
            }
            Assert.Equal(CheckStatus.Fail, set.Governing.Result.Status);
            // the general records are computed as before (no column)
            AssertSame(Other(set), Detailing.Spacing(B5.Lay(h, 30, 10, s), B5.L3, B5.L3, Dg, "L", B7.Profile).Details);
        }

        [Fact]
        public void Zone_geometry_counts_the_bars_under_the_column_and_its_d()
        {
            // 3000 mm wide, cover 60, φ20 at 150: n = floor(2860/150) + 1 = 20 bars, edge distance 75 (bars at ±75, ±225, …, ±1425);
            // bottom X bars d = 600 − 60 − 10 = 530
            var set = Detailing.Spacing(B5.Lay(600, 60, 20, 150), B5.L3, B5.L3, Dg, "L", B7.Profile, B3.Col(0.5));
            var x = Zone(set).Single(z => z.Location.StartsWith("bottom bars spanning X"));
            Assert.Equal(530, x.Value("d"), 9);
            Assert.Equal(500 + 2 * 530, x.Value("w_col,zone"), 9);       // −780 … +780 mm about the centre
            Assert.Equal(10, x.Value("n_col,zone"), 9);                  // bars at ±75, ±225, ±375, ±525, ±675
            B3.U(x.Result.Utilization!.Value.Value, 150.0 / 250);
            // an offset column: the zone is clipped at the footing edge
            var off = Zone(Detailing.Spacing(B5.Lay(600, 60, 20, 150), B5.L3, B5.L3, Dg, "L", B7.Profile, B3.Col(0.5, 0, 1.2))).Single(z => z.Location.StartsWith("bottom bars spanning X"));
            Assert.Equal(1500 - (1200 - 780), off.Value("w_col,zone"), 9);
        }

        [Theory]   // where the limit is met, the records that existed before are identical and the zone records are within the limit
        [InlineData(300, 100)]
        [InlineData(300, 150)]
        [InlineData(400, 200)]
        [InlineData(600, 250)]
        [InlineData(1000, 250)]
        [InlineData(125, 250)]   // 2h = 250 exactly
        public void Results_are_unchanged_where_the_limit_is_met(double h, double s)
        {
            var lay = B5.Lay(h, 30, 10, s, new FaceReinforcement(Length.Millimetres(30), new BarLayer(10, 350), new BarLayer(10, 350), LayerDirection.X));
            var with = Detailing.Spacing(lay, B5.L3, B5.L3, Dg, "L", B7.Profile, B3.Col(0.5));
            var before = Detailing.Spacing(lay, B5.L3, B5.L3, Dg, "L", B7.Profile);
            AssertSame(Other(with), before.Details);
            Assert.All(Zone(with), z => Assert.True(z.Result.Utilization!.Value.Value <= 1 + 1e-12));
            Assert.Equal(before.Governing.Result.Status, with.Governing.Result.Status);
            Assert.DoesNotContain(Zone(with), z => z.Location.StartsWith("top"));   // top bars keep the general limit only
        }

        [Fact]
        public void Top_bars_and_F02_keep_the_general_limit()
        {
            var top = new FaceReinforcement(Length.Millimetres(60), new BarLayer(16, 350), new BarLayer(16, 350), LayerDirection.X);
            var set = Detailing.Spacing(B5.Lay(600, 60, 16, 150, top), B5.L3, B5.L3, Dg, "L", B7.Profile, B3.Col(0.5));
            Assert.Equal(2, Zone(set).Length);
            Assert.All(set.Details.Where(d => d.Location.StartsWith("top")), d => Assert.NotEqual(CheckStatus.Fail, d.Result.Status));   // 350 ≤ 400
            // F02 wall footing: no column zone record in the pipeline
            var w = B11.F02("W1", 0.3, 300, B7.Profile);
            var r = w.WithGeometry(w.L, w.B, w.Thickness, B8.Lay(600, new BarLayer(16, 300), new BarLayer(16, 300))).Design();
            Assert.Empty(Zone(r[Detailing.SpacingCheckId]!));
        }

        [Fact]
        public void Pipeline_declared_layout_above_the_limit_fails_RC12_and_at_the_limit_is_unchanged()
        {
            var m = B8.F01("Z1", 0.5, 1500, ("ULS", 2100));
            m.Layout = B8.Lay(600, new BarLayer(16, 300), new BarLayer(16, 300));
            var r = m.Design(); var set = r[Detailing.SpacingCheckId]!;
            Assert.Equal(CheckStatus.Fail, set.Governing.Result.Status);
            Assert.Contains("column zone", set.Governing.Location);
            var row = Assert.Single(r.Summary.Rows, x => x.CheckId == Detailing.SpacingCheckId);
            Assert.Equal(CheckStatus.Fail, row.ComputedStatus); Assert.True(row.UnderlyingFailure); Assert.Contains("column zone", row.GoverningLocation);
            Assert.NotEqual(CheckStatus.Pass, r.Summary.Verdict);

            m.Layout = B8.Lay(600, new BarLayer(16, 250), new BarLayer(16, 250));
            var ok = m.Design()[Detailing.SpacingCheckId]!;
            Assert.All(Zone(ok), z => Assert.Equal(1.0, z.Result.Utilization!.Value.Value, 12));
            Assert.NotEqual(CheckStatus.Fail, ok.Governing.Result.Status);
        }

        [Fact]
        public void Generated_layouts_respect_the_zone_limit()
        {
            foreach (var (n, mode) in new[] { (900.0, PlanMode.Square), (1500.0, PlanMode.Square), (2400.0, PlanMode.Independent) })
            {
                var m = B8.F01("G" + n, 0.5, n, ("ULS", 1.4 * n));
                var best = FootingSizer.Size(m, new SizingPreferences { Mode = mode }).Best!;
                Assert.All(Zone(best.Result![Detailing.SpacingCheckId]!), z => Assert.True(z.Result.Utilization!.Value.Value <= 1 + 1e-12));
                Assert.True(best.Layout.Bottom.BarsX.SpacingMm <= 250 && best.Layout.Bottom.BarsY.SpacingMm <= 250);
            }
        }

        private static void AssertSame(CalculationRecord[] a, System.Collections.Generic.IReadOnlyList<CalculationRecord> b)
        {
            Assert.Equal(b.Count, a.Length);
            for (int i = 0; i < a.Length; i++)
            {
                Assert.Equal(b[i].Location, a[i].Location); Assert.Equal(b[i].Result.Status, a[i].Result.Status);
                Assert.Equal(b[i].Result.Utilization?.Value, a[i].Result.Utilization?.Value);
                Assert.Equal(b[i].Trace.Select(t => t.Symbol + "=" + t.Value), a[i].Trace.Select(t => t.Symbol + "=" + t.Value));
            }
        }
    }
}
