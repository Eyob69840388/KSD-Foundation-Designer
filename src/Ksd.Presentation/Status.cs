using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Ksd.Engineering.Optimization;
using Ksd.Engineering.Pipeline;

namespace Ksd.Presentation
{
    /// <summary>Every status the UI can show (Batch 09 §4). There is deliberately no "Approved" design status.</summary>
    public enum DisplayStatus
    {
        NotDesigned,
        Stale,
        VerifiedFeasible,
        PreliminaryScreening,
        Pass,
        Failed,
        Blocked,
        NotVerified,
        NotApplicable,
        SearchIncomplete,
        NoFeasibleSolution,
        InvalidInput,
    }

    public enum Severity { Neutral, Ok, Caution, Warning, Failure }

    /// <summary>A status as shown to the engineer: short label, severity (colour token), explanation and the underlying-failure flag.</summary>
    public sealed class StatusBadge
    {
        public StatusBadge(DisplayStatus status, string label, Severity severity, string explanation, bool underlyingFailure = false)
        { Status = status; Label = label; Severity = severity; Explanation = explanation; UnderlyingFailure = underlyingFailure; }
        public DisplayStatus Status { get; }
        public string Label { get; }
        public Severity Severity { get; }
        public string Explanation { get; }
        /// <summary>A calculated FAIL exists underneath a formal BLOCKED / NOT VERIFIED status: it must be shown prominently.</summary>
        public bool UnderlyingFailure { get; }
        /// <summary>Never true in R1 for a design: only a VERIFIED FEASIBLE design may be presented as compliant, and it is still not an approval.</summary>
        public bool PresentableAsCompliant => Status == DisplayStatus.VerifiedFeasible;
        public override string ToString() => Label;
    }

    public enum ExplanationCategory { None, CodeVerification, MissingInput, UnsupportedR1, CalculatedFailure, Screening, Import }

    /// <summary>Actionable explanation of a check status: what it means, and what the engineer can do (and where).</summary>
    public sealed class Explanation
    {
        public Explanation(ExplanationCategory category, string text, string action, WorkflowPage? target)
        { Category = category; Text = text; Action = action; Target = target; }
        public ExplanationCategory Category { get; }
        public string Text { get; }
        public string Action { get; }
        public WorkflowPage? Target { get; }
    }

    public static class StatusPresenter
    {
        public const string PreliminaryLabel = "PRELIMINARY - not verified, not for construction";

        public static StatusBadge ForCheck(CheckStatus formal, CheckStatus computed, bool underlyingFailure)
        {
            bool under = underlyingFailure || (computed == CheckStatus.Fail && formal != CheckStatus.Fail);
            switch (formal)
            {
                case CheckStatus.Pass: return new StatusBadge(DisplayStatus.Pass, "PASS", Severity.Ok, "Check passes on the final basis.");
                case CheckStatus.Fail: return new StatusBadge(DisplayStatus.Failed, "FAIL", Severity.Failure, "Calculated demand exceeds resistance (unrounded U > 1).");
                case CheckStatus.Blocked:
                    return under
                        ? new StatusBadge(DisplayStatus.Blocked, "BLOCKED - CALCULATED FAIL", Severity.Failure, "Formally BLOCKED, and the calculation underneath FAILS: the design is inadequate regardless of the open items.", true)
                        : new StatusBadge(DisplayStatus.Blocked, "BLOCKED", Severity.Warning, "The check cannot be completed (unresolved code parameter, missing input or unsupported condition).");
                case CheckStatus.NotVerified:
                    return under
                        ? new StatusBadge(DisplayStatus.NotVerified, "NOT VERIFIED - CALCULATED FAIL", Severity.Failure, "Formally NOT VERIFIED, and the calculation underneath FAILS.", true)
                        : new StatusBadge(DisplayStatus.NotVerified, "NOT VERIFIED", Severity.Caution, "Screening result only: provisional parameters, screening basis or open inputs.");
                case CheckStatus.NotApplicable: return new StatusBadge(DisplayStatus.NotApplicable, "N/A", Severity.Neutral, "Not applicable (documented justification).");
                default: throw new ArgumentOutOfRangeException(nameof(formal));
            }
        }

