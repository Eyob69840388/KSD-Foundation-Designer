using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Tolerances;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;

namespace Ksd.Engineering.Pipeline
{
    /// <summary>One imported combination with its design situation. The concurrent action vector is carried unchanged in the load input.</summary>
    public sealed class FootingCombination
    {
        public FootingCombination(FoundationLoadInput input, DesignSituation situation)
        {
            Input = input ?? throw new ArgumentNullException(nameof(input));
            Situation = situation;
        }

        public FoundationLoadInput Input { get; }
        public DesignSituation Situation { get; }
    }

    public sealed class FootingDesignInput
    {
        public string FootingRef { get; set; } = "";
        public FoundationType Type { get; set; } = FoundationType.F01;
        public IReadOnlyList<FootingCombination> Combinations { get; set; } = Array.Empty<FootingCombination>();
        /// <summary>Column (F01) or wall (F02) footprint; for a pedestal pass the pedestal footprint.</summary>
        public ColumnFootprint Support { get; set; } = null!;
        public ReinforcementLayout Layout { get; set; } = null!;
        public Stress Fck { get; set; }
        public CodeProfile Profile { get; set; } = null!;
        public GeotechnicalInput Geotechnical { get; set; } = new GeotechnicalInput();
        public DetailingInput Detailing { get; set; } = new DetailingInput();
    }

    public sealed class FootingDesignResult
    {
        internal FootingDesignResult() { }
        public string FootingRef { get; internal set; } = "";
        public FoundationType Type { get; internal set; }
        public IReadOnlyList<LoadAccountingResult> Loads { get; internal set; } = Array.Empty<LoadAccountingResult>();
        /// <summary>Layout with the actual finite bar arrangement (equivalent spacing W/n); null when bars do not fit.</summary>
        public ReinforcementLayout? ActualLayout { get; internal set; }
        /// <summary>One calculation set per check ID, each holding every evaluated combination/location.</summary>
        public IReadOnlyList<CalculationSet> Sets { get; internal set; } = Array.Empty<CalculationSet>();
        /// <summary>Completeness against the proposed (unapproved) candidate set for the foundation type, before storage.</summary>
        public CompletenessReport Completeness { get; internal set; } = null!;
        public CalculationSet? this[string checkId] => Sets.FirstOrDefault(s => s.CheckId == checkId);
    }

    /// <summary>
    /// Integrated per-footing pipeline for F01/F02 (Amendment A1 R1; FD-03 ETD-03 to ETD-07; ADV-01). Every combination is accounted
    /// with its concurrent action vector, then: geotechnical/stability on all combinations by design situation; RC03/RC04/RC06/RC07/RC10
    /// on ULS and seismic combinations (actual bar arrangement); RC11 on SLS combinations; RC02/RC12/RC13 on the layout.
    /// Settlement (GT03) and interface shear (RC09) are reported NOT VERIFIED (no input model in R1 Batch 05). Seismic capacity-design
    /// action derivation (γ_Rd, EN 1998-5) is not applied: seismic combinations are used as imported.
    /// </summary>
    public static class FootingPipeline
    {
        public const string LayoutCase = "(layout)";

