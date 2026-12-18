using System;
using Ksd.Domain.Tolerances;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Loads;

namespace Ksd.Engineering.Concrete
{
    /// <summary>
    /// R1-N4 (gate 4): CANDIDATE v2 for concentric and eccentric punching of a centred column footing. INACTIVE and NOT APPROVED: no check id,
    /// no CheckResult; only tests and tools/ call it. Production RC06 (<see cref="ConcentricPunching"/>) is unchanged and stays BLOCKED in these cases.
    /// It implements the options recommended by the PM (docs/eng/R1-corrections/W13-Gate4-Candidate-v2.md):
    /// <list type="bullet">
    /// <item>D1: search over all 0 &lt; a ≤ 2d. Where a perimeter meets a free edge (§6.4.2(4), Fig. 6.15) the unsupported edge is not counted in u.
    /// Two shapes are evaluated and the higher U is kept: the offset line cut at the edge, and straight lines running perpendicular to the edge.
    /// The edge-reinforcement condition of §6.4.2(5) is flagged where a column face is nearer than d to an edge.</item>
    /// <item>D2: M_Ed per axis = max(|M_int|, |M_int + H·t/2|), signs from the same combination.</item>
    /// <item>D3: switch. The moment of the linear soil pressure inside the perimeter is deducted (default) or not.</item>
    /// </list>
    /// Otherwise as candidate v1: Eq. 6.51 with k from Table 6.1 (EP-2), W = ∫|e|dl (EP-3), linear biaxial sum (EP-4), full contact and centred column (EP-5).
    /// </summary>
    public static class EccentricPunchingCandidateV2
    {
        public enum PerimeterType { Inside, EdgeCut, Corner }

        public sealed class Options
        {
            /// <summary>D3: deduct the soil-pressure moment inside the perimeter.</summary>
            public bool DeductSoilPressureMoment { get; set; } = true;
            /// <summary>D1: also evaluate the straight perimeters perpendicular to a cut edge (Fig. 6.15). False: only the offset line cut at the edge.</summary>
            public bool StraightPerimeters { get; set; } = true;
            public int GridPoints { get; set; } = 4000;
        }

        /// <summary>One perimeter over the whole footing: length u, enclosed area A, W = ∫|x|dl and ∫|y|dl, and the enclosed second moments ∫x²dA, ∫y²dA. Unsupported edges are not in u or W.</summary>
        public readonly struct Perimeter
        {
            public Perimeter(double u, double a, double wx, double wy, double ixx, double iyy) { U = u; Area = a; Wx = wx; Wy = wy; Ixx = ixx; Iyy = iyy; }
            public double U { get; }
            public double Area { get; }
            public double Wx { get; }
            public double Wy { get; }
            public double Ixx { get; }
            public double Iyy { get; }
        }

        public sealed class Governing
        {
            public double U { get; internal set; } = double.NegativeInfinity;
            public double A { get; internal set; } = double.NaN;
            public PerimeterType Type { get; internal set; }
            /// <summary>True for straight lines perpendicular to the cut edge (Fig. 6.15), false for the cut offset line.</summary>
            public bool Straight { get; internal set; }
            public double Beta { get; internal set; } = double.NaN;
            public double VEdRed { get; internal set; } = double.NaN;
            public double Length { get; internal set; } = double.NaN;
            /// <summary>The retained perimeter shrinks to the footing corners while a moment remains: U has no upper bound.</summary>
            public bool Unbounded => double.IsPositiveInfinity(U);
        }

        public sealed class Result
        {
            internal Result(string why) { OutOfScopeReason = why; }
            internal Result() { }
            public bool InScope => OutOfScopeReason == null;
            public string? OutOfScopeReason { get; }
            public Governing Overall { get; internal set; } = new Governing();
            public Governing InsideOnly { get; internal set; } = new Governing();
            /// <summary>Highest U of the perimeters that meet an edge; null when none lies within 2d.</summary>
            public Governing? CutOnly { get; internal set; }
            /// <summary>§6.4.2(5): a column face is nearer than d to a free edge.</summary>
            public bool EdgeReinforcementRequired { get; internal set; }
            public double MxEd { get; internal set; }
            public double MyEd { get; internal set; }
            public double TwoD { get; internal set; }
        }

