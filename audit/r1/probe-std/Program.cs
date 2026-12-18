// Standards opinions (10-Standards-Opinions.md): A = S550 with and without Method B; B = punching perimeters cut by the footing edge
// (EN 1992-1-1 6.4.2(4): unsupported edges excluded from u); C = horizontal shear free body. Own arithmetic; the engine is only compared.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Pipeline;

static class P
{
    static double KT(double r) => r <= .5 ? .45 : r <= 1 ? .45 + (r - .5) * .3 : r <= 2 ? .6 + (r - 1) * .1 : r <= 3 ? .7 + (r - 2) * .1 : .8;
    sealed record Sec(double d, double vb, double q, double vx, double vy, double dx, double dy);
    static Sec Section(Wp1.Case c)
    {
        double dX = c.H * 1000 - 60 - c.Phi / 2.0, dY = dX - c.Phi, d = (dX + dY) / 2, bar = Math.PI * c.Phi * c.Phi / 4;
        double asX = (Math.Floor((c.B * 1000 - 120 - c.Phi) / c.S + 1e-9) + 1) * bar / c.B, asY = (Math.Floor((c.L * 1000 - 120 - c.Phi) / c.S + 1e-9) + 1) * bar / c.L;
        double V(double dd, double rho) { double k = Math.Min(1 + Math.Sqrt(200 / dd), 2); return Math.Max(.12 * k * Math.Pow(100 * Math.Min(rho, .02) * c.Fck, 1 / 3.0), .035 * Math.Pow(k, 1.5) * Math.Sqrt(c.Fck)); }
        double rx = asX / 1000 / dX, ry = asY / 1000 / dY, F = c.L * c.B, wo = c.Gamma * 18 * (c.Df - c.H);
        return new Sec(d / 1000, V(d, Math.Sqrt(rx * ry)), (c.N + wo * (F - c.Cx * c.Cy)) / F - wo, V(dX, rx), V(dY, ry), dX / 1000, dY / 1000);   // q: net upward pressure outside the column
    }
    // Perimeter at distance a, clipped to the footing: length, area OUTSIDE it (shear = q x this area, vertical equilibrium), first moments |x|, |y| along the retained perimeter.
    static (double u, double A, double Wx, double Wy) Perim(Wp1.Case c, double a, int n = 400)
    {
        double X = c.L / 2, Y = c.B / 2, hx = c.Cx / 2, hy = c.Cy / 2, u = 0, A = 0, wx = 0, wy = 0;                    // one quadrant, x4
        if (hy + a <= Y) { u += hx; wx += hx * hx / 2; wy += hx * (hy + a); }                                          // straight part parallel to x
        if (hx + a <= X) { u += hy; wy += hy * hy / 2; wx += hy * (hx + a); }
        double dt = Math.PI / 2 / n;
        for (int i = 0; i < n; i++) { double t = (i + .5) * dt, x = hx + a * Math.Cos(t), y = hy + a * Math.Sin(t); if (x <= X && y <= Y) { u += a * dt; wx += x * a * dt; wy += y * a * dt; } }
        double xm = Math.Min(X, hx + a), dx = xm / n;
        for (int i = 0; i < n; i++) { double x = (i + .5) * dx, y = x <= hx ? hy + a : hy + Math.Sqrt(Math.Max(0, a * a - (x - hx) * (x - hx))); A += (Y - Math.Min(y, Y)) * dx; }
        A += (X - xm) * Y;
        return (4 * u, 4 * A, 4 * wx, 4 * wy);
    }
    // Share of a moment that still crosses the perimeter when the linear soil pressure inside it is deducted: I(outside)/I(footing).
    static (double sx, double sy) Share(Wp1.Case c, double a, int n = 400)
    {
        double X = c.L / 2, Y = c.B / 2, hx = c.Cx / 2, hy = c.Cy / 2, xm = Math.Min(X, hx + a), dx = xm / n, ixx = 0, iyy = 0;   // inside, one quadrant
        for (int i = 0; i < n; i++) { double x = (i + .5) * dx, y = Math.Min(Y, x <= hx ? hy + a : hy + Math.Sqrt(Math.Max(0, a * a - (x - hx) * (x - hx)))); ixx += x * x * y * dx; iyy += y * y * y / 3 * dx; }
        return (Math.Max(0, 1 - ixx / (X * X * X * Y / 3)), Math.Max(0, 1 - iyy / (Y * Y * Y * X / 3)));
    }
    static (double U, double a) Search(Wp1.Case c, double mx, double my, bool cut, int n = 1500, bool relief = false)
    {
        var s = Section(c); double clear = Math.Min((c.L - c.Cx) / 2, (c.B - c.Cy) / 2), lo = cut ? clear : 0, hi = cut ? 2 * s.d : Math.Min(2 * s.d, clear), bu = 0, ba = 0;
        if (hi <= lo) return (0, 0);
        for (int i = 1; i <= n; i++)
        {
            double a = lo + (hi - lo) * i / n; var p = Perim(c, a); double v = s.q * p.A; if (p.u < 1e-9 || v <= 0) continue;
            var sh = relief ? Share(c, a) : (1.0, 1.0);
            double beta = 1 + p.u / v * (KT(c.Cx / c.Cy) * Math.Abs(my) * sh.Item1 / p.Wx + KT(c.Cy / c.Cx) * Math.Abs(mx) * sh.Item2 / p.Wy), U = beta * v / (p.u * s.d * 1000) / (s.vb * 2 * s.d / a);
            if (U > bu) { bu = U; ba = a; }
        }
        return (bu, ba);
    }
    static double OneWay(Wp1.Case c)   // at d from the face, bars counted (most favourable for one-way shear)
    { var s = Section(c); return Math.Max(s.q * Math.Max(0, (c.L - c.Cx) / 2 - s.dx) / (s.dx * 1000 * s.vx), s.q * Math.Max(0, (c.B - c.Cy) / 2 - s.dy) / (s.dy * 1000 * s.vy)); }

    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var md = new StringBuilder("# Standards opinions: numerical evidence (engine e54f422)\n\n");
        // ---------- A
        const double L = 3, h = .5, cc = .6, N = 2100, phi = 16, fck = 30; double As = (Math.Floor((3000 - 120 - 16) / 100 + 1e-9) + 1) * Math.PI * 64, fyd = 500 / 1.15, fcd = 17, fbd = 2.25 * .85 * 2.0 / 1.5;
        double wo = 1.35 * 18 * 1.0, q = (N + wo * (L * L - cc * cc)) / (L * L) - wo, proj = (L - cc) / 2;
        double Lb(double s) => Math.Max(phi / 4 * s / fbd, Math.Max(10 * phi, 100));
        double Fs(double x, double eb, double zi, double d) => q * L * x * (proj - x / 2 + eb * cc) / (zi * d);
        md.AppendLine("## A. F01-S550 (3 × 3 × 0.5 m, column 0.6 m, Ø16@100, C30/37, N 2100 kN)\n\n| Direction | d mm | V_Ed kN | U Method A | RC12 σ at x = h/2, MPa | l_bd / available mm | σ_A, σ_face MPa | B1 need / have mm | B2 need / have mm | U Method B | Engine U |\n|---|---|---|---|---|---|---|---|---|---|---|");
        var m = Wp1.Build(new Wp1.Case("S550", L, L, h, cc, cc, 1.5, 16, 100, fck, N, 1.35)); m.Detailing!.CharacteristicTensileStrength5MPa = 2.0;
        var eng = m.Design()[OneWayShear.CheckId]!.Details.Where(r => r.LoadCaseId == "ULS1").ToArray();
        foreach (var (nm, d) in new[] { ("X+", .432), ("Y+", .416) })
        {
            double V = q * L * (proj - d), k = Math.Min(1 + Math.Sqrt(.2 / d), 2), vmin = .035 * Math.Pow(k, 1.5) * Math.Sqrt(fck), rho = As / (3e6 * d), v = Math.Max(vmin, .12 * k * Math.Pow(100 * rho * fck, 1 / 3.0)), have = (proj - d) * 1000 - 60;
            double ae = 200 / (22 * Math.Pow(3.8, .3)), xi = -ae * rho + Math.Sqrt(ae * ae * rho * rho + 2 * ae * rho);
            double Sig(double a) { double M = q * L * a * a / 2, lx = d - Math.Sqrt(d * d - 2 * M / (fcd * 1000 * L)); return M / Math.Min(d - lx / 2, d * (1 - xi / 3)) * 1000 / As; }
            double sA = Sig(proj - d), sF = Sig(proj), s12 = Fs(h / 2, .15, .9, d) * 1000 / As; bool mA = have >= Lb(fyd) + d * 1000, mB = have >= Lb(sA) + d * 1000 && have >= Lb(sF) && s12 <= fyd && Lb(s12) <= h * 500 - 60;
            md.AppendLine($"| {nm} | {d * 1000} | {V:0.0} | {V / ((mA ? v : vmin) * d * 3000):0.000000} | {s12:0.0} | {Lb(s12):0} / {h * 500 - 60:0} | {sA:0.0}, {sF:0.0} | {Lb(sA) + d * 1000:0} / {have:0} | {Lb(sF):0} / {have:0} | {V / ((mA || mB ? v : vmin) * d * 3000):0.000000} | {eng.First(r => r.Location.StartsWith(nm)).Result.Utilization!.Value.Value:0.000000} |");
        }
        md.AppendLine("\nAnchorage for straight bars at every x from h/2 to the column face (Y direction), and sensitivity to e and z_i (worst l_bd(σ)/(x − 60)):\n\n| e/b | z_i/d | Worst U over x | at x m | U at x = h/2 |\n|---|---|---|---|---|");
        foreach (var (eb, zi) in new[] { (.15, .9), (.25, .9), (.5, .9), (.15, .8), (.5, .7) })
        { double w = 0, wx = 0; for (int i = 0; i <= 2000; i++) { double x = h / 2 + (proj - h / 2) * i / 2000, U = Lb(Fs(x, eb, zi, .416) * 1000 / As) / (x * 1000 - 60); if (U > w) { w = U; wx = x; } } md.AppendLine($"| {eb} | {zi} | {w:0.000} | {wx:0.000} | {Lb(Fs(h / 2, eb, zi, .416) * 1000 / As) / (h * 500 - 60):0.000} |"); }
        { double n = q * L * (proj + .15 * cc); md.AppendLine($"\nCompression zone for N_Ed at e = 0.15b: depth 0.3b = {.3 * cc * 1000:0} mm; force {n:0} kN; mean stress {n / (.3 * cc * cc) / 1000:0.0} MPa against f_cd 17 MPa."); }

