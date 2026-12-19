// RC04 with moments: Methods A and B on all four sections (X+, X-, Y+, Y-). Closes a gap of WP4, which covered concentric load (with H) on X+ only.
// Own arithmetic: all pressure resultants by Gauss integration of the linear pressure. The engine is only compared.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Ksd.Domain.Checks;
using Ksd.Engineering.Concrete;

static class P
{
    static readonly double[] Gx = { -Math.Sqrt(.6), 0, Math.Sqrt(.6) }, Gw = { 5 / 9.0, 8 / 9.0, 5 / 9.0 };
    static double Int(Func<double, double> f, double a, double b) { double s = 0; for (int i = 0; i < 3; i++) s += Gw[i] * f((a + b) / 2 + (b - a) / 2 * Gx[i]); return s * (b - a) / 2; }   // exact to degree 5
    sealed record Ref(double UA, double UB, string How, double U12 = 0, int N = 0);
    static Ref? Side(Wp1.Case c, double fctk5, double mx, double my, string sec, bool recount = false)
    {
        bool X = sec[0] == 'X'; double sg = sec[1] == '+' ? 1 : -1, half = (X ? c.L : c.B) / 2, face = (X ? c.Cx : c.Cy) / 2, width = X ? c.B : c.L, col = X ? c.Cx : c.Cy;
        double dmm = c.H * 1000 - 60 - c.Phi / 2.0 - (X ? 0 : c.Phi), d = dmm / 1000, cut = face + d; if (cut >= half) return null;
        double wo = c.Gamma * 18 * (c.Df - c.H), F = c.L * c.B, q0 = (c.N + wo * (F - c.Cx * c.Cy)) / F - wo, grad = X ? my / (c.B * Math.Pow(c.L, 3) / 12) : -mx / (c.L * Math.Pow(c.B, 3) / 12);
        double p(double s) => (q0 + sg * grad * s) * width;                                                // line load at distance s from the centre towards this side
        double V = Int(p, cut, half), MA = Int(s => p(s) * (s - cut), cut, half), MF = Int(s => p(s) * (s - face), face, half);
        double n = Math.Floor((width * 1000 - 120 - c.Phi) / c.S + 1e-9) + 1, As = n * Math.PI * c.Phi * c.Phi / 4, b = width * 1000, fyd = 500 / 1.15, fcd = .85 * c.Fck / 1.5, fbd = 2.25 * .85 * fctk5 / 1.5;
        double Lb(double s) => Math.Max(c.Phi / 4.0 * s / fbd, Math.Max(10 * c.Phi, 100)); double have = (half - cut) * 1000 - 60;
        double k = Math.Min(1 + Math.Sqrt(200 / dmm), 2), vmin = .035 * Math.Pow(k, 1.5) * Math.Sqrt(c.Fck), rho = As / b / dmm, v = Math.Max(vmin, .12 * k * Math.Pow(100 * Math.Min(rho, .02) * c.Fck, 1 / 3.0));
        double U(bool bars) => Math.Abs(V) * 1000 / ((bars ? v : vmin) * b * dmm); bool rev = MA <= 0 || MF <= 0, a = !rev && have >= Lb(fyd) + dmm - 1e-9;
        double n12 = recount ? Math.Floor((b - 120 - c.Phi) / (b / n) + 1e-9) + 1 : n, x = Math.Min(c.H / 2, half - face), T = Math.Max(0, Int(s => p(s) * (s - (face - .15 * col)), half - x, half)) / (.9 * d) * 1000 / (As * n12 / n); bool rc12 = T <= fyd && x * 1000 - 60 >= Lb(T) - 1e-9; double u12 = T > fyd ? T / fyd : Lb(T) / (x * 1000 - 60);
        double Sig(double M) { double r = dmm * dmm - 2 * M * 1e6 / (fcd * b); if (r <= 0) return double.PositiveInfinity; double ae = 200 / (22 * Math.Pow((c.Fck + 8) / 10, .3)), xi = -ae * rho + Math.Sqrt(ae * ae * rho * rho + 2 * ae * rho); return M * 1e6 / Math.Min((dmm + Math.Sqrt(r)) / 2, dmm * (1 - xi / 3)) / As; }
        if (rev) return new Ref(U(false), U(false), "reversal", u12, (int)n); if (!rc12) return new Ref(U(a), U(a), "A (RC12 not PASS)", u12, (int)n);
        double sA = Sig(MA), sF = Sig(MF); bool ok = sA <= fyd && sF <= fyd && have >= Lb(sA) + dmm - 1e-9 && have >= Lb(sF) - 1e-9; return new Ref(U(a), U(ok), ok ? "B, bars counted" : "B, bars not counted", u12, (int)n);
    }
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var rnd = new Random(20261224); var fct = new Dictionary<double, double> { [20] = 1.5, [25] = 1.8, [30] = 2.0, [40] = 2.5 }; T Pick<T>(params T[] a) => a[rnd.Next(a.Length)];
        int okR = 0, ok12 = 0, ok12r = 0, v12 = 0, uns12 = 0, lost = 0; double m12 = 1; int foot = 0, sec = 0, okB = 0, okA = 0, chg = 0, flip = 0, gov = 0, skipped = 0; double w = 0; var how = new SortedDictionary<string, int>(); var bad = new List<string>(); var fl = new List<string>();
        for (int i = 0; foot < 600; i++)
        {
            double cx = Pick(.3, .4, .5, .6), cy = Pick(.3, .4, .5, .6), L = Math.Round(1.8 + 2.4 * rnd.NextDouble(), 2), B = Math.Round(L * (.7 + .6 * rnd.NextDouble()), 2), h = Pick(.4, .45, .5, .55, .6, .7), fck = Pick(20.0, 25, 30, 40), g = Pick(1.0, 1.35);
            var c = new Wp1.Case("M" + i, L, B, h, cx, cy, h + .9, Pick(12, 16, 20, 25), Pick(100, 125, 150, 200), fck, Math.Round(L * B * (100 + 250 * rnd.NextDouble())), g); double R() => 2 * rnd.NextDouble() - 1;
            double my = i % 4 == 0 ? 0 : c.N * L / 7 * R(), mx = i % 4 <= 1 ? 0 : c.N * B / 7 * R(), tot = c.N + g * (18 * (c.Df - h) * (L * B - cx * cy) + 25 * h * L * B); if (6 * Math.Abs(my) / tot / L + 6 * Math.Abs(mx) / tot / B > 1) { skipped++; continue; }
            foot++; var e12s = new Dictionary<string, double>(); CalculationRecord[] Eng(ShearEligibilityMethod e) { var m = Wp1.Build(c, h, 0, my, 0, mx); m.Detailing!.CharacteristicTensileStrength5MPa = fct[fck]; m.Detailing.ShearEligibility = e; var dd = m.Design(); foreach (var dr in new[] { "X", "Y" }) foreach (var sg in new[] { "+", "-" }) e12s[dr + sg] = dd["RC12-ANCHORAGE"]!.Details.FirstOrDefault(r => r.LoadCaseId == "ULS1" && r.Location.StartsWith("bottom bars spanning " + dr + ", ") && r.Location.Contains("+ side") == (sg == "+"))?.Result.Utilization?.Value ?? double.NaN; return dd[OneWayShear.CheckId]!.Details.Where(r => r.LoadCaseId == "ULS1").ToArray(); }
            var eb = Eng(ShearEligibilityMethod.ActualStress); var ea = Eng(ShearEligibilityMethod.FullYield); double ga = 0, gb = 0;
            foreach (var s in new[] { "X+", "X-", "Y+", "Y-" })
            {
                var o = Side(c, fct[fck], mx, my, s); if (o == null) continue; sec++; how[o.How] = how.GetValueOrDefault(o.How) + 1; double u(CalculationRecord[] q) => q.FirstOrDefault(r => r.Location.StartsWith(s) || r.Location.StartsWith(s.Replace('-', '\u2212')))?.Result.Utilization?.Value ?? double.NaN; double b = u(eb), a = u(ea);
                double rb = Math.Abs(b - o.UB) / Math.Max(o.UB, 1e-9), ra = Math.Abs(a - o.UA) / Math.Max(o.UA, 1e-9); if (rb <= 1e-8) { okB++; w = Math.Max(w, rb); } if (ra <= 1e-8) { okA++; w = Math.Max(w, ra); }
                if (!(rb <= 1e-8 && ra <= 1e-8) && bad.Count < 12) bad.Add($"{c.Id} {s}: oracle A {o.UA:0.000000}, B {o.UB:0.000000} ({o.How}); engine A {a:0.000000}, B {b:0.000000}"); var z = Side(c, fct[fck], mx, my, s, true)!; if (Math.Abs(b - z.UB) <= 1e-8 * z.UB) okR++; double e12 = e12s[s]; if (Math.Abs(e12 - o.U12) <= 1e-8 * o.U12) ok12++; if (Math.Abs(e12 - z.U12) <= 1e-8 * z.U12) ok12r++; if (z.U12 > o.U12 * (1 + 1e-9)) lost++; if ((e12 > 1) != (o.U12 > 1)) { v12++; if (e12 < o.U12) uns12++; } m12 = Math.Max(m12, e12 / o.U12); if (o.UB < o.UA * (1 - 1e-9)) chg++; ga = Math.Max(ga, o.UA); gb = Math.Max(gb, o.UB);
            }
            if (gb < ga * (1 - 1e-9)) gov++; if (ga > 1 && gb <= 1) { flip++; if (fl.Count < 8) fl.Add($"| {c.Id} | {L} Ã {B} Ã {h} | {cx} Ã {cy} | Ã{c.Phi}@{c.S}, C{fck} | {c.N} | {mx:0} / {my:0} | {ga:0.0000} | {gb:0.0000} |"); }
        }
        string t = $"{foot} footings in full contact ({skipped} random draws in partial contact left out), {sec} sections. Method B (default, with fallback): {okB}/{sec} agree. Method A: {okA}/{sec} agree. Worst relative difference {w:0.0E+0}.\n\nMethod B lowers U in {chg} sections and the governing RC04 result in {gov} footings. It changes a computed FAIL to PASS in {flip} of {foot}.\n\nRC12 at x = h/2: with the actual bars the oracle agrees in {ok12} of {sec}; with the bars counted a second time from the equivalent spacing it agrees in {ok12r}, and RC04 Method B in {okR}. The engine RC12 U is higher than the actual-bar value in {lost} sections (largest ratio {m12:0.000}). RC12 verdict differs in {v12}, of which on the unsafe side {uns12}.\n\nPath taken by the oracle: {string.Join("; ", how.Select(k => $"{k.Key} {k.Value}"))}.";
        File.WriteAllText(args[0], ("# RC04 Methods A and B with moments (engine under DR-09)\n\nTEST-ONLY parameters, P33 = 0.15 and P34 = 0.9 accepted for the test. No horizontal force (covered for X+ by WP4).\n\n" + t + (bad.Count > 0 ? "\n\nDisagreements (first 12):\n\n- " + string.Join("\n- ", bad) : "") + "\n\n## Footings whose RC04 verdict changes (first 8)\n\n| Case | L Ã B Ã h | Column | Bars | N | M_x / M_y | U, Method A | U, Method B |\n|---|---|---|---|---|---|---|---|\n" + string.Join("\n", fl) + "\n").Replace("\r\n", "\n")); Console.WriteLine(File.ReadAllText(args[0])); return 0;
    }
}
