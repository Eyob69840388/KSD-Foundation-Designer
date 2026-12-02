using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Ksd.Abstractions;
using Microsoft.Win32.SafeHandles;

namespace Ksd.Infrastructure.Local
{
    /// <summary>
    /// Canonical file identity (PM review #4 finding 4).
    ///
    /// Windows: opens the file for attribute reading only (FILE_READ_ATTRIBUTES, full sharing,
    /// backup semantics) and reads
    ///   * the final path (GetFinalPathNameByHandleW, normalized, DOS volume name) - resolves
    ///     junctions, symbolic links, subst/mapped aliases and 8.3 short names;
    ///   * volume serial number + 64-bit file index (GetFileInformationByHandle) - identifies the
    ///     physical file, including hard links.
    /// Limitation: on ReFS the 64-bit index may not be unique; the 128-bit FILE_ID_INFO would be
    /// required (recorded as an open item; NTFS expected on the test PC).
    ///
    /// Other platforms (used only for tests): full path, and REFUSES any path whose existing
    /// components include a symbolic link/reparse point (conservative: alias cannot be proven).
    /// </summary>
    public sealed class FileIdentityResolver : IFileIdentityResolver
    {
        public OperationResult<FileIdentity> Resolve(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return OperationResult<FileIdentity>.Failure("Empty path.", "file-identity");
            try
            {
                return RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? ResolveWindows(path) : ResolvePortable(path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
            {
                return OperationResult<FileIdentity>.Failure($"{ex.GetType().Name}: {ex.Message}", "file-identity", retryable: true);
            }
        }

        private static OperationResult<FileIdentity> ResolvePortable(string path)
        {
            var full = Path.GetFullPath(path);
            if (!File.Exists(full))
                return OperationResult<FileIdentity>.Failure($"File not found: {full}", "file-identity");
            // Walk every existing component; any reparse point (symlink) makes the alias unprovable here.
            var current = full;
            while (!string.IsNullOrEmpty(current))
            {
                var attrs = File.GetAttributes(current);
                if ((attrs & FileAttributes.ReparsePoint) != 0)
                    return OperationResult<FileIdentity>.Failure(
                        $"Path component '{current}' is a symbolic link/reparse point; identity cannot be resolved on this platform.",
                        "file-identity");
                var parent = Path.GetDirectoryName(current);
                if (parent == null || parent == current) break;
                current = parent;
            }
            return OperationResult<FileIdentity>.Success(new FileIdentity(path, full, "canonical-path", null, null));
        }

        private static OperationResult<FileIdentity> ResolveWindows(string path)
        {
            using (var h = NativeMethods.CreateFileW(path, NativeMethods.FILE_READ_ATTRIBUTES,
                       FileShare.ReadWrite | FileShare.Delete, IntPtr.Zero, FileMode.Open,
                       NativeMethods.FILE_FLAG_BACKUP_SEMANTICS, IntPtr.Zero))
            {
                if (h.IsInvalid)
                    return OperationResult<FileIdentity>.Failure(
                        "CreateFileW failed: " + new Win32Exception(Marshal.GetLastWin32Error()).Message, "file-identity",
                        retryable: true, apiReturnCode: Marshal.GetLastWin32Error());

                var sb = new StringBuilder(1024);
                uint n = NativeMethods.GetFinalPathNameByHandleW(h, sb, (uint)sb.Capacity, 0);
                if (n == 0 || n > sb.Capacity)
                    return OperationResult<FileIdentity>.Failure(
                        "GetFinalPathNameByHandleW failed: " + new Win32Exception(Marshal.GetLastWin32Error()).Message, "file-identity");
                var final = StripPrefix(sb.ToString());

                if (!NativeMethods.GetFileInformationByHandle(h, out var info))
                    return OperationResult<FileIdentity>.Failure(
                        "GetFileInformationByHandle failed: " + new Win32Exception(Marshal.GetLastWin32Error()).Message, "file-identity");

                var serial = info.dwVolumeSerialNumber.ToString("X8");
                var index = (((ulong)info.nFileIndexHigh << 32) | info.nFileIndexLow).ToString("X16");
                return OperationResult<FileIdentity>.Success(new FileIdentity(path, final, "win32-file-id", serial, index));
            }
        }

        internal static string StripPrefix(string p)
        {
            if (p.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) return @"\\" + p.Substring(8);
            if (p.StartsWith(@"\\?\", StringComparison.Ordinal)) return p.Substring(4);
            return p;
        }

        private static class NativeMethods
        {
            public const uint FILE_READ_ATTRIBUTES = 0x80;
            public const uint FILE_FLAG_BACKUP_SEMANTICS = 0x02000000;

            [StructLayout(LayoutKind.Sequential)]
            public struct BY_HANDLE_FILE_INFORMATION
            {
                public uint dwFileAttributes;
                public System.Runtime.InteropServices.ComTypes.FILETIME ftCreationTime;
                public System.Runtime.InteropServices.ComTypes.FILETIME ftLastAccessTime;
                public System.Runtime.InteropServices.ComTypes.FILETIME ftLastWriteTime;
                public uint dwVolumeSerialNumber;
                public uint nFileSizeHigh;
                public uint nFileSizeLow;
                public uint nNumberOfLinks;
                public uint nFileIndexHigh;
                public uint nFileIndexLow;
            }

            [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            public static extern SafeFileHandle CreateFileW(string lpFileName, uint dwDesiredAccess, FileShare dwShareMode,
                IntPtr lpSecurityAttributes, FileMode dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

            [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            public static extern uint GetFinalPathNameByHandleW(SafeFileHandle hFile, StringBuilder lpszFilePath, uint cchFilePath, uint dwFlags);

            [DllImport("kernel32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool GetFileInformationByHandle(SafeFileHandle hFile, out BY_HANDLE_FILE_INFORMATION lpFileInformation);
        }
    }
}
