using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Optimization;
using Ksd.Engineering.Pipeline;
using Ksd.Presentation.Model;

namespace Ksd.Presentation
{
    /// <summary>Supplies code profiles by ID. The production provider offers only the controlled seed profile (gates preserved).</summary>
    public interface ICodeProfileProvider
    {
        IReadOnlyList<string> Available { get; }
        CodeProfile Get(string profileId);
    }

    /// <summary>
    /// Production catalogue: the controlled seed profile. Batch 11A-C1: the TEST-ONLY candidate profile is offered only when the caller
    /// explicitly allows it (shell: environment variable KSD_ALLOW_TEST_PROFILE=1); it never replaces or alters the production profile.
    /// </summary>
    public sealed class ProductionProfileProvider : ICodeProfileProvider
    {
        public const string AllowTestProfileVariable = "KSD_ALLOW_TEST_PROFILE";
        private readonly CodeProfile _seed = EthEc2015.Seed();
        private readonly CodeProfile? _test;
        public ProductionProfileProvider(bool allowTestOnly = false) { if (allowTestOnly) _test = TestOnlyProfile.Build(_seed); }
        public IReadOnlyList<string> Available => _test == null ? new[] { EthEc2015.ProfileId } : new[] { EthEc2015.ProfileId, TestOnlyProfile.ProfileId };
        public CodeProfile Get(string profileId) =>
            profileId == EthEc2015.ProfileId ? _seed
            : profileId == TestOnlyProfile.ProfileId && _test != null ? _test
            : throw new KeyNotFoundException($"Code profile '{profileId}' is not available.");
    }

    /// <summary>
    /// Batch 11A-C1: controlled TEST-ONLY profile for numerical verification and UI acceptance (rows 7 and 11). It has its own profile ID,
    /// so a revision or report can never be mistaken for the production profile. Unresolved production parameters receive the seed's
    /// informational candidate value, or a fixed test value where the seed has none, and are marked PublicObserved with "TEST ONLY"
    /// provenance: the gate therefore treats them as PROVISIONAL, every dependent check is at best NOT VERIFIED, no design can become
    /// VERIFIED FEASIBLE, and reports carry the TEST-ONLY banner and the PRELIMINARY watermark. The production seed is not modified.
    /// </summary>
    public static class TestOnlyProfile
    {
        public const string ProfileId = EthEc2015.ProfileId + "-TEST-ONLY";
        public const string Provenance = "TEST ONLY: candidate value for numerical verification (not verified; never for production)";

        /// <summary>Test values for unresolved parameters that have no seed candidate (same values as the benchmark test profiles).</summary>
        public static readonly IReadOnlyDictionary<string, double> FixedTestValues = new Dictionary<string, double>
        {
            ["P31"] = 0.40, ["P32"] = 0.7, ["P18"] = 2.0, ["P22"] = 0.3, ["P10"] = 0.5, ["P11"] = 1.5, ["P12"] = 1, ["P13"] = 40, ["P14"] = 1,   // EV-03-PR H01: rough c = 0.40 (was 0.45)
        };

        public static CodeProfile Build(CodeProfile seed) =>
            new CodeProfile(ProfileId, "test-candidates-" + seed.Version, seed.Jurisdiction + " (TEST ONLY)",
                seed.Parameters.Select(p => p.Value.HasValue ? p
                    : new ParameterRecord(p.Id, p.Name, p.CandidateValues.Count > 0 ? p.CandidateValues[0] : FixedTestValues[p.Id], p.Unit, p.Standard, p.Clause,
                        SourceType.PublicObserved, Provenance)));
    }

    /// <summary>Builds engine inputs from the project document. No calculation happens here.</summary>
    public static class ModelFactory
    {
        public static ReinforcementLayout Layout(ProjectSettings s, double hMm, BarLayer x, BarLayer y) =>
            new ReinforcementLayout(Length.Millimetres(hMm), new FaceReinforcement(Length.Millimetres(s.BottomCoverMm), x, y, s.OuterLayer));

