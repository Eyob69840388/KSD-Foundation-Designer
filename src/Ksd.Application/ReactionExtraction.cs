using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Ksd.Abstractions;

namespace Ksd.Application
{
    /// <summary>Outcome of a protected extraction: the source-protection report and, only when it is PASS, the snapshot.</summary>
    public sealed class ReactionExtractionResult
    {
        internal ReactionExtractionResult(SourceProtectionReport protection, ReactionSnapshot? snapshot, string? snapshotJson)
        {
            Protection = protection; Snapshot = snapshot; SnapshotJson = snapshotJson;
            SnapshotSha256 = snapshotJson == null ? null : ReactionSnapshotJson.Sha256(snapshotJson);
        }

        public SourceProtectionReport Protection { get; }
        /// <summary>Null unless the protected session verdict is PASS (a snapshot taken under a FAIL/BLOCKED session is discarded).</summary>
        public ReactionSnapshot? Snapshot { get; }
        public string? SnapshotJson { get; }
        public string? SnapshotSha256 { get; }
        public Verdict Verdict => Protection.Verdict;
    }

    /// <summary>
    /// Batch 06: read-only reaction extraction inside the P0-01 protected session (identity gate, lock gate, file hash,
    /// process identity, metadata re-read). Reads supports, combinations and joint reactions for the requested supports.
    /// The output selection is never changed: combinations the operator did not select simply return no rows, which the
    /// import step reports as BLOCKED for that combination.
    /// </summary>
    public sealed class ReactionExtraction
    {
        private readonly IReactionReader _reader;
        private readonly IFileFingerprinter _fingerprinter;
        private readonly SourceProtectionCheck _check;
        private readonly string _origin;

