using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;
using Ksd.Engineering.Pipeline;
using Ksd.Engineering.Concrete;
using Ksd.Integration.Import;
using Ksd.Presentation.Model;

namespace Ksd.Presentation
{
    /// <summary>Reads a <c>ksd.etabs-reactions/1</c> snapshot written by the Batch 06 extraction (live, stub or simulated origin).</summary>
    public static class SnapshotReader
    {
        public static ReactionSnapshot Parse(string json)
        {
            using (var d = JsonDocument.Parse(json))
            {
                var r = d.RootElement;
                var schema = r.GetProperty("schema").GetString();
                if (schema != ReactionSnapshotJson.Schema) throw new FormatException($"Not a KSD reaction snapshot (schema '{schema}').");
                double? Nd(JsonElement e) => e.ValueKind == JsonValueKind.Null ? (double?)null : e.GetDouble();
                bool? Nb(JsonElement e) => e.ValueKind == JsonValueKind.Null ? (bool?)null : e.GetBoolean();
                string? Ns(JsonElement e) => e.ValueKind == JsonValueKind.Null ? null : e.GetString();
                var m = r.GetProperty("model");
                var captured = DateTime.Parse(r.GetProperty("capturedUtc").GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                var id = new SourceIdentity(m.GetProperty("program").GetString()!, Ns(m.GetProperty("version")), Nd(m.GetProperty("versionNumber")),
                    Ns(m.GetProperty("path")), Nb(m.GetProperty("locked")), Ns(m.GetProperty("presentUnits")), captured);
                var sup = r.GetProperty("supports").EnumerateArray().Select(s => new SourceSupport(s.GetProperty("name").GetString()!,
                    s.GetProperty("x").GetDouble(), s.GetProperty("y").GetDouble(), s.GetProperty("z").GetDouble(),
                    s.GetProperty("restraints").EnumerateArray().Select(b => b.GetBoolean()).ToArray(), Nb(s.GetProperty("localAxesRotated")))).ToArray();
                var com = r.GetProperty("combinations").EnumerateArray().Select(c => new SourceCombination(c.GetProperty("name").GetString()!,
                    (SourceComboType)Enum.Parse(typeof(SourceComboType), c.GetProperty("type").GetString()!), c.GetProperty("rawType").GetString() ?? "")
                {
                    // R1-T3j: absent in older snapshots (null = not determined)
                    LinearOnly = c.TryGetProperty("linearOnly", out var lo) && lo.ValueKind != JsonValueKind.Null ? lo.GetBoolean() : (bool?)null,
                    LinearityNote = c.TryGetProperty("linearityNote", out var ln) ? ln.GetString() ?? "" : "",
                }).ToArray();
                var rows = r.GetProperty("reactions").EnumerateArray().Select(x => new SourceReactionRow(x.GetProperty("support").GetString()!,
                    x.GetProperty("case").GetString()!, x.GetProperty("stepType").GetString() ?? "", Nd(x.GetProperty("stepNum")),
                    x.GetProperty("F1").GetDouble(), x.GetProperty("F2").GetDouble(), x.GetProperty("F3").GetDouble(),
                    x.GetProperty("M1").GetDouble(), x.GetProperty("M2").GetDouble(), x.GetProperty("M3").GetDouble())).ToArray();
                var f = r.GetProperty("file");
                IsolatedRunRecord? iso = null;
                if (r.TryGetProperty("isolatedCopy", out var ic))   // R1-CI4: evidence of the isolated-copy run, shown in the import summary
                {
                    long L(string n) => ic.GetProperty(n).GetInt64();
                    int? Ni(JsonElement e) => e.ValueKind == JsonValueKind.Null ? (int?)null : e.GetInt32();
                    iso = new IsolatedRunRecord
                    {
                        RunId = ic.GetProperty("runId").GetString() ?? "", OriginalModelPath = ic.GetProperty("originalModelPath").GetString() ?? "",
                        Mode = (ExtractionMode)Enum.Parse(typeof(ExtractionMode), ic.GetProperty("mode").GetString()!), ModeChoice = ic.GetProperty("modeChoice").GetString() ?? "",
                        OriginalEdbSha256 = ic.GetProperty("originalEdbSha256").GetString() ?? "", CopyForcedEnd = ic.GetProperty("copyForcedEnd").GetBoolean(),
                        FileCount = ic.GetProperty("fileCount").GetInt32(), FolderBytes = L("folderBytes"), CopyMs = L("copyMs"), OpenMs = L("openMs"),
                        ExtractMs = L("extractMs"), CloseMs = L("closeMs"), TotalMs = L("totalMs"),
                        FreeMemoryGbBefore = Nd(ic.GetProperty("freeMemoryGbBefore")), FreeMemoryGbAfter = Nd(ic.GetProperty("freeMemoryGbAfter")),
                        MemoryWarning = ic.GetProperty("memoryWarning").GetBoolean(), LiveProcessId = Ni(ic.GetProperty("liveProcessId")), CopyProcessId = Ni(ic.GetProperty("copyProcessId")),
                        SelectedPoints = ic.GetProperty("selectedPoints").EnumerateArray().Select(x => x.GetString() ?? "").ToArray(),
                        CopyClosedWithoutSaving = ic.GetProperty("copyClosedWithoutSaving").GetBoolean(), TempFolderDeleted = ic.GetProperty("tempFolderDeleted").GetBoolean(),
                        OriginalUnchanged = ic.GetProperty("originalUnchanged").GetBoolean(),
                        Warnings = ic.GetProperty("warnings").EnumerateArray().Select(x => x.GetString() ?? "").ToArray(),
                    };
                }
                return new ReactionSnapshot(id, r.GetProperty("adapter").GetString() ?? "", sup, com, rows, captured)
                {
                    IsolatedRun = iso,
                    Origin = r.GetProperty("origin").GetString() ?? "unknown",
                    FileBefore = Ns(f.GetProperty("sha256Before")) is string b ? new FileFingerprint(id.ModelPath ?? "", 0, b, DateTime.MinValue) : null,
                    FileAfter = Ns(f.GetProperty("sha256After")) is string a ? new FileFingerprint(id.ModelPath ?? "", 0, a, DateTime.MinValue) : null,
                };
            }
        }
    }