        public static StatusBadge ForCheck(CheckSummaryRow row) => ForCheck(row.Status, row.ComputedStatus, row.UnderlyingFailure);

        public static StatusBadge ForCandidate(CandidateClass c, bool underlyingFailure = false) => c switch
        {
            CandidateClass.VerifiedFeasible => new StatusBadge(DisplayStatus.VerifiedFeasible, "VERIFIED FEASIBLE", Severity.Ok, "Every mandatory check passes on the final basis with verified parameters and a complete import. Revision approval is a separate engineer action."),
            CandidateClass.PreliminaryScreening => new StatusBadge(DisplayStatus.PreliminaryScreening, PreliminaryLabel, Severity.Caution, "No calculated failure, but checks remain NOT VERIFIED (unverified code parameters, screening basis or open inputs)."),
            CandidateClass.Failed => new StatusBadge(DisplayStatus.Failed, "FAILED", Severity.Failure, "At least one check fails by calculation."),
            CandidateClass.Blocked => underlyingFailure
                ? new StatusBadge(DisplayStatus.Blocked, "BLOCKED - CALCULATED FAIL", Severity.Failure, "Blocked, and at least one calculation underneath fails.", true)
                : new StatusBadge(DisplayStatus.Blocked, "BLOCKED", Severity.Warning, "At least one check cannot be completed."),
            _ => throw new ArgumentOutOfRangeException(nameof(c)),
        };

        public static StatusBadge ForOutcome(SizingOutcome o, bool optimalityEstablished) => o switch
        {
            SizingOutcome.VerifiedOptimum => new StatusBadge(DisplayStatus.VerifiedFeasible, optimalityEstablished ? "VERIFIED FEASIBLE (optimum)" : "VERIFIED FEASIBLE (optimality not established)", Severity.Ok, "Verified feasible candidate."),
            SizingOutcome.PreliminaryOptimum => new StatusBadge(DisplayStatus.PreliminaryScreening, PreliminaryLabel + (optimalityEstablished ? "" : " (optimality not established)"), Severity.Caution, "Preliminary screening optimum: not a verified optimum."),
            SizingOutcome.NoFeasibleSolution => new StatusBadge(DisplayStatus.NoFeasibleSolution, "NO FEASIBLE SOLUTION IN DOMAIN", Severity.Failure, "Every candidate in the search domain fails. Widen the bounds or change the locks."),
            SizingOutcome.Blocked => new StatusBadge(DisplayStatus.Blocked, "BLOCKED", Severity.Warning, "No candidate could be established: blocked checks (see the explanations)."),
            SizingOutcome.SearchIncomplete => new StatusBadge(DisplayStatus.SearchIncomplete, "SEARCH INCOMPLETE", Severity.Warning, "The evaluation budget ran out before a feasible candidate was found. Increase the budget or narrow the domain."),
            SizingOutcome.InvalidPreferences => new StatusBadge(DisplayStatus.InvalidInput, "INVALID SETTINGS", Severity.Warning, "The design settings are invalid (see the messages)."),
            _ => throw new ArgumentOutOfRangeException(nameof(o)),
        };

