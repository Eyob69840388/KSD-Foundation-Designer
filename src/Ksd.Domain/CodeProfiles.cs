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
                if (SourceType == SourceType.PendingDecision || !Value.HasValue) return ParameterResolution.Unresolved;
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

    /// <summary>
    /// Immutable, identifiable code profile (FD-05 §9): frozen per design revision; its SHA-256 hash is
    /// stored with every calculation result. Changes (e.g. an engineer confirmation) create a NEW
    /// profile with a new version and hash; the original is unchanged.
    /// </summary>
    public sealed class CodeProfile
    {
        private readonly Dictionary<string, ParameterRecord> _byId;

        public CodeProfile(string profileId, string version, string jurisdiction, IEnumerable<ParameterRecord> parameters)
        {
            if (string.IsNullOrWhiteSpace(profileId)) throw new ArgumentException("Profile ID required.", nameof(profileId));
            if (string.IsNullOrWhiteSpace(version)) throw new ArgumentException("Version required.", nameof(version));
            ProfileId = profileId; Version = version; Jurisdiction = jurisdiction;
            var list = parameters?.ToList() ?? throw new ArgumentNullException(nameof(parameters));
            var dup = list.GroupBy(p => p.Id).FirstOrDefault(g => g.Count() > 1);
            if (dup != null) throw new ArgumentException($"Duplicate parameter ID '{dup.Key}'.");
            Parameters = list.OrderBy(p => p.Id, StringComparer.Ordinal).ToArray();
            _byId = Parameters.ToDictionary(p => p.Id, StringComparer.Ordinal);
            Canonical = string.Join("\n", new[] { $"profile={ProfileId}", $"version={Version}", $"jurisdiction={Jurisdiction}" }
                .Concat(Parameters.Select(p => p.Canonical())));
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
                Parameters.Select(x => x.Id == parameterId ? x.WithConfirmation(confirmation) : x));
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
        internal CheckDefinition(string checkId, string clauseRef, IReadOnlyList<string> requiredParameterIds, string mappingSource = "test")
        {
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
        public static CheckDefinitionRegistry Controlled { get; } = new CheckDefinitionRegistry("CDR-0.2 (FD-05 Rev 0.4; ADV-01 Rev 0.2)", new[]
        {
            // FD-05 §5 RC02 (durability/cover, pending): minimum cover depends on PD-3 (P13); nominal cover P17 needs confirmation.
            new CheckDefinition("RC02-COVER", "CES 149 §4.4.1 (FD-05 RC02)", new[] { "P13", "P17" }, Adv01),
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
            new CheckDefinition("AC01-EQU-OVERTURNING", "CES 141 §6.4.2 (FD-05 AC01; ALG-C14)", Array.Empty<string>(), Adv01),
            new CheckDefinition("AC01-UPL-UPLIFT", "CES 141 §6.4.2; CES 158 §2.4.7.4 (FD-05 AC01; ALG-C14)", Array.Empty<string>(), Adv01),
            // FD-05 §5 RC04; §3 P07/P08 are the one-way shear constants; C_Rd,c = 0.18/γc requires P03.
            new CheckDefinition("RC04-ONE-WAY-SHEAR", "CES 149 §6.2.2 (FD-05 RC04)", new[] { "P03", "P07", "P08" }, Fd05),
            // FD-05 §5 RC06; §3 P09 punching C_Rd,c / k1 kept separate from one-way values; /γc requires P03.
            new CheckDefinition("RC06-PUNCHING-FOOTING", "CES 149 §6.4.4 Eq. 6.47–6.51 (FD-05 RC06)", new[] { "P03", "P09a", "P09b" }, Fd05),
            // FD-05 §5 RC07 / §4: v_Rd,max = coef·ν·f_cd with f_cd = α_cc f_ck / γc (P01, P03) and coef = P10 (PD-1 pending).
            new CheckDefinition("RC07-PUNCHING-FACE", "CES 149 §6.4.5(3) Eq. 6.53 (FD-05 RC07)", new[] { "P01", "P03", "P10" }, Fd05),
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
            var missing = ids.Where(i => !profile.Contains(i)).ToArray();
            var unresolved = ids.Where(profile.Contains).Where(i => profile.Get(i).Resolution == ParameterResolution.Unresolved)
                .Concat(missing).ToArray();
            var provisional = ids.Where(profile.Contains).Where(i => profile.Get(i).Resolution == ParameterResolution.Provisional).ToArray();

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
        private const string Obs = "Observed in uncontrolled CES copy supplied by PO (SHA-256 recorded in issue #3); controlled verification C02-01 BLOCKED.";

        public static CodeProfile Seed(string version = "0.1.0-draft") => new CodeProfile(ProfileId, version, "Ethiopia (first-generation Ethiopian Eurocode framework)", new[]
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
                SourceType.PendingDecision, "FD-05 working 0.4 (provisional screen) vs CES 149 recommended 0.5 (ADV-06); PO decision pending.",
                pendingDecisionId: "PD-1", candidateValues: new[] { 0.4, 0.5 }),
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
        });
    }
}