        // ---------- B
        var sets = new[] { (0.0, 0.0), (0.0, 1.0), (1.0, 0.0), (.7, .7), (.3, -1.0) }; var cs = Wp1.Cases().ToArray();
        var res = cs.SelectMany(c => sets.Select((s, j) => (c, j, s))).AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(x => { double mm = x.j == 0 ? 0 : x.c.N * Math.Min(x.c.L, x.c.B) / 30; return (x.c, x.j, Item3x: x.s, i: Search(x.c, x.s.Item1 * mm, x.s.Item2 * mm, false), t: Search(x.c, x.s.Item1 * mm, x.s.Item2 * mm, true)); }).ToArray();
        var blk = res.Where(x => x.t.U > 0).ToArray(); var b0 = blk.Where(x => x.j == 0).ToArray(); var b1 = blk.Where(x => x.j > 0).ToArray();
        // cross-check of the numerical perimeter against the closed form for uncut perimeters
        double chk = cs.Where(c => !double.IsNaN(Wp1.Oracle(c).U)).Max(c => Math.Abs(Search(c, 0, 0, false).U / Wp1.Oracle(c).U - 1));
        md.AppendLine($"\n## B. Perimeters cut by the footing edge\n\nCross-check on the cases that are not blocked: numerical search against the WP1 oracle, largest relative difference {chk:0.0E+0}.\n");
        md.AppendLine($"**40-case sweep, concentric.** {b0.Length} cases have perimeters within 2d that cross an edge. Cut perimeter governs (higher U than the inside ones) in {b0.Count(x => x.t.U > x.i.U)}. Largest U inside {b0.Max(x => x.i.U):0.0000}, largest U cut {b0.Max(x => x.t.U):0.0000}, largest ratio cut/inside {b0.Max(x => x.t.U / x.i.U):0.000}.\n\n**Same cases with the four moment sets.** {b1.Length} cases; cut governs in {b1.Count(x => x.t.U > x.i.U)}; largest ratio {b1.Max(x => x.t.U / x.i.U):0.000}; largest U inside {b1.Max(x => x.i.U):0.0000}, cut {b1.Max(x => x.t.U):0.0000}.\n");
        { var rel = b1.Select(x => { double mm = x.c.N * Math.Min(x.c.L, x.c.B) / 30; var s = x.Item3x; return (i: Search(x.c, s.Item1 * mm, s.Item2 * mm, false, 1500, true), t: Search(x.c, s.Item1 * mm, s.Item2 * mm, true, 1500, true)); }).ToArray();
          md.AppendLine($"The large ratios come from keeping the full moment while the retained perimeter shrinks to the corners. With the moment reduced by the linear soil pressure inside the perimeter (equilibrium; EN 1992-1-1 6.4.4(2) does not give this reduction): cut governs in {rel.Count(x => x.t.U > x.i.U)} of {rel.Length}; largest ratio {rel.Max(x => x.t.U / x.i.U):0.000}; largest U inside {rel.Max(x => x.i.U):0.0000}, cut {rel.Max(x => x.t.U):0.0000}. Full moment, cut U > 1 in {b1.Count(x => x.t.U > 1)} cases.\n\nColumn face nearer than d to an edge (6.4.2(5)): {string.Join(", ", b0.Where(x => Math.Min((x.c.L - x.c.Cx) / 2, (x.c.B - x.c.Cy) / 2) < Section(x.c).d).Select(x => x.c.Id))}.\n"); }
        md.AppendLine("| Case | L × B × h | Column | Clearance / 2d | U inside, a | U cut, a | One-way U at d |\n|---|---|---|---|---|---|---|");
        foreach (var x in b0) md.AppendLine($"| {x.c.Id} | {x.c.L:0.###} × {x.c.B:0.###} × {x.c.H} | {x.c.Cx} × {x.c.Cy} | {Math.Min((x.c.L - x.c.Cx) / 2, (x.c.B - x.c.Cy) / 2) / (2 * Section(x.c).d):0.00} | {x.i.U:0.0000}, {x.i.a:0.000} | {x.t.U:0.0000}, {x.t.a:0.000} | {OneWay(x.c):0.0000} |");
        var rnd = new Random(20261220); var nar = new List<Wp1.Case>();
        for (int i = 0; i < 600; i++)
        {
            double cx = .3 + .1 * rnd.Next(4), cy = .3 + .1 * rnd.Next(4), hh = new[] { .45, .5, .6, .7, .8 }[rnd.Next(5)], d = hh - .076, clr = d * (.1 + 1.8 * rnd.NextDouble()), B = cy + 2 * clr, LL = B * (1 + 2.5 * rnd.NextDouble()); if (LL < cx + 2 * clr) LL = cx + 2 * clr;
            nar.Add(new Wp1.Case("N" + i, Math.Round(LL, 3), Math.Round(B, 3), hh, cx, cy, hh + .9, 16, 125, 30, Math.Round(400 * LL * B), 1.35));
        }
        var nr = nar.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(c => (c, i: Search(c, 0, 0, false, 600), t: Search(c, 0, 0, true, 600), o: OneWay(c))).Where(x => x.t.U > 0).ToArray(); var g = nr.Where(x => x.t.U > x.i.U).ToArray();
        md.AppendLine($"\n**Stress sweep beyond the 40 cases** (600 footings, short-side clearance 0.1d to 1.9d, L/B up to 3.5, concentric, 400 kPa): cut perimeter governs in {g.Length} of {nr.Length}. Inside-only would give PASS while a cut perimeter gives FAIL in {g.Count(x => x.i.U <= 1 && x.t.U > 1)}. In the {g.Length} cut-governed cases one-way shear at d has an equal or higher U in {g.Count(x => x.o >= x.t.U)}; cut FAIL with one-way PASS in {g.Count(x => x.t.U > 1 && x.o <= 1)}. Where one-way U is lower than cut U, the largest cut U is {g.Where(x => x.o < x.t.U).Select(x => x.t.U).DefaultIfEmpty(0).Max():0.000}.");
        if (g.Length > 0) { md.AppendLine("\n| L × B × h | Column | U inside | U cut | One-way U at d |\n|---|---|---|---|---|"); foreach (var x in g.OrderByDescending(x => x.t.U / x.i.U).Take(5).Concat(g.OrderByDescending(x => x.t.U / Math.Max(x.o, 1e-6)).Take(5))) md.AppendLine($"| {x.c.L} × {x.c.B} × {x.c.H} | {x.c.Cx} × {x.c.Cy} | {x.i.U:0.0000} | {x.t.U:0.0000} | {x.o:0.0000} |"); }

