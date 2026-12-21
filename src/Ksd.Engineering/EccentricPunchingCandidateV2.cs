using System;
using System.Linq;
using Ksd.Domain.Tolerances;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Loads;

namespace Ksd.Engineering.Concrete
{
    /// <summary>
    /// R1-N4, activated by R1-T2 (PO decision P1, 2026-12-19): the method behind production RC06/RC07 (<see cref="ConcentricPunching"/>) for concentric
    /// and eccentric punching of a centred column footing. Parameter values stay TEST-ONLY and the CES wording is NOT CONFIRMED.
    /// Method: docs/eng/R1-corrections/W13-Gate4-Candidate-v2.md and W14-Gate4-Activation.md:
    /// <list type="bullet">
    /// <item>D1: search over all 0 &lt; a ≤ 2d. Where a perimeter meets a free edge (§6.4.2(4), Fig. 6.15) the unsupported edge is not counted in u.
    /// Two shapes are evaluated and the higher U is kept: the offset line cut at the edge, and straight lines running perpendicular to the edge.
    /// R1-T2 adds the one-edge (U) and corner (L) shapes of Fig. 6.15, used where they are shorter than the closed perimeter at the same a (§6.4.2(4)).
    /// The edge-reinforcement condition of §6.4.2(5) is flagged where a column face is nearer than d to an edge.</item>
    /// <item>D2: M_Ed per axis = max(|M_int|, |M_int + H·t/2|), signs from the same combination.</item>
    /// <item>D3: switch. The moment of the linear soil pressure inside the perimeter is deducted (default) or not.</item>
    /// <item>R1-T2: one-edge and corner perimeters with a moment take the larger of the Table 6.1 linear sum and §6.4.3(4)–(5) (u1*), see <see cref="Options.EdgeColumnRule"/>.</item>
    /// <item>R1-T2b (PM ruling of 2026-12-21): §6.4.3(4)–(5) only where the footing edges cut the 2d perimeter asymmetrically (<see cref="AsymmetricCut"/>).
    /// A centred column is cut equally on opposite sides, so it keeps the linear sum. Off-centre columns stay out of scope (EP-5).</item>
    /// </list>
    /// Otherwise as candidate v1: Eq. 6.51 with k from Table 6.1 (EP-2), W = ∫|e|dl (EP-3), linear biaxial sum (EP-4), full contact and centred column (EP-5).
    /// </summary>
    public static class EccentricPunchingCandidateV2
    {
        public enum PerimeterType { Inside, EdgeCut, Corner, OneEdge, OneCorner }

        public sealed class Options
        {
            /// <summary>D3: deduct the soil-pressure moment inside the perimeter.</summary>
            public bool DeductSoilPressureMoment { get; set; } = true;
            /// <summary>D1: also evaluate the straight perimeters perpendicular to a cut edge (Fig. 6.15). False: only the offset line cut at the edge.</summary>
            public bool StraightPerimeters { get; set; } = true;
            /// <summary>R1-T2 (AUD-R1-026): also evaluate the one-edge and corner perimeters of Fig. 6.15.</summary>
            public bool OneEdgeAndCornerShapes { get; set; } = true;
            /// <summary>R1-T2 (P1): apply §6.4.3(4)–(5) to one-edge and corner perimeters with a moment. False is for comparison only.</summary>
            public bool EdgeColumnRule { get; set; } = true;
            /// <summary>R1-T2b: true applies §6.4.3(4)–(5) to symmetric cuts as well, as before the PM ruling of 2026-12-21. For comparison only.</summary>
            public bool EdgeColumnRuleOnSymmetricCuts { get; set; }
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

