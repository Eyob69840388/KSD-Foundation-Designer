using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Infrastructure.Etabs;
using Ksd.Infrastructure.Local;

namespace Ksd.Etabs.Extract
{
    /// <summary>
    /// Live reaction extraction. Exit codes: 0 PASS (snapshot written), 1 FAIL, 2 BLOCKED, 3 evidence not written, 4 BLOCKED with the
    /// "source changed" alarm (isolated-copy mode), 64 usage.
    /// <list type="bullet">
    /// <item>R1-CI4 <c>--isolated-copy</c> (option C, the production import): reads the live selection written by the plug-in, copies the
    /// saved model's complete file set to a per-run folder, opens the copy in a SEPARATE ETABS instance, selects the combinations for output
    /// on the copy only, reads the reactions, exits that instance without saving, deletes the folder and verifies the original files.</item>
    /// <item>Batch 06 <c>--fixture</c> (TEST-ONLY, R1-T3g): attaches read-only to a running ETABS; never starts, saves, analyses, unlocks or
    /// closes it and never changes units or the output selection. Refused (exit 64) unless the TEST-ONLY profile is active (KSD_ALLOW_TEST_PROFILE=1).</item>
    /// </list>
    /// The EV-04C-I02 controlled transaction and the EV-04C-R02 diagnostic on an attached session are disabled (R1-CI4 item 2).
    /// </summary>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            // Batch 11A-C1 F-2: load ETABSv1.dll from the ETABS installation before any CSI type is touched (Run is a separate method)
            EtabsApiResolver.Install();
            return Run(args);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static int Run(string[] args)
        {
            if (args.Contains("--select-combos") || args.Contains("--select-cases") || args.Contains("--diagnose") || args.Contains("--inject-failure-after-select"))
            {
                Console.Error.WriteLine(EtabsSourceReader.Disabled);
                return 64;
            }
            if (args.Contains("--isolated-copy")) return RunIsolatedCopy(args);
            int? etabsPid = null;
            string? fixture = null, outDir = null, supports = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--fixture") fixture = args[i + 1];
                if (args[i] == "--out") outDir = args[i + 1];
                if (args[i] == "--etabs-pid" && int.TryParse(args[i + 1], out var pidArg)) etabsPid = pidArg;   // F-3: operator-selected instance
                if (args[i] == "--supports") supports = args[i + 1];
            }
            if (fixture != null)
            {
                var refused = FixtureModeGate.Check(Environment.GetEnvironmentVariable);   // R1-T3g: TEST-ONLY gate before anything is attached
                if (refused != null) { Console.Error.WriteLine(refused); return 64; }
                Console.Error.WriteLine("TEST-ONLY: --fixture mode (Batch 06 fixtures), not for an engineer's session.");
            }
            if (fixture == null || outDir == null)
            {
                Console.Error.WriteLine("Usage: Ksd.Etabs.Extract --isolated-copy --live <live selection file from the plug-in> --out <evidence directory> [--cases L1,L2]");
                Console.Error.WriteLine("       Ksd.Etabs.Extract --fixture <absolute path of disposable analysed .EDB> --out <evidence directory> [--etabs-pid <PID>] [--supports J1,J2,...]   (TEST-ONLY: needs KSD_ALLOW_TEST_PROFILE=1)");
                return 64;
            }
            IReadOnlyList<string>? names = supports?.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToArray();

            var env = new Dictionary<string, string?>
            {
                ["machineName"] = Environment.MachineName,
                ["osDescription"] = RuntimeInformation.OSDescription,
                ["processArchitecture"] = RuntimeInformation.ProcessArchitecture.ToString(),
                ["frameworkDescription"] = RuntimeInformation.FrameworkDescription,
                ["toolVersion"] = typeof(Program).Assembly.GetName().Version?.ToString(),
                ["origin"] = "live",
                ["utcStart"] = DateTime.UtcNow.ToString("o"),
            };

            ReactionExtractionResult? result = null;
            ReactionExtraction? extraction = null;
            string? crash = null;
            using (var reader = new EtabsSourceReader(etabsPid))
            {
                try
                {
                    extraction = new ReactionExtraction(reader, new Sha256FileFingerprinter(), new SystemProcessObserver("ETABS"),
                        new FileIdentityResolver(), "live", etabsPid);
                    result = extraction.Run(fixture, names);
                }
                catch (Exception ex) { crash = $"{ex.GetType().Name}: {ex.Message}"; }
            }
            env["utcEnd"] = DateTime.UtcNow.ToString("o");
            if (crash != null) env["unhandledException"] = crash;

