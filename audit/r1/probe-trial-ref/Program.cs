// Frozen references for trial items T4 to T8, written from the decisions file only, before the engine commits existed.
// Plain arithmetic, no reference to any engine project. Units: kN, m, MPa.
using System.Globalization;
using System.Text;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const double Fcd = 17; // C30/37, alpha_cc 0.85, gamma_c 1.5
var o = new StringBuilder("# Frozen references for trial items T4 to T8\n\nWritten from the decisions file only. No engine code is used.\n\n");
void W(string s) => o.AppendLine(s);

// T4: least force acting with the moment
static double NMin(double n, double g, double gk) => Math.Min(1, g) * gk + Math.Min(0, n - g * gk);
W("## T4. N_min\n\n| N | γ_G | G_k | N_var | N_min |\n|---|---|---|---|---|");
foreach (var (n, g, gk) in new[] { (600.0, 1.35, 1200.0), (600, 1.35, 600), (1000, 1, 1000), (900, .9, 1000), (2100, 1.35, 1000), (600, 1.35, 200) }) W($"| {n} | {g} | {gk} | {n - g * gk:0.0} | {NMin(n, g, gk):0.0} |");

// T5: compressed area by bisection-free Newton on a fixed grid (two axes) or closed form (one axis)
static double Comp(double cx, double cy, double ex, double ey)
{
    if (6 * ex / cx + 6 * ey / cy <= 1) return cx * cy;
    if (ey == 0) return 3 * (cx / 2 - ex) * cy;
    if (ex == 0) return 3 * (cy / 2 - ey) * cx;
    const int m = 1500; double a = 1, b = 12 * ex / cx / cx, c = 12 * ey / cy / cy, area = 0; // force normalised so that N/(cx cy) = 1
    for (int it = 0; it < 80; it++)
    {
        var s = new double[6];
        for (int i = 0; i < m; i++) { double x = (-.5 + (i + .5) / m) * cx; for (int j = 0; j < m; j++) { double y = (-.5 + (j + .5) / m) * cy; if (a + b * x + c * y > 0) { s[0]++; s[1] += x; s[2] += y; s[3] += x * x; s[4] += x * y; s[5] += y * y; } } }
        double w = cx * cy / m / m, N = cx * cy; for (int i = 0; i < 6; i++) s[i] *= w; area = s[0];
        double[] r = { N, N * ex, N * ey }; double D(double[] p, double[] q, double[] t) => p[0] * (q[1] * t[2] - q[2] * t[1]) - q[0] * (p[1] * t[2] - p[2] * t[1]) + t[0] * (p[1] * q[2] - p[2] * q[1]);
        double[] c0 = { s[0], s[1], s[2] }, c1 = { s[1], s[3], s[4] }, c2 = { s[2], s[4], s[5] }; double d = D(c0, c1, c2), na = D(r, c1, c2) / d, nb = D(c0, r, c2) / d, nc = D(c0, c1, r) / d;
        double step = Math.Abs(na - a) + Math.Abs(nb - b) * cx + Math.Abs(nc - c) * cy; a = (a + na) / 2; b = (b + nb) / 2; c = (c + nc) / 2; if (step < 1e-7) break;
    }
    return area;
}
W("\n## T5. RC10\n\nA_c0 = min(A_comp, A_eff). A_c1 is similar to the effective rectangle and concentric with it: scale k = min(3, 1 + h/b₁, 1 + h/d₁, plan limits), so F_Rdu = k·A_c0·f_cd.\n\n| Column | N | M_x / M_y at the joint | Footing | A_comp | A_eff | k | U without enhancement | U |\n|---|---|---|---|---|---|---|---|---|");
foreach (var (cx, cy, n, mx, my, L, B, h) in new[] { (.4, .4, 2100.0, 0.0, 225.0, 3.0, 3.0, .6), (.4, .4, 2100, 0, 0, 3, 3, .6), (.4, .4, 2100, 0, 60, 3, 3, .6), (.4, .4, 2100, 60, 60, 3, 3, .6), (.4, .4, 2100, 150, 150, 3, 3, .6), (.3, .6, 2000, 150, 0, 3, 3, .6), (.4, .4, 2100, 0, 225, 3, 3, .3), (.4, .4, 2100, 0, 60, .9, .7, .6), (.4, .4, 1000, 0, 225, 3, 3, .6) })
{
    double ex = my / n, ey = mx / n; if (ex >= cx / 2 || ey >= cy / 2) { W($"| {cx} × {cy} | {n} | {mx} / {my} | {L} × {B} × {h} | - | - | - | - | outside the column: no resistance |"); continue; }
    double b1 = cx - 2 * ex, d1 = cy - 2 * ey, eff = b1 * d1, comp = Comp(cx, cy, ex, ey), a0 = Math.Min(eff, comp), k = Math.Max(1, new[] { 3, 1 + h / b1, 1 + h / d1, (L - 2 * ex) / b1, (B - 2 * ey) / d1 }.Min()), p = n / (a0 * Fcd * 1000);
    W($"| {cx} × {cy} | {n} | {mx} / {my} | {L} × {B} × {h} | {comp:0.00000} | {eff:0.00000} | {k:0.0000} | {p:0.0000} | {p / k:0.0000} |");
}

double fctd = .85 * 2.0 / 1.5, fyd = 500 / 1.15; double Lx(double phi, double eta) => Math.Sqrt(2) * phi / 4 * fyd / (2.25 * eta * fctd);
W("\n## T6. Laps, C30/37, B500, α₆ = √2, f_ctk,0.05 = 2.0 (Table 3.1), α_ct = 0.85\n\n| Layer | l_0 (mm) |\n|---|---|"); foreach (var (nm, phi, eta) in new[] { ("Top Ø16, poor", 16.0, .7), ("Bottom Ø20, good", 20, 1), ("Bottom Ø20, poor", 20, .7) }) W($"| {nm} | {Lx(phi, eta):0.0} |");
W($"\n## T7. Declared bars\n\n36 Ø12 = {36 * Math.PI * 36:0.0} mm². 35 Ø12 = {35 * Math.PI * 36:0.0} mm².");
W("\n## T8. Gate 5\n\n| Overhang / h | Class |\n|---|---|"); foreach (var r in new[] { 1.5, 1.999999, 2.0, 2.000001, 2.5 }) W($"| {r} | {(r <= 2 ? "inside: analytical, bearing peak × 1.07" : "outside: NOT VERIFIED, FEM required")} |");
File.WriteAllText(args[0], o.ToString().Replace("\r\n", "\n")); Console.Write(o);
