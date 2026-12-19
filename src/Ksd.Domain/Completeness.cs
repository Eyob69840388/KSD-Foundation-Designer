using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Checks;

namespace Ksd.Domain.CodeProfiles
{
    /// <summary>R1 foundation systems (SRS-15): F01 isolated column, F02 isolated rectangular wall.</summary>
    public enum FoundationType { F01, F02 }

    /// <summary>
    /// A candidate mandatory check list for one foundation type. Candidates are PROPOSED from SRS-26 for owner approval;
    /// <see cref="Approved"/> cannot be set from outside this assembly, so no candidate can make a design complete (Amendment A1:
    /// no unapproved mandatory set is activated).
    /// </summary>
    public sealed class CandidateCheckSet
    {
        internal CandidateCheckSet(string id, FoundationType type, IEnumerable<string> checkIds, string basis, bool approved)
        {
            Id = id; Type = type; CheckIds = checkIds.ToArray(); Basis = basis; Approved = approved;
        }

        public string Id { get; }
        public FoundationType Type { get; }
        public IReadOnlyList<string> CheckIds { get; }
        public string Basis { get; }
        public bool Approved { get; }
    }

    public static class CandidateCheckSets
    {
        public const string Version = "CCS-0.1 (SRS-26 check families; owner-approved candidate basis B11; not activated pending controlled verification)";

        private static readonly string[] Common =
        {
            "GT01-BEARING-SLS", "GT01-BEARING-ULS", "GT01-BEARING-SEISMIC", "GT02-SLIDING", "GT03-SETTLEMENT",
            "AC01-EQU-OVERTURNING", "AC01-UPL-UPLIFT",
            "RC02-COVER", "RC03-FLEXURE", "RC04-ONE-WAY-SHEAR", "RC06-PUNCHING-FOOTING", "RC07-PUNCHING-FACE",
            "RC09-INTERFACE-SHEAR", "RC10-LOCAL-BEARING", "RC11-CRACK-WIDTH", "RC12-ANCHORAGE", "RC12-SPACING", "RC13-REINF-LIMITS",
        };

        public static readonly CandidateCheckSet F01 = new CandidateCheckSet("F01-CANDIDATE", FoundationType.F01, Common,
            "SRS-26 families for an isolated column footing (proposal for owner approval)", approved: false);

        /// <summary>F02 keeps punching: applicability is decided per geometry by <see cref="CheckApplicability"/> (B11; no blanket exemption).</summary>
        public static readonly CandidateCheckSet F02 = new CandidateCheckSet("F02-CANDIDATE", FoundationType.F02, Common,
            "SRS-26 families for an isolated wall footing (proposal; punching applicability to walls pending)", approved: false);

        public static CandidateCheckSet For(FoundationType t) => t == FoundationType.F01 ? F01 : F02;
    }

    /// <summary>
    /// Per-check applicability rule (B11): which foundation types and design situations a check applies to, and the only conditions
    /// under which NOT APPLICABLE may be returned (always with a documented reason). Bound to <see cref="CheckApplicability.Version"/>.
    /// </summary>
    public sealed class CheckApplicabilityRule
    {
        public CheckApplicabilityRule(string checkId, string f01, string f02, string situations, string notApplicableWhen)
        {
            CheckId = checkId; F01 = f01; F02 = f02; Situations = situations; NotApplicableWhen = notApplicableWhen;
        }

        public string CheckId { get; }
        public string F01 { get; }
        public string F02 { get; }
        public string Situations { get; }
        public string NotApplicableWhen { get; }
    }

    public static class CheckApplicability
    {
        public const string Version = "CAR-0.1 (B11 applicability rules for CCS-0.1; owner-approved basis, controlled verification pending)";
        private const string Never = "never (BLOCKED or NOT VERIFIED when inputs or geometry are unsupported)";

        public static readonly IReadOnlyList<CheckApplicabilityRule> Rules = new[]
        {
            new CheckApplicabilityRule("GT01-BEARING-SLS", "applies", "applies", "SLS", Never),
            new CheckApplicabilityRule("GT01-BEARING-ULS", "applies", "applies", "ULS", Never),
            new CheckApplicabilityRule("GT01-BEARING-SEISMIC", "applies", "applies", "Seismic", "no seismic design situation in the project (engineer declaration); otherwise a missing seismic combination is NOT VERIFIED"),
            new CheckApplicabilityRule("GT02-SLIDING", "applies", "applies", "ULS, Seismic", Never),
            new CheckApplicabilityRule("GT03-SETTLEMENT", "applies (R1: engineer-declared settlement)", "applies (R1: engineer-declared settlement)", "SLS", Never),
            new CheckApplicabilityRule("AC01-EQU-OVERTURNING", "applies", "applies", "EQU", Never),
            new CheckApplicabilityRule("AC01-UPL-UPLIFT", "applies", "applies", "EQU", Never),
            new CheckApplicabilityRule("RC02-COVER", "applies", "applies", "layout", Never),
            new CheckApplicabilityRule("RC03-FLEXURE", "applies (4 faces)", "applies (4 faces)", "ULS, Seismic", "a face at or outside the footing edge (no cantilever)"),
            new CheckApplicabilityRule("RC04-ONE-WAY-SHEAR", "applies", "applies (transverse shear governs wall footings)", "ULS, Seismic", "critical section outside the footing"),
            new CheckApplicabilityRule("RC06-PUNCHING-FOOTING", "applies (concentric and eccentric, full contact; partial contact BLOCKED)", "by geometry: wall end margin ≥ 2d evaluates; 0 < margin < 2d BLOCKED (wall-end punching unsupported)", "ULS, Seismic",
                "F02 wall running the full footing length (no closed control perimeter; transverse one-way shear RC04 governs)"),
            new CheckApplicabilityRule("RC07-PUNCHING-FACE", "applies", "as RC06", "ULS, Seismic", "as RC06"),
            new CheckApplicabilityRule("RC09-INTERFACE-SHEAR", "applies (R1 restricted domain)", "applies (R1 restricted domain)", "ULS, Seismic", Never),
            new CheckApplicabilityRule("RC10-LOCAL-BEARING", "applies", "applies", "ULS, Seismic", "no compression at the support in that combination (N ≤ 0)"),
            new CheckApplicabilityRule("RC11-CRACK-WIDTH", "applies", "applies", "SLS (quasi-permanent)", "engineer not-required rule with documented justification (B8)"),
            new CheckApplicabilityRule("RC12-ANCHORAGE", "applies", "applies", "ULS, Seismic, layout",
                "top bars not required in tension; no laps declared; F02 bars along a wall reaching the edge (distribution bars)"),
            new CheckApplicabilityRule("RC12-SPACING", "applies", "applies", "layout", Never),
            new CheckApplicabilityRule("RC13-REINF-LIMITS", "applies", "applies", "layout", "top layer not required tension reinforcement (A_s,min only)"),
        };

