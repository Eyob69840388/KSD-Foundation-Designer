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
    /// R1-N4: numerical benchmarks for the gate 4 method, active in RC06 since R1-T2 (the candidate's own N4 figures are unchanged). References: brute-force area and line integration written for this test;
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

        private static V2.Result Run(FoundationLoadInput i, double cx, double cy, double phi, double s, double fck, bool deduct = true, bool straight = true, bool symmetricCuts = false)
        {
            var m = R1AuditFixture.Model(i.StructuralAction); double h = i.Thickness.Metre;
            m.L = i.L; m.B = i.B; m.Thickness = i.Thickness; m.ColumnCx = Length.Metres(cx); m.ColumnCy = Length.Metres(cy); m.Fck = Stress.Megapascals(fck);
            m.Layout = new ReinforcementLayout(Length.Metres(h), new FaceReinforcement(Length.Millimetres(60), new BarLayer(phi, s), new BarLayer(phi, s), LayerDirection.X));
            m.Combinations = new[] { new FootingCombination(i, DesignSituation.ULS) };
            var r = m.Design();
            return V2.Evaluate(r.Loads.Single(), new ColumnFootprint(Length.Metres(cx), Length.Metres(cy), Length.Metres(0), Length.Metres(0)),
                r.ActualLayout!.ToSlabReinforcement(), Stress.Megapascals(fck), R1AuditFixture.TestProfile, new V2.Options { DeductSoilPressureMoment = deduct, StraightPerimeters = straight, EdgeColumnRuleOnSymmetricCuts = symmetricCuts });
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
        public void Production_RC06_uses_this_method()
        {
            // row 8.8 of the audit: M_Ed = 225 + 75·0.3 = 247.5 kN·m; U 0.9702 was published for the candidate and confirmed by the auditor (DR-07)
            var r = R1AuditFixture.Uls(R1AuditFixture.Model(R1AuditFixture.Act(0.6, 75, 2100, 225)).Design(), ConcentricPunching.CheckId);
            Assert.True(Math.Abs(r.Result.Utilization!.Value.Value - 0.9702) < 6e-5, r.Result.Utilization.ToString());
            Assert.Equal(247.5, r.Value("M_Ed,y"), 9);
            Assert.Equal(0, r.Value("perimeter_type"));
        }

        // ---------------------------------------------------------------- R1-T2: one-edge and corner shapes (Fig. 6.15, AUD-R1-026) and §6.4.3(4)–(5)

        [Theory]
        [InlineData(0.20, 0.15, 0.5, 0.4, 0.30)]
        [InlineData(0.15, 0.30, 0.9, 0.7, 0.60)]
        [InlineData(0.10, 0.60, 0.1, 0.9, 0.09)]    // the centroid of the one-edge perimeter lies outside the leg
        public void One_edge_and_corner_closed_forms_match_brute_force(double hx, double hy, double ex, double ey, double a)
        {
            double X = hx + ex, Y = hy + ey; const int n = 400000;
            void Check(V2.OpenPerimeter q, bool corner)
            {
                // perimeter as a dense polyline: far legs, quarter circle(s), closed sides
                var pts = new System.Collections.Generic.List<(double x, double y)>();
                if (corner) { pts.Add((X, -hy - a)); Arc(-hx, -hy, 1.5, 1.0); pts.Add((-hx - a, Y)); }
                else { pts.Add((X, -hy - a)); Arc(-hx, -hy, 1.5, 1.0); Arc(-hx, hy, 1.0, 0.5); pts.Add((X, hy + a)); }
                void Arc(double ox, double oy, double from, double to) { for (int i = 0; i <= 4000; i++) { double t = Math.PI * (from + (to - from) * i / 4000); pts.Add((ox + a * Math.Cos(t), oy + a * Math.Sin(t))); } }
                double L = 0, mx = 0, my = 0;
                for (int i = 1; i < pts.Count; i++) { double l = Math.Sqrt(Math.Pow(pts[i].x - pts[i - 1].x, 2) + Math.Pow(pts[i].y - pts[i - 1].y, 2)); L += l; mx += l * (pts[i].x + pts[i - 1].x) / 2; my += l * (pts[i].y + pts[i - 1].y) / 2; }
                mx /= L; my /= L; double wx = 0, wy = 0;
                for (int i = 1; i < pts.Count; i++)
                {
                    double l = Math.Sqrt(Math.Pow(pts[i].x - pts[i - 1].x, 2) + Math.Pow(pts[i].y - pts[i - 1].y, 2)); int k = l > 0.01 ? 2000 : 1;
                    for (int j = 0; j < k; j++) { double f = (j + 0.5) / k; wx += l / k * Math.Abs(pts[i - 1].x + f * (pts[i].x - pts[i - 1].x) - mx); wy += l / k * Math.Abs(pts[i - 1].y + f * (pts[i].y - pts[i - 1].y) - my); }
                }
                // area by strips in x
                double A = 0, sx = 0, sy = 0, ixx = 0, iyy = 0, dx = (X + hx + a) / n;
                for (int i = 0; i < n; i++)
                {
                    double x = -hx - a + (i + 0.5) * dx, w = x < -hx ? Math.Sqrt(Math.Max(0, a * a - (x + hx) * (x + hx))) : a, y0 = -hy - w, y1 = corner ? Y : hy + w;
                    A += (y1 - y0) * dx; sx += x * (y1 - y0) * dx; ixx += x * x * (y1 - y0) * dx; sy += (y1 * y1 - y0 * y0) / 2 * dx; iyy += (y1 * y1 * y1 - y0 * y0 * y0) / 3 * dx;
                }
                void Near(double e, double v) => Assert.True(Math.Abs(e - v) <= 2e-5 * Math.Max(0.05, Math.Abs(e)), $"{v} vs {e}");
                Near(L, q.P.U); Near(A, q.P.Area); Near(wx, q.P.Wx); Near(wy, q.P.Wy); Near(ixx, q.P.Ixx); Near(iyy, q.P.Iyy); Near(sx, q.Sx); Near(sy, q.Sy);
            }
            Check(V2.OneEdge(hx, hy, X, a, 0.5), false); Check(V2.OneCorner(hx, hy, X, Y, a, 0.5), true);
        }

        [Fact]
        public void Reduced_perimeters_follow_figure_6_20()
        {
            Assert.Equal(0.6 + 2 * 0.2 + Math.PI * 0.7, V2.OneEdge(0.2, 0.3, 1, 0.7, 0.5).UStar, 12);          // c2 + 2·min(1.5d, 0.5c1) + πa
            Assert.Equal(0.6 + 2 * 0.15 + Math.PI * 0.7, V2.OneEdge(0.2, 0.3, 1, 0.7, 0.1).UStar, 12);
            Assert.Equal(0.2 + 0.3 + Math.PI * 0.35, V2.OneCorner(0.2, 0.3, 1, 1, 0.7, 0.5).UStar, 12);
        }

        [Theory]   // concentric, auditor's narrow set (DR-07): the missing shapes raise U in 5 of 600 cases, by up to 7.9 %
        [InlineData(0.632, 0.497, 0.45, 0.5, 0.4, 1.0788)]
        [InlineData(0.827, 0.533, 0.50, 0.5, 0.3, 1.0555)]
        public void AUD_R1_026_one_edge_shape_governs(double L, double B, double h, double cx, double cy, double ratio)
        {
            var r = Run(Load(L, B, h, h + 0.9, Math.Round(400 * L * B), 1.35), cx, cy, 16, 125, 30);
            Assert.Equal(V2.PerimeterType.OneEdge, r.Overall.Type);
            Assert.False(r.Overall.EdgeColumnRuleGoverns);                       // no moment: β = 1
            Assert.Equal(1, r.Overall.Beta, 12);
            // independent evaluation of the same shape: V = q·(F − A), u = 2(cy + ey) + cx + πa, for the edge facing y
            double before = Math.Max(r.InsideOnly.U, r.CutOnly!.U);
            Assert.True(Math.Abs(r.Overall.U / before - ratio) < 2e-3, $"{r.Overall.U / before}");
        }

        [Fact]
        public void Edge_column_rule_applies_towards_the_interior_within_2d_only()
        {
            Assert.True(V2.ApplyEdgeColumnRule(-1, 0, 1, 0, true, true));         // eccentric to +x: away from the −x edge
            Assert.False(V2.ApplyEdgeColumnRule(1, 0, 1, 0, true, true));         // towards the edge: Eq. 6.39
            Assert.False(V2.ApplyEdgeColumnRule(1, 0, 0, 1, true, true));         // moment parallel to the edge only
            Assert.False(V2.ApplyEdgeColumnRule(-1, 0, 1, 0, false, true));       // edge further than 2d
            Assert.True(V2.ApplyEdgeColumnRule(-1, -1, 1, 0, true, true));
            Assert.False(V2.ApplyEdgeColumnRule(-1, 1, 1, 1, true, true));        // one component towards the corner
        }

        [Fact]   // auditor, sweep case S32 with M_x 11.5, M_y −38.2: 0.3473 with the larger k for the moment parallel to the edge (0.3420 before)
        public void AUD_R1_029_parallel_moment_uses_the_larger_k()
        {
            // the k rule is tested where §6.4.3(4)–(5) is applied; production no longer applies it to this centred column (R1-T2b)
            var i = Load(2.2, 1.83, 0.5, 1.4, 626, 1, my: -38.18600000000001, mx: 11.455800000000002);
            var applied = Run(i, 0.3, 0.6, 25, 125, Case32().Fck.Megapascal, symmetricCuts: true);
            Assert.True(applied.Overall.EdgeColumnRuleGoverns); Assert.True(applied.Overall.U >= 0.3473, applied.Overall.U.ToString());
            var r = R1AuditFixture.Uls(Case32().Design(), ConcentricPunching.CheckId);
            Assert.Equal(applied.UWithoutEdgeColumnRule, r.Result.Utilization!.Value.Value, 9);

            FootingModuleModel Case32()
            {
                var m = R1AuditFixture.Model(i.StructuralAction);
                m.L = i.L; m.B = i.B; m.Thickness = i.Thickness; m.ColumnCx = Length.Metres(0.3); m.ColumnCy = Length.Metres(0.6);
                m.Layout = new ReinforcementLayout(i.Thickness, new FaceReinforcement(Length.Millimetres(60), new BarLayer(25, 125), new BarLayer(25, 125), LayerDirection.X));
                m.Combinations = new[] { new FootingCombination(i, DesignSituation.ULS) };
                return m;
            }
        }

        [Fact]
        public void Edge_column_rule_result_is_reproduced_by_hand()
        {
            var i = Load(2.2, 2.2, 0.6, 1.5, 1200, 1.35, 0, 90); var r = Run(i, 0.4, 0.4, 16, 150, 30, symmetricCuts: true);   // the formula of the rule; not production for a centred column (R1-T2b)
            Assert.True(r.Overall.EdgeColumnRuleGoverns); Assert.Equal(V2.PerimeterType.OneCorner, r.Overall.Type);
            // corner facing −x: lx = ly = cx + ex = 1.3 m, d = 0.524 m; net pressure N_net/F (backfill outside the stem) with the linear part 12·M·x/(L³B)
            double a = r.Overall.A, l = 1.3, w = 1.35 * 18 * 0.9, q0 = (1200 - w * 0.16) / 4.84, c = 12 * 90 / Math.Pow(2.2, 4);
            double A = l * l + 2 * a * l + Math.PI * a * a / 4, sx = (1.1 * 1.1 - 0.04) / 2 * (l + a) - l * (Math.Pow(0.2 + a, 2) - 0.04) / 2 - (0.2 * Math.PI * a * a / 4 + a * a * a / 3);
            double V = 1200 - (q0 * A + w * 0.16 - c * sx), uStar = 0.2 + 0.2 + Math.PI * a / 2;
            Assert.Equal(V, r.Overall.VEdRed, 6);
            Assert.Equal(V / (uStar * 0.524) / 1000, r.Overall.VEd, 9);
            Assert.True(r.UWithoutEdgeColumnRule < r.Overall.U);
            foreach (var (mx, my) in new[] { (0.0, -90.0), (90.0, 0.0), (-90.0, 0.0) })                           // square footing: direction and sign do not matter
            {
                var s = Run(Load(2.2, 2.2, 0.6, 1.5, 1200, 1.35, 0, my, mx), 0.4, 0.4, 16, 150, 30, symmetricCuts: true);
                Assert.Equal(r.Overall.U, s.Overall.U, 8);
            }
        }

        [Theory]   // R1-T2b: clear distances at −x, +x, −y, +y; 2d = 1.0 m
        [InlineData(-1, 0, 0.3, 3.0, 3.0, 3.0, true)]      // edge column: cut on one side
        [InlineData(1, 0, 0.3, 3.0, 3.0, 3.0, false)]      // the opposite side is not cut
        [InlineData(0, 1, 3.0, 3.0, 3.0, 0.4, true)]
        [InlineData(-1, 1, 0.3, 3.0, 3.0, 0.4, true)]      // corner column: cut on two adjacent sides
        [InlineData(-1, 0, 0.3, 3.0, 3.0, 0.4, true)]
        [InlineData(-1, -1, 0.3, 3.0, 3.0, 0.4, false)]    // that corner is not cut
        [InlineData(-1, 0, 0.6, 0.6, 3.0, 3.0, false)]     // cut equally on two opposite sides
        [InlineData(0, 1, 0.6, 0.6, 3.0, 3.0, false)]
        [InlineData(-1, 0, 0.6, 0.6, 0.8, 0.8, false)]     // cut on all four sides, centred
        [InlineData(1, 1, 0.6, 0.6, 0.8, 0.8, false)]
        [InlineData(0, 1, 0.6, 0.6, 3.0, 0.4, true)]       // three sides: the larger of the two rules, for the single side ...
        [InlineData(1, 1, 0.6, 0.6, 3.0, 0.4, true)]       // ... and for the corners next to it
        [InlineData(1, 0, 0.6, 0.6, 3.0, 0.4, false)]      // ... but not for the opposite pair
        [InlineData(-1, 0, 0.2, 0.9, 3.0, 3.0, true)]      // both sides cut, but off-centre: still an edge column (never a lower U)
        [InlineData(1, 0, 0.2, 0.9, 3.0, 3.0, false)]
        [InlineData(-1, 0, 1.0, 3.0, 3.0, 3.0, false)]     // 2d just reaches the edge: not cut
        public void T2b_edge_column_rule_needs_an_asymmetric_cut(int sx, int sy, double exN, double exP, double eyN, double eyP, bool expected) =>
            Assert.Equal(expected, V2.AsymmetricCut(sx, sy, exN, exP, eyN, eyP, 1.0));

        [Theory]
        [InlineData(2.2, 2.2, 0, 90)]        // cut on all four sides
        [InlineData(2.2, 2.2, 60, 60)]
        [InlineData(4.0, 2.0, 0, 90)]        // cut on two opposite sides
        [InlineData(4.0, 2.0, 80, 0)]
        [InlineData(2.0, 4.0, 30, -90)]
        public void T2b_centred_column_keeps_the_linear_sum(double L, double B, double mx, double my)
        {
            var i = Load(L, B, 0.6, 1.5, 1200, 1.35, 0, my, mx);
            var now = Run(i, 0.4, 0.4, 16, 150, 30); var before = Run(i, 0.4, 0.4, 16, 150, 30, symmetricCuts: true);
            Assert.NotNull(now.CutOnly);                                            // the 2d perimeter does reach an edge
            Assert.False(now.Overall.EdgeColumnRuleGoverns);
            Assert.Equal(before.UWithoutEdgeColumnRule, now.Overall.U, 12);
            Assert.True(now.Overall.U <= before.Overall.U);
            // concentric: nothing changes
            var c = Load(L, B, 0.6, 1.5, 1200, 1.35);
            Assert.Equal(Run(c, 0.4, 0.4, 16, 150, 30, symmetricCuts: true).Overall.U, Run(c, 0.4, 0.4, 16, 150, 30).Overall.U);
        }

        [Fact]
        public void Production_reports_no_upper_limit_as_FAIL_and_a_near_edge_as_an_open_item()
        {
            CalculationRecord Rc06(FoundationLoadInput i, double cx, double cy)
            {
                var l = FoundationLoadAccounting.Evaluate(i);
                return ConcentricPunching.Evaluate(l, new ColumnFootprint(Length.Metres(cx), Length.Metres(cy), Length.Metres(0), Length.Metres(0)),
                    new SlabReinforcement(Length.Millimetres(i.Thickness.Millimetre - 68), Length.Millimetres(i.Thickness.Millimetre - 84), 1340, 1340), Stress.Megapascals(30), R1AuditFixture.TestProfile).Punching;
            }
            // H and M of opposite sign: M is 30 at the slab top and −18 at the base, so a moment is left when the perimeter reaches the corners
            var u = Rc06(Load(1.6, 1.5, 0.8, 1.7, 700, 1.35, -60, 30), 0.4, 0.4);
            Assert.Equal(CheckStatus.Fail, u.Result.Status);
            Assert.Contains("no upper limit", u.Trace.Single(t => t.Symbol == "v_Ed(a*)").Expression);
            var near = Rc06(Load(1.6, 1.0, 0.6, 1.5, 400, 1.35), 0.4, 0.4);        // clear distance 0.30 m < d
            Assert.Equal(CheckStatus.NotVerified, near.Result.Status);
            Assert.Contains("edge reinforcement", near.Result.Reason);
            Assert.True(near.Result.Utilization!.Value.Value < 1);
        }
    }
}
