using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Units;
using Ksd.Engineering.Pipeline;

namespace Ksd.Engineering.Optimization
{
    /// <summary>Plan position of a footing: centroid (global X, Y in m), rotation of the footing x-axis (rad) and founding level (m).</summary>
    public sealed class PlanPlacement
    {
        public PlanPlacement(double x, double y, double rotationRad = 0, double foundingLevelZ = 0) { X = x; Y = y; RotationRad = rotationRad; FoundingLevelZ = foundingLevelZ; }
        public double X { get; }
        public double Y { get; }
        public double RotationRad { get; }
        public double FoundingLevelZ { get; }
    }

    public enum CoordinationIssueKind { Overlap, ClearanceBelowMinimum, SupportOutsideFooting, ProjectionBelowMinimum, LockedDimensionConflict, NotConstructible, MissingPlacement }

    public sealed class CoordinationIssue
    {
        public CoordinationIssueKind Kind { get; internal set; }
        public IReadOnlyList<string> FootingRefs { get; internal set; } = Array.Empty<string>();
        public string Message { get; internal set; } = "";
    }

    /// <summary>A footing to coordinate: its model at the dimensions to check, its placement and its preferences.</summary>
    public sealed class CoordinationItem
    {
        public CoordinationItem(FootingModuleModel model, PlanPlacement? placement, SizingPreferences? preferences = null, bool designed = true)
        { Model = model ?? throw new ArgumentNullException(nameof(model)); Placement = placement; Preferences = preferences; Designed = designed; }
        /// <summary>
        /// Batch 11A-C1 O-1: false when the footing has no design yet and <see cref="Model"/> carries its minimum possible outline (locked
        /// dimensions, or support plus minimum projections). Such an item takes part in the overlap check only: an overlap of the minimum
        /// outline is certain for any design, while size-dependent checks (projection, constructibility) are not meaningful yet.
        /// </summary>
        public bool Designed { get; }
        public FootingModuleModel Model { get; }
        public PlanPlacement? Placement { get; }
        public SizingPreferences? Preferences { get; }
    }

    /// <summary>
    /// Basic plan geometry coordination (ALG-C35 overlap rule, R1). Oriented-rectangle overlap by the separating-axis test, with a
    /// clearance and founding-level difference; support inside the footing; required projections; locked dimensions; reinforcement
    /// constructibility. Conflicts are reported only: overlapping footings are never converted to combined or strap footings in R1;
    /// the message names the R2 types (F04/F05/F06) for the engineer's consideration.
    /// </summary>
    public static class PlanCoordinator
    {
        public static IReadOnlyList<CoordinationIssue> Check(IReadOnlyList<CoordinationItem> items, double minClearanceMm = 0)
        {
            var issues = new List<CoordinationIssue>();
            foreach (var it in items.OrderBy(i => i.Model.FootingRef, StringComparer.Ordinal))
                if (it.Designed) Single(it, issues);
                else if (it.Placement == null) issues.Add(new CoordinationIssue { Kind = CoordinationIssueKind.MissingPlacement, FootingRefs = new[] { it.Model.FootingRef },
                    Message = it.Model.FootingRef + ": no plan placement; overlap with neighbours not checked." });
            var placed = items.Where(i => i.Placement != null).OrderBy(i => i.Model.FootingRef, StringComparer.Ordinal).ToArray();
            for (int i = 0; i < placed.Length; i++)
                for (int j = i + 1; j < placed.Length; j++)
                {
                    var a = placed[i]; var b = placed[j];
                    double gap = Gap(Corners(a), Corners(b));
                    var refs = new[] { a.Model.FootingRef, b.Model.FootingRef };
                    double dz = Math.Abs(a.Placement!.FoundingLevelZ - b.Placement!.FoundingLevelZ);
                    var minimal = new[] { a, b }.Where(x => !x.Designed).Select(x => x.Model.FootingRef).ToArray();
                    string basis = minimal.Length == 0 ? "" : $" ({string.Join(" and ", minimal)} not designed: checked at the minimum possible outline, so the overlap applies to any design)";
                    if (gap < -1e-9)
                        issues.Add(new CoordinationIssue { Kind = CoordinationIssueKind.Overlap, FootingRefs = refs,
                            Message = $"{refs[0]} and {refs[1]} overlap in plan by {-gap * 1000:F0} mm{basis} (founding levels differ by {dz * 1000:F0} mm). Not converted automatically: resize, relocate, or consider a combined or strap foundation (F04/F05/F06, R2)." });
                    else if (gap * 1000 < minClearanceMm - 1e-9)
                        issues.Add(new CoordinationIssue { Kind = CoordinationIssueKind.ClearanceBelowMinimum, FootingRefs = refs,
                            Message = $"{refs[0]} and {refs[1]} clear distance {gap * 1000:F0} mm is below the minimum {minClearanceMm:F0} mm." });
                }
            return issues;
        }

