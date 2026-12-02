using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Security.Cryptography;
using Ksd.Abstractions;

namespace Ksd.Infrastructure.Local
{
    /// <summary>SHA-256 of a file opened read-only with shared access, so a model that is
    /// open in ETABS can be hashed without locking or altering it.</summary>
    public sealed class Sha256FileFingerprinter : IFileFingerprinter
    {
        public OperationResult<FileFingerprint> Fingerprint(string path)
        {
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists)
                    return OperationResult<FileFingerprint>.Failure($"File not found: {path}", "fixture");
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var sha = SHA256.Create())
                {
                    var hash = sha.ComputeHash(stream);
                    var hex = string.Concat(hash.Select(b => b.ToString("x2")));
                    return OperationResult<FileFingerprint>.Success(
                        new FileFingerprint(info.FullName, info.Length, hex, info.LastWriteTimeUtc));
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return OperationResult<FileFingerprint>.Failure($"{ex.GetType().Name}: {ex.Message}", "fixture", retryable: true);
            }
        }
    }

    /// <summary>
    /// Observes running processes by name (default "ETABS"; the process name is an assumption to be
    /// confirmed live). Read-only. Identity = PID + start time + executable path (PM review #4 F6).
    /// On Windows the path is read with QueryFullProcessImageName, which needs only
    /// PROCESS_QUERY_LIMITED_INFORMATION, so a non-elevated tool can still identify an ETABS
    /// process running at a different integrity level (MainModule would need full query + VM read).
    /// </summary>
    public sealed class SystemProcessObserver : IProcessObserver
    {
        private readonly string[] _names;

        public SystemProcessObserver(params string[] processNames)
        {
            _names = processNames.Length > 0 ? processNames : new[] { "ETABS" };
        }

        public IReadOnlyList<ProcessObservation> FindProgramProcesses()
        {
            var list = new List<ProcessObservation>();
            foreach (var name in _names)
            {
                foreach (var p in Process.GetProcessesByName(name))
                {
                    string? path = null;
                    DateTime? start = null;
                    try { path = ImagePath(p); } catch (Exception) { /* recorded as null => identity incomplete */ }
                    try { start = p.StartTime.ToUniversalTime(); } catch (Exception) { }
                    list.Add(new ProcessObservation(p.Id, p.ProcessName, path, start));
                    p.Dispose();
                }
            }
            return list.OrderBy(o => o.ProcessId).ToArray();
        }

        private static string? ImagePath(Process p)
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return p.MainModule?.FileName;
            var h = NativeMethods.OpenProcess(NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION, false, p.Id);
            if (h == IntPtr.Zero) return null;
            try
            {
                var sb = new StringBuilder(1024);
                int size = sb.Capacity;
                return NativeMethods.QueryFullProcessImageNameW(h, 0, sb, ref size) ? sb.ToString(0, size) : null;
            }
            finally { NativeMethods.CloseHandle(h); }
        }

        private static class NativeMethods
        {
            public const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

            [DllImport("kernel32.dll", SetLastError = true)]
            public static extern IntPtr OpenProcess(uint access, bool inherit, int processId);

            [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool QueryFullProcessImageNameW(IntPtr process, uint flags, StringBuilder exeName, ref int size);

            [DllImport("kernel32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool CloseHandle(IntPtr handle);
        }
    }
}
