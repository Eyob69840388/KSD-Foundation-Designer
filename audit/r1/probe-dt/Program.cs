// RC02 cover, RC12 spacing, RC13 steel limits, and the layout part of RC12 anchorage (top bars, starters, laps). Own arithmetic from EN 1992-1-1 recommended values; the engine is only compared.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;

static class P
{
    static double T31(double f) => f switch { 20 => 2.2, 25 => 2.6, 30 => 2.9, 35 => 3.2, 40 => 3.5, 45 => 3.8, 50 => 4.1, _ => .3 * Math.Pow(f, 2.0 / 3) };   // EN 1992-1-1 Table 3.1 (decision P8)
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var rnd = new Random(20261230); T Pick<T>(params T[] a) => a[rnd.Next(a.Length)];
        var ok = new SortedDictionary<string, int>(); var tot = new SortedDictionary<string, int>(); var worst = new SortedDictionary<string, double>(); var bad = new List<string>(); int byB = 0, lapUn = 0, lapN = 0, stBlk = 0, stBlkOk = 0; double lapR = 1;
        for (int i = 0; i < 600; i++)
        {
            double L = Math.Round(1.8 + 2.4 * rnd.NextDouble(), 2), B = Math.Round(1.8 + 2.4 * rnd.NextDouble(), 2), h = Pick(.4, .5, .7, .9), cx = Pick(.3, .5), cy = Pick(.4, .6), fck = Pick(20.0, 25, 30, 40); int[] D() => new[] { Pick(8, 12, 16, 20, 25, 32), Pick(8, 12, 16, 20, 25, 32) }; int[] Sp() => new[] { Pick(50, 75, 100, 150, 200, 300, 450), Pick(50, 75, 100, 150, 200, 300, 450) };
            int[] pb = D(), sb = Sp(), pt = D(), st = Sp(); int cb = Pick(30, 40, 50, 60, 75), ct = Pick(25, 30, 40, 50), dg = Pick(10, 20, 32); bool top = i % 3 != 0, xOut = i % 2 == 0, poor = i % 5 == 0; double f5 = .21 * Math.Pow(fck, 2.0 / 3), dur = Pick(15.0, 25, 35), dev = Pick(5.0, 10), lap = Pick(500, 800, 1200, 1800), emb = Pick(200, 400, 600); double? rho = Pick<double?>(null, 20, 33, 50, 100); var cast = Pick(CastingCondition.Formwork, CastingCondition.PreparedGround, CastingCondition.AgainstSoil); int ps = Pick(12, 16, 20);
            var m = Wp1.Build(new Wp1.Case("D" + i, L, B, h, cx, cy, h + .6, 16, 150, fck, L * B * 150, 1.35)); var o = xOut ? LayerDirection.X : LayerDirection.Y; FaceReinforcement FR(int c, int[] p, int[] s) => new FaceReinforcement(Length.Millimetres(c), new BarLayer(p[0], s[0]), new BarLayer(p[1], s[1]), o); m.Layout = new ReinforcementLayout(Length.Millimetres(h * 1000), FR(cb, pb, sb), top ? FR(ct, pt, st) : null);
            var q = m.Detailing!; q.TopBarsRequired = true; q.AggregateSizeMm = dg; q.MinCoverDurabilityMm = dur; q.CoverDeviationMm = dev; q.BottomCasting = cast; q.CharacteristicTensileStrength5MPa = f5; q.BottomBarsPoorBond = poor; q.StarterBarDiameterMm = ps; q.StarterEmbedmentMm = emb; q.LapsPresent = true; q.LapLengthProvidedMm = lap; q.LapPercentageLapped = rho;
            var d = m.Design(); CalculationRecord? Get(string id, string loc) => d[id]?.Details.FirstOrDefault(r => r.Location.StartsWith(loc));
            void Cmp(string nm, double e0, CalculationRecord? r) { double e = r?.Result.Utilization?.Value ?? double.NaN; tot[nm] = tot.GetValueOrDefault(nm) + 1; double z = Math.Abs(e / e0 - 1); if (z <= 1e-9) { ok[nm] = ok.GetValueOrDefault(nm) + 1; worst[nm] = Math.Max(worst.GetValueOrDefault(nm), z); } else if (bad.Count(b => b.Contains(nm)) < 3) bad.Add($"D{i} {nm}: oracle {e0:0.######}, engine {e:0.######} ({r?.Result.Status}: {r?.Result.Reason}) {r?.Location}"); }
            double fbd = 2.25 * .85 * f5 / 1.5, fyd = 500 / 1.15, fctm = T31(fck), hm = h * 1000; double lb(double p, double f) => p / 4 * fyd / f;
            var tA = new double[2];
            foreach (var (nm, c, p, s) in top ? new[] { ("bottom", cb, pb, sb), ("top", ct, pt, st) } : new[] { ("bottom", cb, pb, sb) })
            {
                double cm = new[] { p[xOut ? 0 : 1], dur, 10.0 }.Max() + dev; if (nm == "bottom") cm = Math.Max(cm, cast == CastingCondition.PreparedGround ? 40 : cast == CastingCondition.AgainstSoil ? 75 : 0); Cmp("RC02 cover", cm / c, Get("RC02-COVER", nm));
                for (int k = 0; k < 2; k++)
                {
                    double W = (k == 0 ? B : L) * 1000, n = Math.Floor((W - 2 * c - p[k]) / s[k] + 1e-9) + 1, A = n * Math.PI * p[k] * p[k] / 4, de = hm - c - p[k] / 2.0 - ((k == 0) == xOut ? 0 : p[1 - k]); tA[k] += A; string dn = k == 0 ? "X" : "Y";
                    Cmp("RC13 A_s,min", Math.Max(.26 * fctm / 500, .0013) * W * de / A, Get("RC13-REINF-LIMITS", $"{nm} bars spanning {dn} (A_s,min)"));
                    Cmp("RC12 spacing", new[] { s[k] / Math.Min(3 * hm, 400), 8.0 / p[k], new[] { p[k], dg + 5.0, 20 }.Max() / (s[k] - p[k]) }.Max(), Get("RC12-SPACING", $"{nm} bars spanning {dn}"));
                    if (nm == "top") { double av = ((k == 0 ? L : B) - (k == 0 ? cx : cy)) * 500 - c, l = lb(p[k], .7 * fbd); Cmp("RC12 top bars", Math.Max(l, Math.Max(10 * p[k], 100)) / av, Get("RC12-ANCHORAGE", $"top bars spanning {dn}, +")); }
                }
            }
            for (int k = 0; k < 2; k++) Cmp("RC13 A_s,max", tA[k] / (.04 * (k == 0 ? B : L) * 1000 * hm), Get("RC13-REINF-LIMITS", $"bars spanning {(k == 0 ? "X" : "Y")} (A_s,max)"));
            var rs = Get("RC12-ANCHORAGE", "column starter bars"); if (emb > hm - cb - pb[0] - pb[1]) { stBlk++; if (rs!.Result.Status == CheckStatus.Blocked) stBlkOk++; } else Cmp("RC12 starters", Math.Max(lb(ps, fbd), Math.Max(10 * ps, 100)) / emb, rs);
            double a6 = rho == null ? 1.5 : Math.Clamp(Math.Sqrt(rho.Value / 25), 1, 1.5); double l0(double p, double f) => Math.Max(a6 * lb(p, f), Math.Max(15 * p, 200)); var rl = Get("RC12-ANCHORAGE", "laps in footing bars");
            double lapE = rl?.Result.Utilization?.Value ?? double.NaN, good = Math.Max(l0(pb.Max(), fbd), top ? l0(pt.Max(), fbd) : 0) / lap, right = Math.Max(l0(pb.Max(), poor ? .7 * fbd : fbd), top ? l0(pt.Max(), .7 * fbd) : 0) / lap; Cmp(top || poor ? "RC12 laps (top bars or poor bond)" : "RC12 laps (bottom, good bond)", right, rl); tot["(laps with good bond everywhere)"] = tot.GetValueOrDefault("(laps with good bond everywhere)") + 1; if (Math.Abs(lapE / good - 1) < 1e-9) ok["(laps with good bond everywhere)"] = ok.GetValueOrDefault("(laps with good bond everywhere)") + 1;
            if (right > lapE * (1 + 1e-9)) { lapN++; lapR = Math.Max(lapR, right / lapE); if (right > 1 && rl!.Result.Status == CheckStatus.Pass) { lapUn++; if (l0(pb.Max(), poor ? .7 * fbd : fbd) > lap) byB++; } }
        }
        string t = $"# Cover, spacing, steel limits, starters, top bars and laps (engine under DR-09)\n\nTEST-ONLY parameters. 600 random layouts, two in three with top bars, one in five with bottom bars declared in poor bond.\n\n| Check (U) | Agree | Worst relative difference |\n|---|---|---|\n" + string.Join("\n", tot.Select(k => $"| {k.Key} | {ok.GetValueOrDefault(k.Key)}/{k.Value} | {worst.GetValueOrDefault(k.Key):0.0E+0} |")) + $"\n\nStarter embedment longer than the depth available: {stBlk}, engine BLOCKED in {stBlkOk}.\n\nLaps: the engine U is below the oracle in {lapN} layouts, by a factor of up to {lapR:0.000}. In {lapUn} the engine reports PASS where the oracle gives U > 1 ({byB} because of bottom bars declared in poor bond, {lapUn - byB} because of top bars only).\n" + (bad.Count > 0 ? "\nDisagreements (first 3 per check):\n\n- " + string.Join("\n- ", bad) + "\n" : "");
        File.WriteAllText(args[0], t); Console.WriteLine(t); return 0;
    }
}