        private static void Single(CoordinationItem it, List<CoordinationIssue> issues)
        {
            var m = it.Model; var r = new[] { m.FootingRef }; var s = m.Support();
            void Add(CoordinationIssueKind k, string msg) => issues.Add(new CoordinationIssue { Kind = k, FootingRefs = r, Message = m.FootingRef + ": " + msg });
            if (it.Placement == null) Add(CoordinationIssueKind.MissingPlacement, "no plan placement; overlap with neighbours not checked.");
            double L = m.L.Millimetre, B = m.B.Millimetre;
            double px1 = L / 2 - (s.X0.Millimetre + s.Cx.Millimetre / 2), px2 = L / 2 + (s.X0.Millimetre - s.Cx.Millimetre / 2);
            double py1 = B / 2 - (s.Y0.Millimetre + s.Cy.Millimetre / 2), py2 = B / 2 + (s.Y0.Millimetre - s.Cy.Millimetre / 2);
            double minP = new[] { px1, px2, py1, py2 }.Min();
            bool f02FullLength = m.Type == Ksd.Domain.CodeProfiles.FoundationType.F02;
            double minPCheck = f02FullLength ? Math.Min(py1, py2) : minP; // a wall may run to the footing ends
            if ((f02FullLength ? Math.Min(Math.Min(px1, px2), minPCheck) : minP) < -1e-6)
                Add(CoordinationIssueKind.SupportOutsideFooting, $"the {(f02FullLength ? "wall" : "column")} extends beyond the footing (projections X {px1:F0}/{px2:F0}, Y {py1:F0}/{py2:F0} mm).");
            else if (it.Preferences != null && minPCheck < it.Preferences.MinProjectionMm - 1e-6)
                Add(CoordinationIssueKind.ProjectionBelowMinimum, $"minimum projection {minPCheck:F0} mm is below the required {it.Preferences.MinProjectionMm:F0} mm.");
            if (it.Preferences is SizingPreferences p)
            {
                if (p.LockedLMm is double ll && Math.Abs(ll - L) > 0.5) Add(CoordinationIssueKind.LockedDimensionConflict, $"L = {L:F0} mm differs from the locked {ll:F0} mm.");
                if (p.LockedBMm is double lb && Math.Abs(lb - B) > 0.5) Add(CoordinationIssueKind.LockedDimensionConflict, $"B = {B:F0} mm differs from the locked {lb:F0} mm.");
                if (p.LockedThicknessMm is double lh && Math.Abs(lh - m.Thickness.Millimetre) > 0.5) Add(CoordinationIssueKind.LockedDimensionConflict, $"thickness {m.Thickness.Millimetre:F0} mm differs from the locked {lh:F0} mm.");
            }
            if (m.Layout != null && Concrete.Detailing.WithActualArrangement(m.Layout, m.L, m.B) == null)
                Add(CoordinationIssueKind.NotConstructible, "reinforcement is not constructible at these dimensions (fewer than two bars inside covers, or the mats do not fit the thickness).");
        }

        internal static (double X, double Y)[] Corners(CoordinationItem it)
        {
            var p = it.Placement!; double hl = it.Model.L.Metre / 2, hb = it.Model.B.Metre / 2;
            double c = Math.Cos(p.RotationRad), s = Math.Sin(p.RotationRad);
            return new[] { (-hl, -hb), (hl, -hb), (hl, hb), (-hl, hb) }.Select(q => (p.X + q.Item1 * c - q.Item2 * s, p.Y + q.Item1 * s + q.Item2 * c)).ToArray();
        }

        /// <summary>
        /// Signed plan distance between two convex rectangles: when separated, the exact Euclidean clear distance (minimum vertex-to-edge
        /// distance); when overlapping, minus the minimum penetration depth from the separating-axis test.
        /// </summary>
        internal static double Gap((double X, double Y)[] a, (double X, double Y)[] b)
        {
            double sat = Sat(a, b);
            if (sat <= 0) return sat;
            double best = double.PositiveInfinity;
            foreach (var (p, q) in new[] { (a, b), (b, a) })
                foreach (var v in p)
                    for (int i = 0; i < 4; i++) best = Math.Min(best, SegmentDistance(v, q[i], q[(i + 1) % 4]));
            return best;
        }

        private static double SegmentDistance((double X, double Y) v, (double X, double Y) s1, (double X, double Y) s2)
        {
            double dx = s2.X - s1.X, dy = s2.Y - s1.Y, len2 = dx * dx + dy * dy;
            double t = len2 > 0 ? Math.Max(0, Math.Min(1, ((v.X - s1.X) * dx + (v.Y - s1.Y) * dy) / len2)) : 0;
            double px = s1.X + t * dx - v.X, py = s1.Y + t * dy - v.Y;
            return Math.Sqrt(px * px + py * py);
        }

        private static double Sat((double X, double Y)[] a, (double X, double Y)[] b)
        {
            double best = double.NegativeInfinity;
            foreach (var poly in new[] { a, b })
                for (int i = 0; i < 4; i++)
                {
                    var p1 = poly[i]; var p2 = poly[(i + 1) % 4];
                    double nx = -(p2.Y - p1.Y), ny = p2.X - p1.X, len = Math.Sqrt(nx * nx + ny * ny); nx /= len; ny /= len;
                    double aMin = a.Min(q => q.X * nx + q.Y * ny), aMax = a.Max(q => q.X * nx + q.Y * ny);
                    double bMin = b.Min(q => q.X * nx + q.Y * ny), bMax = b.Max(q => q.X * nx + q.Y * ny);
                    best = Math.Max(best, Math.Max(bMin - aMax, aMin - bMax));
                }
            return best;
        }
    }
}
