using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ksd.Abstractions;

namespace Ksd.Application
{
    /// <summary>Outcome of an isolated-copy extraction. A snapshot exists only when the verdict is PASS.</summary>
    public sealed class IsolatedCopyResult
    {
        public Verdict Verdict { get; internal set; } = Verdict.Blocked;
        /// <summary>Why the run is BLOCKED (null on PASS).</summary>
        public string? Reason { get; internal set; }
        /// <summary>True when the original model files changed during the run ("source changed" alarm, criterion I3).</summary>
        public bool SourceChanged { get; internal set; }
        /// <summary>AUD-R1-033: the second ETABS instance could not be started (refusal, error or time-out) in parallel mode; the engineer may
        /// choose the sequential mode.</summary>
        public bool SecondInstanceFailed { get; internal set; }
        public IsolatedRunRecord Run { get; } = new IsolatedRunRecord();
        /// <summary>R1-T3h: the run summary; a run that is not PASS starts with "No reactions imported: &lt;reason&gt;".</summary>
        public IReadOnlyList<string> Summary() => Run.Describe(Verdict == Verdict.Pass ? null : Reason ?? "the run was not completed");
        public List<string> Log { get; } = new List<string>();
        public ReactionSnapshot? Snapshot { get; internal set; }
        public string? SnapshotJson { get; internal set; }
        public string? SnapshotSha256 { get; internal set; }
        /// <summary>The per-run folder, if it could not be deleted (reported to the engineer, criterion I2); null otherwise.</summary>
        public string? UndeletedFolder { get; internal set; }
    }

    /// <summary>Options of one run.</summary>
    public sealed class IsolatedCopyOptions
    {
        public ExtractionMode Mode { get; set; } = ExtractionMode.Parallel;
        /// <summary>How the mode was chosen (the engineer's dialog answer), recorded in the import summary.</summary>
        public string ModeChoice { get; set; } = "parallel (default)";
        /// <summary>Load cases to read besides every combination (none by default).</summary>
        public IReadOnlyCollection<string>? Cases { get; set; }
        public TimeSpan StartTimeout { get; set; } = TimeSpan.FromMinutes(3);
        public TimeSpan CloseTimeout { get; set; } = TimeSpan.FromMinutes(1);
        /// <summary>Sequential mode: how long KSD waits for the engineer to close their ETABS.</summary>
        public TimeSpan SequentialWaitTimeout { get; set; } = TimeSpan.FromMinutes(10);
        public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(1);
        public CancellationToken Cancel { get; set; }
        /// <summary>Writes the snapshot (PASS only). A failure turns the run BLOCKED and nothing is imported (criterion F11).</summary>
        public Func<string, OperationResult<bool>>? WriteSnapshot { get; set; }
    }

    /// <summary>
    /// R1-CI4, option C (PM log 2026-12-29 19:10; steps 1 to 7 of the 19:15 entry; 19:20 addendum; 19:30 modes for AUD-R1-033), built
    /// against the auditor's frozen criteria (audit/r1/13-CI4-Frozen-References.md at 7343bb6).
    /// <list type="number">
    /// <item>Live session: read only, by the plug-in, through <see cref="ILiveModelReads"/> (G1, G2). This class receives only that data
    /// (<see cref="LiveSelection"/>) and has no handle on the live session at all.</item>
    /// <item>Sequential mode: wait until the engineer has closed their ETABS (never closed by KSD).</item>
    /// <item>Copy every <c>&lt;name&gt;.*</c> file into a new per-run folder; hash every original and every copy (C1 to C4).</item>
    /// <item>Start a separate ETABS instance (time-out; failure lets the engineer choose sequential), open the copy, check its path is in
    /// the run folder before any other call (G3), require it locked and every case at run status 4 (R1, R2).</item>
    /// <item>Consistency of the selected points: name and coordinates within 1 mm, in metres (K1 to K8).</item>
    /// <item>Select all combinations (and any requested cases) for output on the copy only; read JointReact on the copy; re-read the copy's
    /// units and lock (K8).</item>
    /// <item>Always: ApplicationExit(false) with a time-out, else end the copy by its own PID (I1); delete the folder or report it (I2);
    /// re-hash the originals (I3). Warn below 2.5 GB free memory (M1). Record timings, size and the original hash (M2).</item>
    /// </list>
    /// Every failure ends BLOCKED with a reason, after the same cleanup (I4).
    /// </summary>
    public sealed class IsolatedCopyExtraction
    {
        public const double MemoryWarningGb = 2.5;
        /// <summary>Largest coordinate difference between a live point and the copy's joint (m).</summary>
        public const double PointToleranceM = 0.001;
        /// <summary>R1-T3j ruling 2: ETABS's temporary model file, reported as the model path right after File > Save.</summary>
        public const string TempExtension = ".$et";
        public const string SaveAsEdb = "Save the model as .EDB (File > Save) and run the analysis, then import.";
        public const string SaveAndRerun = "Save the model and re-run the analysis in ETABS first, then select the points and import again.";
        public const string MemoryAdvice = "A second ETABS instance needs about 0.5 GB. Close other programs, or use the sequential mode (save and close your own ETABS while KSD reads the copy).";

