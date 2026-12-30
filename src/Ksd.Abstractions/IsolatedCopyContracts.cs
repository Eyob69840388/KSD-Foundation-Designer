using System;
using System.Collections.Generic;

namespace Ksd.Abstractions
{
    // R1-CI4 (option C, PM log 2026-12-29 19:10 and 19:15 with the 19:20 addendum): reactions come from a disposable complete copy of the
    // saved model, opened in a separate ETABS instance. The engineer's live session is only read (model path, selected points and their
    // coordinates, lock and run status) by the plug-in; it never receives a Set* call.

    /// <summary>The files of one model on disk (<c>&lt;name&gt;.*</c>) and the per-run folder of the disposable copy.</summary>
    public interface IModelFileStore
    {
        /// <summary>Every file in the model's folder whose base name equals the model's (any extension), as full paths.</summary>
        OperationResult<IReadOnlyList<string>> ListModelFileSet(string modelPath);
        /// <summary>Creates a new, empty per-run folder (<c>%TEMP%\KSD\&lt;run-id&gt;</c>) and returns its full path.</summary>
        OperationResult<string> CreateRunFolder(string runId);
        /// <summary>Copies one file into the folder under the same file name; returns the bytes copied. Never overwrites.</summary>
        OperationResult<long> CopyInto(string sourceFile, string folder);
        /// <summary>Deletes the per-run folder and everything in it.</summary>
        OperationResult<bool> DeleteFolder(string folder);
    }

    /// <summary>Free physical memory (GB), or null when it cannot be read.</summary>
    public interface IMemoryProbe
    {
        double? FreePhysicalGb();
    }

    /// <summary>R1-CI4: ETABS processes of the engineer's Windows session (sequential mode) and the forced end of KSD's own copy instance.</summary>
    public interface IEtabsProcesses
    {
        /// <summary>Running ETABS processes in the current user's Windows session (the engineer's own ETABS).</summary>
        int CountInUserSession();
        /// <summary>Ends ONE process by its ID, only when it is ETABS. Used only for the copy instance KSD started, after ApplicationExit failed.</summary>
        OperationResult<bool> EndProcess(int processId);
        /// <summary>
        /// AUD-R1-034: the IDs of every running ETABS process (read only), taken before and after the start, so that the copy instance can be
        /// positively identified as new. Listing only; nothing is ever ended by name.
        /// </summary>
        IReadOnlyCollection<int> EtabsProcessIds();
    }

    /// <summary>AUD-R1-033 (PM log 19:30): parallel = second ETABS instance beside the engineer's; sequential = the engineer closes theirs first.</summary>
    public enum ExtractionMode { Parallel, Sequential }

    /// <summary>Starts a NEW, separate ETABS instance for the disposable copy. It never attaches to a running ETABS.</summary>
    public interface IIsolatedEtabsLauncher
    {
        string Description { get; }
        OperationResult<IIsolatedEtabsSession> Start();
    }

    /// <summary>
    /// A separate ETABS instance that KSD started for a disposable copy. Every member acts on that instance only. The copy is never saved:
    /// <see cref="CloseWithoutSaving"/> exits the instance with no save, and the copy is deleted afterwards.
    /// </summary>
    public interface IIsolatedEtabsSession
    {
        /// <summary>Process ID of the instance KSD started, when it could be identified.</summary>
        int? ProcessId { get; }
        OperationResult<bool> OpenCopy(string copyModelPath);
        OperationResult<SourceIdentity> Identify();
        OperationResult<IReadOnlyList<CaseRunStatus>> ReadCaseStatus();
        OperationResult<IReadOnlyList<SourceSupport>> ReadSupports();
        OperationResult<IReadOnlyList<SourceCombination>> ReadCombinations();
        /// <summary>R1-T3j: every load case of the copy with its analysis type (read only).</summary>
        OperationResult<IReadOnlyList<SourceLoadCase>> ReadLoadCaseTypes();
        /// <summary>R1-T3j: the items (cases and nested combinations) of one combination of the copy (read only).</summary>
        OperationResult<IReadOnlyList<SourceComboItem>> ReadCombinationItems(string combination);
        /// <summary>Selects exactly these cases and combinations for output on the copy (this also adds them to the copy's display
        /// selection, EV-04C-R02 D2 to D4). Allowed only because the session holds a disposable copy.</summary>
        OperationResult<bool> SelectForOutput(IReadOnlyCollection<string> cases, IReadOnlyCollection<string> combinations);
        OperationResult<IReadOnlyList<SourceReactionRow>> ReadReactions(IReadOnlyList<string> supportNames);
        /// <summary>Exits the instance without saving and releases every reference. Safe to call more than once.
        /// AUD-R1-034: called ONLY on a positively identified, KSD-started instance.</summary>
        OperationResult<bool> CloseWithoutSaving();
        /// <summary>AUD-R1-034: releases the API references WITHOUT ApplicationExit (an instance that could not be identified, which might be
        /// the engineer's). Safe to call more than once.</summary>
        void ReleaseWithoutExit();
    }

