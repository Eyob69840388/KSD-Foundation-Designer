// DR-07: the inactive gate 4 candidate v2 (R1-N4) against the auditor's own brute-force search. Geometry here is integrated numerically
// (arc between its exact end angles, area by strips); nothing is shared with the engine or with the developer's study tool.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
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
    static (double U, double a) Max(Func<double, double> f, double lo, double hi, int n = 400)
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
    static V2.Result Eng(Wp1.Case c, Act f, bool ded, bool straight)
    {
        var m = Wp1.Build(c, c.H, f.hx, f.my, f.hy, f.mx); var r = m.Design();
        return V2.Evaluate(r.Loads.Single(l => l.LoadCaseId == "ULS1"), new ColumnFootprint(Length.Metres(c.Cx), Length.Metres(c.Cy), Length.Metres(0), Length.Metres(0)), r.ActualLayout!.ToSlabReinforcement(), Stress.Megapascals(c.Fck), m.Profile, new V2.Options { DeductSoilPressureMoment = ded, StraightPerimeters = straight, GridPoints = 1500 });
    }
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var md = new StringBuilder(); var rnd = new Random(20261220); var nar = new List<Wp1.Case>(); var sweep = Wp1.Cases().ToArray(); var zero = new Act(0, 0, 0, 0);
        for (int i = 0; i < 600; i++)
        {
            double cx = .3 + .1 * rnd.Next(4), cy = .3 + .1 * rnd.Next(4), hh = new[] { .45, .5, .6, .7, .8 }[rnd.Next(5)], d = hh - .076, clr = d * (.1 + 1.8 * rnd.NextDouble()), B = cy + 2 * clr, LL = B * (1 + 2.5 * rnd.NextDouble()); if (LL < cx + 2 * clr) LL = cx + 2 * clr;
            nar.Add(new Wp1.Case("N" + i, Math.Round(LL, 3), Math.Round(B, 3), hh, cx, cy, hh + .9, 16, 125, 30, Math.Round(400 * LL * B), 1.35));
        }
        var mom = sweep.SelectMany(c => new[] { (0.0, 1.0), (1.0, 0.0), (.7, .7), (.3, -1.0) }.Select(s => { double m = c.N * Math.Min(c.L, c.B) / 30; return (c, f: new Act(0, 0, s.Item1 * m, s.Item2 * m)); })).ToArray();
        var r2 = new Random(20261223); var ran = Enumerable.Range(0, 300).Select(i => { var c = sweep[i % 40]; double m = c.N * Math.Min(c.L, c.B) / 25, h = c.N * .12; double R() => 2 * r2.NextDouble() - 1; return (c, f: new Act(h * R(), i % 3 == 0 ? 0 : h * R(), i % 3 == 0 ? 0 : m * R(), m * R() * (i % 5 == 0 ? .1 : 1))); }).ToArray();
        var rows = new[] { (new Wp1.Case("ROW 3.3 / 8.8", 3, 3, .6, .4, .4, 1.5, 16, 150, 30, 2100, 1.35), new Act(75, 0, 0, 225)) };
        md.AppendLine("## A. Candidate v2 against the auditor's search\n\nAgreement: overall U within 1e-4 (relative), or both without upper limit, or both out of scope (partial contact). PASS / FAIL and governing type are the auditor's counts.\n\n| Set | D3 | Shapes | Agree | Out of scope | PASS / FAIL | Inside / edge / corner | No upper limit | Type differs | Worst rel. diff |\n|---|---|---|---|---|---|---|---|---|---|");
        int ta = 0, tn = 0; var dis = new List<string>();
        foreach (var (nm, set) in new (string, (Wp1.Case c, Act f)[])[] { ("40 sweep", sweep.Select(c => (c, zero)).ToArray()), ("160 moment", mom), ("600 narrow", nar.Select(c => (c, zero)).ToArray()), ("Rows 3.3, 8.8", rows), ("300 random H and M", ran) })
            foreach (bool ded in new[] { true, false }) foreach (bool st in new[] { true, false })
            {
                var q = set.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(x =>
                {
                    var s = Sec(x.c); double ex = Math.Abs(x.f.my + x.f.hx * x.c.H) / s.ntot, ey = Math.Abs(x.f.mx - x.f.hy * x.c.H) / s.ntot; bool full = 6 * ex / x.c.L + 6 * ey / x.c.B <= 1; var e = Eng(x.c, x.f, ded, st);
                    if (!full || !e.InScope) return (x.c, ok: !full && !e.InScope, u: double.NaN, e: e.InScope ? e.Overall.U : double.NaN, t: "out", et: e.OutOfScopeReason ?? "", rel: 0.0);
                    var o = Search(x.c, x.f, ded ? Mode.Deduct : Mode.Keep, st); double u = Math.Max(o.In, o.Out), eu = e.Overall.U; string t = o.Out > o.In ? o.Type : "inside"; double rel = double.IsInfinity(u) ? (double.IsInfinity(eu) ? 0 : 1) : Math.Abs(eu / u - 1);
                    return (x.c, ok: rel <= 1e-4, u, e: eu, t, et: e.Overall.Type switch { V2.PerimeterType.Inside => "inside", V2.PerimeterType.EdgeCut => "edge", _ => "corner" }, rel);
                }).ToArray(); var v = q.Where(x => x.t != "out").ToArray(); ta += q.Count(x => x.ok); tn += q.Length;
                foreach (var x in q.Where(x => !x.ok).Take(4)) dis.Add($"{nm}, {(ded ? "deducted" : "kept")}, {x.c.Id}: auditor {x.u:0.00000} ({x.t}), candidate {x.e:0.00000} ({x.et})");
                md.AppendLine($"| {nm} | {(ded ? "deducted" : "kept")} | {(st ? "both" : "offset line")} | {q.Count(x => x.ok)}/{q.Length} | {q.Length - v.Length} | {v.Count(x => x.u <= 1)} / {v.Count(x => x.u > 1)} | {v.Count(x => x.t == "inside")} / {v.Count(x => x.t == "edge")} / {v.Count(x => x.t == "corner")} | {v.Count(x => double.IsInfinity(x.u))} | {v.Count(x => x.t != x.et)} | {v.Max(x => x.rel):0.0E+0} |");
            }
        if (dis.Count > 0) md.AppendLine("\nDisagreements (first of each set):\n\n- " + string.Join("\n- ", dis));
        string t1 = $"Candidate v2 agrees with the auditor's search in {ta} of {tn} evaluations.";

        md.AppendLine("\n## B. Figure 6.15 with one edge or one corner (concentric)\n\nThe candidate has the offset line cut at the edge and straight lines across the full width. It does not have the U-shaped (one edge) or L-shaped (corner) perimeter of Figure 6.15.\n");
        var fig = nar.Concat(sweep).AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(c => { var o = Search(c, zero, Mode.Keep, true); return (c, v2: Math.Max(o.In, o.Out), i: o.In, g: Fig615(c)); }).ToArray(); string t2 = "";
        foreach (var (nm, q) in new[] { ("600 narrow footings", fig.Take(600).ToArray()), ("40-case sweep", fig.Skip(600).ToArray()) })
        {
            var hi = q.Where(x => x.g > x.v2 * (1 + 1e-6)).ToArray(); var ch = hi.Where(x => x.v2 <= 1 && x.g > 1).ToArray(); string s = $"{nm}: one-edge or corner perimeter gives a higher U than the candidate in {hi.Length} of {q.Length}; largest ratio {(hi.Length > 0 ? hi.Max(x => x.g / x.v2) : 1):0.000}; candidate PASS but Figure 6.15 FAIL in {ch.Length}."; t2 += s + " ";
            md.AppendLine("- " + s); foreach (var x in ch.OrderByDescending(x => x.g / x.v2).Take(5)) md.AppendLine($"  - {x.c.Id}: {x.c.L} × {x.c.B} × {x.c.H}, column {x.c.Cx:0.0} × {x.c.Cy:0.0}: candidate {x.v2:0.000}, one edge or corner {x.g:0.000}");
        }

        md.AppendLine("\n## C. Order of D2 and D3 (300 random actions with H)\n\nThe candidate picks the larger of M_int and M_int + H·t/2 first and then deducts. Compared with: (1) equilibrium at mid-depth, |M_mid − M_base·r|; (2) deducting from both moments and keeping the larger result.\n\nr = I(inside)/I(footing). Base friction is ignored.\n");
        var cmp = ran.Where(x => { var s = Sec(x.c); return 6 * Math.Abs(x.f.my + x.f.hx * x.c.H) / s.ntot / x.c.L + 6 * Math.Abs(x.f.mx - x.f.hy * x.c.H) / s.ntot / x.c.B <= 1; }).AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(x => { double T(Mode m) { var o = Search(x.c, x.f, m, true); return Math.Max(o.In, o.Out); } return (x.c, x.f, d: T(Mode.Deduct), e: T(Mode.Equilibrium), v: T(Mode.Envelope)); }).ToArray(); var fin = cmp.Where(x => !double.IsInfinity(x.d)).ToArray();
        string t3 = $"D2/D3 order, {cmp.Length} actions ({cmp.Length - fin.Length} without upper limit under the candidate): lower than equilibrium at mid-depth in {fin.Count(x => x.e > x.d * (1 + 1e-6) && !double.IsInfinity(x.e))} (largest ratio {fin.Where(x => !double.IsInfinity(x.e)).Max(x => x.e / x.d):0.000}); lower than the envelope in {fin.Count(x => x.v > x.d * (1 + 1e-6))}, of which the envelope has no upper limit in {fin.Count(x => double.IsInfinity(x.v))} (largest finite ratio {fin.Where(x => !double.IsInfinity(x.v)).Max(x => x.v / x.d):0.000}).";
        md.AppendLine(t3); File.WriteAllText(args[0], ("# DR-07 probe (engine 90a7658)\n\n**Totals.** " + t1 + "\n\n" + t2 + "\n\n" + t3 + "\n\n" + md).Replace("\r\n", "\n")); Console.WriteLine(t1 + "\n" + t2 + "\n" + t3); return 0;
    }
}