        public static FootingModuleModel Build(ProjectDocument doc, FoundationRecord rec, CodeProfile profile, double lMm, double bMm, double hMm, BarLayer x, BarLayer y)
        {
            var s = doc.Settings;
            var depth = rec.FoundingDepthM ?? s.FoundingDepthM;
            FoundationLoadInput Load(CombinationRecord c) => new FoundationLoadInput
            {
                LoadCaseId = c.Id, L = Length.Millimetres(lMm), B = Length.Millimetres(bMm), Thickness = Length.Millimetres(hMm), FoundingDepth = Length.Metres(depth),
                ConcreteUnitWeight = s.ConcreteUnitWeight, ConcreteUnitWeightSource = s.ConcreteUnitWeightSource, BackfillUnitWeight = s.BackfillUnitWeight,
                BackfillSaturatedUnitWeight = s.BackfillSaturatedUnitWeight, WaterTableDepth = s.WaterTableDepthM.HasValue ? Length.Metres(s.WaterTableDepthM.Value) : (Length?)null,
                WaterUnitWeight = s.WaterUnitWeight, Surcharge = s.SurchargeKPa,
                StructuralAction = new PointAction(Point3.Origin, new ForceVector(c.Fx, c.Fy, c.Fz), new MomentVector(c.Mx, c.My, c.Mz), c.Id),
                PermanentFactor = c.PermanentFactor, SurchargeFactor = c.SurchargeFactor, UpliftFactor = c.UpliftFactor,
                StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false,
                ColumnPermanentCharacteristicKN = rec.ColumnPermanentKN, ColumnPermanentProvenance = rec.ColumnPermanentSource, StructuralActionIncludesStemWeight = s.ReactionsIncludeStemWeight,
            };
            FootingModuleModel m = rec.Type == FoundationType.F01
                ? new F01ColumnFootingModel { ColumnCx = Length.Metres(rec.SupportCxM), ColumnCy = Length.Metres(rec.SupportCyM), ColumnX0 = Length.Metres(rec.SupportX0M), ColumnY0 = Length.Metres(rec.SupportY0M) }
                : (FootingModuleModel)new F02WallFootingModel { WallLength = Length.Metres(rec.SupportCxM), WallThickness = Length.Metres(rec.SupportCyM), WallX0 = Length.Metres(rec.SupportX0M), WallY0 = Length.Metres(rec.SupportY0M) };
            m.FootingRef = rec.Ref; m.L = Length.Millimetres(lMm); m.B = Length.Millimetres(bMm); m.Thickness = Length.Millimetres(hMm);
            m.Layout = Layout(s, hMm, x, y); m.Fck = Stress.Megapascals(s.FckMPa); m.Profile = profile;
            m.Geotechnical = ProjectJson.Clone(s.Geotechnical); m.Detailing = ProjectJson.Clone(s.Detailing); m.Interface = ProjectJson.Clone(s.Interface);
            m.SeismicActionBasis = rec.SeismicActionBasis; m.SeismicActionProvenance = rec.SeismicActionProvenance;
            m.WallLocalizedLoading = rec.WallLocalizedLoading; m.WallLocalizedLoadingJustification = rec.WallLocalizedLoadingJustification;
            m.Combinations = rec.Combinations.Select(c => new FootingCombination(Load(c), c.Situation, c.SlsType)).ToArray();
            m.ImportComplete = rec.ImportComplete; m.ImportFindings = rec.ImportFindings.ToArray();
            // R1-T3b: a carried G_k is never used before confirmation; the checks that read G_k get an open item
            if (rec.Carried?.HasPermanentLoad == true) m.CarriedPermanentLoadItem = CarriedPermanentLoadItem(rec.Carried);
            return m;
        }

        /// <summary>R1-T3b: open item of a G_k carried over by a re-import and not yet confirmed.</summary>
        public static string CarriedPermanentLoadItem(CarriedDeclarations c) =>
            $"G_k {CarryOver.Label}: {c.ColumnPermanentKN!.Value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} kN was carried over from the previous import and is not used until the engineer confirms it (R1.1)";

        /// <summary>Sizing template: any valid starting geometry (the sizer replaces it); bars from the locks or T16@150.</summary>
        public static FootingModuleModel Template(ProjectDocument doc, FoundationRecord rec, CodeProfile profile) =>
            Build(doc, rec, profile, 3000, 3000, 600, (rec.LockedBarsX ?? new BarSpec(16, 150)).ToLayer(), (rec.LockedBarsY ?? new BarSpec(16, 150)).ToLayer());

