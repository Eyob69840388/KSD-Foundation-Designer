using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;

namespace Ksd.Engineering.Optimization
{
    /// <summary>R1 objectives (ALG-C34). Balanced needs an engineer-supplied r; minimum steel needs a concrete cap. No default r exists.</summary>
    public enum SizingObjective { MinimumConcrete, MinimumSteel, Balanced }

    /// <summary>Plan generation: L and B independently, square (L = B), or equal projections (L − c_x = B − c_y).</summary>
    public enum PlanMode { Independent, Square, EqualProjection }

    /// <summary>Candidate classes (ALG-C37). A preliminary screening candidate is never a verified optimum.</summary>
    public enum CandidateClass { VerifiedFeasible, PreliminaryScreening, Failed, Blocked }

    public enum SizingOutcome
    {
        /// <summary>Best candidate is VERIFIED FEASIBLE (every mandatory check PASS, approved check set, complete import).</summary>
        VerifiedOptimum,
        /// <summary>Best candidate has no computed failure or block, but checks remain NOT VERIFIED: a preliminary screening result only.</summary>
        PreliminaryOptimum,
        /// <summary>Every evaluated candidate failed: no feasible solution within the search domain.</summary>
        NoFeasibleSolution,
        /// <summary>No feasible candidate, and some candidates were BLOCKED (feasibility could not be established).</summary>
        Blocked,
        /// <summary>The evaluation budget ran out before any feasible candidate was found: feasibility within the domain is unknown (not "no solution").</summary>
        SearchIncomplete,
        /// <summary>Preferences invalid (for example Balanced without r, MinimumSteel without a concrete cap, empty domain).</summary>
        InvalidPreferences,
    }

    /// <summary>Editable sizing preferences (project settings, not code values). Code limits stay inside the checks.</summary>
    public sealed class SizingPreferences
    {
        public double PlanIncrementMm { get; set; } = 100;
        public double ThicknessIncrementMm { get; set; } = 50;
        public double MinThicknessMm { get; set; } = 300;
        public double MaxThicknessMm { get; set; } = 1500;
        /// <summary>Plan bounds (mm). Null minimum = support dimension + 2 × minimum projection, rounded up to the increment.</summary>
        public double? MinLMm { get; set; }
        public double? MinBMm { get; set; }
        public double MaxLMm { get; set; } = 6000;
        public double MaxBMm { get; set; } = 6000;
        /// <summary>Minimum projection beyond the support face on each side (mm); geometry coordination preference.</summary>
        public double MinProjectionMm { get; set; } = 100;
        public double? LockedLMm { get; set; }
        public double? LockedBMm { get; set; }
        public double? LockedThicknessMm { get; set; }
        /// <summary>Locked bottom reinforcement (both directions); null = searched from the preferences.</summary>
        public BarLayer? LockedBarsX { get; set; }
        public BarLayer? LockedBarsY { get; set; }
        public PlanMode Mode { get; set; } = PlanMode.Independent;
        /// <summary>Bar-diameter preference (FD-05 §8 catalogue by default); code φ_min/spacing limits are checked by RC12.</summary>
        public IReadOnlyList<double> BarDiameters { get; set; } = Detailing.ProjectBarDiameters;
        public IReadOnlyList<double> SpacingsMm { get; set; } = new double[] { 100, 150, 200, 250 };
        public SizingObjective Objective { get; set; } = SizingObjective.MinimumConcrete;
        /// <summary>r (kg/m³) for J = M_s + r·V_c. Required for Balanced; never defaulted (uncalibrated, A08).</summary>
        public double? BalanceKgPerM3 { get; set; }
        /// <summary>Concrete cap (m³), required for MinimumSteel (ALG-C34).</summary>
        public double? ConcreteCapM3 { get; set; }
        /// <summary>
        /// T2c (PM instruction of 2026-12-21): the engineer allows this footing to be outside overhang/h ≤ 2.0. The preference for footings inside the limit is then
        /// not applied to it. The checks do not change: outside the limit they stay NOT VERIFIED (FEM required).
        /// </summary>
        public bool AllowOutsideAnalyticalDomain { get; set; }
        /// <summary>Bound on full pipeline evaluations. Expiry is reported as "optimality not established".</summary>
        public int MaxEvaluations { get; set; } = 20000;

        public IReadOnlyList<string> Validate()
        {
            var e = new List<string>();
            if (!(PlanIncrementMm > 0) || !(ThicknessIncrementMm > 0)) e.Add("Increments must be positive.");
            if (MinThicknessMm < 300) e.Add("Minimum thickness below 300 mm is not permitted in R1 (ALG-C34).");
            if (MaxThicknessMm < MinThicknessMm) e.Add("Maximum thickness below the minimum.");
            if (Objective == SizingObjective.Balanced && !(BalanceKgPerM3 > 0)) e.Add("Balanced objective needs an explicitly supplied weighting coefficient r (kg/m³); no default is used.");
            if (Objective == SizingObjective.MinimumSteel && !(ConcreteCapM3 > 0)) e.Add("Minimum-steel objective needs a concrete cap (ALG-C34).");
            if (BarDiameters == null || BarDiameters.Count == 0 || SpacingsMm == null || SpacingsMm.Count == 0) e.Add("Bar diameter and spacing preferences required.");
            if ((LockedBarsX == null) != (LockedBarsY == null)) e.Add("Lock both bar directions or neither.");
            if (MaxEvaluations < 1) e.Add("Evaluation budget must be positive.");
            return e;
        }
    }

    /// <summary>Material quantities (ALG-C36, straight bars without bends): V_c = L·B·h; M_s = Σ n·(span − 2c)·0.00617·φ² kg.</summary>
    public static class Quantities
    {
        public const double KgPerMetrePerMm2 = 0.00617;