            string stamp = DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ");
            string evidenceFile, snapFile = "";
            try
            {
                Directory.CreateDirectory(outDir);
                evidenceFile = Path.Combine(outDir, $"B06-protection-{stamp}.json");
                var report = result?.Protection ?? new SourceProtectionReport(fixture, "EtabsSourceReader");
                if (result?.SnapshotSha256 != null) env["snapshotSha256"] = result.SnapshotSha256;
                File.WriteAllText(evidenceFile, EvidenceJson.Serialize(report, env));
                if (result?.SnapshotJson != null)
                {
                    snapFile = Path.Combine(outDir, $"B06-reactions-{stamp}.json");
                    File.WriteAllText(snapFile, result.SnapshotJson);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Evidence could not be written to '{outDir}': {ex.GetType().Name}: {ex.Message}");
                return 3;
            }

            var verdict = crash != null || result == null ? Verdict.Blocked : result.Verdict;
            Console.WriteLine($"Batch 06 extraction verdict: {EvidenceJson.VerdictText(verdict)}");
            Console.WriteLine(crash ?? result!.Protection.Summary);
            if (result != null)
                foreach (var line in result.Protection.Log) Console.WriteLine("  " + line);
            Console.WriteLine($"Evidence: {evidenceFile}");
            if (snapFile.Length > 0) Console.WriteLine($"Snapshot: {snapFile} (SHA-256 {result!.SnapshotSha256})");
            return verdict == Verdict.Pass ? 0 : verdict == Verdict.Fail ? 1 : 2;
        }

        /// <summary>R1-CI4 option C: the production import from a disposable copy in a separate ETABS instance (parallel or sequential mode).</summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static int RunIsolatedCopy(string[] args)
        {
            string? liveFile = null, outDir = null, cases = null, mode = null, modeReason = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--live") liveFile = args[i + 1];
                if (args[i] == "--out") outDir = args[i + 1];
                if (args[i] == "--cases") cases = args[i + 1];
                if (args[i] == "--mode") mode = args[i + 1];
                if (args[i] == "--mode-reason") modeReason = args[i + 1];
            }
            if (liveFile == null || outDir == null || args.Contains("--fixture") || args.Contains("--etabs-pid") || (mode != null && mode != "parallel" && mode != "sequential"))
            {
                Console.Error.WriteLine("Usage: Ksd.Etabs.Extract --isolated-copy --live <live selection file from the plug-in> --out <evidence directory> [--mode parallel|sequential] [--mode-reason <text>] [--cases L1,L2]");
                return 64;
            }
            LiveSelection live;
            try { live = LiveSelectionFile.Parse(File.ReadAllText(liveFile)); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is FormatException || ex is OverflowException)
            {
                Console.WriteLine("Isolated-copy extraction verdict: BLOCKED");
                Console.WriteLine($"The live selection file could not be read ({ex.GetType().Name}: {ex.Message}). Nothing was copied or started.");
                return 2;
            }
            string stamp = DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ");
            string snapFile = Path.Combine(outDir, $"isolated-reactions-{stamp}.json");
            var options = new IsolatedCopyOptions
            {
                Mode = mode == "sequential" ? ExtractionMode.Sequential : ExtractionMode.Parallel,
                ModeChoice = modeReason ?? (mode == "sequential" ? "sequential" : "parallel (default)"),
                Cases = cases?.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToArray(),
                WriteSnapshot = json =>
                {
                    try { Directory.CreateDirectory(outDir); File.WriteAllText(snapFile, json); return OperationResult<bool>.Success(true); }
                    catch (Exception ex) { try { if (File.Exists(snapFile)) File.Delete(snapFile); } catch (Exception) { } return OperationResult<bool>.Failure($"{ex.GetType().Name}: {ex.Message}", "snapshot-write"); }
                },
            };
            var extraction = new IsolatedCopyExtraction(new LocalModelFileStore(), new Sha256FileFingerprinter(), new EtabsIsolatedCopyLauncher(), new SystemMemoryProbe(), new EtabsProcesses());
            var result = extraction.Run(live, options);

            string logFile;
            try
            {
                Directory.CreateDirectory(outDir);
                logFile = Path.Combine(outDir, $"isolated-run-{stamp}.txt");
                File.WriteAllLines(logFile, result.Log.Concat(result.Run.Describe()));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Evidence could not be written to '{outDir}': {ex.GetType().Name}: {ex.Message}");
                return 3;
            }
            Console.WriteLine($"Isolated-copy extraction verdict: {EvidenceJson.VerdictText(result.Verdict)}{(result.SourceChanged ? " (SOURCE CHANGED)" : "")}");
            if (result.Reason != null) Console.WriteLine(result.Reason);
            foreach (var line in result.Log) Console.WriteLine("  " + line);
            foreach (var line in result.Run.Describe()) Console.WriteLine("  " + line);
            Console.WriteLine($"Evidence: {logFile}");
            if (result.Verdict == Verdict.Pass) Console.WriteLine($"Snapshot: {snapFile} (SHA-256 {result.SnapshotSha256})");
            // 0 PASS; 2 BLOCKED; 4 BLOCKED, source changed; 5 BLOCKED, second instance failed (the engineer may choose sequential)
            return result.Verdict == Verdict.Pass ? 0 : result.SourceChanged ? 4 : result.SecondInstanceFailed ? 5 : 2;
        }
    }
}
