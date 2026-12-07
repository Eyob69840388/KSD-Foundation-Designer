using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Ksd.Infrastructure.Etabs
{
    /// <summary>
    /// Batch 11A-C1 F-2: ETABSv1.dll is referenced with Private=false (never copied or redistributed), so a tool run outside the ETABS
    /// folder could not load it. This resolver loads it at run time from the ETABS installation (see
    /// <see cref="EtabsLocation.ApiDirectoryCandidates"/>). Install it at the top of Main, before any method that uses CSI types runs.
    /// This class uses no CSI types itself.
    /// </summary>
    public static class EtabsApiResolver
    {
        private static bool _installed;
        private static readonly object Gate = new object();

        /// <summary>Path the API assembly was loaded from (evidence), or null.</summary>
        public static string? ResolvedPath { get; private set; }

        public static void Install()
        {
            lock (Gate)
            {
                if (_installed) return;
                AppDomain.CurrentDomain.AssemblyResolve += OnResolve;
                _installed = true;
            }
        }

        private static Assembly? OnResolve(object? sender, ResolveEventArgs e)
        {
            if (!string.Equals(new AssemblyName(e.Name).Name, EtabsLocation.ApiAssemblyName, StringComparison.OrdinalIgnoreCase)) return null;
            foreach (var dir in EtabsLocation.ApiDirectoryCandidates(Environment.GetEnvironmentVariable(EtabsLocation.ApiDirEnvironmentVariable), RunningEtabsPaths(), InstalledDirs()))
            {
                var p = Path.Combine(dir, EtabsLocation.ApiAssemblyName + ".dll");
                if (!File.Exists(p)) continue;
                ResolvedPath = p;
                return Assembly.LoadFrom(p);
            }
            return null;
        }

        private static string[] RunningEtabsPaths()
        {
            try
            {
                return Process.GetProcessesByName("ETABS").Select(pr => { try { return pr.MainModule?.FileName; } catch (Exception) { return null; } finally { pr.Dispose(); } })
                    .Where(f => f != null).Select(f => f!).ToArray();
            }
            catch (Exception) { return Array.Empty<string>(); }
        }

        private static string[] InstalledDirs()
        {
            var roots = new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetEnvironmentVariable("ProgramW6432") }
                .Where(r => !string.IsNullOrEmpty(r)).Select(r => Path.Combine(r!, "Computers and Structures")).Distinct(StringComparer.OrdinalIgnoreCase);
            return roots.Where(Directory.Exists).SelectMany(r => { try { return Directory.GetDirectories(r, "ETABS 22*"); } catch (Exception) { return Array.Empty<string>(); } }).ToArray();
        }
    }
}