        public static StatusBadge ForGroup(GroupStatus s) => s switch
        {
            GroupStatus.Accepted => new StatusBadge(DisplayStatus.PreliminaryScreening, "GROUP ACCEPTED (preliminary)", Severity.Caution, "Common candidate found for every member within the material-increase preference; member designs remain preliminary until verified."),
            GroupStatus.Single => new StatusBadge(DisplayStatus.PreliminaryScreening, "SINGLE", Severity.Neutral, "One member."),
            GroupStatus.RejectedMaterialIncrease => new StatusBadge(DisplayStatus.Failed, "REJECTED - MATERIAL INCREASE", Severity.Warning, "The common candidate exceeds the material-increase preference."),
            GroupStatus.RejectedEngineeringFailure => new StatusBadge(DisplayStatus.Failed, "REJECTED - ENGINEERING FAILURE", Severity.Failure, "No common candidate satisfies every member."),
            GroupStatus.RejectedBlocked => new StatusBadge(DisplayStatus.Blocked, "REJECTED - BLOCKED", Severity.Warning, "Blocked checks prevent a common candidate."),
            GroupStatus.RejectedConflict => new StatusBadge(DisplayStatus.InvalidInput, "REJECTED - CONFLICT", Severity.Warning, "Incompatible members (type, material, cover, layers or locks)."),
            GroupStatus.SearchIncomplete => new StatusBadge(DisplayStatus.SearchIncomplete, "SEARCH INCOMPLETE", Severity.Warning, "Budget reached before a common candidate was found."),
            _ => throw new ArgumentOutOfRangeException(nameof(s)),
        };

        public static readonly StatusBadge NotDesigned = new StatusBadge(DisplayStatus.NotDesigned, "NOT DESIGNED", Severity.Neutral, "Run automatic sizing or enter a manual design.");
        public static readonly StatusBadge Stale = new StatusBadge(DisplayStatus.Stale, "STALE - inputs changed", Severity.Warning, "Inputs changed after this result was computed. Re-run the design; the old result is kept for reference only.");

        /// <summary>Actionable explanation of one check row (reason text from the engine; no recalculation).</summary>
        public static Explanation Explain(CheckSummaryRow row) => Explain(row.Status, row.ComputedStatus, row.Reason);

        public static Explanation Explain(CheckStatus formal, CheckStatus computed, string reason)
        {
            reason = reason ?? "";
            if (formal == CheckStatus.Pass) return new Explanation(ExplanationCategory.None, reason, "", null);
            if (reason.IndexOf("Code profile unresolved", StringComparison.OrdinalIgnoreCase) >= 0 || reason.IndexOf("Code-profile parameter", StringComparison.OrdinalIgnoreCase) >= 0
                || reason.IndexOf("pending", StringComparison.OrdinalIgnoreCase) >= 0 && reason.IndexOf("P", StringComparison.Ordinal) >= 0 && formal == CheckStatus.Blocked && reason.IndexOf("Missing", StringComparison.Ordinal) < 0)
                return new Explanation(ExplanationCategory.CodeVerification, reason,
                    "Code parameter pending controlled verification (CES documents). It cannot be entered by the user; the check stays BLOCKED until the profile is verified. See Project setup > Code verification status.", WorkflowPage.ProjectSetup);
            if (reason.IndexOf("Provisional/unconfirmed", StringComparison.OrdinalIgnoreCase) >= 0)
                return new Explanation(ExplanationCategory.CodeVerification, reason,
                    "Provisional (uncontrolled-source) parameters: the result is screening only until controlled verification.", WorkflowPage.ProjectSetup);
            if (reason.IndexOf("Missing mandatory input", StringComparison.OrdinalIgnoreCase) >= 0 || reason.IndexOf("declare", StringComparison.OrdinalIgnoreCase) >= 0
                || reason.IndexOf("provenance", StringComparison.OrdinalIgnoreCase) >= 0 && formal != CheckStatus.Fail)
                return new Explanation(ExplanationCategory.MissingInput, reason,
                    "Enter the missing engineer input (with provenance where requested) in Project setup or Design settings > Advanced, then re-run.", WorkflowPage.DesignSettings);
            if (reason.IndexOf("import", StringComparison.OrdinalIgnoreCase) >= 0)
                return new Explanation(ExplanationCategory.Import, reason, "Complete the ETABS import (blocked or unmapped combinations) before a final result is possible.", WorkflowPage.Import);
            if (reason.IndexOf("Eccentric", StringComparison.OrdinalIgnoreCase) >= 0 || reason.IndexOf("free edge", StringComparison.OrdinalIgnoreCase) >= 0
                || reason.IndexOf("not supported in R1", StringComparison.OrdinalIgnoreCase) >= 0 || reason.IndexOf("off the centroid", StringComparison.OrdinalIgnoreCase) >= 0
                || reason.IndexOf("R1 domain", StringComparison.OrdinalIgnoreCase) >= 0 || reason.IndexOf("unsupported", StringComparison.OrdinalIgnoreCase) >= 0
                || reason.IndexOf("outside the actual foundation", StringComparison.OrdinalIgnoreCase) >= 0)
                return new Explanation(ExplanationCategory.UnsupportedR1, reason,
                    "Condition outside the R1 calculation scope. KSD will not certify it: change the geometry (e.g. larger plan so perimeters stay inside, concentric support) or verify this check independently outside KSD.", WorkflowPage.DesignSettings);
            if (formal == CheckStatus.Fail || computed == CheckStatus.Fail)
                return new Explanation(ExplanationCategory.CalculatedFailure, reason, "Increase the governing dimension or reinforcement and re-evaluate, or run automatic sizing.", WorkflowPage.Sizing);
            if (formal == CheckStatus.NotVerified)
                return new Explanation(ExplanationCategory.Screening, reason, "Screening basis only: not a final PASS.", null);
            return new Explanation(ExplanationCategory.None, reason, "", null);
        }

