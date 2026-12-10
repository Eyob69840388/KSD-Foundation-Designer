using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Ksd.Abstractions;

namespace Ksd.Application
{
    /// <summary>One diagnostic step: a read-only probe, or a single Results.Setup flag change followed by a probe.</summary>
    public sealed class OutputDiagnosticStep
    {
        private OutputDiagnosticStep(string text, OutputItemKind? kind, string? name, bool value)
        { Text = text; Kind = kind; Name = name; Value = value; }

        public string Text { get; }
        public OutputItemKind? Kind { get; }
        public string? Name { get; }
        public bool Value { get; }
        public bool IsProbe => Kind == null;

        /// <summary>Parses "probe" or "set:case|combo:NAME=on|off"; steps are separated by ';'. Returns null with a reason on error.</summary>
        public static IReadOnlyList<OutputDiagnosticStep>? Parse(string? text, out string? error)
        {
            error = null;
            var list = new List<OutputDiagnosticStep>();
            foreach (var raw in (text ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).Where(s => s.Length > 0))
            {
                if (string.Equals(raw, "probe", StringComparison.OrdinalIgnoreCase)) { list.Add(new OutputDiagnosticStep("probe", null, null, false)); continue; }
                var parts = raw.Split(new[] { ':' }, 3);
                int eq = parts.Length == 3 ? parts[2].LastIndexOf('=') : -1;
                if (parts.Length != 3 || !string.Equals(parts[0], "set", StringComparison.OrdinalIgnoreCase) || eq <= 0)
                { error = $"Diagnostic step '{raw}' is not 'probe' or 'set:case|combo:NAME=on|off'."; return null; }
                OutputItemKind kind;
                if (string.Equals(parts[1], "case", StringComparison.OrdinalIgnoreCase)) kind = OutputItemKind.LoadCase;
                else if (string.Equals(parts[1], "combo", StringComparison.OrdinalIgnoreCase)) kind = OutputItemKind.Combination;
                else { error = $"Diagnostic step '{raw}': kind must be 'case' or 'combo'."; return null; }
                string name = parts[2].Substring(0, eq), v = parts[2].Substring(eq + 1);
                bool value;
                if (string.Equals(v, "on", StringComparison.OrdinalIgnoreCase)) value = true;
                else if (string.Equals(v, "off", StringComparison.OrdinalIgnoreCase)) value = false;
                else { error = $"Diagnostic step '{raw}': value must be 'on' or 'off'."; return null; }
                list.Add(new OutputDiagnosticStep(raw, kind, name, value));
            }
            if (list.Count == 0) { error = "No diagnostic steps given."; return null; }
            return list;
        }
    }

    /// <summary>What one probe observed. Every field is a raw observation; none is an interpretation.</summary>
    public sealed class OutputStateObservation
    {
        public string Label { get; internal set; } = "";
        /// <summary>Results.Setup Get*SelectedForOutput per item ("case:Dead" -> true), or null when the capture failed.</summary>
        public IReadOnlyDictionary<string, bool>? SetupFlags { get; internal set; }
        public string? SetupError { get; internal set; }
        public IReadOnlyList<string>? DisplayCases { get; internal set; }
        public IReadOnlyList<string>? DisplayCombos { get; internal set; }
        public string? DisplayError { get; internal set; }
        public int? ReadReturnCode { get; internal set; }
        /// <summary>Row count per load case / combination name returned by the reaction read.</summary>
        public IReadOnlyDictionary<string, int>? ReadRowsByCase { get; internal set; }
        public string? ReadError { get; internal set; }
        public IReadOnlyList<string>? RunStatus { get; internal set; }

        public string Describe()
        {
            string setup = SetupFlags == null ? "unavailable (" + SetupError + ")" : string.Join(", ", SetupFlags.Select(k => $"{k.Key}={(k.Value ? "on" : "off")}"));
            string disp = DisplayError != null ? "unavailable (" + DisplayError + ")"
                : $"cases [{string.Join(", ", DisplayCases ?? Array.Empty<string>())}], combos [{string.Join(", ", DisplayCombos ?? Array.Empty<string>())}]";
            string read = ReadError != null ? $"rc {ReadReturnCode?.ToString(CultureInfo.InvariantCulture) ?? "n/a"}, {ReadError}"
                : $"rc 0, rows by case [{string.Join(", ", (ReadRowsByCase ?? new Dictionary<string, int>()).Select(k => $"{k.Key}:{k.Value}"))}]";
            return $"{Label}: Results.Setup flags {{{setup}}}; display selection {{{disp}}}; JointReact {{{read}}}; run status {{{string.Join("; ", RunStatus ?? Array.Empty<string>())}}}.";
        }
    }

    public sealed class OutputSelectionDiagnosticResult
    {
        public List<OutputStateObservation> Observations { get; } = new List<OutputStateObservation>();
        public List<string> Log { get; } = new List<string>();
        /// <summary>Set when a step could not be carried out; the remaining steps are not run.</summary>
        public string? Failure { get; internal set; }
        public int SetCalls { get; internal set; }
    }