        public static double ConcreteM3(double Lmm, double Bmm, double hmm) => Lmm * Bmm * hmm * 1e-9;

        public static double SteelKg(ReinforcementLayout lay, Length L, Length B)
        {
            double kg = 0;
            foreach (var f in new[] { lay.Bottom, lay.Top })
            {
                if (f == null) continue;
                foreach (var dir in new[] { LayerDirection.X, LayerDirection.Y })
                {
                    var arr = Detailing.Arrange(f, dir, L, B);
                    if (arr == null) return double.PositiveInfinity;
                    double span = (dir == LayerDirection.X ? L : B).Millimetre - 2 * f.Cover.Millimetre;
                    kg += arr.Count * span / 1000 * KgPerMetrePerMm2 * arr.Layer.DiameterMm * arr.Layer.DiameterMm;
                }
            }
            return kg;
        }

        public static double Objective(SizingPreferences p, double vc, double ms) => p.Objective switch
        {
            SizingObjective.MinimumConcrete => vc,
            SizingObjective.MinimumSteel => ms,
            _ => ms + p.BalanceKgPerM3!.Value * vc,
        };

        /// <summary>Lexicographic ranking key (ALG-C34 table), ascending.</summary>
        public static (double, double, double) Key(SizingPreferences p, double vc, double ms) => p.Objective switch
        {
            SizingObjective.MinimumConcrete => (Round(vc), Round(ms), 0),
            SizingObjective.MinimumSteel => (Round(ms), Round(vc), 0),
            _ => (Round(ms + p.BalanceKgPerM3!.Value * vc), Round(vc), Round(ms)),
        };

        // ranking only (keys are compared after removing floating-point noise); utilizations are never rounded
        private static double Round(double v) => Math.Round(v, 9);
    }

    /// <summary>One evaluated candidate with its unrounded utilizations and the integrated design summary.</summary>
    public sealed class SizingCandidate
    {
        public double LMm { get; internal set; }
        public double BMm { get; internal set; }
        public double ThicknessMm { get; internal set; }
        public ReinforcementLayout Layout { get; internal set; } = null!;
        public CandidateClass Class { get; internal set; }
        public double ConcreteM3 { get; internal set; }
        public double SteelKg { get; internal set; }
        public double ObjectiveValue { get; internal set; }
        /// <summary>Largest computed utilization over all checks, records and combinations (unrounded).</summary>
        public double? MaxUtilization { get; internal set; }
        public string GoverningCheck { get; internal set; } = "";
        public string GoverningCase { get; internal set; } = "";
        /// <summary>Checks with a computed FAIL (Failed) or BLOCKED (Blocked) record.</summary>
        public IReadOnlyList<string> Reasons { get; internal set; } = Array.Empty<string>();
        public FootingDesignSummary? Summary { get; internal set; }
        internal IReadOnlyList<CalculationRecord>? FailedRecords { get; set; }
        /// <summary>Per-member evaluations of a common (group) candidate, in member order.</summary>
        public IReadOnlyList<SizingCandidate>? MemberCandidates { get; internal set; }
        /// <summary>Pipeline result of a single-member evaluation (kept for governing-record reporting).</summary>
        public FootingDesignResult? Result { get; internal set; }
        public string Id => $"L{LMm:0}-B{BMm:0}-h{ThicknessMm:0}-X{Layout.Bottom.BarsX.DiameterMm:0}@{Layout.Bottom.BarsX.SpacingMm:0}-Y{Layout.Bottom.BarsY.DiameterMm:0}@{Layout.Bottom.BarsY.SpacingMm:0}";
    }

    /// <summary>A mandatory check that the code-profile gate blocks for every candidate of the domain, with the pending parameters responsible.</summary>
    public sealed class SizingDependency
    {
        public string CheckId { get; internal set; } = "";
        /// <summary>Unresolved code-profile parameters required by the check definition (exact IDs).</summary>
        public IReadOnlyList<string> Parameters { get; internal set; } = Array.Empty<string>();
        /// <summary>"P12 EC7 design approach (DA1/DA2/DA3) [PD-2]" per parameter.</summary>
        public IReadOnlyList<string> Descriptions { get; internal set; } = Array.Empty<string>();
        public string Member { get; internal set; } = "";
        public override string ToString() => $"{CheckId} ← {string.Join(", ", Descriptions)}";
    }

    public sealed class SizingResult
    {
        /// <summary>Preflight result: checks blocked for every candidate by pending parameters (empty when the search ran).</summary>
        public IReadOnlyList<SizingDependency> BlockingDependencies { get; internal set; } = Array.Empty<SizingDependency>();
        public string FootingRef { get; internal set; } = "";
        public SizingOutcome Outcome { get; internal set; }
        /// <summary>Best verified candidate, or the best preliminary candidate when none is verified (see <see cref="Outcome"/>).</summary>
        public SizingCandidate? Best { get; internal set; }
        public bool OptimalityEstablished { get; internal set; }
        public int PipelineEvaluations { get; internal set; }
        public int GeotechnicalScreens { get; internal set; }
        public IReadOnlyDictionary<CandidateClass, int> Counts { get; internal set; } = new Dictionary<CandidateClass, int>();
        /// <summary>Cheaper triples that were BLOCKED or FAILED only on reinforcement-dependent checks were kept as evaluated (never silently discarded).</summary>
        public int CheaperBlockedCandidates { get; internal set; }
        /// <summary>Smallest plan (per mode) at the minimum thickness passing every geotechnical check: the bearing-based starting plan.</summary>
        public (double LMm, double BMm)? InitialPlanFromBearing { get; internal set; }
        public IReadOnlyList<string> Messages { get; internal set; } = Array.Empty<string>();
        public IReadOnlyList<SizingCandidate> Evaluated { get; internal set; } = Array.Empty<SizingCandidate>();
    }

