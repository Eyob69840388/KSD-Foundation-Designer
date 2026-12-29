using System;
using System.Collections.Generic;
using System.IO;

namespace Ksd.Presentation
{
    /// <summary>
    /// Batch 11A: CSI-free launch contract between the native ETABS plug-in (tools/Ksd.Etabs.Plugin) and the KSD shell.
    /// This file has no dependencies beyond the BCL because the plug-in links it as source: nothing else from KSD is loaded
    /// into the ETABS process. The plug-in passes the model file path and (R1-CI4) the live selection file it wrote read-only; KSD never
    /// receives or uses the live cSapModel. Reactions are read by the extraction tool from a disposable copy in a separate ETABS instance.
    /// </summary>
    public static class PluginLaunch
    {
        public const string ModelFlag = "--etabs-model";
        /// <summary>R1-CI4: the live selection file (ksd.live-selection/1) written by the plug-in.</summary>
        public const string LiveFlag = "--etabs-live";
        public const string ShellEnvironmentVariable = "KSD_SHELL";
        public const string ShellExeName = "KsdFoundationDesigner.exe";
        public const string ConfigFileName = "Ksd.Etabs.Plugin.shell.txt";

        /// <summary>Command line for the shell: the model path as information only, quoted; and the live selection file, if any.</summary>
        public static string BuildShellArguments(string? modelPath, string? liveSelectionFile = null)
        {
            if (string.IsNullOrWhiteSpace(modelPath)) return "";
            if (modelPath!.IndexOf('"') >= 0) throw new ArgumentException("Model path contains a quote character.", nameof(modelPath));
            var a = ModelFlag + " \"" + modelPath.Trim() + "\"";
            if (string.IsNullOrWhiteSpace(liveSelectionFile)) return a;
            if (liveSelectionFile!.IndexOf('"') >= 0) throw new ArgumentException("Live selection path contains a quote character.", nameof(liveSelectionFile));
            return a + " " + LiveFlag + " \"" + liveSelectionFile.Trim() + "\"";
        }

        /// <summary>Shell arguments: either a project to open, or a model path announced by the plug-in (never opened as a project).</summary>
        public static ShellArguments ParseShellArguments(IReadOnlyList<string> args)
        {
            if (args == null || args.Count == 0) return new ShellArguments(null, null);
            if (string.Equals(args[0], ModelFlag, StringComparison.OrdinalIgnoreCase))
            {
                string? live = null;
                for (int i = 2; i + 1 < args.Count; i++)
                    if (string.Equals(args[i], LiveFlag, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(args[i + 1])) live = args[i + 1];
                return new ShellArguments(null, args.Count > 1 && !string.IsNullOrWhiteSpace(args[1]) ? args[1] : null) { LiveSelectionPath = live };
            }
            var a = args[0];
            // an ETABS model is never opened as a KSD project
            if (a.EndsWith(".edb", StringComparison.OrdinalIgnoreCase) || a.EndsWith(".$et", StringComparison.OrdinalIgnoreCase)) return new ShellArguments(null, a);
            return new ShellArguments(a, null);
        }

        /// <summary>
        /// Shell executable: KSD_SHELL, else the path in <see cref="ConfigFileName"/> beside the plug-in, else Ksd.App.Wpf.exe beside
        /// the plug-in. Returns null with a reason when none exists (the plug-in then reports and finishes; nothing is guessed).
        /// </summary>
        public static string? ResolveShell(string? pluginDirectory, Func<string, string?> env, Func<string, bool> fileExists, Func<string, string?> readFirstLine, out string? reason)
        {
            var candidates = new List<string>();
            var e = env(ShellEnvironmentVariable);
            if (!string.IsNullOrWhiteSpace(e)) candidates.Add(e!.Trim().Trim('"'));
            if (!string.IsNullOrWhiteSpace(pluginDirectory))
            {
                var cfg = Path.Combine(pluginDirectory!, ConfigFileName);
                if (fileExists(cfg)) { var l = readFirstLine(cfg); if (!string.IsNullOrWhiteSpace(l)) candidates.Add(l!.Trim().Trim('"')); }
                candidates.Add(Path.Combine(pluginDirectory!, ShellExeName));
            }
            foreach (var c in candidates)
                if (c.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && fileExists(c)) { reason = null; return c; }
            reason = "KSD shell not found. Set " + ShellEnvironmentVariable + ", or put its path in " + ConfigFileName + " beside the plug-in. Tried: "
                     + (candidates.Count == 0 ? "(none)" : string.Join("; ", candidates));
            return null;
        }

        /// <summary>Message the shell shows when started from the plug-in.</summary>
        public static string ShellNotice(string modelPath) =>
            "Started from the ETABS plug-in for model:\n" + modelPath + "\n\nThe plug-in only read the model path, the selected points and the lock state; "
            + "KSD does not change the open model. Import > Live extraction reads the reactions from a disposable copy of the saved model in a separate "
            + "ETABS instance, which is closed without saving and deleted.";
    }

    public sealed class ShellArguments
    {
        public ShellArguments(string? projectPath, string? etabsModelPath) { ProjectPath = projectPath; EtabsModelPath = etabsModelPath; }
        public string? ProjectPath { get; }
        public string? EtabsModelPath { get; }
        /// <summary>R1-CI4: the live selection file written by the plug-in, or null.</summary>
        public string? LiveSelectionPath { get; set; }
    }
}