    /// <summary>Combination row on the import page: ETABS type, R1 concurrency, proposal, and the engineer's classification and confirmation.</summary>
    public sealed class CombinationRow : ObservableObject
    {
        private bool _include; private DesignSituation? _situation; private SlsCombinationType _sls; private double _g = 1, _q = 1, _u = 1; private string _confirmedBy = "";
        public string Name { get; internal set; } = "";
        public SourceComboType Type { get; internal set; }
        public string RawType { get; internal set; } = "";
        public bool Concurrent => Type == SourceComboType.LinearAdditive;
        public DesignSituation? Proposed { get; internal set; }
        public int RowsFound { get; internal set; }
        /// <summary>R1-T3h: the largest number of result rows of this combination for one support (Max/Min, steps). R1 imports one.</summary>
        public int MaxRowsPerSupport { get; internal set; }
        /// <summary>R1-T3j ruling 1: the reason a nonlinear (or undetermined) combination is outside R1; empty when linear.</summary>
        public string NonlinearReason { get; internal set; } = "";
        public string Availability { get; internal set; } = "";
        /// <summary>
        /// Only concurrent (linear additive) combinations can be included (R1 gate, unchanged). Batch 11A-C1 U-2: a refused tick no longer
        /// reverts silently: <see cref="IncludeMessage"/> explains it and the property change is raised so the check box shows the real value.
        /// </summary>
        public bool Include
        {
            get => _include;
            set
            {
                if (value && !CanInclude)
                {
                    Raise(nameof(IncludeMessage)); Raise(nameof(Include)); return;
                }
                Set(ref _include, value);
            }
        }
        /// <summary>R1-T3i (PM log 2026-12-30 00:30): a "Not importable" combination (more than one result row per support) cannot be ticked either.</summary>
        public bool CanInclude => Concurrent && NonlinearReason.Length == 0 && MaxRowsPerSupport <= 1;
        /// <summary>Batch 11A-C1 U-2 (Windows rerun): the check box of a refused row is disabled, so the explanation is shown from the start
        /// rather than only after a tick attempt the operator can no longer make. R1-T3i: also the tooltip of the disabled box.</summary>
        public string IncludeMessage => !Concurrent
            ? $"{Name} cannot be included: {Type} results (ETABS type {RawType}) are not concurrent (signs and simultaneity are lost). R1 accepts linear additive combinations only."
            : NonlinearReason.Length > 0 ? $"{Name} cannot be included: {NonlinearReason}"
            : MaxRowsPerSupport > 1
            ? $"{Name} cannot be included: {MaxRowsPerSupport} result rows per support (Max/Min or steps) are not one concurrent set of reactions. R1 allows one row per support."
            : "";
        public DesignSituation? Situation { get => _situation; set => Set(ref _situation, value); }
        /// <summary>CI-7: the engineer declares the type of an SLS combination; KSD proposes nothing.</summary>
        public SlsCombinationType SlsType { get => _sls; set => Set(ref _sls, value); }
        public double PermanentFactor { get => _g; set => Set(ref _g, value); }
        public double SurchargeFactor { get => _q; set => Set(ref _q, value); }
        public double UpliftFactor { get => _u; set => Set(ref _u, value); }
        public string ConfirmedBy { get => _confirmedBy; set => Set(ref _confirmedBy, value ?? ""); }
        public string R1Status => !Concurrent ? "Not concurrent: unsupported in R1"
            : NonlinearReason.Length > 0 ? "Not importable: nonlinear results are outside R1"   // R1-T3j ruling 1
            : RowsFound == 0 ? "No result rows: not selected for output or not analysed"
            : MaxRowsPerSupport > 1 ? $"Not importable: {MaxRowsPerSupport} rows per support (R1 allows one)"   // R1-T3h (PM log 2026-12-30 00:10, item 3)
            : "Importable (engineer confirmation required)";
    }

