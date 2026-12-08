using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Ksd.Abstractions;
using Ksd.Application;
using Ksd.Infrastructure.Etabs;
using Ksd.Infrastructure.Local;

namespace Ksd.P0.Smoke
{
    /// <summary>
    /// P0-01 live smoke test. Exit codes: 0 PASS, 1 FAIL, 2 BLOCKED, 3 evidence could not be written,
    /// 64 usage error. Performs only read-only API calls; never starts, saves, analyses, unlocks or
    /// closes ETABS. Evidence is written even when an unexpected exception occurs.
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
            string? fixture = null, outDir = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--fixture") fixture = args[i + 1];
                if (args[i] == "--out") outDir = args[i + 1];
                if (args[i] == "--etabs-pid" && int.TryParse(args[i + 1], out var pidArg)) etabsPid = pidArg;   // F-3: operator-selected instance
            }
            if (fixture == null || outDir == null)
            {
                Console.Error.WriteLine("Usage: Ksd.P0.Smoke --fixture <absolute path of disposable analysed .EDB> --out <evidence directory> [--etabs-pid <PID>]");
                return 64;
            }

            var env = new Dictionary<string, string?>
            {
                ["machineName"] = Environment.MachineName,
                ["osDescription"] = RuntimeInformation.OSDescription,
                ["osArchitecture"] = RuntimeInformation.OSArchitecture.ToString(),
                ["processArchitecture"] = RuntimeInformation.ProcessArchitecture.ToString(),
                ["frameworkDescription"] = RuntimeInformation.FrameworkDescription,
                ["is64BitProcess"] = Environment.Is64BitProcess.ToString(),
                ["clrVersion"] = Environment.Version.ToString(),
                ["toolVersion"] = typeof(Program).Assembly.GetName().Version?.ToString(),
                ["utcStart"] = DateTime.UtcNow.ToString("o"),
            };

            SourceProtectionReport report;
            string? crash = null;
            using (var reader = new EtabsSourceReader(etabsPid))
            {
                try
                {
                    var check = new SourceProtectionCheck(reader, new Sha256FileFingerprinter(),
                        new SystemProcessObserver("ETABS"), new FileIdentityResolver(), etabsPid);
                    report = check.Run(fixture);
                }
                catch (Exception ex)
                {
                    // The check itself catches API-session exceptions; this guards everything else.
                    crash = $"{ex.GetType().Name}: {ex.Message}";
                    report = new SourceProtectionReport(fixture, reader.AdapterDescription);
                }
            }
            env["utcEnd"] = DateTime.UtcNow.ToString("o");
            if (crash != null) env["unhandledException"] = crash;

            string file;
            try
            {
                Directory.CreateDirectory(outDir);
                file = Path.Combine(outDir, $"P0-01-smoke-{DateTime.UtcNow:yyyyMMddTHHmmssZ}.json");
                File.WriteAllText(file, EvidenceJson.Serialize(report, env));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Evidence could not be written to '{outDir}': {ex.GetType().Name}: {ex.Message}");
                return 3;
            }

            var verdict = crash != null ? Verdict.Blocked : report.Verdict;
            Console.WriteLine($"P0-01 smoke verdict: {EvidenceJson.VerdictText(verdict)}");
            Console.WriteLine(crash != null ? "Unhandled exception: " + crash : report.Summary);
            foreach (var f in report.SecondaryFindings) Console.WriteLine("  secondary: " + f);
            if (report.MissingEvidence.Count > 0) Console.WriteLine("  missing evidence: " + string.Join(", ", report.MissingEvidence));
            foreach (var line in report.Log) Console.WriteLine("  " + line);
            Console.WriteLine($"Evidence: {file}");

            switch (verdict)
            {
                case Verdict.Pass: return 0;
                case Verdict.Fail: return 1;
                default: return 2;
            }
        }
    }
}
