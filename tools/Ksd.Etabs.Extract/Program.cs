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
    /// Batch 06 live reaction extraction. Exit codes: 0 PASS (snapshot written), 1 FAIL, 2 BLOCKED, 3 evidence not written,
    /// 64 usage. Never starts, saves, analyses, unlocks or closes ETABS and never changes units. The output selection is changed only by
    /// the TEST-ONLY controlled transaction or the EV-04C-R02 diagnostic, both gated to a registered disposable model.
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
            int? etabsPid = null;
            bool injectFailure = args.Contains("--inject-failure-after-select");   // TEST-ONLY restoration check
            string? fixture = null, outDir = null, supports = null, selCombos = null, selCases = null, regSha = null, diagnose = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--fixture") fixture = args[i + 1];
                if (args[i] == "--out") outDir = args[i + 1];
                if (args[i] == "--etabs-pid" && int.TryParse(args[i + 1], out var pidArg)) etabsPid = pidArg;   // F-3: operator-selected instance
                if (args[i] == "--supports") supports = args[i + 1];
                if (args[i] == "--select-combos") selCombos = args[i + 1];        // EV-04C-I02 TEST-ONLY controlled transaction
                if (args[i] == "--select-cases") selCases = args[i + 1];
                if (args[i] == "--registered-sha256") regSha = args[i + 1];
                if (args[i] == "--diagnose") diagnose = args[i + 1];              // EV-04C-R02 TEST-ONLY diagnostic (fresh disposable copy)
            }
            if (fixture == null || outDir == null)
            {
                Console.Error.WriteLine("Usage: Ksd.Etabs.Extract --fixture <absolute path of disposable analysed .EDB> --out <evidence directory> [--etabs-pid <PID>] [--supports J1,J2,...]");
                Console.Error.WriteLine("       TEST-ONLY controlled output selection (disposable model; KSD_ALLOW_OUTPUT_SELECTION_TRANSACTION=1):");
                Console.Error.WriteLine("       [--select-combos C1,C2] [--select-cases L1,L2] --registered-sha256 <SHA-256 of the registered disposable .EDB> [--inject-failure-after-select]");
                Console.Error.WriteLine("       EV-04C-R02 diagnostic (fresh disposable copy, closed unsaved): --diagnose \"probe;set:combo:ULS1=on;...\" --registered-sha256 <SHA-256>");
                return 64;
            }
            string[] Split(string? v) => v?.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToArray() ?? new string[0];
            ControlledOutputRequest? controlled = null;
            IReadOnlyList<OutputDiagnosticStep>? steps = null;
            if (diagnose != null)
            {
                if (selCombos != null || selCases != null || injectFailure) { Console.Error.WriteLine("--diagnose cannot be combined with --select-combos, --select-cases or --inject-failure-after-select."); return 64; }
                steps = OutputDiagnosticStep.Parse(diagnose, out var stepError);
                if (steps == null) { Console.Error.WriteLine(stepError); return 64; }
            }
            if (selCombos != null || selCases != null || steps != null)
            {
                var auth = OutputSelectionAuthorization.Create(Environment.GetEnvironmentVariable(OutputSelectionAuthorization.EnvironmentVariable), fixture, regSha, out var refusal);
                if (auth == null)
                {
                    Console.WriteLine("Batch 06 extraction verdict: BLOCKED");
                    Console.WriteLine(refusal + " Nothing was attached or changed.");
                    return 2;
                }
                controlled = new ControlledOutputRequest(auth, Split(selCases), Split(selCombos)) { InjectFailureAfterSelection = injectFailure, DiagnosticSteps = steps };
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
                    result = extraction.Run(fixture, names, controlled);
                }
                catch (Exception ex) { crash = $"{ex.GetType().Name}: {ex.Message}"; }
            }
            env["utcEnd"] = DateTime.UtcNow.ToString("o");
            if (steps != null)
            {
                var dg = extraction?.Diagnostic;
                env["outputSelectionDiagnostic"] = dg == null ? "not run (refused before the diagnostic)" :
                    $"steps={steps.Count}; setCalls={dg.SetCalls}; observations={dg.Observations.Count}; failure={dg.Failure ?? "none"}; restored=false (fresh disposable copy, close unsaved)";
                for (int k = 0; dg != null && k < dg.Observations.Count; k++) env[$"diagnosticObservation{k:00}"] = dg.Observations[k].Describe();
            }
            else if (controlled != null)
            {
                var tx = extraction?.OutputSelection;
                env["outputSelectionTransaction"] = tx == null ? "not run (refused before the transaction)" :
                    $"captured={tx.Captured}; changed={tx.Changed}; restoreVerified={tx.RestoreVerified}; restorationFailed={tx.RestorationFailed}; baselineRc={tx.BaselineReadReturnCode?.ToString() ?? "n/a"}; accepted={tx.Accepted}";
            }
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
            if (steps != null)
                Console.WriteLine($"EV-04C-R02 diagnostic run (no snapshot; nothing restored; close the copy WITHOUT saving). Source-protection verdict: {EvidenceJson.VerdictText(verdict)}");
            else
                Console.WriteLine($"Batch 06 extraction verdict: {EvidenceJson.VerdictText(verdict)}");
            Console.WriteLine(crash ?? result!.Protection.Summary);
            if (result != null)
                foreach (var line in result.Protection.Log) Console.WriteLine("  " + line);
            Console.WriteLine($"Evidence: {evidenceFile}");
            if (snapFile.Length > 0) Console.WriteLine($"Snapshot: {snapFile} (SHA-256 {result!.SnapshotSha256})");
            return verdict == Verdict.Pass ? 0 : verdict == Verdict.Fail ? 1 : 2;
        }
    }
}