    public sealed class SupportRow : ObservableObject
    {
        private bool _selected;
        public string Name { get; internal set; } = "";
        public double X { get; internal set; }
        public double Y { get; internal set; }
        public double Z { get; internal set; }
        public bool FullyFixed { get; internal set; }
        public bool? LocalAxesRotated { get; internal set; }
        public string? AssignedTo { get; internal set; }
        public bool Selected { get => _selected; set => Set(ref _selected, value); }
    }

    /// <summary>A footing to create from the snapshot (F01 per support, or F02 per confirmed wall group).</summary>
    public sealed class FootingDefinitionRow : ObservableObject
    {
        private string _ref = ""; private double _cx = 0.5, _cy = 0.5; private string? _confirmedBy;
        public string Ref { get => _ref; set => Set(ref _ref, value); }
        public FoundationType Type { get; internal set; }
        public IReadOnlyList<string> Supports { get; internal set; } = Array.Empty<string>();
        public double CentreX { get; internal set; }
        public double CentreY { get; internal set; }
        public double SupportZ { get; internal set; }
        public double DirectionRad { get; internal set; }
        public double SupportCxM { get => _cx; set => Set(ref _cx, value); }
        public double SupportCyM { get => _cy; set => Set(ref _cy, value); }
        public string Note { get; internal set; } = "";
        /// <summary>F02 wall groups need engineer confirmation (Batch 07 follow-up 2).</summary>
        public string? ConfirmedBy { get => _confirmedBy; set => Set(ref _confirmedBy, value); }
        public bool NeedsConfirmation => Type == FoundationType.F02;
    }

    public sealed class ImportOutcome
    {
        public IReadOnlyList<string> Imported { get; internal set; } = Array.Empty<string>();
        /// <summary>R1-T3b: footings with declarations carried over ("carried; confirm"); each line is also in <see cref="Imported"/>.</summary>
        public IReadOnlyList<string> Carried { get; internal set; } = Array.Empty<string>();
        public IReadOnlyList<string> Excluded { get; internal set; } = Array.Empty<string>();
        public IReadOnlyList<string> Blocked { get; internal set; } = Array.Empty<string>();
        public IReadOnlyList<string> Footings { get; internal set; } = Array.Empty<string>();
        public bool ShowRsaNotice { get; internal set; }
        /// <summary>R1-CI4: the isolated-copy run (timings, folder size, memory, cleanup), empty for other snapshots.</summary>
        public IReadOnlyList<string> Extraction { get; internal set; } = Array.Empty<string>();
    }

    /// <summary>
    /// R1-T3b (backlog R1.1, PM log 2026-12-21 16:00): the rule for carrying engineer declarations over to the reactions of a new import.
    /// </summary>
    public static class CarryOver
    {
        public const string Label = "carried; confirm";
        /// <summary>Largest change of a support coordinate (m) for which the support counts as unchanged.</summary>
        public const double ToleranceM = 0.001;

