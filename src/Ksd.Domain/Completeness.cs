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
        public const string Version = "CCS-0.1 PROPOSED (SRS-26 check families; not approved)";

        private static readonly string[] Common =
        {
            "GT01-BEARING-SLS", "GT01-BEARING-ULS", "GT01-BEARING-SEISMIC", "GT02-SLIDING", "GT03-SETTLEMENT",
            "AC01-EQU-OVERTURNING", "AC01-UPL-UPLIFT",
            "RC02-COVER", "RC03-FLEXURE", "RC04-ONE-WAY-SHEAR", "RC06-PUNCHING-FOOTING", "RC07-PUNCHING-FACE",
            "RC09-INTERFACE-SHEAR", "RC10-LOCAL-BEARING", "RC11-CRACK-WIDTH", "RC12-ANCHORAGE", "RC12-SPACING", "RC13-REINF-LIMITS",
        };

        public static readonly CandidateCheckSet F01 = new CandidateCheckSet("F01-CANDIDATE", FoundationType.F01, Common,
            "SRS-26 families for an isolated column footing (proposal for owner approval)", approved: false);

        /// <summary>F02 keeps punching as a candidate pending the owner's applicability decision for wall footings.</summary>
        public static readonly CandidateCheckSet F02 = new CandidateCheckSet("F02-CANDIDATE", FoundationType.F02, Common,
            "SRS-26 families for an isolated wall footing (proposal; punching applicability to walls pending)", approved: false);

        public static CandidateCheckSet For(FoundationType t) => t == FoundationType.F01 ? F01 : F02;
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
