// DR-04: RC09 joint stress on rectangular, biaxially loaded joints, and RC10 against the same joint stress state.
// Closes a gap of WP9-W02: all J0-J6 joints are square, and its biaxial reference ignores A_comp and the stress cap.
// The oracle below is new: exact polygon clipping + Newton. It shares no code with the engine or with audit/r1/oracle.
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
    // integral over the joint of min(sigma, cap) (interpretation: the cap applied pointwise), midpoint grid
    static double Capped(double cx, double cy, double a, double b, double c, double cap, int n = 1500)
    {
        double s = 0; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            s += Math.Min(Math.Max(0, a + b * cx * ((i + .5) / n - .5) + c * cy * ((j + .5) / n - .5)), cap);
        return s * cx * cy / n / n;
    }
    sealed record Ref(double U, double A, double vRdi, double vEdi, double Mean, double Peak, double UPoint, double Res);
    static Ref Oracle(double cx, double cy, double fck, double N, double H, double mxi, double myi)
    {
        double fcd = 0.85 * fck / 1.5, fctd = 0.85 * 0.7 * 0.3 * Math.Pow(fck, 2.0 / 3) / 1.5, vmax = 0.5 * 0.6 * (1 - fck / 250) * fcd;
        double ex = Math.Abs(myi) / N, ey = Math.Abs(mxi) / N, k = 6 * ex / cx + 6 * ey / cy;
        if (ex >= cx / 2 || ey >= cy / 2) return new Ref(double.PositiveInfinity, 0, 0, 0, 0, 0, 0, 0);
        var j = Joint(cx, cy, N, ex, ey);
        double A = k <= 1 ? cx * cy : j.Area, co = k <= 1 ? 0.40 * fctd : 0, mean = N / A / 1000;
        double v = Math.Min(co + 0.7 * Math.Min(mean, 0.6 * fcd), vmax), e = H / A / 1000;
        double vp = Math.Min(co + 0.7 * Capped(cx, cy, j.a, j.b, j.c, 0.6 * fcd * 1000) / A / 1000, vmax);
        return new Ref(e / v, A, v, e, mean, j.Peak / 1000, e / vp, j.Res);
    }
    static int Main(string[] args)
    {
        var md = new StringBuilder(); int ok = 0, bad = 0, part = 0, full = 0, outN = 0, capN = 0, swapSeen = 0; double worst = 0, maxRes = 0;
        string G(double v) => double.IsInfinity(v) ? "none" : v.ToString("0.######", CultureInfo.InvariantCulture);
        (CalculationRecord r9, CalculationRecord r10) Run(double cx, double cy, double fck, double N, double z, double hx, double hy, double mx, double my)
        {
            var c = new Wp1.Case("DR04", 4, 4, 0.6, cx, cy, 1.5, 16, 150, fck, N, 1.35);
            var m = Wp1.Build(c, z, hx, my, hy, mx);
            m.Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "audit" };
            var d = m.Design();
            return (d[RestrictedDomain.InterfaceShearCheckId]!.Details.First(q => q.LoadCaseId == "ULS1"), d["RC10-LOCAL-BEARING"]!.Details.First(q => q.LoadCaseId == "ULS1"));
        }
        md.AppendLine("## DR04-A. RC09 on rectangular joints, biaxial moments, both action levels\n");
        md.AppendLine("| # | c_x×c_y, f_ck, N | z | M_x,int / M_y,int | k | Oracle A_comp m² | Engine A_comp | Oracle U | Engine U | Engine status | Result |\n|---|---|---|---|---|---|---|---|---|---|---|");
        var rnd = new Random(20261218); var dims = new[] { (0.3, 0.6), (0.6, 0.3), (0.25, 0.8), (0.8, 0.4), (0.4, 0.5), (0.5, 0.5) };
        for (int i = 0; i < 120; i++)
        {
            var (cx, cy) = dims[i % dims.Length]; double fck = new[] { 25.0, 30.0, 40.0 }[rnd.Next(3)], N = Math.Round((0.1 + 0.8 * rnd.NextDouble()) * cx * cy * 0.85 * fck / 1.5 * 1000);
            double fx = (rnd.NextDouble() * 1.16 - 0.58), fy = (i % 4 == 0 ? 0 : rnd.NextDouble() * 1.16 - 0.58) * (i % 3 == 0 ? 0.3 : 1);
            double myi = N * fx * cx, mxi = N * fy * cy, hx = Math.Round(N * 0.12 * (rnd.NextDouble() - .5), 3), hy = Math.Round(N * 0.12 * (rnd.NextDouble() - .5), 3);
            double z = i % 2 == 0 ? 0.6 : 0.0, lever = z - 0.6;                        // M_int = M + r x F, r = (0,0,z-h)
            double my = myi - lever * hx, mx = mxi + lever * hy, H = Math.Sqrt(hx * hx + hy * hy);
            var o = Oracle(cx, cy, fck, N, H, mxi, myi); var r = Run(cx, cy, fck, N, z, hx, hy, mx, my).r9;
            double k = 6 * Math.Abs(fx) + 6 * Math.Abs(fy), u = r.Result.Utilization?.Value ?? double.NaN, ae = double.NaN; bool good;
            if (double.IsInfinity(o.U)) { outN++; good = r.Result.Status == CheckStatus.Blocked; }
            else
            {
                maxRes = Math.Max(maxRes, o.Res);
                ae = k <= 1 ? cx * cy : r.Trace.Any(t => t.Symbol == "A_comp") ? r.Value("A_comp") / 1e6 : double.NaN;
                double rel = Math.Abs(u - o.U) / o.U, ra = Math.Abs(ae - o.A) / o.A; good = rel <= 1e-6 && ra <= 1e-6;
                if (good) worst = Math.Max(worst, Math.Max(rel, ra));
                if (k <= 1) full++; else part++;
                if (o.Mean > 0.6 * 0.85 * fck / 1.5) capN++;
                var sw = Oracle(cx, cy, fck, N, H, myi, mxi); if (double.IsInfinity(sw.U) || Math.Abs(sw.U - u) / u > 1e-4) swapSeen++;
            }
            if (good) ok++; else bad++;
            md.AppendLine($"| {i} | {cx}×{cy}, {fck}, {N} | {z} | {mxi:0.0} / {myi:0.0} | {k:0.00} | {G(o.A)} | {G(ae)} | {G(o.U)} | {G(u)} | {r.Result.Status} | **{(good ? "PASS" : "FAIL")}** |");
        }
        string tot = $"RC09: {ok} agree, {bad} disagree of 120 (full {full}, partial {part}, outside {outN}; 0.6 f_cd cap governing {capN}); worst rel. diff of agreeing rows {worst:0.0E+0}; max oracle equilibrium residual {maxRes:0.0E+0}. Control: an axis-swapped oracle is told apart from the engine in {swapSeen} of {full + part} cases.";
        md.AppendLine("\n## DR04-B. RC10 and the joint stress state (no moment effect expected from the code)\n");
        md.AppendLine("| Case | N | M_y,int | e/c | A_comp/A_c0 | mean σ / f_cd | peak σ / f_cd | Engine RC10 status, U (N/(A_c0 f_cd)) | U on A_comp | U on A_eff = c_y·(c_x − 2e) | RC09 engine U | RC09 U, cap applied pointwise (interpretation) |\n|---|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var (id, N, hx, my, z) in new[] { ("row 8.8", 2100.0, 75.0, 270.0, 0.0), ("N2100 M0", 2100.0, 75.0, 0.0, 0.6), ("N2100 M140", 2100.0, 75.0, 140.0, 0.6), ("N2100 M300", 2100.0, 75.0, 300.0, 0.6), ("N2600 M390", 2600.0, 75.0, 390.0, 0.6), ("N600 M90", 600.0, 60.0, 90.0, 0.6) })
        {
            const double c = 0.4; double fcd = 17, mi = my + (z - 0.6) * hx, e = mi / N; var o = Oracle(c, c, 30, N, hx, 0, mi); var (r9, r10) = Run(c, c, 30, N, z, hx, 0, 0, my);
            md.AppendLine($"| {id} | {N} | {mi} | {e / c:0.000} | {o.A / (c * c):0.000} | {o.Mean / fcd:0.000} | {o.Peak / fcd:0.000} | {r10.Result.Status}, {G(r10.Result.Utilization?.Value ?? double.NaN)} | {G(N / (o.A * fcd * 1000))} | {G(N / (c * (c - 2 * e) * fcd * 1000))} | {r9.Result.Status}, {G(r9.Result.Utilization?.Value ?? double.NaN)} | {G(o.UPoint)} |");
        }
        md.Insert(0, "# DR-04 joint probe (engine ae04c7d; src identical to 86e450d)\n\n**Totals.** " + tot + "\n\n");
        File.WriteAllText(args[0], md.ToString()); Console.WriteLine(tot); Console.WriteLine(md.ToString()[md.ToString().IndexOf("## DR04-B")..]);
        return 0;
    }
}