        /// <summary>
        /// Batch 11A-C1 O-1: smallest plan any design of this footing can have (mm): locked L/B where set, otherwise the support with its
        /// offset plus the minimum projection on each side (an F02 wall may run to the footing ends along its length), and at least the
        /// minimum plan size. Used for plan coordination and drawing of footings that are not designed yet.
        /// </summary>
        public static (double LMm, double BMm) MinimumOutline(ProjectDocument doc, FoundationRecord rec)
        {
            var z = doc.Sizing; double p = Math.Max(0, z.MinProjectionMm);
            double alongL = rec.Type == FoundationType.F02 ? 0 : 2 * p;
            double l = rec.LockedLMm ?? Math.Max(z.MinLMm ?? 0, 2 * Math.Abs(rec.SupportX0M) * 1000 + rec.SupportCxM * 1000 + alongL);
            double b = rec.LockedBMm ?? Math.Max(z.MinBMm ?? 0, 2 * Math.Abs(rec.SupportY0M) * 1000 + rec.SupportCyM * 1000 + 2 * p);
            return (l, b);
        }

        public static SizingPreferences Preferences(ProjectDocument doc, FoundationRecord rec)
        {
            var z = doc.Sizing;
            return new SizingPreferences
            {
                Mode = z.Mode, PlanIncrementMm = z.PlanIncrementMm, ThicknessIncrementMm = z.ThicknessIncrementMm, MinThicknessMm = z.MinThicknessMm,
                MaxThicknessMm = z.MaxThicknessMm, MinLMm = z.MinLMm, MinBMm = z.MinBMm, MaxLMm = z.MaxLMm, MaxBMm = z.MaxBMm, MinProjectionMm = z.MinProjectionMm,
                BarDiameters = z.BarDiameters.ToArray(), SpacingsMm = z.SpacingsMm.ToArray(), Objective = z.Objective, BalanceKgPerM3 = z.BalanceKgPerM3,
                ConcreteCapM3 = z.ConcreteCapM3, MaxEvaluations = z.MaxEvaluations,
                LockedLMm = rec.LockedLMm, LockedBMm = rec.LockedBMm, LockedThicknessMm = rec.LockedThicknessMm,
                LockedBarsX = rec.LockedBarsX?.ToLayer(), LockedBarsY = rec.LockedBarsY?.ToLayer(),
                AllowOutsideAnalyticalDomain = rec.ThinnerFootingAllowed,
            };
        }

        public static GroupingPreferences Grouping(ProjectDocument doc) => new GroupingPreferences
        {
            ToleranceLMm = doc.Grouping.ToleranceLMm, ToleranceBMm = doc.Grouping.ToleranceBMm, ToleranceThicknessMm = doc.Grouping.ToleranceThicknessMm,
            MaxMaterialIncrease = doc.Grouping.MaxMaterialIncrease, MaxEvaluations = doc.Grouping.MaxEvaluations,
        };
    }

    /// <summary>Live (in-session) engine results for one foundation. Never persisted directly: re-derived from the document by the engine.</summary>
    public sealed class DesignState
    {
        public string Ref { get; internal set; } = "";
        public FootingDesignResult? Result { get; internal set; }
        public SizingResult? Sizing { get; internal set; }
        public string InputHash { get; internal set; } = "";
    }

    public sealed class SizingProgress
    {
        public SizingProgress(int done, int total, string current, string? lastOutcome) { Done = done; Total = total; Current = current; LastOutcome = lastOutcome; }
        public int Done { get; }
        public int Total { get; }
        public string Current { get; }
        public string? LastOutcome { get; }
        public double Fraction => Total == 0 ? 1 : (double)Done / Total;
    }

    public enum WorkspaceChangeKind { Inputs, Designs, Grouping, Selection, Document }

