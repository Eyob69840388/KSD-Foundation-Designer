using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Tolerances;
using Ksd.Domain.Units;
using Ksd.Engineering.Pipeline;

namespace Ksd.Engineering.Optimization
{
    /// <summary>A sized footing offered for grouping: its model (own loads, soil, support, levels), preferences and individual result.</summary>
    public sealed class GroupingMember
    {
        public GroupingMember(FootingModuleModel model, SizingPreferences preferences, SizingResult individual, PlanPlacement? placement = null)
        {
            Model = model ?? throw new ArgumentNullException(nameof(model));
            Preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
            Individual = individual ?? throw new ArgumentNullException(nameof(individual));
            Placement = placement;
        }

        public string Ref => Model.FootingRef;
        public FootingModuleModel Model { get; }
        public SizingPreferences Preferences { get; }
        public SizingResult Individual { get; }
        public PlanPlacement? Placement { get; }
    }

    /// <summary>Grouping preferences (ALG-C35). Dimension tolerances 200/200/100 mm and the 10 % material-increase preference are editable.</summary>
    public sealed class GroupingPreferences
    {
        public double ToleranceLMm { get; set; } = 200;
        public double ToleranceBMm { get; set; } = 200;
        public double ToleranceThicknessMm { get; set; } = 100;
        /// <summary>Maximum increase of the objective's material metric against the individual baseline (initially 10 %).</summary>
        public double MaxMaterialIncrease { get; set; } = 0.10;
        /// <summary>Pipeline evaluation budget per group search.</summary>
        public int MaxEvaluations { get; set; } = 20000;
    }

    public enum GroupStatus { Accepted, Single, RejectedMaterialIncrease, RejectedEngineeringFailure, RejectedBlocked, RejectedConflict, SearchIncomplete }

    /// <summary>Governing member, combination and location for one check over the group.</summary>
    public sealed class GroupGoverning
    {
        public string CheckId { get; internal set; } = "";
        public string MemberRef { get; internal set; } = "";
        public string LoadCase { get; internal set; } = "";
        public string Location { get; internal set; } = "";
        public CheckStatus ComputedStatus { get; internal set; }
        public double? Utilization { get; internal set; }
    }

    public sealed class MemberQuantities
    {
        public string MemberRef { get; internal set; } = "";
        public double IndividualConcreteM3 { get; internal set; }
        public double IndividualSteelKg { get; internal set; }
        public double GroupedConcreteM3 { get; internal set; }
        public double GroupedSteelKg { get; internal set; }
        public CandidateClass GroupedClass { get; internal set; }
    }

    public sealed class FootingGroup
    {
        public string Id { get; internal set; } = "";
        public IReadOnlyList<string> MemberRefs { get; internal set; } = Array.Empty<string>();
        public GroupStatus Status { get; internal set; }
        /// <summary>Common candidate (geometry and reinforcement), when one was found.</summary>
        public SizingCandidate? Common { get; internal set; }
        public bool OptimalityEstablished { get; internal set; }
        public IReadOnlyList<MemberQuantities> Quantities { get; internal set; } = Array.Empty<MemberQuantities>();
        public double ConcreteIncrease { get; internal set; }
        public double SteelIncrease { get; internal set; }
        /// <summary>Increase of the objective metric (V_c, M_s or J) used for the acceptance test.</summary>
        public double ObjectiveIncrease { get; internal set; }
        public IReadOnlyList<GroupGoverning> Governing { get; internal set; } = Array.Empty<GroupGoverning>();
        public IReadOnlyList<string> Messages { get; internal set; } = Array.Empty<string>();
    }

    public sealed class GroupingResult
    {
        public IReadOnlyList<FootingGroup> Groups { get; internal set; } = Array.Empty<FootingGroup>();
        /// <summary>Members without a feasible individual design (blocked, failed or invalid), kept out of every group with the reason.</summary>
        public IReadOnlyDictionary<string, string> Excluded { get; internal set; } = new Dictionary<string, string>();
        internal IReadOnlyList<GroupingMember> Members { get; set; } = Array.Empty<GroupingMember>();
        /// <summary>References of every member offered for grouping (grouped or excluded).</summary>
        public IReadOnlyList<string> MemberRefs => Members.Select(m => m.Ref).ToArray();
        internal GroupingPreferences Preferences { get; set; } = new GroupingPreferences();
    }

