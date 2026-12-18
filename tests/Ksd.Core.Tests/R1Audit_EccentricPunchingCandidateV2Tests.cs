using System;
using System.IO;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Xunit;
using V2 = Ksd.Engineering.Concrete.EccentricPunchingCandidateV2;

namespace Ksd.Core.Tests
{
    /// <summary>
    /// R1-N4: numerical benchmarks for the INACTIVE gate 4 candidate v2. References: brute-force area and line integration written for this test;
    /// the auditor's published values (audit/r1/evidence/standards-opinions.md on the audit branch); candidate v1 and RC06 where they apply.
    /// </summary>
    public sealed class R1Audit_EccentricPunchingCandidateV2Tests
    {
        private static FoundationLoadInput Load(double L, double B, double h, double df, double n, double gamma, double hor = 0, double my = 0, double mx = 0, double hy = 0)
        {
            var i = R1AuditFixture.Load("ULS1", gamma, R1AuditFixture.Act(h, hor, n, my, hy, mx));
            i.L = Length.Metres(L); i.B = Length.Metres(B); i.Thickness = Length.Metres(h); i.FoundingDepth = Length.Metres(df);
            return i;
        }

        private static V2.Result Run(FoundationLoadInput i, double cx, double cy, double phi, double s, double fck, bool deduct = true, bool straight = true)
        {
            var m = R1AuditFixture.Model(i.StructuralAction); double h = i.Thickness.Metre;
            m.L = i.L; m.B = i.B; m.Thickness = i.Thickness; m.ColumnCx = Length.Metres(cx); m.ColumnCy = Length.Metres(cy); m.Fck = Stress.Megapascals(fck);
            m.Layout = new ReinforcementLayout(Length.Metres(h), new FaceReinforcement(Length.Millimetres(60), new BarLayer(phi, s), new BarLayer(phi, s), LayerDirection.X));
            m.Combinations = new[] { new FootingCombination(i, DesignSituation.ULS) };
            var r = m.Design();
            return V2.Evaluate(r.Loads.Single(), new ColumnFootprint(Length.Metres(cx), Length.Metres(cy), Length.Metres(0), Length.Metres(0)),
                r.ActualLayout!.ToSlabReinforcement(), Stress.Megapascals(fck), R1AuditFixture.TestProfile, new V2.Options { DeductSoilPressureMoment = deduct, StraightPerimeters = straight });
        }

        [Theory]
        [InlineData(0.30, 0.20, 0.8, 0.9, 0.5)]     // inside
        [InlineData(0.30, 0.20, 0.8, 0.4, 0.6)]     // y edges cut
        [InlineData(0.15, 0.30, 0.3, 0.9, 0.7)]     // x edges cut
        [InlineData(0.25, 0.20, 0.5, 0.4, 0.55)]    // both cut
        [InlineData(0.25, 0.20, 0.5, 0.4, 0.63)]    // close to the corners (√(0.5² + 0.4²) = 0.6403)
        public void Cut_perimeter_closed_form_matches_brute_force_integration(double hx, double hy, double ex, double ey, double a)
        {
            var q = V2.Cut(hx, hy, ex, ey, a, a > ex, a > ey);
            const int n = 2000; double X = hx + ex, Y = hy + ey, A = 0, ixx = 0, iyy = 0, u = 0, wx = 0, wy = 0;
            for (int i = 0; i < n; i++)
            {
                // area: strips in x up to the perimeter with the exact height; second moment about the other axis from the strip
                double dx = Math.Min(X, hx + a) / n, x = (i + 0.5) * dx, s = Math.Max(0, x - hx), y = Math.Min(Y, hy + Math.Sqrt(a * a - s * s));
                A += y * dx; ixx += x * x * y * dx; iyy += y * y * y / 3 * dx;
                double dt = Math.PI / 2 / (500 * n);
                for (int j = 0; j < 500; j++) { double t = (i * 500 + j + 0.5) * dt, px = hx + a * Math.Cos(t), py = hy + a * Math.Sin(t); if (px <= X && py <= Y) { u += a * dt; wx += px * a * dt; wy += py * a * dt; } }
            }
            if (a <= ey) { u += hx; wx += hx * hx / 2; wy += hx * (hy + a); }
            if (a <= ex) { u += hy; wy += hy * hy / 2; wx += hy * (hx + a); }
            void Near(double expected, double actual) => Assert.True(Math.Abs(expected - actual) <= 3e-4 * expected, $"{actual} vs {expected}");
            Near(4 * u, q.U); Near(4 * A, q.Area); Near(4 * wx, q.Wx); Near(4 * wy, q.Wy); Near(4 * ixx, q.Ixx); Near(4 * iyy, q.Iyy);
        }