        /// <summary>The confirmed declarations of a footing, or its still-unconfirmed carried ones; null when there is nothing to carry.</summary>
        public static CarriedDeclarations? Declarations(FoundationRecord old)
        {
            bool gk = old.ColumnPermanentKN.HasValue && !string.IsNullOrWhiteSpace(old.ColumnPermanentSource);
            var c = new CarriedDeclarations
            {
                ColumnPermanentKN = gk ? old.ColumnPermanentKN : old.Carried?.HasPermanentLoad == true ? old.Carried.ColumnPermanentKN : null,
                ColumnPermanentSource = gk ? old.ColumnPermanentSource : old.Carried?.HasPermanentLoad == true ? old.Carried.ColumnPermanentSource : null,
                ThinnerFooting = old.ThinnerFootingAllowed ? Copy(old.ThinnerFooting!) : old.Carried?.HasThinnerFooting == true ? Copy(old.Carried.ThinnerFooting!) : null,
            };
            return c.IsEmpty ? null : c;
        }

        private static ThinnerFootingDeclaration Copy(ThinnerFootingDeclaration t) => new ThinnerFootingDeclaration { Engineer = t.Engineer, Reason = t.Reason, DeclaredUtc = t.DeclaredUtc };

        /// <summary>
        /// Null when the new footing has the same single support name and that support's imported coordinates (X, Y, Z) are each within
        /// 1 mm of the coordinates stored by the previous import, and the founding level is within 1 mm; otherwise the reason nothing is carried.
        /// T3d (AUD-R1-032): the comparison uses the stored support coordinates (<see cref="FoundationRecord.ImportedSupports"/>), never the
        /// footing's plan position, which the user can move; "support moved" is reported only when the support itself moved. A footing with
        /// no stored coordinates (a file older than version 4, or a manual footing) gets no carry-over. Wall footings (F02) are not carried
        /// (scope of R1.1 as delivered in T3b).
        /// </summary>
        public static string? Mismatch(FoundationRecord old, FoundationRecord now)
        {
            if (old.Type != FoundationType.F01 || now.Type != FoundationType.F01)
                return "wall footing (F02): carry-over is implemented for column footings only";
            if (old.SupportNames.Count != 1 || now.SupportNames.Count != 1 || !string.Equals(old.SupportNames[0], now.SupportNames[0], StringComparison.Ordinal))
                return $"the support name changed ({string.Join(", ", old.SupportNames)} → {string.Join(", ", now.SupportNames)})";
            string name = now.SupportNames[0];
            var was = old.ImportedSupports?.SingleOrDefault(p => string.Equals(p.Name, name, StringComparison.Ordinal));
            if (was == null)
                return $"the position of support {name} at the previous import is not stored (project saved before this build, or footing not imported), so an unchanged support cannot be confirmed";
            var isNow = now.ImportedSupports?.SingleOrDefault(p => string.Equals(p.Name, name, StringComparison.Ordinal));
            if (isNow == null) return $"the position of support {name} in this import is not known";
            double dx = isNow.X - was.X, dy = isNow.Y - was.Y, dz = isNow.Z - was.Z;
            if (Math.Abs(dx) > ToleranceM + 1e-9 || Math.Abs(dy) > ToleranceM + 1e-9 || Math.Abs(dz) > ToleranceM + 1e-9)
                return string.Format(CultureInfo.InvariantCulture, "support {0} moved by ΔX {1:0.#} mm, ΔY {2:0.#} mm, ΔZ {3:0.#} mm (more than 1 mm)", name, dx * 1000, dy * 1000, dz * 1000);
            // The founding level is set only by an import (support level less the declared distance to the founding plane); a changed
            // distance still stops the carry, as in T3b, but is not reported as a support move.
            double dzf = now.FoundingLevelZ - old.FoundingLevelZ;
            if (Math.Abs(dzf) > ToleranceM + 1e-9)
                return string.Format(CultureInfo.InvariantCulture, "support {0} did not move, but the founding level changed by {1:0.#} mm (another distance from the support to the founding plane)", name, dzf * 1000);
            return null;
        }
    }