    /// <summary>
    /// Post-design grouping (ALG-C35). Recommendation by dimension similarity of the individual optima (L, B, h within the tolerances),
    /// same foundation type, concrete grade, cover, outer layer and top layer; never by axial load, area or utilization alone. Each group's
    /// common candidate is searched over the intersection of the member domains and re-verified for every member under all of its own
    /// combinations (the largest individual footing is not assumed to work). Merge metric against the original individual baseline,
    /// with concrete and steel reported separately. Merge and split re-optimize the affected groups.
    /// </summary>
    public static class FootingGrouper
    {
        public static GroupingResult Group(IReadOnlyList<GroupingMember> members, GroupingPreferences gp) => Group(members, gp, CancellationToken.None);

        public static GroupingResult Group(IReadOnlyList<GroupingMember> members, GroupingPreferences gp, CancellationToken ct)
        {
            if (members == null || gp == null) throw new ArgumentNullException();
            if (members.Select(m => m.Ref).Distinct(StringComparer.Ordinal).Count() != members.Count) throw new ArgumentException("Member references must be unique.");
            var excluded = new Dictionary<string, string>(StringComparer.Ordinal);
            var eligible = new List<GroupingMember>();
            foreach (var m in members.OrderBy(x => x.Ref, StringComparer.Ordinal))
            {
                var b = m.Individual.Best;
                if (b == null) excluded[m.Ref] = "No feasible individual design: " + m.Individual.Outcome + (m.Individual.Messages.Count > 0 ? " (" + m.Individual.Messages[0] + ")" : "");
                else if (!m.Model.ImportComplete) excluded[m.Ref] = "Incomplete reaction import: cannot be grouped until complete.";
                else eligible.Add(m);
            }
            var groups = new List<FootingGroup>();
            var left = eligible.OrderByDescending(m => m.Individual.Best!.LMm).ThenByDescending(m => m.Individual.Best!.BMm)
                .ThenByDescending(m => m.Individual.Best!.ThicknessMm).ThenBy(m => m.Ref, StringComparer.Ordinal).ToList();
            int k = 1;
            while (left.Count > 0)
            {
                var seed = left[0];
                var cluster = left.Where(m => Compatible(seed, m) && Similar(seed.Individual.Best!, m.Individual.Best!, gp)).ToList();
                foreach (var m in cluster) left.Remove(m);
                ct.ThrowIfCancellationRequested();
                groups.Add(Evaluate($"G{k++:00}", cluster, gp, ct));
            }
            return new GroupingResult { Groups = groups, Excluded = excluded, Members = members, Preferences = gp };
        }

        /// <summary>Manual merge of two groups; the merged group is re-optimized and re-verified.</summary>
        public static GroupingResult Merge(GroupingResult r, string groupA, string groupB)
        {
            var a = r.Groups.Single(g => g.Id == groupA); var b = r.Groups.Single(g => g.Id == groupB);
            var refs = a.MemberRefs.Concat(b.MemberRefs).ToArray();
            var ms = r.Members.Where(m => refs.Contains(m.Ref)).ToList();
            var incompatible = ms.Where(m => !Compatible(ms[0], m)).Select(m => m.Ref).ToArray();
            FootingGroup merged;
            if (incompatible.Length > 0)
                merged = new FootingGroup { Id = groupA, MemberRefs = refs, Status = GroupStatus.RejectedConflict,
                    Messages = new[] { "Members are not compatible (type, concrete grade, cover or layer arrangement): " + string.Join(", ", incompatible) } };
            else merged = Evaluate(groupA, ms, r.Preferences);
            var groups = r.Groups.Where(g => g.Id != groupA && g.Id != groupB).Append(merged).OrderBy(g => g.Id, StringComparer.Ordinal).ToList();
            return new GroupingResult { Groups = groups, Excluded = r.Excluded, Members = r.Members, Preferences = r.Preferences };
        }

