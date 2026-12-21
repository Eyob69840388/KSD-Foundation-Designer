using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Checks;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Optimization;
using Ksd.Engineering.Pipeline;

namespace Ksd.Presentation.Model
{
    /// <summary>
    /// Immutable engine output stored with each design revision (snapshot kind "ksd.revision-record:{revisionId}"), so that reports and
    /// history read what was calculated at save time and never a recalculation. It holds the load accounting, contact and summary data that
    /// the gated check results (check_result tables) do not carry. All numbers are the engine's unrounded values.
    /// </summary>
    public sealed class RevisionRecord
    {
        public const string Schema = "ksd.revision-record/1";
        public string SchemaId { get; set; } = Schema;
        public string RevisionId { get; set; } = "";
        public string FootingRef { get; set; } = "";
        public FoundationType Type { get; set; }
        public string EngineVersion { get; set; } = "";
        public string ProfileHash { get; set; } = "";
        public string InputHash { get; set; } = "";
        public DateTime SavedUtc { get; set; }

        // geometry and reinforcement as calculated
        public double LMm { get; set; }
        public double BMm { get; set; }
        public double ThicknessMm { get; set; }
        public double FoundingDepthM { get; set; }
        public double FoundingLevelZ { get; set; }
        public double SupportCxM { get; set; }
        public double SupportCyM { get; set; }
        public double SupportX0M { get; set; }
        public double SupportY0M { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double RotationDeg { get; set; }
        public double CoverMm { get; set; }
        public LayerDirection OuterLayer { get; set; }
        public BarSpec BarsX { get; set; } = new BarSpec(16, 150);
        public BarSpec BarsY { get; set; } = new BarSpec(16, 150);
        public int BarCountX { get; set; }
        public int BarCountY { get; set; }
        public double BarLengthXMm { get; set; }
        public double BarLengthYMm { get; set; }
        public double FckMPa { get; set; }

        // design provenance
        public DesignSource Source { get; set; }
        public SizingOutcome? Outcome { get; set; }
        public bool OptimalityEstablished { get; set; }
        public int PipelineEvaluations { get; set; }
        public int EvaluationBudget { get; set; }
        public List<string> DesignMessages { get; set; } = new List<string>();
        public string? GroupId { get; set; }
        public bool ImportComplete { get; set; }
        public List<string> ImportFindings { get; set; } = new List<string>();

        /// <summary>Gate 5 (R1-T8): overhang/h and the note printed in the report; null for revisions saved before.</summary>
        public double? OverhangRatio { get; set; }
        public string? DomainNote { get; set; }

        // quantities (ALG-C36, engine functions)
        public double ConcreteM3 { get; set; }
        public double SteelKg { get; set; }

        public List<LoadRecord> Loads { get; set; } = new List<LoadRecord>();
        public List<SummaryRowRecord> Rows { get; set; } = new List<SummaryRowRecord>();
        public CheckStatus Verdict { get; set; }
        public bool FinalPass { get; set; }
        public bool AnyUnderlyingFailure { get; set; }
        public List<string> SummaryReasons { get; set; } = new List<string>();
        public string RegistryVersion { get; set; } = "";
        public string ApplicabilityVersion { get; set; } = "";

        public static RevisionRecord From(string revisionId, ProjectDocument doc, FoundationRecord rec, FootingDesignResult result, string engineVersion, string profileHash)
        {
            var d = rec.Design ?? throw new InvalidOperationException("No design.");
            var s = doc.Settings;
            var lay = ModelFactory.Layout(s, d.ThicknessMm, d.BarsX.ToLayer(), d.BarsY.ToLayer());
            var L = Length.Millimetres(d.LMm); var B = Length.Millimetres(d.BMm);
            var ax = Detailing.Arrange(lay.Bottom, LayerDirection.X, L, B); var ay = Detailing.Arrange(lay.Bottom, LayerDirection.Y, L, B);
            var r = new RevisionRecord
            {
                RevisionId = revisionId, FootingRef = rec.Ref, Type = rec.Type, EngineVersion = engineVersion, ProfileHash = profileHash, InputHash = d.InputHash,
                SavedUtc = DateTime.UtcNow, LMm = d.LMm, BMm = d.BMm, ThicknessMm = d.ThicknessMm, FoundingDepthM = rec.FoundingDepthM ?? s.FoundingDepthM,
                FoundingLevelZ = rec.FoundingLevelZ, SupportCxM = rec.SupportCxM, SupportCyM = rec.SupportCyM, SupportX0M = rec.SupportX0M, SupportY0M = rec.SupportY0M,
                X = rec.X, Y = rec.Y, RotationDeg = rec.RotationDeg, CoverMm = s.BottomCoverMm, OuterLayer = s.OuterLayer, BarsX = d.BarsX, BarsY = d.BarsY,
                BarCountX = ax?.Count ?? 0, BarCountY = ay?.Count ?? 0, BarLengthXMm = d.LMm - 2 * s.BottomCoverMm, BarLengthYMm = d.BMm - 2 * s.BottomCoverMm, FckMPa = s.FckMPa,
                Source = d.Source, Outcome = d.Outcome, OptimalityEstablished = d.OptimalityEstablished, PipelineEvaluations = d.PipelineEvaluations,
                EvaluationBudget = doc.Sizing.MaxEvaluations, DesignMessages = d.Messages.ToList(), GroupId = d.GroupId, ImportComplete = rec.ImportComplete,
                ImportFindings = rec.ImportFindings.ToList(), ConcreteM3 = Quantities.ConcreteM3(d.LMm, d.BMm, d.ThicknessMm), SteelKg = Quantities.SteelKg(lay, L, B),
                Verdict = result.Summary.Verdict, FinalPass = result.Summary.FinalPass, AnyUnderlyingFailure = result.Summary.AnyUnderlyingFailure,
                OverhangRatio = result.Domain.OverhangRatio,
                DomainNote = (result.Domain.Verdict == AnalyticalApplicabilityCandidate.Verdict.WithinCandidateDomain
                    ? $"inside the domain of the rigid-footing method (limit {AnalyticalDomain.MaxOverhangToDepth:0.0}); peak contact pressure × {AnalyticalDomain.PeakPressureFactor} in the allowable-pressure checks"
                    : AnalyticalDomain.OpenItem(result.Domain)) + ". " + AnalyticalDomain.EcBasis,
                SummaryReasons = result.Summary.Reasons.ToList(), RegistryVersion = result.Summary.RegistryVersion, ApplicabilityVersion = result.Summary.ApplicabilityVersion,
            };
            for (int i = 0; i < result.Loads.Count; i++)
            {
                var la = result.Loads[i];
                var c = la.Contact; var sp = RestrictedDomain.SplitOf(la);
                r.Loads.Add(new LoadRecord
                {
                    CombinationId = la.LoadCaseId, Situation = i < rec.Combinations.Count ? rec.Combinations[i].Situation.ToString() : "", Valid = la.IsValid, Detail = la.Detail,
                    Contributions = la.Contributions.Select(x => new ContributionRecord { Name = x.Name, CharacteristicKN = x.CharacteristicKN, Factor = x.Factor, DesignKN = x.DesignKN, AddedToResultant = x.AddedToResultant }).ToList(),
                    Assumptions = la.Assumptions.ToList(), TotalVerticalKN = la.TotalVerticalKN, UpliftKN = la.UpliftKN, BaseWaterPressureKPa = la.BaseWaterPressure,
                    EffectiveVerticalKN = la.EffectiveVerticalKN, ResultantX = la.EffectiveResultant.At.M.X, ResultantY = la.EffectiveResultant.At.M.Y,
                    MxKNm = la.EffectiveResultant.M.KNm.X, MyKNm = la.EffectiveResultant.M.KNm.Y, HxKN = la.EffectiveResultant.F.KN.X, HyKN = la.EffectiveResultant.F.KN.Y,
                    ContactStatus = c?.Status.ToString(), ContactDetail = c?.Detail, ContactFraction = c?.ContactFraction, CoefA = c?.CoefA, CoefBx = c?.CoefBx, CoefBy = c?.CoefBy,
                    ContactPolygon = c?.ContactPolygon?.Select(p => new[] { p.X, p.Y }).ToList() ?? new List<double[]>(),
                    MaxPressureKPa = c?.MaxPressure.Kilopascal, MinPressureKPa = c?.MinPressure.Kilopascal, GrossMaxKPa = la.GrossMaxPressure, GrossAverageKPa = la.GrossAveragePressure,
                    NetMaxKPa = la.NetMaxPressure, NetBasisNote = la.NetBasisNote,
                    ColumnForceKN = la.ColumnLoadKN, PermanentFactor = la.PermanentFactor, PermanentPartKN = sp?.GkKN, VariablePartKN = sp?.NVarKN, MinimumForceKN = sp?.NMinKN,
                    PermanentPartFindings = sp?.Findings.ToList() ?? new List<string>(),
                });
            }
            foreach (var row in result.Summary.Rows)
                r.Rows.Add(new SummaryRowRecord
                {
                    CheckId = row.CheckId, Status = row.Status, ComputedStatus = row.ComputedStatus, UnderlyingFailure = row.UnderlyingFailure, Utilization = row.Utilization,
                    MaxComputedUtilization = row.MaxComputedUtilization, GoverningLoadCase = row.GoverningLoadCase, GoverningLocation = row.GoverningLocation, Reason = row.Reason,
                });
            return r;
        }
    }

