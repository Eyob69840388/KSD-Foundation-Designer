// DR-09, T3 to T5: RC09 without a split (NOT VERIFIED), RC09 with G_k, and RC10 with N_min and the 6.7 enhancement.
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
    static FootingDesignResult Des(double cx, double cy, double N, double hx, double hy, double mxi, double myi, double gamma, double? gk, string? src, double z, double L = 4, double B = 4, double t = .6)
    {
        double lever = z - t; var c = new Wp1.Case("DR05", L, B, t, cx, cy, 1.5, 16, 150, 30, N, gamma);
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
    // RC10 reference: worst of N and N_min; A_c1 similar to the effective rectangle, concentric with it, inside the plan and spreading by at most the depth; factor at most 3
    static double Bear(double cx, double cy, double N, double mx, double my, double gamma, double? gk, double L = 4, double B = 4, double t = .6)
    {
        double w = 0; foreach (var n in gk is double g ? new[] { N, Nmin(N, gamma, g) } : new[] { N })
        {
            if (n <= 0) { if (mx == 0 && my == 0) continue; return double.NaN; }
            double ex = Math.Abs(my) / n, ey = Math.Abs(mx) / n; if (ex >= cx / 2 || ey >= cy / 2) return double.NaN;
            double ac = 6 * ex / cx + 6 * ey / cy > 1 ? Joint(cx, cy, n, ex, ey).Area : cx * cy, b1 = cx - 2 * ex, d1 = cy - 2 * ey, k = Math.Max(1, new[] { 3, 1 + t / b1, 1 + t / d1, (L - 2 * ex) / b1, (B - 2 * ey) / d1 }.Min());
            w = Math.Max(w, n / (Math.Min(ac, b1 * d1) * 17000 * k));
        }
        return w;
    }
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var md = new StringBuilder("# DR-09 probe: RC09 and RC10 (T3 to T5)\n\n"); var rnd = new Random(20261225); var bad = new List<string>();
        var dims = new[] { (.4, .4), (.3, .6), (.6, .3), (.25, .8), (.5, .4) }; var feet = new[] { (4.0, 4.0, .6), (1.3, 1.1, .6), (3, 3, .3), (2, 1.2, .5) };
        int n9 = 0, ok9 = 0, n10 = 0, ok10 = 0, b10 = 0, f10 = 0, und0 = 0, und0Pass = 0, und0Nv = 0, undM = 0, undMPass = 0, govMin = 0, fb = 0; double w9 = 0, w10 = 0;
        for (int i = 0; i < 800; i++)
        {
            var (cx, cy) = dims[i % 5]; var (L, B, t) = feet[(i / 5) % 4]; double N = Math.Round((.1 + 1.6 * rnd.NextDouble()) * cx * cy * 17000), gamma = new[] { .9, 1, 1.35 }[rnd.Next(3)]; int kind = i % 8;
            double? gk = kind <= 2 ? null : kind == 7 ? N * (1 + 1.5 * rnd.NextDouble()) : N * (.2 + .7 * rnd.NextDouble()); string? src = kind == 2 ? "  " : "audit"; double? passed = kind == 2 ? N : gk; if (kind < 2) src = null;
            double s = (i / 8) % 5 == 0 ? 0 : (i / 8) % 5 == 1 ? .1 : (i / 8) % 5 == 4 ? .9 : .4, myi = N * cx * s * (rnd.NextDouble() - .5), mxi = (i / 40) % 2 == 0 ? 0 : N * cy * s * (rnd.NextDouble() - .5);
            double hx = Math.Round(N * .1 * (rnd.NextDouble() - .5), 3), hy = Math.Round(N * .1 * (rnd.NextDouble() - .5), 3), H = Math.Sqrt(hx * hx + hy * hy); bool mom = myi != 0 || mxi != 0;
            var d = Des(cx, cy, N, hx, hy, mxi, myi, gamma, passed, src, t, L, B, t); var r9 = Rec(d, RestrictedDomain.InterfaceShearCheckId); var r10 = Rec(d, "RC10-LOCAL-BEARING");
            double u9 = r9.Result.Utilization?.Value ?? double.NaN, u10 = r10.Result.Utilization?.Value ?? double.NaN; string id = $"#{i} {cx}×{cy} on {L}×{B}×{t}, N {N}, γ {gamma}, G_k {(gk is double q ? q.ToString("0.#") : kind == 2 ? "blank source" : "none")}, M {mxi:0.0}/{myi:0.0}";
            if (gk == null && !mom) { und0++; if (r9.Result.Status == CheckStatus.Pass) und0Pass++; if (r9.Result.Status == CheckStatus.NotVerified) und0Nv++; }
            else
            {
                n9++; double e9 = gk == null ? double.NaN : Expected(cx, cy, N, H, mxi, myi, gamma, gk); if (gk == null) { undM++; if (r9.Result.Status == CheckStatus.Pass) undMPass++; }
                bool g = double.IsNaN(e9) ? r9.Result.Status is CheckStatus.Blocked or CheckStatus.NotVerified : Math.Abs(u9 - e9) <= 1e-6 * e9; if (g) { ok9++; if (e9 > 0) w9 = Math.Max(w9, Math.Abs(u9 / e9 - 1)); } else bad.Add($"RC09 {id}: expected {G(e9)}, engine {r9.Result.Status} {G(u9)}");
            }
            n10++; double e10 = Bear(cx, cy, N, mxi, myi, gamma, gk, L, B, t); bool h = double.IsNaN(e10) ? r10.Result.Status == CheckStatus.Blocked : Math.Abs(u10 - e10) <= 1e-6 * e10 && r10.Result.Status != CheckStatus.Pass && (e10 > 1) == (r10.Result.Status == CheckStatus.Fail);
            if (h) { ok10++; if (!double.IsNaN(e10)) w10 = Math.Max(w10, Math.Abs(u10 / e10 - 1)); } else bad.Add($"RC10 {id}: expected {G(e10)}, engine {r10.Result.Status} {G(u10)} {(double.IsNaN(u10) ? r10.Result.Reason : "")}");
            if (double.IsNaN(e10)) b10++; else { if (e10 > 1) f10++; if (gk != null && e10 > Bear(cx, cy, N, mxi, myi, gamma, null, L, B, t) * (1 + 1e-9)) govMin++; }
        }
        md.AppendLine($"- RC09, split declared or moment present: {ok9}/{n9} agree, worst {w9:0.0E+0}. Undeclared with a moment: {undM}, PASS {undMPass}.\n- RC09, undeclared without a moment: {und0}, NOT VERIFIED {und0Nv}, PASS {und0Pass}.\n- RC10: {ok10}/{n10} agree, worst {w10:0.0E+0}; expected BLOCKED {b10}, FAIL {f10}; the N_min state governs in {govMin}.\n");
        var rr = Des(.4, .4, 2100, 75, 0, 0, 225, 1.35, null, null, .6, 3, 3, .6); var r88 = Rec(rr, "RC10-LOCAL-BEARING"); md.AppendLine($"Row 8.8: RC10 {r88.Result.Status} {G(r88.Result.Utilization?.Value ?? double.NaN)} (auditor {Bear(.4, .4, 2100, 0, 225, 1.35, null, 3, 3, .6):0.######}).\n");
        md.AppendLine("Trace of row 8.8:\n"); foreach (var e in r88.Trace) md.AppendLine($"- {e.Symbol} = {e.Value:0.#####} {e.Unit}: {e.Expression}");
        md.AppendLine("\nDisagreements: " + bad.Count + "\n"); foreach (var x in bad.OrderBy(x => x.StartsWith("RC09") ? 0 : 1).Take(14)) md.AppendLine("- " + x);
        File.WriteAllText(args[0], md.ToString().Replace("\r\n", "\n")); Console.Write(md); return 0;
    }
}