        /// <summary>Manual split: the listed members leave the group as a new group; both groups are re-optimized.</summary>
        public static GroupingResult Split(GroupingResult r, string groupId, IReadOnlyList<string> memberRefs)
        {
            var g = r.Groups.Single(x => x.Id == groupId);
            if (memberRefs.Count == 0 || memberRefs.Any(x => !g.MemberRefs.Contains(x)) || memberRefs.Count >= g.MemberRefs.Count)
                throw new ArgumentException("Split members must be a non-empty proper subset of the group.");
            var restRefs = g.MemberRefs.Except(memberRefs).ToArray();
            string newId = "G" + (r.Groups.Select(x => int.TryParse(x.Id.TrimStart('G'), out var n) ? n : 0).DefaultIfEmpty(0).Max() + 1).ToString("00");
            var g1 = Evaluate(groupId, r.Members.Where(m => restRefs.Contains(m.Ref)).ToList(), r.Preferences);
            var g2 = Evaluate(newId, r.Members.Where(m => memberRefs.Contains(m.Ref)).ToList(), r.Preferences);
            var groups = r.Groups.Where(x => x.Id != groupId).Append(g1).Append(g2).OrderBy(x => x.Id, StringComparer.Ordinal).ToList();
            return new GroupingResult { Groups = groups, Excluded = r.Excluded, Members = r.Members, Preferences = r.Preferences };
        }

        private static bool Same(Length a, Length b) => ToleranceRegistry.Compare("TOL-T01", a, b).Outcome == ComparisonOutcome.Within;

        /// <summary>Common reinforcement and material are only meaningful for the same type, concrete grade, cover, outer layer and top layer.</summary>
        internal static bool Compatible(GroupingMember a, GroupingMember b)
        {
            var la = a.Model.Layout; var lb = b.Model.Layout;
            bool topSame = (la.Top == null && lb.Top == null) || (la.Top != null && lb.Top != null && Same(la.Top.Cover, lb.Top.Cover)
                && la.Top.BarsX.DiameterMm == lb.Top.BarsX.DiameterMm && la.Top.BarsX.SpacingMm == lb.Top.BarsX.SpacingMm
                && la.Top.BarsY.DiameterMm == lb.Top.BarsY.DiameterMm && la.Top.BarsY.SpacingMm == lb.Top.BarsY.SpacingMm);
            return a.Model.Type == b.Model.Type && Math.Abs(a.Model.Fck.Megapascal - b.Model.Fck.Megapascal) < 1e-9
                && Same(la.Bottom.Cover, lb.Bottom.Cover) && la.Bottom.Outer == lb.Bottom.Outer && topSame;
        }

        private static bool Similar(SizingCandidate a, SizingCandidate b, GroupingPreferences gp) =>
            Math.Abs(a.LMm - b.LMm) <= gp.ToleranceLMm + 1e-9 && Math.Abs(a.BMm - b.BMm) <= gp.ToleranceBMm + 1e-9 && Math.Abs(a.ThicknessMm - b.ThicknessMm) <= gp.ToleranceThicknessMm + 1e-9;