        [Fact]
        public void Geometry_limits_are_exact()
        {
            var q = V2.Cut(0.2, 0.3, 1, 1, 0.5, false, false);                                         // inside: Eq. 6.41 form and A(a) of RC06
            Assert.Equal(2 * 1.0 + 2 * Math.PI * 0.5, q.U, 12);
            Assert.Equal(0.24 + 2 * 1.0 * 0.5 + Math.PI * 0.25, q.Area, 12);
            Assert.Equal(EccentricPunchingCandidate.W(0.4, 0.6, 0.5), q.Wx, 12);
            Assert.Equal(EccentricPunchingCandidate.W(0.6, 0.4, 0.5), q.Wy, 12);
            var all = V2.Cut(0.25, 0.2, 0.5, 0.4, Math.Sqrt(0.41), true, true);                        // through the corners: the whole footing is inside
            Assert.Equal(0, all.U, 7); Assert.Equal(1.5 * 1.2, all.Area, 9);
            Assert.Equal(1.2 * Math.Pow(1.5, 3) / 12, all.Ixx, 9); Assert.Equal(1.5 * Math.Pow(1.2, 3) / 12, all.Iyy, 9);
            var s = V2.Straight(0.25, 0.2, 1.5, 0.6, 0.3, true);                                       // lines at x = ±0.55 across B = 1.2
            Assert.Equal(2.4, s.U, 12); Assert.Equal(1.32, s.Area, 12); Assert.Equal(2.4 * 0.55, s.Wx, 12); Assert.Equal(0.72, s.Wy, 12);
            Assert.Equal(1.2 * Math.Pow(1.1, 3) / 12, s.Ixx, 12); Assert.Equal(1.1 * Math.Pow(1.2, 3) / 12, s.Iyy, 12);
        }

        [Theory]   // auditor, N, H, M_int at the slab top of the 3 × 3 × 0.6 m footing: larger of M_int and M_int + H·t/2, no deduction
        [InlineData(2100, 75, 225, 0.9749, 247.5)]
        [InlineData(2100, 75, -45, 0.8501, -45)]
        [InlineData(2500, 150, -90, 1.0346, -90)]
        [InlineData(2550, 150, -90, 1.0542, -90)]
        [InlineData(2100, 75, 0, 0.8364, 22.5)]
        public void D2_reproduces_the_auditors_recommended_column(double n, double h, double m, double expected, double mEd)
        {
            var r = Run(Load(3, 3, 0.6, 1.5, n, 1.35, h, m), 0.4, 0.4, 16, 150, 30, deduct: false);
            Assert.True(r.InScope, r.OutOfScopeReason);
            Assert.Equal(mEd, r.MyEd, 9);
            Assert.True(Math.Abs(r.Overall.U - expected) < 6e-5, $"{r.Overall.U}");
            // the same moments about x, with H along y: M_x = −H_y·t/2 + …
            var rx = Run(Load(3, 3, 0.6, 1.5, n, 1.35, mx: -m, hy: h), 0.4, 0.4, 16, 150, 30, deduct: false);
            Assert.Equal(-mEd, rx.MxEd, 9);
            Assert.Equal(r.Overall.U, rx.Overall.U, 9);
        }

        [Theory]   // auditor's edge-cut table, concentric: footing, column, U inside, U cut (offset line only)
        [InlineData(2.494, 2.494, 0.6, 0.4, 0.4, 1.5, 16, 150, 30, 1500, 1.35, 0.5320, 0.1749)]      // EDGE-OUT
        [InlineData(3.4, 3.4, 0.9, 0.5, 0.5, 1.8, 12, 250, 20, 2500, 1.35, 0.5158, 0.18987)]         // VMIN: published 0.1906 with 400 arc points; the same method converges to 0.18987 (tools/r1-gate4-v2)
        public void D1_concentric_reproduces_the_auditors_cut_perimeters(double L, double B, double h, double cx, double cy, double df, int phi, int s, double fck, double n, double g, double inside, double cut)
        {
            var r = Run(Load(L, B, h, df, n, g), cx, cy, phi, s, fck, straight: false);
            Assert.True(r.InScope, r.OutOfScopeReason);
            Assert.True(Math.Abs(r.InsideOnly.U - inside) < 1.5e-4, $"{r.InsideOnly.U}");
            Assert.True(Math.Abs(r.CutOnly!.U - cut) < 1.5e-4, $"{r.CutOnly.U}");
            Assert.Equal(V2.PerimeterType.Inside, r.Overall.Type);
            Assert.False(r.EdgeReinforcementRequired);
        }