    /// <summary>
    /// Deterministic automatic sizing for F01/F02 (ALG-C34) using the full <see cref="FootingPipeline"/> for every candidate and every
    /// combination. Search: finite grid (L, B at the plan increment, h at the thickness increment, h ≥ 300 mm) × bottom bar pairs generated
    /// per direction from the preferences and paired (actual arrangements, layer-dependent d). Pruning is limited to proven rules:
    /// (1) triples are visited in ascending order of a proven objective lower bound (V_c exact, M_s of the lightest bar pair) and the search
    /// stops when the next bound exceeds the incumbent; (2) a geotechnical/stability FAIL is independent of reinforcement, so the whole
    /// (L, B, h) triple fails; (3) within a triple, pairs are visited by ascending steel mass and the first feasible pair is that triple's
    /// best. No monotonicity in L, B or h is assumed; no combination is screened out.
    /// Preference (AUD-R1-030, PO decision of 2026-12-21): triples with overhang/h ≤ 2.0 (<see cref="AnalyticalDomain"/>, for every member) are
    /// searched first. Triples outside, which need a FEM analysis, are searched only when no inside triple is feasible.
    /// T2c: a member with <see cref="SizingPreferences.AllowOutsideAnalyticalDomain"/> does not restrict the first search.
    /// </summary>
    public static class FootingSizer
    {
        private static readonly HashSet<string> ReinforcementIndependent = new HashSet<string>(StringComparer.Ordinal)
        {
            GeotechnicalChecks.BearingSls, GeotechnicalChecks.BearingUls, GeotechnicalChecks.BearingSeismic, GeotechnicalChecks.Sliding,
            GeotechnicalChecks.Overturning, GeotechnicalChecks.Uplift, RestrictedDomain.SettlementCheckId, Detailing.LocalBearingCheckId,
        };

        public static SizingResult Size(FootingModuleModel template, SizingPreferences pref) => Size(template, pref, CancellationToken.None);

        /// <summary>Cancellable sizing: the token is checked before each pipeline evaluation (throws <see cref="OperationCanceledException"/>).</summary>
        public static SizingResult Size(FootingModuleModel template, SizingPreferences pref, CancellationToken ct)
        {
            if (template == null || pref == null) throw new ArgumentNullException();
            var errors = pref.Validate().ToList();
            var plans = Plans(template, template.Support(), pref, errors);
            var hs = Thicknesses(template, pref, errors);
            return Search(new[] { template }, pref, plans, hs, errors, null, ct, new[] { pref.AllowOutsideAnalyticalDomain });
        }

