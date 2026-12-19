// RC03 (flexure at the column face) and RC11 (crack width) on random footings with moments, all four sections. Own arithmetic; the engine is only compared.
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
    static double Face(Wp1.Case c, double N, double g, double mx, double my, string s)   // kN.m per m at the column face; exact integral of the linear net pressure
    {
        bool X = s[0] == 'X'; double sg = s[1] == '+' ? 1 : -1, H = (X ? c.L : c.B) / 2, f = (X ? c.Cx : c.Cy) / 2, F = c.L * c.B, wo = g * 18 * (c.Df - c.H), q = (N + wo * (F - c.Cx * c.Cy)) / F - wo;
        double k = sg * (X ? 12 * my / (c.B * c.L * c.L * c.L) : -12 * mx / (c.L * c.B * c.B * c.B)), a = H - f; return q * a * a / 2 + k * (f * a * a / 2 + a * a * a / 3);
    }
    static double T31(double f) => f switch { 20 => 2.2, 25 => 2.6, 30 => 2.9, 35 => 3.2, 40 => 3.5, 45 => 3.8, 50 => 4.1, _ => .3 * Math.Pow(f, 2.0 / 3) };   // EN 1992-1-1 Table 3.1 (decision P8)
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var rnd = new Random(20261226); T Pick<T>(params T[] a) => a[rnd.Next(a.Length)]; double R() => 2 * rnd.NextDouble() - 1;
        int foot = 0, n = 0, hog = 0, skip = 0, fail3 = 0, fail11 = 0, st11 = 0; var ok = new SortedDictionary<string, int>(); var worst = new SortedDictionary<string, double>(); var bad = new List<string>(); int brittle = 0, brBlk = 0, ry = 0, minGov = 0;
        for (int i = 0; foot < 600; i++)
        {
            double cx = Pick(.3, .4, .5, .6), cy = Pick(.3, .4, .5, .6), L = Math.Round(1.8 + 2.4 * rnd.NextDouble(), 2), B = Math.Round(L * (.7 + .6 * rnd.NextDouble()), 2), h = Pick(.4, .5, .6, .7, .9), fck = Pick(20.0, 25, 30, 40), g = Pick(1.0, 1.35);
            var c = new Wp1.Case("F" + i, L, B, h, cx, cy, h + .9, Pick(12, 16, 20, 25), Pick(100, 125, 150, 200, 250), fck, Math.Round(L * B * (100 + 250 * rnd.NextDouble())), g); double my = i % 4 == 0 ? 0 : c.N * L / 7 * R(), mx = i % 4 <= 1 ? 0 : c.N * B / 7 * R();
            double ns = c.N / g, r = .5 + .4 * rnd.NextDouble(), sx = mx * r, sy = my * r; bool Part(double N, double gg, double a, double b) { double t = N + gg * (18 * .9 * (L * B - cx * cy) + 25 * h * L * B); return 6 * Math.Abs(b) / t / L + 6 * Math.Abs(a) / t / B > 1; } if (Part(c.N, g, mx, my) || Part(ns, 1, sx, sy)) { skip++; continue; }
            var m = Wp1.Build(c, h, 0, my, 0, mx); m.Combinations[0].Input.StructuralAction = new PointAction(new Point3(0, 0, h), new ForceVector(0, 0, -ns), new MomentVector(sx, sy, 0), "S"); bool lng = i % 2 == 0; if (lng) { m.Detailing!.CrackLoadDuration = CrackLoadDuration.LongTerm; m.Detailing.EffectiveConcreteModulusGPa = 11; }
            var d = m.Design(); foot++;
            foreach (var s in new[] { "X+", "X-", "Y+", "Y-" })
            {
                CalculationRecord? Get(string id, string lc) => d[id]!.Details.FirstOrDefault(q => q.LoadCaseId == lc && q.Location[0] == s[0] && (q.Location[1] == '+') == (s[1] == '+')); var f3 = Get(Flexure.CheckId, "ULS1"); var f11 = Get(Detailing.CrackCheckId, "SLS1");
                bool X = s[0] == 'X'; double dm = h * 1000 - 60 - c.Phi / 2.0 - (X ? 0 : c.Phi), W = (X ? B : L) * 1000, As = (Math.Floor((W - 120 - c.Phi) / c.S + 1e-9) + 1) * Math.PI * c.Phi * c.Phi / 4 / W * 1000, fyd = 500 / 1.15, fcd = .85 * fck / 1.5;
                double M = Face(c, c.N, g, mx, my, s), Ms = Face(c, ns, 1, sx, sy, s); if (M <= 0 || Ms <= 0) { hog++; continue; } n++;
                double MR = As * fyd * (dm - As * fyd / (2 * fcd * 1000)) / 1e6;
                double Ec = lng ? 11 : 22 * Math.Pow((fck + 8) / 10, .3), ae = 200 / Ec, rs = As / 1000 / dm, xi = Math.Sqrt(ae * rs * (ae * rs + 2)) - ae * rs, x = xi * dm, sig = Ms * 1e6 / (As * dm * (1 - xi / 3)), hc = new[] { 2.5 * (h * 1000 - dm), (h * 1000 - x) / 3, h * 500 }.Min(), rp = As / 1000 / hc, fctm = T31(fck), kt = lng ? .4 : .6;
                double eps = Math.Max(sig - kt * fctm / rp * (1 + ae * rp), .6 * sig) / 200000, cl = 60 + (X ? 0 : c.Phi), sr = W / (As * W / 1000 / (Math.PI * c.Phi * c.Phi / 4)) > 5 * (cl + c.Phi / 2.0) ? 1.3 * (h * 1000 - x) : 3.4 * cl + .8 * .5 * .425 * c.Phi / rp, wk = sr * eps;
                void Cmp(string nm, double o, double e) { double z = Math.Abs(e / o - 1); if (z <= 1e-9) { ok[nm] = ok.GetValueOrDefault(nm) + 1; worst[nm] = Math.Max(worst.GetValueOrDefault(nm), z); } else if (bad.Count < 10) bad.Add($"{c.Id} {s} {nm}: oracle {o:0.######}, engine {e:0.######}"); }
                double V(CalculationRecord? q, string k) => q != null && q.Trace.Any(t => t.Symbol == k) ? q.Value(k) : double.NaN;
                Cmp("RC03 m_Ed", M, V(f3, "m_Ed")); double uMin = Math.Max(.26 * fctm / 500, .0013) * 1000 * dm / As; if (As * fyd / (.8 * fcd * 1000) / dm > .0035 / (.0035 + fyd / 200000)) { brittle++; if (f3!.Result.Status == CheckStatus.Blocked) brBlk++; } else { ry++; if (uMin > M / MR) minGov++; Cmp("RC03 M_Rd", MR, V(f3, "M_Rd")); Cmp("RC03 U", Math.Max(M / MR, Math.Max(.26 * fctm / 500, .0013) * 1000 * dm / As), f3?.Result.Utilization?.Value ?? double.NaN); } Cmp("RC11 sigma_s", sig, V(f11, "sigma_s")); Cmp("RC11 w_k", wk, V(f11, "w_k")); Cmp("RC11 U", wk / .3, f11?.Result.Utilization?.Value ?? double.NaN);
                if (M > MR) fail3++; if (wk > .3) { fail11++; if (f11!.Result.Status == CheckStatus.Fail) st11++; }
            }
        }
        string o = $"# RC03 flexure and RC11 crack width with moments (engine under DR-09)\n\nTEST-ONLY parameters. {foot} random footings in full contact ({skip} draws in partial contact left out), {n} sections; {hog} sections with zero or hogging moment left out. Half the footings use long-term crack data (k_t 0.4, E_c,eff 11 GPa).\n\n| Quantity | Agree | Worst relative difference |\n|---|---|---|\n" + string.Join("\n", ok.Select(k => $"| {k.Key} | {k.Value}/{(k.Key is "RC03 M_Rd" or "RC03 U" ? ry : n)} | {worst[k.Key]:0.0E+0} |")) + $"\n\nSteel that does not yield (expected BLOCKED): {brittle}, engine BLOCKED in {brBlk}. Minimum steel governs RC03 in {minGov} sections. M_Ed > M_Rd in {fail3}. w_k above 0.3 mm in {fail11}; the engine reports FAIL in {st11} of them.\n" + (bad.Count > 0 ? "\nDisagreements (first 10):\n\n- " + string.Join("\n- ", bad) + "\n" : "");
        File.WriteAllText(args[0], o); Console.WriteLine(o); return 0;
    }
}
