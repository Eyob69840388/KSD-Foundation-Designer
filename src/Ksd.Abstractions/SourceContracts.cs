using System;
using System.Collections.Generic;

namespace Ksd.Abstractions
{
    /// <summary>Verdict vocabulary of FD-04 VVS-01 / MDP §11 for tests and checkpoints.</summary>
    public enum Verdict
    {
        Pass,
        Fail,
        Blocked,
        NotRun,
        NotApplicable,
    }

    /// <summary>
    /// Identity and state of the source structural model, captured read-only (FD-02 §5, ARC-03).
    /// Unknown values stay null with a reason in <see cref="Notes"/>; they are never invented.
    /// </summary>
    public sealed class SourceIdentity
    {
        public SourceIdentity(string programName, string? programVersion, double? versionNumber,
            string? modelPath, bool? isLocked, string? presentUnits, DateTime capturedUtc,
            IReadOnlyList<string>? notes = null)
        {
            ProgramName = programName ?? throw new ArgumentNullException(nameof(programName));
            ProgramVersion = programVersion;
            VersionNumber = versionNumber;
            ModelPath = modelPath;
            IsLocked = isLocked;
            PresentUnits = presentUnits;
            CapturedUtc = capturedUtc;
            Notes = notes ?? Array.Empty<string>();
        }

        public string ProgramName { get; }
        public string? ProgramVersion { get; }
        public double? VersionNumber { get; }
        /// <summary>Full path of the model file as reported by the program (null for an unsaved model).</summary>
        public string? ModelPath { get; }
        /// <summary>ETABS locks a model after analysis; used as the analysis-state indicator.</summary>
        public bool? IsLocked { get; }
        /// <summary>Present (display) units as reported by the program; must be preserved.</summary>
        public string? PresentUnits { get; }
        public DateTime CapturedUtc { get; }
        public IReadOnlyList<string> Notes { get; }

        /// <summary>
        /// Selected metadata compared before and after the KSD read operations. This is NOT a
        /// fingerprint of the in-memory model: an unchanged set proves only that these fields
        /// did not change (PM review #4 finding 5).
        /// </summary>
        public IEnumerable<(string Field, string? Value)> ProtectedState()
        {
            yield return ("ModelPath", ModelPath);
            yield return ("IsLocked", IsLocked?.ToString());
            yield return ("PresentUnits", PresentUnits);
            yield return ("ProgramVersion", ProgramVersion);
            yield return ("VersionNumber", VersionNumber?.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    /// <summary>
    /// Canonical identity of a file, used to decide whether the model attached in ETABS is the
    /// declared disposable fixture (PM review #4 finding 4).
    /// </summary>
    public sealed class FileIdentity
    {
        public FileIdentity(string declaredPath, string canonicalPath, string method, string? volumeSerial, string? fileIndex)
        {
            DeclaredPath = declaredPath;
            CanonicalPath = canonicalPath;
            Method = method;
            VolumeSerial = volumeSerial;
            FileIndex = fileIndex;
        }

        public string DeclaredPath { get; }
        /// <summary>Absolute path with links/reparse points resolved (final path).</summary>
        public string CanonicalPath { get; }
        /// <summary>"win32-file-id" (volume serial + file index) or "canonical-path".</summary>
        public string Method { get; }
        public string? VolumeSerial { get; }
        public string? FileIndex { get; }

        public bool HasFileId => VolumeSerial != null && FileIndex != null;

        /// <summary>
        /// Same physical file? Uses the volume serial + file index when both sides have it
        /// (immune to drive aliases, 8.3 names, junctions, hard links); when NEITHER has it,
        /// compares the canonical final paths case-insensitively (Windows semantics); when only
        /// one side has it, returns false (fail closed).
        /// </summary>
        public bool SameFileAs(FileIdentity other)
        {
            if (other == null) return false;
            // Fail closed (batch-01 QA): if only ONE side carries a file ID the two identities were
            // resolved by different methods, so a path comparison would silently weaken the check.
            if (HasFileId != other.HasFileId) return false;
            if (HasFileId && other.HasFileId)
                return string.Equals(VolumeSerial, other.VolumeSerial, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(FileIndex, other.FileIndex, StringComparison.OrdinalIgnoreCase);
            return string.Equals(CanonicalPath, other.CanonicalPath, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>SHA-256 fingerprint of a file on disk.</summary>
    public sealed class FileFingerprint
    {
        public FileFingerprint(string path, long length, string sha256Hex, DateTime lastWriteUtc)
        {
            Path = path;
            Length = length;
            Sha256 = sha256Hex;
            LastWriteUtc = lastWriteUtc;
        }

        public string Path { get; }
        public long Length { get; }
        public string Sha256 { get; }
        public DateTime LastWriteUtc { get; }

        public bool ContentEquals(FileFingerprint other) =>
            other != null && Length == other.Length &&
            string.Equals(Sha256, other.Sha256, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A running program process observed during the check (process ownership evidence).</summary>
    public sealed class ProcessObservation
    {
        public ProcessObservation(int processId, string name, string? executablePath, DateTime? startTimeUtc)
        {
            ProcessId = processId;
            Name = name;
            ExecutablePath = executablePath;
            StartTimeUtc = startTimeUtc;
        }

        public int ProcessId { get; }
        public string Name { get; }
        public string? ExecutablePath { get; }
        public DateTime? StartTimeUtc { get; }

        /// <summary>
        /// A PID alone can be reused; identity is PID + start time + executable path
        /// (PM review #4 finding 6). Incomplete when start time or path could not be read.
        /// </summary>
        public bool IdentityComplete => StartTimeUtc.HasValue && !string.IsNullOrEmpty(ExecutablePath);

        public string IdentityKey =>
            ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" +
            (StartTimeUtc?.ToString("o", System.Globalization.CultureInfo.InvariantCulture) ?? "?") + "|" +
            (ExecutablePath ?? "?").ToUpperInvariant();
    }
}