        /// <summary>
        /// Core bounded search over common candidates for one or more members (a group). A candidate is feasible only if it is feasible
        /// for every member under all of that member's combinations. <paramref name="floorKey"/> (grouping) is a proven lower bound: a
        /// pair ranked below a member's established individual optimum cannot be feasible for that member.
        /// </summary>
        internal static SizingResult Search(IReadOnlyList<FootingModuleModel> members, SizingPreferences pref, List<(double L, double B)> plans,
            List<double> hs, List<string> errors, (double, double, double)? floorKey, CancellationToken ct = default, IReadOnlyList<bool>? allowOutside = null)
        {
            var template = members[0];
            var res = new SizingResult { FootingRef = string.Join("+", members.Select(m => m.FootingRef)) };
            var msgs = new List<string>();
            var pairs = BarPairs(pref);
            if (members.Any(m => m.Layout == null)) errors.Add("Template layout (cover, outer direction, optional top layer) required.");
            if (errors.Count > 0 || plans.Count == 0 || hs.Count == 0)
            {
                if (plans.Count == 0) errors.Add("Empty plan domain after bounds, locks and support constraints.");
                if (hs.Count == 0) errors.Add("Empty thickness domain (bounds, lock or founding depth).");
                res.Outcome = SizingOutcome.InvalidPreferences; res.Messages = errors; return res;
            }

            ReinforcementLayout Lay(double h, BarLayer x, BarLayer y) => new ReinforcementLayout(Length.Millimetres(h),
                new FaceReinforcement(template.Layout.Bottom.Cover, x, y, template.Layout.Bottom.Outer), template.Layout.Top);

            // dependency preflight: one probe evaluation per member proves whether pending parameters block every candidate
            var probeL = plans.OrderBy(q => q.L * q.B).ThenBy(q => q.L).ThenBy(q => q.B).First();
            var deps = new List<SizingDependency>();
            var probes = new List<SizingCandidate>();
            foreach (var m in members)
            {
                var lay0 = Lay(hs[0], pairs[0].X, pairs[0].Y);
                var probe = Evaluate(m.WithGeometry(Length.Millimetres(probeL.L), Length.Millimetres(probeL.B), Length.Millimetres(hs[0]), lay0), pref,
                    probeL.L, probeL.B, hs[0], lay0, Quantities.ConcreteM3(probeL.L, probeL.B, hs[0]), Quantities.SteelKg(lay0, Length.Millimetres(probeL.L), Length.Millimetres(probeL.B)));
                probes.Add(probe);
                if (probe.Result != null) deps.AddRange(PreflightDependencies(m, probe.Result));
            }
            if (deps.Count > 0)
            {
                res.Outcome = SizingOutcome.Blocked;
                res.BlockingDependencies = deps;
                res.PipelineEvaluations = members.Count;
                res.Evaluated = probes;
                res.Counts = Enum.GetValues(typeof(CandidateClass)).Cast<CandidateClass>().ToDictionary(k => k, k => probes.Count(e => e.Class == k));
                foreach (var c in probes) Drop(c);
                res.Messages = new[]
                {
                    "Dependency preflight: no candidate in the search domain can obtain a valid (unblocked) result, because mandatory checks whose evaluation does not depend on the searched dimensions or bars require pending code parameters. The search was not run.",
                }.Concat(deps.Select(d => (members.Count > 1 ? d.Member + ": " : "") + d)).Concat(new[]
                {
                    "Resolve these parameters through controlled CES verification or a Product Owner decision (Project setup → code verification). No gate is bypassed.",
                }).ToArray();
                return res;
            }

            // proven lower bound per triple: exact V_c and the lightest bar pair (top layer included as fixed)
            var triples = new List<(double L, double B, double h, double Vc, double MsMin, (double, double, double) Lb)>();
            foreach (var (L, B) in plans)
                foreach (var h in hs)
                {
                    double vc = Quantities.ConcreteM3(L, B, h);
                    if (pref.Objective == SizingObjective.MinimumSteel && vc > pref.ConcreteCapM3!.Value + 1e-12) continue;
                    double msMin = pairs.Min(pr => Quantities.SteelKg(Lay(h, pr.X, pr.Y), Length.Millimetres(L), Length.Millimetres(B)));
                    if (double.IsInfinity(msMin)) continue;
                    triples.Add((L, B, h, vc, msMin, Quantities.Key(pref, vc, msMin)));
                }
            triples = triples.OrderBy(t => t.Lb).ThenBy(t => t.L).ThenBy(t => t.B).ThenBy(t => t.h).ToList();

            var evaluated = new List<SizingCandidate>();
            var geoCache = new Dictionary<(double, double, double), string?>();
            SizingCandidate? bestPre = null, bestVer = null;
            int evals = 0, screens = 0, cheaperBlocked = 0;
            bool budgetHit = false;

            // bearing-based initial plan (reported; the bound ordering already starts from the smallest plans)
            double h0 = hs[0];
            foreach (var (L, B) in plans.OrderBy(p => p.L * p.B).ThenBy(p => p.L).ThenBy(p => p.B))
            {
                screens++;
                if (members.All(m => GeotechFailure(m, L, B, h0, Lay(h0, pairs[0].X, pairs[0].Y)) == null)) { res.InitialPlanFromBearing = (L, B); break; }
            }

            // Independent mode warm start: square plans first (in bound order) until a feasible incumbent exists, then every triple in bound
            // order. Only the visiting order changes; the stopping rule and the proven bounds are unchanged.
            IEnumerable<(double L, double B, double h, double Vc, double MsMin, (double, double, double) Lb)> Sequence(List<(double L, double B, double h, double Vc, double MsMin, (double, double, double) Lb)> triples)
            {
                var done = new HashSet<(double, double, double)>();
                if (pref.Mode == PlanMode.Independent && pref.LockedLMm == null && pref.LockedBMm == null)
                    foreach (var q in triples.Where(x => Math.Abs(x.L - x.B) < 1e-6))
                    {
                        if ((bestVer ?? bestPre) != null) break;
                        done.Add((q.L, q.B, q.h)); yield return q;
                    }
                foreach (var q in triples) if (!done.Contains((q.L, q.B, q.h))) yield return q;
            }

            var supports = members.Select(m => m.Support()).ToArray();
            bool Within(ColumnFootprint s, double L, double B, double h) => AnalyticalDomain.Classify(L / 1000, B / 1000, h / 1000, s).Verdict == AnalyticalApplicabilityCandidate.Verdict.WithinCandidateDomain;
            // T2c: a member whose engineer allows a thinner footing accepts every triple; its individual optimum was found the same way, so the floor stays proven
            bool Inside(double L, double B, double h) => supports.Select((s, i) => (allowOutside != null && allowOutside[i]) || Within(s, L, B, h)).All(x => x);
            var inside = triples.Where(t => Inside(t.L, t.B, t.h)).ToList(); var outside = triples.Where(t => !Inside(t.L, t.B, t.h)).ToList();
            foreach (var tier in new[] { inside, outside })
            {
            if ((bestVer ?? bestPre) != null || evals >= pref.MaxEvaluations) break;
            bool tierStop = false;
            // the inside search leaves half of the budget for the outside search as long as it has found nothing feasible
            int Limit() => tier == inside && outside.Count > 0 && (bestVer ?? bestPre) == null ? Math.Max(1, pref.MaxEvaluations / 2) : pref.MaxEvaluations;
            // a member optimum is a bound only inside: outside, a member can be feasible below its own preferred (inside) optimum
            var tierFloor = tier == inside ? floorKey : null;
            foreach (var t in Sequence(tier))
            {
                var inc = bestVer ?? bestPre;
                if (inc != null && Cmp(t.Lb, Quantities.Key(pref, inc.ConcreteM3, inc.SteelKg)) > 0) break;   // proven: no remaining triple can be better
                if (!geoCache.TryGetValue((t.L, t.B, t.h), out var geo))
                {
                    screens++;
                    geo = members.Select(m => GeotechFailure(m, t.L, t.B, t.h, Lay(t.h, pairs[0].X, pairs[0].Y))).FirstOrDefault(g => g != null);
                    geoCache[(t.L, t.B, t.h)] = geo;
                }
                if (geo != null) { evaluated.Add(new SizingCandidate { LMm = t.L, BMm = t.B, ThicknessMm = t.h, Layout = Lay(t.h, pairs[0].X, pairs[0].Y), Class = CandidateClass.Failed, ConcreteM3 = t.Vc, SteelKg = t.MsMin, Reasons = new[] { geo } }); continue; }

                var ordered = pairs.Select(pr => (pr, lay: Lay(t.h, pr.X, pr.Y))).Select(x => (x.pr, x.lay, ms: Quantities.SteelKg(x.lay, Length.Millimetres(t.L), Length.Millimetres(t.B))))
                    .Where(x => !double.IsInfinity(x.ms)).OrderBy(x => Math.Round(x.ms, 9)).ThenBy(x => x.pr.X.DiameterMm).ThenBy(x => x.pr.X.SpacingMm).ThenBy(x => x.pr.Y.DiameterMm).ThenBy(x => x.pr.Y.SpacingMm).ToList();
                var deadOuter = new HashSet<(double, double)>();                 // failing outer-direction options (proven: own bars only)
                var deadInner = new HashSet<(double, double, double)>();         // failing (φ_outer, inner option)
                var outer = template.Layout.Bottom.Outer;
                double faceFailDavg = double.NegativeInfinity;                    // RC07 U = β·N/(u0·d)/v_Rd,max decreases with d (proven: β does not depend on d at given L, B, h; see FaceBeta)
                double Davg(ReinforcementLayout l) => (l.Bottom.EffectiveDepthMm(LayerDirection.X, t.h) + l.Bottom.EffectiveDepthMm(LayerDirection.Y, t.h)) / 2;
                foreach (var (pr, lay, ms) in ordered)
                {
                    var o = outer == LayerDirection.X ? pr.X : pr.Y; var n = outer == LayerDirection.X ? pr.Y : pr.X;
                    if (deadOuter.Contains((o.DiameterMm, o.SpacingMm)) || deadInner.Contains((o.DiameterMm, n.DiameterMm, n.SpacingMm))) continue;
                    if (Davg(lay) <= faceFailDavg + 1e-9) continue;
                    inc = bestVer ?? bestPre;
                    if (inc != null && Cmp(Quantities.Key(pref, t.Vc, ms), Quantities.Key(pref, inc.ConcreteM3, inc.SteelKg)) > 0) break;
                    if (tierFloor.HasValue && Cmp(Quantities.Key(pref, t.Vc, ms), tierFloor.Value) < 0) continue;   // below a member's proven optimum
                    if (evals >= Limit()) { budgetHit = tierStop = true; break; }
                    ct.ThrowIfCancellationRequested();
                    evals += members.Count;
                    var c = EvaluateAll(members, pref, t.L, t.B, t.h, lay, t.Vc, ms);
                    evaluated.Add(c);
                    if (c.Class == CandidateClass.VerifiedFeasible) { if (bestVer == null || Better(pref, c, bestVer)) bestVer = c; break; }
                    if (c.Class == CandidateClass.PreliminaryScreening) { if (bestPre == null || Better(pref, c, bestPre)) bestPre = c; break; }
                    if (c.Class == CandidateClass.Blocked && (bestVer ?? bestPre) == null) cheaperBlocked++;
                    // proven: none of the failing records depends on the searched bottom bars, so no pair of this triple can pass
                    bool stop = (c.Class == CandidateClass.Failed && c.FailedRecords!.All(OptionIndependent))
                             || (c.Class == CandidateClass.Blocked && c.Reasons.All(r => ReinforcementIndependent.Contains(r)));
                    if (c.Class == CandidateClass.Failed && c.FailedRecords!.Any(r => r.Result.CheckId == ConcentricPunching.FaceCheckId))
                        faceFailDavg = Math.Max(faceFailDavg, Davg(lay));
                    if (c.Class == CandidateClass.Failed && c.FailedRecords != null)
                        foreach (var dirFail in DirectionalFailures(c.FailedRecords))
                        {
                            if (dirFail == outer) deadOuter.Add((o.DiameterMm, o.SpacingMm));
                            else deadInner.Add((o.DiameterMm, n.DiameterMm, n.SpacingMm));
                        }
                    Drop(c);                                                     // keep memory bounded: details only for incumbents
                    if (stop) break;
                }
                if (tierStop) break;
            }
            }

            var best = bestVer ?? bestPre;
            if (best != null && !Inside(best.LMm, best.BMm, best.ThicknessMm))
                msgs.Add((budgetHit ? "No feasible footing with overhang/h ≤ 2.0 was found within the evaluation budget" : "No footing with overhang/h ≤ 2.0 is feasible in the search domain") + ": the result is outside the rigid-footing method (FEM required).");
            else if (best != null && outside.Any(t => Cmp(t.Lb, Quantities.Key(pref, best.ConcreteM3, best.SteelKg)) < 0))
                msgs.Add("Footings with overhang/h ≤ 2.0 are preferred: lighter footings outside this limit (FEM required) were not considered.");
            if (best != null && allowOutside != null && members.Where((_, i) => allowOutside[i] && !Within(supports[i], best.LMm, best.BMm, best.ThicknessMm)).Select(m => m.FootingRef).ToArray() is { Length: > 0 } thin)
                msgs.Add($"Overhang/h > 2.0 is allowed by the engineer for {string.Join(", ", thin)}: the result is outside the rigid-footing method (FEM required) and stays NOT VERIFIED.");
            if (bestVer != null && bestPre != null && Better(pref, bestPre, bestVer))
                msgs.Add($"A cheaper preliminary candidate {bestPre.Id} exists but is not verified; the verified optimum is reported.");
            res.Best = best;
            res.PipelineEvaluations = evals; res.GeotechnicalScreens = screens; res.CheaperBlockedCandidates = cheaperBlocked;
            res.Evaluated = evaluated;
            res.Counts = Enum.GetValues(typeof(CandidateClass)).Cast<CandidateClass>().ToDictionary(k => k, k => evaluated.Count(e => e.Class == k));
            res.OptimalityEstablished = best != null && !budgetHit && cheaperBlocked == 0;
            if (budgetHit) msgs.Add($"Evaluation budget ({pref.MaxEvaluations}) reached: " + (best != null ? "feasible, optimality not established." : "no feasible candidate found within the budget."));
            if (cheaperBlocked > 0 && best != null) msgs.Add($"{cheaperBlocked} cheaper candidate(s) were BLOCKED: optimality not established.");
            if (best == null)
            {
                res.Outcome = budgetHit ? SizingOutcome.SearchIncomplete : res.Counts[CandidateClass.Blocked] > 0 ? SizingOutcome.Blocked : SizingOutcome.NoFeasibleSolution;
                if (budgetHit) msgs.Add("Search incomplete: increase the evaluation budget or narrow the domain (bounds, locks, plan mode).");
                else msgs.Add(res.Outcome == SizingOutcome.Blocked
                    ? "No feasible solution established within the search domain; blocked candidates: " + string.Join("; ", evaluated.Where(e => e.Class == CandidateClass.Blocked).SelectMany(e => e.Reasons).Distinct().Take(6))
                    : "No feasible solution within the search domain.");
            }
            else
            {
                res.Outcome = best.Class == CandidateClass.VerifiedFeasible ? SizingOutcome.VerifiedOptimum : SizingOutcome.PreliminaryOptimum;
                if (res.Outcome == SizingOutcome.PreliminaryOptimum)
                    msgs.Add("Preliminary screening optimum: mandatory checks remain NOT VERIFIED (unverified parameters, open inputs or unapproved check set). Not a verified optimum.");
            }
            res.Messages = msgs;
            return res;
        }

