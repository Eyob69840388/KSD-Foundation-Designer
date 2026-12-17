// W04 candidate (inactive) vs independent oracle: Eq. 6.51 with W1(a), Table 6.1 k (independent interpolation), linear biaxial sum (EP-4).
using System;
using System.IO;
using System.Linq;
using System.Text;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Loads;
using O = KsdAudit.Oracle;

static class P
{
    static double KTab(double r) => r <= 0.5 ? 0.45 : r <= 1 ? 0.45 + (r - 0.5) / 0.5 * 0.15 : r <= 2 ? 0.6 + (r - 1) * 0.1 : r <= 3 ? 0.7 + (r - 2) * 0.1 : 0.8;
    static double W1(double c1, double c2, double a) => c1 * c1 / 2 + c1 * c2 + 2 * c2 * a + 4 * a * a + Math.PI * a * c1;
    static (double A, double U) Oracle(Wp1.Case c, double mx, double my, int n = 200000)
    {
        var o = Wp1.Oracle(c); double bestA = 0, bestU = double.NegativeInfinity;
        for (int i = 1; i <= n; i++)
        {
            double a = 2 * o.d * i / n, A = c.Cx * c.Cy + 2 * (c.Cx + c.Cy) * a + Math.PI * a * a, u = 2 * (c.Cx + c.Cy) + 2 * Math.PI * a;
            double vred = c.N - (o.up * A - o.wo * (A - o.stem));
            double beta = 1 + KTab(c.Cx / c.Cy) * Math.Abs(my) * u / (vred * W1(c.Cx, c.Cy, a)) + KTab(c.Cy / c.Cx) * Math.Abs(mx) * u / (vred * W1(c.Cy, c.Cx, a));
            double U = beta * vred / (u * o.d) / 1000 / (o.vBase * 2 * o.d / a);
            if (U > bestU) { bestU = U; bestA = a; }
        }
        return (bestA, bestU);
    }
    // the pipeline adds the column footprint as the stem (FootingPipeline.WithSupportStem, internal); same here, independently
    static FoundationLoadInput Stemmed(FoundationLoadInput i, Wp1.Case c) { i.Stem ??= new StemFootprint(Ksd.Domain.Units.Length.Metres(c.Cx), Ksd.Domain.Units.Length.Metres(c.Cy), Ksd.Domain.Units.Length.Metres(0), Ksd.Domain.Units.Length.Metres(0)); return i; }
    static int Main(string[] args)
    {
        var md = new StringBuilder(); int pass = 0, fail = 0, oos = 0;
        md.AppendLine("| Case | M_x, M_y (slab top) | Oracle a* | Oracle U | Candidate a* | Candidate U | rel. diff | Result |"); md.AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (var c0 in Wp1.Cases())
        {
            var c = c0 with { };
            if (double.IsNaN(Wp1.Oracle(c).U)) continue;
            foreach (var (fmx, fmy) in new[] { (0.0, 1.0), (1.0, 0.0), (0.7, 0.7), (0.3, -1.0) })
            {
                double m = c.N * Math.Min(c.L, c.B) / 30, mx = fmx * m, my = fmy * m;
                var model = Wp1.Build(c, c.H, 0, my, 0, mx);
                var l = FoundationLoadAccounting.Evaluate(Stemmed(model.Combinations[1].Input, c));
                var lay = Detailing.WithActualArrangement(model.Layout, model.L, model.B) ?? model.Layout;
                var r = EccentricPunchingCandidate.Evaluate(l, model.Support(), lay.ToSlabReinforcement(), model.Fck, model.Profile);
                if (!r.InScope) { oos++; md.AppendLine($"| {c.Id} | {mx:0.#}, {my:0.#} | | | | out of scope | | {r.OutOfScopeReason} |"); continue; }
                var o = Oracle(c, mx, my);
                double rel = Math.Abs(r.U - o.U) / o.U; bool ok = rel <= 1e-4;
                if (ok) pass++; else fail++;
                md.AppendLine($"| {c.Id} | {mx:0.#}, {my:0.#} | {o.A:0.0000} | {o.U:0.000000} | {r.AStar:0.0000} | {r.U:0.000000} | {rel:0.0E+0} | **{(ok ? "PASS" : "FAIL")}** |");
            }
        }
        md.Insert(0, $"# W04 eccentric punching candidate vs independent oracle\n\n**Totals:** {pass} agree, {fail} disagree, {oos} out of scope.\n\n");
        md.AppendLine(); md.AppendLine("## M = 0 control: candidate vs engine RC06 vs oracle (concentric)"); md.AppendLine();
        md.AppendLine("| Case | Oracle U | RC06 U | Candidate U | Candidate V_Ed,red | Engine column load | Case N |"); md.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var c in Wp1.Cases().Where(x => !double.IsNaN(Wp1.Oracle(x).U)).Take(6))
        {
            foreach (var z in new[] { 0.0, c.H })
            {
                var model = Wp1.Build(c, z); var l = FoundationLoadAccounting.Evaluate(Stemmed(model.Combinations[1].Input, c));
                var lay = Detailing.WithActualArrangement(model.Layout, model.L, model.B) ?? model.Layout;
                var r = EccentricPunchingCandidate.Evaluate(l, model.Support(), lay.ToSlabReinforcement(), model.Fck, model.Profile);
                var g = ConcentricPunching.Evaluate(l, model.Support(), lay.ToSlabReinforcement(), model.Fck, model.Profile).Punching;
                md.AppendLine($"| {c.Id} z={z} | {Wp1.Oracle(c).U:0.000000} | {g.Result.Utilization?.Value:0.000000} | {r.U:0.000000} | {r.VEdRed:0.###} | {l.ColumnLoadKN:0.###} | {c.N} |");
            }
        }
        W07Fav.Run(md);
        File.WriteAllText(args[0], md.ToString()); Console.WriteLine($"{pass} {fail} {oos}"); return 0;
    }
}
