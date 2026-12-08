using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ksd.Abstractions;

namespace Ksd.Application
{
    /// <summary>
    /// P0-01 source-model protection check (MDP §3 P0-01; FD-04 T19 / C05-01 / I01),
    /// corrected per PM review #4.
    ///
    /// Phases:
    ///   A. Pre-conditions (no API call): absolute declared fixture path; canonical file identity;
    ///      exactly ONE running ETABS instance with complete identity (PID + start time + path), or - Batch 11A-C1 -
    ///      the operator-selected process (--etabs-pid) running with complete identity; other instances are then
    ///      neither attached nor tracked;
    ///      fixture SHA-256.
    ///   B. Read-only API session: attach → identify → identity gate (same physical file) →
    ///      lock gate (fixture must be locked/analysed) → identify again. Detach ALWAYS runs.
    ///   C. Post-observation ALWAYS runs: fixture SHA-256 and process identities, even after a
    ///      failure, so that evidence is complete and the first failure is preserved.
    ///
    /// Verdict precedence: FAIL (a demonstrated change) &gt; BLOCKED (gate not satisfied or evidence
    /// missing) &gt; PASS. The first blocking reason is kept as <see cref="SourceProtectionReport.PrimaryReason"/>.
    ///
    /// CLAIM SCOPE (finding 5): PASS means the fixture FILE is byte-identical, the SELECTED metadata
    /// (path, lock, units, version) is identical, and the attached ETABS process kept its identity.
    /// It does NOT prove that the in-memory model is unchanged, nor that analysis results are available.
    /// </summary>
    public sealed class SourceProtectionCheck
    {
        public const string ClaimScope =
            "PASS covers: fixture file SHA-256 and length unchanged; selected metadata (model path, lock state, " +
            "present units, program version) unchanged across two reads; the single attached ETABS process kept " +
            "its identity (PID, start time, executable path). NOT covered: full in-memory model state; " +
            "availability of analysis results; behaviour of API members other than those exercised.";

        public const string ResultsAvailabilityStatus =
            "NOT VERIFIED in P0-01: a locked model indicates an analysis was run, not that results are " +
            "readable. Result availability is a P0-02 check (read a result table without changing output selections).";

        private readonly ISourceReader _reader;
        private readonly IFileFingerprinter _fingerprinter;
        private readonly IProcessObserver _processes;
        private readonly IFileIdentityResolver _identity;
        private readonly int? _selectedPid;

