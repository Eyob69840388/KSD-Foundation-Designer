using System;
using System.Collections.Generic;
using System.IO;

namespace Ksd.Presentation
{
    /// <summary>
    /// Batch 11A: CSI-free launch contract between the native ETABS plug-in (tools/Ksd.Etabs.Plugin) and the KSD shell.
    /// This file has no dependencies beyond the BCL because the plug-in links it as source: nothing else from KSD is loaded
    /// into the ETABS process. The plug-in passes only the model file path; KSD never receives or uses the live cSapModel.
    /// Live model data is read only by the separate read-only extraction tool on a disposable copy (Batch 06).
    /// </summary>
    public static class PluginLaunch
    {
        public const string ModelFlag = "--etabs-model";
        public const string ShellEnvironmentVariable = "KSD_SHELL";
        public const string ShellExeName = "KsdFoundationDesigner.exe";
        public const string ConfigFileName = "Ksd.Etabs.Plugin.shell.txt";

        /// <summary>Command line for the shell: the model path as information only, quoted.</summary>
        public static string BuildShellArguments(string? modelPath)
        {
            if (string.IsNullOrWhiteSpace(modelPath)) return "";
            if (modelPath!.IndexOf('"') >= 0) throw new ArgumentException("Model path contains a quote character.", nameof(modelPath));
            return ModelFlag + " \"" + modelPath.Trim() + "\"";
        }

        /// <summary>Shell arguments: either a project to open, or a model path announced by the plug-in (never opened as a project).</summary>
        public static ShellArguments ParseShellArguments(IReadOnlyList<string> args)
        {
            if (args == null || args.Count == 0) return new ShellArguments(null, null);
            if (string.Equals(args[0], ModelFlag, StringComparison.OrdinalIgnoreCase))
                return new ShellArguments(null, args.Count > 1 && !string.IsNullOrWhiteSpace(args[1]) ? args[1] : null);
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
            "Started from the ETABS plug-in for model:\n" + modelPath + "\n\nKSD does not read or change the open model. To import reactions, run the read-only "
            + "extraction on a DISPOSABLE analysed copy (Import > Live extraction; Batch 06 runbook).";
    }

    public sealed class ShellArguments
    {
        public ShellArguments(string? projectPath, string? etabsModelPath) { ProjectPath = projectPath; EtabsModelPath = etabsModelPath; }
        public string? ProjectPath { get; }
        public string? EtabsModelPath { get; }
    }
}
