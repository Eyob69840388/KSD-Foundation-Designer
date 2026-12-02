using System;
using System.Collections.Generic;

namespace Ksd.Abstractions
{
    /// <summary>
    /// Read-only source model port (FD-02 §4 ISourceReader). P0-01 subset: attach and identify only.
    /// Implementations must never initialise, unlock, analyse, save or close the source model
    /// (FD-01 SRS-18; FD-02 §5). Support/action reading is added in P0-02.
    /// </summary>
    public interface ISourceReader : IDisposable
    {
        /// <summary>Human-readable adapter name and the API assembly/version it was built against.</summary>
        string AdapterDescription { get; }

        /// <summary>Attach to an already running program instance that the operator started.
        /// Must not start a new instance.</summary>
        OperationResult<bool> AttachToRunningInstance();

        /// <summary>Read the identity/state of the attached source model.</summary>
        OperationResult<SourceIdentity> Identify();

        /// <summary>Release the API connection without closing the program or the model.</summary>
        void Detach();
    }

    /// <summary>File hashing port (infrastructure implements; application consumes).</summary>
    public interface IFileFingerprinter
    {
        OperationResult<FileFingerprint> Fingerprint(string path);
    }

    /// <summary>
    /// Resolves the canonical identity of a file (final path after links/reparse points; file ID
    /// where the platform provides it). Must fail, not guess, when an alias cannot be resolved.
    /// </summary>
    public interface IFileIdentityResolver
    {
        OperationResult<FileIdentity> Resolve(string path);
    }

    /// <summary>Process observation port, used to prove KSD neither started nor terminated ETABS.</summary>
    public interface IProcessObserver
    {
        IReadOnlyList<ProcessObservation> FindProgramProcesses();
    }
}
