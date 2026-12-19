// RC03 and RC11 in partial contact (one-axis eccentricity): sagging and hogging faces, top steel present or missing, narrow and wide bar spacing. Own closed-form pressure and section arithmetic.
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
    // Moment per metre at the column face. Len = footing length in the bending direction, e = eccentricity of the total R, w = downward weight per area, side +1 = loaded side.
    static double Face(double R, double F, double Len, double a, double e, double w, int side, out bool partial)
    {
        double q = R / F; partial = e > Len / 6; if (e == 0) return (q - w) * a * a / 2;
        if (!partial) { double f = Len / 2 - a, k = q * 12 * e / (Len * Len) * side; return (q - w) * a * a / 2 + k * (f * a * a / 2 + a * a * a / 3); }
        double c = 3 * (Len / 2 - e), p0 = 2 * q * Len / c;
        if (side < 0) { double u0 = Len - a; return (c > u0 ? p0 * Math.Pow(c - u0, 3) / (6 * c) : 0) - w * a * a / 2; }
        double t = Math.Min(a, c); return p0 * (a * t - (a / c + 1) * t * t / 2 + t * t * t / (3 * c)) - w * a * a / 2;
    }
    static double T31(double f) => f switch { 20 => 2.2, 25 => 2.6, 30 => 2.9, 35 => 3.2, 40 => 3.5, 45 => 3.8, 50 => 4.1, _ => .3 * Math.Pow(f, 2.0 / 3) };   // EN 1992-1-1 Table 3.1 (decision P8)
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var rnd = new Random(20261227); T Pick<T>(params T[] a) => a[rnd.Next(a.Length)];
        var ok = new SortedDictionary<string, int>(); var tot = new SortedDictionary<string, int>(); var worst = new SortedDictionary<string, double>(); var bad = new List<string>(); int foot = 0, pu = 0, ps = 0, hogU = 0, hogS = 0, no3 = 0, no3ok = 0, no11 = 0, no11ok = 0, wideN = 0, edge = 0, brittle = 0, brBlk = 0;
        for (int i = 0; foot < 600; i++)
        {
            double cx = Pick(.3, .4, .5, .6), cy = Pick(.3, .4, .5, .6), L = Math.Round(1.8 + 2.4 * rnd.NextDouble(), 2), B = Math.Round(L * (.7 + .6 * rnd.NextDouble()), 2), h = Pick(.4, .5, .6, .7, .9), fck = Pick(20.0, 25, 30, 40), g = Pick(1.0, 1.35), F = L * B, N = Math.Round(F * (40 + 160 * rnd.NextDouble())), ns = N / g;
            int cb = Pick(30, 40, 60), ct = Pick(30, 40, 60), pb = Pick(12, 16, 20), pt = Pick(12, 16), sb = Pick(100, 150, 200, 250), stp = Pick(150, 200, 250); bool X0 = i % 2 == 0, top = i % 3 != 0, lng = i % 4 < 2; int sg = i % 8 < 4 ? 1 : -1; double len = X0 ? L : B;
            double Rt(double n, double gg) => n + gg * (18 * .9 * (F - cx * cy) + 25 * h * F); double Ru = Rt(N, g), Rs = Rt(ns, 1), eu = len * (.10 + .32 * rnd.NextDouble()), es = eu * (.6 + .4 * rnd.NextDouble()), Mu = eu * Ru, Ms = es * Rs;
            var c = new Wp1.Case("H" + i, L, B, h, cx, cy, h + .9, pb, sb, fck, N, g); var m = Wp1.Build(c, h, 0, X0 ? sg * Mu : 0, 0, X0 ? 0 : -sg * Mu); m.Combinations[0].Input.StructuralAction = new PointAction(new Point3(0, 0, h), new ForceVector(0, 0, -ns), new MomentVector(X0 ? 0 : -sg * Ms, X0 ? sg * Ms : 0, 0), "S");
            FaceReinforcement FR(int cv, int ph, int sp) => new FaceReinforcement(Length.Millimetres(cv), new BarLayer(ph, sp), new BarLayer(ph, sp), LayerDirection.X); m.Layout = new ReinforcementLayout(Length.Millimetres(h * 1000), FR(cb, pb, sb), top ? FR(ct, pt, stp) : null);
            if (lng) { m.Detailing!.CrackLoadDuration = CrackLoadDuration.LongTerm; m.Detailing.EffectiveConcreteModulusGPa = 11; } var d = m.Design(); foot++; if (eu > len / 6) pu++; if (es > len / 6) ps++;
            foreach (var s in new[] { "X+", "X-", "Y+", "Y-" })
            {
                CalculationRecord? Get(string id, string lc) => d[id]!.Details.FirstOrDefault(q => q.LoadCaseId == lc && q.Location.Length > 1 && q.Location[0] == s[0] && (q.Location[1] == '+') == (s[1] == '+')); var f3 = Get(Flexure.CheckId, "ULS1"); var f11 = Get(Detailing.CrackCheckId, "SLS1");
                bool X = s[0] == 'X'; double a = X ? (L - cx) / 2 : (B - cy) / 2, W = (X ? B : L) * 1000; int side = (s[1] == '+' ? 1 : -1) * sg;
                double mu = Face(Ru, F, X ? L : B, a, X == X0 ? eu : 0, g * (18 * .9 + 25 * h), side, out _), ms = Face(Rs, F, X ? L : B, a, X == X0 ? es : 0, 18 * .9 + 25 * h, side, out _); if (Math.Abs(mu) < 1e-3 || Math.Abs(ms) < 1e-3) { edge++; continue; }
                void Cmp(string nm, double o, double e) { tot[nm] = tot.GetValueOrDefault(nm) + 1; double z = Math.Abs(e / o - 1); if (z <= 1e-8) { ok[nm] = ok.GetValueOrDefault(nm) + 1; worst[nm] = Math.Max(worst.GetValueOrDefault(nm), z); } else if (bad.Count < 12) bad.Add($"{c.Id} {s} {nm}: oracle {o:0.######}, engine {e:0.######} ({f3?.Result.Status}/{f11?.Result.Status}; {f3?.Result.Reason})"); }
                double V(CalculationRecord? q, string k) => q != null && q.Trace.Any(t => t.Symbol == k) ? q.Value(k) : double.NaN; double U(CalculationRecord? q) => q?.Result.Utilization?.Value ?? double.NaN;
                (double d, double As, double cl, double ph, double s) Steel(bool hg) { double cv = hg ? ct : cb, ph = hg ? pt : pb, sp = hg ? stp : sb, n = Math.Floor((W - 2 * cv - ph) / sp + 1e-9) + 1; return (h * 1000 - cv - ph / 2 - (X ? 0 : ph), n * Math.PI * ph * ph / 4 / W * 1000, cv + (X ? 0 : ph), ph, W / n); }
                double fyd = 500 / 1.15, fcd = .85 * fck / 1.5, fctm = T31(fck);
                string k3 = mu < 0 ? "hogging" : "sagging", k11 = ms < 0 ? "hogging" : "sagging"; if (mu < 0) hogU++; if (ms < 0) hogS++;
                Cmp($"RC03 m_Ed, {k3}", mu, V(f3, "m_Ed"));
                if (mu < 0 && !top) { no3++; if (f3!.Result.Status == CheckStatus.NotVerified && f3.Result.MissingInputs.Any(q => q.Contains("top reinforcement"))) no3ok++; }
                else { var z = Steel(mu < 0); if (z.As * fyd / (.8 * fcd * 1000) / z.d > .0035 / (.0035 + fyd / 200000)) { brittle++; if (f3!.Result.Status == CheckStatus.Blocked) brBlk++; } else { double MR = z.As * fyd * (z.d - z.As * fyd / (2 * fcd * 1000)) / 1e6; Cmp($"RC03 U, {k3}", Math.Max(Math.Abs(mu) / MR, Math.Max(.26 * fctm / 500, .0013) * 1000 * z.d / z.As), U(f3)); } }
                Cmp($"RC11 m_Ed, {k11}", ms, V(f11, "m_Ed,SLS"));
                if (ms < 0 && !top) { no11++; if (f11!.Result.Status == CheckStatus.NotVerified && f11.Result.MissingInputs.Any(q => q.Contains("top reinforcement"))) no11ok++; }
                else
                {
                    var z = Steel(ms < 0); double ae = 200 / (lng ? 11 : 22 * Math.Pow((fck + 8) / 10, .3)), r = z.As / 1000 / z.d, xi = Math.Sqrt(ae * r * (ae * r + 2)) - ae * r, x = xi * z.d, sig = Math.Abs(ms) * 1e6 / (z.As * z.d * (1 - xi / 3)), hc = new[] { 2.5 * (h * 1000 - z.d), (h * 1000 - x) / 3, h * 500 }.Min(), rp = z.As / 1000 / hc, kt = lng ? .4 : .6;
                    bool wide = z.s > 5 * (z.cl + z.ph / 2); if (wide) wideN++; double sr = wide ? 1.3 * (h * 1000 - x) : 3.4 * z.cl + .17 * z.ph / rp, wk = sr * Math.Max(sig - kt * fctm / rp * (1 + ae * rp), .6 * sig) / 200000; Cmp($"RC11 w_k, {k11}{(wide ? ", wide spacing" : "")}", wk, V(f11, "w_k")); Cmp($"RC11 U, {k11}", wk / .3, U(f11));
                }
            }
        }
        string o = $"# RC03 and RC11 in partial contact, with hogging (engine under DR-09)\n\nTEST-ONLY parameters. {foot} random footings, one-axis eccentricity 0.10 to 0.42 of the length; partial contact in {pu} (ULS) and {ps} (SLS). One footing in three has no top steel. {edge} sections with almost zero moment left out.\n\n| Quantity | Agree | Worst relative difference |\n|---|---|---|\n" + string.Join("\n", tot.Select(k => $"| {k.Key} | {ok.GetValueOrDefault(k.Key)}/{k.Value} | {worst.GetValueOrDefault(k.Key):0.0E+0} |")) + $"\n\nHogging sections: {hogU} ULS, {hogS} SLS. Hogging without top steel reported NOT VERIFIED with the missing top reinforcement: RC03 {no3ok}/{no3}, RC11 {no11ok}/{no11}. Wide spacing branch used in {wideN}. Steel that does not yield: {brittle}, engine BLOCKED in {brBlk}.\n" + (bad.Count > 0 ? "\nDisagreements (first 12):\n\n- " + string.Join("\n- ", bad) + "\n" : "");
        File.WriteAllText(args[0], o); Console.WriteLine(o); return 0;
    }
}
