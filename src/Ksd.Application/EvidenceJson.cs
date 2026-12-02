using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Ksd.Abstractions;

namespace Ksd.Application
{
    /// <summary>
    /// Dependency-free JSON serialisation of P0 evidence (works on net48 and net8 alike).
    /// Output is deterministic (fixed key order, invariant culture, round-trip doubles).
    /// </summary>
    public static class EvidenceJson
    {
        public static string Serialize(SourceProtectionReport r, IDictionary<string, string?> environment)
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            Prop(sb, 1, "session", Str("P0-01")); sb.Append(",\n");
            Prop(sb, 1, "verdict", Str(VerdictText(r.Verdict))); sb.Append(",\n");
            Prop(sb, 1, "summary", Str(r.Summary)); sb.Append(",\n");
            Prop(sb, 1, "declaredFixturePath", Str(r.DeclaredFixturePath)); sb.Append(",\n");
            Prop(sb, 1, "adapter", Str(r.Adapter)); sb.Append(",\n");
            Prop(sb, 1, "primaryReason", Str(r.PrimaryReason)); sb.Append(",\n");
            Prop(sb, 1, "secondaryFindings", Arr(r.SecondaryFindings)); sb.Append(",\n");
            Prop(sb, 1, "missingEvidence", Arr(r.MissingEvidence)); sb.Append(",\n");
            Prop(sb, 1, "claimScope", Str(r.ClaimScope)); sb.Append(",\n");
            Prop(sb, 1, "resultsAvailability", Str(r.ResultsAvailability)); sb.Append(",\n");
            Prop(sb, 1, "attachAttempted", r.AttachAttempted ? "true" : "false"); sb.Append(",\n");
            Prop(sb, 1, "attachResult", Str(r.AttachResult)); sb.Append(",\n");
            Prop(sb, 1, "declaredIdentity", FileId(r.DeclaredIdentity)); sb.Append(",\n");
            Prop(sb, 1, "modelIdentity", FileId(r.ModelIdentity)); sb.Append(",\n");
            Prop(sb, 1, "environment", Obj(environment.OrderBy(k => k.Key, StringComparer.Ordinal)
                .Select(k => (k.Key, Str(k.Value))), 1)); sb.Append(",\n");
            Prop(sb, 1, "fingerprintBefore", Fp(r.FingerprintBefore)); sb.Append(",\n");
            Prop(sb, 1, "fingerprintAfter", Fp(r.FingerprintAfter)); sb.Append(",\n");
            Prop(sb, 1, "identityBefore", Id(r.IdentityBefore)); sb.Append(",\n");
            Prop(sb, 1, "identityAfter", Id(r.IdentityAfter)); sb.Append(",\n");
            Prop(sb, 1, "processesBefore", Procs(r.ProcessesBefore)); sb.Append(",\n");
            Prop(sb, 1, "processesAfter", Procs(r.ProcessesAfter)); sb.Append(",\n");
            Prop(sb, 1, "log", "[" + string.Join(", ", r.Log.Select(Str)) + "]"); sb.Append("\n}\n");
            return sb.ToString();
        }

        public static string VerdictText(Verdict v) => v switch
        {
            Verdict.Pass => "PASS",
            Verdict.Fail => "FAIL",
            Verdict.Blocked => "BLOCKED",
            Verdict.NotRun => "NOT RUN",
            Verdict.NotApplicable => "NOT APPLICABLE",
            _ => throw new ArgumentOutOfRangeException(nameof(v)),
        };

        private static string Arr(IEnumerable<string> items) => "[" + string.Join(", ", items.Select(Str)) + "]";

        private static string FileId(FileIdentity? f) => f == null ? "null" : Obj(new[]
        {
            ("declaredPath", Str(f.DeclaredPath)), ("canonicalPath", Str(f.CanonicalPath)), ("method", Str(f.Method)),
            ("volumeSerial", Str(f.VolumeSerial)), ("fileIndex", Str(f.FileIndex)),
        }, 1);

        private static string Fp(FileFingerprint? f) => f == null ? "null" : Obj(new[]
        {
            ("path", Str(f.Path)), ("length", f.Length.ToString(CultureInfo.InvariantCulture)),
            ("sha256", Str(f.Sha256)), ("lastWriteUtc", Str(f.LastWriteUtc.ToString("o", CultureInfo.InvariantCulture))),
        }, 1);

        private static string Id(SourceIdentity? i) => i == null ? "null" : Obj(new[]
        {
            ("programName", Str(i.ProgramName)), ("programVersion", Str(i.ProgramVersion)),
            ("versionNumber", i.VersionNumber.HasValue ? i.VersionNumber.Value.ToString("R", CultureInfo.InvariantCulture) : "null"),
            ("modelPath", Str(i.ModelPath)), ("isLocked", i.IsLocked.HasValue ? (i.IsLocked.Value ? "true" : "false") : "null"),
            ("presentUnits", Str(i.PresentUnits)), ("capturedUtc", Str(i.CapturedUtc.ToString("o", CultureInfo.InvariantCulture))),
            ("notes", "[" + string.Join(", ", i.Notes.Select(Str)) + "]"),
        }, 1);

        private static string Procs(IReadOnlyList<ProcessObservation> ps) =>
            "[" + string.Join(", ", ps.Select(p => Obj(new[]
            {
                ("processId", p.ProcessId.ToString(CultureInfo.InvariantCulture)), ("name", Str(p.Name)),
                ("identityKey", Str(p.IdentityKey)), ("identityComplete", p.IdentityComplete ? "true" : "false"),
                ("executablePath", Str(p.ExecutablePath)),
                ("startTimeUtc", p.StartTimeUtc.HasValue ? Str(p.StartTimeUtc.Value.ToString("o", CultureInfo.InvariantCulture)) : "null"),
            }, 0, inline: true))) + "]";

        private static void Prop(StringBuilder sb, int indent, string key, string json) =>
            sb.Append(new string(' ', indent * 2)).Append(Str(key)).Append(": ").Append(json);

        private static string Obj(IEnumerable<(string Key, string Json)> props, int indent, bool inline = false)
        {
            if (inline) return "{" + string.Join(", ", props.Select(p => Str(p.Key) + ": " + p.Json)) + "}";
            var pad = new string(' ', (indent + 1) * 2);
            var items = props.Select(p => pad + Str(p.Key) + ": " + p.Json).ToArray();
            return items.Length == 0 ? "{}" : "{\n" + string.Join(",\n", items) + "\n" + new string(' ', indent * 2) + "}";
        }

        public static string Str(string? s)
        {
            if (s == null) return "null";
            var sb = new StringBuilder("\"");
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }
    }
}
