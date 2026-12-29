using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Ksd.Domain.Checks;

namespace Ksd.Domain.CodeProfiles
{
    /// <summary>Source type of a parameter value (FD-05 Rev 0.4 §2, status categories).</summary>
    public enum SourceType
    {
        /// <summary>Signed review against a controlled copy of the standard. Only this establishes compliance.</summary>
        ControlledVerified,
        /// <summary>Observed in an uncontrolled reproduction / copy.</summary>
        PublicObserved,
        /// <summary>Reported by prior research.</summary>
        Reported,
        /// <summary>Candidate first-generation value.</summary>
        Baseline,
        /// <summary>Approved editable project preference (not a code value).</summary>
        ProjectDefault,
        /// <summary>Screening only.</summary>
        Provisional,
        /// <summary>Engineer input subject to mandatory limits.</summary>
        Override,
        /// <summary>No value adopted: a Product Owner decision is pending. The value is null and never activated.</summary>
        PendingDecision,
        /// <summary>Owner-approved method (B1–B12); the code value awaits controlled verification. The value is null and never activated.</summary>
        PendingVerification,
    }

    /// <summary>Resolution class used by gates.</summary>
    public enum ParameterResolution
    {
        /// <summary>Controlled verified, or a confirmed project default/override.</summary>
        Resolved,
        /// <summary>Usable for screening only (observed/reported/baseline/provisional, or unconfirmed where confirmation is required).</summary>
        Provisional,
        /// <summary>No adopted value (pending decision) or value missing.</summary>
        Unresolved,
    }

    public sealed class EngineerConfirmation
    {
        public EngineerConfirmation(string engineer, DateTime dateUtc, string reason)
        {
            if (string.IsNullOrWhiteSpace(engineer)) throw new ArgumentException("Engineer identity required.", nameof(engineer));
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Confirmation reason required.", nameof(reason));
            Engineer = engineer; DateUtc = dateUtc.ToUniversalTime(); Reason = reason;
        }

        public string Engineer { get; }
        public DateTime DateUtc { get; }
        public string Reason { get; }
    }

    /// <summary>
    /// One controlled parameter record (FD-05 §9 data contract, subset): ID, value (null when unknown,
    /// never zero-substituted), unit, standard and edition, clause/page, source type, provenance,
    /// pending-decision reference, candidate values (informational, never active) and confirmation.
    /// </summary>
    public sealed class ParameterRecord
    {
        public ParameterRecord(string id, string name, double? value, string unit, string standard, string clause,
            SourceType sourceType, string provenance, string? pendingDecisionId = null,
            IReadOnlyList<double>? candidateValues = null, bool requiresEngineerConfirmation = false,
            EngineerConfirmation? confirmation = null, string? applicability = null)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Parameter ID required.", nameof(id));
            if (value.HasValue && (double.IsNaN(value.Value) || double.IsInfinity(value.Value)))
                throw new ArgumentOutOfRangeException(nameof(value), "Parameter value must be finite or null.");
            if (sourceType == SourceType.PendingDecision)
            {
                if (value.HasValue) throw new ArgumentException($"{id}: a pending-decision parameter must not carry an active value.");
                if (string.IsNullOrWhiteSpace(pendingDecisionId)) throw new ArgumentException($"{id}: pending decision reference required.");
            }
            if (sourceType == SourceType.PendingVerification && value.HasValue)
                throw new ArgumentException($"{id}: a pending-verification parameter must not carry an active value.");
            if (sourceType == SourceType.Override && confirmation == null)
                throw new ArgumentException($"{id}: an override requires an engineer confirmation record.");
            Id = id; Name = name; Value = value; Unit = unit; Standard = standard; Clause = clause;
            SourceType = sourceType; Provenance = provenance; PendingDecisionId = pendingDecisionId;
            CandidateValues = candidateValues ?? Array.Empty<double>();
            RequiresEngineerConfirmation = requiresEngineerConfirmation;
            Confirmation = confirmation; Applicability = applicability;
        }

        public string Id { get; }
        public string Name { get; }
        public double? Value { get; }
        public string Unit { get; }
        public string Standard { get; }
        public string Clause { get; }
        public SourceType SourceType { get; }
        public string Provenance { get; }
        public string? PendingDecisionId { get; }
        /// <summary>Candidate values under discussion. Informational only: never used as the parameter value.</summary>
        public IReadOnlyList<double> CandidateValues { get; }
        public bool RequiresEngineerConfirmation { get; }
        public EngineerConfirmation? Confirmation { get; }
        public string? Applicability { get; }

        public ParameterResolution Resolution
        {
            get
            {
                if (SourceType == SourceType.PendingDecision || SourceType == SourceType.PendingVerification || !Value.HasValue) return ParameterResolution.Unresolved;
                if (RequiresEngineerConfirmation && Confirmation == null) return ParameterResolution.Provisional;
                switch (SourceType)
                {
                    case SourceType.ControlledVerified:
                        return ParameterResolution.Resolved;
                    case SourceType.ProjectDefault:
                    case SourceType.Override:
                        return ParameterResolution.Resolved;   // approved project input, not a code compliance claim
                    default:
                        return ParameterResolution.Provisional;
                }
            }
        }

        internal ParameterRecord WithConfirmation(EngineerConfirmation c) =>
            new ParameterRecord(Id, Name, Value, Unit, Standard, Clause, SourceType, Provenance, PendingDecisionId,
                CandidateValues, RequiresEngineerConfirmation, c, Applicability);