        public static FootingDesignResult Evaluate(FootingDesignInput input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (input.Support == null || input.Layout == null || input.Profile == null || input.Combinations == null)
                throw new ArgumentException("Support, layout, profile and combinations are required.", nameof(input));
            if (input.Combinations.Count == 0) throw new ArgumentException("At least one combination is required.", nameof(input));
            var ids = input.Combinations.Select(c => c.Input.LoadCaseId).ToArray();
            if (ids.Any(string.IsNullOrWhiteSpace) || ids.Distinct(StringComparer.Ordinal).Count() != ids.Length)
                throw new ArgumentException("Combination load-case IDs must be unique and non-empty.", nameof(input));
            var g0 = input.Combinations[0].Input;
            foreach (var c in input.Combinations)
                if (!Same(c.Input.L, g0.L) || !Same(c.Input.B, g0.B) || !Same(c.Input.Thickness, g0.Thickness))
                    throw new ArgumentException("All combinations must describe the same footing geometry (L, B, thickness).", nameof(input));

            var loads = input.Combinations.Select(c => FoundationLoadAccounting.Evaluate(c.Input)).ToArray();
            var situations = input.Combinations.Select(c => c.Situation).ToArray();
            var records = new List<CalculationRecord>();
            var sets = new List<CalculationSet>();

            // geotechnical and stability
            var geo = GeotechnicalChecks.Evaluate(loads.Select((l, i) => new GeotechnicalCase(l, situations[i])), input.Geotechnical ?? new GeotechnicalInput());
            sets.AddRange(geo.Sets);
            foreach (var (id, need) in new[] {
                (GeotechnicalChecks.BearingSls, "an SLS combination"), (GeotechnicalChecks.BearingUls, "a ULS combination"),
                (GeotechnicalChecks.BearingSeismic, "a seismic combination"), (GeotechnicalChecks.Sliding, "a ULS or seismic combination"),
                (GeotechnicalChecks.Overturning, "an EQU combination"), (GeotechnicalChecks.Uplift, "an EQU combination") })
                if (geo[id] == null) records.Add(Missing(id, "(none)", need + " for this check"));

            var p = input.Profile; var col = input.Support; var fck = input.Fck; var det = input.Detailing ?? new DetailingInput();
            var actual = Detailing.WithActualArrangement(input.Layout, g0.L, g0.B);
            const string noFit = "Reinforcement does not fit: fewer than two bars of a layer fit inside the side covers.";

            var strength = Enumerable.Range(0, loads.Length).Where(i => situations[i] == DesignSituation.ULS || situations[i] == DesignSituation.Seismic).ToArray();
            string[] rcIds = { Flexure.CheckId, OneWayShear.CheckId, ConcentricPunching.CheckId, ConcentricPunching.FaceCheckId, Detailing.LocalBearingCheckId };
            if (strength.Length == 0)
                foreach (var id in rcIds) records.Add(Missing(id, "(none)", "a ULS or seismic combination"));
            foreach (var i in strength)
            {
                var l = loads[i];
                if (actual == null) { foreach (var id in rcIds.Take(4)) records.Add(Blocked(id, l.LoadCaseId, noFit)); }
                else
                {
                    Run(records, Flexure.CheckId, l.LoadCaseId, () => Flexure.Evaluate(l, col, actual, fck, p).Flexure.Details);
                    Run(records, OneWayShear.CheckId, l.LoadCaseId, () => OneWayShear.Evaluate(l, col, actual.ToSlabReinforcement(), fck, p).Sections);
                    Run(records, ConcentricPunching.CheckId, l.LoadCaseId, () =>
                    {
                        var r = ConcentricPunching.Evaluate(l, col, actual.ToSlabReinforcement(), fck, p);
                        return new[] { r.Punching, r.Face };
                    }, ConcentricPunching.FaceCheckId);
                }
                Run(records, Detailing.LocalBearingCheckId, l.LoadCaseId, () => new[] { Detailing.LocalBearing(l, col, fck, p) });
            }

            var sls = Enumerable.Range(0, loads.Length).Where(i => situations[i] == DesignSituation.SLS).ToArray();
            if (sls.Length == 0) records.Add(Missing(Detailing.CrackCheckId, "(none)", "an SLS combination"));
            foreach (var i in sls)
            {
                var l = loads[i];
                if (actual == null) records.Add(Blocked(Detailing.CrackCheckId, l.LoadCaseId, noFit));
                else Run(records, Detailing.CrackCheckId, l.LoadCaseId, () => Detailing.Crack(l, col, actual, fck, det).Details);
            }

            Run(records, Detailing.CoverCheckId, LayoutCase, () => Detailing.Cover(input.Layout, det, LayoutCase).Details);
            Run(records, Detailing.LimitsCheckId, LayoutCase, () => Detailing.ReinforcementLimits(input.Layout, g0.L, g0.B, fck, p, LayoutCase).Details);
            Run(records, Detailing.SpacingCheckId, LayoutCase, () => Detailing.Spacing(input.Layout, g0.L, g0.B, det, LayoutCase).Details);
            Run(records, Detailing.AnchorageCheckId, LayoutCase, () => Detailing.Anchorage(input.Layout, col, g0.L, g0.B, fck, det, p, LayoutCase).Details);

            string slsCase = sls.Length > 0 ? loads[sls[0]].LoadCaseId : "(none)";
            records.Add(Missing("GT03-SETTLEMENT", slsCase, "soil stiffness or load–settlement data and settlement limits (GT03 not implemented in R1 Batch 05)"));
            records.Add(Missing("RC09-INTERFACE-SHEAR", LayoutCase, "column/wall–footing interface data (joint roughness, crossing steel) (RC09)"));

            foreach (var grp in records.GroupBy(r => r.Result.CheckId)) sets.Add(new CalculationSet(grp));

            var gated = sets.Select(s => new KeyValuePair<string, CheckStatus>(s.CheckId,
                ProfileGate.Apply(CheckDefinitionRegistry.Controlled, s.Governing.Result, p).Status));
            return new FootingDesignResult
            {
                FootingRef = input.FootingRef, Type = input.Type, Loads = loads, ActualLayout = actual, Sets = sets,
                Completeness = CheckCompleteness.Evaluate("(unsaved)", input.Type, input.FootingRef, gated, CandidateCheckSets.For(input.Type)),
            };
        }

        private static bool Same(Length a, Length b) => ToleranceRegistry.Compare("TOL-T01", a, b).Outcome == ComparisonOutcome.Within;

        private static CalculationRecord Missing(string id, string lc, string what) =>
            new CalculationRecord(CheckResult.Evaluate(id, null, null, CheckBasis.Screening, missingInputs: new[] { what }), lc, "n/a", Array.Empty<TraceEntry>());

        private static CalculationRecord Blocked(string id, string lc, string why) =>
            new CalculationRecord(CheckResult.Evaluate(id, null, null, blockedReason: why), lc, "n/a", Array.Empty<TraceEntry>());

        /// <summary>Runs a module; an argument or arithmetic failure becomes a BLOCKED record for each expected check ID (never an exception).</summary>
        private static void Run(List<CalculationRecord> into, string id, string lc, Func<IEnumerable<CalculationRecord>> f, params string[] alsoIds)
        {
            try { into.AddRange(f().ToArray()); }
            catch (Exception e) when (e is ArgumentException || e is ArithmeticException || e is InvalidOperationException)
            {
                foreach (var x in new[] { id }.Concat(alsoIds)) into.Add(Blocked(x, lc, "Evaluation failed: " + e.Message));
            }
        }
    }
}