    /// <summary>
    /// Import page logic. Reads a snapshot (never ETABS directly), shows identity, units, protection and result availability, lets the
    /// engineer classify and confirm combinations and choose supports / wall groups, then maps through <see cref="ReactionImport"/>.
    /// Combinations the engineer did not confirm are excluded, never guessed; non-concurrent results carry the R1 RSA notice.
    /// </summary>
    public sealed class ImportSession : ObservableObject
    {
        private double? _supportToFounding; private string _ackBy = ""; private DateTime _ackUtc; private IReadOnlyList<string> _ackNames = Array.Empty<string>();
        /// <summary>CI-5: combinations of the snapshot that will not be imported.</summary>
        public IReadOnlyList<string> UnmappedCombinations => Combinations.Where(c => !c.Include).Select(c => c.Name).ToArray();
        /// <summary>CI-5: name of the engineer who acknowledges the unmapped combinations. It covers the names unmapped when it is entered; a later change of the selection needs a new entry.</summary>
        public string UnmappedAcknowledgedBy
        {
            get => _ackBy;
            set { _ackNames = UnmappedCombinations; _ackUtc = DateTime.UtcNow; _ackBy = (value ?? "").Trim(); Raise(nameof(UnmappedAcknowledgedBy)); }
        }
        public ReactionSnapshot? Snapshot { get; private set; }
        public string SnapshotSha256 { get; private set; } = "";
        public ObservableCollection<CombinationRow> Combinations { get; } = new ObservableCollection<CombinationRow>();
        public ObservableCollection<SupportRow> Supports { get; } = new ObservableCollection<SupportRow>();
        public ObservableCollection<FootingDefinitionRow> Definitions { get; } = new ObservableCollection<FootingDefinitionRow>();
        public double ToKN { get; private set; } = 1;
        public double ToM { get; private set; } = 1;
        public string UnitsText { get; private set; } = "";
        public bool UnitsValid { get; private set; }
        public string ProtectionText { get; private set; } = "";
        public string IdentityText { get; private set; } = "";
        public string RsaNotice => ReactionImport.UnsupportedNotice;
        public bool HasNonConcurrent => Combinations.Any(c => !c.Concurrent);
        /// <summary>Vertical distance from the support joints down to the founding plane (m), declared by the engineer (reaction transfer, M' = M + r × F).</summary>
        public double? SupportToFoundingPlaneM { get => _supportToFounding; set => Set(ref _supportToFounding, value); }

        public void Load(string json)
        {
            var s = SnapshotReader.Parse(json);
            Snapshot = s; SnapshotSha256 = ReactionSnapshotJson.Sha256(json);
            UnitsValid = SourceUnits.TryParse(s.Identity.PresentUnits, out var kn, out var m, out var why);
            ToKN = UnitsValid ? kn : 1; ToM = UnitsValid ? m : 1;
            UnitsText = UnitsValid ? $"{s.Identity.PresentUnits} (×{kn} → kN, ×{m} → m; ETABS units never changed by KSD)" : $"BLOCKED: {why}";
            bool same = s.FileBefore != null && s.FileAfter != null && s.FileBefore.Sha256 == s.FileAfter.Sha256;
            ProtectionText = $"Origin {s.Origin.ToUpperInvariant()}; model file SHA-256 before {Short(s.FileBefore?.Sha256)} after {Short(s.FileAfter?.Sha256)} - "
                + (same ? "unchanged during extraction" : "NOT CONFIRMED UNCHANGED");
            IdentityText = $"{s.Identity.ProgramName} {s.Identity.ProgramVersion} | model {s.Identity.ModelPath ?? "(unsaved)"} | locked {(s.Identity.IsLocked == true ? "yes" : "NO")} | captured {s.CapturedUtc:u} | adapter {s.Adapter}";
            Combinations.Clear();
            foreach (var c in s.Combinations.OrderBy(c => c.Name, StringComparer.Ordinal))
            {
                int rows = s.Rows.Count(r => r.LoadCase == c.Name);
                var row = new CombinationRow
                {
                    Name = c.Name, Type = c.Type, RawType = c.RawType, Proposed = SituationProposal.Propose(c.Name), RowsFound = rows,
                    MaxRowsPerSupport = rows == 0 ? 0 : s.Rows.Where(r => r.LoadCase == c.Name).GroupBy(r => r.SupportName).Max(g => g.Count()),
                    NonlinearReason = ReactionImport.NonlinearRefusal(c, s) is string nl ? nl.Substring("Not importable: ".Length) : "",
                    Availability = rows == 0 ? "no rows" : $"{rows} row(s) for {s.Rows.Where(r => r.LoadCase == c.Name).Select(r => r.SupportName).Distinct().Count()} support(s)",
                };
                row.Situation = row.Proposed;   // advisory only: the engineer must still confirm
                Combinations.Add(row);
            }
            Supports.Clear();
            foreach (var p in s.Supports.OrderBy(p => p.Name, StringComparer.Ordinal))
                Supports.Add(new SupportRow { Name = p.Name, X = p.X * ToM, Y = p.Y * ToM, Z = p.Z * ToM, FullyFixed = p.Restraints.All(b => b), LocalAxesRotated = p.LocalAxesRotated });
            Definitions.Clear(); UnmappedAcknowledgedBy = "";
            Raise(nameof(Snapshot)); Raise(nameof(UnitsText)); Raise(nameof(ProtectionText)); Raise(nameof(IdentityText)); Raise(nameof(HasNonConcurrent));
        }

