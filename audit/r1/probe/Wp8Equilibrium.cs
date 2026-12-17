// WP8 (overnight): AC01 EQU overturning / UPL uplift and GT02 sliding with biaxial H — independent statics vs engine.
using System;
using System.Linq;
using System.Text;
using Ksd.Domain.Checks;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Pipeline;

static class Wp8
{
    public static void Run(StringBuilder md, Action<string, string, double, double, double, string> row, Action<string, string, string> obs)
    {
        md.AppendLine(); md.AppendLine("## WP8. EQU overturning, UPL uplift (EQU combination, γ_G = 0.9) and GT02 with biaxial H"); md.AppendLine();
        md.AppendLine("Fixture: row 8.8 geometry (3 × 3 × 0.6 m, c 0.4, D_f 1.5, γ_c 25, γ_s 18); W_c = 135 kN, W_b = 143.208 kN (stem-deducted), both at the centroid. Action at the slab top (z = 0.6 m).");
        md.AppendLine(); md.AppendLine("| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |"); md.AppendLine("|---|---|---|---|---|---|---|---|");
        const double W = 135 + 143.208, g = 0.9, half = 1.5, zt = 0.6;
        foreach (var (id, N, Hx, Hy, My, Mx) in new[] { ("E1", 1000.0, 100.0, 0.0, 200.0, 0.0), ("E2", 600.0, 80.0, -120.0, 300.0, 250.0), ("E3", 300.0, 150.0, 0.0, 500.0, 0.0) })
        {
            var m = EquModel(id, N, Hx, Hy, My, Mx, g);
            var recs = m.Design()[GeotechnicalChecks.Overturning]!.Details.ToList();
            double stbV = (N + g * W) * half;
            // base moments about the centroid from the slab-top action: My_b = My + zt·Hx ; Mx_b = Mx − zt·Hy
            double MyB = My + zt * Hx, MxB = Mx - zt * Hy;
            foreach (var (edge, over) in new[] { ("edge x = +L/2", MyB), ("edge x = −L/2", -MyB), ("edge y = +B/2", -MxB), ("edge y = −B/2", MxB) })
            {
                double dst = Math.Max(0, over), stb = stbV + Math.Max(0, -over);
                var r = recs.First(x => x.Location.EndsWith(edge));
                row($"WP8-{id}-{edge.Substring(5, 1) + (edge.Contains("+") ? "+" : "-")}", $"{id} N {N}, H ({Hx}, {Hy}), M ({Mx}, {My}) at top: E_dst/E_stb about {edge}", dst / stb, r.Result.Utilization?.Value ?? double.NaN, 1e-9, $"engine {r.Result.Status}");
            }
        }
        foreach (var (id, T) in new[] { ("U1", 200.0), ("U2", 300.0) })
        {
            var m = EquModel(id, -T, 0, 0, 0, 0, g);
            var r = m.Design()[GeotechnicalChecks.Uplift]!.Governing;
            row($"WP8-{id}", $"UPL: column tension {T} kN, γ_G,stb 0.9: V_dst/G_stb", T / (g * W), r.Result.Utilization?.Value ?? double.NaN, 1e-9, $"engine {r.Result.Status}");
        }
        {
            var c = new Wp1.Case("GT02", 3, 3, 0.6, 0.4, 0.4, 1.5, 16, 150, 30, 1500, 1.35);
            var m = Wp1.Build(c, 0, 60, 0, 80, 0);
            var r = m.Design()[GeotechnicalChecks.Sliding]!.Governing;
            double V = 1500 + 1.35 * W;
            row("WP8-S1", "GT02 with H = (60, 80) kN: |H|/(V' tan δ), tan δ 0.4", 100 / (V * 0.4), r.Result.Utilization?.Value ?? double.NaN, 1e-9, $"engine {r.Result.Status}");
        }
    }

    static F01ColumnFootingModel EquModel(string id, double N, double Hx, double Hy, double My, double Mx, double g)
    {
        var c = new Wp1.Case(id, 3, 3, 0.6, 0.4, 0.4, 1.5, 16, 150, 30, Math.Abs(N), 1.35);
        var m = Wp1.Build(c, 0.6, Hx, My, Hy, Mx);
        var u = m.Combinations[1].Input;
        u.PermanentFactor = g;
        if (N < 0) u.StructuralAction = new Ksd.Engineering.Actions.PointAction(u.StructuralAction.At,
            new Ksd.Engineering.Actions.ForceVector(Hx, Hy, -N), u.StructuralAction.M, u.StructuralAction.SourceId);
        m.Combinations = new[] { m.Combinations[0], new FootingCombination(u, DesignSituation.EQU) };
        return m;
    }
}
