using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Ksd.Domain.Checks
{
    /// <summary>
    /// Engineering-check status (FD-05 §9 verdicts; FD-01 SRS-13). Deliberately a different type from
    /// <see cref="TestStatus"/>: whether a check passes and whether a test ran are separate facts.
    /// </summary>
    public enum CheckStatus
    {
        /// <summary>Applicable verified check, adequate inputs, valid model, unrounded U ≤ 1.</summary>
        Pass,
        /// <summary>Limit exceeded: unrounded U &gt; 1.</summary>
        Fail,
        /// <summary>Mandatory capability unavailable or code profile unresolved.</summary>
        Blocked,
        /// <summary>Evidence incomplete, or screening-only result (screening PASS is not final PASS).</summary>
        NotVerified,
        /// <summary>Only with a documented applicability reason.</summary>
        NotApplicable,
    }

    /// <summary>Test-execution status (FD-04 VVS-01; MDP §11). Never used as an engineering verdict.</summary>
    public enum TestStatus
    {
        Pass,
        Fail,
        Blocked,
        NotRun,
        NotApplicable,
    }

    /// <summary>Whether a check result may be final or is screening only (FD-05 §9).</summary>
    public enum CheckBasis
    {
        Final,
        Screening,
    }

    /// <summary>
    /// Unrounded engineering utilization U = demand / resistance (FD-01 SRS-26/27; FD-04 C02-03).
    /// The comparison with the limit is exact (U ≤ 1.0 in binary64): no rounding, no tolerance,
    /// no numerical-comparison tolerance from the registry is ever applied to it.
    /// </summary>
    public readonly struct Utilization
    {
        public const double Limit = 1.0;

        public double Value { get; }

        private Utilization(double value) { Value = value; }

        /// <summary>
        /// Computes U from non-negative magnitudes in the SAME quantity and unit system (the caller
        /// converts with the typed units first). Returns null (no utilization) for a non-positive or
        /// non-finite resistance, a negative/non-finite demand, or a quotient that overflows to ±∞:
        /// such a check cannot pass and is reported NOT VERIFIED by <see cref="CheckResult.Evaluate"/>.
        /// </summary>
        public static Utilization? Of(double demand, double resistance)
        {
            if (double.IsNaN(demand) || double.IsInfinity(demand) || demand < 0) return null;
            if (double.IsNaN(resistance) || double.IsInfinity(resistance) || resistance <= 0) return null;
            double u = demand / resistance;
            // Finite inputs can still overflow (e.g. double.MaxValue / double.Epsilon = +∞).
            // A non-finite quotient is not a utilization: return null so the check is NOT VERIFIED,
            // never PASS and never a FAIL carrying an infinite U (PM review #5, item 2).
            if (double.IsNaN(u) || double.IsInfinity(u)) return null;
            return new Utilization(u);
        }

        /// <summary>For tests and imported values: a raw utilization value (must be finite and ≥ 0).</summary>
        public static Utilization FromRaw(double u)
        {
            if (double.IsNaN(u) || double.IsInfinity(u) || u < 0)
                throw new ArgumentOutOfRangeException(nameof(u), u, "Utilization must be finite and non-negative.");
            return new Utilization(u);
        }

        public bool WithinLimit => Value <= Limit;

        /// <summary>Full-precision text for reports ("R" round-trip format); never a rounded display value.</summary>
        public override string ToString() => Value.ToString("R", CultureInfo.InvariantCulture);
    }

    /// <summary>Result of one engineering check, with the reasons that determined its status.</summary>
    public sealed class CheckResult
    {
        private CheckResult(string checkId, CheckStatus status, Utilization? u, CheckBasis basis,
            string reason, IReadOnlyList<string> missing)
        {
            CheckId = checkId;
            Status = status;
            Utilization = u;
            Basis = basis;
            Reason = reason;
            MissingInputs = missing;
        }

        public string CheckId { get; }
        public CheckStatus Status { get; }
        public Utilization? Utilization { get; }
        public CheckBasis Basis { get; }
        public string Reason { get; }
        public IReadOnlyList<string> MissingInputs { get; }

        /// <summary>CR-T1: row key used for each table-valued code parameter (e.g. P31 → "rough"); the profile gate resolves those
        /// requirements from the selected row's status. Empty for checks without table-valued parameters.</summary>
        public IReadOnlyDictionary<string, string> ParameterKeys { get; private set; } = new Dictionary<string, string>();

        /// <summary>Copy of this result carrying the table-row keys it used.</summary>
        public CheckResult WithParameterKeys(IReadOnlyDictionary<string, string> keys) =>
            new CheckResult(CheckId, Status, Utilization, Basis, Reason, MissingInputs) { ParameterKeys = (keys ?? new Dictionary<string, string>()).ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal) };

        /// <summary>
        /// Evaluate a check. Precedence: BLOCKED (capability or profile unresolved) &gt; NOT VERIFIED
        /// (missing inputs, or no computable utilization) &gt; FAIL (U &gt; 1, regardless of basis:
        /// a screening failure is still a failure) &gt; NOT VERIFIED (screening U ≤ 1) &gt; PASS.
        /// </summary>
        public static CheckResult Evaluate(string checkId, double? demand, double? resistance,
            CheckBasis basis = CheckBasis.Final, IReadOnlyList<string>? missingInputs = null, string? blockedReason = null)
        {
            if (string.IsNullOrWhiteSpace(checkId)) throw new ArgumentException("Check ID required.", nameof(checkId));
            var missing = missingInputs ?? Array.Empty<string>();

            if (blockedReason != null)
                return new CheckResult(checkId, CheckStatus.Blocked, null, basis, blockedReason, missing);
            if (missing.Count > 0)
                return new CheckResult(checkId, CheckStatus.NotVerified, null, basis,
                    "Missing mandatory input(s): " + string.Join(", ", missing), missing);
            if (demand == null || resistance == null)
                return new CheckResult(checkId, CheckStatus.NotVerified, null, basis, "Demand or resistance not available.", missing);

            var u = Checks.Utilization.Of(demand.Value, resistance.Value);
            if (u == null)
                return new CheckResult(checkId, CheckStatus.NotVerified, null, basis,
                    $"Utilization not computable (demand={Fmt(demand.Value)}, resistance={Fmt(resistance.Value)}).", missing);

            if (!u.Value.WithinLimit)
                return new CheckResult(checkId, CheckStatus.Fail, u, basis, $"U = {u.Value} > 1.0.", missing);
            if (basis == CheckBasis.Screening)
                return new CheckResult(checkId, CheckStatus.NotVerified, u, basis,
                    $"Screening only: U = {u.Value} ≤ 1.0 is not a final PASS.", missing);
            return new CheckResult(checkId, CheckStatus.Pass, u, basis, $"U = {u.Value} ≤ 1.0.", missing);
        }

        /// <summary>
        /// Screening evaluation where the utilization IS computable but finality depends on open prerequisites (unverified
        /// parameters, owner decisions, non-computational inputs). U &gt; 1 is FAIL; otherwise NOT VERIFIED with the utilization
        /// retained and the open items listed in <see cref="MissingInputs"/>. Never PASS. A non-computable U is NOT VERIFIED.
        /// </summary>
        public static CheckResult ScreeningWithOpenItems(string checkId, double demand, double resistance, IReadOnlyList<string> openItems)
        {
            if (string.IsNullOrWhiteSpace(checkId)) throw new ArgumentException("Check ID required.", nameof(checkId));
            var open = openItems ?? Array.Empty<string>();
            var u = Checks.Utilization.Of(demand, resistance);
            if (u == null)
                return new CheckResult(checkId, CheckStatus.NotVerified, null, CheckBasis.Screening,
                    $"Utilization not computable (demand={Fmt(demand)}, resistance={Fmt(resistance)}).", open);
            if (!u.Value.WithinLimit)
                return new CheckResult(checkId, CheckStatus.Fail, u, CheckBasis.Screening, $"U = {u.Value} > 1.0.", open);
            return new CheckResult(checkId, CheckStatus.NotVerified, u, CheckBasis.Screening,
                $"Screening only: U = {u.Value} ≤ 1.0 is not a final PASS" + (open.Count > 0 ? "; open: " + string.Join(", ", open) + "." : "."), open);
        }

        public static CheckResult NotApplicable(string checkId, string documentedReason)
        {
            if (string.IsNullOrWhiteSpace(documentedReason))
                throw new ArgumentException("NOT APPLICABLE requires a documented reason.", nameof(documentedReason));
            return new CheckResult(checkId, CheckStatus.NotApplicable, null, CheckBasis.Final, documentedReason, Array.Empty<string>());
        }

        private static string Fmt(double v) => v.ToString("R", CultureInfo.InvariantCulture);
    }

    public static class StatusText
    {
        public static string Of(CheckStatus s) => s switch
        {
            CheckStatus.Pass => "PASS",
            CheckStatus.Fail => "FAIL",
            CheckStatus.Blocked => "BLOCKED",
            CheckStatus.NotVerified => "NOT VERIFIED",
            CheckStatus.NotApplicable => "NOT APPLICABLE",
            _ => throw new ArgumentOutOfRangeException(nameof(s)),
        };

        public static string Of(TestStatus s) => s switch
        {
            TestStatus.Pass => "PASS",
            TestStatus.Fail => "FAIL",
            TestStatus.Blocked => "BLOCKED",
            TestStatus.NotRun => "NOT RUN",
            TestStatus.NotApplicable => "NOT APPLICABLE",
            _ => throw new ArgumentOutOfRangeException(nameof(s)),
        };
    }
}