        /// <summary>
        /// Offset line at distance a around a centred column (half sides hx, hy), cut at the free edges at clear distances ex, ey.
        /// cutX / cutY state whether the sides facing the x / y edges are lost (a ≥ ex / a ≥ ey); passing them allows the limit a = ex from either side.
        /// </summary>
        public static Perimeter Cut(double hx, double hy, double ex, double ey, double a, bool cutX, bool cutY)
        {
            double t0 = cutX ? Math.Acos(Math.Min(1, ex / a)) : 0, t1 = cutY ? Math.Asin(Math.Min(1, ey / a)) : Math.PI / 2, dt = Math.Max(0, t1 - t0);
            double u = a * dt, wx = 0, wy = 0;
            if (dt > 0)
            {
                wx = a * (hx * dt + a * (Math.Sin(t1) - Math.Sin(t0)));
                wy = a * (hy * dt + a * (Math.Cos(t0) - Math.Cos(t1)));
            }
            if (!cutY) { u += hx; wx += hx * hx / 2; wy += hx * (hy + a); }
            if (!cutX) { u += hy; wy += hy * hy / 2; wx += hy * (hx + a); }
            double rx = cutX ? ex : a, ry = cutY ? ey : a;                          // extent of the quarter circle inside the footing
            double s1 = Math.Min(rx, Math.Sqrt(Math.Max(0, a * a - ry * ry)));      // up to s1 the edge y = ey limits the area, beyond it the circle
            double q0 = ry * s1 + F0(rx, a) - F0(s1, a);
            double Second(double h, double hOther, double r, double rOther)
            {
                double s = Math.Min(r, Math.Sqrt(Math.Max(0, a * a - rOther * rOther)));
                double circle = h * h * (F0(r, a) - F0(s, a)) + 2 * h * (F1(r, a) - F1(s, a)) + F2(r, a) - F2(s, a);
                double flat = rOther * (Cube(h + s) - Cube(h)) / 3;
                return Cube(h) / 3 * (hOther + rOther) + hOther * (Cube(h + r) - Cube(h)) / 3 + flat + circle;
            }
            return new Perimeter(4 * u, 4 * (hx * (hy + ry) + hy * rx + q0), 4 * wx, 4 * wy, 4 * Second(hx, hy, rx, ry), 4 * Second(hy, hx, ry, rx));
        }

        /// <summary>Two straight lines at a from the column faces, across the full footing width, perpendicular to the cut edges (Fig. 6.15 with both opposite edges near).
        /// Lines at x = ±(hx + a) when linesAcrossY, else at y = ±(hy + a). X, Y are the footing half sides.</summary>
        public static Perimeter Straight(double hx, double hy, double halfX, double halfY, double a, bool linesAcrossY)
        {
            double h = (linesAcrossY ? hx : hy) + a, w = linesAcrossY ? halfY : halfX;
            double u = 4 * w, area = 4 * h * w, wAlong = 4 * w * h, wAcross = 2 * w * w, iAlong = 4 * Cube(h) * w / 3, iAcross = 4 * h * Cube(w) / 3;
            return linesAcrossY ? new Perimeter(u, area, wAlong, wAcross, iAlong, iAcross) : new Perimeter(u, area, wAcross, wAlong, iAcross, iAlong);
        }

        // ∫√(a²−s²), ∫s√(a²−s²), ∫s²√(a²−s²) from 0
        private static double Root(double s, double a) => Math.Sqrt(Math.Max(0, a * a - s * s));
        private static double F0(double s, double a) => (s * Root(s, a) + a * a * Math.Asin(Math.Min(1, s / a))) / 2;
        private static double F1(double s, double a) => (Cube(a) - Cube(Root(s, a))) / 3;
        private static double F2(double s, double a) => s * (2 * s * s - a * a) * Root(s, a) / 8 + a * a * a * a * Math.Asin(Math.Min(1, s / a)) / 8;
        private static double Cube(double v) => v * v * v;

        /// <summary>D2: the signed moment with the larger magnitude of M_int and M_int + H·t/2.</summary>
        internal static double Larger(double atTop, double atMidDepth) => Math.Abs(atMidDepth) > Math.Abs(atTop) ? atMidDepth : atTop;