    /// <summary>
    /// Project workspace: the open project document, its code profile, live engine results, grouping state and the shared selection.
    /// Every input edit goes through <see cref="Edit"/>; results computed from other inputs are detected as STALE by input hash and are
    /// never presented as current. Engine calls run on worker threads with cooperative cancellation.
    /// </summary>
    public sealed class ProjectWorkspace : ObservableObject
    {
        private readonly ICodeProfileProvider _profiles;
        private readonly Dictionary<string, DesignState> _states = new Dictionary<string, DesignState>(StringComparer.Ordinal);
        private readonly object _gate = new object();
        private int _version;

        public ProjectWorkspace(ProjectDocument document, ICodeProfileProvider profiles)
        {
            Document = document ?? throw new ArgumentNullException(nameof(document));
            _profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
            Selection.CollectionChanged += (_, __) => Notify(WorkspaceChangeKind.Selection);
        }

        public ProjectDocument Document { get; private set; }
        public CodeProfile Profile => _profiles.Get(Document.Settings.CodeProfileId);

        /// <summary>Profiles the catalogue offers (Batch 11A-C1: includes TEST-ONLY only when explicitly allowed).</summary>
        public IReadOnlyList<string> AvailableProfiles => _profiles.Available;
        public int Version => _version;
        /// <summary>Selected foundation references, shared by the foundation list, plan and results pages.</summary>
        public ObservableCollection<string> Selection { get; } = new ObservableCollection<string>();
        public GroupingResult? Grouping { get; private set; }
        public string? GroupingInputHash { get; private set; }
        public bool HasUnsavedChanges { get; internal set; }

        public event Action<ProjectWorkspace, WorkspaceChangeKind>? Changed;

        /// <summary>UI context (set by the shell): change notifications raised on worker threads are marshalled onto it synchronously.</summary>
        public SynchronizationContext? UiContext { get; set; }

        private void Notify(WorkspaceChangeKind kind)
        {
            var ctx = UiContext;
            if (ctx == null || SynchronizationContext.Current == ctx) Changed?.Invoke(this, kind);
            else ctx.Send(_ => Changed?.Invoke(this, kind), null);
        }

        public DesignState? State(string reference) { lock (_gate) return _states.TryGetValue(reference, out var s) ? s : null; }

        /// <summary>Applies an input edit. Designs computed from other inputs become stale automatically (hash comparison); nothing is recalculated silently.</summary>
        public void Edit(Action<ProjectDocument> change)
        {
            change(Document);
            Interlocked.Increment(ref _version);
            HasUnsavedChanges = true;
            Raise(nameof(Version));
            Notify(WorkspaceChangeKind.Inputs);
        }

        /// <summary>Hash of every input that affects the engine result of this foundation (plan position and notes excluded).</summary>
        public string InputHash(FoundationRecord rec) => InputHash(Document, rec, Profile.Hash);

        /// <summary>The same hash for a stored document: the reports use it to find designs whose inputs changed (AUD-R1-031).</summary>
        public static string InputHash(ProjectDocument document, FoundationRecord rec, string profileHash)
        {
            var c = ProjectJson.Clone(rec);
            c.Design = null; c.Notes = ""; c.X = 0; c.Y = 0; c.RotationDeg = 0; c.FoundingLevelZ = 0; c.ImportedSupports = null;   // T3d: position data only
            return ProjectJson.Sha256(ProjectJson.Serialize(new object[] { c, document.Settings, document.Sizing, profileHash }));
        }

        public bool IsStale(FoundationRecord rec) => rec.Design != null && rec.Design.InputHash != InputHash(rec);

        public StatusBadge Badge(FoundationRecord rec)
        {
            if (rec.Design == null) return StatusPresenter.NotDesigned;
            if (IsStale(rec)) return StatusPresenter.Stale;
            var st = State(rec.Ref);
            if (st?.Result != null) return StatusPresenter.ForSummary(st.Result.Summary);
            if (rec.Design.Outcome.HasValue) return StatusPresenter.ForOutcome(rec.Design.Outcome.Value, rec.Design.OptimalityEstablished);
            return StatusPresenter.NotDesigned;
        }

