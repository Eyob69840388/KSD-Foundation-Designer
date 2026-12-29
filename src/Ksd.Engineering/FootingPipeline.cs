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
    /// <summary>CI-7 (PO decision P8, R1-T10): type of an SLS combination, declared by the engineer. RC11 uses quasi-permanent combinations only.</summary>
    public enum SlsCombinationType { NotDeclared, Characteristic, Frequent, QuasiPermanent }

    public sealed class FootingCombination
    {
        public FootingCombination(FoundationLoadInput input, DesignSituation situation, SlsCombinationType slsType = SlsCombinationType.NotDeclared)
        {
            SlsType = slsType;
            Input = input ?? throw new ArgumentNullException(nameof(input));
            Situation = situation;
        }

        public FoundationLoadInput Input { get; }
        public DesignSituation Situation { get; }
        /// <summary>Meaningful for SLS combinations only.</summary>
        public SlsCombinationType SlsType { get; }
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
        /// <summary>Column/wall–footing interface data for RC09 (R1 restricted domain).</summary>
        public InterfaceShearInput Interface { get; set; } = new InterfaceShearInput();
        /// <summary>Basis of the seismic combinations' foundation actions (PD-4; R1 restriction). NotDeclared → seismic RC checks BLOCKED.</summary>
        public SeismicActionBasis SeismicActionBasis { get; set; } = SeismicActionBasis.NotDeclared;
        public string? SeismicActionProvenance { get; set; }
        /// <summary>F02 localized-loading declaration (B11; Batch 07 PM finding).</summary>
        public WallLocalizedLoading WallLocalizedLoading { get; set; } = WallLocalizedLoading.NotDeclared;
        public string? WallLocalizedLoadingJustification { get; set; }
        /// <summary>
        /// False when the actions come from an incomplete reaction import (Batch 06 follow-up 5): every check then carries an open
        /// item and the footing cannot reach a final PASS. Manual inputs leave it true.
        /// </summary>
        public bool ImportComplete { get; set; } = true;
        public IReadOnlyList<string> ImportFindings { get; set; } = Array.Empty<string>();
        /// <summary>
        /// R1-T3b: a G_k carried over by a re-import awaits the engineer's confirmation. It is not used (the G_k inputs of the combinations
        /// stay as declared); the checks that read G_k (RC09, RC10) get this open item, so they cannot reach a final PASS until it is confirmed.
        /// </summary>
        public string? CarriedPermanentLoadItem { get; set; }
    }

    public sealed class FootingDesignResult
    {
        internal FootingDesignResult() { }
        public string FootingRef { get; internal set; } = "";
        public FoundationType Type { get; internal set; }
        public IReadOnlyList<LoadAccountingResult> Loads { get; internal set; } = Array.Empty<LoadAccountingResult>();
        /// <summary>Layout with the actual finite bar arrangement (equivalent spacing W/n); null when bars do not fit.</summary>
        public ReinforcementLayout? ActualLayout { get; internal set; }
        /// <summary>Gate 5 classification of the geometry (R1-T8): overhang/h against the limit of the rigid-footing method.</summary>
        public AnalyticalApplicabilityCandidate.Result Domain { get; internal set; } = null!;
        /// <summary>One calculation set per check ID, each holding every evaluated combination/location.</summary>
        public IReadOnlyList<CalculationSet> Sets { get; internal set; } = Array.Empty<CalculationSet>();
        /// <summary>Completeness against the proposed (unapproved) candidate set for the foundation type, before storage.</summary>
        public CompletenessReport Completeness { get; internal set; } = null!;
        /// <summary>Integrated design output: gated and computed status per check, with underlying calculated failures flagged.</summary>
        public FootingDesignSummary Summary { get; internal set; } = null!;
        public CalculationSet? this[string checkId] => Sets.FirstOrDefault(s => s.CheckId == checkId);
    }

    /// <summary>
    /// Integrated per-footing pipeline for F01/F02 (Amendment A1 R1; FD-03 ETD-03 to ETD-07; ADV-01). Every combination is accounted
    /// with its concurrent action vector, then: geotechnical/stability on all combinations by design situation; RC03/RC04/RC06/RC07/RC10
    /// on ULS and seismic combinations (actual bar arrangement); RC11 on SLS combinations; RC02/RC12/RC13 on the layout; RC12 §9.8.2.2
    /// per ULS/seismic combination. Batch 07 R1 domain: GT03 from engineer-declared settlement; RC09 for compression joints; F02 punching
    /// by geometry (B11); seismic structural checks BLOCKED unless the seismic action basis is declared with provenance (KSD does not derive
    /// capacity-design actions); an incomplete reaction import adds an open item to every check (no final PASS).
    /// </summary>
    public static class FootingPipeline
    {
        public const string LayoutCase = "(layout)";
        public const string StemWeightItem = "stem weight declaration: do the support reactions include the concrete between the slab top and ground level? (CI-10)";
        /// <summary>Checks whose vertical force depends on the stem weight. RC09 ignores it on purpose (conservative).</summary>
        /// <summary>R1-T3b: checks that read G_k (N_min): RC09 interface shear and RC10 local bearing.</summary>
        internal static readonly HashSet<string> CarriedPermanentLoadChecks = new HashSet<string>(new[] { RestrictedDomain.InterfaceShearCheckId, Detailing.LocalBearingCheckId }, StringComparer.Ordinal);

        internal static readonly HashSet<string> StemWeightChecks = new HashSet<string>(AnalyticalDomain.PressureChecks, StringComparer.Ordinal)
        {
            GeotechnicalChecks.Sliding, GeotechnicalChecks.Overturning, GeotechnicalChecks.Uplift, ConcentricPunching.FaceCheckId, Detailing.LocalBearingCheckId,
        };

        /// <summary>
        /// EV-02B: copy of the load input with the stem footprint set to the support footprint clipped to the footing plan, when the
        /// input has no explicit stem. The caller's input is never modified. A support with no overlap with the plan displaces nothing.
        /// </summary>
        /// <summary>EV-04C-I01: RC12 computed PASS per bottom-bar direction and side ("X+", "X−", "Y+", "Y−").</summary>
        internal static Dictionary<string, bool> Rc12PassMap(IEnumerable<CalculationRecord> rc12)
        {
            var m = new Dictionary<string, bool>();
            foreach (var r in rc12)
                foreach (var (dir, sg) in new[] { ("X", "+"), ("X", "−"), ("Y", "+"), ("Y", "−") })
                    if (r.Location.StartsWith($"bottom bars spanning {dir}, {sg} side", StringComparison.Ordinal))
                        m[dir + sg] = r.Result.Status == CheckStatus.Pass;
            return m;
        }

        internal static FoundationLoadInput WithSupportStem(FoundationLoadInput i, ColumnFootprint support)
        {
            if (i.Stem != null || support == null) return i;
            double L2 = i.L.Metre / 2, B2 = i.B.Metre / 2;
            double x0 = Math.Max(-L2, support.X0.Metre - support.Cx.Metre / 2), x1 = Math.Min(L2, support.X0.Metre + support.Cx.Metre / 2);
            double y0 = Math.Max(-B2, support.Y0.Metre - support.Cy.Metre / 2), y1 = Math.Min(B2, support.Y0.Metre + support.Cy.Metre / 2);
            if (!(x1 > x0) || !(y1 > y0)) return i;
            var c = new FoundationLoadInput();
            foreach (var pr in typeof(FoundationLoadInput).GetProperties().Where(pr => pr.CanRead && pr.CanWrite)) pr.SetValue(c, pr.GetValue(i));
            c.Stem = new StemFootprint(Length.Metres(x1 - x0), Length.Metres(y1 - y0), Length.Metres((x0 + x1) / 2), Length.Metres((y0 + y1) / 2));
            return c;
        }

        /// <summary>
        /// R1-T3e (AUD-R1-005): γ_G,stb and γ_Q,stb for EQU/UPL from the code profile (P45, P46), on a copy of the engineer's geotechnical input.
        /// Unresolved in the profile: the factors stay empty and EQU/UPL are BLOCKED with the profile's reason.
        /// </summary>
        internal static GeotechnicalInput WithStabilisingFactors(GeotechnicalInput g, CodeProfile? profile)
        {
            var c = new GeotechnicalInput();
            foreach (var pr in typeof(GeotechnicalInput).GetProperties().Where(pr => pr.CanRead && pr.CanWrite)) pr.SetValue(c, pr.GetValue(g));
            c.StabilisingPermanentFactor = null; c.StabilisingVariableFactor = null; c.StabilisingFactorsBlocked = null;
            if (profile == null) { c.StabilisingFactorsBlocked = "No code profile: γ_G,stb (P45) and γ_Q,stb (P46) unknown."; return c; }
            if (Params.TryGet(profile, new[] { "P45", "P46" }, out var v, out var blocked))
            {
                c.StabilisingPermanentFactor = v["P45"]; c.StabilisingVariableFactor = v["P46"];
            }
            else c.StabilisingFactorsBlocked = blocked;
            return c;
        }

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

            // EV-02B (EV-04 package B): the backfill volume excludes the concrete support (column/wall/pedestal) footprint,
            // V_soil = (L·B − A_support)·H for a prismatic support wholly within the pad. A combination that carries no explicit
            // stem footprint takes the support footprint clipped to the plan; an explicit engineer footprint is kept unchanged.
            var loads = input.Combinations.Select(c => FoundationLoadAccounting.Evaluate(WithSupportStem(c.Input, input.Support))).ToArray();
            var situations = input.Combinations.Select(c => c.Situation).ToArray();
            var records = new List<CalculationRecord>();
            var sets = new List<CalculationSet>();

            // geotechnical and stability
            var geo = GeotechnicalChecks.Evaluate(loads.Select((l, i) => new GeotechnicalCase(l, situations[i])), WithStabilisingFactors(input.Geotechnical ?? new GeotechnicalInput(), input.Profile), AnalyticalDomain.PeakPressureFactor);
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
            var punching = actual == null ? null : Applicability.Punching(input.Type, col, g0.L, g0.B, actual, input.WallLocalizedLoading, input.WallLocalizedLoadingJustification);
            bool seismicDeclared = input.SeismicActionBasis != SeismicActionBasis.NotDeclared && !string.IsNullOrWhiteSpace(input.SeismicActionProvenance);
            foreach (var i in strength)
            {
                var l = loads[i];
                if (situations[i] == DesignSituation.Seismic && !seismicDeclared)
                {
                    foreach (var id in rcIds.Concat(new[] { Detailing.AnchorageCheckId })) records.Add(Blocked(id, l.LoadCaseId, Applicability.SeismicRestriction));
                    continue;
                }
                if (actual == null) { foreach (var id in rcIds.Take(4).Concat(new[] { Detailing.AnchorageCheckId })) records.Add(Blocked(id, l.LoadCaseId, noFit)); }
                else
                {
                    Run(records, Flexure.CheckId, l.LoadCaseId, () => WallEnds(input.Type, Flexure.Evaluate(l, col, actual, fck, p).Flexure.Details));
                    // EV-04C-I01: RC12 §9.8.2.2 for the same bars and combination is computed first (it never reads RC04); its computed
                    // PASS per direction/side is a mandatory Method B condition. Its records are reported once, in their usual place below.
                    // AUD-R1-027: the declared layout, because counting bars again from the equivalent spacing W/n can lose one.
                    var rc12 = new List<CalculationRecord>();
                    Run(rc12, Detailing.AnchorageCheckId, l.LoadCaseId, () => Detailing.FootingAnchorage(l, col, input.Layout, fck, det, p, input.Type).Details);
                    var shearAnch = Detailing.ShearAnchorage(actual, fck, det, p);
                    shearAnch.Rc12Pass = Rc12PassMap(rc12);
                    if (situations[i] != DesignSituation.ULS) shearAnch.MethodBRestriction = $"{situations[i]} combination: Method B validated for persistent/transient ULS only";
                    Run(records, OneWayShear.CheckId, l.LoadCaseId, () => OneWayShear.Evaluate(l, col, actual.ToSlabReinforcement(), fck, p, shearAnch).Sections);
                    if (punching!.Evaluate)
                        Run(records, ConcentricPunching.CheckId, l.LoadCaseId, () =>
                        {
                            var r = ConcentricPunching.Evaluate(l, col, actual.ToSlabReinforcement(), fck, p);
                            return new[] { r.Punching, r.Face };
                        }, ConcentricPunching.FaceCheckId);
                    else
                        foreach (var id in new[] { ConcentricPunching.CheckId, ConcentricPunching.FaceCheckId })
                            records.Add(punching.NotApplicableReason != null
                                ? new CalculationRecord(CheckResult.NotApplicable(id, punching.NotApplicableReason), l.LoadCaseId, "control perimeter", punching.Trace)
                                : punching.NotVerifiedReason != null
                                ? new CalculationRecord(CheckResult.Evaluate(id, null, null, CheckBasis.Screening, missingInputs: new[] { punching.NotVerifiedReason }), l.LoadCaseId, "control perimeter", punching.Trace)
                                : new CalculationRecord(CheckResult.Evaluate(id, null, null, blockedReason: punching.BlockedReason), l.LoadCaseId, "control perimeter", punching.Trace));
                    records.AddRange(rc12);
                }
                Run(records, Detailing.LocalBearingCheckId, l.LoadCaseId, () => new[] { Detailing.LocalBearing(l, col, fck, p) });
            }

            var sls = Enumerable.Range(0, loads.Length).Where(i => situations[i] == DesignSituation.SLS).ToArray();
            // CI-7: crack width on quasi-permanent combinations only (CES 149 §7.3.1(5), Table 7.1N). A justified "not required" still needs no type.
            var qp = det.CrackControlRequired == false ? sls : sls.Where(i => input.Combinations[i].SlsType == SlsCombinationType.QuasiPermanent).ToArray();
            if (sls.Length == 0) records.Add(Missing(Detailing.CrackCheckId, "(none)", "an SLS combination"));
            else if (qp.Length == 0) records.Add(Missing(Detailing.CrackCheckId, "(none)", "an SLS combination declared quasi-permanent (RC11; CES 149 §7.3.1(5); CI-7)"));
            foreach (var i in qp)
            {
                var l = loads[i];
                if (actual == null) records.Add(Blocked(Detailing.CrackCheckId, l.LoadCaseId, noFit));
                else Run(records, Detailing.CrackCheckId, l.LoadCaseId, () => WallEnds(input.Type, Detailing.Crack(l, col, actual, fck, det, p).Details));
            }

            // One constructible arrangement everywhere (PM finding 6): layout checks use the declared layout, whose finite arrangement
            // is exactly the actual layout used by RC03/04/06/11 and §9.8.2.2 (same n bars per layer).
            bool topRequired = det.TopBarsRequired ?? strength.Any(i => Detailing.HasHogging(loads[i], col));
            Run(records, Detailing.CoverCheckId, LayoutCase, () => Detailing.Cover(input.Layout, det, LayoutCase, p).Details);
            Run(records, Detailing.LimitsCheckId, LayoutCase, () => Detailing.ReinforcementLimits(input.Layout, g0.L, g0.B, fck, p, LayoutCase, topRequired).Details);
            Run(records, Detailing.SpacingCheckId, LayoutCase, () => Detailing.Spacing(input.Layout, g0.L, g0.B, det, LayoutCase, p, input.Type == FoundationType.F01 ? col : null).Details);   // R1-T3a: column zone for F01
            Run(records, Detailing.AnchorageCheckId, LayoutCase, () => Detailing.Anchorage(input.Layout, col, g0.L, g0.B, fck, det, p, LayoutCase, topRequired, input.Type).Details);

            string slsCase = sls.Length > 0 ? loads[sls[0]].LoadCaseId : "(none)";
            records.Add(RestrictedDomain.Settlement(input.Geotechnical ?? new GeotechnicalInput(), slsCase));
            if (strength.Length == 0) records.Add(Missing(RestrictedDomain.InterfaceShearCheckId, "(none)", "a ULS or seismic combination"));
            foreach (var i in strength)
            {
                if (situations[i] == DesignSituation.Seismic && !seismicDeclared) { records.Add(Blocked(RestrictedDomain.InterfaceShearCheckId, loads[i].LoadCaseId, Applicability.SeismicRestriction)); continue; }
                var ci = input.Combinations[i].Input;
                Run(records, RestrictedDomain.InterfaceShearCheckId, loads[i].LoadCaseId, () => new[] { RestrictedDomain.InterfaceShear(loads[i], ci.StructuralAction, col, fck, det, input.Interface ?? new InterfaceShearInput(), p) });
            }

            if (!input.ImportComplete)
            {
                string why = "complete reaction import (Batch 06): " + (input.ImportFindings.Count > 0 ? string.Join("; ", input.ImportFindings) : "import reported incomplete");
                foreach (var id in records.Select(r => r.Result.CheckId).Concat(sets.Select(s => s.CheckId)).Distinct().ToArray())
                    records.Add(Missing(id, "(import)", why));
            }

            foreach (var grp in records.GroupBy(r => r.Result.CheckId))
            {
                var existing = sets.FirstOrDefault(s => s.CheckId == grp.Key);
                if (existing != null) { sets.Remove(existing); sets.Add(new CalculationSet(existing.Details.Concat(grp))); }
                else sets.Add(new CalculationSet(grp));
            }

            // gate 5 (R1-T8): outside overhang/h ≤ 2.0 the pressure-based checks get an open item (FEM required)
            var domain = AnalyticalDomain.Classify(g0.L.Metre, g0.B.Metre, g0.Thickness.Metre, col);
            // CI-10 (R1-T10): the weight of the support between slab top and ground level must be declared, included or not
            bool stemOpen = input.Combinations.Zip(loads, (c, l) => l.Stem != null && c.Input.FoundingDepth.Metre > c.Input.Thickness.Metre && c.Input.StructuralActionIncludesStemWeight == null).Any(x => x);
            sets = sets.Select(s => new CalculationSet(s.Details.Select(r =>
            {
                r = AnalyticalDomain.Apply(domain, r, p);
                if (input.CarriedPermanentLoadItem != null && CarriedPermanentLoadChecks.Contains(r.Result.CheckId)) r = OpenItem.Add(r, input.CarriedPermanentLoadItem, p);
                return stemOpen && StemWeightChecks.Contains(r.Result.CheckId) ? OpenItem.Add(r, StemWeightItem, p) : r;
            }))).ToList();

            var gated = sets.Select(s => new KeyValuePair<string, CheckStatus>(s.CheckId,
                ProfileGate.Apply(CheckDefinitionRegistry.Controlled, s.Governing.Result, p).Status));
            var completeness = CheckCompleteness.Evaluate("(unsaved)", input.Type, input.FootingRef, gated, CandidateCheckSets.For(input.Type));
            return new FootingDesignResult
            {
                FootingRef = input.FootingRef, Type = input.Type, Loads = loads, ActualLayout = actual, Sets = sets, Domain = domain,
                Completeness = completeness,
                Summary = FootingDesignSummary.Build(input.FootingRef, input.Type, sets, p, completeness, input.ImportComplete),
            };
        }

        private static bool Same(Length a, Length b) => ToleranceRegistry.Compare("TOL-T01", a, b).Outcome == ComparisonOutcome.Within;

        private static CalculationRecord Missing(string id, string lc, string what) =>
            new CalculationRecord(CheckResult.Evaluate(id, null, null, CheckBasis.Screening, missingInputs: new[] { what }), lc, "n/a", Array.Empty<TraceEntry>());

        private static CalculationRecord Blocked(string id, string lc, string why) =>
            new CalculationRecord(CheckResult.Evaluate(id, null, null, blockedReason: why), lc, "n/a", Array.Empty<TraceEntry>());

        /// <summary>Runs a module; an argument or arithmetic failure becomes a BLOCKED record for each expected check ID (never an exception).</summary>
        /// <summary>
        /// F02 (B11): where the wall reaches the footing edge, the face section along the wall has no cantilever; the bars in that direction
        /// are distribution bars (minimum reinforcement and spacing still checked by RC13/RC12-SPACING). NOT APPLICABLE with that
        /// justification instead of BLOCKED. F01 keeps BLOCKED (unsupported geometry).
        /// </summary>
        private static IEnumerable<CalculationRecord> WallEnds(FoundationType type, IEnumerable<CalculationRecord> recs)
        {
            foreach (var r in recs)
            {
                if (type == FoundationType.F02 && r.Result.Status == CheckStatus.Blocked && r.Result.Reason != null && r.Result.Reason.StartsWith("Critical section", StringComparison.Ordinal))
                    yield return new CalculationRecord(CheckResult.NotApplicable(r.Result.CheckId,
                        "F02: the wall reaches the footing edge in this direction; no cantilever section exists (distribution bars; minimum reinforcement and spacing checked by RC13/RC12-SPACING) (B11)."),
                        r.LoadCaseId, r.Location, r.Trace);
                else yield return r;
            }
        }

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