        /// <param name="selectedProcessId">Batch 11A-C1: the ETABS process the operator selected (e.g. --etabs-pid), the same PID the
        /// reader attaches to. Null: exactly one running instance is required (several are refused as ambiguous).</param>
        public SourceProtectionCheck(ISourceReader reader, IFileFingerprinter fingerprinter,
            IProcessObserver processes, IFileIdentityResolver identity, int? selectedProcessId = null)
        {
            _selectedPid = selectedProcessId;
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));
            _fingerprinter = fingerprinter ?? throw new ArgumentNullException(nameof(fingerprinter));
            _processes = processes ?? throw new ArgumentNullException(nameof(processes));
            _identity = identity ?? throw new ArgumentNullException(nameof(identity));
        }

        public SourceProtectionReport Run(string declaredFixturePath) => Run(declaredFixturePath, null);

        /// <summary>EV-04C-I02: a session step reason starting with this marker is a demonstrated FAIL (e.g. output selection not restored), not a BLOCKED.</summary>
        public const string FailMarker = "[FAIL] ";

        /// <summary>
        /// Same protected session with an additional read-only step (Batch 06 reaction extraction) executed after the
        /// identity and lock gates and before the second identify, so any side effect of the read shows up in the
        /// metadata comparison and the file hash. The step returns a blocking reason, or null on success.
        /// </summary>
        public SourceProtectionReport Run(string declaredFixturePath, Func<ISourceReader, List<string>, string?>? duringSession)
        {
            var r = new SourceProtectionReport(declaredFixturePath, _reader.AdapterDescription);
            var log = new List<string>();
            string? blocked = null;                       // first blocking reason (primary)
            string? stepFailure = null;                   // EV-04C-I02: demonstrated failure reported by the session step
            void Block(string reason) { if (blocked == null) blocked = reason; log.Add("BLOCKED: " + reason); }

            // ---------------- Phase A: pre-conditions (no API call) ----------------
            bool pathOk = !string.IsNullOrWhiteSpace(declaredFixturePath) && IsAbsolute(declaredFixturePath);
            if (!pathOk)
                Block("Declared fixture path must be an absolute, fully qualified path; refusing to attach.");

            if (pathOk)
            {
                var declared = Observe(() => _identity.Resolve(declaredFixturePath), "file-identity");
                if (declared.IsSuccess) { r.DeclaredIdentity = declared.Value; log.Add($"Declared fixture identity: {Describe(declared.Value!)}"); }
                else Block("Declared fixture identity could not be resolved: " + declared);
            }

            ProcessObservation? selected = null;          // the process whose identity is tracked
            var before = ObserveProcesses(_processes, log, "before", out var procErrBefore);
            r.ProcessesBefore = before ?? Array.Empty<ProcessObservation>();
            if (before != null)
                log.Add($"ETABS processes before: {r.ProcessesBefore.Count} [{string.Join("; ", r.ProcessesBefore.Select(p => p.IdentityKey))}]");
            if (before == null)
                Block(procErrBefore + "; ownership cannot be proven.");
            else if (r.ProcessesBefore.Count == 0)
                Block("No running ETABS instance. Start ETABS manually and open the disposable fixture.");
            else if (_selectedPid is int spid)
            {
                var sel = r.ProcessesBefore.FirstOrDefault(p => p.ProcessId == spid);
                if (sel == null)
                    Block($"The selected ETABS process (PID {spid}) is not running; running ETABS PIDs: {string.Join(", ", r.ProcessesBefore.Select(p => p.ProcessId))}.");
                else if (!sel.IdentityComplete)
                    Block($"Selected ETABS process (PID {spid}) identity incomplete (start time or executable path unreadable); ownership cannot be proven.");
                else
                {
                    selected = sel;
                    log.Add($"Operator-selected ETABS process: {sel.IdentityKey}" + (r.ProcessesBefore.Count > 1
                        ? $"; {r.ProcessesBefore.Count - 1} other instance(s) running, not attached and not tracked."
                        : "."));
                }
            }
            else if (r.ProcessesBefore.Count > 1)
                Block($"{r.ProcessesBefore.Count} ETABS instances are running; the API attach target is ambiguous. Close all but the fixture instance, or select one by PID (--etabs-pid). Running ETABS PIDs: {string.Join(", ", r.ProcessesBefore.Select(p => p.ProcessId))}.");
            else if (!r.ProcessesBefore[0].IdentityComplete)
                Block("ETABS process identity incomplete (start time or executable path unreadable); ownership cannot be proven.");
            else
                selected = r.ProcessesBefore[0];

            if (r.DeclaredIdentity != null)
            {
                var fp = Observe(() => _fingerprinter.Fingerprint(declaredFixturePath), "fixture");
                if (fp.IsSuccess) { r.FingerprintBefore = fp.Value; log.Add($"Fixture SHA-256 before: {fp.Value!.Sha256}"); }
                else Block("Fixture fingerprint (before) failed: " + fp);
            }

            // ---------------- Phase B: read-only API session ----------------
            if (blocked == null)
            {
                r.AttachAttempted = true;
                try
                {
                    var attach = _reader.AttachToRunningInstance();
                    r.AttachResult = attach.ToString();
                    // Batch 11A-C1: re-read after the attach so the evidence names the attach method and identity check.
                    try { r.Adapter = _reader.AdapterDescription; log.Add("Adapter after attach: " + r.Adapter); }
                    catch (Exception ex) { log.Add($"WARNING: adapter description unreadable after attach ({ex.GetType().Name})."); }
                    if (!attach.IsSuccess) Block("Attach to running instance failed: " + attach);

                    if (blocked == null)
                    {
                        var id1 = _reader.Identify();
                        if (!id1.IsSuccess) Block("Identify failed: " + id1);
                        else r.IdentityBefore = id1.Value;
                    }

                    if (blocked == null)
                    {
                        // Identity gate: same physical file as the declared fixture.
                        var modelPath = r.IdentityBefore!.ModelPath;
                        if (string.IsNullOrWhiteSpace(modelPath) || !IsAbsolute(modelPath!))
                            Block($"Attached model has no absolute file path ('{modelPath ?? "<unsaved>"}'); cannot prove it is the fixture. Aborted without further API calls.");
                        else
                        {
                            var mid = Observe(() => _identity.Resolve(modelPath!), "file-identity");
                            if (!mid.IsSuccess)
                                Block("Attached model identity could not be resolved: " + mid + ". Aborted without further API calls.");
                            else
                            {
                                r.ModelIdentity = mid.Value;
                                log.Add($"Attached model identity: {Describe(mid.Value!)}");
                                if (mid.Value!.HasFileId != r.DeclaredIdentity!.HasFileId)
                                    Block($"Identity methods differ (declared: {r.DeclaredIdentity.Method}; model: {mid.Value.Method}); identity cannot be proven. Aborted without further API calls.");
                                else if (!mid.Value.SameFileAs(r.DeclaredIdentity))
                                    Block($"Attached model '{modelPath}' is not the declared fixture '{declaredFixturePath}'. Aborted without further API calls.");
                            }
                        }
                    }

                    if (blocked == null)
                    {
                        // Lock gate (finding 1): the P0-01 fixture must be analysed, i.e. locked.
                        if (r.IdentityBefore!.IsLocked == null)
                            Block("Fixture lock state unknown; the gate requires a locked (analysed) fixture.");
                        else if (r.IdentityBefore.IsLocked == false)
                            Block("Fixture is not locked (not analysed); the P0-01 gate requires a locked, analysed fixture. Lock state was recorded, not changed.");
                    }

                    if (blocked == null && duringSession != null)
                    {
                        var why = duringSession(_reader, log);
                        if (why != null && why.StartsWith(FailMarker, StringComparison.Ordinal)) { stepFailure = why.Substring(FailMarker.Length); log.Add("FAIL: " + stepFailure); }
                        else if (why != null) Block(why);
                    }

                    if (blocked == null)
                    {
                        // Second read: any side effect of reading shows up as a metadata change.
                        var id2 = _reader.Identify();
                        if (!id2.IsSuccess) Block("Second identify failed: " + id2);
                        else r.IdentityAfter = id2.Value;
                    }
                }
                catch (Exception ex)
                {
                    Block($"Unexpected {ex.GetType().Name} during the API session: {ex.Message}");
                }
                finally
                {
                    try { _reader.Detach(); log.Add("Detached (references released; ETABS and the model left open)."); }
                    catch (Exception ex) { log.Add($"WARNING: Detach raised {ex.GetType().Name}: {ex.Message}"); r.SecondaryFindings.Add("Detach raised an exception; COM release state unknown."); }
                }
            }

            // ---------------- Phase C: post-observation (always) ----------------
            if (r.DeclaredIdentity != null)
            {
                var fp = Observe(() => _fingerprinter.Fingerprint(declaredFixturePath), "fixture");
                if (fp.IsSuccess) { r.FingerprintAfter = fp.Value; log.Add($"Fixture SHA-256 after:  {fp.Value!.Sha256}"); }
                else log.Add("Fixture fingerprint (after) failed: " + fp);
            }
            var after = ObserveProcesses(_processes, log, "after", out var procErrAfter);
            r.ProcessesAfter = after ?? Array.Empty<ProcessObservation>();
            if (after != null)
                log.Add($"ETABS processes after: {r.ProcessesAfter.Count} [{string.Join("; ", r.ProcessesAfter.Select(p => p.IdentityKey))}]");
            else
                r.MissingEvidence.Add("ETABS process observation (after)");

            // ---------------- Evaluation ----------------
            var failures = new List<string>();
            if (stepFailure != null) failures.Add(stepFailure);

            if (r.FingerprintBefore != null && r.FingerprintAfter != null && !r.FingerprintBefore.ContentEquals(r.FingerprintAfter))
                failures.Add("Fixture file content changed (SHA-256 or length differs).");

            if (r.IdentityBefore != null && r.IdentityAfter != null)
            {
                var stateAfter = r.IdentityAfter.ProtectedState().ToDictionary(p => p.Field, p => p.Value);
                foreach (var (field, valueBefore) in r.IdentityBefore.ProtectedState())
                    if (!string.Equals(valueBefore, stateAfter[field], StringComparison.Ordinal))
                        failures.Add($"Selected metadata '{field}' changed: '{valueBefore}' -> '{stateAfter[field]}'.");
            }

            // Process identity (finding 6): PID + start time + path.
            if (before != null && after != null && selected != null)
            {
                var attachedKey = selected.IdentityKey;
                var beforeKeys = new HashSet<string>(r.ProcessesBefore.Select(p => p.IdentityKey));
                var afterKeys = new HashSet<string>(r.ProcessesAfter.Select(p => p.IdentityKey));
                if (!afterKeys.Contains(attachedKey))
                    failures.Add($"The ETABS instance present at start ({attachedKey}) is no longer running with the same identity (terminated or restarted). KSD must never terminate or restart ETABS.");
                var others = afterKeys.Where(k => k != attachedKey && !beforeKeys.Contains(k)).ToArray();
                if (others.Length > 0)
                    r.SecondaryFindings.Add($"Other ETABS process(es) appeared during the check ({string.Join("; ", others)}); the environment was not controlled. Rerun with a single instance.");
            }

            // Evidence completeness (finding 2): name what is missing; never claim PASS without it.
            if (before == null) r.MissingEvidence.Insert(0, "ETABS process observation (before)");
            if (r.DeclaredIdentity == null) r.MissingEvidence.Add("declared fixture identity");
            if (r.FingerprintBefore == null) r.MissingEvidence.Add("fixture SHA-256 before");
            if (r.FingerprintAfter == null) r.MissingEvidence.Add("fixture SHA-256 after");
            if (r.IdentityBefore == null) r.MissingEvidence.Add("model identity (first read)");
            if (r.ModelIdentity == null) r.MissingEvidence.Add("attached model file identity");
            if (r.IdentityAfter == null) r.MissingEvidence.Add("model identity (second read)");

            r.ResultsAvailability = ResultsAvailabilityStatus;

            Verdict verdict;
            if (failures.Count > 0) verdict = Verdict.Fail;
            else if (blocked != null || r.MissingEvidence.Count > 0 || r.SecondaryFindings.Count > 0) verdict = Verdict.Blocked;
            else verdict = Verdict.Pass;

            r.PrimaryReason = failures.Count > 0 ? failures[0] : blocked;
            // Keep the original blocking reason visible when a later demonstrated change escalates to FAIL.
            if (failures.Count > 0 && blocked != null) r.SecondaryFindings.Insert(0, "Earlier blocking reason: " + blocked);
            foreach (var f in failures.Skip(1)) r.SecondaryFindings.Add(f);

            string summary = verdict switch
            {
                Verdict.Pass => "Fixture file unchanged; selected metadata unchanged; attached ETABS process identity unchanged. " + ClaimScope,
                Verdict.Fail => r.PrimaryReason!,
                _ => r.PrimaryReason ?? (r.MissingEvidence.Count > 0
                    ? "Evidence incomplete: " + string.Join(", ", r.MissingEvidence)
                    : string.Join(" ", r.SecondaryFindings)),
            };
            return r.Finish(verdict, summary, log);
        }

        /// <summary>
        /// Runs an observation port call; any exception becomes a typed failure so that it is recorded
        /// as missing evidence instead of escaping the check (batch-01 QA).
        /// </summary>
        private static OperationResult<T> Observe<T>(Func<OperationResult<T>> call, string scope)
        {
            try { return call(); }
            catch (Exception ex) { return OperationResult<T>.Failure($"{ex.GetType().Name}: {ex.Message}", scope); }
        }

        private static IReadOnlyList<ProcessObservation>? ObserveProcesses(IProcessObserver o, List<string> log, string when, out string? error)
        {
            error = null;
            try { return o.FindProgramProcesses(); }
            catch (Exception ex)
            {
                error = $"Process observation ({when}) raised {ex.GetType().Name}: {ex.Message}";
                log.Add(error);
                return null;
            }
        }

        internal static bool IsAbsolute(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            var p = path.Trim();
            // Windows drive-qualified (C:\ or C:/) or UNC (\\server\share) - and POSIX absolute for tests.
            bool winDrive = p.Length >= 3 && char.IsLetter(p[0]) && p[1] == ':' && (p[2] == '\\' || p[2] == '/');
            bool unc = p.StartsWith(@"\\", StringComparison.Ordinal) || p.StartsWith("//", StringComparison.Ordinal);
            bool posix = p.StartsWith("/", StringComparison.Ordinal) && Path.DirectorySeparatorChar == '/';
            return winDrive || unc || posix;
        }

        private static string Describe(FileIdentity id) =>
            $"{id.CanonicalPath} [{id.Method}{(id.HasFileId ? $" vol={id.VolumeSerial} idx={id.FileIndex}" : "")}]";
    }

    public sealed class SourceProtectionReport
    {
        public SourceProtectionReport(string declaredFixturePath, string adapter)
        {
            DeclaredFixturePath = declaredFixturePath;
            Adapter = adapter;
        }

        public string DeclaredFixturePath { get; }
        public string Adapter { get; internal set; }
        public FileIdentity? DeclaredIdentity { get; set; }
        public FileIdentity? ModelIdentity { get; set; }
        public IReadOnlyList<ProcessObservation> ProcessesBefore { get; set; } = Array.Empty<ProcessObservation>();
        public IReadOnlyList<ProcessObservation> ProcessesAfter { get; set; } = Array.Empty<ProcessObservation>();
        public FileFingerprint? FingerprintBefore { get; set; }
        public FileFingerprint? FingerprintAfter { get; set; }
        public SourceIdentity? IdentityBefore { get; set; }
        public SourceIdentity? IdentityAfter { get; set; }
        public bool AttachAttempted { get; set; }
        public string? AttachResult { get; set; }
        public string? PrimaryReason { get; set; }
        public List<string> SecondaryFindings { get; } = new List<string>();
        public List<string> MissingEvidence { get; } = new List<string>();
        public string ResultsAvailability { get; set; } = "";
        public string ClaimScope => SourceProtectionCheck.ClaimScope;
        public Verdict Verdict { get; private set; } = Verdict.NotRun;
        public string Summary { get; private set; } = "";
        public IReadOnlyList<string> Log { get; private set; } = Array.Empty<string>();

        internal SourceProtectionReport Finish(Verdict verdict, string summary, List<string> log)
        {
            Verdict = verdict;
            Summary = summary;
            Log = log.ToArray();   // snapshot taken after detach and post-observation
            return this;
        }
    }
}
