using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Ksd.Abstractions;

namespace Ksd.Infrastructure.Local
{
    /// <summary>
    /// R1-CI4: the model's file set on disk and the per-run folder of the disposable copy (<c>%TEMP%\KSD\&lt;run-id&gt;</c>).
    /// The original files are only listed and read (shared read access); they are never written, moved or deleted.
    /// </summary>
    public sealed class LocalModelFileStore : IModelFileStore
    {
        private readonly string _root;

        /// <param name="root">Parent of the per-run folders; default <c>%TEMP%\KSD</c>.</param>
        public LocalModelFileStore(string? root = null) { _root = root ?? Path.Combine(Path.GetTempPath(), "KSD"); }

        public OperationResult<IReadOnlyList<string>> ListModelFileSet(string modelPath)
        {
            try
            {
                var full = Path.GetFullPath(modelPath);
                var dir = Path.GetDirectoryName(full);
                var name = Path.GetFileNameWithoutExtension(full);
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return OperationResult<IReadOnlyList<string>>.Failure($"Folder not found: {dir}", "model-files");
                // <name>.* only: the same base name with exactly one extension (B06-F01.EDB, B06-F01.Y_1, ...), not B06-F01-old.EDB or B06-F01.x.bak
                var files = Directory.GetFiles(dir, name + ".*", SearchOption.TopDirectoryOnly)
                    .Where(f => string.Equals(Path.GetFileNameWithoutExtension(f), name, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray();
                return OperationResult<IReadOnlyList<string>>.Success(files);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
            { return OperationResult<IReadOnlyList<string>>.Failure($"{ex.GetType().Name}: {ex.Message}", "model-files"); }
        }

        public OperationResult<string> CreateRunFolder(string runId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(runId) || runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || runId.Contains(".."))
                    return OperationResult<string>.Failure("Invalid run id.", "isolated-folder");
                var dir = Path.Combine(_root, runId);
                if (Directory.Exists(dir)) return OperationResult<string>.Failure($"Run folder already exists: {dir}", "isolated-folder");
                Directory.CreateDirectory(dir);
                return OperationResult<string>.Success(dir);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            { return OperationResult<string>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-folder"); }
        }

        public OperationResult<long> CopyInto(string sourceFile, string folder)
        {
            try
            {
                var target = Path.Combine(folder, Path.GetFileName(sourceFile));
                using (var src = new FileStream(sourceFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var dst = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    src.CopyTo(dst);
                return OperationResult<long>.Success(new FileInfo(target).Length);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            { return OperationResult<long>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-copy"); }
        }

        public OperationResult<bool> DeleteFolder(string folder)
        {
            try
            {
                // C4: only a direct child of the KSD temp root (a run folder); never the root itself or anything outside it
                var full = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                var root = Path.GetFullPath(_root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (!string.Equals(Path.GetDirectoryName(full), root, StringComparison.OrdinalIgnoreCase))
                    return OperationResult<bool>.Failure($"Refused: {full} is not a KSD run folder.", "isolated-cleanup");
                if (Directory.Exists(full)) Directory.Delete(full, true);
                return OperationResult<bool>.Success(true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            { return OperationResult<bool>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-cleanup", retryable: true); }
        }
    }

    /// <summary>
    /// R1-CI4: ETABS processes of the engineer's Windows session (sequential mode waits for 0) and the forced end of ONE process by its ID,
    /// only if it is ETABS. The caller passes only the PID of the copy instance KSD started (criteria I1, I6); nothing is ended by name.
    /// </summary>
    public sealed class EtabsProcesses : IEtabsProcesses
    {
        public const string ProcessName = "ETABS";

        public int CountInUserSession()
        {
            int session;
            using (var me = Process.GetCurrentProcess()) session = me.SessionId;
            int n = 0;
            foreach (var p in Process.GetProcessesByName(ProcessName))
                using (p) { try { if (p.SessionId == session && !p.HasExited) n++; } catch (Exception) { n++; } }   // unknown counts as open
            return n;
        }

        public IReadOnlyCollection<int> EtabsProcessIds()
        {
            var ids = new List<int>();
            foreach (var p in Process.GetProcessesByName(ProcessName)) using (p) ids.Add(p.Id);   // listing only
            return ids;
        }

        public OperationResult<bool> EndProcess(int processId)
        {
            try
            {
                using (var p = Process.GetProcessById(processId))
                {
                    if (!string.Equals(p.ProcessName, ProcessName, StringComparison.OrdinalIgnoreCase))
                        return OperationResult<bool>.Failure($"Refused: process {processId} is {p.ProcessName}, not ETABS.", "isolated-close");
                    p.Kill();
                    p.WaitForExit(30000);
                    return p.HasExited ? OperationResult<bool>.Success(true) : OperationResult<bool>.Failure($"Process {processId} did not end.", "isolated-close");
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception || ex is NotSupportedException)
            { return OperationResult<bool>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-close"); }
        }
    }

    /// <summary>R1-CI4: free physical memory from GlobalMemoryStatusEx (Windows); null elsewhere or on failure.</summary>
    public sealed class SystemMemoryProbe : IMemoryProbe
    {
        public double? FreePhysicalGb()
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return null;
            try
            {
                var m = new NativeMethods.MemoryStatusEx { Length = (uint)Marshal.SizeOf(typeof(NativeMethods.MemoryStatusEx)) };
                return NativeMethods.GlobalMemoryStatusEx(ref m) ? m.AvailPhys / 1073741824.0 : (double?)null;
            }
            catch (Exception) { return null; }
        }

        private static class NativeMethods
        {
            [StructLayout(LayoutKind.Sequential)]
            internal struct MemoryStatusEx
            {
                public uint Length; public uint MemoryLoad; public ulong TotalPhys; public ulong AvailPhys; public ulong TotalPageFile;
                public ulong AvailPageFile; public ulong TotalVirtual; public ulong AvailVirtual; public ulong AvailExtendedVirtual;
            }

            [DllImport("kernel32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            internal static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
        }
    }
}
