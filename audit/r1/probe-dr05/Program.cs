// DR-05: (A) RC09 with the minimum normal force (AUD-R1-020); (B) undeclared split against declared splits of the same N;
// (C) W11 gate 4 study figures, brute force, including the biaxial cases that the study did not compare.
// The joint solver is the auditor's own from probe-dr04 (exact polygon clipping); nothing here comes from the engine or the study tool.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Ksd.Domain.Checks;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Pipeline;

static class P
{
    // sigma(x,y) = a + b x + c y, compression only, on cx x cy centred at 0. Units kN, m.
    static List<(double x, double y)> Clip(double cx, double cy, double a, double b, double c)
    {
        var p = new[] { (-cx / 2, -cy / 2), (cx / 2, -cy / 2), (cx / 2, cy / 2), (-cx / 2, cy / 2) };
        var o = new List<(double, double)>();
        for (int i = 0; i < 4; i++)
        {
            var (x1, y1) = p[i]; var (x2, y2) = p[(i + 1) % 4];
            double s1 = a + b * x1 + c * y1, s2 = a + b * x2 + c * y2;
            if (s1 >= 0) o.Add((x1, y1));
            if ((s1 > 0 && s2 < 0) || (s1 < 0 && s2 > 0)) { double t = s1 / (s1 - s2); o.Add((x1 + t * (x2 - x1), y1 + t * (y2 - y1))); }
        }
        return o;
    }
    // exact integrals of 1, x, y, xx, xy, yy over the polygon (edge-midpoint rule, exact for quadratics)
    static double[] Mom(List<(double x, double y)> g)
    {
        var m = new double[6];
        for (int i = 1; i + 1 < g.Count; i++)
        {
            var (A, B, C) = (g[0], g[i], g[i + 1]);
            double ar = Math.Abs((B.x - A.x) * (C.y - A.y) - (C.x - A.x) * (B.y - A.y)) / 2;
            foreach (var (u, v) in new[] { (A, B), (B, C), (C, A) })
            {
                double x = (u.x + v.x) / 2, y = (u.y + v.y) / 2, w = ar / 3;
                m[0] += w; m[1] += w * x; m[2] += w * y; m[3] += w * x * x; m[4] += w * x * y; m[5] += w * y * y;
            }
        }
        return m;
    }
    static double Det(double[,] q) => q[0, 0] * (q[1, 1] * q[2, 2] - q[1, 2] * q[2, 1]) - q[0, 1] * (q[1, 0] * q[2, 2] - q[1, 2] * q[2, 0]) + q[0, 2] * (q[1, 0] * q[2, 1] - q[1, 1] * q[2, 0]);
    public static (double Area, double Peak, double a, double b, double c, double Res) Joint(double cx, double cy, double N, double ex, double ey)
    {
        double a = N / (cx * cy), b = 12 * N * ex / (cx * cx * cx * cy), c = 12 * N * ey / (cy * cy * cy * cx), res = 1;
        double[] F(double a0, double b0, double c0, out double[] m)
        {
            m = Mom(Clip(cx, cy, a0, b0, c0));
            return new[] { N - (a0 * m[0] + b0 * m[1] + c0 * m[2]), (N * ex - (a0 * m[1] + b0 * m[3] + c0 * m[4])) / cx, (N * ey - (a0 * m[2] + b0 * m[4] + c0 * m[5])) / cy };
        }
        double Norm(double[] f) => Math.Sqrt(f.Sum(v => v * v)) / N;
        for (int it = 0; it < 500; it++)
        {
            var f = F(a, b, c, out var m); res = Norm(f); if (res < 1e-13) break;
            var J = new[,] { { m[0], m[1], m[2] }, { m[1] / cx, m[3] / cx, m[4] / cx }, { m[2] / cy, m[4] / cy, m[5] / cy } };
            double d = Det(J); var s = new double[3];
            for (int k = 0; k < 3; k++) { var q = (double[,])J.Clone(); for (int r = 0; r < 3; r++) q[r, k] = f[r]; s[k] = Det(q) / d; }
            double t = 1; while (t > 1e-9 && !(Norm(F(a + t * s[0], b + t * s[1], c + t * s[2], out _)) < res)) t /= 2;
            if (t <= 1e-9) break;
            a += t * s[0]; b += t * s[1]; c += t * s[2];
        }
        return (Mom(Clip(cx, cy, a, b, c))[0], a + Math.Abs(b) * cx / 2 + Math.Abs(c) * cy / 2, a, b, c, res);
    }
    static string G(double v) => double.IsNaN(v) ? "-" : v.ToString("0.######", CultureInfo.InvariantCulture);
    static CalculationRecord Rc09(double cx, double cy, double N, double hx, double hy, double mxi, double myi, double gamma, double? gk, string? src, double z)
    {
        double lever = z - 0.6; var c = new Wp1.Case("DR05", 4, 4, 0.6, cx, cy, 1.5, 16, 150, 30, N, gamma);
        var m = Wp1.Build(c, z, hx, myi - lever * hx, hy, mxi + lever * hy); m.Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "audit" };
        var i = m.Combinations[1].Input; i.ColumnPermanentCharacteristicKN = gk; i.ColumnPermanentProvenance = src;
        return m.Design()[RestrictedDomain.InterfaceShearCheckId]!.Details.First(q => q.LoadCaseId == "ULS1");
    }
    // expected RC09 under the directed rule; NaN = BLOCKED. N_min = least factored force of {permanent at min(1, gamma)} plus variable part only if tension.
    static double Expected(double cx, double cy, double N, double H, double mxi, double myi, double gamma, double? gk)
    {
        double fcd = 17, fctd = 0.85 * 0.7 * 0.3 * Math.Pow(30, 2.0 / 3) / 1.5, vmax = 0.5 * 0.6 * (1 - 30.0 / 250) * fcd, n = N;
        if (gk is double g) { double q = N - gamma * g; n = (gamma < 1 ? gamma : 1) * g + (q < 0 ? q : 0); if (n <= 0) return double.NaN; }
        double ex = Math.Abs(myi) / n, ey = Math.Abs(mxi) / n; if (ex >= cx / 2 || ey >= cy / 2) return double.NaN;
        bool open = 6 * ex / cx + 6 * ey / cy > 1; if (open && gk == null) return double.NaN;
        double A = open ? Joint(cx, cy, n, ex, ey).Area : cx * cy, sn = gk == null ? 0 : Math.Min(n / A / 1000, 0.6 * fcd);
        return H / A / 1000 / Math.Min((open ? 0 : 0.4 * fctd) + 0.7 * sn, vmax);
    }
    static double KT(double r) => r <= .5 ? .45 : r <= 1 ? .45 + (r - .5) * .3 : r <= 2 ? .6 + (r - 1) * .1 : r <= 3 ? .7 + (r - 2) * .1 : .8;
    static (double U, double A, double Lim, double TwoD) Punch(Wp1.Case c, double mx, double my, bool inside, int n = 60000)
    {
        double dX = c.H * 1000 - 60 - c.Phi / 2.0, dY = dX - c.Phi, d = (dX + dY) / 2000, bar = Math.PI * c.Phi * c.Phi / 4;
        double asX = (Math.Floor((c.B * 1000 - 120 - c.Phi) / c.S + 1e-9) + 1) * bar / c.B, asY = (Math.Floor((c.L * 1000 - 120 - c.Phi) / c.S + 1e-9) + 1) * bar / c.L;
        double rho = Math.Min(Math.Sqrt(asX / 1000 / dX * asY / 1000 / dY), .02), k = Math.Min(1 + Math.Sqrt(.2 / d), 2);
        double vb = Math.Max(.12 * k * Math.Pow(100 * rho * c.Fck, 1 / 3.0), .035 * Math.Pow(k, 1.5) * Math.Sqrt(c.Fck));
        double F = c.L * c.B, st = c.Cx * c.Cy, wo = c.Gamma * 18 * (c.Df - c.H), up = (c.N + wo * (F - st)) / F;   // slab weight cancels
        double lim = inside ? Math.Min(2 * d, Math.Min((c.L - c.Cx) / 2, (c.B - c.Cy) / 2)) : 2 * d, bu = -1, ba = 0;
        double W(double p, double q, double a) => p * p / 2 + p * q + 2 * q * a + 4 * a * a + Math.PI * a * p;
        for (int i = 1; i <= n; i++)
        {
            double a = lim * i / n, u = 2 * (c.Cx + c.Cy) + 2 * Math.PI * a, A = st + 2 * (c.Cx + c.Cy) * a + Math.PI * a * a, v = c.N - up * A + wo * (A - st);
            double beta = 1 + u / v * (KT(c.Cx / c.Cy) * Math.Abs(my) / W(c.Cx, c.Cy, a) + KT(c.Cy / c.Cx) * Math.Abs(mx) / W(c.Cy, c.Cx, a));
            double U = beta * v / (u * d * 1000) / (vb * 2 * d / a); if (U > bu) { bu = U; ba = a; }
        }
        return (bu, ba, lim, 2 * d);
    }
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var md = new StringBuilder("# DR-05 probe (engine e54f422)\n\n"); var rnd = new Random(20261219);
        md.AppendLine("## A. RC09 minimum normal force: 300 joints\n\n| # | c_x×c_y | N | γ_G | G_k | M_x / M_y | Expected U | Engine U | Status | Result |\n|---|---|---|---|---|---|---|---|---|---|");
        var dims = new[] { (.4, .4), (.3, .6), (.6, .3), (.25, .8), (.5, .4) }; int ok = 0, bad = 0, blk = 0, unk = 0, upl = 0, noSplitEffect = 0; double worst = 0;
        for (int i = 0; i < 300; i++)
        {
            var (cx, cy) = dims[i % 5]; double N = Math.Round((.1 + .6 * rnd.NextDouble()) * cx * cy * 17000), gamma = new[] { .9, 1, 1.35 }[rnd.Next(3)];
            int kind = i % 6; double? gk = kind <= 1 ? null : kind == 5 ? N * (1 + .6 * rnd.NextDouble()) : N * (.3 + .6 * rnd.NextDouble());
            string? src = kind == 1 ? null : "audit"; double? passed = kind == 1 ? N : gk;                // kind 1: G_k given without a source must count as unknown
            double s = i % 4 == 0 ? 0 : i % 4 == 1 ? .12 : .3, myi = N * cx * s * (rnd.NextDouble() * 2 - 1), mxi = N * cy * s * (rnd.NextDouble() * 2 - 1);
            double hx = Math.Round(N * .1 * (rnd.NextDouble() - .5), 3), hy = Math.Round(N * .1 * (rnd.NextDouble() - .5), 3), H = Math.Sqrt(hx * hx + hy * hy);
            double e = Expected(cx, cy, N, H, mxi, myi, gamma, gk); var r = Rc09(cx, cy, N, hx, hy, mxi, myi, gamma, passed, src, i % 2 == 0 ? .6 : 0);
            double u = r.Result.Utilization?.Value ?? double.NaN; bool g = double.IsNaN(e) ? r.Result.Status == CheckStatus.Blocked : Math.Abs(u - e) <= 1e-6 * e;
            if (g) ok++; else bad++; if (double.IsNaN(e)) blk++; else if (g) worst = Math.Max(worst, Math.Abs(u - e) / e);
            if (gk == null) unk++; else if (N < gamma * gk) upl++;
            double old = Expected(cx, cy, N, H, mxi, myi, 1, N); if (!(Math.Abs(old - u) <= 1e-6 * u) ) noSplitEffect++;
            md.AppendLine($"| {i} | {cx}×{cy} | {N} | {gamma} | {(gk is double q ? G(Math.Round(q, 1)) : kind == 1 ? "no source" : "unknown")} | {mxi:0.0} / {myi:0.0} | {G(e)} | {G(u)} | {r.Result.Status} | **{(g ? "PASS" : "FAIL")}** |");
        }
        string t1 = $"A: {ok} agree, {bad} disagree of 300 (expected BLOCKED {blk}; split unknown {unk}; variable uplift {upl}); worst rel. diff {worst:0.0E+0}. Control: the old full-N basis differs from the engine in {noSplitEffect} of 300.";

        md.AppendLine("\n## B. Split not declared, against declared splits of the same N (column 0.4 × 0.4 m, C30/37, γ_G 1.35)\n\n| N | H | M | e/c with N | Not declared | G_k = 0.6 N/γ_G | G_k = 0.4 N/γ_G | G_k = 0.2 N/γ_G |\n|---|---|---|---|---|---|---|---|");
        string R(CalculationRecord r) => $"{r.Result.Status} {G(r.Result.Utilization?.Value ?? double.NaN)}"; int pu = 0, worse = 0, tot = 0;
        foreach (var n in new[] { 600.0, 1000, 1600 }) foreach (var h in new[] { 20.0, 40, 60 }) foreach (var f in new[] { 0.0, .05, .10, .15, .166 })
        {
            var un = Rc09(.4, .4, n, h, 0, 0, f * .4 * n, 1.35, null, null, .6); var d = new[] { .6, .4, .2 }.Select(x => Rc09(.4, .4, n, h, 0, 0, f * .4 * n, 1.35, x * n / 1.35, "audit", .6)).ToArray();
            tot++; if (un.Result.Status == CheckStatus.Pass) { pu++; if (d.Any(x => x.Result.Status != CheckStatus.Pass)) worse++; }
            md.AppendLine($"| {n} | {h} | {f * .4 * n:0.#} | {f} | {R(un)} | {R(d[0])} | {R(d[1])} | {R(d[2])} |");
        }
        string t2 = $"B: of {tot} actions, {pu} PASS with the split not declared; {worse} of those are BLOCKED or FAIL for at least one of the three declared splits.";
        var r88 = Rc09(.4, .4, 2100, 75, 0, 0, 225, 1.35, 2100 / 1.35, "audit", .6); double e88 = Expected(.4, .4, 2100, 75, 0, 225, 1.35, 2100 / 1.35);
        md.AppendLine($"\nRow 8.8 action: not declared {R(Rc09(.4, .4, 2100, 75, 0, 0, 225, 1.35, null, null, .6))}; N wholly permanent (G_k = 2100/1.35) {R(r88)}, oracle {G(e88)}.");

        var cs = Wp1.Cases().ToArray(); var sets = new[] { (0.0, 0.0), (0.0, 1.0), (1.0, 0.0), (.7, .7), (.3, -1.0) };
        var res = cs.SelectMany(c => sets.Select((m, j) => (c, j, m))).AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(x => { double m = x.c.N * Math.Min(x.c.L, x.c.B) / 30; return (x.c, x.j, p: Punch(x.c, x.m.Item1 * m, x.m.Item2 * m, true)); }).ToArray();
        bool Edge((double U, double A, double Lim, double TwoD) p) => p.Lim < p.TwoD - 1e-12;
        string Cnt(IEnumerable<(Wp1.Case c, int j, (double U, double A, double Lim, double TwoD) p)> q) { var v = q.ToArray(); return $"{v.Length} ({v.Count(x => x.p.U <= 1)} PASS, {v.Count(x => x.p.U > 1)} FAIL)"; }
        md.AppendLine("\n## C. Gate 4 study, auditor brute force (60 000 points)\n\n| Quantity | Auditor |\n|---|---|");
        var co = res.Where(x => x.j == 0).ToArray(); var mo = res.Where(x => x.j > 0).ToArray();
        md.AppendLine($"| Concentric, today's edge rule | {Cnt(co.Where(x => !Edge(x.p)))} |\n| Concentric, perimeters inside (b) | {Cnt(co)} |\n| With moment, today's edge rule (c1) | {Cnt(mo.Where(x => !Edge(x.p)))} |\n| With moment, perimeters inside (c2) | {Cnt(mo)} |");
        foreach (var (nm, q) in new[] { ("concentric", co), ("with moment", mo) }) { var e = q.Where(x => Edge(x.p)).ToArray(); md.AppendLine($"| Newly evaluated, {nm} | {e.Length}; at the inside limit {e.Count(x => x.p.A >= x.p.Lim * (1 - 1e-4))}; highest U {e.Max(x => x.p.U):0.0000} |"); }
        var geo = new Wp1.Case("R88", 3, 3, .6, .4, .4, 1.5, 16, 150, 30, 2100, 1.35);
        md.AppendLine("\nAUD-R1-021 options (M at the slab top, t/2 = 0.3 m)\n\n| N, H, M_int | 1 | 2a signed | 2b magnitudes |\n|---|---|---|---|");
        foreach (var (n, h, m) in new[] { (2100.0, 75.0, 225.0), (2100, 75, -45), (2500, 150, -90), (2550, 150, -90), (2100, 75, 0) })
        { string U(double q) => Punch(geo with { N = n }, 0, q, true).U.ToString("0.0000"); md.AppendLine($"| {n}, {h}, {m} | {U(m)} | {U(m + .3 * h)} | {U(Math.Abs(m) + .3 * h)} |"); }
        md.Insert(md.ToString().IndexOf("## A."), $"**Totals.** {t1}\n\n{t2}\n\n"); File.WriteAllText(args[0], md.ToString().Replace("\r\n", "\n"));
        Console.WriteLine(t1 + "\n" + t2); return 0;
    }
}
