using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Abstractions;

namespace Ksd.Application
{
    /// <summary>Outcome of one output-selection transaction (evidence). Rows are returned only when the original selection was restored and verified.</summary>
    public sealed class OutputSelectionTransactionResult
    {
        public bool Captured { get; internal set; }
        public bool Changed { get; internal set; }
        public bool RestoreAttempted { get; internal set; }
        public bool RestoreVerified { get; internal set; }
        /// <summary>True when the original selection could not be restored or verified: the run is a FAIL and no snapshot may be accepted.</summary>
        public bool RestorationFailed { get; internal set; }
        public int? BaselineReadReturnCode { get; internal set; }
        public string? BaselineReadDiagnostic { get; internal set; }
        public IReadOnlyDictionary<string, bool> Original { get; internal set; } = new Dictionary<string, bool>();
        /// <summary>Null unless <see cref="Accepted"/>.</summary>
        public IReadOnlyList<SourceReactionRow>? Rows { get; internal set; }
        public string? Failure { get; internal set; }
        public List<string> Log { get; } = new List<string>();
        public bool Accepted => Failure == null && !RestorationFailed && RestoreVerified && Rows != null;
    }

    /// <summary>
    /// EV-04C-I02 controlled output-selection transaction (TEST-ONLY, registered disposable model; authorization is checked by
    /// the caller before the port is granted). Order:
    ///   1. read-only baseline results read (records the return code: diagnosis, not an assumption that selection is the cause);
    ///   2. capture the original selection of EVERY load case and combination; any failed call aborts with nothing changed;
    ///   3. validate that every required item exists; otherwise abort with nothing changed;
    ///   4. select exactly the required items (all others deselected), checking every return code and reading the state back;
    ///   5. read the reactions and check that every required item returned rows;
    ///   6. finally (all paths, including exceptions): restore every item to its original state and verify the whole selection.
    /// A restoration or verification failure sets <see cref="OutputSelectionTransactionResult.RestorationFailed"/> and withholds the rows.
    /// </summary>
    public static class OutputSelectionTransaction
    {
        internal static string Key(OutputItemKind k, string n) => (k == OutputItemKind.LoadCase ? "case:" : "combo:") + n;

