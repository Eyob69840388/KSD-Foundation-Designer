// Automatic sizing against an exhaustive search: every plan, thickness and bar pair is evaluated with the full pipeline; own quantities and ranking. Tests the pruning, not the checks.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Optimization;
using Ksd.Engineering.Pipeline;

static class P
{
    static double Mass(double L, double B, double c, (int p, int s) x, (int p, int s) y) { double One(double w, double l, (int p, int s) b) => (Math.Floor((w - 2 * c - b.p) / b.s + 1e-9) + 1) * (l - 2 * c) / 1000 * .00617 * b.p * b.p; return One(B, L, x) + One(L, B, y); }
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; var rnd = new Random(20261231); T Pick<T>(params T[] a) => a[rnd.Next(a.Length)]; int n = 0, agree = 0, none = 0, noneOk = 0, mom = 0, walls = 0; long brute = 0, search = 0; var bad = new List<string>(); var obj = new SortedDictionary<string, int>(); var gov = new SortedDictionary<string, int>(); var outc = new SortedDictionary<string, int>();
        var why = new SortedDictionary<string, int>(); int total = int.Parse(args[1]);
        for (int i = 0; i < total; i++)
        {
            bool wall = i % 2 == 1; double cx = wall ? 2.4 : Pick(.4, .5), cy = wall ? .3 : Pick(.4, .6), N = wall ? Math.Round(600 + 1400 * rnd.NextDouble()) : Math.Round(700 + 1500 * rnd.NextDouble()), g = 1.35, my = 0, mx = wall ? N * .08 * rnd.NextDouble() : 0; if (mx > 0) mom++; if (wall) walls++;
            double qa = Pick(150.0, 200, 250), side = Math.Floor((wall ? N / 1.35 / (qa - 30) / 2.4 : Math.Sqrt(N / 1.35 / (qa - 30))) * 10) / 10; var f = Wp1.Build(new Wp1.Case("S" + i, 2, 2, .5, cx, cy, 1.5, 12, 150, Pick(25.0, 30), N, g), .5, 0, my, 0, mx); f.Combinations[1].Input.ColumnPermanentCharacteristicKN = N / 1.35 * .7; f.Combinations[1].Input.ColumnPermanentProvenance = "audit"; f.Combinations[0].Input.StructuralAction = new Ksd.Engineering.Actions.PointAction(new Ksd.Engineering.Actions.Point3(0, 0, .5), new Ksd.Engineering.Actions.ForceVector(0, 0, -N / g), new Ksd.Engineering.Actions.MomentVector(mx / g, 0, 0), "S");
            FootingModuleModel m = !wall ? f : new F02WallFootingModel { FootingRef = "S" + i, L = f.L, B = f.B, Thickness = f.Thickness, WallLength = f.ColumnCx, WallThickness = f.ColumnCy, Layout = f.Layout, Fck = f.Fck, Profile = f.Profile, Combinations = f.Combinations, Geotechnical = f.Geotechnical, Detailing = f.Detailing, Interface = f.Interface, WallLocalizedLoading = WallLocalizedLoading.NoneDeclared, WallLocalizedLoadingJustification = "audit" };
            f.Detailing!.CrackWidthLimitMm = Pick(.2, .3, .4); f.Geotechnical!.AllowablePressureKPa = qa;
            var dia = new[] { Pick(8, 10), 12, Pick(14, 16) }; var sp = new[] { 100, 150, 200 }; double L0 = wall ? 2400 : side * 1000, B0 = wall ? Math.Max(600, side * 1000) : side * 1000; int nl = wall ? 2 : 4, nb = 4; var o = Pick(SizingObjective.MinimumConcrete, SizingObjective.Balanced, SizingObjective.MinimumSteel); double cap = (L0 + 300) * (B0 + 300) * 600e-9, r = Pick(40.0, 80, 150);
            var pref = new SizingPreferences { PlanIncrementMm = 100, ThicknessIncrementMm = 100, MinThicknessMm = 300, MaxThicknessMm = 800, MinLMm = L0, MaxLMm = L0 + 100 * (nl - 1), MinBMm = B0, MaxBMm = B0 + 100 * (nb - 1), BarDiameters = dia.Select(x => (double)x).ToArray(), SpacingsMm = sp.Select(x => (double)x).ToArray(), Objective = o, ConcreteCapM3 = o == SizingObjective.MinimumSteel ? cap : null, BalanceKgPerM3 = o == SizingObjective.Balanced ? r : null, MaxEvaluations = 1000000 };
            var res = FootingSizer.Size(m, pref); search += res.PipelineEvaluations; n++; outc[res.Outcome.ToString()] = outc.GetValueOrDefault(res.Outcome.ToString()) + 1; obj[o.ToString()] = obj.GetValueOrDefault(o.ToString()) + 1;
            (double, double, double)? best = null; string bid = ""; var opt = dia.SelectMany(p => sp.Select(s => (p, s))).ToArray(); double minL = 2 * (cx * 500 + (wall ? 0 : 100)), minB = 2 * (cy * 500 + 100);
            for (int a = 0; a < nl; a++) for (int b = 0; b < nb; b++) for (int h = 300; h <= 800; h += 100) { double L = L0 + 100 * a, B = B0 + 100 * b, vc = L * B * h * 1e-9; if (L < minL - 1e-6 || B < minB - 1e-6 || (o == SizingObjective.MinimumSteel && vc > cap + 1e-12)) continue;
                foreach (var x in opt) foreach (var y in opt)
                {
                    double ms = Mass(L, B, 60, x, y); var key = o == SizingObjective.MinimumConcrete ? (Math.Round(vc, 9), Math.Round(ms, 9), 0.0) : o == SizingObjective.MinimumSteel ? (Math.Round(ms, 9), Math.Round(vc, 9), 0.0) : (Math.Round(ms + r * vc, 9), Math.Round(vc, 9), Math.Round(ms, 9)); if (best != null && key.CompareTo(best.Value) >= 0) continue;
                    var lay = new ReinforcementLayout(Length.Millimetres(h), new FaceReinforcement(Length.Millimetres(60), new BarLayer(x.p, x.s), new BarLayer(y.p, y.s), LayerDirection.X)); brute++;
                    var d = m.WithGeometry(Length.Millimetres(L), Length.Millimetres(B), Length.Millimetres(h), lay).Design(); { var w = d.Sets.SelectMany(q => q.Details).Where(q => q.Result.Status == CheckStatus.Fail || q.Result.Status == CheckStatus.Blocked).Select(q => q.Result.CheckId + ":" + q.Result.Status + ":" + (q.Result.Status == CheckStatus.Blocked ? q.Result.Reason : "")).Distinct().ToArray(); if (w.Length <= 2) { var k = (wall ? "W " : "C ") + string.Join(" + ", w); why[k] = why.GetValueOrDefault(k) + 1; } } if (d.Sets.SelectMany(q => q.Details).Any(q => q.Result.Status == CheckStatus.Fail || q.Result.Status == CheckStatus.Blocked)) continue; best = key; bid = $"L{L:0}-B{B:0}-h{h}-X{x.p}@{x.s}-Y{y.p}@{y.s}";
                } }
            if (best == null) { none++; if (res.Best == null) noneOk++; else bad.Add($"S{i} {(wall ? "wall" : "column")} {o}: sizing {res.Best.Id}, exhaustive none"); continue; }
            if (res.Best == null) { bad.Add($"S{i} {(wall ? "wall" : "column")} {o}: sizing none ({res.Outcome}), exhaustive {bid}"); continue; }
            double v2 = res.Best.ConcreteM3, m2 = res.Best.SteelKg; var k2 = o == SizingObjective.MinimumConcrete ? (v2, m2, 0.0) : o == SizingObjective.MinimumSteel ? (m2, v2, 0.0) : (m2 + r * v2, v2, m2); double df = Math.Max(Math.Abs(k2.Item1 - best.Value.Item1), Math.Abs(k2.Item2 - best.Value.Item2)); if (df < 1e-6) agree++; else bad.Add($"S{i} {(wall ? "wall" : "column")} {o}: sizing {res.Best.Id} {k2.Item1:0.####}/{k2.Item2:0.####}, exhaustive {bid} {best.Value.Item1:0.####}/{best.Value.Item2:0.####}"); gov[res.Best.GoverningCheck] = gov.GetValueOrDefault(res.Best.GoverningCheck) + 1;
        }
        string J(SortedDictionary<string, int> z) => string.Join(", ", z.Select(q => $"{q.Key} {q.Value}")); string t = $"# Automatic sizing against an exhaustive search (engine 045b7dd)\n\nTEST-ONLY parameters. {n} random cases: {n - walls} columns (concentric) and {walls} walls (all with a moment, declared permanent load). Up to 16 plans, 6 thicknesses and 81 bar pairs each. Objectives: {J(obj)}.\n\n- **Same optimum:** {agree}/{n - none} cases with a feasible candidate.\n- **No feasible candidate:** {none}, sizing also found none in {noneOk}.\n- Sizing outcomes: {J(outc)}. Governing check at the optimum: {J(gov)}.\n- Pipeline evaluations: sizing {search}, exhaustive {brute} (only candidates cheaper than the best so far are evaluated).\n" + (bad.Count > 0 ? "\nDisagreements (first 10):\n\n- " + string.Join("\n- ", bad.Take(10)) + "\n" : "");
        File.WriteAllText(args[0], t); Console.WriteLine(t); foreach (var q in why.OrderByDescending(q => q.Value).Take(14)) Console.WriteLine(q.Value + " " + q.Key); return 0;
    }
}