        /// <summary>Missing-input indicators (engine model validation plus engineer declarations the checks need).</summary>
        public IReadOnlyList<string> MissingInputs(FoundationRecord rec)
        {
            var list = new List<string>();
            if (rec.Combinations.Count == 0) list.Add("No combinations (import from ETABS or enter manually).");
            if (!rec.Combinations.Any(c => c.Situation == DesignSituation.SLS)) list.Add("No SLS combination.");
            else if (!rec.Combinations.Any(c => c.Situation == DesignSituation.SLS && c.SlsType == SlsCombinationType.QuasiPermanent) && Document.Settings.Detailing.CrackControlRequired != false)
                list.Add("No SLS combination declared quasi-permanent (RC11, CI-7).");
            if (Document.Settings.ReactionsIncludeStemWeight == null) list.Add("Stem weight not declared: included in the support reactions or not (CI-10).");
            if (!rec.Combinations.Any(c => c.Situation == DesignSituation.ULS)) list.Add("No ULS combination.");
            if (rec.Combinations.Any(c => string.IsNullOrWhiteSpace(c.ConfirmedBy))) list.Add("Combination classification not confirmed by the engineer.");
            if (!rec.ImportComplete) list.Add("Import incomplete: blocked or unmapped combinations.");
            if (rec.Carried?.HasPermanentLoad == true)
                list.Add($"G_k {CarryOver.Label}: {rec.Carried.ColumnPermanentKN!.Value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} kN carried over by the new import; not used until confirmed (R1.1).");
            if (rec.Carried?.HasThinnerFooting == true)
                list.Add($"\"Allow thinner footing\" {CarryOver.Label}: carried over by the new import; sizing keeps overhang/h ≤ 2.0 until it is confirmed (R1.1).");
            if (rec.Combinations.Any(c => c.Situation == DesignSituation.Seismic) && (rec.SeismicActionBasis == SeismicActionBasis.NotDeclared || string.IsNullOrWhiteSpace(rec.SeismicActionProvenance)))
                list.Add("Seismic action basis not declared (PD-4).");
            if (rec.Type == FoundationType.F02 && rec.WallLocalizedLoading == WallLocalizedLoading.NotDeclared) list.Add("F02 localized-loading declaration missing (B11).");
            var g = Document.Settings.Geotechnical;
            // F-4: a value that is entered but not positive is reported as invalid, not as missing
            if (g.AllowablePressureKPa == null) list.Add("Allowable bearing pressure not entered.");
            else if (!(g.AllowablePressureKPa > 0)) list.Add($"Allowable bearing pressure is invalid ({g.AllowablePressureKPa} kPa): it must be greater than zero.");
            if (g.UlsDesignBearingResistanceKPa == null) list.Add("ULS design bearing resistance not entered.");
            else if (!(g.UlsDesignBearingResistanceKPa > 0)) list.Add($"ULS design bearing resistance is invalid ({g.UlsDesignBearingResistanceKPa} kPa): it must be greater than zero.");
            if (g.SettlementBasis == SettlementBasis.NotDeclared) list.Add("Settlement basis and values not declared (GT03).");
            try
            {
                var m = ModelFactory.Template(Document, rec, Profile);
                list.AddRange(m.Validate().Where(e => !e.StartsWith("At least one combination", StringComparison.Ordinal)));
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is KeyNotFoundException) { list.Add(e.Message); }
            return list;
        }

        /// <summary>Automatic sizing of the given foundations, off the UI thread, with progress and cancellation (between and within foundations).</summary>
        public Task<IReadOnlyList<SizingResult>> SizeAsync(IReadOnlyList<string> refs, IProgress<SizingProgress>? progress, CancellationToken ct) => Task.Run(() =>
        {
            var output = new List<SizingResult>();
            var profile = Profile;
            for (int i = 0; i < refs.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                var rec = Document.Get(refs[i]);
                progress?.Report(new SizingProgress(i, refs.Count, rec.Ref, null));
                var r = SizeOne(rec, profile, ct);
                output.Add(r);
                progress?.Report(new SizingProgress(i + 1, refs.Count, rec.Ref, r.Outcome.ToString()));
            }
            Notify(WorkspaceChangeKind.Designs);
            return (IReadOnlyList<SizingResult>)output;
        }, ct);