        public static OutputSelectionTransactionResult Run(IOutputSelectionPort port, IReadOnlyCollection<string> requiredCases,
            IReadOnlyCollection<string> requiredCombos, Func<OperationResult<IReadOnlyList<SourceReactionRow>>> readReactions)
        {
            if (port == null) throw new ArgumentNullException(nameof(port));
            if (readReactions == null) throw new ArgumentNullException(nameof(readReactions));
            requiredCases ??= Array.Empty<string>(); requiredCombos ??= Array.Empty<string>();
            var res = new OutputSelectionTransactionResult();
            var log = res.Log;
            if (requiredCases.Count + requiredCombos.Count == 0) { res.Failure = "No load case or combination requested for output."; return res; }

            // 1. baseline (read-only)
            var baseline = Safe(readReactions);
            res.BaselineReadReturnCode = baseline.IsSuccess ? 0 : baseline.ApiReturnCode;
            res.BaselineReadDiagnostic = baseline.IsSuccess ? $"{baseline.Value!.Count} row(s)" : baseline.ToString();
            log.Add($"Baseline results read with the original output selection: {(baseline.IsSuccess ? $"rc 0, {baseline.Value!.Count} row(s)" : "FAILED: " + baseline)}.");

            // 2. capture
            var items = new List<(OutputItemKind Kind, string Name)>();
            var original = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (var kind in new[] { OutputItemKind.LoadCase, OutputItemKind.Combination })
            {
                var names = Safe(() => port.Names(kind));
                if (!names.IsSuccess) { res.Failure = $"Capture of the original output selection failed ({kind} names: {names}); nothing was changed."; log.Add(res.Failure); return res; }
                foreach (var n in names.Value!)
                {
                    var sel = Safe(() => port.IsSelected(kind, n));
                    if (!sel.IsSuccess) { res.Failure = $"Capture of the original output selection failed ({kind} '{n}': {sel}); nothing was changed."; log.Add(res.Failure); return res; }
                    items.Add((kind, n)); original[Key(kind, n)] = sel.Value;
                }
            }
            res.Original = original; res.Captured = true;
            log.Add("Original output selection captured: " + string.Join(", ", items.Select(i => $"{Key(i.Kind, i.Name)}={(original[Key(i.Kind, i.Name)] ? "on" : "off")}")) + ".");

            // 3. validate
            var missing = requiredCases.Where(c => !original.ContainsKey(Key(OutputItemKind.LoadCase, c)))
                .Concat(requiredCombos.Where(c => !original.ContainsKey(Key(OutputItemKind.Combination, c)))).ToArray();
            if (missing.Length > 0) { res.Failure = "Requested output items do not exist in the model: " + string.Join(", ", missing) + "; nothing was changed."; log.Add(res.Failure); return res; }
            var desired = items.ToDictionary(i => Key(i.Kind, i.Name),
                i => (i.Kind == OutputItemKind.LoadCase ? requiredCases : requiredCombos).Contains(i.Name), StringComparer.Ordinal);

            try
            {
                // 4. select exactly the required items
                foreach (var (kind, name) in items)
                {
                    string k = Key(kind, name);
                    if (original[k] == desired[k]) continue;
                    res.Changed = true;                                     // set before the call: a partial change is restored too
                    var set = Safe(() => port.SetSelected(kind, name, desired[k]));
                    if (!set.IsSuccess) { res.Failure = $"Selecting output for {k} failed: {set}."; log.Add(res.Failure); return res; }
                }
                foreach (var (kind, name) in items)
                {
                    var now = Safe(() => port.IsSelected(kind, name));
                    if (!now.IsSuccess || now.Value != desired[Key(kind, name)])
                    { res.Failure = $"Output selection read-back for {Key(kind, name)} does not match the requested state ({(now.IsSuccess ? now.Value.ToString() : now.ToString())})."; log.Add(res.Failure); return res; }
                }
                log.Add("Output selection set and verified: only " + string.Join(", ", desired.Where(d => d.Value).Select(d => d.Key)) + ".");

                // 5. read
                var read = Safe(readReactions);
                if (!read.IsSuccess)
                {
                    var diag = Safe(port.ResultDiagnostics);
                    res.Failure = $"Results read failed with the verified output selection ({read}); output selection is therefore not the cause. Diagnostics: " +
                                  (diag.IsSuccess ? string.Join("; ", diag.Value!) : diag.ToString()) + ".";
                    log.Add(res.Failure); return res;
                }
                var rows = read.Value!;
                var absent = desired.Where(d => d.Value).Select(d => d.Key.Substring(d.Key.IndexOf(':') + 1))
                    .Where(n => !rows.Any(r => string.Equals(r.LoadCase, n, StringComparison.Ordinal))).ToArray();
                if (absent.Length > 0) { res.Failure = "No reaction rows returned for: " + string.Join(", ", absent) + "."; log.Add(res.Failure); return res; }
                log.Add($"Reaction rows read: {rows.Count}.");
                res.Rows = rows;
                return res;
            }
            finally
            {
                // 6. restore and verify the WHOLE original selection (all paths)
                res.RestoreAttempted = true;
                var restoreErrors = new List<string>();
                if (res.Changed)
                    foreach (var (kind, name) in items)
                    {
                        // restore only items whose CURRENT state differs from the original (read first; a failed read is an error)
                        string k = Key(kind, name);
                        var cur = Safe(() => port.IsSelected(kind, name));
                        if (!cur.IsSuccess) { restoreErrors.Add($"read before restore {k}: {cur}"); continue; }
                        if (cur.Value == original[k]) continue;
                        var back = Safe(() => port.SetSelected(kind, name, original[k]));
                        if (!back.IsSuccess) restoreErrors.Add($"restore {k}: {back}");
                    }
                foreach (var (kind, name) in items)
                {
                    var now = Safe(() => port.IsSelected(kind, name));
                    if (!now.IsSuccess) restoreErrors.Add($"verify {Key(kind, name)}: {now}");
                    else if (now.Value != original[Key(kind, name)]) restoreErrors.Add($"verify {Key(kind, name)}: {(now.Value ? "on" : "off")}, original {(original[Key(kind, name)] ? "on" : "off")}");
                }
                if (restoreErrors.Count == 0) { res.RestoreVerified = true; log.Add(res.Changed ? "Original output selection restored and verified." : "Output selection unchanged (already as requested); original verified."); }
                else
                {
                    res.RestorationFailed = true; res.Rows = null;
                    res.Failure = "Original output selection NOT restored/verified: " + string.Join("; ", restoreErrors) + ". The extracted snapshot is not accepted." +
                                  (res.Failure != null ? " Earlier failure: " + res.Failure : "");
                    log.Add("FAIL: " + res.Failure);
                }
            }
        }

        private static OperationResult<T> Safe<T>(Func<OperationResult<T>> call)
        {
            try { return call() ?? OperationResult<T>.Failure("null result", "output-selection"); }
            catch (Exception ex) { return OperationResult<T>.Failure($"{ex.GetType().Name}: {ex.Message}", "output-selection"); }
        }
    }
}
