using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Ksd.Domain.Units;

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

    /// <summary>
    /// Units in which the TOL-T01 dimensional floor (1e-6) is defined. FD-04 Rev 0.4 §2 states only
    /// "dimensional floor 10⁻⁶"; E11 §5 (carried into FD-03 Rev 0.4 §9.5) states "floors 1e−6 kN, kNm,
    /// kPa or mm as appropriate". Interpretation conditionally accepted by the PM (issue #5, item 3).
    /// A T01 comparison must declare one of these units; values in other units must be converted first.
    /// </summary>
    public enum FloorUnit
    {
        Kilonewton,
        KilonewtonMetre,
        Kilopascal,
        Millimetre,
    }

    public sealed class ToleranceEntry
    {
        internal ToleranceEntry(string id, string testClass, ToleranceKind kind, double value, FloorPolicy floorPolicy,
            double? specifiedFloor, string interpretation, bool provisional, string source, string? floorProvenance = null)
        {
            Id = id; TestClass = testClass; Kind = kind; Value = value; FloorPolicy = floorPolicy;
            SpecifiedFloor = specifiedFloor; Interpretation = interpretation; Provisional = provisional; Source = source;
            FloorProvenance = floorProvenance;
        }

        /// <summary>Stored tolerance ID with the TOL- prefix (FD-04 §2: distinct from legacy test IDs T01–T46).</summary>
        public string Id { get; }
        public string TestClass { get; }
        public ToleranceKind Kind { get; }
        /// <summary>Tolerance value as a fraction (0.001 = 0.1 %) or in the unit implied by <see cref="Kind"/>.</summary>
        public double Value { get; }
        public FloorPolicy FloorPolicy { get; }
        /// <summary>Floor value (only when Specified); unit given by the comparison's <see cref="FloorUnit"/>.</summary>
        public double? SpecifiedFloor { get; }
        public string Interpretation { get; }
        public bool Provisional { get; }
        public string Source { get; }
        /// <summary>Source and status of the floor-unit interpretation, where one was needed.</summary>
        public string? FloorProvenance { get; }
        /// <summary>Always false: registry entries are numerical comparison tolerances, not engineering acceptance limits.</summary>
        public bool IsEngineeringAcceptanceLimit => false;
    }

    public enum ComparisonOutcome
    {
        Within,
        Exceeds,
        /// <summary>The comparison cannot be decided (missing/invalid floor or scale, invalid input). Never treated as Within.</summary>
        Undecidable,
        /// <summary>Only for investigation triggers: exceedance requires investigation.</summary>
        InvestigationRequired,
        NoInvestigationRequired,
    }

    public sealed class ComparisonResult
    {
        internal ComparisonResult(string toleranceId, ComparisonOutcome outcome, double? measure, double? limit, string detail,
            double? scale = null, double? floorUsed = null, string? unit = null)
        {
            ToleranceId = toleranceId; Outcome = outcome; Measure = measure; Limit = limit; Detail = detail;
            Scale = scale; FloorUsed = floorUsed; Unit = unit;
        }

        public string ToleranceId { get; }
        public ComparisonOutcome Outcome { get; }
        /// <summary>The computed deviation (absolute difference, scaled residual or relative change).</summary>
        public double? Measure { get; }
        /// <summary>The bound it was compared against.</summary>
        public double? Limit { get; }
        /// <summary>Reference scale used for a relative bound (e.g. |reference| or |FEM|), if any.</summary>
        public double? Scale { get; }
        /// <summary>Absolute floor actually applied, if any.</summary>
        public double? FloorUsed { get; }
        /// <summary>Unit of measure/limit/floor where dimensional.</summary>
        public string? Unit { get; }
        public string Detail { get; }
        public override string ToString() => $"{ToleranceId}: {Outcome} ({Detail})";
    }

    /// <summary>
    /// Centralized, versioned registry of FD-04 Rev 0.4 §2 tolerances TOL-T01 … TOL-T11 (VVS-02),
    /// adopted as the proposed sole numerical tolerance authority. Values are transcribed exactly;
    /// floors are only those FD-04 specifies. Where FD-04 requires a fixture-specific floor, the caller
    /// must declare it and the comparison is <see cref="ComparisonOutcome.Undecidable"/> otherwise.
    /// Every declared floor must be finite and ≥ 0; every scale finite and ≥ 0; otherwise Undecidable.
    /// </summary>
    public static class ToleranceRegistry
    {
        public const string Version = "FD-04 Rev 0.4 §2 (VVS-02); registry 1.1.0 (PM review #5 corrections)";
        private const string Src = "FD-04 Rev 0.4 §2";

        private static readonly ToleranceEntry[] Entries =
        {
            new ToleranceEntry("TOL-T01", "Exact arithmetic", ToleranceKind.Relative, 1e-6, FloorPolicy.Specified, 1e-6,
                "Relative 1e-6; dimensional floor 1e-6 in kN, kN·m, kPa or mm (declared per comparison). Synthetic unit and sign fixtures.",
                false, Src,
                "FD-04 §2 gives 'dimensional floor 10⁻⁶' without unit; unit set from E11 §5 / FD-03 §9.5 ('floors 1e−6 kN, kNm, kPa or mm as appropriate'). " +
                "Interpretation CONDITIONALLY accepted by PM (issue #5 item 3); flagged pending formal confirmation."),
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
                "5 % investigation trigger; never permits a missed failure; calibration pending. PROVISIONAL interim diagnostic: " +
                "the FEM value is the nominated reference scale (PM review #5 item 4), not a universal denominator and not a code criterion. " +
                "Scale and floor used are reported with every result.",
                true, Src),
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
        /// TOL-T01 requires <paramref name="floorUnit"/> (the unit of actual/reference); a declared
        /// floor may only TIGHTEN its specified 1e-6 floor, never loosen it.
        /// </summary>
        public static ComparisonResult Compare(string id, double actual, double reference, double? declaredFloor = null, FloorUnit? floorUnit = null)
        {
            var e = Get(id);
            string? unit = floorUnit.HasValue ? UnitText(floorUnit.Value) : null;
            if (!IsFinite(actual) || !IsFinite(reference))
                return new ComparisonResult(id, ComparisonOutcome.Undecidable, null, null, "Non-finite input.", unit: unit);
            double diff = Math.Abs(actual - reference);
            if (!IsFinite(diff))
                return new ComparisonResult(id, ComparisonOutcome.Undecidable, null, null, "Difference overflows.", unit: unit);

            switch (e.Kind)
            {
                case ToleranceKind.Relative:
                {
                    if (e.FloorPolicy == FloorPolicy.Specified && !floorUnit.HasValue)
                        return new ComparisonResult(id, ComparisonOutcome.Undecidable, diff, null,
                            $"{id} requires explicit unit metadata (kN, kN·m, kPa or mm) for its dimensional floor.");
                    var floor = ResolveFloor(e, declaredFloor, out var why);
                    if (floor == null) return new ComparisonResult(id, ComparisonOutcome.Undecidable, diff, null, why, unit: unit);
                    double scale = Math.Abs(reference);
                    double limit = Math.Max(floor.Value, e.Value * scale);
                    return Decide(id, diff, limit, $"|Δ|={F(diff)} vs max(floor {F(floor.Value)}{Sfx(unit)}, {F(e.Value)}·|ref|)",
                        scale, floor.Value, unit);
                }
                case ToleranceKind.AbsoluteUtilization:
                    return Decide(id, diff, e.Value, $"|ΔU|={F(diff)} vs {F(e.Value)}");
                case ToleranceKind.AbsoluteLengthMm:
                    return Decide(id, diff, e.Value, $"|Δ|={F(diff)} mm vs {F(e.Value)} mm", unit: "mm");
                default:
                    throw new InvalidOperationException($"{id} is a {e.Kind} tolerance; use the dedicated method.");
            }
        }

        // Typed overloads: values are converted to the floor's canonical unit, so kN and N floors cannot be mixed.
        public static ComparisonResult Compare(string id, Force actual, Force reference, double? declaredFloorKN = null) =>
            Compare(id, actual.Kilonewton, reference.Kilonewton, declaredFloorKN, FloorUnit.Kilonewton);

        public static ComparisonResult Compare(string id, Moment actual, Moment reference, double? declaredFloorKNm = null) =>
            Compare(id, actual.KilonewtonMetre, reference.KilonewtonMetre, declaredFloorKNm, FloorUnit.KilonewtonMetre);

        public static ComparisonResult Compare(string id, Stress actual, Stress reference, double? declaredFloorKPa = null) =>
            Compare(id, actual.Kilopascal, reference.Kilopascal, declaredFloorKPa, FloorUnit.Kilopascal);

        public static ComparisonResult Compare(string id, Length actual, Length reference, double? declaredFloorMm = null) =>
            Get(id).Kind == ToleranceKind.AbsoluteLengthMm
                ? Compare(id, actual.Millimetre, reference.Millimetre)
                : Compare(id, actual.Millimetre, reference.Millimetre, declaredFloorMm, FloorUnit.Millimetre);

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
        /// If a scale is zero, the declared absolute floor (force, moment) is used: within iff |r| ≤ floor.
        /// Null collections, non-finite values, negative or non-finite scales/floors, and overflow of the
        /// moment scale all give Undecidable.
        /// </summary>
        /// <param name="requireCompleteVector">When true (six-component equilibrium), exactly three force and
        /// three moment components are required; any other count is Undecidable.</param>
        public static ComparisonResult CheckResidual(string id, IReadOnlyList<double>? forceResiduals, IReadOnlyList<double>? momentResiduals,
            double forceScale, double characteristicLength, double? forceFloor = null, double? momentFloor = null,
            bool requireCompleteVector = false)
        {
            var e = Get(id);
            if (e.Kind != ToleranceKind.ScaledResidual)
                throw new InvalidOperationException($"{id} is not a scaled-residual tolerance.");
            if (forceResiduals == null || momentResiduals == null)
                return Undecidable(id, e, "Residual collections must not be null.");
            if (forceResiduals.Count == 0 || momentResiduals.Count == 0)
                return Undecidable(id, e, "Residual collections must not be empty (no residual is not evidence of equilibrium).");
            if (requireCompleteVector && (forceResiduals.Count != 3 || momentResiduals.Count != 3))
                return Undecidable(id, e, $"Complete six-component vector required: got {forceResiduals.Count} force and {momentResiduals.Count} moment components.");
            if (!IsFinite(forceScale) || forceScale < 0 || !IsFinite(characteristicLength) || characteristicLength < 0)
                return Undecidable(id, e, "Scales must be finite and ≥ 0.");
            if (!ValidFloor(forceFloor) || !ValidFloor(momentFloor))
                return Undecidable(id, e, "Declared floors must be finite and ≥ 0.");
            if (forceResiduals.Concat(momentResiduals).Any(v => !IsFinite(v)))
                return Undecidable(id, e, "Non-finite residual.");

            double momentScale = forceScale * characteristicLength;
            if (!IsFinite(momentScale))
                return Undecidable(id, e, "Moment scale (force scale × characteristic length) overflows.");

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
                    else if (floor.HasValue && floor.Value > 0) measure = Math.Abs(vals[i]) <= floor.Value ? 0 : double.PositiveInfinity;
                    else return Undecidable(id, e, $"Zero {label} scale and no positive declared {label} floor (FD-04 §2: define floors before execution).");
                    if (measure > worst) { worst = measure; worstWhat = $"{label}[{i}]"; }
                }
            }
            return Decide(id, worst, e.Value, $"worst scaled residual {F(worst)} at {worstWhat}", forceScale);
        }

        /// <summary>
        /// TOL-T07 mesh convergence: needs at least three successive values (two refinements); the
        /// relative change of each of the last two refinements must be ≤ 2 %. A zero previous value
        /// requires a positive, finite declared absolute floor.
        /// </summary>
        public static ComparisonResult CheckMeshConvergence(IReadOnlyList<double>? successiveValues, double? declaredFloor = null)
        {
            const string id = "TOL-T07";
            var e = Get(id);
            if (!ValidFloor(declaredFloor))
                return Undecidable(id, e, "Declared floor must be finite and ≥ 0.");
            if (successiveValues == null || successiveValues.Count < 3)
                return Undecidable(id, e, "Two successive refinements (three values) required.");
            if (successiveValues.Any(v => !IsFinite(v)))
                return Undecidable(id, e, "Non-finite value.");
            int n = successiveValues.Count;
            double worst = 0;
            for (int k = n - 2; k < n; k++)
            {
                double prev = successiveValues[k - 1], cur = successiveValues[k];
                double change;
                double absDiff = Math.Abs(cur - prev);
                if (!IsFinite(absDiff))
                    return Undecidable(id, e, $"Relative change not computable: |q{k} − q{k - 1}| overflows (finite inputs).");
                if (prev != 0)
                {
                    change = absDiff / Math.Abs(prev);
                    if (!IsFinite(change))
                        return Undecidable(id, e, $"Relative change not computable: division by |q{k - 1}| = {F(Math.Abs(prev))} overflows.");
                }
                else if (declaredFloor.HasValue && declaredFloor.Value > 0)
                {
                    if (absDiff > declaredFloor.Value)
                        return new ComparisonResult(id, ComparisonOutcome.Exceeds, absDiff, declaredFloor.Value,
                            $"Zero previous value: |Δ| = {F(absDiff)} exceeds declared floor {F(declaredFloor.Value)}.", floorUsed: declaredFloor);
                    change = 0;
                }
                else return Undecidable(id, e, "Zero previous value and no positive declared floor.");
                worst = Math.Max(worst, change);
            }
            return Decide(id, worst, e.Value, $"max relative change over last two refinements {F(worst)}", floorUsed: declaredFloor);
        }

        /// <summary>
        /// TOL-T08 analytical vs FEM (PROVISIONAL interim diagnostic): the FEM value is the nominated
        /// reference scale for this check; trigger = max(floor, 5 %·|FEM|). Returns only
        /// InvestigationRequired / NoInvestigationRequired (or Undecidable) and always reports the
        /// scale and floor used. It is not an acceptance criterion and can never waive a code failure.
        /// </summary>
        public static ComparisonResult CheckAnalyticalVsFem(double analytical, double fem, double? declaredFloor = null)
        {
            const string id = "TOL-T08";
            var e = Get(id);
            if (!ValidFloor(declaredFloor))
                return Undecidable(id, e, "Declared floor must be finite and ≥ 0.");
            if (!IsFinite(analytical) || !IsFinite(fem))
                return Undecidable(id, e, "Non-finite input.");
            double diff = Math.Abs(analytical - fem);
            if (!IsFinite(diff)) return Undecidable(id, e, "Difference overflows.");
            double scale = Math.Abs(fem);
            double floor = declaredFloor ?? 0;
            if (scale == 0 && floor == 0)
                return new ComparisonResult(id, ComparisonOutcome.Undecidable, diff, null,
                    "Zero FEM reference and no positive declared floor.", scale, declaredFloor);
            double limit = Math.Max(floor, e.Value * scale);
            var outcome = diff > limit ? ComparisonOutcome.InvestigationRequired : ComparisonOutcome.NoInvestigationRequired;
            return new ComparisonResult(id, outcome, diff, limit,
                $"|Δ|={F(diff)} vs trigger max(floor {F(floor)}, {F(e.Value)}·|FEM| = {F(e.Value * scale)}) (provisional investigation trigger only)",
                scale, declaredFloor);
        }

        private static double? ResolveFloor(ToleranceEntry e, double? declared, out string why)
        {
            why = "";
            if (declared.HasValue && !ValidFloor(declared))
            {
                why = "Declared floor must be finite and ≥ 0.";
                return null;
            }
            if (e.FloorPolicy == FloorPolicy.Specified)
            {
                // A caller may tighten the specified floor but never loosen it silently.
                if (declared.HasValue && declared.Value > e.SpecifiedFloor!.Value)
                {
                    why = $"{e.Id} floor is specified as {F(e.SpecifiedFloor.Value)}; a looser declared floor ({F(declared.Value)}) is not permitted.";
                    return null;
                }
                return declared ?? e.SpecifiedFloor;
            }
            if (declared.HasValue) return declared.Value;
            why = $"{e.Id} requires a floor declared per fixture before execution (FD-04 §2); none supplied.";
            return null;
        }

        private static ComparisonResult Decide(string id, double measure, double limit, string detail,
            double? scale = null, double? floorUsed = null, string? unit = null) =>
            new ComparisonResult(id, measure <= limit ? ComparisonOutcome.Within : ComparisonOutcome.Exceeds, measure, limit, detail,
                scale, floorUsed, unit);

        private static ComparisonResult Undecidable(string id, ToleranceEntry e, string why) =>
            new ComparisonResult(id, ComparisonOutcome.Undecidable, null, e.Value, why);

        private static bool ValidFloor(double? f) => !f.HasValue || (IsFinite(f.Value) && f.Value >= 0);
        private static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
        private static string F(double v) => v.ToString("G9", CultureInfo.InvariantCulture);
        private static string Sfx(string? unit) => unit == null ? "" : " " + unit;

        private static string UnitText(FloorUnit u) => u switch
        {
            FloorUnit.Kilonewton => "kN",
            FloorUnit.KilonewtonMetre => "kN·m",
            FloorUnit.Kilopascal => "kPa",
            FloorUnit.Millimetre => "mm",
            _ => throw new ArgumentOutOfRangeException(nameof(u)),
        };
    }
}
