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

        /// <summary>State fields that must be identical before and after any KSD read operation.</summary>
        public IEnumerable<(string Field, string? Value)> ProtectedState()
        {
            yield return ("ModelPath", ModelPath);
            yield return ("IsLocked", IsLocked?.ToString());
            yield return ("PresentUnits", PresentUnits);
            yield return ("ProgramVersion", ProgramVersion);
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
    }
}
