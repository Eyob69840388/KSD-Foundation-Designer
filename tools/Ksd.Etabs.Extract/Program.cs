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
    /// 64 usage. Read-only: never starts, saves, analyses, unlocks or closes ETABS, never changes units or output selection.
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
            string? fixture = null, outDir = null, supports = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--fixture") fixture = args[i + 1];
                if (args[i] == "--out") outDir = args[i + 1];
                if (args[i] == "--etabs-pid" && int.TryParse(args[i + 1], out var pidArg)) etabsPid = pidArg;   // F-3: operator-selected instance
                if (args[i] == "--supports") supports = args[i + 1];
            }
            if (fixture == null || outDir == null)
            {
                Console.Error.WriteLine("Usage: Ksd.Etabs.Extract --fixture <absolute path of disposable analysed .EDB> --out <evidence directory> [--etabs-pid <PID>] [--supports J1,J2,...]");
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
            string? crash = null;
            using (var reader = new EtabsSourceReader(etabsPid))
            {
                try
                {
                    result = new ReactionExtraction(reader, new Sha256FileFingerprinter(), new SystemProcessObserver("ETABS"),
                        new FileIdentityResolver(), "live", etabsPid).Run(fixture, names);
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
    }
}
