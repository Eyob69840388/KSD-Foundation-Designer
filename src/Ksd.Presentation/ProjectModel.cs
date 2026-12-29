using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ksd.Domain.CodeProfiles;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Optimization;
using Ksd.Engineering.Pipeline;

namespace Ksd.Presentation.Model
{
    /// <summary>Project information (Project setup page).</summary>
    public sealed class ProjectInfo
    {
        public string Name { get; set; } = "New project";
        public string Number { get; set; } = "";
        public string Client { get; set; } = "";
        public string Engineer { get; set; } = "";
        public string Description { get; set; } = "";
    }

    /// <summary>Project-wide material, levels, soil and cover (approved defaults reused: cover 60 mm editable (DR-03/B10), increments per ALG-C34).</summary>
    public sealed class ProjectSettings
    {
        public double FckMPa { get; set; } = 30;
        public double ConcreteUnitWeight { get; set; } = 25;
        public string ConcreteUnitWeightSource { get; set; } = "project specification";
        public double BottomCoverMm { get; set; } = 60;
        public LayerDirection OuterLayer { get; set; } = LayerDirection.X;
        public double FoundingDepthM { get; set; } = 1.5;
        public double BackfillUnitWeight { get; set; } = 18;
        public double? BackfillSaturatedUnitWeight { get; set; }
        /// <summary>Groundwater depth below ground (m); null = below the influence zone (declared by the engineer).</summary>
        public double? WaterTableDepthM { get; set; }
        public double? WaterUnitWeight { get; set; }
        public double SurchargeKPa { get; set; }
        /// <summary>CI-10: true when the support reactions include the support concrete between slab top and ground level; false: KSD adds it; null: not declared (open item).</summary>
        public bool? ReactionsIncludeStemWeight { get; set; }
        public string CodeProfileId { get; set; } = EthEc2015.ProfileId;
        public GeotechnicalInput Geotechnical { get; set; } = new GeotechnicalInput();
        public DetailingInput Detailing { get; set; } = new DetailingInput();
        public InterfaceShearInput Interface { get; set; } = new InterfaceShearInput();
    }

    /// <summary>Serializable copy of <see cref="SizingPreferences"/> (defaults identical to the engine defaults).</summary>
    public sealed class SizingSettings
    {
        public PlanMode Mode { get; set; } = PlanMode.Square;
        public double PlanIncrementMm { get; set; } = 100;
        public double ThicknessIncrementMm { get; set; } = 50;
        public double MinThicknessMm { get; set; } = 300;
        public double MaxThicknessMm { get; set; } = 1500;
        public double? MinLMm { get; set; }
        public double? MinBMm { get; set; }
        public double MaxLMm { get; set; } = 6000;
        public double MaxBMm { get; set; } = 6000;
        public double MinProjectionMm { get; set; } = 100;
        public List<double> BarDiameters { get; set; } = Detailing.ProjectBarDiameters.ToList();
        public List<double> SpacingsMm { get; set; } = new List<double> { 100, 150, 200, 250 };
        public SizingObjective Objective { get; set; } = SizingObjective.MinimumConcrete;
        public double? BalanceKgPerM3 { get; set; }
        public double? ConcreteCapM3 { get; set; }
        public int MaxEvaluations { get; set; } = 20000;
    }

    public sealed class GroupingSettings
    {
        public double ToleranceLMm { get; set; } = 200;
        public double ToleranceBMm { get; set; } = 200;
        public double ToleranceThicknessMm { get; set; } = 100;
        public double MaxMaterialIncrease { get; set; } = 0.10;
        public int MaxEvaluations { get; set; } = 20000;
        public double MinClearanceMm { get; set; }
    }

    /// <summary>One imported (or manually entered) combination: action ON the foundation at the base centroid, footing axes (kN, kN·m).</summary>
    public sealed class CombinationRecord
    {
        public string Id { get; set; } = "";
        public DesignSituation Situation { get; set; } = DesignSituation.ULS;
        /// <summary>CI-7: type of an SLS combination. RC11 uses quasi-permanent combinations only.</summary>
        public SlsCombinationType SlsType { get; set; } = SlsCombinationType.NotDeclared;
        public double PermanentFactor { get; set; } = 1;
        public double SurchargeFactor { get; set; } = 1;
        public double UpliftFactor { get; set; } = 1;
        public double Fx { get; set; }
        public double Fy { get; set; }
        public double Fz { get; set; }
        public double Mx { get; set; }
        public double My { get; set; }
        public double Mz { get; set; }
        public string ConfirmedBy { get; set; } = "";
    }

