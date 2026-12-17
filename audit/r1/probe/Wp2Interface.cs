// WP2 (overnight): RC09 column–footing interface shear (CES 149 §6.2.5) — engine formula check, moment insensitivity,
// starter-steel term, and an auditor reference model for joints with tension (interpretation, labelled as such).
using System;
using System.Linq;
using System.Text;
using Ksd.Domain.Checks;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Pipeline;
using O = KsdAudit.Oracle;

static class Wp2
{
    const double C = 0.4, Ai = 0.16e6, Fck = 30;

    static CalculationRecord Rc09(double n, double h, double m, double? asCross)
    {
        var c = new Wp1.Case("RC09", 3, 3, 0.6, C, C, 1.5, 16, 150, Fck, n, 1.35);
        var model = Wp1.Build(c, 0.6, h, m);
        model.Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "audit", CrossingSteelAreaMm2 = asCross };
        var r = model.Design();
        return r[RestrictedDomain.InterfaceShearCheckId]!.Details.First(d => d.LoadCaseId == "ULS1");
    }

    public static void Run(StringBuilder md, Action<string, string, double, double, double, string> row, Action<string, string, string> obs)
    {
        double fcd = 0.85 * Fck / 1.5, fctd = O.Mat.Fctd(0.7 * 0.3 * Math.Pow(Fck, 2.0 / 3)), fyd = O.Mat.Fyd();
        double vmax = 0.5 * 0.6 * (1 - Fck / 250) * fcd;
        md.AppendLine(); md.AppendLine("## WP2-A. RC09 engine formula (Eq. 6.25, α = 90°), TEST-ONLY c = 0.40, μ = 0.70 (rough)"); md.AppendLine();
        md.AppendLine("| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |"); md.AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (var (id, n, h, As) in new[] { ("F1", 300.0, 60.0, (double?)null), ("F2", 300.0, 60.0, 1608.5), ("F3", 3000.0, 150.0, null), ("F4", 120.0, 90.0, 804.2) })
        {
            var r = Rc09(n, h, 0, As);
            double sn = Math.Min(n * 1000 / Ai, 0.6 * fcd), rho = (As ?? 0) / Ai;
            double v = Math.Min(0.40 * fctd + 0.7 * sn + rho * fyd * 0.7, vmax);
            row("WP2-" + id, $"v_Rdi, N {n}, H {h}, A_s {As?.ToString() ?? "—"} mm²", v, r.Value("v_Rdi"), 1e-9, $"engine {r.Result.Status}, U {r.Result.Utilization?.Value:0.0000}");
        }

        md.AppendLine(); md.AppendLine("## WP2-B. Engine RC09 sensitivity to the column moment (N = 600 kN, H = 60 kN at the slab top, c = 0.4 m)"); md.AppendLine();
        md.AppendLine("Auditor reference model (an **interpretation** of §6.2.5(1), not a code-mandated algorithm): linear compression-only joint stress; for e = M/N > c/6 part of the joint is in tension, so c·f_ctd = 0 (§6.2.5(1): \"when σ_n is tensile c f_ctd should be taken as 0\"); friction μ·N acts on the compressed zone; no starter steel declared. Resistance as a force: V_Rdi = c f_ctd A_i (only when e ≤ c/6) + μ N, capped at 0.5 ν f_cd × compressed area.");
        md.AppendLine();
        md.AppendLine("| ID | M (kN·m) | e/c | Engine status | Engine U | Reference-model U | Note |"); md.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var m in new[] { 0.0, 20, 40, 60, 90, 120, 150, 200 })
        {
            // action at slab top (z = 0.6): column moment at the joint = m (no H-lever at the joint itself)
            var r = Rc09(600, 60, m, null);
            double n = 600, e = m / n, ac = e <= C / 6 ? C * C : Math.Max(0, 3 * (C / 2 - e)) * C;
            double vr = ac <= 0 ? 0 : Math.Min((e <= C / 6 ? 0.40 * fctd * Ai : 0) / 1000 + 0.7 * n, vmax * ac * 1000);
            double uRef = ac <= 0 ? double.PositiveInfinity : 60 / vr;
            string note = e >= C / 2 ? "resultant outside the joint: no compression-only equilibrium" : e > C / 6 ? "partial joint tension" : "joint fully compressed";
            md.AppendLine($"| WP2-M{m} | {m} | {e / C:0.###} | {r.Result.Status} | {r.Result.Utilization?.Value:0.0000} | {(double.IsInfinity(uRef) ? "∞ (BLOCK)" : uRef.ToString("0.0000"))} | {note} |");
        }
        obs("WP2-B", "conclusion", "Engine U is constant (0.1216) for every M: the moment does not enter RC09. Reference model: U = 0.1429 (x1.18) at e = c/4 and 0.2228 (x1.83) at e = 0.375c; for e >= c/2 no compression-only joint equilibrium exists, yet the engine still reports PASS.");

        md.AppendLine(); md.AppendLine("## WP2-C. Normal force basis (§6.2.5(1): minimum normal force acting simultaneously with the shear)"); md.AppendLine();
        md.AppendLine("| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |"); md.AppendLine("|---|---|---|---|---|---|---|---|");
        {
            var r = Rc09(1000, 150, 0, null);
            double sn135 = 1000 * 1000 / Ai, snInf = 1000 / 1.35 * 1000 / Ai;   // same G-only column load with γ_G,inf = 1.0
            double v135 = Math.Min(0.40 * fctd + 0.7 * Math.Min(sn135, 0.6 * fcd), vmax), vInf = Math.Min(0.40 * fctd + 0.7 * Math.Min(snInf, 0.6 * fcd), vmax);
            row("WP2-C1", "v_Rdi with σ_n from the γ_G = 1.35 combination (engine basis)", v135, r.Value("v_Rdi"), 1e-9, "");
            obs("WP2-C2", "v_Rdi with σ_n from γ_G,inf = 1.0 on the same permanent column load (hypothesis: governing companion)",
                $"{vInf:0.0000} MPa → U {150e3 / Ai / vInf:0.0000} vs engine {r.Result.Utilization?.Value:0.0000} ({(150e3 / Ai / vInf) / (r.Result.Utilization?.Value ?? 1) - 1:P1} higher); the engine has no minimum-N basis (AUD-R1-005 family)");
        }
    }
}
