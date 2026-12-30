using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Abstractions;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;

namespace Ksd.Integration.Import
{
    /// <summary>Present-unit scale factors to kN and m (ETABS eUnits names "Force_Length_Temperature").</summary>
    public static class SourceUnits
    {
        private static readonly Dictionary<string, double> Force = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            ["kN"] = 1.0, ["N"] = 1e-3, ["kgf"] = 9.80665e-3, ["Ton"] = 9.80665, ["tonf"] = 9.80665,
            ["lb"] = 4.4482216152605e-3, ["kip"] = 4.4482216152605,
        };
        private static readonly Dictionary<string, double> Len = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            ["m"] = 1.0, ["cm"] = 0.01, ["mm"] = 0.001, ["in"] = 0.0254, ["ft"] = 0.3048,
        };

        /// <summary>Parses e.g. "kN_m_C". Unknown or ambiguous names fail (never guessed).</summary>
        public static bool TryParse(string? present, out double toKN, out double toM, out string? reason)
        {
            toKN = 0; toM = 0; reason = null;
            var parts = (present ?? "").Split('_');
            if (parts.Length != 3 || !Force.TryGetValue(parts[0], out toKN) || !Len.TryGetValue(parts[1], out toM))
            {
                reason = $"Present units '{present ?? "<null>"}' are not a supported force_length_temperature name; reactions cannot be converted.";
                return false;
            }
            return true;
        }
    }

    /// <summary>Engineer-confirmed mapping of one source combination to a design situation with its permanent/surcharge/uplift factors.</summary>
    public sealed class CombinationMapping
    {
        public CombinationMapping(string name, DesignSituation situation, double permanentFactor, double surchargeFactor, double upliftFactor, string confirmedBy,
            SlsCombinationType slsType = SlsCombinationType.NotDeclared)
        {
            SlsType = slsType;
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Combination name required.", nameof(name));
            if (string.IsNullOrWhiteSpace(confirmedBy)) throw new ArgumentException("Engineer confirmation required (no automatic classification).", nameof(confirmedBy));
            Name = name; Situation = situation; PermanentFactor = permanentFactor; SurchargeFactor = surchargeFactor; UpliftFactor = upliftFactor; ConfirmedBy = confirmedBy;
        }

        public string Name { get; }
        public DesignSituation Situation { get; }
        /// <summary>CI-7: characteristic, frequent or quasi-permanent (SLS only; declared by the engineer, never guessed).</summary>
        public SlsCombinationType SlsType { get; }
        /// <summary>Factor applied to foundation self-weight/backfill in this combination (taken from the combination definition).</summary>
        public double PermanentFactor { get; }
        public double SurchargeFactor { get; }
        public double UpliftFactor { get; }
        public string ConfirmedBy { get; }
    }

    /// <summary>Name-based situation PROPOSAL for the engineer's confirmation screen. Never applied automatically.</summary>
    public static class SituationProposal
    {
        public static DesignSituation? Propose(string combinationName)
        {
            var n = (combinationName ?? "").ToUpperInvariant();
            if (n.Contains("EQU")) return DesignSituation.EQU;
            if (n.Contains("SEIS") || n.Contains("EARTHQ")) return DesignSituation.Seismic;
            if (n.Contains("SLS") || n.Contains("SERV") || n.Contains("CHAR") || n.Contains("QP")) return DesignSituation.SLS;
            if (n.Contains("ULS") || n.Contains("STR") || n.Contains("GEO")) return DesignSituation.ULS;
            return null;
        }
    }

    /// <summary>CI-5 (PO decision P8, R1-T10): the engineer has seen the source combinations that are not used for design.</summary>
    public sealed class UnmappedAcknowledgement
    {
        public UnmappedAcknowledgement(IReadOnlyList<string> names, string engineer, DateTime utc)
        {
            if (names == null) throw new ArgumentNullException(nameof(names));
            if (string.IsNullOrWhiteSpace(engineer)) throw new ArgumentException("The acknowledgement needs the name of the engineer.", nameof(engineer));
            Names = names; Engineer = engineer; Utc = utc;
        }
        public IReadOnlyList<string> Names { get; }
        public string Engineer { get; }
        public DateTime Utc { get; }
    }

    /// <summary>Which source supports belong to one footing, and where the footing reference (base-plan centroid on the founding plane) lies in the global system.</summary>
    public sealed class FootingSourceDefinition
    {
        public string FootingRef { get; set; } = "";
        public FoundationType Type { get; set; } = FoundationType.F01;
        /// <summary>F01: exactly one support. F02: every base joint of the wall (wall support grouping).</summary>
        public IReadOnlyList<string> SupportNames { get; set; } = Array.Empty<string>();
        /// <summary>Global coordinates (m) of the base-plan centroid, and the founding-plane elevation.</summary>
        public double CentreX { get; set; }
        public double CentreY { get; set; }
        public double FoundingLevelZ { get; set; }
        /// <summary>Footing local x axis angle from global X (rad).</summary>
        public double PlanRotationRad { get; set; }
        /// <summary>Column/wall footprint in footing coordinates; the supports must lie inside it.</summary>
        public ColumnFootprint? Support { get; set; }
        /// <summary>Geometry, weights and inclusion flags shared by all combinations (LoadCaseId, StructuralAction and factors are replaced).</summary>
        public FoundationLoadInput Template { get; set; } = null!;
        public UnmappedAcknowledgement? UnmappedAcknowledgement { get; set; }
    }

    /// <summary>OpenItem (CI-5): the import works, but it is not complete until the engineer has acknowledged the combination.</summary>
    public enum ImportSeverity { Info, Excluded, OpenItem, Blocked }

    public sealed class ImportFinding
    {
        public ImportFinding(ImportSeverity severity, string? combination, string message) { Severity = severity; Combination = combination; Message = message; }
        public ImportSeverity Severity { get; }
        public string? Combination { get; }
        public string Message { get; }
        public override string ToString() => $"{Severity}{(Combination != null ? " [" + Combination + "]" : "")}: {Message}";
    }

    public sealed class FootingImport
    {
        internal FootingImport() { }
        public string FootingRef { get; internal set; } = "";
        public string SnapshotOrigin { get; internal set; } = "";
        public IReadOnlyList<FootingCombination> Combinations { get; internal set; } = Array.Empty<FootingCombination>();
        /// <summary>Action ON THE FOUNDATION (= −Σ reactions), at the base centroid on the founding plane, footing axes, kN / kN·m.</summary>
        public IReadOnlyDictionary<string, PointAction> ActionsAtBase { get; internal set; } = new Dictionary<string, PointAction>();
        public IReadOnlyList<ImportFinding> Findings { get; internal set; } = Array.Empty<ImportFinding>();
        /// <summary>False when the footing is blocked, a mapped combination could not be imported, or an unmapped one is not acknowledged (final PASS must be prevented).</summary>
        public bool Complete { get; internal set; }
        public bool Blocked => Findings.Any(f => f.Severity == ImportSeverity.Blocked && f.Combination == null);
    }

    /// <summary>
    /// Maps a raw reaction snapshot to <see cref="FootingCombination"/>s (Batch 06). Only engineer-confirmed, linear-additive
    /// combinations with exactly one result row per support are imported; the six components are kept concurrent.
    /// Sign: ETABS joint reactions act ON THE STRUCTURE; the action on the foundation is their negation [UNVERIFIED-CONVENTION:
    /// confirm live against the ETABS base-reaction table]. Reactions are transferred to the base centroid on the founding plane
    /// (M' = M + r × F) and rotated into footing axes.
    /// </summary>
    public static class ReactionImport
    {
        public const double ElevationToleranceM = 0.001;
        /// <summary>Batch 06 follow-up 1: explicit R1 restriction shown with every non-concurrent rejection.</summary>
        public const string UnsupportedNotice =
            "R1 imports only linear-additive combinations of linear load cases, with one concurrent result row per support. Response-spectrum (RSA) results, " +
            "envelopes, SRSS/absolute/range combinations and multi-step (time-history, staged) output are not concurrent and are unsupported in R1. " +
            "Results of nonlinear analyses (nonlinear static including P-Delta and staged construction, nonlinear time history), also final-state only, are outside R1.";

        /// <summary>R1-T3j (PM log 2026-12-30 19:20, ruling 1): why a combination's analysis type keeps it out of R1, or null when it may be imported.</summary>
        public static string? NonlinearRefusal(SourceCombination c, ReactionSnapshot snap)
        {
            if (c.LinearOnly == false) return "Not importable: nonlinear results are outside R1 (" + c.LinearityNote + ").";
            if (c.LinearOnly == null && snap.IsolatedRun != null)
                return "Not importable: the analysis type of its load cases was not determined; nonlinear results are outside R1. Import again.";
            return null;
        }

        public static FootingImport Map(ReactionSnapshot snap, FootingSourceDefinition def, IReadOnlyList<CombinationMapping> mappings)
        {
            if (snap == null || def == null || mappings == null) throw new ArgumentNullException();
            if (def.Template == null) throw new ArgumentException("Template load input required.", nameof(def));
            var f = new List<ImportFinding>();
            var res = new FootingImport { FootingRef = def.FootingRef, SnapshotOrigin = snap.Origin };
            void Block(string m) => f.Add(new ImportFinding(ImportSeverity.Blocked, null, m));
            FootingImport Done() { res.Findings = f; res.Complete = !f.Any(x => x.Severity == ImportSeverity.Blocked || x.Severity == ImportSeverity.OpenItem); return res; }

            if (snap.Identity.IsLocked != true) Block("Source model is not locked (not analysed) or its lock state is unknown.");
            if (!SourceUnits.TryParse(snap.Identity.PresentUnits, out var kN, out var m, out var ur)) Block(ur!);
            if (snap.FileBefore != null && snap.FileAfter != null && !snap.FileBefore.ContentEquals(snap.FileAfter)) Block("Source file changed during extraction.");
            var names = def.SupportNames ?? Array.Empty<string>();
            if (names.Count == 0) Block("No supports assigned to the footing.");
            if (def.Type == FoundationType.F01 && names.Count > 1) Block("F01 isolated column footing takes exactly one support.");
            if (names.Distinct(StringComparer.Ordinal).Count() != names.Count) Block("Duplicate support names in the footing definition.");
            if (f.Count > 0) return Done();

            var frame = new Frame(new Point3(def.CentreX, def.CentreY, def.FoundingLevelZ), Rotation3.AboutZ(def.PlanRotationRad));
            var sup = new List<(SourceSupport S, Point3 Global, Point3 Local)>();
            foreach (var n in names)
            {
                var s = snap.Supports.FirstOrDefault(x => x.Name == n);
                if (s == null) { Block($"Support '{n}' is not a restrained joint in the snapshot."); continue; }
                if (s.LocalAxesRotated != false) Block($"Support '{n}' has rotated or unknown joint local axes; reactions would not be in global axes.");
                var g = new Point3(s.X * m, s.Y * m, s.Z * m);
                var l = frame.ToLocal(g);
                if (l.M.Z < -ElevationToleranceM) Block($"Support '{n}' lies below the founding plane (z_local = {l.M.Z:R} m).");
                if (def.Support != null)
                {
                    double tol = ElevationToleranceM, hx = def.Support.Cx.Metre / 2, hy = def.Support.Cy.Metre / 2;
                    if (Math.Abs(l.M.X - def.Support.X0.Metre) > hx + tol || Math.Abs(l.M.Y - def.Support.Y0.Metre) > hy + tol)
                        Block($"Support '{n}' lies outside the declared {(def.Type == FoundationType.F02 ? "wall" : "column")} footprint.");
                }
                sup.Add((s, g, l));
            }
            if (def.Type == FoundationType.F02 && sup.Count > 1 && sup.Max(x => x.Local.M.Z) - sup.Min(x => x.Local.M.Z) > ElevationToleranceM)
                Block("Wall support group joints are not at one elevation.");
            // Batch 06 follow-up 4: result availability is verified from the reaction rows, not inferred from the lock state alone.
            if (!snap.Rows.Any(r => names.Contains(r.SupportName)))
                Block("No analysis results (reaction rows) are available for the footing supports; a locked model is not evidence of results. Select the combinations for output in ETABS and re-extract.");
            if (f.Count > 0) return Done();

            var combos = new List<FootingCombination>();
            var actions = new Dictionary<string, PointAction>(StringComparer.Ordinal);
            foreach (var map in mappings)
            {
                void Bad(string msg) => f.Add(new ImportFinding(ImportSeverity.Blocked, map.Name, msg));
                var c = snap.Combinations.FirstOrDefault(x => x.Name == map.Name);
                if (c == null) { Bad("Combination not found in the source model."); continue; }
                if (c.Type != SourceComboType.LinearAdditive) { Bad($"Combination type {c.Type} (raw {c.RawType}) does not give concurrent reactions; only linear-additive combinations are imported. " + UnsupportedNotice); continue; }
                if (NonlinearRefusal(c, snap) is string nl) { Bad(nl + " " + UnsupportedNotice); continue; }   // R1-T3j ruling 1
                if (!Fin(map.PermanentFactor) || !Fin(map.SurchargeFactor) || !Fin(map.UpliftFactor) || map.PermanentFactor < 0 || map.SurchargeFactor < 0 || map.UpliftFactor < 0)
                { Bad("Permanent, surcharge and uplift factors must be finite and non-negative."); continue; }
                var acts = new List<PointAction>();
                string? why = null;
                foreach (var (s, g, _) in sup)
                {
                    var rows = snap.Rows.Where(r => r.SupportName == s.Name && r.LoadCase == map.Name).ToArray();
                    if (rows.Length == 0) { why = $"No reaction rows for support '{s.Name}': the combination was not selected for output in ETABS or not analysed (KSD never changes the output selection)."; break; }
                    if (rows.Length > 1) { why = $"{rows.Length} result rows (step types {string.Join("/", rows.Select(r => r.StepType))}) for support '{s.Name}': multi-step, enveloped or response-spectrum output is not concurrent. " + UnsupportedNotice; break; }
                    var r0 = rows[0];
                    var v = new[] { r0.F1, r0.F2, r0.F3, r0.M1, r0.M2, r0.M3 };
                    if (!v.All(Fin)) { why = $"Non-finite reaction component for support '{s.Name}'."; break; }
                    var reaction = new PointAction(g, new ForceVector(r0.F1 * kN, r0.F2 * kN, r0.F3 * kN), new MomentVector(r0.M1 * kN * m, r0.M2 * kN * m, r0.M3 * kN * m), s.Name);
                    acts.Add(frame.ToLocal(reaction.Negated()));
                }
                if (why != null) { Bad(why); continue; }
                PointAction atBase;
                try { atBase = LoadTransfer.Resultant(acts, Point3.Origin); }
                catch (OverflowException e) { Bad(e.Message); continue; }
                atBase = new PointAction(atBase.At, atBase.F, atBase.M, "ETABS:" + map.Name);
                actions[map.Name] = atBase;
                var input = Clone(def.Template);
                input.LoadCaseId = map.Name;
                input.StructuralAction = atBase;
                input.PermanentFactor = map.PermanentFactor;
                input.SurchargeFactor = map.SurchargeFactor;
                input.UpliftFactor = map.UpliftFactor;
                combos.Add(new FootingCombination(input, map.Situation, map.SlsType));
            }
            foreach (var c in snap.Combinations.Where(c => !mappings.Any(x => x.Name == c.Name)))
            {
                var ack = def.UnmappedAcknowledgement;
                if (ack != null && ack.Names.Contains(c.Name))
                    f.Add(new ImportFinding(ImportSeverity.Excluded, c.Name, $"Not mapped by the engineer: not imported. Acknowledged by {ack.Engineer} ({ack.Utc:yyyy-MM-dd})."));
                else
                    f.Add(new ImportFinding(ImportSeverity.OpenItem, c.Name, "Not mapped and not acknowledged: the engineer must confirm that this combination is not needed for the design (CI-5)."));
            }
            foreach (var n in def.UnmappedAcknowledgement?.Names.Where(n => !snap.Combinations.Any(c => c.Name == n)) ?? Enumerable.Empty<string>())
                Block($"The acknowledgement of unmapped combinations names '{n}', which is not in the snapshot: it belongs to another extraction (CI-5).");
            if (combos.Count == 0) Block("No combination could be imported.");
            res.Combinations = combos;
            res.ActionsAtBase = actions;
            return Done();
        }

        private static bool Fin(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        /// <summary>
        /// Applies an import to an F01/F02 module model (Batch 06 follow-up 5): the combinations, and the completeness flag with its findings.
        /// An incomplete or blocked import makes every check carry an open item, so the footing cannot reach a final PASS.
        /// </summary>
        public static void ApplyTo(FootingImport import, FootingModuleModel model)
        {
            if (import == null || model == null) throw new ArgumentNullException();
            model.Combinations = import.Combinations;
            model.ImportComplete = import.Complete && !import.Blocked;
            model.ImportFindings = import.Findings.Where(x => x.Severity == ImportSeverity.Blocked || x.Severity == ImportSeverity.OpenItem).Select(x => x.ToString()).ToArray();
        }

        /// <summary>Copies every public settable property of the template (geometry, weights, groundwater, flags).</summary>
        private static FoundationLoadInput Clone(FoundationLoadInput t)
        {
            var c = new FoundationLoadInput();
            foreach (var p in typeof(FoundationLoadInput).GetProperties().Where(p => p.CanRead && p.CanWrite))
                p.SetValue(c, p.GetValue(t));
            return c;
        }
    }
}