        // ---------- C
        var r88 = new Wp1.Case("R88", 3, 3, .6, .4, .4, 1.5, 16, 150, 30, 2100, 1.35); md.AppendLine("\n## C. Horizontal shear\n\n| N, H, M_int | M_int only | M_int + H·t/2 | Larger of the two magnitudes |\n|---|---|---|---|");
        foreach (var (n, H, M) in new[] { (2100.0, 75.0, 225.0), (2100, 75, -45), (2500, 150, -90), (2550, 150, -90), (2100, 75, 0) })
        { double U(double x) => Search(r88 with { N = n }, 0, x, false, 6000).U; double b = M + .3 * H; md.AppendLine($"| {n}, {H}, {M} | {U(M):0.0000} | {U(b):0.0000} | {U(Math.Max(Math.Abs(M), Math.Abs(b))):0.0000} |"); }
        { var s = Search(r88, 0, 225, false, 6000); var p = Perim(r88, s.a, 4000); double Ain = 9 - p.A, side = Math.Sqrt(Ain), Ic = Math.Pow(side, 4) / 12, If = 81 / 12.0;
          md.AppendLine($"\nFree body inside the governing perimeter (row 8.8, a = {s.a:0.000} m, area {Ain:0.00} m² of 9): M_int 225; H·t/2 = {75 * .3:0.0}; base friction on that area × t/2 = +{75 * Ain / 9 * .3:0.0}; pressure gradient on that area = −{270 * Ic / If:0.0} kN·m (area taken as a square of equal size; friction taken as uniform). Net about mid-depth {225 + 22.5 + 75 * Ain / 9 * .3 - 270 * Ic / If:0.0} kN·m."); }
        File.WriteAllText(args[0], md.ToString().Replace("\r\n", "\n")); return 0;
    }
}