        /// <summary>A one-edge or corner perimeter: also the first moments of the enclosed area, and the reduced length u1* of Fig. 6.20. Wx, Wy are about the centroid of the perimeter.</summary>
        public readonly struct OpenPerimeter
        {
            public OpenPerimeter(Perimeter p, double sx, double sy, double uStar) { P = p; Sx = sx; Sy = sy; UStar = uStar; }
            public Perimeter P { get; }
            public double Sx { get; }
            public double Sy { get; }
            public double UStar { get; }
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
            public double Area { get; internal set; } = double.NaN;
            /// <summary>Stresses in MPa at the governing perimeter; for an unbounded result, at the last perimeter before the corners.</summary>
            public double VEd { get; internal set; } = double.NaN;
            public double VRd { get; internal set; } = double.NaN;
            /// <summary>Edge or corner faced by a one-edge / corner perimeter, e.g. "+x" or "+x−y".</summary>
            public string Facing { get; internal set; } = "";
            public int FacingX { get; internal set; }
            public int FacingY { get; internal set; }
            /// <summary>§6.4.3(4)–(5) gave the higher U.</summary>
            public bool EdgeColumnRuleGoverns { get; internal set; }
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
            /// <summary>Highest U of the one-edge and corner shapes; null when none is shorter than the closed perimeter.</summary>
            public Governing? OpenOnly { get; internal set; }
            /// <summary>Highest U with the Table 6.1 linear sum on every perimeter, i.e. without §6.4.3(4)–(5).</summary>
            public double UWithoutEdgeColumnRule { get; internal set; }
            internal Func<double, double> InsideAt { get; set; } = _ => double.NaN;
        }

        /// <summary>∫|e|dl along a straight line of length l whose distance e from the axis runs from e0 to e1.</summary>
        private static double LineW(double e0, double e1, double l) =>
            e0 * e1 >= 0 ? l * Math.Abs(e0 + e1) / 2 : l * (e0 * e0 + e1 * e1) / (2 * Math.Abs(e1 - e0));

        /// <summary>∫|c + a·sin t|·a dt over a quarter circle (c is the distance of its centre from the axis).</summary>
        private static double ArcW(double c, double a)
        {
            double F(double t) => c * t - a * Math.Cos(t);
            double h = Math.PI / 2;
            if (c >= 0) return a * (F(h) - F(0));
            if (c <= -a) return -a * (F(h) - F(0));
            double z = Math.Asin(-c / a);
            return a * (F(h) - F(z) - (F(z) - F(0)));
        }

        /// <summary>
        /// Fig. 6.15, loaded area near one edge: lines perpendicular to the edge at +x from the far side of the column, the other three sides closed at a.
        /// Wy is about the axis of symmetry. u1* (Fig. 6.20a): the lines perpendicular to the edge count for min(1.5d, 0.5c1) only.
        /// </summary>
        public static OpenPerimeter OneEdge(double hx, double hy, double halfX, double a, double d)
        {
            double cy = 2 * hy, l = halfX + hx, q = Math.PI * a * a / 4, q1 = a * a * a / 3, q2 = Math.PI * a * a * a * a / 16;
            double u = 2 * l + cy + Math.PI * a, area = l * (cy + 2 * a) + a * cy + 2 * q;
            double sx = (halfX * halfX - hx * hx) / 2 * (cy + 2 * a) - cy * ((hx + a) * (hx + a) - hx * hx) / 2 - 2 * (hx * q + q1);
            double ixx = (Cube(halfX) + Cube(hx)) / 3 * (cy + 2 * a) + cy * (Cube(hx + a) - Cube(hx)) / 3 + 2 * (hx * hx * q + 2 * hx * q1 + q2);
            double iyy = l * Cube(cy + 2 * a) / 12 + a * Cube(cy) / 12 + 2 * (hy * hy * q + 2 * hy * q1 + q2);
            double m = (halfX * halfX - hx * hx - 2 * (hx * Math.PI * a / 2 + a * a) - cy * (hx + a)) / u;
            double wx = 2 * LineW(-hx - m, halfX - m, l) + 2 * ArcW(hx + m, a) + cy * Math.Abs(hx + a + m);
            double wy = 2 * l * (hy + a) + 2 * ArcW(hy, a) + hy * hy;
            return new OpenPerimeter(new Perimeter(u, area, wx, wy, ixx, iyy), sx, 0, cy + 2 * Math.Min(1.5 * d, hx) + Math.PI * a);
        }