        private static string Short(string? h) => string.IsNullOrEmpty(h) ? "(none)" : h!.Substring(0, Math.Min(12, h.Length));

        /// <summary>One F01 per selected support not yet assigned.</summary>
        public void ProposeColumnFootings()
        {
            foreach (var s in Supports.Where(x => x.Selected && x.AssignedTo == null))
            {
                var d = new FootingDefinitionRow { Ref = "F-" + s.Name, Type = FoundationType.F01, Supports = new[] { s.Name }, CentreX = s.X, CentreY = s.Y, SupportZ = s.Z, Note = "Column footing" };
                Definitions.Add(d); s.AssignedTo = d.Ref;
            }
        }

        /// <summary>Wall-group proposals (Batch 07): collinear supports at one level; each needs engineer confirmation before import.</summary>
        public void ProposeWallFootings(double maxGapM = 2.0)
        {
            if (Snapshot == null) throw new InvalidOperationException("Load a snapshot first.");
            var free = Snapshot.Supports.Where(p => Supports.Any(r => r.Name == p.Name && r.Selected && r.AssignedTo == null)).ToArray();
            foreach (var g in WallSupportGrouping.Propose(free, ToM, maxGapM))
            {
                var pts = Snapshot.Supports.Where(p => g.SupportNames.Contains(p.Name)).ToArray();
                var d = new FootingDefinitionRow
                {
                    Ref = "W-" + g.SupportNames.First(), Type = FoundationType.F02, Supports = g.SupportNames.ToArray(),
                    CentreX = pts.Average(p => p.X) * ToM, CentreY = pts.Average(p => p.Y) * ToM, SupportZ = g.ElevationM, DirectionRad = g.DirectionRad,
                    SupportCxM = g.LengthM, SupportCyM = 0.25, Note = g.Note,
                };
                Definitions.Add(d);
                foreach (var n in g.SupportNames) { var r = Supports.First(x => x.Name == n); r.AssignedTo = d.Ref; }
            }
        }

        public IReadOnlyList<string> Validate()
        {
            var e = new List<string>();
            if (Snapshot == null) { e.Add("No snapshot loaded."); return e; }
            if (!UnitsValid) e.Add(UnitsText);
            if (Snapshot.Identity.IsLocked != true) e.Add("Model was not locked (analysed) at extraction.");
            if (!(SupportToFoundingPlaneM >= 0)) e.Add("Declare the distance from the support joints to the founding plane.");
            if (Definitions.Count == 0) e.Add("No footing definitions: select supports and propose column or wall footings.");
            foreach (var d in Definitions.Where(d => d.NeedsConfirmation && string.IsNullOrWhiteSpace(d.ConfirmedBy))) e.Add($"Wall group {d.Ref} not confirmed by the engineer.");
            foreach (var d in Definitions.Where(d => !(d.SupportCxM > 0) || !(d.SupportCyM > 0))) e.Add($"{d.Ref}: support dimensions must be positive.");
            var inc = Combinations.Where(c => c.Include).ToList();
            if (inc.Count == 0) e.Add("No combination included.");
            foreach (var c in inc)
            {
                if (c.Situation == null) e.Add($"{c.Name}: design situation not classified.");
                if (string.IsNullOrWhiteSpace(c.ConfirmedBy)) e.Add($"{c.Name}: classification and factors not confirmed by the engineer.");
            }
            var open = string.IsNullOrWhiteSpace(_ackBy) ? UnmappedCombinations : UnmappedCombinations.Except(_ackNames, StringComparer.Ordinal).ToArray();
            if (open.Count > 0) e.Add($"Not mapped and not acknowledged by the engineer: {string.Join(", ", open)}. Include them, or enter your name to confirm that the design does not need them (CI-5).");
            if (Definitions.Select(d => d.Ref).Distinct(StringComparer.Ordinal).Count() != Definitions.Count) e.Add("Footing references must be unique.");
            return e;
        }