    public sealed class LoadRecord
    {
        public string CombinationId { get; set; } = "";
        public string Situation { get; set; } = "";
        public bool Valid { get; set; }
        public string Detail { get; set; } = "";
        public List<ContributionRecord> Contributions { get; set; } = new List<ContributionRecord>();
        public List<string> Assumptions { get; set; } = new List<string>();
        public double TotalVerticalKN { get; set; }
        public double UpliftKN { get; set; }
        public double BaseWaterPressureKPa { get; set; }
        public double EffectiveVerticalKN { get; set; }
        public double ResultantX { get; set; }
        public double ResultantY { get; set; }
        public double MxKNm { get; set; }
        public double MyKNm { get; set; }
        public double HxKN { get; set; }
        public double HyKN { get; set; }
        public string? ContactStatus { get; set; }
        public string? ContactDetail { get; set; }
        public double? ContactFraction { get; set; }
        /// <summary>Effective contact pressure p(x, y) = A + Bx·x + By·y over the contact polygon (footing axes, m, kPa), as solved by the engine.</summary>
        public double? CoefA { get; set; }
        public double? CoefBx { get; set; }
        public double? CoefBy { get; set; }
        public List<double[]> ContactPolygon { get; set; } = new List<double[]>();
        public double? MaxPressureKPa { get; set; }
        public double? MinPressureKPa { get; set; }
        public double GrossMaxKPa { get; set; }
        public double GrossAverageKPa { get; set; }
        public double? NetMaxKPa { get; set; }
        public string NetBasisNote { get; set; } = "";
        /// <summary>Support force of the combination and its split with the declared G_k (R1-T4); null where not declared or saved before R1-T4.</summary>
        public double? ColumnForceKN { get; set; }
        public double? PermanentFactor { get; set; }
        public double? PermanentPartKN { get; set; }
        public double? VariablePartKN { get; set; }
        public double? MinimumForceKN { get; set; }
        public List<string> PermanentPartFindings { get; set; } = new List<string>();
    }