        private SizingResult SizeOne(FoundationRecord rec, CodeProfile profile, CancellationToken ct)
        {
            var hash = InputHash(rec);
            SizingResult r;
            try { r = FootingSizer.Size(ModelFactory.Template(Document, rec, profile), ModelFactory.Preferences(Document, rec), ct); }
            catch (InvalidOperationException e)
            {
                rec.Design = new DesignRecord { Source = DesignSource.Sizing, Outcome = SizingOutcome.InvalidPreferences, InputHash = hash, ProfileHash = profile.Hash, Messages = { e.Message }, ComputedUtc = DateTime.UtcNow };
                lock (_gate) _states[rec.Ref] = new DesignState { Ref = rec.Ref, InputHash = hash };
                return new SizingResult();
            }
            var b = r.Best;
            rec.Design = new DesignRecord
            {
                Source = DesignSource.Sizing, LMm = b?.LMm ?? 0, BMm = b?.BMm ?? 0, ThicknessMm = b?.ThicknessMm ?? 0,
                BarsX = b == null ? new BarSpec(16, 150) : new BarSpec(b.Layout.Bottom.BarsX.DiameterMm, b.Layout.Bottom.BarsX.SpacingMm),
                BarsY = b == null ? new BarSpec(16, 150) : new BarSpec(b.Layout.Bottom.BarsY.DiameterMm, b.Layout.Bottom.BarsY.SpacingMm),
                InputHash = hash, ProfileHash = profile.Hash, Outcome = r.Outcome, OptimalityEstablished = r.OptimalityEstablished,
                PipelineEvaluations = r.PipelineEvaluations, Messages = r.Messages.ToList(), ComputedUtc = DateTime.UtcNow,
            };
            lock (_gate) _states[rec.Ref] = new DesignState { Ref = rec.Ref, Result = b?.Result, Sizing = r, InputHash = hash };
            HasUnsavedChanges = true;
            return r;
        }

        /// <summary>Manual dimension/reinforcement override followed by full re-evaluation under all combinations (the engine decides the status).</summary>
        public FootingDesignResult Evaluate(string reference, double lMm, double bMm, double hMm, BarSpec x, BarSpec y, DesignSource source = DesignSource.Manual)
        {
            var rec = Document.Get(reference);
            var profile = Profile;
            var model = ModelFactory.Build(Document, rec, profile, lMm, bMm, hMm, x.ToLayer(), y.ToLayer());
            var errors = model.Validate();
            if (errors.Count > 0) throw new InvalidOperationException("Invalid manual design: " + string.Join(" ", errors));
            var result = model.Design();
            var hash = InputHash(rec);
            rec.Design = new DesignRecord { Source = source, LMm = lMm, BMm = bMm, ThicknessMm = hMm, BarsX = x, BarsY = y, InputHash = hash, ProfileHash = profile.Hash, ComputedUtc = DateTime.UtcNow,
                GroupId = source == DesignSource.Group ? rec.Design?.GroupId : null };
            lock (_gate) _states[reference] = new DesignState { Ref = reference, Result = result, InputHash = hash };
            HasUnsavedChanges = true;
            Notify(WorkspaceChangeKind.Designs);
            return result;
        }

        /// <summary>
        /// After reopening: re-derives the engine results of every non-stale stored design for display, and compares them with the record
        /// stored with the design's revision. Stored revisions are never replaced: a difference (e.g. after an engine change) is reported
        /// in <see cref="HistoricalDifferences"/>, and reports keep reading the stored record.
        /// </summary>
        public void RestoreResults(Func<string, RevisionRecord?>? storedRecord = null)
        {
            lock (_gate) _historical.Clear();
            foreach (var rec in Document.Foundations.Where(f => f.Design != null && !IsStale(f) && f.Design.LMm > 0))
            {
                var d = rec.Design!;
                var model = ModelFactory.Build(Document, rec, Profile, d.LMm, d.BMm, d.ThicknessMm, d.BarsX.ToLayer(), d.BarsY.ToLayer());
                if (model.Validate().Count > 0) continue;
                var result = model.Design();
                lock (_gate) _states[rec.Ref] = new DesignState { Ref = rec.Ref, Result = result, InputHash = d.InputHash };
                var stored = d.RevisionId == null ? null : storedRecord?.Invoke(d.RevisionId);
                if (stored != null)
                {
                    var diff = CompareWithStored(result.Summary, stored);
                    if (diff.Count > 0) lock (_gate) _historical[rec.Ref] = diff;
                }
            }
            Notify(WorkspaceChangeKind.Designs);
        }