        /// <summary>Maps the snapshot into the project (adds or replaces the listed footings). Throws when <see cref="Validate"/> reports errors.</summary>
        public ImportOutcome Apply(ProjectWorkspace ws)
        {
            var errors = Validate();
            if (errors.Count > 0) throw new InvalidOperationException(string.Join(" ", errors));
            var snap = Snapshot!;
            var maps = Combinations.Where(c => c.Include).Select(c => new CombinationMapping(c.Name, c.Situation!.Value, c.PermanentFactor, c.SurchargeFactor, c.UpliftFactor, c.ConfirmedBy, c.SlsType)).ToArray();
            var ack = UnmappedCombinations.Count == 0 ? null : new UnmappedAcknowledgement(UnmappedCombinations, _ackBy, _ackUtc);
            var imported = new List<string>(); var excluded = new List<string>(); var blocked = new List<string>(); var made = new List<string>();
            foreach (var c in Combinations.Where(c => !c.Include)) excluded.Add($"{c.Name}: {(!c.Concurrent ? "not concurrent (" + c.Type + ")" : c.NonlinearReason.Length > 0 ? "not importable (" + c.NonlinearReason + ")" : c.MaxRowsPerSupport > 1 ? $"not importable ({c.MaxRowsPerSupport} rows per support)" : "not included by the engineer")}");
            var s = ws.Document.Settings;
            var recs = new List<FoundationRecord>();
            foreach (var d in Definitions)
            {
                var def = new FootingSourceDefinition
                {
                    UnmappedAcknowledgement = ack, FootingRef = d.Ref, Type = d.Type, SupportNames = d.Supports, CentreX = d.CentreX, CentreY = d.CentreY,
                    FoundingLevelZ = d.SupportZ - SupportToFoundingPlaneM!.Value, PlanRotationRad = d.DirectionRad,
                    Support = new ColumnFootprint(Length.Metres(d.SupportCxM), Length.Metres(d.SupportCyM), Length.Metres(0), Length.Metres(0)),
                    Template = new FoundationLoadInput
                    {
                        LoadCaseId = "template", L = Length.Metres(Math.Max(3, d.SupportCxM + 0.5)), B = Length.Metres(3), Thickness = Length.Metres(0.6),
                        FoundingDepth = Length.Metres(s.FoundingDepthM), ConcreteUnitWeight = s.ConcreteUnitWeight, ConcreteUnitWeightSource = s.ConcreteUnitWeightSource,
                        BackfillUnitWeight = s.BackfillUnitWeight, StructuralActionIncludesFoundationWeight = false, StructuralActionIncludesBackfill = false, StructuralActionIncludesSurcharge = false,
                    },
                };
                var imp = ReactionImport.Map(snap, def, maps);
                foreach (var f in imp.Findings)
                    (f.Severity == ImportSeverity.Blocked ? blocked : f.Severity == ImportSeverity.Excluded ? excluded : imported).Add($"{d.Ref}: {f}");
                var rec = new FoundationRecord
                {
                    Ref = d.Ref, Type = d.Type, SupportCxM = d.SupportCxM, SupportCyM = d.SupportCyM, X = d.CentreX, Y = d.CentreY,
                    RotationDeg = d.DirectionRad * 180 / Math.PI, FoundingLevelZ = def.FoundingLevelZ, SupportNames = d.Supports.ToList(),
                    // T3d (AUD-R1-032): the support coordinates as imported (m), kept apart from the editable plan position
                    ImportedSupports = d.Supports.Select(n => Supports.First(x => x.Name == n)).Select(x => new ImportedSupport { Name = x.Name, X = x.X, Y = x.Y, Z = x.Z }).ToList(),
                    ImportComplete = imp.Complete, ImportFindings = imp.Findings.Where(f => f.Severity != ImportSeverity.Info).Select(f => f.ToString()).ToList(),
                    Combinations = imp.Combinations.Select(c => new CombinationRecord
                    {
                        Id = c.Input.LoadCaseId, Situation = c.Situation, SlsType = c.SlsType, PermanentFactor = c.Input.PermanentFactor, SurchargeFactor = c.Input.SurchargeFactor,
                        UpliftFactor = c.Input.UpliftFactor, Fx = c.Input.StructuralAction.F.KN.X, Fy = c.Input.StructuralAction.F.KN.Y, Fz = c.Input.StructuralAction.F.KN.Z,
                        Mx = c.Input.StructuralAction.M.KNm.X, My = c.Input.StructuralAction.M.KNm.Y, Mz = c.Input.StructuralAction.M.KNm.Z,
                        ConfirmedBy = maps.First(mm => mm.Name == c.Input.LoadCaseId).ConfirmedBy,
                    }).ToList(),
                };
                imported.Add($"{d.Ref}: {rec.Combinations.Count} combination(s) imported{(imp.Complete ? "" : " - INCOMPLETE")}");
                recs.Add(rec); made.Add(d.Ref);
            }
            var id = snap.Identity;
            // R1-T3b (backlog R1.1): G_k and "Allow thinner footing" are carried over only to a column footing whose support name and
            // coordinates (within 1 mm) are unchanged, as "carried; confirm" (not used until the engineer confirms). Otherwise they are
            // not carried, and the import list says why. Nothing is dropped silently.
            var carried = new List<string>();
            foreach (var r in recs)
            {
                var old = ws.Document.Foundations.FirstOrDefault(f => f.Ref == r.Ref);
                var prior = old == null ? null : CarryOver.Declarations(old);
                if (prior == null) continue;
                string? why = CarryOver.Mismatch(old!, r);
                if (why == null)
                {
                    prior.SnapshotSha256 = SnapshotSha256; prior.CarriedUtc = DateTime.UtcNow; r.Carried = prior;
                    string line = $"{r.Ref}: {CarryOver.Label}: {prior.Describe()}. Not used until the engineer confirms it on the Foundations page.";
                    imported.Add(line); carried.Add(line);
                }
                else
                {
                    if (prior.HasPermanentLoad)
                        imported.Add($"{r.Ref}: the declared G_k ({prior.ColumnPermanentKN!.Value.ToString("0.##", CultureInfo.InvariantCulture)} kN) was not carried over: {why}. Enter G_k and its source again.");
                    if (prior.HasThinnerFooting)
                        imported.Add($"{r.Ref}: the declaration \"Allow thinner footing\" was not carried over: {why}. Declare it again if it is still needed.");
                }
            }
            ws.Edit(doc =>
            {
                foreach (var r in recs) { doc.Foundations.RemoveAll(f => f.Ref == r.Ref); doc.Foundations.Add(r); }
                doc.Imports.Add(new ImportProvenance
                {
                    Origin = snap.Origin, Program = id.ProgramName, ProgramVersion = id.ProgramVersion, ModelPath = id.ModelPath, Locked = id.IsLocked,
                    PresentUnits = id.PresentUnits, FileSha256Before = snap.FileBefore?.Sha256, FileSha256After = snap.FileAfter?.Sha256, SnapshotSha256 = SnapshotSha256,
                    UnmappedCombinations = UnmappedCombinations.ToList(), UnmappedAcknowledgedBy = ack?.Engineer ?? "", UnmappedAcknowledgedUtc = ack?.Utc,
                    CapturedUtc = snap.CapturedUtc, ImportedUtc = DateTime.UtcNow, Findings = blocked.Concat(excluded).ToList(),
                    Extraction = snap.IsolatedRun?.Describe().ToList(),
                });
            });
            return new ImportOutcome { Extraction = snap.IsolatedRun?.Describe() ?? Array.Empty<string>(), Imported = imported, Carried = carried, Excluded = excluded, Blocked = blocked, Footings = made, ShowRsaNotice = HasNonConcurrent || blocked.Any(b => b.IndexOf("concurrent", StringComparison.OrdinalIgnoreCase) >= 0) };
        }
    }
}