        /// <summary>Overall design badge for a footing summary (formal verdict with underlying failure surfaced).</summary>
        public static StatusBadge ForSummary(FootingDesignSummary s) => ForVerdict(s.Verdict, s.FinalPass, s.AnyUnderlyingFailure);

        /// <summary>Overall badge from a verdict (used for live summaries and for stored revision records alike).</summary>
        public static StatusBadge ForVerdict(CheckStatus verdict, bool finalPass, bool anyUnderlyingFailure)
        {
            if (finalPass) return ForCandidate(CandidateClass.VerifiedFeasible);
            if (verdict == CheckStatus.Fail) return ForCandidate(CandidateClass.Failed);
            if (verdict == CheckStatus.Blocked) return ForCandidate(CandidateClass.Blocked, anyUnderlyingFailure);
            if (anyUnderlyingFailure) return new StatusBadge(DisplayStatus.Failed, "NOT VERIFIED - CALCULATED FAIL", Severity.Failure, "A calculation underneath fails.", true);
            return ForCandidate(CandidateClass.PreliminaryScreening);
        }

        /// <summary>Parses a stored status text ("PASS", "NOT VERIFIED", ...).</summary>
        public static CheckStatus ParseStored(string? text) => (text ?? "").Replace(" ", "").ToUpperInvariant() switch
        {
            "PASS" => CheckStatus.Pass, "FAIL" => CheckStatus.Fail, "BLOCKED" => CheckStatus.Blocked, "NOTAPPLICABLE" => CheckStatus.NotApplicable,
            _ => CheckStatus.NotVerified,
        };

        /// <summary>CR-T1: status of one row of a table-valued parameter.</summary>
        public static string RowStatus(ParameterTableRow r) => r.Resolution switch
        {
            ParameterResolution.Unresolved => "PENDING VERIFICATION (null): checks using this row BLOCKED",
            ParameterResolution.Provisional => "PROVISIONAL: checks using this row NOT VERIFIED",
            _ => r.SourceType == SourceType.ControlledVerified ? "VERIFIED (controlled)" : "PROJECT INPUT (" + r.SourceType + ")",
        };

        /// <summary>Code-verification status of one profile parameter, as shown on the Project setup page.</summary>
        public static string ParameterStatus(ParameterRecord p) => p.Resolution switch
        {
            ParameterResolution.Unresolved => p.SourceType == SourceType.PendingDecision ? "PENDING DECISION (null): dependent checks BLOCKED" : "PENDING VERIFICATION (null): dependent checks BLOCKED",
            ParameterResolution.Provisional => "PROVISIONAL: dependent checks NOT VERIFIED",
            _ => p.SourceType == SourceType.ControlledVerified ? "VERIFIED (controlled)" : "PROJECT INPUT (" + p.SourceType + "): approved project value, not a code-compliance claim",
        };
    }
}
