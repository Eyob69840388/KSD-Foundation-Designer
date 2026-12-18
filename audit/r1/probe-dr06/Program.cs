// DR-06: (A) RC09 with and without a declared permanent split, including zero moment (R1-N1, AUD-R1-024);
// (B) RC10 on the area effective under N and the joint moments (R1-N2, AUD-R1-022); (C) conservatism claims of the W12 G_k note (R1-N3).
// The joint solver is the auditor's own from probe-dr04 (exact polygon clipping); nothing here comes from the engine.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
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
    static FootingDesignResult Des(double cx, double cy, double N, double hx, double hy, double mxi, double myi, double gamma, double? gk, string? src, double z)
    {
        double lever = z - 0.6; var c = new Wp1.Case("DR05", 4, 4, 0.6, cx, cy, 1.5, 16, 150, 30, N, gamma);
        var m = Wp1.Build(c, z, hx, myi - lever * hx, hy, mxi + lever * hy); m.Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "audit" };
        var i = m.Combinations[1].Input; i.ColumnPermanentCharacteristicKN = gk; i.ColumnPermanentProvenance = src;
        return m.Design();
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
    static CalculationRecord Rec(FootingDesignResult d, string id) => d[id]!.Details.First(q => q.LoadCaseId == "ULS1");
    static double Nmin(double N, double gamma, double g) => Math.Min(gamma, 1) * g + Math.Min(0, N - gamma * g);
    // RC10 reference: worst of N and N_min on min(A_comp, A_eff); NaN = BLOCKED (resultant outside, or no compression, with a moment)
    static double Bear(double cx, double cy, double N, double mx, double my, double gamma, double? gk)
    {
        if (mx == 0 && my == 0) return N / (cx * cy * 17000);
        double w = 0; foreach (var n in gk is double g ? new[] { N, Nmin(N, gamma, g) } : new[] { N })
        {
            double ex = Math.Abs(my) / n, ey = Math.Abs(mx) / n; if (n <= 0 || ex >= cx / 2 || ey >= cy / 2) return double.NaN;
            double ac = 6 * ex / cx + 6 * ey / cy > 1 ? Joint(cx, cy, n, ex, ey).Area : cx * cy; w = Math.Max(w, n / (Math.Min(ac, (cx - 2 * ex) * (cy - 2 * ey)) * 17000));
        }
        return w;
    }
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var md = new StringBuilder("# DR-06 probe (engine 1b7ef75)\n\n"); var rnd = new Random(20261222);
        var dims = new[] { (.4, .4), (.3, .6), (.6, .3), (.25, .8), (.5, .4) }; int ok9 = 0, ok10 = 0, b9 = 0, b10 = 0, undM = 0, und0 = 0, undPassM = 0, fail10 = 0, oldDiff = 0, comp = 0; double w9 = 0, w10 = 0;
        md.AppendLine("## A, B. 400 joints: RC09 and RC10 against the auditor's oracle\n\n| # | c_x×c_y | N | γ_G | G_k | M_x / M_y | RC09 expected / engine | RC10 expected / engine | Result |\n|---|---|---|---|---|---|---|---|---|");
        for (int i = 0; i < 400; i++)
        {
            var (cx, cy) = dims[i % 5]; double N = Math.Round((.1 + .8 * rnd.NextDouble()) * cx * cy * 17000), gamma = new[] { .9, 1, 1.35 }[rnd.Next(3)]; int kind = i % 8;
            double? gk = kind <= 2 ? null : kind == 7 ? N * (1 + 1.5 * rnd.NextDouble()) : N * (.2 + .7 * rnd.NextDouble()); string? src = kind == 2 ? null : "audit"; double? passed = kind == 2 ? N : gk;
            double s = (i / 8) % 5 == 0 ? 0 : (i / 8) % 5 == 1 ? .1 : (i / 8) % 5 == 4 ? .9 : .4, myi = N * cx * s * (rnd.NextDouble() - .5), mxi = (i / 40) % 2 == 0 ? 0 : N * cy * s * (rnd.NextDouble() - .5);
            double hx = Math.Round(N * .1 * (rnd.NextDouble() - .5), 3), hy = Math.Round(N * .1 * (rnd.NextDouble() - .5), 3), H = Math.Sqrt(hx * hx + hy * hy); bool mom = myi != 0 || mxi != 0;
            double e9 = gk == null && mom ? double.NaN : Expected(cx, cy, N, H, mxi, myi, gamma, gk), e10 = Bear(cx, cy, N, mxi, myi, gamma, gk);
            var d = Des(cx, cy, N, hx, hy, mxi, myi, gamma, passed, src, i % 2 == 0 ? .6 : 0); var r9 = Rec(d, RestrictedDomain.InterfaceShearCheckId); var r10 = Rec(d, "RC10-LOCAL-BEARING");
            double u9 = r9.Result.Utilization?.Value ?? double.NaN, u10 = r10.Result.Utilization?.Value ?? double.NaN;
            bool g9 = double.IsNaN(e9) ? r9.Result.Status == CheckStatus.Blocked : Math.Abs(u9 - e9) <= 1e-6 * e9, g10 = double.IsNaN(e10) ? r10.Result.Status == CheckStatus.Blocked : Math.Abs(u10 - e10) <= 1e-6 * e10 && r10.Result.Status == (e10 > 1 ? CheckStatus.Fail : CheckStatus.NotVerified);
            if (g9) ok9++; if (g10) ok10++; if (double.IsNaN(e9)) b9++; else if (g9 && e9 > 0) w9 = Math.Max(w9, Math.Abs(u9 - e9) / e9); if (double.IsNaN(e10)) b10++; else { if (g10) w10 = Math.Max(w10, Math.Abs(u10 - e10) / e10); if (e10 > 1) fail10++; }
            if (gk == null) { if (mom) { undM++; if (r9.Result.Status == CheckStatus.Pass) undPassM++; } else und0++; }
            if (!(Math.Abs(N / (cx * cy * 17000) - u10) <= 1e-6 * u10)) oldDiff++; if (mom && !double.IsNaN(e10)) comp++;
            md.AppendLine($"| {i} | {cx}×{cy} | {N} | {gamma} | {(gk is double q ? G(Math.Round(q, 1)) : kind == 2 ? "no source" : "unknown")} | {mxi:0.0} / {myi:0.0} | {G(e9)} / {r9.Result.Status} {G(u9)} | {G(e10)} / {r10.Result.Status} {G(u10)} | **{(g9 && g10 ? "PASS" : "FAIL")}** |");
        }
        string t1 = $"RC09: {ok9}/400 agree (expected BLOCKED {b9}; worst rel. diff {w9:0.0E+0}). Undeclared with a moment {undM}, of which PASS {undPassM}; undeclared without a moment {und0}.", t2 = $"RC10: {ok10}/400 agree (expected BLOCKED {b10}, FAIL {fail10}; worst rel. diff {w10:0.0E+0}). Control: the former basis N/(A_c0·f_cd) differs from the engine in {oldDiff}/400.";

        md.AppendLine("\n## A2. DR-05 part B: 45 undeclared actions\n\n| N | H | M | Undeclared | Declared 0.6 / 0.4 / 0.2 N/γ_G |\n|---|---|---|---|---|"); int pas = 0, con = 0;
        string R(CalculationRecord r) => $"{r.Result.Status} {G(r.Result.Utilization?.Value ?? double.NaN)}"; CalculationRecord S9(double n, double h, double m, double? g) => Rec(Des(.4, .4, n, h, 0, 0, m, 1.35, g, g == null ? null : "audit", .6), RestrictedDomain.InterfaceShearCheckId);
        foreach (var n in new[] { 600.0, 1000, 1600 }) foreach (var h in new[] { 20.0, 40, 60 }) foreach (var f in new[] { 0.0, .05, .10, .15, .166 })
        { double m = f * .4 * n; var un = S9(n, h, m, null); var de = new[] { .6, .4, .2 }.Select(x => S9(n, h, m, x * n / 1.35)).ToArray(); if (un.Result.Status == CheckStatus.Pass) { pas++; if (de.Any(x => x.Result.Status != CheckStatus.Pass)) con++; } md.AppendLine($"| {n} | {h} | {m:0.#} | {R(un)} | {string.Join(" / ", de.Select(R))} |"); }
        string t3 = $"DR-05 part B: {pas}/45 PASS undeclared, {con} of them contradicted by one of the three declared splits.";
        md.AppendLine("\n## A3. Zero moment, undeclared, against variable uplift\n\n| N | H | Undeclared | G_k = N | G_k = 2N | G_k = 3N | N_min at 3N |\n|---|---|---|---|---|---|---|"); int z = 0, zc = 0;
        foreach (var n in new[] { 200.0, 600, 1000, 1600 }) foreach (var h in new[] { 20.0, 40, 60 }) { var un = S9(n, h, 0, null); var de = new[] { 1.0, 2, 3 }.Select(x => S9(n, h, 0, x * n)).ToArray(); if (un.Result.Status == CheckStatus.Pass) { z++; if (de.Any(x => x.Result.Status != CheckStatus.Pass)) zc++; } md.AppendLine($"| {n} | {h} | {R(un)} | {string.Join(" | ", de.Select(R))} | {Nmin(n, 1.35, 3 * n):0.#} |"); }
        string t4 = $"Zero moment: {z}/12 PASS undeclared, {zc} of them contradicted by a declared split with variable uplift.";

        md.AppendLine("\n## B2. DR-04 part B table, both bases (column 0.4 m, N from the combination, split not declared)\n\n| N | M_int | U on A_comp | U on A_eff | Engine |\n|---|---|---|---|---|");
        foreach (var (n, m) in new[] { (2100.0, 225.0), (2100, 0), (2100, 140), (2100, 300), (2600, 390), (600, 90) })
        { double e = m / n, ac = 6 * e / .4 > 1 ? Joint(.4, .4, n, e, 0).Area : .16; md.AppendLine($"| {n} | {m} | {n / (ac * 17000):0.0000} | {n / ((.4 - 2 * e) * .4 * 17000):0.0000} | {R(Rec(Des(.4, .4, n, 0, 0, 0, m, 1.35, null, null, .6), "RC10-LOCAL-BEARING"))} |"); }

        md.AppendLine("\n## C. W12 claims on the direction of G_k errors (N_min = min(1, γ_G)·G_k + min(0, N − γ_G·G_k))\n\n**C1. \"A missed permanent case gives a lower G_k, which is conservative for RC09.\"** γ_G 1.35, column 0.4 m, H 60 kN, M 0.\n\n| N | True G_k | Entered G_k (a case missed) | N_min true | N_min entered | RC09 U true / entered (engine) | Conservative? |\n|---|---|---|---|---|---|---|");
        foreach (var (n, gt, ge) in new[] { (1500.0, 800.0, 600.0), (1000, 1000, 750), (600, 1200, 600), (400, 1100, 400) })
        { double a = Nmin(n, 1.35, gt), b = Nmin(n, 1.35, ge); md.AppendLine($"| {n} | {gt} | {ge} | {a:0.#} | {b:0.#} | {R(S9(n, 60, 0, gt))} / {R(S9(n, 60, 0, ge))} | {(b <= a ? "yes" : "**NO**")} |"); }
        int sw = 0, bad = 0; for (int i = 0; i < 20000; i++) { double n = 1000, gt = n * (.1 + 1.9 * rnd.NextDouble()), ge = gt * rnd.NextDouble(); sw++; if (Nmin(n, 1.35, ge) > Nmin(n, 1.35, gt) + 1e-9) bad++; }
        md.AppendLine($"\nRandom check, G_k/N from 0.1 to 2.0: entering a lower G_k raises N_min in {bad} of {sw} samples.\n\n**C2. \"Actual factor on a permanent case lower than γ_G: conservative.\"** True N_min uses the actual factor γ_a.\n\n| N | G_k | γ_G confirmed | γ_a in the combination | N_min calculated | N_min true | Conservative? |\n|---|---|---|---|---|---|---|");
        foreach (var (n, g, gc, ga) in new[] { (1500.0, 1000.0, 1.35, 1.0), (1500, 1000, 1.0, .9), (2000, 1000, 1.35, .9), (1000, 1000, 1.0, 1.35) }) { double a = Nmin(n, gc, g), b = Nmin(n, ga, g); md.AppendLine($"| {n} | {g} | {gc} | {ga} | {a:0.#} | {b:0.#} | {(a <= b ? "yes" : "**NO**")} |"); }
        md.Insert(md.ToString().IndexOf("## A, B."), $"**Totals.** {t1}\n\n{t2}\n\n{t3}\n\n{t4}\n\n"); File.WriteAllText(args[0], md.ToString().Replace("\r\n", "\n")); Console.WriteLine(t1 + "\n" + t2 + "\n" + t3 + "\n" + t4); return 0;
    }
}