        public static CheckApplicabilityRule? For(string checkId) => Rules.FirstOrDefault(r => r.CheckId == checkId);
    }

    /// <summary>Completeness of one design revision for its bound foundation type.</summary>
    public sealed class CompletenessReport
    {
        public string RevisionId { get; set; } = "";
        public FoundationType FoundationType { get; set; }
        public string FootingRef { get; set; } = "";
        public string CandidateSetId { get; set; } = "";
        public bool CandidateSetApproved { get; set; }
        public IReadOnlyList<string> Present { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> Missing { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> NotInCandidateSet { get; set; } = Array.Empty<string>();
        public IReadOnlyDictionary<string, CheckStatus> Statuses { get; set; } = new Dictionary<string, CheckStatus>();
        public CheckStatus Verdict { get; set; } = CheckStatus.NotVerified;
        public IReadOnlyList<string> Reasons { get; set; } = Array.Empty<string>();
    }

    public static class CheckCompleteness
    {
        /// <summary>
        /// FAIL if any gated result fails; BLOCKED if any is blocked; otherwise NOT VERIFIED unless the set is approved,
        /// complete and every result passes. Candidate sets are unapproved, so PASS is unreachable in R1 until the owner approves.
        /// </summary>
        public static CompletenessReport Evaluate(string revisionId, FoundationType type, string footingRef,
            IEnumerable<KeyValuePair<string, CheckStatus>> gatedResults, CandidateCheckSet set)
        {
            if (set == null) throw new ArgumentNullException(nameof(set));
            if (set.Type != type) throw new ArgumentException($"Candidate set {set.Id} is for {set.Type}, not {type}.", nameof(set));
            var st = new Dictionary<string, CheckStatus>(StringComparer.Ordinal);
            foreach (var kv in gatedResults) st[kv.Key] = kv.Value;
            var missing = set.CheckIds.Where(c => !st.ContainsKey(c)).ToArray();
            var extra = st.Keys.Where(k => !set.CheckIds.Contains(k)).OrderBy(k => k, StringComparer.Ordinal).ToArray();
            var reasons = new List<string>();
            if (!set.Approved) reasons.Add($"Candidate set {set.Id} is not approved ({CandidateCheckSets.Version}).");
            if (missing.Length > 0) reasons.Add("Missing candidate checks: " + string.Join(", ", missing) + ".");
            var fails = st.Where(k => k.Value == CheckStatus.Fail).Select(k => k.Key).ToArray();
            var blocked = st.Where(k => k.Value == CheckStatus.Blocked).Select(k => k.Key).ToArray();
            var nv = st.Where(k => k.Value == CheckStatus.NotVerified).Select(k => k.Key).ToArray();
            if (fails.Length > 0) reasons.Add("FAIL: " + string.Join(", ", fails) + ".");
            if (blocked.Length > 0) reasons.Add("BLOCKED: " + string.Join(", ", blocked) + ".");
            if (nv.Length > 0) reasons.Add("NOT VERIFIED: " + string.Join(", ", nv) + ".");
            CheckStatus verdict;
            if (fails.Length > 0) verdict = CheckStatus.Fail;
            else if (blocked.Length > 0) verdict = CheckStatus.Blocked;
            else if (!set.Approved || missing.Length > 0 || nv.Length > 0 || st.Count == 0) verdict = CheckStatus.NotVerified;
            else verdict = st.Values.All(v => v == CheckStatus.Pass || v == CheckStatus.NotApplicable) ? CheckStatus.Pass : CheckStatus.NotVerified;
            return new CompletenessReport
            {
                RevisionId = revisionId, FoundationType = type, FootingRef = footingRef ?? "", CandidateSetId = set.Id, CandidateSetApproved = set.Approved,
                Present = set.CheckIds.Where(st.ContainsKey).ToArray(), Missing = missing, NotInCandidateSet = extra, Statuses = st,
                Verdict = verdict, Reasons = reasons,
            };
        }
    }
}