    /// <summary>
    /// EV-04C-R02 TEST-ONLY diagnostic for a FRESH disposable copy that is discarded afterwards. It records, step by step, the
    /// Results.Setup flags, the display selection (when the port offers <see cref="IOutputDisplayProbe"/>), the reaction read and
    /// the case run status. It deliberately does NOT restore anything: the purpose is to observe the raw ETABS behaviour from
    /// a known starting state, and the copy is closed without saving. It is never a production extraction path and never
    /// produces a snapshot. Authorization (registered model, saved-file hash, environment gate) is checked by the caller.
    /// </summary>
    public static class OutputSelectionDiagnostic
    {
        public static OutputSelectionDiagnosticResult Run(IOutputSelectionPort port, IReadOnlyList<OutputDiagnosticStep> steps,
            Func<OperationResult<IReadOnlyList<SourceReactionRow>>> readReactions)
        {
            if (port == null) throw new ArgumentNullException(nameof(port));
            if (steps == null) throw new ArgumentNullException(nameof(steps));
            if (readReactions == null) throw new ArgumentNullException(nameof(readReactions));
            var res = new OutputSelectionDiagnosticResult();
            res.Observations.Add(Observe(port, readReactions, "initial (read-only)"));
            res.Log.Add(res.Observations[0].Describe());
            int n = 0;
            foreach (var step in steps)
            {
                n++;
                if (!step.IsProbe)
                {
                    var set = Safe(() => port.SetSelected(step.Kind!.Value, step.Name!, step.Value));
                    res.SetCalls++;
                    res.Log.Add($"Step {n} {step.Text}: Set{(step.Kind == OutputItemKind.LoadCase ? "Case" : "Combo")}SelectedForOutput returned {(set.IsSuccess ? "success" : set.ToString())}.");
                    if (!set.IsSuccess) { res.Failure = $"Step {n} '{step.Text}' failed: {set}. Remaining steps not run."; res.Log.Add(res.Failure); break; }
                }
                var obs = Observe(port, readReactions, $"after step {n} ({step.Text})");
                res.Observations.Add(obs);
                res.Log.Add(obs.Describe());
            }
            res.Log.Add("Diagnostic run: nothing was restored (fresh disposable copy, to be closed WITHOUT saving and discarded). No snapshot is produced.");
            return res;
        }

        private static OutputStateObservation Observe(IOutputSelectionPort port, Func<OperationResult<IReadOnlyList<SourceReactionRow>>> readReactions, string label)
        {
            var o = new OutputStateObservation { Label = label };
            var flags = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (var kind in new[] { OutputItemKind.LoadCase, OutputItemKind.Combination })
            {
                var names = Safe(() => port.Names(kind));
                if (!names.IsSuccess) { o.SetupError = $"{kind} names: {names}"; break; }
                foreach (var name in names.Value!)
                {
                    var sel = Safe(() => port.IsSelected(kind, name));
                    if (!sel.IsSuccess) { o.SetupError = $"{kind} '{name}': {sel}"; break; }
                    flags[OutputSelectionTransaction.Key(kind, name)] = sel.Value;
                }
                if (o.SetupError != null) break;
            }
            if (o.SetupError == null) o.SetupFlags = flags;

            if (port is IOutputDisplayProbe probe)
            {
                var dc = Safe(() => probe.DisplaySelected(OutputItemKind.LoadCase));
                var dk = Safe(() => probe.DisplaySelected(OutputItemKind.Combination));
                if (dc.IsSuccess && dk.IsSuccess) { o.DisplayCases = dc.Value; o.DisplayCombos = dk.Value; }
                else o.DisplayError = (!dc.IsSuccess ? "cases: " + dc : "") + (!dc.IsSuccess && !dk.IsSuccess ? "; " : "") + (!dk.IsSuccess ? "combos: " + dk : "");
            }
            else o.DisplayError = "not offered by this port";

            var read = Safe(readReactions);
            if (read.IsSuccess)
            {
                o.ReadReturnCode = 0;
                o.ReadRowsByCase = read.Value!.GroupBy(r => r.LoadCase, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
            }
            else { o.ReadReturnCode = read.ApiReturnCode; o.ReadError = read.Diagnostic; }

            var diag = Safe(port.ResultDiagnostics);
            o.RunStatus = diag.IsSuccess ? diag.Value : new[] { "unavailable: " + diag };
            return o;
        }

        private static OperationResult<T> Safe<T>(Func<OperationResult<T>> call)
        {
            try { return call() ?? OperationResult<T>.Failure("null result", "output-diagnostic"); }
            catch (Exception ex) { return OperationResult<T>.Failure($"{ex.GetType().Name}: {ex.Message}", "output-diagnostic"); }
        }
    }
}