        /// <summary>Searches the common candidate of a member set and applies the acceptance rules.</summary>
        internal static FootingGroup Evaluate(string id, IReadOnlyList<GroupingMember> ms, GroupingPreferences gp, CancellationToken ct = default)
        {
            var g = new FootingGroup { Id = id, MemberRefs = ms.Select(m => m.Ref).OrderBy(x => x, StringComparer.Ordinal).ToArray() };
            var msgs = new List<string>();
            var pref = Common(ms, gp, msgs);
            var errors = pref.Validate().ToList();
            List<(double L, double B)>? plans = null; List<double>? hs = null;
            foreach (var m in ms)
            {
                var p = FootingSizer.Plans(m.Model, m.Model.Support(), MemberDomain(pref, m.Preferences), errors);
                var h = FootingSizer.Thicknesses(m.Model, MemberDomain(pref, m.Preferences), errors);
                plans = plans == null ? p : plans.Intersect(p).ToList();
                hs = hs == null ? h : hs.Intersect(h).ToList();
            }
            msgs.AddRange(errors);
            if (errors.Count > 0 || plans!.Count == 0 || hs!.Count == 0)
            {
                g.Status = GroupStatus.RejectedConflict;
                if (plans!.Count == 0 || hs!.Count == 0) msgs.Add("Member geometry domains (bounds, locks, supports) do not intersect.");
                g.Messages = msgs; return g;
            }
            // proven floor: a common pair ranked below a member's established individual optimum is infeasible for that member
            var floors = ms.Where(m => m.Individual.OptimalityEstablished && m.Individual.Best != null)
                .Select(m => Quantities.Key(pref, m.Individual.Best!.ConcreteM3, m.Individual.Best!.SteelKg)).ToList();
            (double, double, double)? floor = floors.Count > 0 ? floors.Max() : ((double, double, double)?)null;
            var res = FootingSizer.Search(ms.Select(m => m.Model).ToArray(), pref, plans, hs, new List<string>(), floor, ct, ms.Select(m => m.Preferences.AllowOutsideAnalyticalDomain).ToArray());
            g.OptimalityEstablished = res.OptimalityEstablished;
            msgs.AddRange(res.Messages);
            if (res.Best == null)
            {
                g.Status = res.Outcome == SizingOutcome.Blocked ? GroupStatus.RejectedBlocked
                    : res.Outcome == SizingOutcome.SearchIncomplete ? GroupStatus.SearchIncomplete : GroupStatus.RejectedEngineeringFailure;
                msgs.Add(g.Status == GroupStatus.RejectedBlocked ? "No common candidate could be established: blocked checks."
                    : g.Status == GroupStatus.SearchIncomplete ? "Evaluation budget reached before a common candidate was found: not established either way."
                    : "No common candidate satisfies every member within the search domain (engineering failure).");
                g.Messages = msgs; return g;
            }
            var common = res.Best;
            // re-verify every member with the chosen common candidate (full results retained for the governing table)
            var per = ms.Select(m => FootingSizer.Evaluate(m.Model.WithGeometry(Length.Millimetres(common.LMm), Length.Millimetres(common.BMm), Length.Millimetres(common.ThicknessMm), common.Layout),
                pref, common.LMm, common.BMm, common.ThicknessMm, common.Layout, common.ConcreteM3, common.SteelKg)).ToArray();
            g.Common = common;
            g.Quantities = ms.Select((m, i) => new MemberQuantities
            {
                MemberRef = m.Ref, IndividualConcreteM3 = m.Individual.Best!.ConcreteM3, IndividualSteelKg = m.Individual.Best!.SteelKg,
                GroupedConcreteM3 = common.ConcreteM3, GroupedSteelKg = common.SteelKg, GroupedClass = per[i].Class,
            }).ToArray();
            double vi = g.Quantities.Sum(q => q.IndividualConcreteM3), si = g.Quantities.Sum(q => q.IndividualSteelKg);
            double vg = g.Quantities.Sum(q => q.GroupedConcreteM3), sg = g.Quantities.Sum(q => q.GroupedSteelKg);
            g.ConcreteIncrease = (vg - vi) / vi;
            g.SteelIncrease = si > 0 ? (sg - si) / si : 0;
            double ji = g.Quantities.Sum(q => Quantities.Objective(pref, q.IndividualConcreteM3, q.IndividualSteelKg));
            double jg = g.Quantities.Sum(q => Quantities.Objective(pref, q.GroupedConcreteM3, q.GroupedSteelKg));
            g.ObjectiveIncrease = (jg - ji) / ji;
            g.Governing = GoverningTable(ms, per);
            if (ms.Count == 1) g.Status = GroupStatus.Single;
            else if (g.ObjectiveIncrease > gp.MaxMaterialIncrease + 1e-12)
            {
                g.Status = GroupStatus.RejectedMaterialIncrease;
                msgs.Add($"Material increase {g.ObjectiveIncrease:P2} ({pref.Objective}) exceeds the preference {gp.MaxMaterialIncrease:P0}; concrete {g.ConcreteIncrease:P2}, steel {g.SteelIncrease:P2}.");
            }
            else
            {
                g.Status = GroupStatus.Accepted;
                msgs.Add($"Concrete {g.ConcreteIncrease:P2}, steel {g.SteelIncrease:P2} against the individual baseline.");
            }
            if (common.Class == CandidateClass.PreliminaryScreening) msgs.Add("Common candidate is a preliminary screening result (checks NOT VERIFIED), not a verified optimum.");
            g.Messages = msgs;
            return g;
        }