    /// <summary>Evidence of one isolated-copy extraction, shown in the import summary and stored in the snapshot.</summary>
    public sealed class IsolatedRunRecord
    {
        public string RunId { get; set; } = "";
        public ExtractionMode Mode { get; set; }
        /// <summary>How the mode was chosen (the engineer's dialog answer and its reason), recorded for the import summary.</summary>
        public string ModeChoice { get; set; } = "";
        public string OriginalEdbSha256 { get; set; } = "";
        /// <summary>True when ApplicationExit(false) failed and the copy instance was ended by KSD's own PID.</summary>
        public bool CopyForcedEnd { get; set; }
        public string OriginalModelPath { get; set; } = "";
        public int FileCount { get; set; }
        public long FolderBytes { get; set; }
        public long CopyMs { get; set; }
        public long OpenMs { get; set; }
        public long ExtractMs { get; set; }
        public long CloseMs { get; set; }
        public long TotalMs { get; set; }
        public double? FreeMemoryGbBefore { get; set; }
        public double? FreeMemoryGbAfter { get; set; }
        public bool MemoryWarning { get; set; }
        public int? LiveProcessId { get; set; }
        public int? CopyProcessId { get; set; }
        public IReadOnlyList<string> SelectedPoints { get; set; } = Array.Empty<string>();
        public bool CopyClosedWithoutSaving { get; set; }
        public bool TempFolderDeleted { get; set; }
        public bool OriginalUnchanged { get; set; }
        public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
        /// <summary>R1-T3h: a separate ETABS instance was started for this run (shown only for a run that imported nothing).</summary>
        public bool CopyInstanceStarted { get; set; }
        /// <summary>R1-T3h: that instance was positively identified as KSD's own (AUD-R1-034).</summary>
        public bool CopyInstanceIdentified { get; set; }

        /// <summary>Lines for the import summary of a run that imported reactions.</summary>
        public IReadOnlyList<string> Describe() => Describe(null);

        /// <summary>
        /// Lines for the import summary. R1-T3h (PM log 2026-12-30 00:10, item 4): for a run that imported nothing, pass its reason; the first
        /// line then says "No reactions imported: …" instead of "Reactions read from a disposable copy", and the run details are kept.
        /// </summary>
        public IReadOnlyList<string> Describe(string? notImportedReason)
        {
            string Gb(double? g) => g.HasValue ? g.Value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " GB" : "unknown";
            bool none = notImportedReason != null;
            string copyLine = !none || CopyClosedWithoutSaving
                ? $"Copy closed without saving: {(CopyClosedWithoutSaving ? (CopyForcedEnd ? "yes (ended by its own PID after ApplicationExit failed)" : "yes") : "NO")}."
                : !CopyInstanceStarted ? "No separate ETABS instance was started."
                : !CopyInstanceIdentified ? "The separate ETABS instance could not be identified: KSD released it without closing it; close any extra ETABS yourself."
                : "Copy closed without saving: NO.";
            var l = new List<string>
            {
                none ? $"No reactions imported: {notImportedReason} (run {RunId}; the live ETABS session was only read)."
                     : $"Reactions read from a disposable copy (run {RunId}); the live ETABS session was only read.",
                $"Mode: {(Mode == ExtractionMode.Parallel ? "parallel" : "sequential")}{(ModeChoice.Length > 0 ? " (" + ModeChoice + ")" : "")}. Original model: {OriginalModelPath}, .EDB SHA-256 {OriginalEdbSha256}.",
                string.Format(System.Globalization.CultureInfo.InvariantCulture, "Copy: {0} files, {1:N0} bytes, {2} ms. ETABS open: {3} ms. Extraction: {4} ms. Close: {5} ms. Total: {6} ms.",
                    FileCount, FolderBytes, CopyMs, OpenMs, ExtractMs, CloseMs, TotalMs),
                $"Free memory before / after: {Gb(FreeMemoryGbBefore)} / {Gb(FreeMemoryGbAfter)}.",
                $"Selected points: {string.Join(", ", SelectedPoints)}.",
                $"{copyLine} Temporary folder deleted: {(TempFolderDeleted ? "yes" : "NO")}. Original model files unchanged: {(OriginalUnchanged ? "yes" : "NO")}.",
            };
            foreach (var w in Warnings) l.Add("Warning: " + w);
            return l;
        }
    }
}