        /// <param name="origin">"live" for the real ETABS adapter, "stub" for a fake reader (recorded in the snapshot).</param>
        public ReactionExtraction(IReactionReader reader, IFileFingerprinter fingerprinter, IProcessObserver processes,
            IFileIdentityResolver identity, string origin, int? selectedProcessId = null)
        {
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));
            _fingerprinter = fingerprinter ?? throw new ArgumentNullException(nameof(fingerprinter));
            _check = new SourceProtectionCheck(reader, fingerprinter, processes, identity, selectedProcessId);
            _origin = string.IsNullOrWhiteSpace(origin) ? "unknown" : origin;
        }

        /// <param name="supportNames">Supports to read; null reads every restrained joint.</param>
        public ReactionExtractionResult Run(string declaredFixturePath, IReadOnlyList<string>? supportNames = null) => Run(declaredFixturePath, supportNames, null);

        /// <summary>Last output-selection transaction (evidence); null when none was requested.</summary>
        public OutputSelectionTransactionResult? OutputSelection { get; private set; }
        /// <summary>EV-04C-R02 TEST-ONLY diagnostic result (set only when <see cref="ControlledOutputRequest.DiagnosticSteps"/> was given).</summary>
        public OutputSelectionDiagnosticResult? Diagnostic { get; private set; }

        /// <param name="controlled">EV-04C-I02: TEST-ONLY controlled output-selection request on the registered disposable model; null keeps
        /// the strictly read-only behaviour (the output selection is never touched).</param>
        public ReactionExtractionResult Run(string declaredFixturePath, IReadOnlyList<string>? supportNames, ControlledOutputRequest? controlled)
        {
            IReadOnlyList<SourceSupport>? supports = null;
            IReadOnlyList<SourceCombination>? combos = null;
            IReadOnlyList<SourceReactionRow>? rows = null;
            SourceIdentity? id = null;

            var report = _check.Run(declaredFixturePath, (reader, log) =>
            {
                var idr = _reader.Identify();
                if (!idr.IsSuccess) return "Identify before extraction failed: " + idr;
                id = idr.Value;
                var s = _reader.ReadSupports();
                if (!s.IsSuccess) return "Reading supports failed: " + s;
                var restrained = s.Value!.Where(x => x.Restraints.Any(r => r)).ToArray();
                log.Add($"Supports read: {s.Value!.Count} joints, {restrained.Length} restrained.");
                IReadOnlyList<string> names = supportNames ?? restrained.Select(x => x.Name).ToArray();
                var unknown = names.Where(n => !restrained.Any(x => x.Name == n)).ToArray();
                if (unknown.Length > 0) return "Requested supports are not restrained joints of the model: " + string.Join(", ", unknown) + ".";
                if (names.Count == 0) return "The model has no restrained joints.";
                supports = restrained.Where(x => names.Contains(x.Name)).ToArray();
                var c = _reader.ReadCombinations();
                if (!c.IsSuccess) return "Reading combinations failed: " + c;
                combos = c.Value;
                log.Add($"Combinations read: {combos!.Count}.");
                if (controlled == null)
                {
                    var r = _reader.ReadReactions(names);
                    if (!r.IsSuccess) return "Reading joint reactions failed: " + r;
                    rows = r.Value;
                    log.Add($"Reaction rows read: {rows!.Count} (output selection not changed by KSD).");
                    return null;
                }
                // EV-04C-I02 controlled transaction: registered disposable identity and saved-file hash first, then grant, then transact
                if (!(_reader is IOutputSelectionCapable capable)) return "The reader does not support the controlled output-selection transaction.";
                var fp = _fingerprinter.Fingerprint(id!.ModelPath ?? "");
                if (!fp.IsSuccess) return "Saved-file fingerprint for the authorization check failed: " + fp + "; output selection not changed.";
                if (!controlled.Authorization.Matches(id.ModelPath, fp.Value!.Sha256, out var mismatch)) return "Output-selection transaction refused: " + mismatch + " Output selection not changed.";
                var port = capable.GrantOutputSelection(controlled.Authorization, out var refusal);
                if (port == null) return "Output-selection transaction refused: " + refusal + " Output selection not changed.";
                if (controlled.DiagnosticSteps != null)
                {
                    // EV-04C-R02: observation-only run on a fresh disposable copy; never a snapshot, nothing restored (copy discarded unsaved)
                    log.Add("EV-04C-R02 output-selection diagnostic: " + controlled.Authorization + ".");
                    var dg = OutputSelectionDiagnostic.Run(port, controlled.DiagnosticSteps, () => _reader.ReadReactions(names));
                    Diagnostic = dg;
                    foreach (var line in dg.Log) log.Add("  [diagnostic] " + line);
                    rows = null;
                    return dg.Failure;                                                       // null: the protection checks decide the verdict
                }
                log.Add("Controlled output-selection transaction: " + controlled.Authorization + ".");
                int reads = 0;
                OperationResult<IReadOnlyList<SourceReactionRow>> Read() =>
                    controlled.InjectFailureAfterSelection && ++reads > 1                       // read 1 = baseline; read 2 = after selection
                        ? OperationResult<IReadOnlyList<SourceReactionRow>>.Failure("TEST-ONLY injected failure after selection (restoration check).", OutputSelectionTransaction.InjectedScope)
                        : _reader.ReadReactions(names);
                var tx = OutputSelectionTransaction.Run(port, controlled.Cases, controlled.Combinations, Read);
                OutputSelection = tx;
                foreach (var line in tx.Log) log.Add("  [output selection] " + line);
                if (tx.RestorationFailed) return SourceProtectionCheck.FailMarker + tx.Failure;
                if (!tx.Accepted) return "Controlled output-selection extraction failed: " + tx.Failure;
                rows = tx.Rows;
                log.Add($"Reaction rows read: {rows!.Count} (controlled output-selection transaction; captured Results.Setup flags restored and read back; display selection and modified state not verified).");
                return null;
            });

            if (report.Verdict != Verdict.Pass || id == null || supports == null || combos == null || rows == null)
                return new ReactionExtractionResult(report, null, null);
            var snap = new ReactionSnapshot(id, _reader.AdapterDescription, supports, combos, rows, id.CapturedUtc)
            {
                Origin = _origin, FileBefore = report.FingerprintBefore, FileAfter = report.FingerprintAfter,
            };
            return new ReactionExtractionResult(report, snap, ReactionSnapshotJson.Serialize(snap));
        }
    }

    /// <summary>EV-04C-I02: what the controlled transaction may select for output (exactly these items, nothing else).</summary>
    public sealed class ControlledOutputRequest
    {
        public ControlledOutputRequest(OutputSelectionAuthorization authorization, IReadOnlyCollection<string>? cases, IReadOnlyCollection<string>? combinations)
        {
            Authorization = authorization ?? throw new ArgumentNullException(nameof(authorization));
            Cases = cases ?? Array.Empty<string>(); Combinations = combinations ?? Array.Empty<string>();
        }

        public OutputSelectionAuthorization Authorization { get; }
        public IReadOnlyCollection<string> Cases { get; }
        public IReadOnlyCollection<string> Combinations { get; }
        /// <summary>TEST-ONLY: fail the read after the selection was changed, to prove the finally-block restoration on the live program.</summary>
        public bool InjectFailureAfterSelection { get; set; }
        /// <summary>EV-04C-R02 TEST-ONLY: run these observation steps instead of the transaction (fresh disposable copy only; no snapshot).</summary>
        public IReadOnlyList<OutputDiagnosticStep>? DiagnosticSteps { get; set; }
    }

    /// <summary>Deterministic JSON of a reaction snapshot (invariant culture, round-trip doubles) and its SHA-256.</summary>
    public static class ReactionSnapshotJson
    {
        public const string Schema = "ksd.etabs-reactions/1";

        public static string Sha256(string json)
        {
            using (var h = SHA256.Create())
                return string.Concat(h.ComputeHash(Encoding.UTF8.GetBytes(json)).Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
        }

        private static string N(double v) => double.IsNaN(v) || double.IsInfinity(v) ? "null" : v.ToString("R", CultureInfo.InvariantCulture);
        private static string N(double? v) => v.HasValue ? N(v.Value) : "null";
        private static string S(string? s) => EvidenceJson.Str(s);
        private static string B(bool? b) => b.HasValue ? (b.Value ? "true" : "false") : "null";

        public static string Serialize(ReactionSnapshot s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append("  \"schema\": ").Append(S(Schema)).Append(",\n");
            sb.Append("  \"origin\": ").Append(S(s.Origin)).Append(",\n");
            sb.Append("  \"adapter\": ").Append(S(s.Adapter)).Append(",\n");
            sb.Append("  \"capturedUtc\": ").Append(S(s.CapturedUtc.ToString("o", CultureInfo.InvariantCulture))).Append(",\n");
            var i = s.Identity;
            sb.Append("  \"model\": {\"program\": ").Append(S(i.ProgramName)).Append(", \"version\": ").Append(S(i.ProgramVersion))
              .Append(", \"versionNumber\": ").Append(N(i.VersionNumber)).Append(", \"path\": ").Append(S(i.ModelPath))
              .Append(", \"locked\": ").Append(B(i.IsLocked)).Append(", \"presentUnits\": ").Append(S(i.PresentUnits)).Append("},\n");
            sb.Append("  \"file\": {\"sha256Before\": ").Append(S(s.FileBefore?.Sha256)).Append(", \"sha256After\": ").Append(S(s.FileAfter?.Sha256))
              .Append(", \"length\": ").Append(s.FileBefore == null ? "null" : s.FileBefore.Length.ToString(CultureInfo.InvariantCulture)).Append("},\n");
            if (s.IsolatedRun is IsolatedRunRecord iso)   // R1-CI4: written only for an isolated-copy run, so other snapshots keep their bytes and hashes
            {
                string L(long v) => v.ToString(CultureInfo.InvariantCulture);
                sb.Append("  \"isolatedCopy\": {\"runId\": ").Append(S(iso.RunId)).Append(", \"mode\": ").Append(S(iso.Mode.ToString())).Append(", \"modeChoice\": ").Append(S(iso.ModeChoice))
                  .Append(", \"originalModelPath\": ").Append(S(iso.OriginalModelPath)).Append(", \"originalEdbSha256\": ").Append(S(iso.OriginalEdbSha256))
                  .Append(", \"fileCount\": ").Append(iso.FileCount.ToString(CultureInfo.InvariantCulture)).Append(", \"folderBytes\": ").Append(L(iso.FolderBytes))
                  .Append(", \"copyMs\": ").Append(L(iso.CopyMs)).Append(", \"openMs\": ").Append(L(iso.OpenMs)).Append(", \"extractMs\": ").Append(L(iso.ExtractMs))
                  .Append(", \"closeMs\": ").Append(L(iso.CloseMs)).Append(", \"totalMs\": ").Append(L(iso.TotalMs))
                  .Append(", \"freeMemoryGbBefore\": ").Append(N(iso.FreeMemoryGbBefore)).Append(", \"freeMemoryGbAfter\": ").Append(N(iso.FreeMemoryGbAfter))
                  .Append(", \"memoryWarning\": ").Append(B(iso.MemoryWarning))
                  .Append(", \"liveProcessId\": ").Append(iso.LiveProcessId.HasValue ? iso.LiveProcessId.Value.ToString(CultureInfo.InvariantCulture) : "null")
                  .Append(", \"copyProcessId\": ").Append(iso.CopyProcessId.HasValue ? iso.CopyProcessId.Value.ToString(CultureInfo.InvariantCulture) : "null")
                  .Append(", \"selectedPoints\": [").Append(string.Join(", ", iso.SelectedPoints.Select(S))).Append("]")
                  .Append(", \"copyClosedWithoutSaving\": ").Append(B(iso.CopyClosedWithoutSaving)).Append(", \"copyForcedEnd\": ").Append(B(iso.CopyForcedEnd)).Append(", \"tempFolderDeleted\": ").Append(B(iso.TempFolderDeleted))
                  .Append(", \"originalUnchanged\": ").Append(B(iso.OriginalUnchanged))
                  .Append(", \"warnings\": [").Append(string.Join(", ", iso.Warnings.Select(S))).Append("]},\n");
            }
            sb.Append("  \"supports\": [");
            sb.Append(string.Join(",", s.Supports.OrderBy(x => x.Name, StringComparer.Ordinal).Select(x =>
                "\n    {\"name\": " + S(x.Name) + ", \"x\": " + N(x.X) + ", \"y\": " + N(x.Y) + ", \"z\": " + N(x.Z) +
                ", \"restraints\": [" + string.Join(", ", x.Restraints.Select(r => r ? "true" : "false")) + "], \"localAxesRotated\": " + B(x.LocalAxesRotated) + "}")));
            sb.Append("\n  ],\n  \"combinations\": [");
            sb.Append(string.Join(",", s.Combinations.OrderBy(x => x.Name, StringComparer.Ordinal).Select(x =>
                "\n    {\"name\": " + S(x.Name) + ", \"type\": " + S(x.Type.ToString()) + ", \"rawType\": " + S(x.RawType) +
                (x.LinearOnly.HasValue ? ", \"linearOnly\": " + B(x.LinearOnly.Value) + ", \"linearityNote\": " + S(x.LinearityNote) : "") + "}")));   // R1-T3j
            sb.Append("\n  ],\n  \"reactions\": [");
            sb.Append(string.Join(",", s.Rows.OrderBy(x => x.SupportName, StringComparer.Ordinal).ThenBy(x => x.LoadCase, StringComparer.Ordinal)
                .ThenBy(x => x.StepType, StringComparer.Ordinal).ThenBy(x => x.StepNum ?? 0).Select(x =>
                "\n    {\"support\": " + S(x.SupportName) + ", \"case\": " + S(x.LoadCase) + ", \"stepType\": " + S(x.StepType) + ", \"stepNum\": " + N(x.StepNum) +
                ", \"F1\": " + N(x.F1) + ", \"F2\": " + N(x.F2) + ", \"F3\": " + N(x.F3) + ", \"M1\": " + N(x.M1) + ", \"M2\": " + N(x.M2) + ", \"M3\": " + N(x.M3) + "}")));
            sb.Append("\n  ]\n}\n");
            return sb.ToString();
        }
    }
}