        private readonly IModelFileStore _files;
        private readonly IFileFingerprinter _fingerprinter;
        private readonly IIsolatedEtabsLauncher _launcher;
        private readonly IMemoryProbe _memory;
        private readonly IEtabsProcesses _processes;
        private readonly Func<string> _runId;

        public IsolatedCopyExtraction(IModelFileStore files, IFileFingerprinter fingerprinter, IIsolatedEtabsLauncher launcher, IMemoryProbe memory,
            IEtabsProcesses processes, Func<string>? runId = null)
        {
            _files = files ?? throw new ArgumentNullException(nameof(files));
            _fingerprinter = fingerprinter ?? throw new ArgumentNullException(nameof(fingerprinter));
            _launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
            _memory = memory ?? throw new ArgumentNullException(nameof(memory));
            _processes = processes ?? throw new ArgumentNullException(nameof(processes));
            _runId = runId ?? (() => DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        }

        private sealed class Blocked : Exception { public Blocked(string reason) : base(reason) { } }

        public IsolatedCopyResult Run(LiveSelection live, IsolatedCopyOptions? options = null)
        {
            var o = options ?? new IsolatedCopyOptions();
            var res = new IsolatedCopyResult();
            var run = res.Run;
            var log = res.Log;
            var warnings = new List<string>();
            var total = Stopwatch.StartNew();
            IIsolatedEtabsSession? session = null;
            bool identified = false;   // AUD-R1-034: ApplicationExit and the forced end only when true
            string? folder = null;
            Dictionary<string, FileFingerprint>? before = null;
            ReactionSnapshot? snap = null;
            run.RunId = _runId();
            run.Mode = o.Mode; run.ModeChoice = o.ModeChoice ?? "";
            void Step() { if (o.Cancel.IsCancellationRequested) throw new Blocked("Cancelled by the engineer."); }
            try
            {
                if (string.IsNullOrWhiteSpace(run.RunId) || run.RunId.IndexOfAny(new[] { '/', '\\' }) >= 0 || run.RunId.Contains("..")) throw new Blocked("Invalid run id.");
                // ---- 1. live state (read by the plug-in), checked before anything is copied or started
                if (live == null) throw new Blocked("No live selection from the ETABS plug-in. Select the support points in ETABS, then start KSD from the plug-in.");
                if (live.Errors.Count > 0) throw new Blocked("The plug-in could not read the live session: " + string.Join("; ", live.Errors) + ".");
                string original = live.ModelPath ?? "";
                // R1-T3j ruling 2: right after File > Save, ETABS reports its temporary file <name>.$et; KSD uses the saved <name>.EDB beside it
                // (checked below: it must exist and be saved at or after the .$et). The .$et is never opened or used as the model.
                string? tempReported = null;
                if (original.EndsWith(TempExtension, StringComparison.OrdinalIgnoreCase) && Path.IsPathRooted(original))
                {
                    tempReported = original;
                    original = Path.Combine(Path.GetDirectoryName(original) ?? "", Path.GetFileNameWithoutExtension(original) + ".EDB");
                }
                run.OriginalModelPath = original; run.LiveProcessId = live.LiveProcessId;
                if (original.Length == 0) throw new Blocked("The live model has no file name (never saved). " + SaveAndRerun);
                if (!Path.IsPathRooted(original) || !original.EndsWith(".edb", StringComparison.OrdinalIgnoreCase)) throw new Blocked($"The live model path is not an absolute .EDB path: {original}.");
                if (live.Points.Count == 0) throw new Blocked("No point is selected in ETABS: select the support points, then run the plug-in again.");
                var dup = live.Points.GroupBy(p => p.Name, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
                if (dup.Length > 0) throw new Blocked("Duplicate selected point names: " + string.Join(", ", dup) + ".");
                run.SelectedPoints = live.Points.Select(p => p.Name).ToArray();
                if (live.Locked != true) throw new Blocked("The live model is not locked (not analysed, or changed since the analysis). " + SaveAndRerun);
                var liveNotRun = live.CaseStatus.Where(c => !c.Finished).ToArray();
                if (liveNotRun.Length > 0) throw new Blocked("Live model: cases not finished: " + Cases(liveNotRun) + ". " + SaveAndRerun);
                double liveUnit = MetresPer(live.PresentUnits, "live session");
                log.Add($"Live session (read only by the plug-in): {original}; locked; units {live.PresentUnits}; {live.Points.Count} selected point(s): {string.Join(", ", run.SelectedPoints)}.");
                log.Add($"Mode: {o.Mode} ({run.ModeChoice}).");

                // ---- M1: memory before starting the copy instance (a warning only)
                run.FreeMemoryGbBefore = SafeMemory();
                if (run.FreeMemoryGbBefore is double free && free < MemoryWarningGb)
                {
                    run.MemoryWarning = true;
                    warnings.Add($"Free memory is {free.ToString("0.00", CultureInfo.InvariantCulture)} GB, below {MemoryWarningGb.ToString("0.0", CultureInfo.InvariantCulture)} GB. {MemoryAdvice}");
                }

                // ---- 19:30 sequential mode: the engineer saves and closes their own ETABS; KSD only waits (it never closes it)
                if (o.Mode == ExtractionMode.Sequential)
                {
                    var waited = Stopwatch.StartNew();
                    int open;
                    while ((open = _processes.CountInUserSession()) > 0)
                    {
                        Step();
                        if (waited.Elapsed >= o.SequentialWaitTimeout)
                            throw new Blocked($"Sequential mode: {open} ETABS window(s) of yours are still open after {o.SequentialWaitTimeout.TotalMinutes:0.#} min. Save and close your ETABS, then import again. KSD never closes it.");
                        if (o.Cancel.WaitHandle.WaitOne(o.PollInterval)) Step();
                    }
                    log.Add($"Sequential mode: no ETABS of yours is open (waited {waited.ElapsedMilliseconds} ms).");
                }
                Step();

                // ---- 2. the complete file set of the saved model, every file fingerprinted before anything else (C1, C2)
                var set = Ok(_files.ListModelFileSet(original), "Listing the model files");
                var edbInSet = set.FirstOrDefault(f => string.Equals(f, original, StringComparison.OrdinalIgnoreCase));
                if (edbInSet == null)
                    throw new Blocked(tempReported != null
                        ? $"ETABS reports the temporary file {tempReported}, and no saved model {Path.GetFileName(original)} is beside it. {SaveAsEdb}"
                        : $"The model file {original} was not found among its files. " + SaveAndRerun);
                if (tempReported != null) { original = edbInSet; run.OriginalModelPath = original; }   // the exact name on disk
                before = FingerprintAll(set);
                if (tempReported != null)
                {
                    var tempKey = Key(tempReported);
                    var edbTime = before[Key(original)].LastWriteUtc;
                    if (before.TryGetValue(tempKey, out var tempFp) && edbTime < tempFp.LastWriteUtc)
                        throw new Blocked($"ETABS reports the temporary file {tempReported}, which is newer than the saved model {Path.GetFileName(original)} ({tempFp.LastWriteUtc:u} > {edbTime:u}). {SaveAsEdb}");
                    log.Add($"The live session reports the temporary file {Path.GetFileName(tempReported)} (after File > Save); KSD uses the saved model {original}, saved {edbTime:u}{(before.ContainsKey(tempKey) ? $", not older than the .$et ({before[tempKey].LastWriteUtc:u})" : "")}.");
                }
                run.OriginalEdbSha256 = before[Key(original)].Sha256;
                var results = set.Where(IsResultFile).ToArray();
                // C5: advisory only, never the gate (the copy's lock state decides, C6)
                if (results.Length == 0)
                    warnings.Add("No analysis result files (.Y*) were found beside the model: it may not be analysed. The lock check on the copy decides.");
                else
                {
                    var edbTime = before[Key(original)].LastWriteUtc;
                    var newestResult = results.Max(f => before[Key(f)].LastWriteUtc);
                    if (edbTime > newestResult)
                        warnings.Add($"The .EDB was saved after its newest result file ({edbTime:u} > {newestResult:u}); the results may be out of date. The lock check on the copy decides.");
                }
                Step();

                var sw = Stopwatch.StartNew();
                folder = Ok(_files.CreateRunFolder(run.RunId), "Creating the per-run folder");
                long bytes = 0;
                foreach (var f in set) { Step(); bytes += Ok(_files.CopyInto(f, folder), "Copying " + Path.GetFileName(f)); }
                run.CopyMs = sw.ElapsedMilliseconds; run.FileCount = set.Count; run.FolderBytes = bytes;
                foreach (var f in set)   // C3: every copied file equals its original
                {
                    var c = Ok(_fingerprinter.Fingerprint(Path.Combine(folder, Path.GetFileName(f))), "Fingerprinting the copy of " + Path.GetFileName(f));
                    if (!string.Equals(c.Sha256, before[Key(f)].Sha256, StringComparison.OrdinalIgnoreCase) || c.Length != before[Key(f)].Length)
                        throw new Blocked($"The copy of {Path.GetFileName(f)} differs from the original (partial copy).");
                }
                string copy = Path.Combine(folder, Path.GetFileName(original));
                log.Add($"Copied {set.Count} files ({bytes.ToString("N0", CultureInfo.InvariantCulture)} bytes) to {folder} in {run.CopyMs} ms; every copy hash equals its original.");
                Step();

                // ---- 3. separate instance (with a time-out), positively identified as new (AUD-R1-034), then the copy and the G3 path check
                sw.Restart();
                var etabsBefore = EtabsIds("before the start");
                session = StartInstance(o, res);
                run.CopyInstanceStarted = true;
                run.CopyProcessId = session.ProcessId;
                string? notNew = PositivelyNew(session.ProcessId, live.LiveProcessId, etabsBefore);
                if (notNew != null) throw new Blocked(UnidentifiedMessage + " (" + notNew + ")");
                identified = true; run.CopyInstanceIdentified = true;
                log.Add($"Copy instance positively identified: new PID {session.ProcessId} (live PID {live.LiveProcessId}; it did not exist before the start).");
                Step();
                // AGENTS.md exception (PM log 20:10): OpenFile only for a path inside this run's own folder (checked again after opening, G3)
                if (!InsideFolder(copy, folder)) throw new Blocked($"The copy path {copy} is not inside this run's folder {folder}; nothing was opened.");
                Ok(session.OpenCopy(copy), "Opening the copy");
                run.OpenMs = sw.ElapsedMilliseconds;
                sw.Restart();
                var id = Ok(session.Identify(), "Identifying the copy");
                if (!InsideFolder(id.ModelPath, folder))
                    throw new Blocked($"The separate instance reports model '{id.ModelPath}', which is not inside this run's folder {folder}. Nothing was read or selected.");
                if (id.IsLocked != true) throw new Blocked("The copy opened unlocked: not analysed (a companion result file may be missing, or the results are out of date). " + SaveAndRerun);
                var status = Ok(session.ReadCaseStatus(), "Reading the case run status of the copy");
                var notRun = status.Where(c => !c.Finished).ToArray();
                if (notRun.Length > 0) throw new Blocked("Copy: cases not finished: " + Cases(notRun) + ". " + SaveAndRerun);
                double copyUnit = MetresPer(id.PresentUnits, "copy");
                Step();

                // ---- consistency of the selected points with the copy (K1 to K8): one bad point blocks the whole run
                var supports = Ok(session.ReadSupports(), "Reading the supports of the copy");
                var restrained = supports.Where(s => s.Restraints.Any(r => r)).ToDictionary(s => s.Name, StringComparer.Ordinal);
                var problems = new List<string>();
                var notSupports = new List<string>();   // R1-T3i (O-6): a free joint is a selection error, not a stale analysis
                foreach (var p in live.Points)
                {
                    if (!restrained.TryGetValue(p.Name, out var j)) { notSupports.Add($"Point {p.Name} is not a support: select support joints only."); continue; }
                    double dx = j.X * copyUnit - p.X * liveUnit, dy = j.Y * copyUnit - p.Y * liveUnit, dz = j.Z * copyUnit - p.Z * liveUnit;
                    if (Math.Abs(dx) > PointToleranceM + 1e-9 || Math.Abs(dy) > PointToleranceM + 1e-9 || Math.Abs(dz) > PointToleranceM + 1e-9)
                        problems.Add(string.Format(CultureInfo.InvariantCulture, "point {0} differs between the live session and the saved model by ΔX {1:0.#} mm, ΔY {2:0.#} mm, ΔZ {3:0.#} mm", p.Name, dx * 1000, dy * 1000, dz * 1000));
                }
                if (notSupports.Count > 0)
                    throw new Blocked(string.Join(" ", notSupports) + (problems.Count > 0 ? " Also, the selection does not match the saved model: " + string.Join("; ", problems) + ". " + SaveAndRerun : ""));
                if (problems.Count > 0) throw new Blocked("The selection does not match the saved model: " + string.Join("; ", problems) + ". " + SaveAndRerun);
                log.Add($"Consistency: {live.Points.Count} selected point(s) found in the copy within 1 mm.");
                Step();

                // ---- 4. selection for output and JointReact, on the verified copy only
                var combos = Ok(session.ReadCombinations(), "Reading the combinations of the copy");
                // R1-T3j ruling 1: R1 imports results of linear analyses only; mark every combination that contains a nonlinear case
                var caseTypes = Ok(session.ReadLoadCaseTypes(), "Reading the load case types of the copy");
                MarkLinearity(session, combos, caseTypes);
                var nonlinearCases = caseTypes.Where(c => c.Kind != SourceCaseKind.Linear).Select(c => $"{c.Name} ({c.RawType})").ToArray();
                log.Add(nonlinearCases.Length == 0 ? $"Load case types: all {caseTypes.Count} linear."
                    : $"Load case types: not linear (outside R1): {string.Join(", ", nonlinearCases)}. Combinations containing them: {string.Join(", ", combos.Where(c => c.LinearOnly == false).Select(c => c.Name).OrderBy(n => n, StringComparer.Ordinal).DefaultIfEmpty("none"))}.");
                var wantCases = (o.Cases ?? Array.Empty<string>()).Distinct(StringComparer.Ordinal).ToArray();
                var unknownCases = wantCases.Where(c => !status.Any(s => s.Name == c)).ToArray();
                if (unknownCases.Length > 0) throw new Blocked("Requested load cases not in the model: " + string.Join(", ", unknownCases) + ".");
                var wantCombos = combos.Select(c => c.Name).ToArray();
                if (wantCombos.Length == 0 && wantCases.Length == 0) throw new Blocked("The model has no load combinations to import.");
                Ok(session.SelectForOutput(wantCases, wantCombos), "Selecting the cases and combinations for output on the copy");
                var names = live.Points.Select(p => p.Name).ToArray();
                var rows = Ok(session.ReadReactions(names), "Reading joint reactions on the copy");
                var wanted = new HashSet<string>(wantCases.Concat(wantCombos), StringComparer.Ordinal);
                var kept = rows.Where(r => wanted.Contains(r.LoadCase) && names.Contains(r.SupportName)).ToArray();
                if (kept.Length == 0) throw new Blocked("The copy returned no reaction rows for the selected points.");
                var id2 = Ok(session.Identify(), "Re-reading the copy's identity");   // K8: units and lock unchanged by the run
                if (id2.PresentUnits != id.PresentUnits || id2.IsLocked != id.IsLocked)
                    throw new Blocked($"The copy's present units or lock state changed during the read ({id.PresentUnits}/{id.IsLocked} → {id2.PresentUnits}/{id2.IsLocked}).");
                run.ExtractMs = sw.ElapsedMilliseconds;
                Step();
                log.Add($"Read {kept.Length} reaction rows ({wantCombos.Length} combination(s), {wantCases.Length} case(s)) in {run.ExtractMs} ms.");
                var idOriginal = new SourceIdentity(id.ProgramName, id.ProgramVersion, id.VersionNumber, original, id.IsLocked, id.PresentUnits, id.CapturedUtc,
                    new[] { "Read from a disposable copy (isolated-copy method, run " + run.RunId + ")." });
                snap = new ReactionSnapshot(idOriginal, _launcher.Description, names.Select(n => restrained[n]).ToArray(), combos, kept, id.CapturedUtc)
                {
                    Origin = "live", FileBefore = before[Key(original)],
                };
            }
            catch (Blocked b) { res.Reason = b.Message; }
            catch (Exception ex) { res.Reason = $"Unexpected {ex.GetType().Name}: {ex.Message}"; }
            finally
            {
                // ---- 5. cleanup on every path: close without saving (I1), delete the folder (I2), verify the originals (I3)
                var sw = Stopwatch.StartNew();
                if (session != null && identified) CloseCopy(session, live!.LiveProcessId, o, res, warnings);
                else if (session != null)
                {
                    // AUD-R1-034: never exit or end an instance that could be the engineer's; release the references only
                    try { session.ReleaseWithoutExit(); } catch (Exception) { }
                    warnings.Add(UnidentifiedMessage + ".");
                }
                run.CloseMs = sw.ElapsedMilliseconds;
                if (folder != null)
                {
                    OperationResult<bool> del;
                    try { del = _files.DeleteFolder(folder); }
                    catch (Exception ex) { del = OperationResult<bool>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-cleanup"); }
                    run.TempFolderDeleted = del.IsSuccess;
                    if (!del.IsSuccess)
                    {
                        res.UndeletedFolder = folder;
                        string m = $"The temporary folder {folder} could not be deleted ({del.Diagnostic}). Delete it yourself; it holds only the disposable copy.";
                        warnings.Add(m); log.Add(m);
                    }
                }
                else run.TempFolderDeleted = true;   // nothing was created
                if (before != null)
                {
                    string? changed = VerifyOriginals(run.OriginalModelPath, before);
                    run.OriginalUnchanged = changed == null;
                    if (changed != null) { res.SourceChanged = true; res.Reason = "SOURCE CHANGED: " + changed + (res.Reason != null ? " (earlier: " + res.Reason + ")" : ""); }
                    else if (snap != null) snap.FileAfter = before[Key(run.OriginalModelPath)];
                }
                else run.OriginalUnchanged = true;   // nothing was read from disk; nothing to compare
                run.FreeMemoryGbAfter = SafeMemory();
                run.TotalMs = total.ElapsedMilliseconds;
                run.Warnings = warnings.ToArray();
            }

            if (res.Reason == null && snap != null && run.CopyClosedWithoutSaving && run.OriginalUnchanged)
            {
                snap.IsolatedRun = run;
                var json = ReactionSnapshotJson.Serialize(snap);
                OperationResult<bool> written;
                try { written = o.WriteSnapshot?.Invoke(json) ?? OperationResult<bool>.Success(true); }
                catch (Exception ex) { written = OperationResult<bool>.Failure($"{ex.GetType().Name}: {ex.Message}", "snapshot-write"); }
                if (written.IsSuccess)
                {
                    res.Verdict = Verdict.Pass;
                    res.Snapshot = snap; res.SnapshotJson = json; res.SnapshotSha256 = ReactionSnapshotJson.Sha256(json);
                }
                else res.Reason = "The snapshot could not be written (" + written.Diagnostic + "); nothing is imported.";
            }
            if (res.Verdict != Verdict.Pass)
            {
                res.Verdict = Verdict.Blocked;
                res.Reason ??= "The extraction did not complete.";
            }
            log.Add($"Verdict: {EvidenceJson.VerdictText(res.Verdict)}{(res.Reason != null ? " - " + res.Reason : "")}");
            return res;
        }

        /// <summary>
        /// R1-T3j: sets <see cref="SourceCombination.LinearOnly"/> for every combination, expanding nested combinations. A case that is not
        /// linear, a case of unknown type, an item that is neither a case nor a combination, a cycle, or items that cannot be read make the
        /// combination not importable (the safe side).
        /// </summary>
        private static void MarkLinearity(IIsolatedEtabsSession session, IReadOnlyList<SourceCombination> combos, IReadOnlyList<SourceLoadCase> cases)
        {
            var kind = cases.GroupBy(c => c.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            var byName = combos.ToDictionary(c => c.Name, StringComparer.Ordinal);
            var memo = new Dictionary<string, (List<string> Bad, List<string> Linear)>(StringComparer.Ordinal);
            (List<string> Bad, List<string> Linear) Expand(string combo, HashSet<string> path)
            {
                if (memo.TryGetValue(combo, out var done)) return done;
                var bad = new List<string>(); var lin = new List<string>();
                if (!path.Add(combo)) { bad.Add($"combination {combo} contains itself"); return (bad, lin); }
                OperationResult<IReadOnlyList<SourceComboItem>> items;
                try { items = session.ReadCombinationItems(combo); }
                catch (Exception ex) { items = OperationResult<IReadOnlyList<SourceComboItem>>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-combo-items"); }
                if (!items.IsSuccess || items.Value == null) bad.Add($"the cases of {combo} could not be read ({items.Diagnostic})");
                else if (items.Value.Count == 0) bad.Add($"{combo} has no cases");
                else foreach (var it in items.Value)
                {
                    if (it.IsCombination)
                    {
                        if (!byName.ContainsKey(it.Name)) { bad.Add($"nested combination {it.Name} is unknown"); continue; }
                        var sub = Expand(it.Name, path); bad.AddRange(sub.Bad); lin.AddRange(sub.Linear);
                    }
                    else if (!kind.TryGetValue(it.Name, out var c)) bad.Add($"{it.Name} (type not read)");
                    else if (c.Kind == SourceCaseKind.Nonlinear) bad.Add($"{c.Name} ({c.RawType})");
                    else if (c.Kind == SourceCaseKind.Unknown) bad.Add($"{c.Name} (type {c.RawType} not known to be linear)");
                    else lin.Add(c.Name);
                }
                path.Remove(combo);
                var r = (bad.Distinct().ToList(), lin.Distinct().ToList());
                memo[combo] = r;
                return r;
            }
            foreach (var c in combos)
            {
                var (bad, lin) = Expand(c.Name, new HashSet<string>(StringComparer.Ordinal));
                c.LinearOnly = bad.Count == 0;
                c.LinearityNote = bad.Count == 0 ? "linear cases: " + string.Join(", ", lin) : "nonlinear results are outside R1: " + string.Join("; ", bad);
            }
        }

        public const string UnidentifiedMessage = "Copy instance could not be identified; nothing was opened; close any extra ETABS yourself";

        private IReadOnlyCollection<int> EtabsIds(string when)
        {
            try { return _processes.EtabsProcessIds() ?? throw new Blocked($"The ETABS processes could not be listed {when}; nothing was started."); }
            catch (Blocked) { throw; }
            catch (Exception ex) { throw new Blocked($"The ETABS processes could not be listed {when} ({ex.GetType().Name}: {ex.Message}); nothing was started."); }
        }

        /// <summary>
        /// AUD-R1-034 (PM log 20:50): null when the started instance is positively identified as new: its PID is known, is not the live PID,
        /// did not exist before ApplicationStart, and is the only ETABS process that appeared. Otherwise why not.
        /// </summary>
        private string? PositivelyNew(int? pid, int? livePid, IReadOnlyCollection<int> before)
        {
            if (!pid.HasValue) return "its process ID is unknown";
            if (!livePid.HasValue) return "the live ETABS process ID is unknown, so the new instance cannot be told apart from it";
            if (pid == livePid) return $"it reports the live PID {pid}";
            if (before.Contains(pid.Value)) return $"PID {pid} already existed before the start";
            IReadOnlyCollection<int> after;
            try { after = _processes.EtabsProcessIds() ?? Array.Empty<int>(); }
            catch (Exception ex) { return $"the ETABS processes could not be listed after the start ({ex.GetType().Name})"; }
            var appeared = after.Except(before).ToArray();
            if (appeared.Length != 1 || appeared[0] != pid.Value)
                return $"the ETABS processes that appeared were [{string.Join(", ", appeared)}], not exactly PID {pid}";
            return null;
        }

        /// <summary>Starts the separate instance with a time-out. A late start after a time-out is released WITHOUT exit (it is not identified).</summary>
        private IIsolatedEtabsSession StartInstance(IsolatedCopyOptions o, IsolatedCopyResult res)
        {
            var task = Task.Run(() => _launcher.Start());
            bool done;
            try { done = task.Wait(o.StartTimeout); }
            catch (AggregateException ex)
            {
                res.SecondInstanceFailed = o.Mode == ExtractionMode.Parallel;
                throw new Blocked("Starting a separate ETABS instance failed: " + ex.InnerException?.Message + "." + Fallback(o));
            }
            if (!done)
            {
                task.ContinueWith(t => { if (t.Status == TaskStatus.RanToCompletion && t.Result.IsSuccess) try { t.Result.Value!.ReleaseWithoutExit(); } catch (Exception) { } });
                res.SecondInstanceFailed = o.Mode == ExtractionMode.Parallel;
                throw new Blocked($"Starting a separate ETABS instance did not finish within {o.StartTimeout.TotalSeconds:0} s; nothing was opened; close any extra ETABS yourself." + Fallback(o));
            }
            var r = task.Result;
            if (r == null || !r.IsSuccess || r.Value == null)
            {
                res.SecondInstanceFailed = o.Mode == ExtractionMode.Parallel;
                throw new Blocked($"Starting a separate ETABS instance failed (licence refusal or start error): {r?.Diagnostic}{(r?.ApiReturnCode is int rc && rc != 0 ? $" (rc={rc})" : "")}." + Fallback(o));
            }
            return r.Value;
        }

        private static string Fallback(IsolatedCopyOptions o) => o.Mode == ExtractionMode.Parallel
            ? " You can import in the sequential mode: save and close your own ETABS, and KSD reads the copy alone."
            : "";

        /// <summary>I1: ApplicationExit(false) once, with a time-out; if it fails, end the copy by the PID KSD started, never another process.
        /// Called only for a positively identified instance (AUD-R1-034).</summary>
        private void CloseCopy(IIsolatedEtabsSession session, int? livePid, IsolatedCopyOptions o, IsolatedCopyResult res, List<string> warnings)
        {
            var run = res.Run;
            OperationResult<bool> closed;
            var task = Task.Run(() => session.CloseWithoutSaving());
            try { closed = task.Wait(o.CloseTimeout) ? task.Result : OperationResult<bool>.Failure($"ApplicationExit(false) did not return within {o.CloseTimeout.TotalSeconds:0} s.", "isolated-close"); }
            catch (AggregateException ex) { closed = OperationResult<bool>.Failure($"{ex.InnerException?.GetType().Name}: {ex.InnerException?.Message}", "isolated-close"); }
            if (closed.IsSuccess) { run.CopyClosedWithoutSaving = true; return; }
            string why = closed.Diagnostic ?? "close failed";
            if (session.ProcessId is int pid && livePid.HasValue && pid != livePid)
            {
                OperationResult<bool> ended;
                try { ended = _processes.EndProcess(pid); }
                catch (Exception ex) { ended = OperationResult<bool>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-close"); }
                if (ended.IsSuccess)
                {
                    run.CopyClosedWithoutSaving = true; run.CopyForcedEnd = true;
                    string f = $"The copy instance (PID {pid}) did not close ({why}); KSD ended that process, which held only the disposable copy. Nothing was saved.";
                    warnings.Add(f);
                    res.Reason ??= f + " Nothing is imported from this run (frozen F12): import again.";
                    return;
                }
                why += "; ending PID " + pid + " also failed: " + ended.Diagnostic;
            }
            string m = $"The separate ETABS instance{(session.ProcessId.HasValue ? " (PID " + session.ProcessId + ")" : "")} did not close: {why}. Close it yourself and answer No to saving; it holds only the disposable copy.";
            warnings.Add(m);
            res.Reason ??= m;
        }

        private double? SafeMemory() { try { return _memory.FreePhysicalGb(); } catch (Exception) { return null; } }

        private static string Key(string path) => path.ToUpperInvariant();

        private static bool IsResultFile(string path)
        {
            var ext = Path.GetExtension(path);
            return ext.Length >= 2 && (ext[1] == 'Y' || ext[1] == 'y');
        }

        /// <summary>G3: the copy's reported path must lie inside this run's folder.</summary>
        private static bool InsideFolder(string? path, string folder)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            try
            {
                var full = Path.GetFullPath(path);
                var root = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                return full.StartsWith(root, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception) { return false; }
        }

        private static string Cases(IEnumerable<CaseRunStatus> c) => string.Join(", ", c.Select(x => $"{x.Name} (status {x.Status})"));

        private static double MetresPer(string? units, string where) =>
            LiveSelectionFile.MetresPerLengthUnit(units) ?? throw new Blocked($"The present units of the {where} ('{units}') are not recognised; point coordinates cannot be compared.");

        private static T Ok<T>(OperationResult<T> r, string what)
        {
            if (r == null) throw new Blocked(what + " failed: no result.");
            if (!r.IsSuccess || r.Value == null) throw new Blocked($"{what} failed: {r.Diagnostic}{(r.ApiReturnCode is int rc && rc != 0 ? $" (rc={rc})" : "")}.");
            return r.Value;
        }

        private Dictionary<string, FileFingerprint> FingerprintAll(IEnumerable<string> files)
        {
            var d = new Dictionary<string, FileFingerprint>();
            foreach (var f in files) d[Key(f)] = Ok(_fingerprinter.Fingerprint(f), "Fingerprinting " + Path.GetFileName(f));
            return d;
        }

        /// <summary>Null when the original file set, hashes, lengths and timestamps are as before; otherwise what changed.</summary>
        private string? VerifyOriginals(string original, Dictionary<string, FileFingerprint> before)
        {
            try
            {
                var now = _files.ListModelFileSet(original);
                if (!now.IsSuccess || now.Value == null) return "the model's files could not be listed after the run: " + now.Diagnostic;
                var keys = now.Value.Select(Key).ToArray();
                var added = keys.Except(before.Keys).ToArray();
                var gone = before.Keys.Except(keys).ToArray();
                if (added.Length > 0 || gone.Length > 0) return $"the model's file set changed (added: {string.Join(", ", added.Select(Path.GetFileName))}; removed: {string.Join(", ", gone.Select(Path.GetFileName))})";
                foreach (var f in now.Value)
                {
                    var b = before[Key(f)];
                    var a = _fingerprinter.Fingerprint(f);
                    if (!a.IsSuccess || a.Value == null) return $"{Path.GetFileName(f)} could not be fingerprinted after the run: {a.Diagnostic}";
                    if (!string.Equals(a.Value.Sha256, b.Sha256, StringComparison.OrdinalIgnoreCase) || a.Value.Length != b.Length || a.Value.LastWriteUtc != b.LastWriteUtc)
                        return $"{Path.GetFileName(f)} changed during the run (SHA-256, length or timestamp)";
                }
                return null;
            }
            catch (Exception ex) { return $"verification failed: {ex.GetType().Name}: {ex.Message}"; }
        }
    }
}
