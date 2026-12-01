using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Abstractions;

namespace Ksd.Application
{
    /// <summary>
    /// P0-01 source-model protection check (MDP §3 P0-01; FD-04 T19 / C05-01 / I01).
    ///
    /// Sequence: observe processes → fingerprint fixture → attach → identify (twice) →
    /// detach → fingerprint fixture → observe processes → compare.
    /// The check performs no write of any kind. It aborts (BLOCKED) when the attached
    /// model is not the declared disposable fixture, so that a real project is never touched.
    /// </summary>
    public sealed class SourceProtectionCheck
    {
        private readonly ISourceReader _reader;
        private readonly IFileFingerprinter _fingerprinter;
        private readonly IProcessObserver _processes;

        public SourceProtectionCheck(ISourceReader reader, IFileFingerprinter fingerprinter, IProcessObserver processes)
        {
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));
            _fingerprinter = fingerprinter ?? throw new ArgumentNullException(nameof(fingerprinter));
            _processes = processes ?? throw new ArgumentNullException(nameof(processes));
        }

        public SourceProtectionReport Run(string declaredFixturePath)
        {
            var log = new List<string>();
            var report = new SourceProtectionReport(declaredFixturePath, _reader.AdapterDescription);

            if (string.IsNullOrWhiteSpace(declaredFixturePath))
                return report.Finish(Verdict.Blocked, "No disposable fixture path declared; refusing to attach.", log);

            report.ProcessesBefore = _processes.FindProgramProcesses();
            log.Add($"Program processes before: {report.ProcessesBefore.Count}");

            var before = _fingerprinter.Fingerprint(declaredFixturePath);
            if (!before.IsSuccess)
                return report.Finish(Verdict.Blocked, "Fixture fingerprint (before) failed: " + before, log);
            report.FingerprintBefore = before.Value;
            log.Add($"Fixture SHA-256 before: {before.Value!.Sha256}");

            var attach = _reader.AttachToRunningInstance();
            report.AttachResult = attach.ToString();
            if (!attach.IsSuccess)
                return report.Finish(Verdict.Blocked, "Attach to running instance failed: " + attach, log);

            try
            {
                var id1 = _reader.Identify();
                if (!id1.IsSuccess)
                    return report.Finish(Verdict.Blocked, "Identify failed: " + id1, log);
                report.IdentityBefore = id1.Value;

                // Identity gate: the attached model must be the declared fixture. Abort otherwise.
                if (!SamePath(id1.Value!.ModelPath, declaredFixturePath))
                    return report.Finish(Verdict.Blocked,
                        $"Attached model '{id1.Value.ModelPath ?? "<unsaved>"}' is not the declared fixture '{declaredFixturePath}'. Aborted without further API calls.",
                        log);

                if (id1.Value.IsLocked != true)
                    log.Add("WARNING: fixture is not locked; P0-01 expects an analysed (locked) fixture. Analysis state recorded, not changed.");

                // Second read: any API side effect of reading would show up here.
                var id2 = _reader.Identify();
                if (!id2.IsSuccess)
                    return report.Finish(Verdict.Blocked, "Second identify failed: " + id2, log);
                report.IdentityAfter = id2.Value;
            }
            finally
            {
                _reader.Detach();
                log.Add("Detached (program and model left open).");
            }

            var after = _fingerprinter.Fingerprint(declaredFixturePath);
            if (!after.IsSuccess)
                return report.Finish(Verdict.Blocked, "Fixture fingerprint (after) failed: " + after, log);
            report.FingerprintAfter = after.Value;
            log.Add($"Fixture SHA-256 after:  {after.Value!.Sha256}");

            report.ProcessesAfter = _processes.FindProgramProcesses();
            log.Add($"Program processes after: {report.ProcessesAfter.Count}");

            var failures = new List<string>();
            if (!report.FingerprintBefore!.ContentEquals(report.FingerprintAfter!))
                failures.Add("Fixture file content changed (SHA-256 or length differs).");

            foreach (var (field, valueBefore) in report.IdentityBefore!.ProtectedState())
            {
                var valueAfter = report.IdentityAfter!.ProtectedState().First(p => p.Field == field).Value;
                if (!string.Equals(valueBefore, valueAfter, StringComparison.Ordinal))
                    failures.Add($"Protected state '{field}' changed: '{valueBefore}' -> '{valueAfter}'.");
            }

            var idsBefore = new HashSet<int>(report.ProcessesBefore.Select(p => p.ProcessId));
            var idsAfter = new HashSet<int>(report.ProcessesAfter.Select(p => p.ProcessId));
            if (!idsBefore.SetEquals(idsAfter))
                failures.Add($"Program process set changed (before: {string.Join(",", idsBefore)}; after: {string.Join(",", idsAfter)}). KSD must neither start nor terminate ETABS.");

            return failures.Count == 0
                ? report.Finish(Verdict.Pass, "Source fixture unchanged; protected state identical; process set unchanged.", log)
                : report.Finish(Verdict.Fail, string.Join(" ", failures), log);
        }

        internal static bool SamePath(string? a, string? b)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;
            string Norm(string p) => p.Trim().Replace('/', '\\').TrimEnd('\\');
            // Windows file system semantics: case-insensitive.
            return string.Equals(Norm(a!), Norm(b!), StringComparison.OrdinalIgnoreCase);
        }
    }

    public sealed class SourceProtectionReport
    {
        public SourceProtectionReport(string declaredFixturePath, string adapter)
        {
            DeclaredFixturePath = declaredFixturePath;
            Adapter = adapter;
        }

        public string DeclaredFixturePath { get; }
        public string Adapter { get; }
        public IReadOnlyList<ProcessObservation> ProcessesBefore { get; set; } = Array.Empty<ProcessObservation>();
        public IReadOnlyList<ProcessObservation> ProcessesAfter { get; set; } = Array.Empty<ProcessObservation>();
        public FileFingerprint? FingerprintBefore { get; set; }
        public FileFingerprint? FingerprintAfter { get; set; }
        public SourceIdentity? IdentityBefore { get; set; }
        public SourceIdentity? IdentityAfter { get; set; }
        public string? AttachResult { get; set; }
        public Verdict Verdict { get; private set; } = Verdict.NotRun;
        public string Summary { get; private set; } = "";
        public IReadOnlyList<string> Log { get; private set; } = Array.Empty<string>();

        internal SourceProtectionReport Finish(Verdict verdict, string summary, List<string> log)
        {
            Verdict = verdict;
            Summary = summary;
            Log = log.ToArray();
            return this;
        }
    }
}
