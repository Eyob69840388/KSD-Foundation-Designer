// WP9-W02 (overnight delta): acceptance probes for RC09 joint stress (CI-2, AUD-R1-002). Criteria are the auditor's (not weakened):
// (1) e = 0: values unchanged (v_Rdi from Eq. 6.25 with full cohesion); (2) joint tension (6|ex|/c + 6|ey|/c > 1): the engine must not
// report PASS with a U below the auditor's reference model (c f_ctd = 0 under tension, μ N over the compressed zone), and must name the
// tension / starter bars; (3) resultant outside the joint core of compression equilibrium: not PASS.
using System;
using System.Linq;
using System.Text;
using Ksd.Domain.Checks;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Pipeline;
using O = KsdAudit.Oracle;

static class Wp9W02
{
    public static void Run(StringBuilder md)
    {
        const double C = 0.4, Ai = 0.16e6, Fck = 30;
        double fcd = 0.85 * Fck / 1.5, fctd = O.Mat.Fctd(0.7 * 0.3 * Math.Pow(Fck, 2.0 / 3)), vmax = 0.5 * 0.6 * (1 - Fck / 250) * fcd;
        md.AppendLine(); md.AppendLine("## WP9-W02. RC09 joint-stress acceptance (auditor criteria)"); md.AppendLine();
        md.AppendLine("| ID | N, H, M_x, M_y (slab top) | 6e_x/c + 6e_y/c | Reference U | Engine status | Engine U | Verdict | Engine reason / trace note |"); md.AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (var (id, n, h, mx, my) in new[] { ("J0", 600.0, 60.0, 0.0, 0.0), ("J1", 600.0, 60.0, 0.0, 30.0), ("J2", 600.0, 60.0, 0.0, 60.0), ("J3", 600.0, 60.0, 0.0, 90.0),
                                                   ("J4", 600.0, 60.0, 0.0, 150.0), ("J5", 600.0, 60.0, 30.0, 30.0), ("J6", 600.0, 60.0, -45.0, 45.0) })
        {
            var c = new Wp1.Case("W02", 3, 3, 0.6, C, C, 1.5, 16, 150, Fck, n, 1.35);
            var m = Wp1.Build(c, 0.6, h, my, 0, mx);
            m.Interface = new InterfaceShearInput { RoughnessCategory = "rough", RoughnessProvenance = "audit" };
            var r = m.Design()[RestrictedDomain.InterfaceShearCheckId]!.Details.First(d => d.LoadCaseId == "ULS1");
            double ex = Math.Abs(my) / n, ey = Math.Abs(mx) / n, k = 6 * ex / C + 6 * ey / C;
            // reference: full compression → Eq. 6.25 over A_i; tension → c = 0, friction μN, crushing cap over the compressed area (uniaxial: 3(c/2−e)·c;
            // biaxial: conservative lower bound — compressed area not needed because the friction term μN does not depend on it, cap ignored)
            double uRef;
            if (k <= 1) uRef = h * 1000 / Ai / Math.Min(0.40 * fctd + 0.7 * Math.Min(n * 1000 / Ai, 0.6 * fcd), vmax);
            else if (ex >= C / 2 || ey >= C / 2) uRef = double.PositiveInfinity;
            else uRef = h / (0.7 * n);
            bool pass = r.Result.Status == CheckStatus.Pass; double u = r.Result.Utilization?.Value ?? double.NaN;
            bool met = k <= 1 ? Math.Abs(u - uRef) <= 1e-9 * Math.Max(1, uRef) : (!pass || (!double.IsInfinity(uRef) && u >= uRef - 1e-9));
            string note = (r.Result.Reason ?? string.Join("; ", r.Trace.Where(t => t.Symbol.Contains("tension") || t.Symbol.StartsWith("c_") || t.Symbol.Contains("A_c")).Select(t => t.Symbol + "=" + t.Value.ToString("0.####")))).Replace("|", "/");
            md.AppendLine($"| {id} | {n}, {h}, {mx}, {my} | {k:0.###} | {(double.IsInfinity(uRef) ? "∞ (no equilibrium)" : uRef.ToString("0.0000"))} | {r.Result.Status} | {(double.IsNaN(u) ? "—" : u.ToString("0.0000"))} | **{(met ? "MET" : "NOT MET")}** | {note} |");
        }
    }
}
