using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Ksd.Domain.Tolerances
{
    /// <summary>
    /// Kind of numerical comparison. These are software-verification tolerances (FD-04 §2, VVS-02);
    /// they are NEVER engineering acceptance limits and never relax a code check (unrounded U ≤ 1).
    /// </summary>
    public enum ToleranceKind
    {
        /// <summary>|actual − reference| ≤ max(floor, rel·|reference|).</summary>
        Relative,
        /// <summary>Each force component residual / force scale and each moment residual /
        /// (force scale × characteristic length) ≤ value. No cancellation across components or systems.</summary>
        ScaledResidual,
        /// <summary>|q_n − q_(n−1)| / |q_(n−1)| ≤ value over two successive refinements.</summary>
        RelativeChange,
        /// <summary>Exceedance triggers an investigation; it is never a pass or fail criterion.</summary>
        InvestigationTrigger,
        /// <summary>|U_actual − U_reference| ≤ value (absolute, dimensionless) and identical verdict.</summary>
        AbsoluteUtilization,
        /// <summary>|actual − reference| ≤ value in millimetres.</summary>
        AbsoluteLengthMm,
    }

    /// <summary>How the absolute floor of a tolerance is defined.</summary>
    public enum FloorPolicy
    {
        /// <summary>FD-04 specifies the floor value.</summary>
        Specified,
        /// <summary>FD-04 requires a floor to be declared per fixture before execution; none is invented here.</summary>
        DeclaredPerFixture,
        /// <summary>The comparison kind needs no floor.</summary>
        NotApplicable,
    }

    public sealed class ToleranceEntry
    {
        internal ToleranceEntry(string id, string testClass, ToleranceKind kind, double value, FloorPolicy floorPolicy,
            double? specifiedFloor, string interpretation, bool provisional, string source)
        {
            Id = id; TestClass = testClass; Kind = kind; Value = value; FloorPolicy = floorPolicy;
            SpecifiedFloor = specifiedFloor; Interpretation = interpretation; Provisional = provisional; Source = source;
        }

        /// <summary>Stored tolerance ID with the TOL- prefix (FD-04 §2: distinct from legacy test IDs T01–T46).</summary>
        public string Id { get; }
        public string TestClass { get; }
        public ToleranceKind Kind { get; }
        /// <summary>Tolerance value as a fraction (0.001 = 0.1 %) or in the unit implied by <see cref="Kind"/>.</summary>
        public double Value { get; }
        public FloorPolicy FloorPolicy { get; }
        /// <summary>Floor in the canonical unit of the compared quantity (only when Specified).</summary>
        public double? SpecifiedFloor { get; }
        public string Interpretation { get; }
        public bool Provisional { get; }
        public string Source { get; }
        /// <summary>Always false: registry entries are numerical comparison tolerances, not engineering acceptance limits.</summary>
        public bool IsEngineeringAcceptanceLimit => false;
    }

    public enum ComparisonOutcome
    {
        Within,
        Exceeds,
        /// <summary>The comparison cannot be decided (missing floor or scale, invalid input). Never treated as Within.</summary>
        Undecidable,
        /// <summary>Only for investigation triggers: exceedance requires investigation.</summary>
        InvestigationRequired,
        NoInvestigationRequired,
    }

    public sealed class ComparisonResult
    {
        internal ComparisonResult(string toleranceId, ComparisonOutcome outcome, double? measure, double? limit, string detail)
        {
            ToleranceId = toleranceId; Outcome = outcome; Measure = measure; Limit = limit; Detail = detail;
        }

        public string ToleranceId { get; }
        public ComparisonOutcome Outcome { get; }
        /// <summary>The computed deviation (absolute difference, scaled residual or relative change).</summary>
        public double? Measure { get; }
        /// <summary>The bound it was compared against.</summary>
        public double? Limit { get; }
        public string Detail { get; }
        public override string ToString() => $"{ToleranceId}: {Outcome} ({Detail})";
    }

    /// <summary>
    /// Centralized, versioned registry of FD-04 Rev 0.4 §2 tolerances TOL-T01 … TOL-T11 (VVS-02),
    /// adopted as the proposed sole numerical tolerance authority. Values are transcribed exactly;
    /// floors are only those FD-04 specifies. Where FD-04 requires a fixture-specific floor, the caller
    /// must declare it and the comparison is <see cref="ComparisonOutcome.Undecidable"/> otherwise.
    /// </summary>
    public static class ToleranceRegistry
    {
        public const string Version = "FD-04 Rev 0.4 §2 (VVS-02); registry 1.0.0";
        private const string Src = "FD-04 Rev 0.4 §2";

        private static readonly ToleranceEntry[] Entries =
        {
            new ToleranceEntry("TOL-T01", "Exact arithmetic", ToleranceKind.Relative, 1e-6, FloorPolicy.Specified, 1e-6,
                "Relative 1e-6; dimensional floor 1e-6 (in the canonical unit of the compared quantity, e.g. kN, kN·m, kPa, mm per E11 §5). Synthetic unit and sign fixtures.",
                false, Src),
            new ToleranceEntry("TOL-T02", "Code oracle", ToleranceKind.Relative, 0.001, FloorPolicy.DeclaredPerFixture, null,
                "Relative 0.1 %; same applicability and verdict. Floor declared per fixture, justified by output resolution (FD-03 C02 §4).",
                false, Src),
            new ToleranceEntry("TOL-T03", "Live load extraction", ToleranceKind.Relative, 0.001, FloorPolicy.DeclaredPerFixture, null,
                "Relative 0.1 %; separate from solver equilibrium. Floor declared per fixture.",
                false, Src),
            new ToleranceEntry("TOL-T04", "Rigid contact", ToleranceKind.ScaledResidual, 1e-6, FloorPolicy.DeclaredPerFixture, null,
                "Scaled residual ≤ 1e-6; no tensile contact; all equilibrium constraints. Zero-load scales need a declared floor.",
                false, Src),
            new ToleranceEntry("TOL-T05", "Linear FEM", ToleranceKind.ScaledResidual, 1e-4, FloorPolicy.DeclaredPerFixture, null,
                "Scaled residual ≤ 1e-4 for each force/moment component.",
                false, Src),
            new ToleranceEntry("TOL-T06", "Nonlinear FEM", ToleranceKind.ScaledResidual, 1e-3, FloorPolicy.DeclaredPerFixture, null,
                "Scaled residual ≤ 1e-3; convergence and contact checks also required (not evaluated here).",
                false, Src),
            new ToleranceEntry("TOL-T07", "Mesh refinement", ToleranceKind.RelativeChange, 0.02, FloorPolicy.DeclaredPerFixture, null,
                "≤ 2 % change of governing integrated demands over two successive refinements.",
                false, Src),
            new ToleranceEntry("TOL-T08", "Analytical vs FEM", ToleranceKind.InvestigationTrigger, 0.05, FloorPolicy.DeclaredPerFixture, null,
                "5 % investigation trigger; never permits a missed failure; calibration pending.",
                false, Src),
            new ToleranceEntry("TOL-T09", "Punching search", ToleranceKind.AbsoluteUtilization, 0.001, FloorPolicy.NotApplicable, null,
                "Absolute utilization error ≤ 0.001 against an independent oracle; same verdict.",
                false, Src),
            new ToleranceEntry("TOL-T10", "Geometry/export", ToleranceKind.AbsoluteLengthMm, 1.0, FloorPolicy.NotApplicable, null,
                "≤ 1 mm; exact IDs, counts, units and status (checked separately).",
                false, Src),
            new ToleranceEntry("TOL-T11", "Modal reconstruction", ToleranceKind.Relative, 0.005, FloorPolicy.DeclaredPerFixture, null,
                "0.5 % provisional; matched ETABS RSA settings; E02 target retained separately.",
                true, Src),
        };

        public static IReadOnlyList<ToleranceEntry> All => Entries;

        public static ToleranceEntry Get(string id) =>
            Entries.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.Ordinal))
            ?? throw new KeyNotFoundException($"Unknown tolerance ID '{id}'. Use the TOL- prefix (TOL-T01 … TOL-T11).");

        /// <summary>
        /// Scalar comparison for Relative (T01, T02, T03, T11), AbsoluteUtilization (T09) and
        /// AbsoluteLengthMm (T10). |a − r| ≤ max(floor, rel·|r|) for relative kinds.
        /// </summary>
        public static ComparisonResult Compare(string id, double actual, double reference, double? declaredFloor = null)
        {
            var e = Get(id);
            if (!IsFinite(actual) || !IsFinite(reference))
                return new ComparisonResult(id, ComparisonOutcome.Undecidable, null, null, "Non-finite input.");
            double diff = Math.Abs(actual - reference);

            switch (e.Kind)
            {
                case ToleranceKind.Relative:
                {
                    var floor = ResolveFloor(e, declaredFloor, out var why);
                    if (floor == null) return new ComparisonResult(id, ComparisonOutcome.Undecidable, diff, null, why);
                    double limit = Math.Max(floor.Value, e.Value * Math.Abs(reference));
                    return Decide(id, diff, limit, $"|Δ|={F(diff)} vs max(floor {F(floor.Value)}, {F(e.Value)}·|ref|)");
                }
                case ToleranceKind.AbsoluteUtilization:
                case ToleranceKind.AbsoluteLengthMm:
                    return Decide(id, diff, e.Value, $"|Δ|={F(diff)} vs {F(e.Value)}");
                default:
                    throw new InvalidOperationException($"{id} is a {e.Kind} tolerance; use the dedicated method.");
            }
        }

        /// <summary>
        /// TOL-T09: utilization agreement requires |ΔU| ≤ 0.001 AND the same verdict (U ≤ 1 on both sides).
        /// </summary>
        public static ComparisonResult CompareUtilization(double actualU, double referenceU)
        {
            var r = Compare("TOL-T09", actualU, referenceU);
            if (r.Outcome != ComparisonOutcome.Within) return r;
            bool sameVerdict = (actualU <= 1.0) == (referenceU <= 1.0);
            return sameVerdict ? r
                : new ComparisonResult("TOL-T09", ComparisonOutcome.Exceeds, r.Measure, r.Limit, r.Detail + "; verdicts differ");
        }

        /// <summary>
        /// Scaled-residual check (TOL-T04/T05/T06). Each force component is divided by the force scale
        /// (sum of absolute applied forces) and each moment component by force scale × characteristic
        /// length; every component must be within the limit (no combined norm, no cancellation).
        /// If a scale is zero, the declared absolute floors (force, moment) are used; without them the
        /// result is Undecidable.
        /// </summary>
        public static ComparisonResult CheckResidual(string id, IReadOnlyList<double> forceResiduals, IReadOnlyList<double> momentResiduals,
            double forceScale, double characteristicLength, double? forceFloor = null, double? momentFloor = null)
        {
            var e = Get(id);
            if (e.Kind != ToleranceKind.ScaledResidual)
                throw new InvalidOperationException($"{id} is not a scaled-residual tolerance.");
            if (forceScale < 0 || characteristicLength < 0 || !IsFinite(forceScale) || !IsFinite(characteristicLength)
                || forceResiduals.Concat(momentResiduals).Any(v => !IsFinite(v)))
                return new ComparisonResult(id, ComparisonOutcome.Undecidable, null, null, "Invalid scale or non-finite residual.");

            double momentScale = forceScale * characteristicLength;
            double worst = 0;
            string worstWhat = "none";

            foreach (var (vals, scale, floor, label) in new[]
            {
                (forceResiduals, forceScale, forceFloor, "force"),
                (momentResiduals, momentScale, momentFloor, "moment"),
            })
            {
                for (int i = 0; i < vals.Count; i++)
                {
                    double measure;
                    if (scale > 0) measure = Math.Abs(vals[i]) / scale;
                    else if (floor.HasValue && floor.Value > 0) measure = Math.Abs(vals[i]) / floor.Value * e.Value; // within iff |r| ≤ floor
                    else return new ComparisonResult(id, ComparisonOutcome.Undecidable, null, e.Value,
                        $"Zero {label} scale and no declared {label} floor (FD-04 §2: define floors before execution).");
                    if (measure > worst) { worst = measure; worstWhat = $"{label}[{i}]"; }
                }
            }
            return Decide(id, worst, e.Value, $"worst scaled residual {F(worst)} at {worstWhat}");
        }

        /// <summary>
        /// TOL-T07 mesh convergence: needs at least three successive values (two refinements); the
        /// relative change of each of the last two refinements must be ≤ 2 %. A zero previous value
        /// requires a declared absolute floor.
        /// </summary>
        public static ComparisonResult CheckMeshConvergence(IReadOnlyList<double> successiveValues, double? declaredFloor = null)
        {
            const string id = "TOL-T07";
            var e = Get(id);
            if (successiveValues == null || successiveValues.Count < 3)
                return new ComparisonResult(id, ComparisonOutcome.Undecidable, null, e.Value, "Two successive refinements (three values) required.");
            if (successiveValues.Any(v => !IsFinite(v)))
                return new ComparisonResult(id, ComparisonOutcome.Undecidable, null, e.Value, "Non-finite value.");
            int n = successiveValues.Count;
            double worst = 0;
            for (int k = n - 2; k < n; k++)
            {
                double prev = successiveValues[k - 1], cur = successiveValues[k];
                double change;
                if (prev != 0) change = Math.Abs(cur - prev) / Math.Abs(prev);
                else if (declaredFloor.HasValue && declaredFloor.Value > 0) change = Math.Abs(cur - prev) <= declaredFloor.Value ? 0 : double.PositiveInfinity;
                else return new ComparisonResult(id, ComparisonOutcome.Undecidable, null, e.Value, "Zero previous value and no declared floor.");
                worst = Math.Max(worst, change);
            }
            return Decide(id, worst, e.Value, $"max relative change over last two refinements {F(worst)}");
        }

        /// <summary>
        /// TOL-T08 analytical vs FEM: returns InvestigationRequired / NoInvestigationRequired only.
        /// It never returns Within/Exceeds, because it is not an acceptance criterion and can never
        /// waive a code failure.
        /// </summary>
        public static ComparisonResult CheckAnalyticalVsFem(double analytical, double fem, double? declaredFloor = null)
        {
            const string id = "TOL-T08";
            var e = Get(id);
            if (!IsFinite(analytical) || !IsFinite(fem))
                return new ComparisonResult(id, ComparisonOutcome.Undecidable, null, e.Value, "Non-finite input.");
            double diff = Math.Abs(analytical - fem);
            double scale = Math.Abs(fem);
            double limit;
            if (scale > 0) limit = Math.Max(declaredFloor ?? 0, e.Value * scale);
            else if (declaredFloor.HasValue) limit = declaredFloor.Value;
            else return new ComparisonResult(id, ComparisonOutcome.Undecidable, diff, null, "Zero FEM reference and no declared floor.");
            var outcome = diff > limit ? ComparisonOutcome.InvestigationRequired : ComparisonOutcome.NoInvestigationRequired;
            return new ComparisonResult(id, outcome, diff, limit, $"|Δ|={F(diff)} vs trigger {F(limit)} (investigation trigger only)");
        }

        private static double? ResolveFloor(ToleranceEntry e, double? declared, out string why)
        {
            why = "";
            if (declared.HasValue)
            {
                if (!IsFinite(declared.Value) || declared.Value < 0) { why = "Declared floor must be finite and ≥ 0."; return null; }
                return declared.Value;
            }
            if (e.FloorPolicy == FloorPolicy.Specified) return e.SpecifiedFloor;
            why = $"{e.Id} requires a floor declared per fixture before execution (FD-04 §2); none supplied.";
            return null;
        }

        private static ComparisonResult Decide(string id, double measure, double limit, string detail) =>
            new ComparisonResult(id, measure <= limit ? ComparisonOutcome.Within : ComparisonOutcome.Exceeds, measure, limit, detail);

        private static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
        private static string F(double v) => v.ToString("G9", CultureInfo.InvariantCulture);
    }
}