        private readonly Dictionary<string, IReadOnlyList<string>> _historical = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        /// <summary>Footings whose recalculation differs from their stored revision record (stored record kept; differences listed).</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> HistoricalDifferences { get { lock (_gate) return new Dictionary<string, IReadOnlyList<string>>(_historical); } }

        /// <summary>Exact comparison (unrounded) of a recalculated summary with a stored revision record.</summary>
        public static IReadOnlyList<string> CompareWithStored(FootingDesignSummary now, RevisionRecord stored)
        {
            var diff = new List<string>();
            if (now.Verdict != stored.Verdict) diff.Add($"verdict stored {stored.Verdict}, recalculated {now.Verdict}");
            var map = stored.Rows.ToDictionary(r => r.CheckId, StringComparer.Ordinal);
            foreach (var r in now.Rows)
            {
                if (!map.TryGetValue(r.CheckId, out var s)) { diff.Add($"{r.CheckId}: not in the stored revision"); continue; }
                if (s.Status != r.Status || s.ComputedStatus != r.ComputedStatus) diff.Add($"{r.CheckId}: stored {s.Status}/{s.ComputedStatus}, recalculated {r.Status}/{r.ComputedStatus}");
                if (!Equals(s.Utilization, r.Utilization)) diff.Add($"{r.CheckId}: U stored {Fmt(s.Utilization)}, recalculated {Fmt(r.Utilization)}");
            }
            foreach (var s in stored.Rows.Where(x => now.Rows.All(r => r.CheckId != x.CheckId))) diff.Add($"{s.CheckId}: stored but not recalculated");
            return diff;
        }

        private static string Fmt(double? v) => v.HasValue ? v.Value.ToString("R", System.Globalization.CultureInfo.InvariantCulture) : "-";

        // ------------------------------------------------------------------ grouping
        private string GroupingHash(IReadOnlyList<string> memberRefs) => GroupingHash(Document, memberRefs, Profile.Hash);

        /// <summary>Hash of the inputs of a grouping result: every member offered for grouping and the grouping preferences.</summary>
        public static string GroupingHash(ProjectDocument document, IReadOnlyList<string> memberRefs, string profileHash) =>
            ProjectJson.Sha256(ProjectJson.Serialize(new object[] { document.Foundations.Where(f => memberRefs.Contains(f.Ref)).Select(f => InputHash(document, f, profileHash)).ToArray(), document.Grouping }));

        public bool GroupingStale => Grouping != null && GroupingInputHash != GroupingHash(Grouping.MemberRefs);

        /// <summary>Recommends groups from fresh individual sizing results (members without one are re-sized first, deterministically).</summary>
        public Task<GroupingResult> GroupAsync(IReadOnlyList<string>? refs, CancellationToken ct) => Task.Run(() =>
        {
            var profile = Profile;
            var recs = (refs ?? Document.Foundations.Select(f => f.Ref).ToList()).Select(Document.Get).ToList();
            var members = new List<GroupingMember>();
            foreach (var rec in recs)
            {
                ct.ThrowIfCancellationRequested();
                var st = State(rec.Ref);
                var hash = InputHash(rec);
                SizingResult sizing = st?.Sizing != null && st.InputHash == hash ? st.Sizing : SizeOne(rec, profile, ct);
                members.Add(new GroupingMember(ModelFactory.Template(Document, rec, profile), ModelFactory.Preferences(Document, rec), sizing));
            }
            var g = FootingGrouper.Group(members, ModelFactory.Grouping(Document), ct);
            SetGrouping(g, "Recommend", $"Automatic recommendation for {recs.Count} foundation(s)");
            return g;
        }, ct);

        public GroupingResult Merge(string groupA, string groupB)
        {
            var g = FootingGrouper.Merge(RequireGrouping(), groupA, groupB);
            SetGrouping(g, "Merge", $"Merged {groupA} and {groupB}");
            return g;
        }