        private static int Cmp((double, double, double) a, (double, double, double) b) => a.CompareTo(b);

        /// <summary>
        /// Checks whose evaluation path (records produced, applicability, input/parameter reads) is fixed by the footing type, support and
        /// combinations and does not depend on the searched L, B, h or bottom bars; only their numerical values change. For these, a gate
        /// BLOCKED caused by unresolved required parameters on one candidate holds for every candidate (Pass and Fail are both gated to
        /// BLOCKED; a check that cannot compute without the parameter is BLOCKED itself):
        /// GT01-ULS / GT02 (every ULS / seismic combination, engineer q_Rd and tan δ), RC10 (every compression combination; since R1-T5 its value also depends on L, B and h, its gate does not, and it never reads the bars),
        /// RC02 (bottom face always; casting minimum from the declared casting condition), RC12-SPACING (every layer always), and RC07 for F01
        /// (loaded face always; a partial-contact candidate is BLOCKED by scope instead, so the gate stays BLOCKED). F02 RC06/RC07 (B11 geometry), RC06, RC04, RC03, RC11,
        /// RC12-ANCHORAGE and RC13 are excluded (their records or applicability depend on geometry or bars). Verified empirically by
        /// B11A tests over randomized domains.
        /// </summary>
        internal static bool GeometryInvariantGate(string checkId, FoundationType type) =>
            checkId == GeotechnicalChecks.BearingUls || checkId == GeotechnicalChecks.Sliding || checkId == Detailing.LocalBearingCheckId
            || checkId == Detailing.CoverCheckId || checkId == Detailing.SpacingCheckId
            || (checkId == ConcentricPunching.FaceCheckId && type == FoundationType.F01);