    public sealed class BarSpec
    {
        public BarSpec() { }
        public BarSpec(double d, double s) { DiameterMm = d; SpacingMm = s; }
        public double DiameterMm { get; set; }
        public double SpacingMm { get; set; }
        public BarLayer ToLayer() => new BarLayer(DiameterMm, SpacingMm);
        public override string ToString() => $"T{DiameterMm:0}@{SpacingMm:0}";
    }

    public enum DesignSource { None, Sizing, Manual, Group }

    /// <summary>The design currently assigned to a foundation, with the input hash it was computed from (stale detection).</summary>
    public sealed class DesignRecord
    {
        public DesignSource Source { get; set; }
        public double LMm { get; set; }
        public double BMm { get; set; }
        public double ThicknessMm { get; set; }
        public BarSpec BarsX { get; set; } = new BarSpec(16, 150);
        public BarSpec BarsY { get; set; } = new BarSpec(16, 150);
        public string InputHash { get; set; } = "";
        public string ProfileHash { get; set; } = "";
        public SizingOutcome? Outcome { get; set; }
        public bool OptimalityEstablished { get; set; }
        public int PipelineEvaluations { get; set; }
        public List<string> Messages { get; set; } = new List<string>();
        public string? GroupId { get; set; }
        /// <summary>Persistence revision of this design (null until saved).</summary>
        public string? RevisionId { get; set; }
        public DateTime ComputedUtc { get; set; }
    }

    /// <summary>T2c: the engineer allows sizing to leave overhang/h ≤ 2.0 for one footing. It counts only with a name and a reason.</summary>
    public sealed class ThinnerFootingDeclaration
    {
        public string Engineer { get; set; } = "";
        public string Reason { get; set; } = "";
        public DateTime DeclaredUtc { get; set; }
        [JsonIgnore] public bool IsComplete => !string.IsNullOrWhiteSpace(Engineer) && !string.IsNullOrWhiteSpace(Reason);
    }

    /// <summary>
    /// R1-T3b (backlog R1.1): declarations carried over by a new ETABS import to a column footing whose support name and coordinates
    /// (within 1 mm) are unchanged. They are shown as "carried; confirm" and are not used by any calculation until the engineer confirms
    /// them; until then they are an open item. Not written when absent, so the input hash of other footings does not change.
    /// </summary>
    public sealed class CarriedDeclarations
    {
        public double? ColumnPermanentKN { get; set; }
        public string? ColumnPermanentSource { get; set; }
        public ThinnerFootingDeclaration? ThinnerFooting { get; set; }
        /// <summary>SHA-256 of the snapshot of the import that carried them.</summary>
        public string SnapshotSha256 { get; set; } = "";
        public DateTime CarriedUtc { get; set; }
        [JsonIgnore] public bool HasPermanentLoad => ColumnPermanentKN.HasValue && !string.IsNullOrWhiteSpace(ColumnPermanentSource);
        [JsonIgnore] public bool HasThinnerFooting => ThinnerFooting != null && ThinnerFooting.IsComplete;
        [JsonIgnore] public bool IsEmpty => !HasPermanentLoad && !HasThinnerFooting;

        /// <summary>What is carried, for the import list and the foundation list.</summary>
        public string Describe() => string.Join("; ", new[]
        {
            HasPermanentLoad ? $"G_k = {ColumnPermanentKN!.Value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} kN (source: {ColumnPermanentSource})" : null,
            HasThinnerFooting ? $"\"Allow thinner footing\" (declared by {ThinnerFooting!.Engineer}: {ThinnerFooting.Reason})" : null,
        }.Where(x => x != null));
    }

    /// <summary>T3d (AUD-R1-032): one support as the import read it (name and coordinates in m, global axes of the model).</summary>
    public sealed class ImportedSupport
    {
        public string Name { get; set; } = "";
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
    }

