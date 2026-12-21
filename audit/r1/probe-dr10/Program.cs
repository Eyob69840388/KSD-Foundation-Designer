// DR-10, T2b: 6.4.3(4)-(5) only for asymmetric cuts. Own brute force and own asymmetry test (the 2d outline is walked and the footing edges it crosses are listed).
// Geometry is integrated numerically; nothing is shared with the engine.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using V2 = Ksd.Engineering.Concrete.EccentricPunchingCandidateV2;

static class P
{
    static double KT(double r) => r <= .5 ? .45 : r <= 1 ? .45 + (r - .5) * .3 : r <= 2 ? .6 + (r - 1) * .1 : r <= 3 ? .7 + (r - 2) * .1 : .8;
    sealed record Act(double hx, double hy, double mx, double my);        // moments at the slab top
    sealed record Geo(double u, double Aout, double wx, double wy, double rx, double ry);   // rx, ry: I(inside)/I(footing)
    static (double d, double vb, double q, double ntot) Sec(Wp1.Case c)
    {
        double dX = c.H * 1000 - 60 - c.Phi / 2.0, dY = dX - c.Phi, d = (dX + dY) / 2, bar = Math.PI * c.Phi * c.Phi / 4, F = c.L * c.B, wo = c.Gamma * 18 * (c.Df - c.H), k = Math.Min(1 + Math.Sqrt(200 / d), 2);
        double rx = (Math.Floor((c.B * 1000 - 120 - c.Phi) / c.S + 1e-9) + 1) * bar / c.B / 1000 / dX, ry = (Math.Floor((c.L * 1000 - 120 - c.Phi) / c.S + 1e-9) + 1) * bar / c.L / 1000 / dY, rho = Math.Min(Math.Sqrt(rx * ry), .02);
        return (d / 1000, Math.Max(.12 * k * Math.Pow(100 * rho * c.Fck, 1 / 3.0), .035 * Math.Pow(k, 1.5) * Math.Sqrt(c.Fck)), (c.N + wo * (F - c.Cx * c.Cy)) / F - wo, c.N + wo * (F - c.Cx * c.Cy) + c.Gamma * 25 * c.H * F);
    }
    static Geo Cut(Wp1.Case c, double a, bool lostX, bool lostY, int n = 1500)
    {
        double X = c.L / 2, Y = c.B / 2, hx = c.Cx / 2, hy = c.Cy / 2, u = 0, wx = 0, wy = 0, A = 0, ix = 0, iy = 0;
        double t0 = lostX ? Math.Acos(Math.Min(1, (X - hx) / a)) : 0, t1 = lostY ? Math.Asin(Math.Min(1, (Y - hy) / a)) : Math.PI / 2, dt = Math.Max(0, t1 - t0) / n;
        for (int i = 0; i < n && dt > 0; i++) { double t = t0 + (i + .5) * dt; u += a * dt; wx += (hx + a * Math.Cos(t)) * a * dt; wy += (hy + a * Math.Sin(t)) * a * dt; }
        if (!lostY) { u += hx; wx += hx * hx / 2; wy += hx * (hy + a); } if (!lostX) { u += hy; wy += hy * hy / 2; wx += hy * (hx + a); }
        double xm = Math.Min(X, hx + a); void Strip(double x, double dx) { double y = Math.Min(Y, x <= hx ? hy + a : hy + Math.Sqrt(Math.Max(0, a * a - (x - hx) * (x - hx)))); A += (Y - y) * dx; ix += x * x * y * dx; iy += y * y * y / 3 * dx; }
        for (int i = 0; i < n; i++) Strip((i + .5) * hx / n, hx / n);
        double th1 = Math.Asin(Math.Min(1, (xm - hx) / a)); for (int i = 0; i < n; i++) { double t = (i + .5) * th1 / n; Strip(hx + a * Math.Sin(t), a * Math.Cos(t) * th1 / n); }   // graded towards the end of the arc
        A += (X - xm) * Y; return new Geo(4 * u, 4 * A, 4 * wx, 4 * wy, ix / (X * X * X * Y / 3), iy / (Y * Y * Y * X / 3));
    }
    static Geo Lines(Wp1.Case c, double a, bool acrossY) // two straight full-width lines, at x = ±(hx+a) or y = ±(hy+a)
    {
        double X = c.L / 2, Y = c.B / 2; if (acrossY) { double s = c.Cx / 2 + a; return new Geo(4 * Y, 4 * (X - s) * Y, 4 * Y * s, 2 * Y * Y, Math.Pow(s / X, 3), s / X); }
        double v = c.Cy / 2 + a; return new Geo(4 * X, 4 * (Y - v) * X, 2 * X * X, 4 * X * v, v / Y, Math.Pow(v / Y, 3));
    }
    static double Left(double m, double b, double r, bool ded) => !ded || m == 0 ? Math.Abs(m) : m * b > 0 ? Math.Abs(m) - Math.Min(Math.Abs(m), Math.Abs(b)) * r : Math.Abs(m) + Math.Abs(b) * r;   // the rule as documented in W13
    enum Mode { Keep, Deduct, Equilibrium, Envelope }
    static double Dem(double top, double baseM, double r, Mode m)
    {
        double mid = (top + baseM) / 2, pick = Math.Abs(mid) > Math.Abs(top) ? mid : top;
        return m switch { Mode.Keep => Math.Abs(pick), Mode.Deduct => Left(pick, baseM, r, true), Mode.Equilibrium => Math.Abs(mid - baseM * r), _ => Math.Max(Left(top, baseM, r, true), Left(mid, baseM, r, true)) };
    }
    static double UAt(Wp1.Case c, Act f, Geo g, double a, Mode mode)
    {
        var s = Sec(c); double by = f.my + f.hx * c.H, bx = f.mx - f.hy * c.H;
        double m = KT(c.Cx / c.Cy) * Dem(f.my, by, g.rx, mode) / g.wx + KT(c.Cy / c.Cx) * Dem(f.mx, bx, g.ry, mode) / g.wy;
        return (s.q * Math.Max(0, g.Aout) / g.u + m) / s.d / 1000 / (s.vb * 2 * s.d / a);
    }
    static (double U, double a) Max(Func<double, double> f, double lo, double hi, int n = 200)
    { double b = -1, ba = 0; for (int r = 0; r < 4; r++) { double st = (hi - lo) / n; for (int i = r == 0 && lo > 0 ? 0 : 1; i <= n; i++) { double a = lo + st * i, u = f(a); if (u > b) { b = u; ba = a; } } lo = Math.Max(lo, ba - 1.5 * st); hi = Math.Min(hi, ba + 1.5 * st); } return (b, ba); }
    static (double In, double Out, string Type) Search(Wp1.Case c, Act f, Mode mode, bool straight)
    {
        double d2 = 2 * Sec(c).d, ex = (c.L - c.Cx) / 2, ey = (c.B - c.Cy) / 2, near = Math.Min(ex, ey), far = Math.Max(ex, ey), cor = Math.Sqrt(ex * ex + ey * ey), o = 0; string t = "-";
        double i = Max(a => UAt(c, f, Cut(c, a, false, false), a, mode), 0, Math.Min(d2, near)).U; void Put(double u, string s) { if (u > o) { o = u; t = s; } }
        if (d2 > near && far > near) { bool nx = ex < ey; Put(Max(a => UAt(c, f, Cut(c, a, nx, !nx), a, mode), near, Math.Min(d2, far)).U, "edge"); if (straight) Put(Max(a => UAt(c, f, Lines(c, a, !nx), a, mode), near, Math.Min(d2, far)).U, "edge"); }
        if (d2 > far)
        {
            double by = f.my + f.hx * c.H, bx = f.mx - f.hy * c.H; bool left = d2 >= cor && (Dem(f.my, by, 1, mode) > 1e-9 || Dem(f.mx, bx, 1, mode) > 1e-9);
            if (left) { o = double.PositiveInfinity; t = "corner"; } else Put(Max(a => UAt(c, f, Cut(c, a, true, true), a, mode), far, Math.Min(d2, cor * (1 - 1e-6))).U, "corner");
        }
        return (i, o, t);
    }
    // Figure 6.15 with ONE edge or ONE corner approached (concentric): perimeter straight to the edge(s), the other sides closed inside.
    static double Fig615(Wp1.Case c)
    {
        var s = Sec(c); double ex = (c.L - c.Cx) / 2, ey = (c.B - c.Cy) / 2, F = c.L * c.B, w = 2 * s.d, b = 0;
        double U(double u, double Ain, double a) => s.q * Math.Max(0, F - Ain) / u / s.d / 1000 / (s.vb * 2 * s.d / a);
        double l = Math.Min(w, Math.Min(ex, ey));
        b = Math.Max(b, Max(a => { double lx = c.Cx + ex; return U(2 * lx + c.Cy + Math.PI * a, lx * (c.Cy + 2 * a) + a * c.Cy + Math.PI * a * a / 2, a); }, 0, l).U);
        b = Math.Max(b, Max(a => { double ly = c.Cy + ey; return U(2 * ly + c.Cx + Math.PI * a, ly * (c.Cx + 2 * a) + a * c.Cx + Math.PI * a * a / 2, a); }, 0, l).U);
        return Math.Max(b, Max(a => { double lx = c.Cx + ex, ly = c.Cy + ey; return U(lx + ly + Math.PI * a / 2, lx * ly + a * (lx + ly) + Math.PI * a * a / 4, a); }, 0, l).U);
    }
    // --- Open perimeters (legs run straight to one edge or to one corner). Built as a polyline, so no closed formulas are used.
    // Returns u, enclosed area, first moments of the enclosed area, W about the perimeter's own centroid and about the column, and u1* of Fig. 6.20.
    static readonly List<string> Prod = new();
    sealed record Open(double u, double A, double Sx, double Sy, double Ixx, double Iyy, double WxC, double WyC, double Wx0, double Wy0, double us, double gx, double gy);
    static Open OpenGeo(Wp1.Case c, double a, double d, bool x, bool y, int n = 400)
    {
        double X = c.L / 2, Y = c.B / 2, hx = c.Cx / 2, hy = c.Cy / 2; var p = new List<(double x, double y)>();
        void Arc(double cx, double cy, double t0, double t1) { for (int i = 0; i <= n; i++) { double t = t0 + (t1 - t0) * i / n; p.Add((cx + a * Math.Cos(t), cy + a * Math.Sin(t))); } }
        double leg = Math.Min(1.5 * d, .5 * c.Cx), leg2 = Math.Min(1.5 * d, .5 * c.Cy), us; List<(double, double)> close;
        if (x && y) { p.Add((X, -hy - a)); Arc(-hx, -hy, 1.5 * Math.PI, Math.PI); p.Add((-hx - a, Y)); close = new() { (X, Y) }; us = Math.PI * a / 2 + leg + leg2; }
        else if (x) { p.Add((X, -hy - a)); Arc(-hx, -hy, 1.5 * Math.PI, Math.PI); Arc(-hx, hy, Math.PI, Math.PI / 2); p.Add((X, hy + a)); close = new(); us = c.Cy + Math.PI * a + 2 * leg; }
        else { p.Add((-hx - a, Y)); Arc(-hx, -hy, Math.PI, 1.5 * Math.PI); Arc(hx, -hy, 1.5 * Math.PI, 2 * Math.PI); p.Add((hx + a, Y)); close = new(); us = c.Cx + Math.PI * a + 2 * leg2; }
        double u = 0, gx = 0, gy = 0; var seg = new List<(double x, double y, double l)>();
        for (int i = 1; i < p.Count; i++) { double l = Math.Sqrt(Math.Pow(p[i].x - p[i - 1].x, 2) + Math.Pow(p[i].y - p[i - 1].y, 2)); if (l == 0) continue; int m = l > .01 ? (int)Math.Ceiling(l / .01) : 1; for (int j = 0; j < m; j++) { double t = (j + .5) / m; var q = (p[i - 1].x + t * (p[i].x - p[i - 1].x), p[i - 1].y + t * (p[i].y - p[i - 1].y), l / m); seg.Add(q); u += q.Item3; gx += q.Item1 * q.Item3; gy += q.Item2 * q.Item3; } }
        gx /= u; gy /= u; double wxc = seg.Sum(s => Math.Abs(s.x - gx) * s.l), wyc = seg.Sum(s => Math.Abs(s.y - gy) * s.l), wx0 = seg.Sum(s => Math.Abs(s.x) * s.l), wy0 = seg.Sum(s => Math.Abs(s.y) * s.l);
        var g = p.Concat(close).ToList(); double A = 0, Sx = 0, Sy = 0, Ix = 0, Iy = 0;
        for (int i = 0; i < g.Count; i++) { var (x1, y1) = g[i]; var (x2, y2) = g[(i + 1) % g.Count]; double k = x1 * y2 - x2 * y1; A += k / 2; Sx += k * (x1 + x2) / 6; Sy += k * (y1 + y2) / 6; Ix += k * (x1 * x1 + x1 * x2 + x2 * x2) / 12; Iy += k * (y1 * y1 + y1 * y2 + y2 * y2) / 12; }
        double sg = Math.Sign(A); return new Open(u, sg * A, sg * Sx, sg * Sy, sg * Ix, sg * Iy, wxc, wyc, wx0, wy0, us, gx, gy);
    }
    public enum W { Centroid, Column }
    public static double KPar(double ratio) => KT(ratio);
    // U of one open perimeter; rule = also 6.4.3(4)/(5); kHalf = c1/(2 c2) convention for the parallel moment, c1 perpendicular to the edge
    static (double lin, double star) UOpen(Wp1.Case c, Act f, Open g, double a, int px, int py, W wm, int kMode)
    {
        bool x = px != 0, y = py != 0; var s = Sec(c); double F = c.L * c.B, by = f.my + f.hx * c.H, bx = f.mx - f.hy * c.H;
        // pressure s = q0 + cx*x + cy*y with M_y = +x N, M_x = -y N; its linear part does not cancel on an open perimeter
        double cx = 12 * by / (c.B * Math.Pow(c.L, 3)), cy = -12 * bx / (c.L * Math.Pow(c.B, 3)), v = Math.Max(0, s.q * (F - g.A) - cx * px * g.Sx - cy * py * g.Sy);
        double mx = Dem(f.my, by, g.Ixx / (c.B * Math.Pow(c.L, 3) / 12), Mode.Deduct), my = Dem(f.mx, bx, g.Iyy / (c.L * Math.Pow(c.B, 3) / 12), Mode.Deduct);
        double wx = wm == W.Centroid ? g.WxC : g.Wx0, wy = wm == W.Centroid ? g.WyC : g.Wy0, den = s.d * 1000 * (s.vb * 2 * s.d / a);
        double lin = (v / g.u + KT(c.Cx / c.Cy) * mx / wx + KT(c.Cy / c.Cx) * my / wy) / den, star = 0;
        double pk(double t, double b) => Math.Abs((t + b) / 2) > Math.Abs(t) ? (t + b) / 2 : t; double e1 = Math.Abs(pk(f.my, by)) < 1e-9 ? 0 : px * pk(f.my, by), e2 = Math.Abs(pk(f.mx, bx)) < 1e-9 ? 0 : -py * pk(f.mx, bx);
        if ((e1 < 0 || e2 < 0) && !(e1 > 0 || e2 > 0))
        {
            if (x && y) star = v / g.us / den;
            else if (x) star = (v / g.us + KT(kMode == 0 ? c.Cx / (2 * c.Cy) : kMode == 1 ? c.Cy / (2 * c.Cx) : Math.Max(c.Cy / c.Cx, c.Cx / (2 * c.Cy))) * my / wy) / den;
            else if (y) star = (v / g.us + KT(kMode == 0 ? c.Cy / (2 * c.Cx) : kMode == 1 ? c.Cx / (2 * c.Cy) : Math.Max(c.Cx / c.Cy, c.Cy / (2 * c.Cx))) * mx / wx) / den;
        }
        return (lin, star);
    }
    /// Edges crossed by the 2d outline round a column at (x0, y0): -x, +x, -y, +y.
    static bool[] CutSides(double L, double B, double cx, double cy, double x0, double y0, double r)
    {
        var s = new bool[4]; for (int i = 0; i < 3600; i++) { double t = 2 * Math.PI * i / 3600, x = x0 + Math.Sign(Math.Round(Math.Cos(t), 9)) * cx / 2 + r * Math.Cos(t), y = y0 + Math.Sign(Math.Round(Math.Sin(t), 9)) * cy / 2 + r * Math.Sin(t); s[0] |= x < -L / 2; s[1] |= x > L / 2; s[2] |= y < -B / 2; s[3] |= y > B / 2; } return s;
    }
    /// PM ruling: a shape facing (px, py) belongs to an edge or corner column if its edges are cut and at least one of them has an uncut opposite edge.
    static bool Asym(bool[] s, int px, int py) { bool cx = px == 0 || s[px > 0 ? 1 : 0], cy = py == 0 || s[py > 0 ? 3 : 2]; return cx && cy && ((px != 0 && !s[px > 0 ? 0 : 1]) || (py != 0 && !s[py > 0 ? 2 : 3])); }
    // Open shape with the full moment balance of the enclosed block about the centroid of the perimeter (offset included)
    static double UOff(Wp1.Case c, Act f, Open g, double a, int px, int py)
    {
        var s = Sec(c); double F = c.L * c.B, by = f.my + f.hx * c.H, bx = f.mx - f.hy * c.H, cx = 12 * by / (c.B * Math.Pow(c.L, 3)), cy = -12 * bx / (c.L * Math.Pow(c.B, 3)), v = Math.Max(0, s.q * (F - g.A) - cx * px * g.Sx - cy * py * g.Sy);
        double ex = px * (f.my + by) / 2 - s.q * g.Sx - px * cx * g.Ixx - v * g.gx, ey = -py * (f.mx + bx) / 2 - s.q * g.Sy - py * cy * g.Iyy - v * g.gy;
        return (v / g.u + KT(c.Cx / c.Cy) * Math.Abs(ex) / g.WxC + KT(c.Cy / c.Cx) * Math.Abs(ey) / g.WyC) / (s.d * 1000 * (s.vb * 2 * s.d / a));
    }
    enum Rule { None, AllCuts, OwnTest }
    static (double U, string T, double Off, double Keep) Overall(Wp1.Case c, Act f, Rule rule)
    {
        var b = Search(c, f, Mode.Deduct, true); double U = Math.Max(b.In, b.Out), off = U; string t = b.Out > b.In ? b.Type : "closed"; if (double.IsInfinity(U)) return (U, t, U, U); var kk = Search(c, f, Mode.Keep, true); double keep = Math.Max(kk.In, kk.Out);
        double d = Sec(c).d, ex = (c.L - c.Cx) / 2, ey = (c.B - c.Cy) / 2; var cut = CutSides(c.L, c.B, c.Cx, c.Cy, 0, 0, 2 * d);
        foreach (var (x, y) in new[] { (true, false), (false, true), (true, true) })
        {
            double lim = Math.Min(2 * d, Math.Min(ex, ey)); bool near = (!x || ex < 2 * d) && (!y || ey < 2 * d);
            var memo = new Dictionary<double, Open>(); Open G(double a) => memo.TryGetValue(a, out var z) ? z : memo[a] = OpenGeo(c, a, d, x, y); bool Longer(double a) => OpenLen(c, a, x, y) >= 2 * (c.Cx + c.Cy) + 2 * Math.PI * a;
            foreach (int px in x ? new[] { 1, -1 } : new[] { 0 }) foreach (int py in y ? new[] { 1, -1 } : new[] { 0 })
            {
                bool star = rule == Rule.AllCuts && near || rule == Rule.OwnTest && Asym(cut, px, py);
                var m = Max(a => Longer(a) ? 0 : UOpen(c, f, G(a), a, px, py, W.Centroid, 2).lin, 0, lim, 60).U; if (m > U) { U = m; t = x && y ? "corner shape" : "one edge"; }
                if (star) { m = Max(a => Longer(a) ? 0 : UOpen(c, f, G(a), a, px, py, W.Centroid, 2).star, 0, lim, 60).U; if (m > U) { U = m; t = (x && y ? "corner shape" : "one edge") + ", u1*"; } }
                off = Math.Max(off, Max(a => Longer(a) ? 0 : UOff(c, f, G(a), a, px, py), 0, lim, 60).U);
            }
        }
        return (U, t, Math.Max(U, off), Math.Max(U, keep));
    }
    static double OpenLen(Wp1.Case c, double a, bool x, bool y) => x && y ? c.L / 2 + c.Cx / 2 + c.B / 2 + c.Cy / 2 + Math.PI * a / 2 : x ? 2 * (c.L / 2 + c.Cx / 2) + c.Cy + Math.PI * a : 2 * (c.B / 2 + c.Cy / 2) + c.Cx + Math.PI * a;
    static string Sides(bool[] s) => string.Join(" ", new[] { "-x", "+x", "-y", "+y" }.Where((_, i) => s[i])) is { Length: > 0 } z ? z : "none";
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var md = new StringBuilder(); var rnd = new Random(20261220); var nar = new List<Wp1.Case>(); var sweep = Wp1.Cases().ToArray(); var zero = new Act(0, 0, 0, 0);
        for (int i = 0; i < 600; i++)
        {
            double cx = .3 + .1 * rnd.Next(4), cy = .3 + .1 * rnd.Next(4), hh = new[] { .45, .5, .6, .7, .8 }[rnd.Next(5)], d = hh - .076, clr = d * (.1 + 1.8 * rnd.NextDouble()), B = cy + 2 * clr, LL = B * (1 + 2.5 * rnd.NextDouble()); if (LL < cx + 2 * clr) LL = cx + 2 * clr;
            nar.Add(new Wp1.Case("N" + i, Math.Round(LL, 3), Math.Round(B, 3), hh, cx, cy, hh + .9, 16, 125, 30, Math.Round(400 * LL * B), 1.35));
        }
        var mom = sweep.SelectMany(c => new[] { (0.0, 1.0), (1.0, 0.0), (.7, .7), (.3, -1.0) }.Select(s => { double m = c.N * Math.Min(c.L, c.B) / 30; return (c, f: new Act(0, 0, s.Item1 * m, s.Item2 * m)); })).ToArray();
        var r2 = new Random(20261225); var ran = Enumerable.Range(0, 300).Select(i => { var c = sweep[i % 40]; double m = c.N * Math.Min(c.L, c.B) / 25, h = c.N * .12; double R() => 2 * r2.NextDouble() - 1; return (c, f: new Act(h * R(), i % 3 == 0 ? 0 : h * R(), i % 3 == 0 ? 0 : m * R(), m * R() * .7)); }).ToArray();
        var narM = nar.Take(300).Select(c => { double m = c.N * Math.Min(c.L, c.B) / 30; double R() => 2 * r2.NextDouble() - 1; return (c, f: new Act(0, 0, m * R(), m * R())); }).ToArray();
        var rows = new[] { (new Wp1.Case("ROW 3.3 / 8.8", 3, 3, .6, .4, .4, 1.5, 16, 150, 30, 2100, 1.35), new Act(75, 0, 0, 225)) };
        var sets = new (string, (Wp1.Case c, Act f)[])[] { ("160 moment", mom), ("40 sweep, concentric", sweep.Select(c => (c, zero)).ToArray()), ("600 narrow, concentric", nar.Select(c => (c, zero)).ToArray()), ("Rows 3.3, 8.8", rows), ("300 random H and M", ran), ("300 narrow with moment", narM) };
        md.AppendLine("# DR-10, T2b: edge-column rule only for asymmetric cuts\n\nOwn brute force. The footing edges crossed by the 2d outline are found by walking the outline. TEST-ONLY parameters.\n\n| Set | Production agrees within 1e-4 | Out of scope | Rule on all cuts (before): PASS / FAIL | Ruling (own test): PASS / FAIL | Production: PASS / FAIL | Cases where the own test applies the rule | Worst rel. diff |\n|---|---|---|---|---|---|---|---|"); var lines = new List<string>(); var dis = new List<string>(); int offFlip = 0, offN = 0;
        foreach (var (nm, set) in sets)
        {
            var q = set.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(x =>
            {
                var s = Sec(x.c); bool full = 6 * Math.Abs(x.f.my + x.f.hx * x.c.H) / s.ntot / x.c.L + 6 * Math.Abs(x.f.mx - x.f.hy * x.c.H) / s.ntot / x.c.B <= 1; var m = Wp1.Build(x.c, x.c.H, x.f.hx, x.f.my, x.f.hy, x.f.mx); var r = m.Design(); var g = r["RC06-PUNCHING-FOOTING"]!.Details.First(z => z.LoadCaseId == "ULS1").Result; double e = g.Utilization?.Value ?? double.NaN;
                if (!full) return (x.c, x.f, o: default((double U, string T, double Off, double Keep)), b: default((double U, string T, double Off, double Keep)), e, ok: g.Status == CheckStatus.Blocked || g.Status == CheckStatus.NotVerified, rel: 0.0, cut: new bool[4], full, st: g.Status.ToString());
                var o = Overall(x.c, x.f, Rule.OwnTest); var b = Overall(x.c, x.f, Rule.AllCuts); double rel = double.IsInfinity(o.U) ? (e > 1 || g.Status != CheckStatus.Pass ? 0 : 1) : e / o.U - 1; return (x.c, x.f, o, b, e, ok: Math.Abs(rel) <= 1e-4, rel, cut: CutSides(x.c.L, x.c.B, x.c.Cx, x.c.Cy, 0, 0, 2 * s.d), full, st: g.Status.ToString());
            }).ToArray(); var v = q.Where(z => z.full).ToArray(); bool An(bool[] s) => new[] { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) }.Any(p => Asym(s, p.Item1, p.Item2));
            md.AppendLine($"| {nm} | {q.Count(z => z.ok)}/{q.Length} | {q.Length - v.Length} | {v.Count(z => z.b.U <= 1)} / {v.Count(z => z.b.U > 1)} | {v.Count(z => z.o.U <= 1)} / {v.Count(z => z.o.U > 1)} | {v.Count(z => z.e <= 1)} / {v.Count(z => z.e > 1)} | {v.Count(z => An(z.cut))} | {(v.Length > 0 ? v.Max(z => Math.Abs(z.rel)) : 0):0.0E+0} |");
            foreach (var z in q.Where(z => !z.ok).Take(5)) dis.Add($"{nm} {z.c.Id} (Mx {z.f.mx:0.#}, My {z.f.my:0.#}): own {z.o.U:0.00000} {z.o.T}, production {z.e:0.00000} {z.st}, full contact {z.full}");
            foreach (var z in v.Where(z => z.b.U > 1 && z.o.U <= 1)) lines.Add($"| {(nm == "160 moment" ? "" : nm + ": ")}{z.c.Id} ({z.f.mx:0}, {z.f.my:0}) | {Sides(z.cut)} | {z.b.U:0.0000} ({z.b.T}) | {z.o.U:0.0000} ({z.o.T}) | {z.e:0.0000} | {z.st} | {z.o.Keep:0.0000} | {z.o.Off:0.0000} |");
            if (nm.Contains("concentric")) { offN += v.Length; offFlip += v.Count(z => z.o.U <= 1 && z.o.Off > 1); }
        }
        md.AppendLine("\n## Every case whose FAIL came only from the rule\n\nIn brackets: M_x, M_y in kNm. 'No soil relief': the soil moment inside the perimeter is not deducted. 'With offset': the open shapes also carry the moment from the distance between the column and the centroid of the perimeter (sensitivity, not required by the decision).\n\n| Case | Edges crossed by the 2d outline | U before (own) | U now (own) | U production | Status | No soil relief | With offset |\n|---|---|---|---|---|---|---|---|"); foreach (var l in lines) md.AppendLine(l);
        md.AppendLine($"\nOffset sensitivity in the concentric sets: {offFlip} of {offN} cases would go from U <= 1 to U > 1.");
        // the engine's own test against the ruling, for off-centre columns
        var ac = typeof(V2).GetMethod("AsymmetricCut", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!; var r5 = new Random(20261226); int same = 0, miss = 0, extra = 0, extraBoth = 0, app = 0; var kinds = new int[5];
        for (int i = 0; i < 20000; i++)
        {
            double cx = .4, cy = .4, L = 1 + 3 * r5.NextDouble(), B = 1 + 3 * r5.NextDouble(), r = .6 + .8 * r5.NextDouble(), x0 = r5.Next(3) == 0 ? 0 : (r5.NextDouble() - .5) * (L - cx), y0 = r5.Next(3) == 0 ? 0 : (r5.NextDouble() - .5) * (B - cy); var s = CutSides(L, B, cx, cy, x0, y0, r); kinds[s.Count(z => z)]++;
            foreach (var (px, py) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) })
            { bool own = Asym(s, px, py), eng = (bool)ac.Invoke(null, new object[] { px, py, L / 2 - cx / 2 + x0, L / 2 - cx / 2 - x0, B / 2 - cy / 2 + y0, B / 2 - cy / 2 - y0, r })!; if (own) app++; if (own == eng) same++; else if (own) miss++; else { extra++; if ((px != 0 && s[0] && s[1] && x0 != 0) || (py != 0 && s[2] && s[3] && y0 != 0)) extraBoth++; } }
        }
        md.AppendLine($"\n## The engine's asymmetry test, 20000 random column positions, 8 shapes each\n\nEdges cut 0/1/2/3/4: {string.Join("/", kinds)}. Same answer {same}/160000; own test applies the rule in {app}. Engine misses {miss}. Engine applies it more often in {extra}, of which {extraBoth} are off-centre columns with both opposite edges cut at different distances (safe side).");
        int blk = 0; for (int i = 0; i < 40; i++) { var c = sweep[i]; var m = Wp1.Build(c); m.ColumnX0 = Length.Metres(.1); var g = m.Design()["RC06-PUNCHING-FOOTING"]!; if (g.Details.Where(z => z.LoadCaseId == "ULS1").All(z => z.Result.Status == CheckStatus.Blocked)) blk++; } md.AppendLine($"\nOff-centre column (100 mm): RC06 BLOCKED in {blk}/40.");
        if (dis.Count > 0) md.AppendLine("\nDisagreements:\n\n- " + string.Join("\n- ", dis)); File.WriteAllText(args[0], md.ToString().Replace("\r\n", "\n")); Console.Write(md); return 0;
    }
}
