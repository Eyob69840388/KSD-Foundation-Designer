using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Ksd.Domain.Checks
{
    /// <summary>
    /// One traceable intermediate value for hand-calculation reports (FD-01 SRS-12; FD-02 §3 TraceNode):
    /// symbol, value (full precision), unit, the expression or substitution used, and the clause/source.
    /// </summary>
    public sealed class TraceEntry
    {
        public TraceEntry(string symbol, double value, string unit, string expression, string source)
        {
            if (string.IsNullOrWhiteSpace(symbol)) throw new ArgumentException("Symbol required.", nameof(symbol));
            if (double.IsNaN(value) || double.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value), $"Trace value '{symbol}' must be finite.");
            Symbol = symbol; Value = value; Unit = unit ?? ""; Expression = expression ?? ""; Source = source ?? "";
        }

        public string Symbol { get; }
        public double Value { get; }
        public string Unit { get; }
        public string Expression { get; }
        public string Source { get; }

        public override string ToString() =>
            $"{Symbol} = {Value.ToString("R", CultureInfo.InvariantCulture)} {Unit}  [{Expression}] ({Source})";
    }

    /// <summary>
    /// A computed engineering check with its trace, governing load case and governing location, ready for
    /// gating and persistence. The CheckResult status is the COMPUTED status; the stored status is gated.
    /// </summary>
    public sealed class CalculationRecord
    {
        public CalculationRecord(CheckResult result, string loadCaseId, string location, IEnumerable<TraceEntry> trace)
        {
            Result = result ?? throw new ArgumentNullException(nameof(result));
            if (string.IsNullOrWhiteSpace(loadCaseId)) throw new ArgumentException("Load case ID required.", nameof(loadCaseId));
            LoadCaseId = loadCaseId;
            Location = location ?? "";
            Trace = (trace ?? throw new ArgumentNullException(nameof(trace))).ToArray();
        }

        public CheckResult Result { get; }
        public string LoadCaseId { get; }
        public string Location { get; }
        public IReadOnlyList<TraceEntry> Trace { get; }

        public double Value(string symbol) =>
            Trace.FirstOrDefault(t => t.Symbol == symbol)?.Value ?? throw new KeyNotFoundException($"No trace entry '{symbol}'.");

        /// <summary>Deterministic JSON array of trace entries (stored with the result).</summary>
        public string TraceJson()
        {
            var sb = new StringBuilder("[");
            for (int i = 0; i < Trace.Count; i++)
            {
                var t = Trace[i];
                if (i > 0) sb.Append(',');
                sb.Append("{\"symbol\":").Append(Q(t.Symbol))
                  .Append(",\"value\":").Append(t.Value.ToString("R", CultureInfo.InvariantCulture))
                  .Append(",\"unit\":").Append(Q(t.Unit))
                  .Append(",\"expression\":").Append(Q(t.Expression))
                  .Append(",\"source\":").Append(Q(t.Source)).Append('}');
            }
            return sb.Append(']').ToString();
        }

        private static string Q(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (var c in s)
            {
                if (c == '"') sb.Append("\\\"");
                else if (c == '\\') sb.Append("\\\\");
                else if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            return sb.Append('"').ToString();
        }
    }

    /// <summary>
    /// A multi-location / multi-combination check: every evaluated record (sections, faces, edges, load cases)
    /// with the same check ID, and the governing record chosen deterministically: worst computed status
    /// (BLOCKED, FAIL, NOT VERIFIED, then others), then highest utilization, then first in input order.
    /// </summary>
    public sealed class CalculationSet
    {
        public CalculationSet(IEnumerable<CalculationRecord> details)
        {
            if (details == null) throw new ArgumentNullException(nameof(details));
            Details = details.ToArray();
            if (Details.Count == 0) throw new ArgumentException("At least one record required.", nameof(details));
            if (Details.Any(d => d == null)) throw new ArgumentNullException(nameof(details), "Null record.");
            CheckId = Details[0].Result.CheckId;
            if (Details.Any(d => d.Result.CheckId != CheckId)) throw new ArgumentException("All records must share one check ID.", nameof(details));
            Governing = Details.Select((d, i) => (d, i))
                .OrderBy(t => Rank(t.d.Result.Status)).ThenByDescending(t => t.d.Result.Utilization?.Value ?? -1).ThenBy(t => t.i).First().d;
        }

        public string CheckId { get; }
        public IReadOnlyList<CalculationRecord> Details { get; }
        public CalculationRecord Governing { get; }

        public static int Rank(CheckStatus s) => s == CheckStatus.Blocked ? 0 : s == CheckStatus.Fail ? 1 : s == CheckStatus.NotVerified ? 2 : 3;
    }
}