    /// <summary>One foundation (F01 column footing or F02 wall footing) in the project.</summary>
    public sealed class FoundationRecord
    {
        public string Ref { get; set; } = "";
        public FoundationType Type { get; set; } = FoundationType.F01;
        /// <summary>F01: column Cx × Cy. F02: wall length (along footing x) × wall thickness (m).</summary>
        public double SupportCxM { get; set; } = 0.5;
        public double SupportCyM { get; set; } = 0.5;
        public double SupportX0M { get; set; }
        public double SupportY0M { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double RotationDeg { get; set; }
        public double FoundingLevelZ { get; set; }
        /// <summary>Founding depth below ground (m); null = project default.</summary>
        public double? FoundingDepthM { get; set; }
        public List<string> SupportNames { get; set; } = new List<string>();
        public List<CombinationRecord> Combinations { get; set; } = new List<CombinationRecord>();
        public bool ImportComplete { get; set; } = true;
        public List<string> ImportFindings { get; set; } = new List<string>();
        public double? LockedLMm { get; set; }
        public double? LockedBMm { get; set; }
        public double? LockedThicknessMm { get; set; }
        public BarSpec? LockedBarsX { get; set; }
        public BarSpec? LockedBarsY { get; set; }
        /// <summary>
        /// Characteristic permanent part G_k of the support force at the support–footing joint (kN, compression +), without foundation, backfill and
        /// surcharge (AUD-R1-020). Entered by the engineer; null = not declared. It is used only together with <see cref="ColumnPermanentSource"/>.
        /// </summary>
        public double? ColumnPermanentKN { get; set; }
        /// <summary>Source of G_k (load take-down, model and load cases). Required: an empty source means G_k is not declared.</summary>
        public string? ColumnPermanentSource { get; set; }
        /// <summary>"Allow thinner footing (outside analytical domain)"; null = off. Not written when off, so the input hash of such a footing does not change.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ThinnerFootingDeclaration? ThinnerFooting { get; set; }
        /// <summary>The declaration is on: it is present, with a name and a reason.</summary>
        [JsonIgnore] public bool ThinnerFootingAllowed => ThinnerFooting != null && ThinnerFooting.IsComplete;
        /// <summary>
        /// T3d (AUD-R1-032): the supports of the import that created this footing, with their coordinates (m) as imported. Not editable: the
        /// carry-over of a later import compares with these, never with the plan position <see cref="X"/>, <see cref="Y"/>, which the user can
        /// move. Null for manual footings and for files older than version 4 (unknown). Not part of the input hash.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<ImportedSupport>? ImportedSupports { get; set; }
        /// <summary>R1-T3b: declarations carried over by a re-import and not yet confirmed (never used until confirmed); null = none.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public CarriedDeclarations? Carried { get; set; }
        public WallLocalizedLoading WallLocalizedLoading { get; set; } = WallLocalizedLoading.NotDeclared;
        public string? WallLocalizedLoadingJustification { get; set; }
        public SeismicActionBasis SeismicActionBasis { get; set; } = SeismicActionBasis.NotDeclared;
        public string? SeismicActionProvenance { get; set; }
        public string Notes { get; set; } = "";
        public DesignRecord? Design { get; set; }
    }

    public sealed class ImportProvenance
    {
        public string Origin { get; set; } = "";
        public string Program { get; set; } = "";
        public string? ProgramVersion { get; set; }
        public string? ModelPath { get; set; }
        public bool? Locked { get; set; }
        public string? PresentUnits { get; set; }
        public string? FileSha256Before { get; set; }
        public string? FileSha256After { get; set; }
        public string SnapshotSha256 { get; set; } = "";
        public DateTime CapturedUtc { get; set; }
        public DateTime ImportedUtc { get; set; }
        public List<string> Findings { get; set; } = new List<string>();
        /// <summary>R1-CI4: the isolated-copy run summary (timings, folder size, memory, cleanup); null for other imports, and not written then.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<string>? Extraction { get; set; }
        /// <summary>CI-5: source combinations not used for design, with the engineer who acknowledged them.</summary>
        public List<string> UnmappedCombinations { get; set; } = new List<string>();
        public string UnmappedAcknowledgedBy { get; set; } = "";
        public DateTime? UnmappedAcknowledgedUtc { get; set; }
    }

