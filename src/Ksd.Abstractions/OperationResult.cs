using System;

namespace Ksd.Abstractions
{
    /// <summary>
    /// Typed success/failure returned by every port operation (FD-02 §4, ARC-11).
    /// API return codes are never swallowed: a failure always carries a diagnostic,
    /// the affected scope, whether it is retryable and an evidence reference.
    /// </summary>
    public sealed class OperationResult<T>
    {
        private OperationResult(bool ok, T? value, string? diagnostic, string? scope, bool retryable, string? evidence, int? apiReturnCode)
        {
            IsSuccess = ok;
            Value = value;
            Diagnostic = diagnostic;
            AffectedScope = scope;
            Retryable = retryable;
            EvidenceReference = evidence;
            ApiReturnCode = apiReturnCode;
        }

        public bool IsSuccess { get; }
        public T? Value { get; }
        public string? Diagnostic { get; }
        public string? AffectedScope { get; }
        public bool Retryable { get; }
        public string? EvidenceReference { get; }
        /// <summary>Raw CSI API return code where one exists (0 = success in the CSI OAPI convention).</summary>
        public int? ApiReturnCode { get; }

        public static OperationResult<T> Success(T value, string? evidence = null) =>
            new OperationResult<T>(true, value, null, null, false, evidence, 0);

        public static OperationResult<T> Failure(string diagnostic, string scope, bool retryable = false,
            string? evidence = null, int? apiReturnCode = null)
        {
            if (string.IsNullOrWhiteSpace(diagnostic)) throw new ArgumentException("A failure must carry a diagnostic.", nameof(diagnostic));
            if (string.IsNullOrWhiteSpace(scope)) throw new ArgumentException("A failure must state its affected scope.", nameof(scope));
            return new OperationResult<T>(false, default, diagnostic, scope, retryable, evidence, apiReturnCode);
        }

        public override string ToString() =>
            IsSuccess ? $"OK({Value})" : $"FAIL[{AffectedScope}] {Diagnostic} (rc={ApiReturnCode?.ToString() ?? "n/a"}, retryable={Retryable})";
    }
}