        [Fact]
        public void Matches_RC06_and_candidate_v1_where_no_edge_is_reached()
        {
            var act = R1AuditFixture.Act(0.6, 0, 2100, 0); var d = R1AuditFixture.Model(act).Design();
            var r = Run(Load(3, 3, 0.6, 1.5, 2100, 1.35), 0.4, 0.4, 16, 150, 30);
            Assert.Equal(R1AuditFixture.Uls(d, ConcentricPunching.CheckId).Result.Utilization!.Value.Value, r.Overall.U, 9);
            Assert.Null(r.CutOnly);
            var e = R1AuditFixture.Model(R1AuditFixture.Act(0.6, 0, 2100, 90, mx: 60)).Design();
            var v1 = EccentricPunchingCandidate.Evaluate(e.Loads.Single(l => l.LoadCaseId == "ULS1"), new ColumnFootprint(Length.Metres(0.4), Length.Metres(0.4), Length.Metres(0), Length.Metres(0)),
                e.ActualLayout!.ToSlabReinforcement(), Stress.Megapascals(30), R1AuditFixture.TestProfile);
            Assert.Equal(v1.U, Run(Load(3, 3, 0.6, 1.5, 2100, 1.35, my: 90, mx: 60), 0.4, 0.4, 16, 150, 30, deduct: false).Overall.U, 9);
            Assert.Equal(v1.Beta, Run(Load(3, 3, 0.6, 1.5, 2100, 1.35, my: 90, mx: 60), 0.4, 0.4, 16, 150, 30, deduct: false).Overall.Beta, 6);
        }

        [Fact]
        public void D3_deduction_is_signed_limited_and_switchable()
        {
            Assert.Equal(100, V2.Remaining(100, 100, 0.3, false), 12);
            Assert.Equal(70, V2.Remaining(100, 100, 0.3, true), 12);
            Assert.Equal(70, V2.Remaining(-100, -250, 0.3, true), 12);      // a larger base moment does not increase the relief beyond |M_Ed|·ratio
            Assert.Equal(88, V2.Remaining(100, 40, 0.3, true), 12);         // smaller base moment: smaller relief
            Assert.Equal(112, V2.Remaining(100, -40, 0.3, true), 12);       // opposite sign: the soil moment adds
            Assert.Equal(100, V2.Remaining(100, 0, 1, true), 12);
            Assert.Equal(0, V2.Remaining(0, 40, 0.3, true), 12);
            var i = Load(3, 3, 0.6, 1.5, 2100, 1.35, 0, 225);
            Assert.True(Run(i, 0.4, 0.4, 16, 150, 30).Overall.U < Run(i, 0.4, 0.4, 16, 150, 30, deduct: false).Overall.U);
        }

        [Fact]
        public void Narrow_footing_is_governed_by_a_cut_perimeter_and_flags_edge_reinforcement()
        {
            // auditor's sweep example 1.391 × 0.488 × 0.45 m, column 0.3 × 0.4 m, 400 kPa: U inside 0.0393, cut 0.2271 (offset line)
            var i = Load(1.391, 0.488, 0.45, 1.35, Math.Round(400 * 1.391 * 0.488), 1.35);
            var line = Run(i, 0.3, 0.4, 16, 125, 30, straight: false); var both = Run(i, 0.3, 0.4, 16, 125, 30);
            Assert.True(line.InScope, line.OutOfScopeReason);
            Assert.Equal(V2.PerimeterType.EdgeCut, line.Overall.Type);
            Assert.InRange(line.InsideOnly.U, 0.0385, 0.0401);
            Assert.InRange(line.Overall.U, 0.2225, 0.2317);
            Assert.True(both.Overall.U >= line.Overall.U);
            Assert.True(both.EdgeReinforcementRequired);                       // face 44 mm from the edge, d ≈ 374 mm
        }

        [Fact]
        public void Moment_left_at_the_corners_is_reported_as_unbounded()
        {
            var i = Load(1.6, 1.5, 0.8, 1.7, 700, 1.35, 0, 20);                  // √(0.6² + 0.55²) = 0.81 m < 2d ≈ 1.45 m
            var keep = Run(i, 0.4, 0.4, 16, 150, 30, deduct: false); var cut = Run(i, 0.4, 0.4, 16, 150, 30);
            Assert.True(keep.Overall.Unbounded); Assert.Equal(V2.PerimeterType.Corner, keep.Overall.Type);
            Assert.False(cut.Overall.Unbounded); Assert.True(cut.Overall.U < 1);
            Assert.False(Run(Load(1.6, 1.5, 0.8, 1.7, 700, 1.35), 0.4, 0.4, 16, 150, 30, deduct: false).Overall.Unbounded);
        }

        [Fact]
        public void Partial_contact_is_out_of_scope() =>
            Assert.Contains("EP-5", Run(Load(3, 3, 0.6, 1.5, 600, 1.35, 0, 600), 0.4, 0.4, 16, 150, 30).OutOfScopeReason);

        [Fact]
        public void Candidate_is_inactive_no_production_file_names_it_and_RC06_stays_blocked()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "KSD.FoundationDesigner.sln"))) dir = dir.Parent;
            var users = Directory.EnumerateFiles(Path.Combine(dir!.FullName, "src"), "*.cs", SearchOption.AllDirectories)
                .Where(f => Path.GetFileName(f) != "EccentricPunchingCandidateV2.cs" && File.ReadAllText(f).Contains("EccentricPunchingCandidateV2")).ToArray();
            Assert.Empty(users);
            Assert.Equal(CheckStatus.Blocked, R1AuditFixture.Uls(R1AuditFixture.Model(R1AuditFixture.Act(0.6, 75, 2100, 225)).Design(), ConcentricPunching.CheckId).Result.Status);
        }
    }
}