        internal string Canonical()
        {
            string D(double? v) => v.HasValue ? v.Value.ToString("R", CultureInfo.InvariantCulture) : "null";
            return string.Join("|", Id, Name, D(Value), Unit, Standard, Clause, SourceType.ToString(), Provenance,
                PendingDecisionId ?? "", string.Join(",", CandidateValues.Select(c => D(c))), RequiresEngineerConfirmation ? "1" : "0",
                Confirmation == null ? "" : $"{Confirmation.Engineer};{Confirmation.DateUtc:o};{Confirmation.Reason}", Applicability ?? "");
        }
    }

    /// <summary>CR-T1: one row of a table-valued parameter, with its own clause, source type and provenance (row-level status).</summary>
    public sealed class ParameterTableRow
    {
        public ParameterTableRow(string key, double? value, SourceType sourceType, string provenance, string? clause = null)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Row key required.", nameof(key));
            if (value.HasValue && (double.IsNaN(value.Value) || double.IsInfinity(value.Value))) throw new ArgumentOutOfRangeException(nameof(value));
            if ((sourceType == SourceType.PendingVerification || sourceType == SourceType.PendingDecision) && value.HasValue)
                throw new ArgumentException($"Row '{key}': a pending row must not carry an active value.");
            if (sourceType == SourceType.ControlledVerified && (!value.HasValue || string.IsNullOrWhiteSpace(provenance)))
                throw new ArgumentException($"Row '{key}': a controlled-verified row needs a value and controlled source evidence (provenance).");
            if (sourceType == SourceType.Override) throw new ArgumentException($"Row '{key}': overrides are engineer inputs, not table rows.");
            Key = key; Value = value; SourceType = sourceType; Provenance = provenance ?? ""; Clause = clause;
        }

        public string Key { get; }
        public double? Value { get; }
        public SourceType SourceType { get; }
        public string Provenance { get; }
        public string? Clause { get; }

        public ParameterResolution Resolution =>
            SourceType == SourceType.PendingDecision || SourceType == SourceType.PendingVerification || !Value.HasValue ? ParameterResolution.Unresolved
            : SourceType == SourceType.ControlledVerified || SourceType == SourceType.ProjectDefault ? ParameterResolution.Resolved
            : ParameterResolution.Provisional;
    }

    /// <summary>
    /// CR-T1: versioned table-valued code parameter keyed by a selecting input (strength class, exposure class, roughness category).
    /// Its ID is the parameter ID it replaces (P18, P22, P31, P32); when a profile holds a table, the table governs that ID.
    /// </summary>
    public sealed class ParameterTable
    {
        private readonly Dictionary<string, ParameterTableRow> _rows;

        public ParameterTable(string id, string name, string unit, string standard, string clause, string keyName, string version, IEnumerable<ParameterTableRow> rows)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Table ID required.", nameof(id));
            if (string.IsNullOrWhiteSpace(version)) throw new ArgumentException("Table version required.", nameof(version));
            var list = rows?.ToList() ?? throw new ArgumentNullException(nameof(rows));
            if (list.Count == 0) throw new ArgumentException($"Table {id} has no rows.");
            var dup = list.GroupBy(r => Normalize(r.Key)).FirstOrDefault(g => g.Count() > 1);
            if (dup != null) throw new ArgumentException($"Table {id}: duplicate row key '{dup.Key}'.");
            Id = id; Name = name; Unit = unit; Standard = standard; Clause = clause; KeyName = keyName; Version = version;
            Rows = list.ToArray();
            _rows = Rows.ToDictionary(r => Normalize(r.Key), StringComparer.Ordinal);
        }

        public string Id { get; }
        public string Name { get; }
        public string Unit { get; }
        public string Standard { get; }
        public string Clause { get; }
        public string KeyName { get; }
        public string Version { get; }
        public IReadOnlyList<ParameterTableRow> Rows { get; }

        /// <summary>Case- and whitespace-insensitive key match ("Rough " = "rough"); no nearest-row or interpolation fallback.</summary>
        public static string Normalize(string? key) => string.Join(" ", (key ?? "").Trim().ToLowerInvariant().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));

        public ParameterTableRow? Row(string? key) => _rows.TryGetValue(Normalize(key), out var r) ? r : null;

        public static string Label(string id, string? key) => $"{id}[{(string.IsNullOrWhiteSpace(key) ? "no key" : Normalize(key))}]";

        internal IEnumerable<string> Canonical()
        {
            string D(double? v) => v.HasValue ? v.Value.ToString("R", CultureInfo.InvariantCulture) : "null";
            yield return $"table={Id}|{Name}|{Unit}|{Standard}|{Clause}|{KeyName}|{Version}";
            foreach (var r in Rows.OrderBy(r => Normalize(r.Key), StringComparer.Ordinal))
                yield return string.Join("|", Label(Id, r.Key), $"{Name} [{r.Key}]", D(r.Value), Unit, Standard, r.Clause ?? Clause, r.SourceType.ToString(), r.Provenance, "", "", "0", "", $"table {Id} v{Version}");
        }
    }

    /// <summary>Resolution of a table-valued parameter for one key.</summary>
    public sealed class TableResolution
    {
        internal TableResolution(string label, double? value, ParameterResolution resolution, ParameterTableRow? row) { Label = label; Value = value; Resolution = resolution; Row = row; }
        public string Label { get; }
        /// <summary>Row value for calculation use; null when unresolved (missing key, missing row or pending row).</summary>
        public double? Value { get; }
        public ParameterResolution Resolution { get; }
        public ParameterTableRow? Row { get; }
    }

    /// <summary>
    /// Immutable, identifiable code profile (FD-05 §9): frozen per design revision; its SHA-256 hash is
    /// stored with every calculation result. Changes (e.g. an engineer confirmation) create a NEW
    /// profile with a new version and hash; the original is unchanged.
    /// </summary>
    public sealed class CodeProfile
    {
        private readonly Dictionary<string, ParameterRecord> _byId;

        private readonly Dictionary<string, ParameterTable> _tables;

        public CodeProfile(string profileId, string version, string jurisdiction, IEnumerable<ParameterRecord> parameters, IEnumerable<ParameterTable>? tables = null)
        {
            if (string.IsNullOrWhiteSpace(profileId)) throw new ArgumentException("Profile ID required.", nameof(profileId));
            if (string.IsNullOrWhiteSpace(version)) throw new ArgumentException("Version required.", nameof(version));
            ProfileId = profileId; Version = version; Jurisdiction = jurisdiction;
            var list = parameters?.ToList() ?? throw new ArgumentNullException(nameof(parameters));
            var dup = list.GroupBy(p => p.Id).FirstOrDefault(g => g.Count() > 1);
            if (dup != null) throw new ArgumentException($"Duplicate parameter ID '{dup.Key}'.");
            Parameters = list.OrderBy(p => p.Id, StringComparer.Ordinal).ToArray();
            _byId = Parameters.ToDictionary(p => p.Id, StringComparer.Ordinal);
            Tables = (tables ?? Array.Empty<ParameterTable>()).OrderBy(t => t.Id, StringComparer.Ordinal).ToArray();
            var tdup = Tables.GroupBy(t => t.Id).FirstOrDefault(g => g.Count() > 1);
            if (tdup != null) throw new ArgumentException($"Duplicate parameter table '{tdup.Key}'.");
            _tables = Tables.ToDictionary(t => t.Id, StringComparer.Ordinal);
            // tables are appended only when present, so the canonical text and hash of table-free profiles are unchanged
            Canonical = string.Join("\n", new[] { $"profile={ProfileId}", $"version={Version}", $"jurisdiction={Jurisdiction}" }
                .Concat(Parameters.Select(p => p.Canonical())).Concat(Tables.SelectMany(t => t.Canonical())));
            using (var sha = SHA256.Create())
                Hash = string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(Canonical)).Select(b => b.ToString("x2")));
        }

        public string ProfileId { get; }
        public string Version { get; }
        public string Jurisdiction { get; }
        public IReadOnlyList<ParameterRecord> Parameters { get; }
        /// <summary>Deterministic canonical text (parameter order by ID, invariant culture, round-trip doubles).</summary>
        public string Canonical { get; }
        /// <summary>SHA-256 of <see cref="Canonical"/>, lower-case hex.</summary>
        public string Hash { get; }

        public ParameterRecord Get(string id) =>
            _byId.TryGetValue(id, out var p) ? p : throw new KeyNotFoundException($"Parameter '{id}' is not in profile {ProfileId} {Version}.");

        public bool Contains(string id) => _byId.ContainsKey(id);

        /// <summary>CR-T1 table-valued parameters (empty for profiles without tables).</summary>
        public IReadOnlyList<ParameterTable> Tables { get; }

        public bool HasTable(string id) => _tables.ContainsKey(id ?? "");

        public ParameterTable GetTable(string id) =>
            _tables.TryGetValue(id ?? "", out var t) ? t : throw new KeyNotFoundException($"Parameter table '{id}' is not in profile {ProfileId} {Version}.");

        /// <summary>Row of a table-valued parameter for a key: unresolved for a missing key, a missing row or a pending row (never a nearest row).</summary>
        public TableResolution Resolve(string id, string? key)
        {
            var t = GetTable(id);
            var row = string.IsNullOrWhiteSpace(key) ? null : t.Row(key);
            var res = row?.Resolution ?? ParameterResolution.Unresolved;
            return new TableResolution(ParameterTable.Label(id, key), res == ParameterResolution.Unresolved ? null : row!.Value, res, row);
        }

        /// <summary>
        /// Value for calculation use. Returns null for an unresolved parameter (pending decision or
        /// missing): callers must then report BLOCKED / NOT VERIFIED, never substitute a default.
        /// </summary>
        public double? ValueOf(string id) => Get(id).Resolution == ParameterResolution.Unresolved ? null : Get(id).Value;

        /// <summary>Records an engineer confirmation and returns a NEW profile version; this profile is unchanged.</summary>
        public CodeProfile Confirm(string parameterId, EngineerConfirmation confirmation, string newVersion)
        {
            var p = Get(parameterId);
            if (!p.RequiresEngineerConfirmation)
                throw new InvalidOperationException($"{parameterId} does not require engineer confirmation.");
            if (p.SourceType == SourceType.PendingDecision)
                throw new InvalidOperationException($"{parameterId} is a pending Product Owner decision ({p.PendingDecisionId}); confirmation cannot adopt a value.");
            if (string.Equals(newVersion, Version, StringComparison.Ordinal))
                throw new ArgumentException("A confirmation must create a new profile version.", nameof(newVersion));
            return new CodeProfile(ProfileId, newVersion, Jurisdiction,
                Parameters.Select(x => x.Id == parameterId ? x.WithConfirmation(confirmation) : x), Tables);
        }
    }

    /// <summary>
    /// Definition of an engineering check: ID, governing clause, the code-profile parameters it REQUIRES and
    /// the source of that mapping. Instances can only be created inside this assembly (controlled
    /// <see cref="CheckDefinitionRegistry"/>), so callers cannot bypass the profile gate with an arbitrary,
    /// empty or incomplete parameter list (PM review of 479fa66, item 1).
    /// </summary>
    public sealed class CheckDefinition
    {
        internal CheckDefinition(string checkId, string clauseRef, IReadOnlyList<string> requiredParameterIds, string mappingSource = "test",
            CheckDefinitionMetadata? metadata = null)
        {
            Metadata = metadata;
            if (string.IsNullOrWhiteSpace(checkId)) throw new ArgumentException("Check ID required.", nameof(checkId));
            if (string.IsNullOrWhiteSpace(clauseRef)) throw new ArgumentException("Clause reference required.", nameof(clauseRef));
            if (requiredParameterIds == null) throw new ArgumentNullException(nameof(requiredParameterIds));
            if (requiredParameterIds.Any(string.IsNullOrWhiteSpace)) throw new ArgumentException("Blank parameter ID.", nameof(requiredParameterIds));
            CheckId = checkId;
            ClauseRef = clauseRef;
            RequiredParameterIds = requiredParameterIds.Distinct(StringComparer.Ordinal).ToArray();
            MappingSource = mappingSource;
        }

        public string CheckId { get; }
        public string ClauseRef { get; }
        public IReadOnlyList<string> RequiredParameterIds { get; }
        /// <summary>Controlled document that establishes the parameter mapping.</summary>
        public string MappingSource { get; }
        /// <summary>B12 definition record (version, inputs, applicability, method, acceptance, benchmarks, verification); null for pre-B12 definitions.</summary>
        public CheckDefinitionMetadata? Metadata { get; }
    }

    /// <summary>B12 controlled-definition record. <see cref="Verified"/> is false until controlled CES verification is complete.</summary>
    public sealed class CheckDefinitionMetadata
    {
        internal CheckDefinitionMetadata(string version, string inputs, string applicability, string method, string acceptance, string benchmarks, bool verified = false)
        {
            Version = version; RequiredInputs = inputs; Applicability = applicability; Method = method; Acceptance = acceptance; Benchmarks = benchmarks; Verified = verified;
        }

        public string Version { get; }
        public string RequiredInputs { get; }
        public string Applicability { get; }
        public string Method { get; }
        public string Acceptance { get; }
        public string Benchmarks { get; }
        public bool Verified { get; }
    }

    /// <summary>Mandatory check set of a foundation system / design scope (for compliance completeness).</summary>
    public sealed class MandatoryCheckSet
    {
        internal MandatoryCheckSet(string setId, IReadOnlyList<string> checkIds, string source)
        {
            if (string.IsNullOrWhiteSpace(setId)) throw new ArgumentException("Set ID required.", nameof(setId));
            if (checkIds == null || checkIds.Count == 0) throw new ArgumentException("A mandatory set needs at least one check.", nameof(checkIds));
            SetId = setId; CheckIds = checkIds.Distinct(StringComparer.Ordinal).ToArray(); Source = source;
        }

        public string SetId { get; }
        public IReadOnlyList<string> CheckIds { get; }
        public string Source { get; }
    }

    /// <summary>
    /// Controlled, immutable, versioned registry of check definitions and mandatory check sets. Only mappings
    /// stated in controlled documents are included; unimplemented checks are NOT given invented mappings,
    /// and an unknown check ID is gated to BLOCKED. No mandatory check set is defined yet (FD-01 SRS-26 lists
    /// check families per system but no controlled check-ID set), so compliance is NOT VERIFIED.
    /// </summary>
    public sealed class CheckDefinitionRegistry
    {
        private readonly Dictionary<string, CheckDefinition> _defs;
        private readonly Dictionary<string, MandatoryCheckSet> _sets;

        internal CheckDefinitionRegistry(string version, IEnumerable<CheckDefinition> definitions, IEnumerable<MandatoryCheckSet> mandatorySets)
        {
            if (string.IsNullOrWhiteSpace(version)) throw new ArgumentException("Registry version required.", nameof(version));
            Version = version;
            _defs = definitions.ToDictionary(d => d.CheckId, StringComparer.Ordinal);
            _sets = mandatorySets.ToDictionary(m => m.SetId, StringComparer.Ordinal);
            foreach (var set in _sets.Values)
            {
                var undefined = set.CheckIds.Where(c => !_defs.ContainsKey(c)).ToArray();
                if (undefined.Length > 0) throw new ArgumentException($"Mandatory set {set.SetId} references undefined checks: {string.Join(", ", undefined)}.");
            }
        }

        public string Version { get; }
        public IReadOnlyCollection<CheckDefinition> Definitions => _defs.Values;
        public IReadOnlyCollection<MandatoryCheckSet> MandatorySets => _sets.Values;
        public bool TryGet(string checkId, out CheckDefinition definition) => _defs.TryGetValue(checkId ?? "", out definition!);
        public bool TryGetMandatorySet(string setId, out MandatoryCheckSet set) => _sets.TryGetValue(setId ?? "", out set!);

        private const string Fd05 = "FD-05 Rev 0.4 §3 (P01, P03, P07–P10) and §5 clause register";

        private const string Adv01 = "FD-05 Rev 0.4 §5/§6 code register (RC02, RC03, GT01, GT02, AC01) with ADV-01 Rev 0.2 ALG-C11–C14, C20";

        /// <summary>The controlled registry used by production code.</summary>
        private const string B12 = "FD-05 Rev 0.4 §5 (RC09–RC13, GT03) registered per owner decision B12; ADV-01 Rev 0.2 ALG-C26/C27/C29/C30";

        private static CheckDefinitionMetadata Meta(string inputs, string applicability, string method, string acceptance, string benchmarks) =>
            new CheckDefinitionMetadata("1.0-unverified", inputs, applicability, method, acceptance, benchmarks, verified: false);

        public static CheckDefinitionRegistry Controlled { get; } = new CheckDefinitionRegistry("CDR-0.3 (FD-05 Rev 0.4; ADV-01 Rev 0.2; B1–B12 owner approved, controlled verification pending)", new[]
        {
            // B10 (supersedes the PD-3 mapping): required cover = max(bond, durability, casting minimum) + Δc_dev; casting minima P29/P30 pending verification.
            new CheckDefinition("RC02-COVER", "CES 149 §4.4.1.1–4.4.1.3 (FD-05 RC02; B10)", new[] { "P17", "P29", "P30" }, B12,
                Meta("c_min,dur (exposure, structural class), Δc_dev, casting condition, bar diameters", "all F01/F02 faces",
                    "c_nom = max(φ, c_min,dur, 10 mm, casting minimum) + Δc_dev", "c_prov ≥ c_nom (FAIL otherwise; not waivable)", "B5/B7 tests: 50, 42, 75+10 mm")),
            // FD-05 §5 RC03 / ALG-C20: fcd = αcc fck/γc (P01, P03), fyd = fyk/γs (P04, P05).
            new CheckDefinition("RC03-FLEXURE", "CES 149 §6.1, §9.2.1.1 (FD-05 RC03; ALG-C20)", new[] { "P01", "P03", "P04", "P05" }, Adv01),
            // ALG-C11 allowable-pressure screens (FD-05 GT01 screen only; §8 soil pressure is a project setting, not code
            // resistance): no code parameters; results are screening-basis, never a final PASS.
            new CheckDefinition("GT01-BEARING-SLS", "FD-03 ETD-03; FD-05 GT01 (screen; ALG-C11)", Array.Empty<string>(), Adv01),
            new CheckDefinition("GT01-BEARING-SEISMIC", "FD-03 ETD-03; FD-05 GT01, §8 (screen; ALG-C11/C10)", Array.Empty<string>(), Adv01),
            // ALG-C12: EC7 ULS bearing resistance requires the design approach (P12, PD-2).
            new CheckDefinition("GT01-BEARING-ULS", "CES 158 §6.5.2, Annex D (FD-05 GT01; ALG-C12)", new[] { "P12" }, Adv01),
            // ALG-C13: sliding resistance factors from the design approach (P12, PD-2).
            new CheckDefinition("GT02-SLIDING", "CES 158 §6.5.3 (FD-05 GT02; ALG-C13)", new[] { "P12" }, Adv01),
            // ALG-C14: EQU / UPL on the selected EQU combinations (FD-05 AC01); factors come from the imported combination.
            new CheckDefinition("AC01-EQU-OVERTURNING", "CES 141 §6.4.2; EN 1990 Table A1.2(A) (FD-05 AC01; ALG-C14; AUD-R1-005)", new[] { "P45", "P46" }, Adv01),
            new CheckDefinition("AC01-UPL-UPLIFT", "CES 141 §6.4.2; CES 158 §2.4.7.4; EN 1990 Table A1.2(A) (FD-05 AC01; ALG-C14; AUD-R1-005)", new[] { "P45", "P46" }, Adv01),
            // FD-05 §5 RC04; §3 P07/P08 are the one-way shear constants; C_Rd,c = 0.18/γc requires P03.
            new CheckDefinition("RC04-ONE-WAY-SHEAR", "CES 149 §6.2.2 (FD-05 RC04)", new[] { "P03", "P07", "P08" }, Fd05),
            // FD-05 §5 RC06; §3 P09 punching C_Rd,c / k1 kept separate from one-way values; /γc requires P03.
            new CheckDefinition("RC06-PUNCHING-FOOTING", "CES 149 §6.4.2–6.4.4 Eq. 6.38–6.51 (FD-05 RC06; PO decision P1 of 2026-12-19: concentric and eccentric, perimeters of Fig. 6.15)", new[] { "P03", "P09a", "P09b" }, Fd05),
            // FD-05 §5 RC07 / §4: v_Rd,max = coef·ν·f_cd with f_cd = α_cc f_ck / γc (P01, P03) and coef = P10 (PD-1 pending).
            new CheckDefinition("RC07-PUNCHING-FACE", "CES 149 §6.4.5(3) Eq. 6.53 (FD-05 RC07; DR-01)", new[] { "P01", "P03", "P10", "P41", "P42" }, Fd05),
            // ---- B12 registrations (not activated: required parameters pending verification keep the gate BLOCKED) ----
            new CheckDefinition("RC09-INTERFACE-SHEAR", "CES 149 §6.2.5 (FD-05 RC09)", new[] { "P01", "P03", "P31", "P32", "P41", "P42" }, B12,
                Meta("joint roughness category, interface area, crossing steel, normal stress", "column/wall–footing construction joint with shear transfer",
                    "v_Rdi = c·f_ctd + μσ_n + ρf_yd(μ sinα + cos α) ≤ 0.5νf_cd; v_Edi = H/A_i", "v_Edi ≤ v_Rdi", "B7 test-profile benchmark")),
            new CheckDefinition("RC10-LOCAL-BEARING", "CES 149 §6.7 (FD-05 RC10; ALG-C27)", new[] { "P01", "P03" }, B12,
                Meta("loaded area, imported compression, interface moments", "column/wall bearing on footing", "F_Rdu = A f_cd √(A_c1/A_c0) ≤ 3 A f_cd; A = A_c0, or min(A_comp, A_eff) with a joint moment (AUD-R1-022, PO decision P3)", "N_Ed ≤ F_Rdu", "C04 12240 kN")),
            new CheckDefinition("RC11-CRACK-WIDTH", "CES 149 §7.3.1–7.3.4 (FD-05 RC11; ALG-C29; B8)", new[] { "P20", "P21", "P35", "P36", "P37", "P38" }, B12,
                Meta("exposure class, w_max, SLS combination, load duration, E_c,eff", "quasi-permanent SLS combinations unless a documented not-required rule applies",
                    "w_k = s_r,max(ε_sm − ε_cm); h_c,ef, ρ_p,eff, k1–k4, k_t", "w_k ≤ w_max", "C04 σ_s 151.1 MPa; B7 hand calculation")),
            new CheckDefinition("RC12-ANCHORAGE", "CES 149 §8.4, §8.7, §9.8.2.2 (FD-05 RC12; ALG-C26; B6)", new[] { "P02", "P03", "P04", "P05", "P33", "P34" }, B12,
                Meta("bar layers, f_ctk,0.05 (tabulated or engineer override with provenance), starter data, lap data", "bottom bars (both sides), required top bars, starters, laps",
                    "§9.8.2.2 F_s = R z_e/z_i at x = h/2; full-yield screen retained; l_bd, l_b,min, l_0", "l_req ≤ l_avail", "E06 682.0 mm; C04 852.5 mm; B7 §9.8.2.2 hand calculation")),
            new CheckDefinition("RC12-SPACING", "CES 149 §8.2, §9.3.1.1(3), §9.8.2.1 (FD-05 RC12; ALG-C30; B9; AUD-R1-018)", new[] { "P23", "P24", "P25", "P26", "P27", "P43", "P44" }, B12,
                Meta("bar diameter, aggregate size, actual arrangement", "every layer", "s_clear ≥ max(k1φ, d_g + k2, 20); s ≤ s_max; F01 bottom bars crossing the column zone: s ≤ min(P43·h, P44); φ ≥ φ_min", "all limits met", "C04 130 vs 25 mm")),
            new CheckDefinition("RC13-REINF-LIMITS", "CES 149 §9.2.1.1, §9.3.1.1, §9.8.2.1 (FD-05 RC13; B4/B5)", new[] { "P05", "P19", "P39", "P40" }, B12,
                Meta("actual A_s, d, section width per layer", "each direction and layer; §9.2/9.3/9.8 applicability to be verified",
                    "A_s,min = max(P39 f_ctm/f_yk, P40) b d; A_s,max = P19 A_c", "A_s,min ≤ A_s ≤ A_s,max", "C04 798.3 mm²/m")),
            new CheckDefinition("GT03-SETTLEMENT", "CES 158 §6.6 (FD-05 GT03; R1 domain: engineer-declared settlement)", Array.Empty<string>(), B12,
                Meta("settlement estimate and limit from the geotechnical report, with provenance", "SLS; R1 does not compute settlement",
                    "s_declared vs s_allow", "s ≤ s_allow (screening, never final PASS)", "B7 test")),
        }, Array.Empty<MandatoryCheckSet>());
    }

    /// <summary>Result of applying the profile gate to an engineering check.</summary>
    public sealed class GatedCheckResult
    {
        internal GatedCheckResult(CheckResult underlying, CheckStatus status, string profileHash, IReadOnlyList<string> unresolved,
            IReadOnlyList<string> provisional, string reason, bool definitionKnown = true)
        {
            Underlying = underlying; Status = status; ProfileHash = profileHash;
            UnresolvedParameters = unresolved; ProvisionalParameters = provisional; Reason = reason; DefinitionKnown = definitionKnown;
        }

        /// <summary>False when the check ID had no controlled definition (result gated to BLOCKED).</summary>
        public bool DefinitionKnown { get; }

        /// <summary>The computed check before gating (kept for traceability; e.g. a screening FAIL).</summary>
        public CheckResult Underlying { get; }
        /// <summary>Final status after the profile gate.</summary>
        public CheckStatus Status { get; }
        public string ProfileHash { get; }
        public IReadOnlyList<string> UnresolvedParameters { get; }
        public IReadOnlyList<string> ProvisionalParameters { get; }
        public string Reason { get; }
    }

    /// <summary>
    /// Prevents a final engineering PASS (or a final FAIL verdict) while mandatory code parameters are
    /// unresolved (FD-05 §9–10): any unresolved required parameter → BLOCKED; otherwise any provisional
    /// required parameter → NOT VERIFIED (screening). The underlying computed status is retained.
    /// BLOCKED / NOT VERIFIED / NOT APPLICABLE underlying results are never upgraded.
    /// </summary>
    public static class ProfileGate
    {
        /// <summary>
        /// Gate a computed check using the parameters REQUIRED BY ITS DEFINITION. The result's check ID must
        /// match the definition (a result cannot be gated against another check's requirements).
        /// </summary>
        /// <summary>
        /// Gate a computed check using the controlled registry: an unknown check ID is BLOCKED (never a final
        /// PASS); otherwise the registry definition's required parameters are applied.
        /// </summary>
        public static GatedCheckResult Apply(CheckDefinitionRegistry registry, CheckResult check, CodeProfile profile)
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            if (check == null) throw new ArgumentNullException(nameof(check));
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (!registry.TryGet(check.CheckId, out var def))
                return new GatedCheckResult(check, CheckStatus.Blocked, profile.Hash, Array.Empty<string>(), Array.Empty<string>(),
                    $"No controlled check definition for '{check.CheckId}' in {registry.Version}; required parameters unknown (computed {StatusText.Of(check.Status)} retained as screening only).",
                    definitionKnown: false);
            return Apply(def, check, profile);
        }

        public static GatedCheckResult Apply(CheckDefinition definition, CheckResult check, CodeProfile profile)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (check == null) throw new ArgumentNullException(nameof(check));
            if (!string.Equals(definition.CheckId, check.CheckId, StringComparison.Ordinal))
                throw new ArgumentException($"Result '{check.CheckId}' does not belong to check definition '{definition.CheckId}'.");
            return Apply(check, profile, definition.RequiredParameterIds);
        }

        private static GatedCheckResult Apply(CheckResult check, CodeProfile profile, IEnumerable<string> requiredParameterIds)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            var ids = requiredParameterIds.Distinct().ToArray();
            // CR-T1: a table-valued requirement is resolved from the row the check used (check.ParameterKeys); no key → unresolved
            var tableRes = ids.Where(profile.HasTable).Select(i => profile.Resolve(i, check.ParameterKeys.TryGetValue(i, out var k) ? k : null)).ToArray();
            var scalar = ids.Where(i => !profile.HasTable(i)).ToArray();
            var missing = scalar.Where(i => !profile.Contains(i)).ToArray();
            var unresolved = scalar.Where(profile.Contains).Where(i => profile.Get(i).Resolution == ParameterResolution.Unresolved)
                .Concat(missing).Concat(tableRes.Where(r => r.Resolution == ParameterResolution.Unresolved).Select(r => r.Label)).ToArray();
            var provisional = scalar.Where(profile.Contains).Where(i => profile.Get(i).Resolution == ParameterResolution.Provisional)
                .Concat(tableRes.Where(r => r.Resolution == ParameterResolution.Provisional).Select(r => r.Label)).ToArray();

            if (check.Status != CheckStatus.Pass && check.Status != CheckStatus.Fail)
                return new GatedCheckResult(check, check.Status, profile.Hash, unresolved, provisional, check.Reason);

            if (unresolved.Length > 0)
                return new GatedCheckResult(check, CheckStatus.Blocked, profile.Hash, unresolved, provisional,
                    $"Code profile unresolved for: {string.Join(", ", unresolved)} (computed {StatusText.Of(check.Status)} retained as screening only).");
            if (provisional.Length > 0)
                return new GatedCheckResult(check, CheckStatus.NotVerified, profile.Hash, unresolved, provisional,
                    $"Provisional/unconfirmed parameters: {string.Join(", ", provisional)} (computed {StatusText.Of(check.Status)} is screening only).");
            return new GatedCheckResult(check, check.Status, profile.Hash, unresolved, provisional, check.Reason);
        }
    }

    /// <summary>
    /// Working profile ETH-EC-2015 seed (FD-05 Rev 0.4 §3, §6, §8; values observed in uncontrolled CES copies
    /// recorded as PublicObserved; C02-01 controlled verification BLOCKED, so NO parameter is ControlledVerified).
    /// Disputed or undecided items are PendingDecision with null value: PD-1 punching face coefficient and kmax,
    /// PD-2 EC7 design approach, PD-3 cover casting condition, PD-4 EN 1998-5 adoption.
    /// </summary>
    public static class EthEc2015
    {
        public const string ProfileId = "ETH-EC-2015";
        private const string Ces149 = "CES 149:2015 (EN 1992-1-1:2004 adaptation)";
        private const string En1990 = "EN 1990 Annex A1 (CES wording NOT CONFIRMED)";
        private const string PVEqu = "PO decision 2026-12-29 19:35 (c): EN 1990 Table A1.2(A) recommended value; CES wording pending verification. Candidate values are informational only.";
        private const string Obs = "Observed in uncontrolled CES copy supplied by PO (SHA-256 recorded in issue #3); controlled verification C02-01 BLOCKED.";

        public static CodeProfile Seed(string version = "0.2.3-draft") => new CodeProfile(ProfileId, version, "Ethiopia (first-generation Ethiopian Eurocode framework)", new[]
        {
            new ParameterRecord("P01", "alpha_cc", 0.85, "-", Ces149, "§3.1.6(1) Note", SourceType.PublicObserved, Obs),
            new ParameterRecord("P02", "alpha_ct", 0.85, "-", Ces149, "§3.1.6(2) Note", SourceType.PublicObserved, Obs),
            new ParameterRecord("P03", "gamma_c (persistent & transient)", 1.5, "-", Ces149, "§2.4.2.4 Table 2.1N", SourceType.PublicObserved, Obs),
            new ParameterRecord("P04", "gamma_s (persistent & transient)", 1.15, "-", Ces149, "§2.4.2.4 Table 2.1N", SourceType.PublicObserved, Obs),
            new ParameterRecord("P05", "f_yk (S500)", 500, "MPa", "Project", "FD-05 §3 P05", SourceType.ProjectDefault, "Approved project default (FD-05 §3)."),
            new ParameterRecord("P06", "concrete unit weight (reinforced)", 25, "kN/m3", "CES 142:2015 (EN 1991-1-1:2002 adaptation)", "Table A.1 (24 + 1 for reinforcement)", SourceType.PublicObserved, Obs, applicability: "Actual material weight overrides."),
            new ParameterRecord("P07", "C_Rd,c numerator (one-way shear), applied as value/gamma_c", 0.18, "-", Ces149, "§6.2.2(1) Note", SourceType.PublicObserved, Obs),
            new ParameterRecord("P08", "k1 (one-way shear)", 0.15, "-", Ces149, "§6.2.2(1) Note", SourceType.PublicObserved, Obs),
            new ParameterRecord("P09a", "C_Rd,c numerator (punching), applied as value/gamma_c", 0.18, "-", Ces149, "§6.4.4(1) Note", SourceType.PublicObserved, Obs),
            new ParameterRecord("P09b", "k1 (punching)", 0.1, "-", Ces149, "§6.4.4(1) Note", SourceType.PublicObserved, Obs),
            new ParameterRecord("P10", "punching face coefficient (v_Rd,max = coef * nu * f_cd)", null, "-", Ces149, "§6.4.5(3) Note",
                SourceType.PendingDecision, "EV-03 Rev00 §5 / EV-03-PR D04 (EV-04 package C): candidate 0.5 confirmed in the supplied CES 149 text, National Annex dependent; former FD-05 working value 0.4 is a diagnostic screen only, not a candidate. Production activation pending (PD-1).",
                pendingDecisionId: "PD-1", candidateValues: new[] { 0.5 }),
            new ParameterRecord("P11", "k_max (punching reinforcement)", null, "-", Ces149, "not present in CES 149",
                SourceType.PendingDecision, "FD-05 candidate 1.5 (A1:2014) not found in CES 149; links blocked.", pendingDecisionId: "PD-1"),
            new ParameterRecord("P12", "EC7 design approach (DA1/DA2/DA3)", null, "-", "CES 158:2015 / CES 141:2015", "§2.4.7.3.4.1(1)P / A1.3.1(5)",
                SourceType.PendingDecision, "Local/National annex choice not provided; ADV-02.", pendingDecisionId: "PD-2", candidateValues: new[] { 1.0, 2.0, 3.0 }),
            new ParameterRecord("P13", "minimum cover casting condition (against blinding 40 / against soil 75)", null, "mm", Ces149, "§4.4.1.3(4)",
                SourceType.PendingDecision, "Project nominal 60 mm vs casting condition (ADV-05); PO decision pending.", pendingDecisionId: "PD-3", candidateValues: new[] { 40.0, 75.0 }),
            new ParameterRecord("P14", "EN 1998-5 (seismic geotechnical) adoption", null, "-", "CES 160:2015 §4.4.2.6(1)P references ES EN 1998-5:2015", "-",
                SourceType.PendingDecision, "Adoption/availability unconfirmed; seismic geotechnical checks NOT VERIFIED.", pendingDecisionId: "PD-4"),
            new ParameterRecord("P15", "gamma_Rd (individual elements, q <= 3)", 1.0, "-", "CES 160:2015 (EN 1998-1:2004 adaptation)", "§4.4.2.6(4)", SourceType.PublicObserved, Obs),
            new ParameterRecord("P16", "gamma_Rd (individual elements, q > 3)", 1.2, "-", "CES 160:2015 (EN 1998-1:2004 adaptation)", "§4.4.2.6(4)", SourceType.PublicObserved, Obs),
            new ParameterRecord("P17", "nominal cover (project preference)", 60, "mm", "Project", "FD-05 §8", SourceType.ProjectDefault,
                "Project preference; durability and casting condition (P13, PD-3) govern.", requiresEngineerConfirmation: true),
            // ---- B4–B10 parameters: owner-approved methods; values PENDING controlled CES 149 verification (null, never activated) ----
            new ParameterRecord("P18", "f_ctk,0.05 (tabulated by strength class)", null, "MPa", Ces149, "§3.1.2 Table 3.1", SourceType.PendingVerification, PV, applicability: "B7: tabulated value; engineer override only with justification and provenance."),
            new ParameterRecord("P19", "A_s,max ratio (x A_c)", null, "-", Ces149, "§9.2.1.1(3) Note", SourceType.PendingVerification, PV, candidateValues: new[] { 0.04 }, applicability: "B5: footing applicability under investigation."),
            new ParameterRecord("P20", "k3 (crack spacing)", null, "-", Ces149, "§7.3.4(3) Note", SourceType.PendingVerification, PV, candidateValues: new[] { 3.4 }),
            new ParameterRecord("P21", "k4 (crack spacing)", null, "-", Ces149, "§7.3.4(3) Note", SourceType.PendingVerification, PV, candidateValues: new[] { 0.425 }),
            new ParameterRecord("P22", "w_max table by exposure class", null, "mm", Ces149, "§7.3.1(5) Table 7.1N", SourceType.PendingVerification, PV, applicability: "Engineer w_max with provenance is a project input."),
            new ParameterRecord("P23", "s_max factor x h (slab main bars)", null, "-", Ces149, "§9.3.1.1(3)", SourceType.PendingVerification, PV, candidateValues: new[] { 3.0 }),
            new ParameterRecord("P24", "s_max cap (slab main bars)", null, "mm", Ces149, "§9.3.1.1(3)", SourceType.PendingVerification, PV, candidateValues: new[] { 400.0 }),
            new ParameterRecord("P25", "phi_min (footing main bars)", null, "mm", Ces149, "§9.8.2.1(1) Note", SourceType.PendingVerification, PV, candidateValues: new[] { 8.0 }),
            new ParameterRecord("P26", "k1 clear spacing (x phi)", null, "-", Ces149, "§8.2(2) Note", SourceType.PendingVerification, PV, candidateValues: new[] { 1.0 }),
            new ParameterRecord("P27", "k2 clear spacing (d_g + k2)", null, "mm", Ces149, "§8.2(2) Note", SourceType.PendingVerification, PV, candidateValues: new[] { 5.0 }),
            new ParameterRecord("P29", "c_min cast on prepared ground (incl. blinding)", null, "mm", Ces149, "§4.4.1.3(4) Note (k1)", SourceType.PendingVerification, PV, candidateValues: new[] { 40.0 }),
            new ParameterRecord("P30", "c_min cast directly against soil", null, "mm", Ces149, "§4.4.1.3(4) Note (k2)", SourceType.PendingVerification, PV, candidateValues: new[] { 75.0 }),
            new ParameterRecord("P31", "c (interface shear, declared roughness)", null, "-", Ces149, "§6.2.5(2)", SourceType.PendingVerification, PV, applicability: "Per roughness category."),
            new ParameterRecord("P32", "mu (interface shear, declared roughness)", null, "-", Ces149, "§6.2.5(2)", SourceType.PendingVerification, PV, applicability: "Per roughness category."),
            new ParameterRecord("P33", "e/b for footing anchorage lever arm (z_e)", null, "-", Ces149, "§9.8.2.2(3)", SourceType.PendingVerification, PV, candidateValues: new[] { 0.15 }),
            new ParameterRecord("P34", "z_i/d for footing anchorage", null, "-", Ces149, "§9.8.2.2(3)", SourceType.PendingVerification, PV, candidateValues: new[] { 0.9 }),
            new ParameterRecord("P35", "k1 crack (bond, high bond bars)", null, "-", Ces149, "§7.3.4(3)", SourceType.PendingVerification, PV, candidateValues: new[] { 0.8 }),
            new ParameterRecord("P36", "k2 crack (strain distribution, bending)", null, "-", Ces149, "§7.3.4(3)", SourceType.PendingVerification, PV, candidateValues: new[] { 0.5 }),
            new ParameterRecord("P37", "k_t short-term", null, "-", Ces149, "§7.3.4(2)", SourceType.PendingVerification, PV, candidateValues: new[] { 0.6 }),
            new ParameterRecord("P38", "k_t long-term", null, "-", Ces149, "§7.3.4(2)", SourceType.PendingVerification, PV, candidateValues: new[] { 0.4 }),
            new ParameterRecord("P39", "A_s,min coefficient (x f_ctm/f_yk)", null, "-", Ces149, "§9.2.1.1(1) Note", SourceType.PendingVerification, PV, candidateValues: new[] { 0.26 }),
            new ParameterRecord("P40", "A_s,min floor ratio", null, "-", Ces149, "§9.2.1.1(1) Note", SourceType.PendingVerification, PV, candidateValues: new[] { 0.0013 }),
            new ParameterRecord("P41", "nu coefficient (nu = P41·(1 − f_ck/P42))", null, "-", Ces149, "§6.2.2(6) Note (Eq. 6.6N)", SourceType.PendingVerification, PV, candidateValues: new[] { 0.6 },
                applicability: "Strength reduction factor ν for RC07 (v_Rd,max = P10·ν·f_cd, DR-01) and the RC09 limit 0.5·ν·f_cd (Batch 07 PM finding)."),
            new ParameterRecord("P42", "nu f_ck divisor", null, "MPa", Ces149, "§6.2.2(6) Note (Eq. 6.6N)", SourceType.PendingVerification, PV, candidateValues: new[] { 250.0 }),
            // R1-T3a (AUD-R1-018, PM conservative default, PO to confirm): bottom bars crossing the column zone (column face + d each side)
            new ParameterRecord("P43", "s_max factor x h (main bars, concentrated load)", null, "-", Ces149, "§9.3.1.1(3)", SourceType.PendingVerification, PV, candidateValues: new[] { 2.0 },
                applicability: "RC12-SPACING: F01 bottom bars crossing the column zone (column face + d on each side); AUD-R1-018."),
            new ParameterRecord("P44", "s_max cap (main bars, concentrated load)", null, "mm", Ces149, "§9.3.1.1(3)", SourceType.PendingVerification, PV, candidateValues: new[] { 250.0 },
                applicability: "RC12-SPACING: F01 bottom bars crossing the column zone (column face + d on each side); AUD-R1-018."),
            // R1-T3e (AUD-R1-005, PO decision 2026-12-29 19:35 (c)): KSD's own stabilising factors in EQU and UPL
            new ParameterRecord("P45", "gamma_G,stb (stabilising permanent actions, EQU/UPL)", null, "-", En1990, "Table A1.2(A)", SourceType.PendingVerification, PVEqu, candidateValues: new[] { 0.9 },
                applicability: "AC01 EQU overturning and UPL uplift: foundation, backfill and stem weight on the stabilising side; AUD-R1-005."),
            new ParameterRecord("P46", "gamma_Q,stb (stabilising variable actions, EQU/UPL)", null, "-", En1990, "Table A1.2(A)", SourceType.PendingVerification, PVEqu, candidateValues: new[] { 0.0 },
                applicability: "AC01 EQU overturning and UPL uplift: surcharge on the stabilising side; AUD-R1-005."),
        }, SeedTables());

        /// <summary>
        /// CR-T1 (0.2.0-draft): P18, P22, P31 and P32 as versioned tables keyed by strength class, exposure class and roughness category.
        /// Every row is PendingVerification with no value and no candidate value: nothing is activated without controlled CES evidence.
        /// </summary>
        public static IReadOnlyList<ParameterTable> SeedTables()
        {
            ParameterTableRow Pending(string key) => new ParameterTableRow(key, null, SourceType.PendingVerification, PVRow);
            const string v = "1-pending";
            return new[]
            {
                new ParameterTable("P18", "f_ctk,0.05 by strength class", "MPa", Ces149, "§3.1.2 Table 3.1", "strength class", v,
                    new[] { "C12/15", "C16/20", "C20/25", "C25/30", "C30/37", "C35/45", "C40/50", "C45/55", "C50/60" }.Select(Pending)),
                new ParameterTable("P22", "w_max by exposure class", "mm", Ces149, "§7.3.1(5) Table 7.1N", "exposure class", v,
                    new[] { "X0", "XC1", "XC2", "XC3", "XC4", "XD1", "XD2", "XD3", "XS1", "XS2", "XS3" }.Select(Pending)),
                new ParameterTable("P31", "c (interface shear) by roughness category", "-", Ces149, "§6.2.5(2)", "roughness category", v,
                    new[] { "very smooth", "smooth", "rough", "indented" }.Select(Pending)),
                new ParameterTable("P32", "mu (interface shear) by roughness category", "-", Ces149, "§6.2.5(2)", "roughness category", v,
                    new[] { "very smooth", "smooth", "rough", "indented" }.Select(Pending)),
            };
        }

        private const string PVRow = "Row pending controlled CES 149:2015 verification (C02-01). No value or candidate is recorded in the profile.";

        private const string PV = "Owner-approved method (B4–B10); value pending controlled CES 149:2015 verification (C02-01). Candidate values are informational only.";
    }
}