        public GroupingResult Split(string groupId, IReadOnlyList<string> members)
        {
            var g = FootingGrouper.Split(RequireGrouping(), groupId, members);
            SetGrouping(g, "Split", $"Split {string.Join(", ", members)} from {groupId}");
            return g;
        }

        /// <summary>Assigns an accepted group's common candidate to its members and re-evaluates each member under all of its combinations.</summary>
        public void ApplyGroup(string groupId)
        {
            var grp = RequireGrouping().Groups.Single(x => x.Id == groupId);
            if (grp.Status != GroupStatus.Accepted || grp.Common == null) throw new InvalidOperationException($"Group {groupId} is {grp.Status}: only an accepted group can be applied.");
            var c = grp.Common;
            foreach (var r in grp.MemberRefs)
            {
                Document.Get(r).Design = new DesignRecord { GroupId = groupId };
                Evaluate(r, c.LMm, c.BMm, c.ThicknessMm, new BarSpec(c.Layout.Bottom.BarsX.DiameterMm, c.Layout.Bottom.BarsX.SpacingMm),
                    new BarSpec(c.Layout.Bottom.BarsY.DiameterMm, c.Layout.Bottom.BarsY.SpacingMm), DesignSource.Group);
                Document.Get(r).Design!.GroupId = groupId;
            }
            AddHistory("Apply", $"Applied {groupId} common design {c.Id} to {string.Join(", ", grp.MemberRefs)}");
        }

        private GroupingResult RequireGrouping() => Grouping ?? throw new InvalidOperationException("No grouping result: run the grouping recommendation first.");

        private void SetGrouping(GroupingResult g, string action, string description)
        {
            Grouping = g;
            GroupingInputHash = GroupingHash(g.MemberRefs);
            AddHistory(action, description);
            Notify(WorkspaceChangeKind.Grouping);
        }

        private void AddHistory(string action, string description)
        {
            Document.GroupingHistory.Add(new GroupingEvent
            {
                Utc = DateTime.UtcNow, Action = action, Description = description,
                Groups = Grouping?.Groups.Select(x => $"{x.Id} [{string.Join(",", x.MemberRefs)}] {x.Status} {x.Common?.Id}").ToList() ?? new List<string>(),
            });
            HasUnsavedChanges = true;
        }

        // ------------------------------------------------------------------ coordination
        /// <summary>Plan coordination for the current designs (or the sizing template where no design exists).</summary>
        public IReadOnlyList<CoordinationIssue> Coordinate()
        {
            var items = new List<CoordinationItem>();
            foreach (var rec in Document.Foundations)
            {
                var d = rec.Design;
                var place = new PlanPlacement(rec.X, rec.Y, rec.RotationDeg * Math.PI / 180, rec.FoundingLevelZ);
                if (d == null || !(d.LMm > 0))
                {
                    // O-1: an undesigned footing is no longer skipped; its minimum outline is checked for overlap
                    var (ml, mb) = ModelFactory.MinimumOutline(Document, rec);
                    var t = ModelFactory.Build(Document, rec, Profile, ml, mb, rec.LockedThicknessMm ?? 600,
                        (rec.LockedBarsX ?? new BarSpec(16, 150)).ToLayer(), (rec.LockedBarsY ?? new BarSpec(16, 150)).ToLayer());
                    items.Add(new CoordinationItem(t, place, null, designed: false));
                    continue;
                }
                var m = ModelFactory.Build(Document, rec, Profile, d.LMm, d.BMm, d.ThicknessMm, d.BarsX.ToLayer(), d.BarsY.ToLayer());
                items.Add(new CoordinationItem(m, place, ModelFactory.Preferences(Document, rec)));
            }
            return PlanCoordinator.Check(items, Document.Grouping.MinClearanceMm);
        }

        internal void ReplaceDocument(ProjectDocument doc)
        {
            Document = doc; lock (_gate) _states.Clear(); Grouping = null; GroupingInputHash = null; Selection.Clear();
            Notify(WorkspaceChangeKind.Document);
        }
    }
}