        internal static IEnumerable<SizingDependency> PreflightDependencies(FootingModuleModel m, FootingDesignResult probe)
        {
            var profile = m.Profile;
            foreach (var row in probe.Summary.Rows.Where(r => r.Status == CheckStatus.Blocked && GeometryInvariantGate(r.CheckId, m.Type)))
            {
                var set = probe[row.CheckId];
                if (set == null) continue;
                var gated = ProfileGate.Apply(CheckDefinitionRegistry.Controlled, set.Governing.Result, profile);
                if (gated.UnresolvedParameters.Count == 0) continue;
                yield return new SizingDependency
                {
                    CheckId = row.CheckId, Member = m.FootingRef, Parameters = gated.UnresolvedParameters.ToArray(),
                    Descriptions = gated.UnresolvedParameters.Select(id =>
                    {
                        if (!profile.Contains(id)) return id + " (missing from the profile)";
                        var p = profile.Get(id);
                        return $"{id} {p.Name}{(p.PendingDecisionId != null ? " [" + p.PendingDecisionId + "]" : "")} ({p.SourceType})";
                    }).ToArray(),
                };
            }
        }

        private static void Drop(SizingCandidate c)
        {
            c.Result = null; c.FailedRecords = null;
            if (c.MemberCandidates != null) foreach (var m in c.MemberCandidates) { m.Result = null; m.FailedRecords = null; }
        }

        /// <summary>
        /// Bottom-steel records whose value depends only on the bars spanning one direction (and, for the inner layer, the outer bar
        /// diameter through d): RC03 and RC04 sections, RC11 bottom steel, RC12 §9.8.2.2 bottom bars, RC13 bottom A_s,min, RC12 spacing of a
        /// bottom layer. Punching (ρ = √(ρxρy)) and mat fit depend on both directions and are never used for option pruning.
        /// </summary>
        /// <summary>A record whose value does not depend on the bottom bar options: geotechnical/stability, RC10, RC09, and top-steel,
        /// starter or top-bar records (the top layer and starters are fixed engineer data).</summary>
        internal static bool OptionIndependent(CalculationRecord r)
        {
            string id = r.Result.CheckId, loc = r.Location;
            if (ReinforcementIndependent.Contains(id) || id == RestrictedDomain.InterfaceShearCheckId) return true;
            if ((id == Flexure.CheckId || id == Detailing.CrackCheckId) && loc.Contains("top steel")) return true;
            if (id == Detailing.AnchorageCheckId && (loc.Contains("starter") || loc.StartsWith("top bars"))) return true;
            if ((id == Detailing.LimitsCheckId || id == Detailing.SpacingCheckId) && loc.StartsWith("top bars")) return true;
            return false;
        }

