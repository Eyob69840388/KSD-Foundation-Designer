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
    /// P0-01 live smoke test. Exit codes: 0 PASS, 1 FAIL, 2 BLOCKED, 64 usage error.
    /// Performs only read-only API calls; never starts, saves, analyses, unlocks or closes ETABS.
    /// </summary>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            string? fixture = null, outDir = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--fixture") fixture = args[i + 1];
                if (args[i] == "--out") outDir = args[i + 1];
            }
            if (fixture == null || outDir == null)
            {
                Console.Error.WriteLine("Usage: Ksd.P0.Smoke --fixture <disposable analysed .EDB> --out <evidence directory>");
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

            using (var reader = new EtabsSourceReader())
            {
                var check = new SourceProtectionCheck(reader, new Sha256FileFingerprinter(), new SystemProcessObserver("ETABS"));
                var report = check.Run(fixture);
                env["utcEnd"] = DateTime.UtcNow.ToString("o");

                Directory.CreateDirectory(outDir);
                var file = Path.Combine(outDir, $"P0-01-smoke-{DateTime.UtcNow:yyyyMMddTHHmmssZ}.json");
                File.WriteAllText(file, EvidenceJson.Serialize(report, env));

                Console.WriteLine($"P0-01 smoke verdict: {EvidenceJson.VerdictText(report.Verdict)}");
                Console.WriteLine(report.Summary);
                foreach (var line in report.Log) Console.WriteLine("  " + line);
                Console.WriteLine($"Evidence: {file}");

                switch (report.Verdict)
                {
                    case Verdict.Pass: return 0;
                    case Verdict.Fail: return 1;
                    default: return 2;
                }
            }
        }
    }
}
