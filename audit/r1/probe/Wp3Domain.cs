// WP3 (overnight): sign consistency of M_x / M_y against offset loads, and the analytical (rigid-base) domain of sample geometries.
using System;
using System.Linq;
using System.Text;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Pipeline;
using Ksd.Engineering.Geotechnical;

static class Wp3
{
    public static void Run(StringBuilder md, Action<string, string, double, double, double, string> row, Action<string, string, string> obs)
    {
        md.AppendLine(); md.AppendLine("## WP3-A. Moment sign convention: offset vertical load vs the equivalent couple at the centroid"); md.AppendLine();
        md.AppendLine("Statics: a downward load P at (x0, y0) equals P at the origin with M_x = −P·y0 and M_y = +P·x0 (right-hand rule, z up). Expected first moments of the contact pressure: Q_x = ∫x q = P·x0 (+ self-weight term 0), Q_y = ∫y q = P·y0.");
        md.AppendLine(); md.AppendLine("| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |"); md.AppendLine("|---|---|---|---|---|---|---|---|");
        var c = new Wp1.Case("SIGN", 3, 3, 0.6, 0.4, 0.4, 1.5, 16, 150, 30, 1500, 1.35);
        foreach (var (id, x0, y0) in new[] { ("Y+", 0.0, 0.3), ("X+", 0.3, 0.0), ("XY", 0.2, -0.25) })
        {
            // (a) couple at the origin
            var ma = Wp1.Build(c, 0, 0, 1500 * x0, 0, -1500 * y0).Design();
            var la = ma.Loads.Single(l => l.LoadCaseId == "ULS1");
            // (b) load applied at the offset point (same footing, column footprint still centred)
            var mb = Wp1.Build(c);
            mb.Combinations = mb.Combinations.Select(f => f.Situation != DesignSituation.ULS ? f : Retarget(f, x0, y0)).ToArray();
            var lb = mb.Design().Loads.Single(l => l.LoadCaseId == "ULS1");
            row($"WP3-{id}-Qx", $"Q_x (couple M_x = {-1500 * y0}, M_y = {1500 * x0})", 1500 * x0, la.ContactInput!.Qx.KilonewtonMetre, 1e-9, "");
            row($"WP3-{id}-Qy", "Q_y (couple)", 1500 * y0, la.ContactInput.Qy.KilonewtonMetre, 1e-9, "");
            row($"WP3-{id}-Qy'", $"Q_y (offset load at ({x0}, {y0}))", 1500 * y0, lb.ContactInput!.Qy.KilonewtonMetre, 1e-9, "");
            row($"WP3-{id}-Qx'", "Q_x (offset load)", 1500 * x0, lb.ContactInput.Qx.KilonewtonMetre, 1e-9, "");
        }

        md.AppendLine(); md.AppendLine("## WP3-B. Rigid-base domain indicators for the WP1 sample geometries (no engine gate exists)"); md.AppendLine();
        md.AppendLine("Indicator only (auditor recommendation, not a code clause): cantilever projection a_max / h. A common practice limit for treating a pad footing as rigid with a linear contact pressure is a/h ≤ 2 (no CES clause; gate 5 is open). The engine applies the rigid model to every geometry.");
        md.AppendLine(); md.AppendLine("| Case | L × B (m) | h (m) | c (m) | a_max/h |"); md.AppendLine("|---|---|---|---|---|");
        int over = 0, n = 0;
        foreach (var w in Wp1.Cases())
        {
            double a = Math.Max((w.L - w.Cx) / 2, (w.B - w.Cy) / 2), r = a / w.H; n++; if (r > 2) over++;
            md.AppendLine($"| {w.Id} | {w.L:0.###} × {w.B:0.###} | {w.H} | {w.Cx}×{w.Cy} | {r:0.00}{(r > 2 ? " **> 2**" : "")} |");
        }
        obs("WP3-B", "summary", $"{over} of {n} sample geometries have a/h > 2; all are designed with the rigid-base pressure without warning.");
    }

    static FootingCombination Retarget(FootingCombination f, double x0, double y0)
    {
        var i = f.Input; var a = i.StructuralAction;
        i.StructuralAction = new PointAction(new Point3(x0, y0, a.At.M.Z), a.F, a.M, a.SourceId);
        return f;
    }
}
