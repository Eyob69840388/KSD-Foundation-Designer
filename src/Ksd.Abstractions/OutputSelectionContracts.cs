using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Ksd.Abstractions
{
    /// <summary>EV-04C-I02: an item of the source program's analysis-results output selection.</summary>
    public enum OutputItemKind { LoadCase, Combination }

    /// <summary>
    /// EV-04C-I02: primitive output-selection operations of the source program (ETABS <c>Results.Setup</c>). Changing the output
    /// selection changes the in-memory session state (never the saved file). It is reachable only through
    /// <see cref="IOutputSelectionCapable.GrantOutputSelection"/> with a valid <see cref="OutputSelectionAuthorization"/> and is
    /// used only by the controlled transaction in Ksd.Application, which captures and restores the original selection.
    /// </summary>
    public interface IOutputSelectionPort
    {
        OperationResult<IReadOnlyList<string>> Names(OutputItemKind kind);
        OperationResult<bool> IsSelected(OutputItemKind kind, string name);
        OperationResult<bool> SetSelected(OutputItemKind kind, string name, bool selected);
        /// <summary>Read-only result diagnostics (e.g. load-case run status), for the evidence when a results read fails.</summary>
        OperationResult<IReadOnlyList<string>> ResultDiagnostics();
    }

    /// <summary>A reader that can grant the controlled output-selection port. Default and production paths never call this.</summary>
    public interface IOutputSelectionCapable
    {
        /// <summary>Returns the port only when <paramref name="authorization"/> is valid and the attached model is the registered
        /// disposable model; otherwise null with the refusal reason. Granting changes nothing.</summary>
        IOutputSelectionPort? GrantOutputSelection(OutputSelectionAuthorization authorization, out string? refusal);
    }

    /// <summary>
    /// EV-04C-I02: explicit TEST-ONLY authorization for the output-selection transaction on ONE registered disposable model.
    /// Requires the environment variable <see cref="EnvironmentVariable"/> = "1", the registered absolute .EDB path and its
    /// SHA-256 (the operator registers the analysed disposable copy). Real project models are never registered.
    /// </summary>
    public sealed class OutputSelectionAuthorization
    {
        public const string EnvironmentVariable = "KSD_ALLOW_OUTPUT_SELECTION_TRANSACTION";

        private OutputSelectionAuthorization(string path, string sha256)
        {
            RegisteredModelPath = path; RegisteredSha256 = sha256.ToLowerInvariant();
        }

        public string RegisteredModelPath { get; }
        public string RegisteredSha256 { get; }
        public bool TestOnly => true;

        /// <summary>Creates the authorization, or returns null with the reason. <paramref name="environmentValue"/> is the value of
        /// <see cref="EnvironmentVariable"/> (passed in so the rule is testable).</summary>
        public static OutputSelectionAuthorization? Create(string? environmentValue, string? registeredPath, string? registeredSha256, out string? refusal)
        {
            refusal = null;
            if (environmentValue != "1") { refusal = $"Output-selection transaction not authorized: {EnvironmentVariable} is not \"1\" (TEST-ONLY, disposable models only)."; return null; }
            if (string.IsNullOrWhiteSpace(registeredPath) || !Path.IsPathRooted(registeredPath) || !registeredPath!.EndsWith(".EDB", StringComparison.OrdinalIgnoreCase))
            { refusal = "Output-selection transaction not authorized: the registered disposable model must be an absolute .EDB path."; return null; }
            var h = (registeredSha256 ?? "").Trim();
            if (h.Length != 64 || !IsHex(h)) { refusal = "Output-selection transaction not authorized: the registered SHA-256 must be 64 hexadecimal characters."; return null; }
            return new OutputSelectionAuthorization(Path.GetFullPath(registeredPath), h);
        }

        /// <summary>True when the attached model path and the saved file hash are the registered disposable model.</summary>
        public bool Matches(string? modelPath, string? fileSha256, out string? mismatch)
        {
            mismatch = null;
            if (string.IsNullOrWhiteSpace(modelPath) || !string.Equals(Path.GetFullPath(modelPath), RegisteredModelPath, StringComparison.OrdinalIgnoreCase))
                mismatch = $"Attached model '{modelPath ?? "<unsaved>"}' is not the registered disposable model '{RegisteredModelPath}'.";
            else if (!string.Equals(fileSha256 ?? "", RegisteredSha256, StringComparison.OrdinalIgnoreCase))
                mismatch = $"Saved file SHA-256 {fileSha256 ?? "<none>"} differs from the registered {RegisteredSha256}.";
            return mismatch == null;
        }

        private static bool IsHex(string s)
        {
            foreach (var c in s) if (!Uri.IsHexDigit(c)) return false;
            return true;
        }

        public override string ToString() => string.Format(CultureInfo.InvariantCulture, "TEST-ONLY output-selection authorization for {0} (SHA-256 {1})", RegisteredModelPath, RegisteredSha256);
    }

    /// <summary>
    /// EV-04C-R02 diagnostic, read-only: the load cases and combinations that ETABS reports as selected for DISPLAY (the database
    /// tables selection that the Show Tables dialog appears to show). The EV-04C-I02 evidence shows this can differ from the
    /// Results.Setup flags read through <see cref="IOutputSelectionPort.IsSelected"/>. Whether Results.JointReact follows this
    /// selection is a HYPOTHESIS that the diagnostic procedure tests; nothing in KSD relies on it.
    /// </summary>
    public interface IOutputDisplayProbe
    {
        OperationResult<IReadOnlyList<string>> DisplaySelected(OutputItemKind kind);
    }
}
