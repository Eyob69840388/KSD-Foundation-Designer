// WP9 (overnight delta): independent acceptance probes for corrective commits (W01 punching scope; W02 RC09 when available).
using System;
using System.Linq;
using System.Text;
using Ksd.Abstractions;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Pipeline;
using Ksd.Integration.Import;

static class Wp9
{
    static CheckStatus Rc06(F01ColumnFootingModel m, out string reason)
    {
        var g = m.Design()[ConcentricPunching.CheckId]!.Governing; reason = g.Result.Reason ?? ""; return g.Result.Status;
    }

    public static void Run(StringBuilder md, Action<string, string, double, double, double, string> row, Action<string, string, string> obs)
    {
        md.AppendLine(); md.AppendLine("## WP9-W01. Punching scope gate at the column–slab interface (expected outcomes are the auditor's)"); md.AppendLine();
        md.AppendLine("| ID | Case | Expected | Engine | Verdict | Reason (engine) |"); md.AppendLine("|---|---|---|---|---|---|");
        var c = new Wp1.Case("W01", 3, 3, 0.6, 0.4, 0.4, 1.5, 16, 150, 30, 2100, 1.35);
        void Case(string id, string what, F01ColumnFootingModel m, CheckStatus expect)
        {
            var s = Rc06(m, out var why);
            bool ok = expect == CheckStatus.Blocked ? s == CheckStatus.Blocked : s != CheckStatus.Blocked;
            md.AppendLine($"| {id} | {what} | {(expect == CheckStatus.Blocked ? "BLOCKED" : "evaluated (not BLOCKED)")} | {s} | **{(ok ? "MET" : "NOT MET")}** | {why.Replace("|", "/")} |");
        }
        Case("W01-1", "M_y = 1e-7 kN·m at the slab top, no H (below the TOL-T01 floor 1e-6)", Wp1.Build(c, 0.6, 0, 1e-7), CheckStatus.Pass);
        Case("W01-2", "M_y = 1e-3 kN·m at the slab top, no H (above the floor)", Wp1.Build(c, 0.6, 0, 1e-3), CheckStatus.Blocked);
        Case("W01-3", "M_x = 45 at the slab top, H_y = 75 → base M_x = 0 (cancelled)", Wp1.Build(c, 0.6, 0, 0, 75, 45), CheckStatus.Blocked);
        Case("W01-4", "Action at the founding plane (z = 0): H_x = 75 only, base M_y = 0; slab-top moment −h·H_x = −45", Wp1.Build(c, 0, 75, 0), CheckStatus.Blocked);
        Case("W01-5", "Pure N at the slab top (concentric control)", Wp1.Build(c, 0.6), CheckStatus.Pass);
        Case("W01-6", "Pure N at the founding plane (concentric control)", Wp1.Build(c, 0), CheckStatus.Pass);

        // import route: rotated plan (30°), support 0.6 m above founding level, reactions cancelling at the base
        foreach (var (id, f1, m2, expect) in new[] { ("W01-7", -75.0, 45.0, CheckStatus.Blocked), ("W01-8", 0.0, 0.0, CheckStatus.Pass) })
        {
            var ident = new SourceIdentity("ETABS", "22.7.0", 22.7, "audit.EDB", true, "kN_m_C", DateTime.UtcNow);
            var sup = new SourceSupport("S1", 10, 20, 0.6, new[] { true, true, true, true, true, true }, false);
            var snap = new ReactionSnapshot(ident, "audit", new[] { sup }, new[] { new SourceCombination("ULS1", SourceComboType.LinearAdditive, "0") },
                new[] { new SourceReactionRow("S1", "ULS1", "", null, f1, 0, 2100, 0, m2, 0) }, DateTime.UtcNow) { Origin = "simulated" };
            var m = Wp1.Build(c, 0.6);
            var def = new FootingSourceDefinition { FootingRef = "F1", Type = FoundationType.F01, SupportNames = new[] { "S1" }, CentreX = 10, CentreY = 20, FoundingLevelZ = 0, PlanRotationRad = Math.PI / 6, Template = m.Combinations[1].Input };
            var imp = ReactionImport.Map(snap, def, new[] { new CombinationMapping("ULS1", DesignSituation.ULS, 1.35, 1, 1, "auditor") });
            m.Combinations = new[] { m.Combinations[0], imp.Combinations.Single() };
            var a = imp.ActionsAtBase["ULS1"];
            Case(id, $"Imported: reaction F1 {f1}, M2 {m2} at z 0.6, plan rotation 30°; base M = ({a.M.KNm.X:0.###}, {a.M.KNm.Y:0.###})", m, expect);
        }
    }
}
