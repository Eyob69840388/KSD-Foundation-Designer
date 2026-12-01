using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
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

    /// <summary>Observes running processes by name (default "ETABS"). Read-only.</summary>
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
                    try { path = p.MainModule?.FileName; } catch (Exception) { /* access denied or bitness mismatch: recorded as null */ }
                    try { start = p.StartTime.ToUniversalTime(); } catch (Exception) { }
                    list.Add(new ProcessObservation(p.Id, p.ProcessName, path, start));
                    p.Dispose();
                }
            }
            return list.OrderBy(o => o.ProcessId).ToArray();
        }
    }
}