        private static GroupGoverning[] GoverningTable(IReadOnlyList<GroupingMember> ms, IReadOnlyList<SizingCandidate> per)
        {
            var rows = new List<GroupGoverning>();
            var ids = per.Where(p => p.Result != null).SelectMany(p => p.Result!.Sets.Select(s => s.CheckId)).Distinct().OrderBy(x => x, StringComparer.Ordinal);
            foreach (var id in ids)
            {
                var best = per.Select((p, i) => (p, i)).Where(x => x.p.Result?[id] != null)
                    .Select(x => (Member: ms[x.i].Ref, Rec: x.p.Result![id]!.Governing))
                    .OrderBy(x => CalculationSet.Rank(x.Rec.Result.Status)).ThenByDescending(x => x.Rec.Result.Utilization?.Value ?? -1).ThenBy(x => x.Member, StringComparer.Ordinal).First();
                rows.Add(new GroupGoverning { CheckId = id, MemberRef = best.Member, LoadCase = best.Rec.LoadCaseId, Location = best.Rec.Location,
                    ComputedStatus = best.Rec.Result.Status, Utilization = best.Rec.Result.Utilization?.Value });
            }
            return rows.ToArray();
        }

        /// <summary>Common preferences: the first member's objective and bar preferences; bounds intersected; locks must agree.</summary>
        private static SizingPreferences Common(IReadOnlyList<GroupingMember> ms, GroupingPreferences gp, List<string> msgs)
        {
            var p0 = ms[0].Preferences;
            double? Lock(Func<SizingPreferences, double?> f, string what)
            {
                var locks = ms.Select(m => f(m.Preferences)).Where(v => v.HasValue).Select(v => v!.Value).Distinct().ToArray();
                if (locks.Length > 1) msgs.Add($"Conflicting locked {what} among members: {string.Join(", ", locks)} mm.");
                return locks.Length == 1 ? locks[0] : (locks.Length > 1 ? double.NaN : (double?)null);
            }
            var p = new SizingPreferences
            {
                PlanIncrementMm = p0.PlanIncrementMm, ThicknessIncrementMm = p0.ThicknessIncrementMm,
                MinThicknessMm = ms.Max(m => m.Preferences.MinThicknessMm), MaxThicknessMm = ms.Min(m => m.Preferences.MaxThicknessMm),
                MinLMm = ms.Max(m => m.Preferences.MinLMm ?? 0), MinBMm = ms.Max(m => m.Preferences.MinBMm ?? 0),
                MaxLMm = ms.Min(m => m.Preferences.MaxLMm), MaxBMm = ms.Min(m => m.Preferences.MaxBMm),
                MinProjectionMm = ms.Max(m => m.Preferences.MinProjectionMm), Mode = p0.Mode,
                LockedLMm = Lock(x => x.LockedLMm, "L"), LockedBMm = Lock(x => x.LockedBMm, "B"), LockedThicknessMm = Lock(x => x.LockedThicknessMm, "thickness"),
                BarDiameters = p0.BarDiameters, SpacingsMm = p0.SpacingsMm, Objective = p0.Objective, BalanceKgPerM3 = p0.BalanceKgPerM3,
                ConcreteCapM3 = p0.ConcreteCapM3, MaxEvaluations = gp.MaxEvaluations, LockedBarsX = p0.LockedBarsX, LockedBarsY = p0.LockedBarsY,
            };
            if (ms.Any(m => m.Preferences.Objective != p0.Objective || m.Preferences.BalanceKgPerM3 != p0.BalanceKgPerM3))
                msgs.Add("Members use different objectives; the first member's objective is used for the group.");
            return p;
        }

        private static SizingPreferences MemberDomain(SizingPreferences common, SizingPreferences own) => new SizingPreferences
        {
            PlanIncrementMm = common.PlanIncrementMm, ThicknessIncrementMm = common.ThicknessIncrementMm, MinThicknessMm = common.MinThicknessMm,
            MaxThicknessMm = common.MaxThicknessMm, MinLMm = common.MinLMm, MinBMm = common.MinBMm, MaxLMm = common.MaxLMm, MaxBMm = common.MaxBMm,
            MinProjectionMm = common.MinProjectionMm, Mode = common.Mode,
            LockedLMm = common.LockedLMm is double l && double.IsNaN(l) ? -1 : common.LockedLMm,
            LockedBMm = common.LockedBMm is double b && double.IsNaN(b) ? -1 : common.LockedBMm,
            LockedThicknessMm = common.LockedThicknessMm is double h && double.IsNaN(h) ? 0 : common.LockedThicknessMm,
        };
    }
}