        internal static IEnumerable<LayerDirection> DirectionalFailures(IEnumerable<CalculationRecord> fails)
        {
            foreach (var r in fails)
            {
                string id = r.Result.CheckId, loc = r.Location;
                LayerDirection? d = null;
                if (id == OneWayShear.CheckId || (id == Flexure.CheckId && loc.Contains("bottom steel")))
                    d = loc.StartsWith("X") ? LayerDirection.X : loc.StartsWith("Y") ? LayerDirection.Y : (LayerDirection?)null;
                else if (id == Detailing.CrackCheckId && loc.Contains("bottom steel"))
                    d = loc.StartsWith("X") ? LayerDirection.X : loc.StartsWith("Y") ? LayerDirection.Y : (LayerDirection?)null;
                else if ((id == Detailing.AnchorageCheckId || id == Detailing.LimitsCheckId || id == Detailing.SpacingCheckId) && loc.StartsWith("bottom bars spanning "))
                    d = loc.StartsWith("bottom bars spanning X") ? LayerDirection.X : LayerDirection.Y;
                if (d.HasValue) yield return d.Value;
            }
        }

        private static bool Better(SizingPreferences p, SizingCandidate a, SizingCandidate b)
        {
            int c = Cmp(Quantities.Key(p, a.ConcreteM3, a.SteelKg), Quantities.Key(p, b.ConcreteM3, b.SteelKg));
            return c < 0 || (c == 0 && string.CompareOrdinal(a.Id, b.Id) < 0);
        }

        /// <summary>Evaluates a common candidate for every member; the class is the worst member class (Failed &gt; Blocked &gt; Preliminary &gt; Verified).</summary>
        internal static SizingCandidate EvaluateAll(IReadOnlyList<FootingModuleModel> members, SizingPreferences pref, double L, double B, double h, ReinforcementLayout lay, double vc, double ms)
        {
            if (members.Count == 1) return Evaluate(members[0].WithGeometry(Length.Millimetres(L), Length.Millimetres(B), Length.Millimetres(h), lay), pref, L, B, h, lay, vc, ms);
            var per = members.Select(m => Evaluate(m.WithGeometry(Length.Millimetres(L), Length.Millimetres(B), Length.Millimetres(h), lay), pref, L, B, h, lay, vc, ms)).ToArray();
            int Rank(CandidateClass k) => k == CandidateClass.Failed ? 0 : k == CandidateClass.Blocked ? 1 : k == CandidateClass.PreliminaryScreening ? 2 : 3;
            var worst = per.OrderBy(x => Rank(x.Class)).First();
            var govU = per.Where(x => x.MaxUtilization.HasValue).OrderByDescending(x => x.MaxUtilization!.Value).FirstOrDefault();
            return new SizingCandidate
            {
                LMm = L, BMm = B, ThicknessMm = h, Layout = lay, ConcreteM3 = vc, SteelKg = ms, ObjectiveValue = Quantities.Objective(pref, vc, ms),
                Class = worst.Class,
                Reasons = per.Where(x => x.Class == worst.Class).SelectMany(x => x.Reasons).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                FailedRecords = per.Where(x => x.FailedRecords != null).SelectMany(x => x.FailedRecords!).ToArray(),
                MaxUtilization = govU?.MaxUtilization, GoverningCheck = govU?.GoverningCheck ?? "", GoverningCase = govU?.GoverningCase ?? "",
                MemberCandidates = per,
            };
        }

        /// <summary>Full pipeline evaluation and classification of one candidate.</summary>
        public static SizingCandidate Evaluate(FootingModuleModel m, SizingPreferences pref, double L, double B, double h, ReinforcementLayout lay, double vc, double ms)
        {
            var c = new SizingCandidate { LMm = L, BMm = B, ThicknessMm = h, Layout = lay, ConcreteM3 = vc, SteelKg = ms, ObjectiveValue = Quantities.Objective(pref, vc, ms) };
            var errs = m.Validate();
            if (errs.Count > 0) { c.Class = CandidateClass.Blocked; c.Reasons = errs; return c; }
            var r = FootingPipeline.Evaluate(m.ToDesignInput());
            c.Result = r;
            Classify(c, r);
            return c;
        }

        internal static void Classify(SizingCandidate c, FootingDesignResult r)
        {
            c.Summary = r.Summary;
            var recs = r.Sets.SelectMany(s => s.Details).ToArray();
            var withU = recs.Where(x => x.Result.Utilization.HasValue).OrderByDescending(x => x.Result.Utilization!.Value.Value).ThenBy(x => x.Result.CheckId, StringComparer.Ordinal).FirstOrDefault();
            if (withU != null) { c.MaxUtilization = withU.Result.Utilization!.Value.Value; c.GoverningCheck = withU.Result.CheckId; c.GoverningCase = withU.LoadCaseId; }
            var fails = recs.Where(x => x.Result.Status == CheckStatus.Fail).Select(x => x.Result.CheckId).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();
            var blocks = recs.Where(x => x.Result.Status == CheckStatus.Blocked).Select(x => x.Result.CheckId).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();
            if (fails.Length > 0) { c.Class = CandidateClass.Failed; c.Reasons = fails; c.FailedRecords = recs.Where(x => x.Result.Status == CheckStatus.Fail).ToArray(); }
            else if (blocks.Length > 0) { c.Class = CandidateClass.Blocked; c.Reasons = blocks; }
            else if (r.Summary.FinalPass) c.Class = CandidateClass.VerifiedFeasible;
            else
            {
                c.Class = CandidateClass.PreliminaryScreening;
                c.Reasons = r.Summary.Rows.Where(x => x.Status != CheckStatus.Pass && x.Status != CheckStatus.NotApplicable).Select(x => x.CheckId).ToArray();
            }
        }

