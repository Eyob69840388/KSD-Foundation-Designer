using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Ksd.Infrastructure.Etabs
{
    /// <summary>
    /// Batch 11A-C1: CSI-free decisions for finding the installed ETABS API assembly (F-2) and choosing the ETABS instance to attach
    /// to (F-3). Pure functions over supplied facts, so they are unit-tested without ETABS (linked into Ksd.P0.Tests).
    /// </summary>
    public static class EtabsLocation
    {
        public const string ApiAssemblyName = "ETABSv1";
        public const string ApiDirEnvironmentVariable = "KSD_ETABS_API_DIR";

        /// <summary>
        /// F-2: ordered directories in which to look for ETABSv1.dll. The DLL is never copied or redistributed; it is loaded from:
        /// (1) KSD_ETABS_API_DIR, if set; (2) the folder of each running ETABS.exe (so the API matches the instance being read);
        /// (3) installed "ETABS 22*" folders under the Program Files roots, highest version first.
        /// </summary>
        public static IReadOnlyList<string> ApiDirectoryCandidates(string? envDir, IEnumerable<string> runningEtabsExePaths, IEnumerable<string> installedEtabsDirs)
        {
            var list = new List<string>();
            void Add(string? d) { if (!string.IsNullOrWhiteSpace(d) && !list.Contains(d!, StringComparer.OrdinalIgnoreCase)) list.Add(d!.Trim().Trim('"')); }
            Add(envDir);
            foreach (var exe in runningEtabsExePaths ?? Array.Empty<string>()) Add(Parent(exe));
            foreach (var d in (installedEtabsDirs ?? Array.Empty<string>())
                         .Where(d => Leaf(d).StartsWith("ETABS 22", StringComparison.OrdinalIgnoreCase))
                         .OrderByDescending(Leaf, StringComparer.OrdinalIgnoreCase))
                Add(d);
            return list;
        }

        // Windows paths are handled the same on every OS (the logic is unit-tested on Linux)
        private static string? Parent(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            int i = path!.TrimEnd('\\', '/').LastIndexOfAny(new[] { '\\', '/' });
            return i > 0 ? path.Substring(0, i) : null;
        }

        private static string Leaf(string path)
        {
            var t = (path ?? "").TrimEnd('\\', '/');
            int i = t.LastIndexOfAny(new[] { '\\', '/' });
            return i >= 0 ? t.Substring(i + 1) : t;
        }

        /// <summary>
        /// F-3: instance choice when the registered API instance (GetObject) is not available. A requested PID must be a running ETABS;
        /// otherwise exactly one running ETABS is attached by PID, and several are refused (multiple-instance protection) with the list.
        /// </summary>
        public static InstanceChoice ChooseInstance(int? requestedPid, IReadOnlyList<(int Pid, string Title)> running)
        {
            running ??= Array.Empty<(int, string)>();
            if (requestedPid is int want)
                return running.Any(r => r.Pid == want)
                    ? InstanceChoice.Attach(want)
                    : InstanceChoice.Refuse($"Process {want} is not a running ETABS instance. Running ETABS: {Describe(running)}.");
            if (running.Count == 0) return InstanceChoice.Refuse("No running ETABS process. Start ETABS and open the disposable model.");
            if (running.Count == 1) return InstanceChoice.Attach(running[0].Pid);
            return InstanceChoice.Refuse($"Several ETABS instances are running ({Describe(running)}). KSD will not guess: close the others, choose one with "
                + "--etabs-pid <PID>, or set Tools > Active instance for API in the intended ETABS.");
        }

        /// <summary>
        /// Batch 11A-C1 PM item 3: source identity after an attach by PID. ETABS shows the model file name in its window title, so the
        /// selected process must name the model that the API object reports. Null when it cannot be decided (no title or no file name):
        /// the caller then relies on the fixture path/hash identity checks that every extraction already performs.
        /// </summary>
        public static bool? WindowShowsModel(string? windowTitle, string? modelPath)
        {
            if (string.IsNullOrWhiteSpace(windowTitle) || string.IsNullOrWhiteSpace(modelPath)) return null;
            var leaf = Leaf(modelPath!.TrimEnd('\\', '/'));
            var stem = leaf.LastIndexOf('.') > 0 ? leaf.Substring(0, leaf.LastIndexOf('.')) : leaf;
            return stem.Length > 0 && windowTitle!.IndexOf(stem, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string Describe(IReadOnlyList<(int Pid, string Title)> r) =>
            r.Count == 0 ? "none" : string.Join("; ", r.Select(x => $"PID {x.Pid} \"{x.Title}\""));
    }

    public sealed class InstanceChoice
    {
        private InstanceChoice(int? pid, string? reason) { Pid = pid; Reason = reason; }
        public int? Pid { get; }
        public string? Reason { get; }
        public static InstanceChoice Attach(int pid) => new InstanceChoice(pid, null);
        public static InstanceChoice Refuse(string reason) => new InstanceChoice(null, reason);
    }
}
