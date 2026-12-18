// Frozen references for the announced corrections R1-N1 (RC09, undeclared split), R1-N2 (RC10 with joint moment) and R1-N4 (punching near edges),
// written before any of these commits existed. Also checks whether opinion B of 10-Standards-Opinions.md holds for the EN 1992-1-1 Figure 6.15 shapes.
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
    sealed record Sec(double d, double vb, double q, double one);
    static Sec Section(Wp1.Case c)
    {
        double dX = c.H * 1000 - 60 - c.Phi / 2.0, dY = dX - c.Phi, d = (dX + dY) / 2, bar = Math.PI * c.Phi * c.Phi / 4;
        double rx = (Math.Floor((c.B * 1000 - 120 - c.Phi) / c.S + 1e-9) + 1) * bar / c.B / 1000 / dX, ry = (Math.Floor((c.L * 1000 - 120 - c.Phi) / c.S + 1e-9) + 1) * bar / c.L / 1000 / dY;
        double V(double dd, double rho) { double k = Math.Min(1 + Math.Sqrt(200 / dd), 2); return Math.Max(.12 * k * Math.Pow(100 * Math.Min(rho, .02) * c.Fck, 1 / 3.0), .035 * Math.Pow(k, 1.5) * Math.Sqrt(c.Fck)); }
        double F = c.L * c.B, wo = c.Gamma * 18 * (c.Df - c.H), q = (c.N + wo * (F - c.Cx * c.Cy)) / F - wo;
        double one = Math.Max(q * Math.Max(0, (c.L - c.Cx) / 2 - dX / 1000) / (dX * V(dX, 0)), q * Math.Max(0, (c.B - c.Cy) / 2 - dY / 1000) / (dY * V(dY, 0)));   // no bars counted (Method A floor)
        return new Sec(d / 1000, V(d, Math.Sqrt(rx * ry)), q, one);
    }
    // s = bit set of sides at which the perimeter runs straight to the edge (Figure 6.15): 1 x+, 2 x-, 4 y+, 8 y-. 0 = closed perimeter inside.
    static (double u, double Aout) Shape(Wp1.Case c, int s, double a)
    {
        bool xp = (s & 1) != 0, xm = (s & 2) != 0, yp = (s & 4) != 0, ym = (s & 8) != 0; double ex = (c.L - c.Cx) / 2, ey = (c.B - c.Cy) / 2;
        double lx = c.Cx + (xp ? ex : 0) + (xm ? ex : 0), ly = c.Cy + (yp ? ey : 0) + (ym ? ey : 0);      // straight part of the y-faces / x-faces
        int cor = (!xp && !yp ? 1 : 0) + (!xp && !ym ? 1 : 0) + (!xm && !yp ? 1 : 0) + (!xm && !ym ? 1 : 0);
        double u = (yp ? 0 : lx) + (ym ? 0 : lx) + (xp ? 0 : ly) + (xm ? 0 : ly) + cor * Math.PI * a / 2;
        double Ain = lx * ly + a * ((yp ? 0 : lx) + (ym ? 0 : lx) + (xp ? 0 : ly) + (xm ? 0 : ly)) + cor * Math.PI * a * a / 4;
        return (u, c.L * c.B - Ain);
    }
    static string Nm(int s) => s switch { 0 => "inside", 1 or 2 or 4 or 8 => "one edge", 3 or 12 => "two opposite edges", 5 or 6 or 9 or 10 => "corner", _ => "three edges" };
    static (double U, double a, int s) Fig(Wp1.Case c, Func<int, bool> use, int n = 3000)
    {
        var t = Section(c); double ex = (c.L - c.Cx) / 2, ey = (c.B - c.Cy) / 2, bu = 0, ba = 0; int bs = 0;
        for (int s = 0; s < 15; s++)
        {
            if (!use(s)) continue; double lim = 2 * t.d; if ((s & 3) != 3) lim = Math.Min(lim, ex); if ((s & 12) != 12) lim = Math.Min(lim, ey);   // the sides that are kept must lie inside the footing
            for (int i = 1; i <= n; i++) { double a = lim * i / n; var (u, A) = Shape(c, s, a); double U = t.q * Math.Max(0, A) / (u * t.d * 1000) / (t.vb * 2 * t.d / a); if (U > bu + 1e-12) { bu = U; ba = a; bs = s; } }
        }
        return (bu, ba, bs);
    }
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var md = new StringBuilder("# Frozen references for R1-N1, N2 and N4 (engine e54f422, before any R1-N commit)\n\n");
        string R(CalculationRecord r) => $"{r.Result.Status} {G(r.Result.Utilization?.Value ?? double.NaN)}"; string E(double e) => double.IsNaN(e) ? "BLOCKED" : G(e);
        // ---- N1
        md.AppendLine("## N1. RC09, zero interface moment, split not declared (column 0.4 m, C30/37, γ_G 1.35)\n\nReference: the minimum normal force under the declared split. A permanent load larger than N/γ_G means the variable load is uplift.\n\n| N | H | Engine today, not declared | Oracle G_k = 0.2 N/γ_G | Oracle G_k = N | Oracle G_k = 2N | Oracle G_k = 3N | Engine G_k = 3N |\n|---|---|---|---|---|---|---|---|");
        int p = 0, contra = 0, tot = 0, agree = 0, decl = 0;
        foreach (var n in new[] { 200.0, 600, 1000, 1600 }) foreach (var h in new[] { 20.0, 40, 60 })
        {
            var un = Rc09(.4, .4, n, h, 0, 0, 0, 1.35, null, null, .6); var gs = new[] { .2 * n / 1.35, n, 2 * n, 3 * n }; var o = gs.Select(g => Expected(.4, .4, n, h, 0, 0, 1.35, g)).ToArray(); var en = gs.Select(g => Rc09(.4, .4, n, h, 0, 0, 0, 1.35, g, "audit", .6)).ToArray();
            for (int i = 0; i < 4; i++) { decl++; if (double.IsNaN(o[i]) ? en[i].Result.Status == CheckStatus.Blocked : Math.Abs((en[i].Result.Utilization?.Value ?? 0) - o[i]) <= 1e-6 * o[i]) agree++; }
            tot++; if (un.Result.Status == CheckStatus.Pass) { p++; if (o.Any(x => double.IsNaN(x) || x > 1)) contra++; }
            md.AppendLine($"| {n} | {h} | {R(un)} | {E(o[0])} | {E(o[1])} | {E(o[2])} | {E(o[3])} | {R(en[3])} |");
        }
        string t1 = $"N1: {p} of {tot} zero-moment actions PASS today with the split not declared; {contra} of them are BLOCKED or FAIL for at least one declared split. Declared splits: engine agrees with the oracle in {agree}/{decl}.";
        // ---- N2
        md.AppendLine("\n## N2. RC10 with joint moments: reference utilizations on two bases (f_cd 17 MPa, no enhancement)\n\nA_comp: compressed area of the no-tension linear joint. A_eff: (c_x − 2e_x)(c_y − 2e_y). Peak: edge stress / f_cd.\n\n| c_x × c_y | N | M_x / M_y (interface) | Joint | U, M ignored | U on A_comp | U on A_eff | Peak / f_cd | Engine RC10 today |\n|---|---|---|---|---|---|---|---|---|");
        int same = 0, rows = 0;
        foreach (var (cx, cy, N, mx, my) in new[] { (.4, .4, 2100.0, 0.0, 0.0), (.4, .4, 2100, 0, 60), (.4, .4, 2100, 0, 140), (.4, .4, 2100, 0, 225), (.4, .4, 2100, 0, 300), (.4, .4, 2600, 0, 390), (.4, .4, 600, 0, 54), (.4, .4, 2100, 60, 60), (.4, .4, 2100, 150, 150), (.3, .6, 2000, 150, 0), (.3, .6, 2000, 0, 150), (.6, .3, 2000, 0, 150), (.6, .3, 2000, 100, 100) })
        {
            double ex = my / N, ey = mx / N, full = cx * cy; bool open = 6 * ex / cx + 6 * ey / cy > 1; var j = Joint(cx, cy, N, ex, ey); double A = open ? j.Area : full; double U(double ar) => N / (ar * 17000);
            var m = Wp1.Build(new Wp1.Case("N2", 4, 4, .6, cx, cy, 1.5, 16, 150, 30, N, 1.35), .6, 0, my, 0, mx); m.Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "audit" };
            var e = m.Design()["RC10-LOCAL-BEARING"]!.Details.First(q => q.LoadCaseId == "ULS1"); rows++; if (Math.Abs((e.Result.Utilization?.Value ?? 0) - U(full)) < 1e-9) same++;
            md.AppendLine($"| {cx} × {cy} | {N} | {mx} / {my} | {(open ? "partly open" : "closed")} | {U(full):0.0000} | {U(A):0.0000} | {U((cx - 2 * ex) * (cy - 2 * ey)):0.0000} | {j.Peak / 17000:0.0000} | {R(e)} |");
        }
        string t2 = $"N2: today's engine returns the M-ignored value in {same}/{rows} rows.";
        // ---- N4
        var cs = Wp1.Cases().ToArray(); var rnd = new Random(20261220); var nar = new List<Wp1.Case>();
        for (int i = 0; i < 600; i++)
        {
            double cx = .3 + .1 * rnd.Next(4), cy = .3 + .1 * rnd.Next(4), hh = new[] { .45, .5, .6, .7, .8 }[rnd.Next(5)], d = hh - .076, clr = d * (.1 + 1.8 * rnd.NextDouble()), B = cy + 2 * clr, LL = B * (1 + 2.5 * rnd.NextDouble()); if (LL < cx + 2 * clr) LL = cx + 2 * clr;
            nar.Add(new Wp1.Case("N" + i, Math.Round(LL, 3), Math.Round(B, 3), hh, cx, cy, hh + .9, 16, 125, 30, Math.Round(400 * LL * B), 1.35));
        }
        md.AppendLine("\n## N4. Figure 6.15 perimeters, concentric load, β = 1\n\nThe earlier probe (`probe-std`) clipped the rounded perimeter at the edge. Figure 6.15 instead runs straight and square to the edge. This is shorter, so it is checked separately. A side that is kept must lie inside the footing. Two opposite edges or three edges leave straight cuts across the full width, which is one-way shear rather than punching.\n");
        double chk = cs.Where(c => !double.IsNaN(Wp1.Oracle(c).U)).Max(c => Math.Abs(Fig(c, s => s == 0, 20000).U / Wp1.Oracle(c).U - 1));
        bool Loc(int s) => s is 0 or 1 or 2 or 4 or 8 or 5 or 6 or 9 or 10;
        string Sum(string nm, Wp1.Case[] q)
        {
            var r = q.Select(c => (c, i: Fig(c, s => s == 0), l: Fig(c, Loc), w: Fig(c, s => s != 0 && !Loc(s)), o: Section(c).one)).ToArray(); var g = r.Where(x => x.l.U > x.i.U * (1 + 1e-9)).ToArray();
            md.AppendLine($"| {nm} | {r.Length} | {g.Length} ({g.Count(x => Nm(x.l.s) == "one edge")} / {g.Count(x => Nm(x.l.s) == "corner")}) | {r.Max(x => x.l.U / x.i.U):0.000} | {r.Max(x => x.i.U):0.0000} / {r.Max(x => x.l.U):0.0000} | {g.Count(x => x.i.U <= 1 && x.l.U > 1)} | {g.Count(x => x.i.U <= 1 && x.l.U > 1 && x.o <= 1)} |");
            return $"{nm}: edge or corner perimeter governs {g.Length}/{r.Length}, verdict changes {g.Count(x => x.i.U <= 1 && x.l.U > 1)}";
        }
        md.AppendLine($"Closed perimeters against the WP1 oracle: largest relative difference {chk:0.0E+0}.\n\n| Set | Cases | Edge or corner perimeter governs (one edge / corner) | Largest ratio to inside | Largest U inside / any | Inside PASS, edge or corner FAIL | of these, one-way shear at d also passes |\n|---|---|---|---|---|---|---|");
        double Clr(Wp1.Case c) => Math.Min((c.L - c.Cx) / 2, (c.B - c.Cy) / 2); var blk = cs.Where(c => Clr(c) < 2 * Section(c).d).ToArray(); var fre = cs.Where(c => Clr(c) >= 2 * Section(c).d).ToArray();
        string t3 = "N4: " + Sum("40-case sweep, clearance < 2d", blk) + "; " + Sum("40-case sweep, clearance ≥ 2d", fre) + "; " + Sum("600 narrow footings", nar.ToArray()) + ".";
        md.AppendLine("\n| Case | Clearance / 2d | Inside U, a | Edge or corner U, a, type | One-way U at d (no bars) |\n|---|---|---|---|---|");
        foreach (var c in blk) { var i = Fig(c, s => s == 0); var l = Fig(c, s => s != 0 && Loc(s)); md.AppendLine($"| {c.Id} | {Clr(c) / 2 / Section(c).d:0.00} | {i.U:0.0000}, {i.a:0.000} | {l.U:0.0000}, {l.a:0.000}, {Nm(l.s)} | {Section(c).one:0.0000} |"); }
        md.Insert(md.ToString().IndexOf("## N1"), $"**Totals.** {t1}\n\n{t2}\n\n{t3}\n\n"); File.WriteAllText(args[0], md.ToString().Replace("\r\n", "\n")); Console.WriteLine(t1 + "\n" + t2 + "\n" + t3); return 0;
    }
}