    public sealed class GroupingEvent
    {
        public DateTime Utc { get; set; }
        public string Action { get; set; } = "";
        public string Description { get; set; } = "";
        public List<string> Groups { get; set; } = new List<string>();
    }

    /// <summary>The whole project input (the persisted input snapshot). Results are re-derived from it by the engine.</summary>
    public sealed class ProjectDocument
    {
        /// <summary>
        /// Version 2 (R1-T4, R1-T10) adds G_k with its source, the SLS combination type, the stem weight declaration and the acknowledgement of
        /// unmapped combinations. Version 1 files open with all of them not declared (null, never 0).
        /// Version 3 (T2c) adds the declaration "Allow thinner footing". Older files open with it off. Older builds refuse version 3 files, so they cannot drop it.
        /// Version 4 (T3d, AUD-R1-032) adds the imported support coordinates of each footing. Older files open with them unknown (null), so
        /// their footings get no carry-over at the next import. Older builds refuse version 4 files.
        /// </summary>
        public const string SchemaId = "ksd.project/4";
        public const string SchemaV3 = "ksd.project/3";
        public const string SchemaV2 = "ksd.project/2";
        public const string SchemaV1 = "ksd.project/1";
        public string Schema { get; set; } = SchemaId;
        public ProjectInfo Info { get; set; } = new ProjectInfo();
        public ProjectSettings Settings { get; set; } = new ProjectSettings();
        public SizingSettings Sizing { get; set; } = new SizingSettings();
        public GroupingSettings Grouping { get; set; } = new GroupingSettings();
        public List<FoundationRecord> Foundations { get; set; } = new List<FoundationRecord>();
        public List<ImportProvenance> Imports { get; set; } = new List<ImportProvenance>();
        public List<GroupingEvent> GroupingHistory { get; set; } = new List<GroupingEvent>();

        public FoundationRecord Get(string reference) => Foundations.Single(f => f.Ref == reference);
    }

    /// <summary>Deterministic JSON (fixed property order, invariant numbers, enums as names) and content hashes.</summary>
    public static class ProjectJson
    {
        public static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() },
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        };

        public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

        public static ProjectDocument Deserialize(string json)
        {
            var d = JsonSerializer.Deserialize<ProjectDocument>(json, Options) ?? throw new FormatException("Empty project document.");
            if (d.Schema == ProjectDocument.SchemaV1) MigrateFrom1(d);
            if (d.Schema == ProjectDocument.SchemaV2) MigrateFrom2(d);
            if (d.Schema == ProjectDocument.SchemaV3) MigrateFrom3(d);
            if (d.Schema != ProjectDocument.SchemaId) throw new FormatException($"Unsupported project schema '{d.Schema}'.");
            return d;
        }

        /// <summary>1 → 2: no value is invented; whatever a version 1 file says about G_k is not trusted, because that version had no such input.</summary>
        private static void MigrateFrom1(ProjectDocument d)
        {
            foreach (var f in d.Foundations) { f.ColumnPermanentKN = null; f.ColumnPermanentSource = null; }
            d.Schema = ProjectDocument.SchemaV2;
        }

        /// <summary>2 → 3: the declaration "Allow thinner footing" is off; such a file could not contain a valid one.</summary>
        private static void MigrateFrom2(ProjectDocument d)
        {
            foreach (var f in d.Foundations) f.ThinnerFooting = null;
            d.Schema = ProjectDocument.SchemaV3;
        }

        /// <summary>3 → 4: the imported support coordinates are unknown (null). The plan position of a footing is not used in their place.</summary>
        private static void MigrateFrom3(ProjectDocument d)
        {
            foreach (var f in d.Foundations) f.ImportedSupports = null;
            d.Schema = ProjectDocument.SchemaId;
        }

        public static T Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, Options) ?? throw new FormatException("Empty JSON payload.");

        public static T Clone<T>(T value) => JsonSerializer.Deserialize<T>(Serialize(value), Options)!;

        public static string Sha256(string text)
        {
            using (var h = SHA256.Create())
                return string.Concat(h.ComputeHash(Encoding.UTF8.GetBytes(text)).Select(b => b.ToString("x2")));
        }
    }
}
