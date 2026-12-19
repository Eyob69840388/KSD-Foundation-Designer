// Two-axis partial contact: no-tension plane p = max(0, A + Bx + Cy) solved by Newton on exact polygon integrals; section forces for RC03, RC11 and RC04 from the same polygons.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;

static class P
{
    static List<(double x, double y)> Clip(List<(double x, double y)> p, double a, double b, double c)   // keep a + bx + cy >= 0
    {
        var o = new List<(double, double)>(); for (int i = 0; i < p.Count; i++) { var u = p[i]; var v = p[(i + 1) % p.Count]; double fu = a + b * u.x + c * u.y, fv = a + b * v.x + c * v.y; if (fu >= 0) o.Add(u); if (fu >= 0 != fv >= 0) { double t = fu / (fu - fv); o.Add((u.x + t * (v.x - u.x), u.y + t * (v.y - u.y))); } } return o;
    }
    static double Int(List<(double x, double y)> p, Func<double, double, double> f)   // exact up to degree 2 (edge midpoints)
    {
        double s = 0; for (int i = 1; i + 1 < p.Count; i++) { var (a, b, c) = (p[0], p[i], p[i + 1]); double ar = Math.Abs((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y)) / 2; s += ar / 3 * (f((a.x + b.x) / 2, (a.y + b.y) / 2) + f((b.x + c.x) / 2, (b.y + c.y) / 2) + f((a.x + c.x) / 2, (a.y + c.y) / 2)); } return s;
    }
    static List<(double x, double y)> Rect(double L, double B) => new() { (-L / 2, -B / 2), (L / 2, -B / 2), (L / 2, B / 2), (-L / 2, B / 2) };
    static double[]? Plane(double L, double B, double R, double ex, double ey)
    {
        double[] q = { R / L / B, 12 * R * ex / (B * L * L * L), 12 * R * ey / (L * B * B * B) }; double Err(double[] z, out double[] r, out List<(double x, double y)> pg) { pg = Clip(Rect(L, B), z[0], z[1], z[2]); double pr(double x, double y) => z[0] + z[1] * x + z[2] * y; r = new[] { Int(pg, pr) / R - 1, Int(pg, (x, y) => pr(x, y) * x) / (R * L) - ex / L, Int(pg, (x, y) => pr(x, y) * y) / (R * B) - ey / B }; return r.Max(Math.Abs); }
        double e = Err(q, out var res, out var poly);
        for (int it = 0; it < 200 && e > 1e-13; it++)
        {
            double I(Func<double, double, double> f) => Int(poly, f); double i1 = I((x, y) => 1), ix = I((x, y) => x), iy = I((x, y) => y), xx = I((x, y) => x * x), xy = I((x, y) => x * y), yy = I((x, y) => y * y);
            double[,] m = { { i1, ix, iy }, { ix, xx, xy }, { iy, xy, yy } }; double[] b = { -res[0] * R, -res[1] * R * L, -res[2] * R * B }; double Det(double[,] k) => k[0, 0] * (k[1, 1] * k[2, 2] - k[1, 2] * k[2, 1]) - k[0, 1] * (k[1, 0] * k[2, 2] - k[1, 2] * k[2, 0]) + k[0, 2] * (k[1, 0] * k[2, 1] - k[1, 1] * k[2, 0]);
            double D = Det(m); var dz = new double[3]; for (int j = 0; j < 3; j++) { var k = (double[,])m.Clone(); for (int r = 0; r < 3; r++) k[r, j] = b[r]; dz[j] = Det(k) / D; }
            double t = 1; for (; t > 1e-6; t /= 2) { var z = new[] { q[0] + t * dz[0], q[1] + t * dz[1], q[2] + t * dz[2] }; double en = Err(z, out var r2, out var p2); if (en < e && p2.Count > 2) { q = z; e = en; res = r2; poly = p2; break; } } if (t <= 1e-6) break;
        }
        return e < 1e-11 ? q : null;
    }
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var rnd = new Random(20261228); T Pick<T>(params T[] a) => a[rnd.Next(a.Length)]; double Sg() => rnd.Next(2) * 2 - 1;
        var ok = new SortedDictionary<string, int>(); var tot = new SortedDictionary<string, int>(); var worst = new SortedDictionary<string, double>(); var bad = new List<string>(); var outs = new SortedDictionary<string, int>(); int dbad = 0; int foot = 0, nos = 0, part = 0, hog = 0; var sides = new SortedDictionary<int, int>(); double minC = 1;
        for (int i = 0; foot < 600; i++)
        {
            double cx = Pick(.3, .4, .5, .6), cy = Pick(.3, .4, .5, .6), L = Math.Round(1.8 + 2.4 * rnd.NextDouble(), 2), B = Math.Round(L * (.7 + .6 * rnd.NextDouble()), 2), h = Pick(.4, .5, .6, .7), g = Pick(1.0, 1.35), F = L * B, N = Math.Round(F * (40 + 160 * rnd.NextDouble())), ns = N / g;
            double Rt(double n, double gg) => n + gg * (18 * .9 * (F - cx * cy) + 25 * h * F); double Ru = Rt(N, g), Rs = Rt(ns, 1), ex = L * Sg() * (.06 + .24 * rnd.NextDouble()), ey = B * Sg() * (.06 + .24 * rnd.NextDouble()), k = .6 + .4 * rnd.NextDouble();
            var pu = Plane(L, B, Ru, ex, ey); var ps = Plane(L, B, Rs, k * ex, k * ey); if (pu == null || ps == null) { nos++; continue; }
            var c = new Wp1.Case("B" + i, L, B, h, cx, cy, h + .9, 16, 150, 30, N, g); var m = Wp1.Build(c, h, 0, Ru * ex, 0, -Ru * ey); m.Combinations[0].Input.StructuralAction = new PointAction(new Point3(0, 0, h), new ForceVector(0, 0, -ns), new MomentVector(-Rs * k * ey, Rs * k * ex, 0), "S");
            var fr = new FaceReinforcement(Length.Millimetres(60), new BarLayer(16, 150), new BarLayer(16, 150), LayerDirection.X); m.Layout = new ReinforcementLayout(Length.Millimetres(h * 1000), fr, fr); var d = m.Design(); foot++;
            var cp = Clip(Rect(L, B), pu[0], pu[1], pu[2]); double frac = Int(cp, (x, y) => 1) / F; if (frac < 1 - 1e-12) { part++; sides[cp.Count] = sides.GetValueOrDefault(cp.Count) + 1; } minC = Math.Min(minC, frac);
            foreach (var s in new[] { "X+", "X-", "Y+", "Y-" })
            {
                bool X = s[0] == 'X'; double sg = s[1] == '+' ? 1 : -1, W = X ? B : L, H = (X ? L : B) / 2, f = (X ? cx : cy) / 2; CalculationRecord? Get(string id, string lc) => d[id]!.Details.FirstOrDefault(q => q.LoadCaseId == lc && q.Location.Length > 1 && q.Location[0] == s[0] && (q.Location[1] == '+') == (s[1] == '+')); double V(CalculationRecord? q, string n) => q != null && q.Trace.Any(t => t.Symbol == n) ? q.Value(n) : double.NaN;
                (double V, double M) Sec(double[] z, double gg, double at) { double w = gg * (18 * .9 + 25 * h), a = H - at; var pg = Clip(Clip(Rect(L, B), z[0], z[1], z[2]), -at, X ? sg : 0, X ? 0 : sg); double pr(double x, double y) => z[0] + z[1] * x + z[2] * y; return (Int(pg, pr) - w * a * W, Int(pg, (x, y) => pr(x, y) * (sg * (X ? x : y) - at)) - w * a * a / 2 * W); }
                void Cmp(string nm, double o, double e, double sc) { tot[nm] = tot.GetValueOrDefault(nm) + 1; double z = Math.Abs(e - o) / Math.Max(Math.Abs(o), sc); if (z <= 1e-7) { ok[nm] = ok.GetValueOrDefault(nm) + 1; worst[nm] = Math.Max(worst.GetValueOrDefault(nm), z); } else if (bad.Count < 12) bad.Add($"{c.Id} {s} {nm}: oracle {o:0.######}, engine {e:0.######}, contact {frac:0.000}"); }
                double mu = Sec(pu, g, f).M / W; if (mu < 0) hog++; Cmp("RC03 m_Ed", mu, V(Get(Flexure.CheckId, "ULS1"), "m_Ed"), 1); Cmp("RC11 m_Ed", Sec(ps, 1, f).M / W, V(Get(Detailing.CrackCheckId, "SLS1"), "m_Ed,SLS"), 1);
                double dm = h - .06 - .008 - (X ? 0 : .016); if (f + dm < H) { var r = Get(OneWayShear.CheckId, "ULS1"); if (!(Math.Abs(V(r, "d") - dm * 1000) < 1e-6)) dbad++; Cmp("RC04 V_Ed", Math.Abs(Sec(pu, g, f + dm).V), Math.Abs(V(r, "V_Ed")), 1); } else { var r = Get(OneWayShear.CheckId, "ULS1"); string q0 = r == null ? "no record" : r.Result.Status.ToString(); outs[q0] = outs.GetValueOrDefault(q0) + 1; }
            }
        }
        string o = $"# Section forces in two-axis partial contact (engine under DR-09)\n\n{foot} random footings, eccentricity 0.06 to 0.30 of the length about both axes at the same time; {part} in partial contact at ULS (smallest contact {minC:0.000} of the area), {nos} draws without an oracle solution left out. Contact area corners: {string.Join(", ", sides.Select(q => $"{q.Key} corners {q.Value}"))}. Hogging at {hog} faces. Shear section at d outside the footing: {string.Join(", ", outs.Select(q => $"engine {q.Key} {q.Value}"))}. Effective depth mismatches: {dbad}.\n\n| Quantity | Agree | Worst relative difference |\n|---|---|---|\n" + string.Join("\n", tot.Select(q => $"| {q.Key} | {ok.GetValueOrDefault(q.Key)}/{q.Value} | {worst.GetValueOrDefault(q.Key):0.0E+0} |")) + "\n" + (bad.Count > 0 ? "\nDisagreements (first 12):\n\n- " + string.Join("\n- ", bad) + "\n" : "");
        File.WriteAllText(args[0], o); Console.WriteLine(o); return 0;
    }
}