    public sealed class ContributionRecord
    {
        public string Name { get; set; } = "";
        public double CharacteristicKN { get; set; }
        public double Factor { get; set; }
        public double DesignKN { get; set; }
        public bool AddedToResultant { get; set; }
    }

    public sealed class SummaryRowRecord
    {
        public string CheckId { get; set; } = "";
        public CheckStatus Status { get; set; }
        public CheckStatus ComputedStatus { get; set; }
        public bool UnderlyingFailure { get; set; }
        public double? Utilization { get; set; }
        public double? MaxComputedUtilization { get; set; }
        public string GoverningLoadCase { get; set; } = "";
        public string GoverningLocation { get; set; } = "";
        public string Reason { get; set; } = "";
    }

    /// <summary>Stored grouping result (snapshot kind "ksd.grouping-result"): what the group report reads.</summary>
    public sealed class GroupingRecord
    {
        public const string Schema = "ksd.grouping-result/1";
        public string SchemaId { get; set; } = Schema;
        public DateTime SavedUtc { get; set; }
        public double MaxMaterialIncrease { get; set; }
        /// <summary>AUD-R1-031: the inputs this result was computed from (members offered, input hash, profile hash). Null in records saved before R1-T2d.</summary>
        public List<string>? MemberRefs { get; set; }
        public string? InputHash { get; set; }
        public string? ProfileHash { get; set; }
        public List<GroupRecord> Groups { get; set; } = new List<GroupRecord>();
        public List<string> Excluded { get; set; } = new List<string>();
    }

    public sealed class GroupRecord
    {
        public string Id { get; set; } = "";
        public List<string> Members { get; set; } = new List<string>();
        public string Status { get; set; } = "";
        public string? Common { get; set; }
        public double? CommonLMm { get; set; }
        public double? CommonBMm { get; set; }
        public double? CommonThicknessMm { get; set; }
        public BarSpec? CommonBarsX { get; set; }
        public BarSpec? CommonBarsY { get; set; }
        public double ConcreteIncrease { get; set; }
        public double SteelIncrease { get; set; }
        public double ObjectiveIncrease { get; set; }
        public bool OptimalityEstablished { get; set; }
        public List<string> Messages { get; set; } = new List<string>();
        public List<GroupQuantityRecord> Quantities { get; set; } = new List<GroupQuantityRecord>();
        public List<GroupGoverningRecord> Governing { get; set; } = new List<GroupGoverningRecord>();
    }

    public sealed class GroupQuantityRecord
    {
        public string Member { get; set; } = "";
        public double IndividualConcreteM3 { get; set; }
        public double GroupedConcreteM3 { get; set; }
        public double IndividualSteelKg { get; set; }
        public double GroupedSteelKg { get; set; }
        public string GroupedClass { get; set; } = "";
    }

    public sealed class GroupGoverningRecord
    {
        public string CheckId { get; set; } = "";
        public string Member { get; set; } = "";
        public string LoadCase { get; set; } = "";
        public string Location { get; set; } = "";
        public string ComputedStatus { get; set; } = "";
        public double? Utilization { get; set; }
    }
}