        /// <summary>Fig. 6.15, loaded area near the corner at (+x, +y): perpendicular lines to both edges, the other two sides closed at a. u1*: Fig. 6.20b.</summary>
        public static OpenPerimeter OneCorner(double hx, double hy, double halfX, double halfY, double a, double d)
        {
            double lx = halfX + hx, ly = halfY + hy, q = Math.PI * a * a / 4, q1 = a * a * a / 3, q2 = Math.PI * a * a * a * a / 16, u = lx + ly + Math.PI * a / 2;
            (double s, double i, double w) Axis(double h, double half, double l, double other)
            {
                double s = (half * half - h * h) / 2 * (other + a) - other * ((h + a) * (h + a) - h * h) / 2 - (h * q + q1);
                double i = (Cube(half) + Cube(h)) / 3 * (other + a) + other * (Cube(h + a) - Cube(h)) / 3 + h * h * q + 2 * h * q1 + q2;
                double m = ((half * half - h * h) / 2 - other * (h + a) - (h * Math.PI * a / 2 + a * a)) / u;
                return (s, i, LineW(-h - m, half - m, l) + other * Math.Abs(h + a + m) + ArcW(h + m, a));
            }
            var x = Axis(hx, halfX, lx, ly); var y = Axis(hy, halfY, ly, lx);
            return new OpenPerimeter(new Perimeter(u, lx * ly + a * (lx + ly) + q, x.w, y.w, x.i, y.i), x.s, y.s, Math.Min(1.5 * d, hx) + Math.Min(1.5 * d, hy) + Math.PI * a / 2);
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

        /// <summary>
        /// R1-T2: §6.4.3(4)–(5) applies to an edge (corner) column connection when the eccentricity is towards the interior. A column counts as one when every edge
        /// it faces is nearer than 2d, the reach of the basic control perimeter; further away, the perimeter keeps the Table 6.1 linear sum.
        /// </summary>
        internal static bool ApplyEdgeColumnRule(int sx, int sy, int eccX, int eccY, bool nearX, bool nearY)
        {
            if ((sx != 0 && !nearX) || (sy != 0 && !nearY)) return false;
            bool outward = sx * eccX > 0 || sy * eccY > 0, inward = sx * eccX < 0 || sy * eccY < 0;
            return inward && !outward;
        }

        /// <summary>
        /// R1-T2b: is a perimeter that faces (sx, sy) one of an edge or corner column? Every edge faced must cut the 2d perimeter, and at least one of them must be
        /// nearer than the opposite edge (TOL-T01). Clear distances from the column faces to the edges at −x, +x, −y, +y in metres.
        /// </summary>
        internal static bool AsymmetricCut(int sx, int sy, double exMinus, double exPlus, double eyMinus, double eyPlus, double twoD)
        {
            double fx = sx > 0 ? exPlus : exMinus, ox = sx > 0 ? exMinus : exPlus, fy = sy > 0 ? eyPlus : eyMinus, oy = sy > 0 ? eyMinus : eyPlus;
            if ((sx != 0 && !(fx < twoD)) || (sy != 0 && !(fy < twoD))) return false;
            bool Nearer(double f, double o) => f < o && ToleranceRegistry.Compare("TOL-T01", Length.Metres(f), Length.Metres(o)).Outcome != ComparisonOutcome.Within;
            return (sx != 0 && Nearer(fx, ox)) || (sy != 0 && Nearer(fy, oy));
        }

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

        /// <summary>Reason why the method does not apply, or null. Shared by RC06 and RC07.</summary>
        internal static string? ScopeReason(LoadAccountingResult loads, ColumnFootprint col, SlabReinforcement reo, Stress fck)
        {
            string? invalid = Params.ValidateInputs(loads, col, reo, fck);
            if (invalid != null) return invalid;
            if (loads.Contact == null || loads.Contact.Status != Contact.ContactStatus.FullContact) return "EP-5: full base contact is required: punching with partial contact is not supported in R1.";
            bool ZeroLen(Length l) => ToleranceRegistry.Compare("TOL-T01", l, Length.Metres(0)).Outcome == ComparisonOutcome.Within;
            if (!ZeroLen(col.X0) || !ZeroLen(col.Y0)) return "Loaded area is not at the base centroid: punching of an off-centre column is not supported in R1 (EP-5).";
            double hx = col.Cx.Metre / 2, hy = col.Cy.Metre / 2, X = loads.L.Metre / 2, Y = loads.B.Metre / 2, ex = X - hx, ey = Y - hy;
            if (!(ex > 0) || !(ey > 0)) return "The column face is on or outside a footing edge: punching is not supported in R1.";
            if (loads.Stem != null && (loads.Stem.Cx.Metre > col.Cx.Metre || loads.Stem.Cy.Metre > col.Cy.Metre || !ZeroLen(loads.Stem.X0) || !ZeroLen(loads.Stem.Y0)))
                return "EP-5: stem footprint must be centred and within the loaded area (other stems are not supported in R1).";
            if (!(loads.ColumnLoadKN > 0))
                return $"Column force at the top of the foundation is not compressive (N = {loads.ColumnLoadKN:R} kN): punching not applicable; uplift/tension punching is out of scope (EP-5).";
            return null;
        }

        /// <summary>M_Ed per axis (D2), signed, from the same combination, and the moments at the founding plane (r × F).</summary>
        private static (double Mx, double My, double BaseX, double BaseY) Moments(LoadAccountingResult loads, ColumnFootprint col)
        {
            MomentVector At(double z) => LoadTransfer.TransferTo(loads.StructuralAction, new Point3(col.X0.Metre, col.Y0.Metre, z)).M;
            double t = loads.Thickness.Metre; var top = At(t).KNm; var mid = At(t / 2).KNm; var bottom = At(0).KNm;
            return (Larger(top.X, mid.X), Larger(top.Y, mid.Y), bottom.X, bottom.Y);
        }

        /// <summary>
        /// RC07: β on the column-face perimeter u0 (a = 0), Table 6.1 linear sum with the same M_Ed and deduction as RC06. It does not depend on d or the bars,
        /// so at given L, B and h the face stress β·N/(u0·d) decreases with d (used by the sizing search).
        /// </summary>
        public static double FaceBeta(LoadAccountingResult loads, ColumnFootprint col)
        {
            double hx = col.Cx.Metre / 2, hy = col.Cy.Metre / 2, X = loads.L.Metre / 2, Y = loads.B.Metre / 2; var m = Moments(loads, col);
            double mY = Remaining(m.My, m.BaseY, Cube(hx / X) * hy / Y, true) / (4 * (hx * hx / 2 + hx * hy)), mX = Remaining(m.Mx, m.BaseX, Cube(hy / Y) * hx / X, true) / (4 * (hy * hy / 2 + hx * hy));
            return 1 + 4 * (hx + hy) / loads.ColumnLoadKN * (EccentricPunchingCandidate.K(hx, hy) * mY + EccentricPunchingCandidate.K(hy, hx) * mX);
        }

        public static Result Evaluate(LoadAccountingResult loads, ColumnFootprint col, SlabReinforcement reo, Stress fck, Ksd.Domain.CodeProfiles.CodeProfile profile, Options? options = null)
        {
            if (loads == null || col == null || reo == null || profile == null) throw new ArgumentNullException();
            var opt = options ?? new Options();
            if (opt.GridPoints < 10) throw new ArgumentOutOfRangeException(nameof(options));
            string? scope = ScopeReason(loads, col, reo, fck);
            if (scope != null) return new Result(scope);
            double hx = col.Cx.Metre / 2, hy = col.Cy.Metre / 2, X = loads.L.Metre / 2, Y = loads.B.Metre / 2, ex = X - hx, ey = Y - hy, d = (reo.DX.Metre + reo.DY.Metre) / 2;
            if (!Params.TryGet(profile, Params.Def(ConcentricPunching.CheckId).RequiredParameterIds, out var p, out var blocked)) return new Result(blocked!);
            double N = loads.ColumnLoadKN;

            // Actions: signed moments at the slab top, at mid-depth and at the founding plane, all from the same combination (r × F).
            var (mx, my, baseX, baseY) = Moments(loads, col);

            // Resistance and vertical relief: the same basis as RC06.
            double stemA = loads.Stem == null ? 0 : loads.Stem.Cx.Metre * loads.Stem.Cy.Metre, dmm = d * 1000, fckv = fck.Megapascal;
            double up = loads.Contact!.CoefA + loads.BaseWaterPressure - loads.SlabDownwardPressure, wOut = loads.BackfillDownwardPressure + loads.SurchargeDownwardPressure;
            double rho = Math.Min(Math.Sqrt(reo.AsX / (1000 * reo.DX.Millimetre) * (reo.AsY / (1000 * reo.DY.Millimetre))), 0.02), k = Math.Min(1 + Math.Sqrt(200 / dmm), 2.0);
            double vBase = Math.Max(p["P09a"] / p["P03"] * k * Math.Pow(100 * rho * fckv, 1.0 / 3.0), 0.035 * Math.Pow(k, 1.5) * Math.Sqrt(fckv));
            double kx = EccentricPunchingCandidate.K(hx, hy), ky = EccentricPunchingCandidate.K(hy, hx), ifx = 4 * Cube(X) * Y / 3, ify = 4 * Cube(Y) * X / 3;

            double Util(double a, Perimeter q, out double beta, out double vred)
            {
                vred = N - (up * q.Area - wOut * (q.Area - stemA));
                // v_Ed = β·V_red/(u·d) written as V_red/(u·d) + Σ k·M/(W·d), which stays defined when V_red → 0 at the corners
                double m = kx * Remaining(my, baseY, q.Ixx / ifx, opt.DeductSoilPressureMoment) / q.Wx + ky * Remaining(mx, baseX, q.Iyy / ify, opt.DeductSoilPressureMoment) / q.Wy;
                beta = 1 + m * q.U / vred;
                return (Math.Max(0, vred) / q.U + m) / d / 1000 / (vBase * 2 * d / a);
            }

            // Direction of the resultant eccentricity (M_y = x·N, M_x = −y·N); a moment within TOL-T01 of zero has none.
            bool ZeroM(double m) => ToleranceRegistry.Compare("TOL-T01", Moment.KilonewtonMetres(m), Moment.KilonewtonMetres(0)).Outcome == ComparisonOutcome.Within;
            int eccX = ZeroM(my) ? 0 : Math.Sign(my), eccY = ZeroM(mx) ? 0 : -Math.Sign(mx);
            double bx = loads.Contact.CoefBx, by = loads.Contact.CoefBy;
            // One-edge / corner perimeter facing (sx, sy): the vertical relief includes the linear part of the pressure, which does not cancel on these shapes.
            double UtilOpen(double a, OpenPerimeter o, int sx, int sy, bool rule, out double beta, out double vred, out bool byRule)
            {
                var q = o.P;
                vred = N - (up * q.Area + bx * sx * o.Sx + by * sy * o.Sy - wOut * (q.Area - stemA));
                double mX = kx * Remaining(my, baseY, q.Ixx / ifx, opt.DeductSoilPressureMoment) / q.Wx, mY = ky * Remaining(mx, baseX, q.Iyy / ify, opt.DeductSoilPressureMoment) / q.Wy;
                double v = Math.Max(0, vred), s = v / q.U + mX + mY; byRule = false;
                if (rule && (opt.EdgeColumnRuleOnSymmetricCuts || AsymmetricCut(sx, sy, ex, ex, ey, ey, 2 * d)) && ApplyEdgeColumnRule(sx, sy, eccX, eccY, ex < 2 * d, ey < 2 * d))
                {
                    // §6.4.3(4): moment parallel to the edge added, with k for c1/(2c2) (c1 perpendicular to the edge) where that is larger than the ordinary k (AUD-R1-029); (5): uniform on u1*
                    double par = sx != 0 && sy != 0 ? 0 : sx != 0 ? mY * Math.Max(1, EccentricPunchingCandidate.K(hx, 2 * hy) / ky) : mX * Math.Max(1, EccentricPunchingCandidate.K(hy, 2 * hx) / kx);
                    double e = v / o.UStar + par;
                    if (e > s) { s = e; byRule = true; }
                }
                beta = s * q.U / vred;
                return s / d / 1000 / (vBase * 2 * d / a);
            }

            var res = new Result { EdgeReinforcementRequired = Math.Min(ex, ey) < d, MxEd = mx, MyEd = my, TwoD = 2 * d };
            double near = Math.Min(ex, ey), far = Math.Max(ex, ey), corner = Math.Sqrt(ex * ex + ey * ey), lim = 2 * d;
            Governing Search(double from, double to, PerimeterType type, bool straight, Func<double, Perimeter> geometry)
            {
                int G = Math.Max(10, (int)Math.Ceiling(opt.GridPoints * (to - from) / lim - 1e-9)); double step = (to - from) / G, best = double.NaN, bestU = double.NegativeInfinity;
                double Ua(double a) => Util(a, geometry(a), out _, out _);
                for (int i = from > 0 ? 0 : 1; i <= G; i++) { double a = from + step * i, ui = Ua(a); if (ui > bestU) { bestU = ui; best = a; } }
                double lo = Math.Max(from > 0 ? from : step * 1e-6, best - step), hi = Math.Min(to, best + step), g = (Math.Sqrt(5) - 1) / 2;
                for (int it = 0; it < 100; it++) { double x1 = hi - g * (hi - lo), x2 = lo + g * (hi - lo); if (Ua(x1) > Ua(x2)) hi = x2; else lo = x1; }
                double s = (lo + hi) / 2; if (Ua(best) > Ua(s)) s = best;
                double U = Util(s, geometry(s), out var beta, out var vred);
                var q = geometry(s); double vr = vBase * 2 * d / s;
                return new Governing { U = U, A = s, Type = type, Straight = straight, Beta = beta, VEdRed = vred, Length = q.U, Area = q.Area, VEd = U * vr, VRd = vr };
            }
            Governing? SearchOpen(double to, int sx, int sy, bool rule)
            {
                OpenPerimeter O(double a)
                {
                    if (sx != 0 && sy != 0) return OneCorner(hx, hy, X, Y, a, d);
                    if (sx != 0) return OneEdge(hx, hy, X, a, d);
                    var o = OneEdge(hy, hx, Y, a, d);                                            // same shape with the axes exchanged
                    return new OpenPerimeter(new Perimeter(o.P.U, o.P.Area, o.P.Wy, o.P.Wx, o.P.Iyy, o.P.Ixx), 0, o.Sx, o.UStar);
                }
                // §6.4.2(4): the open perimeter is used where it is shorter than the closed one; u_open − u_closed decreases with a, so that is a range a > a0
                double open0 = O(0).P.U, rate = sx != 0 && sy != 0 ? 1.5 * Math.PI : Math.PI, from = Math.Max(0, (open0 - 4 * (hx + hy)) / rate);
                if (!(to > from)) return null;
                double Ua(double a) => UtilOpen(a, O(a), sx, sy, rule, out _, out _, out _);
                int G = Math.Max(10, opt.GridPoints / 10); double step = (to - from) / G, best = to, bestU = double.NegativeInfinity;
                for (int i = 1; i <= G; i++) { double a = from + step * i, ui = Ua(a); if (ui > bestU) { bestU = ui; best = a; } }
                double lo = Math.Max(from + step * 1e-6, best - step), hi = Math.Min(to, best + step), g = (Math.Sqrt(5) - 1) / 2;
                for (int it = 0; it < 80; it++) { double x1 = hi - g * (hi - lo), x2 = lo + g * (hi - lo); if (Ua(x1) > Ua(x2)) hi = x2; else lo = x1; }
                double s = (lo + hi) / 2; if (Ua(best) > Ua(s)) s = best;
                var q = O(s); double U = UtilOpen(s, q, sx, sy, rule, out var beta, out var vred, out var byRule), vr = vBase * 2 * d / s;
                return new Governing
                {
                    U = U, A = s, Type = sx != 0 && sy != 0 ? PerimeterType.OneCorner : PerimeterType.OneEdge, Beta = beta, VEdRed = vred, Length = q.P.U, Area = q.P.Area, VEd = U * vr, VRd = vr,
                    Facing = (sx > 0 ? "+x" : sx < 0 ? "−x" : "") + (sy > 0 ? "+y" : sy < 0 ? "−y" : ""), EdgeColumnRuleGoverns = byRule, FacingX = sx, FacingY = sy,
                };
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
                    if (lim >= corner && (Remaining(my, baseY, 1, opt.DeductSoilPressureMoment) > 1e-9 * Math.Abs(my) || Remaining(mx, baseX, 1, opt.DeductSoilPressureMoment) > 1e-9 * Math.Abs(mx)))
                    {
                        var last = Search(far, corner * (1 - 1e-6), PerimeterType.Corner, false, a => Cut(hx, hy, ex, ey, a, true, true));
                        cut = new Governing { U = double.PositiveInfinity, A = corner, Type = PerimeterType.Corner, Length = 0, VEdRed = 0, Area = 4 * X * Y, Beta = last.Beta, VEd = last.VEd, VRd = last.VRd };
                    }
                    else
                        cut = Max(cut, Search(far, Math.Min(lim, corner * (1 - 1e-6)), PerimeterType.Corner, false, a => Cut(hx, hy, ex, ey, a, true, true)));
                }
                res.CutOnly = cut;
            }
            res.Overall = res.CutOnly != null && res.CutOnly.U > res.InsideOnly.U ? res.CutOnly : res.InsideOnly;
            res.UWithoutEdgeColumnRule = res.Overall.U;
            if (opt.OneEdgeAndCornerShapes)
            {
                // without a moment opposite edges are equivalent
                bool sym = eccX == 0 && eccY == 0; double to = Math.Min(lim, near); Governing? open = null;
                foreach (var (sx, sy) in new[] { (1, 0), (0, 1), (1, 1), (-1, 0), (0, -1), (-1, -1), (1, -1), (-1, 1) }.Take(sym ? 3 : 8))
                {
                    var o = SearchOpen(to, sx, sy, opt.EdgeColumnRule);
                    if (o == null) continue;
                    open = Max(open, o);
                    double plain = o.EdgeColumnRuleGoverns ? SearchOpen(to, sx, sy, false)!.U : o.U;
                    if (plain > res.UWithoutEdgeColumnRule) res.UWithoutEdgeColumnRule = plain;
                }
                res.OpenOnly = open;
                if (open != null && open.U > res.Overall.U) res.Overall = open;
            }
            res.InsideAt = a => a > 0 && a <= Math.Min(lim, near) ? Util(a, Cut(hx, hy, ex, ey, a, false, false), out _, out _) : double.NaN;
            if (!res.Overall.Unbounded && !(res.Overall.VEdRed > 0)) return new Result("EP-5: V_Ed,red at the governing perimeter is not compressive.");
            return res;
        }
    }
}