        /// <summary>
        /// D3: moment left on the perimeter. <paramref name="ratio"/> = I(inside)/I(footing); the linear pressure is in equilibrium with the moment at the base.
        /// Same sign: the deduction is limited to |M_Ed|·ratio, so the result never changes sign. Opposite sign: the soil moment adds.
        /// </summary>
        internal static double Remaining(double mEd, double mBase, double ratio, bool deduct)
        {
            double m = Math.Abs(mEd);
            if (!deduct || m == 0) return m;
            return Math.Sign(mEd) == Math.Sign(mBase) ? Math.Max(0, m - Math.Min(m, Math.Abs(mBase)) * ratio) : m + Math.Abs(mBase) * ratio;
        }

        public static Result Evaluate(LoadAccountingResult loads, ColumnFootprint col, SlabReinforcement reo, Stress fck, Ksd.Domain.CodeProfiles.CodeProfile profile, Options? options = null)
        {
            if (loads == null || col == null || reo == null || profile == null) throw new ArgumentNullException();
            var opt = options ?? new Options();
            if (opt.GridPoints < 10) throw new ArgumentOutOfRangeException(nameof(options));
            string? invalid = Params.ValidateInputs(loads, col, reo, fck);
            if (invalid != null) return new Result(invalid);
            if (loads.Contact == null || loads.Contact.Status != Contact.ContactStatus.FullContact) return new Result("EP-5: full base contact required.");
            bool ZeroLen(Length l) => ToleranceRegistry.Compare("TOL-T01", l, Length.Metres(0)).Outcome == ComparisonOutcome.Within;
            if (!ZeroLen(col.X0) || !ZeroLen(col.Y0)) return new Result("EP-5: column must be at the base centroid.");
            double hx = col.Cx.Metre / 2, hy = col.Cy.Metre / 2, X = loads.L.Metre / 2, Y = loads.B.Metre / 2, ex = X - hx, ey = Y - hy, d = (reo.DX.Metre + reo.DY.Metre) / 2;
            if (!(ex > 0) || !(ey > 0)) return new Result("The column face is on or outside a footing edge: no perimeter around the column exists on that side.");
            if (loads.Stem != null && (loads.Stem.Cx.Metre > col.Cx.Metre || loads.Stem.Cy.Metre > col.Cy.Metre || !ZeroLen(loads.Stem.X0) || !ZeroLen(loads.Stem.Y0)))
                return new Result("EP-5: stem footprint must be centred and within the loaded area.");
            if (!Params.TryGet(profile, Params.Def(ConcentricPunching.CheckId).RequiredParameterIds, out var p, out var blocked)) return new Result(blocked!);
            double N = loads.ColumnLoadKN;
            if (!(N > 0)) return new Result("EP-5: column force is not compressive.");

            // Actions: signed moments at the slab top, at mid-depth and at the founding plane, all from the same combination (r × F).
            MomentVector At(double z) => LoadTransfer.TransferTo(loads.StructuralAction, new Point3(col.X0.Metre, col.Y0.Metre, z)).M;
            double t = loads.Thickness.Metre; var top = At(t).KNm; var mid = At(t / 2).KNm; var bottom = At(0).KNm;
            double mx = Larger(top.X, mid.X), my = Larger(top.Y, mid.Y);

            // Resistance and vertical relief: the same basis as RC06.
            double stemA = loads.Stem == null ? 0 : loads.Stem.Cx.Metre * loads.Stem.Cy.Metre, dmm = d * 1000, fckv = fck.Megapascal;
            double up = loads.Contact.CoefA + loads.BaseWaterPressure - loads.SlabDownwardPressure, wOut = loads.BackfillDownwardPressure + loads.SurchargeDownwardPressure;
            double rho = Math.Min(Math.Sqrt(reo.AsX / (1000 * reo.DX.Millimetre) * (reo.AsY / (1000 * reo.DY.Millimetre))), 0.02), k = Math.Min(1 + Math.Sqrt(200 / dmm), 2.0);
            double vBase = Math.Max(p["P09a"] / p["P03"] * k * Math.Pow(100 * rho * fckv, 1.0 / 3.0), 0.035 * Math.Pow(k, 1.5) * Math.Sqrt(fckv));
            double kx = EccentricPunchingCandidate.K(hx, hy), ky = EccentricPunchingCandidate.K(hy, hx), ifx = 4 * Cube(X) * Y / 3, ify = 4 * Cube(Y) * X / 3;

            double Util(double a, Perimeter q, out double beta, out double vred)
            {
                vred = N - (up * q.Area - wOut * (q.Area - stemA));
                // v_Ed = β·V_red/(u·d) written as V_red/(u·d) + Σ k·M/(W·d), which stays defined when V_red → 0 at the corners
                double m = kx * Remaining(my, bottom.Y, q.Ixx / ifx, opt.DeductSoilPressureMoment) / q.Wx + ky * Remaining(mx, bottom.X, q.Iyy / ify, opt.DeductSoilPressureMoment) / q.Wy;
                beta = 1 + m * q.U / vred;
                return (Math.Max(0, vred) / q.U + m) / d / 1000 / (vBase * 2 * d / a);
            }

            var res = new Result { EdgeReinforcementRequired = Math.Min(ex, ey) < d, MxEd = mx, MyEd = my, TwoD = 2 * d };
            double near = Math.Min(ex, ey), far = Math.Max(ex, ey), corner = Math.Sqrt(ex * ex + ey * ey), lim = 2 * d;
            Governing Search(double from, double to, PerimeterType type, bool straight, Func<double, Perimeter> geometry)
            {
                int G = opt.GridPoints; double step = (to - from) / G, best = double.NaN, bestU = double.NegativeInfinity;
                double Ua(double a) => Util(a, geometry(a), out _, out _);
                for (int i = from > 0 ? 0 : 1; i <= G; i++) { double a = from + step * i, ui = Ua(a); if (ui > bestU) { bestU = ui; best = a; } }
                double lo = Math.Max(from > 0 ? from : step * 1e-6, best - step), hi = Math.Min(to, best + step), g = (Math.Sqrt(5) - 1) / 2;
                for (int it = 0; it < 100; it++) { double x1 = hi - g * (hi - lo), x2 = lo + g * (hi - lo); if (Ua(x1) > Ua(x2)) hi = x2; else lo = x1; }
                double s = (lo + hi) / 2; if (Ua(best) > Ua(s)) s = best;
                double U = Util(s, geometry(s), out var beta, out var vred);
                return new Governing { U = U, A = s, Type = type, Straight = straight, Beta = beta, VEdRed = vred, Length = geometry(s).U };
            }
            Governing? Max(Governing? a, Governing b) => a == null || b.U > a.U ? b : a;

            res.InsideOnly = Search(0, Math.Min(lim, near), PerimeterType.Inside, false, a => Cut(hx, hy, ex, ey, a, false, false));
            if (lim > near)
            {
                bool nearIsX = ex < ey; Governing? cut = null;
                if (far > near)
                {
                    cut = Max(cut, Search(near, Math.Min(lim, far), PerimeterType.EdgeCut, false, a => Cut(hx, hy, ex, ey, a, nearIsX, !nearIsX)));
                    // the far side stays inside, so the straight lines face the far edges and cross the near ones at right angles
                    if (opt.StraightPerimeters) cut = Max(cut, Search(near, Math.Min(lim, far), PerimeterType.EdgeCut, true, a => Straight(hx, hy, X, Y, a, !nearIsX)));
                }
                if (lim > far)
                {
                    if (lim >= corner && (Remaining(my, bottom.Y, 1, opt.DeductSoilPressureMoment) > 1e-9 * Math.Abs(my) || Remaining(mx, bottom.X, 1, opt.DeductSoilPressureMoment) > 1e-9 * Math.Abs(mx)))
                        cut = new Governing { U = double.PositiveInfinity, A = corner, Type = PerimeterType.Corner, Length = 0, VEdRed = 0 };
                    else
                        cut = Max(cut, Search(far, Math.Min(lim, corner * (1 - 1e-6)), PerimeterType.Corner, false, a => Cut(hx, hy, ex, ey, a, true, true)));
                }
                res.CutOnly = cut;
            }
            res.Overall = res.CutOnly != null && res.CutOnly.U > res.InsideOnly.U ? res.CutOnly : res.InsideOnly;
            if (!res.Overall.Unbounded && !(res.Overall.VEdRed > 0)) return new Result("EP-5: V_Ed,red at the governing perimeter is not compressive.");
            return res;
        }
    }
}
