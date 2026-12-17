// W07 (opt-in γ_G,inf on the GT02 resistance side) vs independent statics. Needs a commit >= 88d01ed.
using System;
using System.Text;
using Ksd.Engineering.Geotechnical;

static class W07Fav
{
    public static void Run(StringBuilder md)
    {
        md.AppendLine(); md.AppendLine("## W07 opt-in γ_G,inf on GT02 (H = (60, 80) kN, N 1500, γ_G 1.35, tan δ 0.4)"); md.AppendLine();
        md.AppendLine("| γ_G,inf | Oracle U | Engine U | rel. diff | Result | Engine status |"); md.AppendLine("|---|---|---|---|---|---|");
        var c = new Wp1.Case("GT02", 3, 3, 0.6, 0.4, 0.4, 1.5, 16, 150, 30, 1500, 1.35);
        double Wc = 25 * 3 * 3 * 0.6, Wb = 18 * (1.5 - 0.6) * (9 - 0.16);           // stem = column footprint (pipeline WithSupportStem)
        foreach (var g in new double?[] { null, 1.35, 1.0, 0.9, 0.0 })
        {
            var m = Wp1.Build(c, 0, 60, 0, 80, 0);
            m.Combinations[1].Input.FavourablePermanentFactor = g;
            var r = m.Design()[GeotechnicalChecks.Sliding]!.Governing;
            double V = 1500 + 1.35 * (Wc + Wb) - (g is double gi ? (1.35 - gi) * (Wc + Wb) : 0), uo = 100 / (V * 0.4);
            double ue = r.Result.Utilization?.Value ?? double.NaN, rel = Math.Abs(ue - uo) / uo;
            md.AppendLine($"| {(g?.ToString() ?? "null (default)")} | {uo:0.0000000000} | {ue:0.0000000000} | {rel:0.0E+0} | **{(rel <= 1e-9 ? "PASS" : "FAIL")}** | {r.Result.Status} |");
        }
        md.AppendLine(); md.AppendLine("Rejection control: γ_G,inf = 1.5 (> γ_G) must not be evaluated:");
        var mb = Wp1.Build(c, 0, 60, 0, 80, 0); mb.Combinations[1].Input.FavourablePermanentFactor = 1.5;
        var rb = mb.Design()[GeotechnicalChecks.Sliding]!.Governing;
        md.AppendLine($"- engine status {rb.Result.Status}; reason: {rb.Result.Reason}");
    }
}