        /// <summary>Geotechnical and stability checks only (reinforcement-independent). Returns the first failing check ID, or null.</summary>
        private static string? GeotechFailure(FootingModuleModel template, double L, double B, double h, ReinforcementLayout lay)
        {
            var m = template.WithGeometry(Length.Millimetres(L), Length.Millimetres(B), Length.Millimetres(h), lay);
            var sup = m.Support();   // EV-02B: same corrected backfill volume as the pipeline (support footprint deducted)
            var loads = m.Combinations.Select(c => FoundationLoadAccounting.Evaluate(FootingPipeline.WithSupportStem(c.Input, sup))).ToArray();
            var geo = GeotechnicalChecks.Evaluate(loads.Select((l, i) => new GeotechnicalCase(l, m.Combinations[i].Situation)), m.Geotechnical ?? new GeotechnicalInput(), AnalyticalDomain.PeakPressureFactor);
            return geo.Sets.SelectMany(s => s.Details).Where(d => d.Result.Status == CheckStatus.Fail).Select(d => d.Result.CheckId).OrderBy(x => x, StringComparer.Ordinal).FirstOrDefault();
        }

        private static double Up(double v, double inc) => Math.Ceiling(v / inc - 1e-9) * inc;

        internal static List<(double L, double B)> Plans(FootingModuleModel t, ColumnFootprint s, SizingPreferences p, List<string> errors)
        {
            double inc = p.PlanIncrementMm, cx = s.Cx.Millimetre, cy = s.Cy.Millimetre;
            // the support must stay inside with the minimum projection on both sides (eccentric supports included)
            // F02: the wall may run to the footing ends (no projection required along the wall; B11 decides punching applicability)
            bool f02 = t.Type == FoundationType.F02;
            double projL = f02 && cx >= cy ? 0 : p.MinProjectionMm, projB = f02 && cy > cx ? 0 : p.MinProjectionMm;
            double needL = 2 * (Math.Abs(s.X0.Millimetre) + cx / 2 + projL), needB = 2 * (Math.Abs(s.Y0.Millimetre) + cy / 2 + projB);
            double lo = Up(Math.Max(p.MinLMm ?? 0, needL), inc), bo = Up(Math.Max(p.MinBMm ?? 0, needB), inc);
            IEnumerable<double> Range(double a, double b) { for (double v = a; v <= b + 1e-9; v += inc) yield return Math.Round(v, 6); }
            var Ls = p.LockedLMm is double ll ? new[] { ll } : Range(lo, p.MaxLMm).ToArray();
            var Bs = p.LockedBMm is double bl ? new[] { bl } : Range(bo, p.MaxBMm).ToArray();
            if (p.LockedLMm is double l2 && l2 < needL - 1e-9) errors.Add($"Locked L = {l2:0} mm is below the support plus minimum projections ({needL:0} mm).");
            if (p.LockedBMm is double b2 && b2 < needB - 1e-9) errors.Add($"Locked B = {b2:0} mm is below the support plus minimum projections ({needB:0} mm).");
            var list = new List<(double, double)>();
            foreach (var L in Ls)
                foreach (var B in Bs)
                {
                    if (p.Mode == PlanMode.Square && Math.Abs(L - B) > 1e-6) continue;
                    if (p.Mode == PlanMode.EqualProjection && Math.Abs((L - cx) - (B - cy)) > 1e-6) continue;
                    list.Add((L, B));
                }
            return list;
        }

        internal static List<double> Thicknesses(FootingModuleModel t, SizingPreferences p, List<string> errors)
        {
            double maxByDepth = t.Combinations.Count > 0 ? t.Combinations.Min(c => c.Input.FoundingDepth.Millimetre) : p.MaxThicknessMm;
            double hi = Math.Min(p.MaxThicknessMm, maxByDepth);
            if (p.LockedThicknessMm is double hl)
            {
                if (hl < 300) errors.Add("Locked thickness below 300 mm.");
                if (hl > maxByDepth + 1e-9) errors.Add("Locked thickness exceeds the founding depth.");
                return new List<double> { hl };
            }
            var r = new List<double>();
            for (double h = Up(Math.Max(p.MinThicknessMm, 300), p.ThicknessIncrementMm); h <= hi + 1e-9; h += p.ThicknessIncrementMm) r.Add(Math.Round(h, 6));
            return r;
        }

        internal static List<(BarLayer X, BarLayer Y)> BarPairs(SizingPreferences p)
        {
            if (p.LockedBarsX != null && p.LockedBarsY != null) return new List<(BarLayer, BarLayer)> { (p.LockedBarsX, p.LockedBarsY) };
            var opts = (p.BarDiameters ?? Array.Empty<double>()).Distinct().OrderBy(x => x)
                .SelectMany(d => (p.SpacingsMm ?? Array.Empty<double>()).Distinct().OrderBy(x => x).Select(s => new BarLayer(d, s))).ToList();
            return opts.SelectMany(x => opts.Select(y => (x, y))).ToList();
        }
    }
}
