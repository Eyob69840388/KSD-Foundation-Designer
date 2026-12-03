using System;
using System.Collections.Generic;
using Ksd.Abstractions;

namespace Ksd.Infrastructure.Fake
{
    /// <summary>
    /// Scriptable in-memory source reader. Each call to <see cref="Identify"/> returns the next
    /// scripted identity (the last one repeats), so tests can simulate state changes.
    /// </summary>
    public sealed class FakeSourceReader : IReactionReader
    {
        private readonly Queue<OperationResult<SourceIdentity>> _identities = new Queue<OperationResult<SourceIdentity>>();
        private OperationResult<SourceIdentity>? _last;

        public FakeSourceReader(OperationResult<bool>? attachResult = null)
        {
            AttachResult = attachResult ?? OperationResult<bool>.Success(true);
        }

        public OperationResult<bool> AttachResult { get; }
        public int AttachCalls { get; private set; }
        public int IdentifyCalls { get; private set; }
        public int DetachCalls { get; private set; }
        /// <summary>Optional hook run on each Identify call (e.g. to mutate a fixture file).</summary>
        public Action? OnIdentify { get; set; }
        /// <summary>When set, Identify throws this exception (simulates an unexpected API fault).</summary>
        public Exception? ThrowOnIdentify { get; set; }
        /// <summary>When set, Detach throws this exception.</summary>
        public Exception? ThrowOnDetach { get; set; }

        public string AdapterDescription => "FakeSourceReader (no ETABS)";

        public FakeSourceReader Then(SourceIdentity identity)
        {
            _identities.Enqueue(OperationResult<SourceIdentity>.Success(identity));
            return this;
        }

        public FakeSourceReader ThenFailure(string diagnostic)
        {
            _identities.Enqueue(OperationResult<SourceIdentity>.Failure(diagnostic, "source-model", apiReturnCode: 1));
            return this;
        }

        public OperationResult<bool> AttachToRunningInstance()
        {
            AttachCalls++;
            return AttachResult;
        }

        public OperationResult<SourceIdentity> Identify()
        {
            IdentifyCalls++;
            OnIdentify?.Invoke();
            if (ThrowOnIdentify != null) throw ThrowOnIdentify;
            if (_identities.Count > 0) _last = _identities.Dequeue();
            return _last ?? OperationResult<SourceIdentity>.Failure("No identity scripted.", "test-setup");
        }

        public void Detach()
        {
            DetachCalls++;
            if (ThrowOnDetach != null) throw ThrowOnDetach;
        }

        // ---------------- Batch 06: scripted reaction data (stub-based tests only; never "live") ----------------
        public List<SourceSupport> Supports { get; } = new List<SourceSupport>();
        public List<SourceCombination> Combinations { get; } = new List<SourceCombination>();
        public List<SourceReactionRow> Rows { get; } = new List<SourceReactionRow>();
        public string? FailReads { get; set; }
        /// <summary>Optional hook run on each reaction read (e.g. to simulate a side effect on the fixture file).</summary>
        public Action? OnRead { get; set; }

        public OperationResult<IReadOnlyList<SourceSupport>> ReadSupports() => Read<IReadOnlyList<SourceSupport>>(Supports);
        public OperationResult<IReadOnlyList<SourceCombination>> ReadCombinations() => Read<IReadOnlyList<SourceCombination>>(Combinations);
        public OperationResult<IReadOnlyList<SourceReactionRow>> ReadReactions(IReadOnlyList<string> supportNames) =>
            Read<IReadOnlyList<SourceReactionRow>>(Rows.FindAll(r => System.Linq.Enumerable.Contains(supportNames, r.SupportName)));

        private OperationResult<T> Read<T>(T value)
        {
            OnRead?.Invoke();
            return FailReads != null ? OperationResult<T>.Failure(FailReads, "fake-reactions") : OperationResult<T>.Success(value);
        }

        public void Dispose() { }
    }

    /// <summary>Scriptable process observer. Identity = PID + start time + path.</summary>
    public sealed class FakeProcessObserver : IProcessObserver
    {
        public const string EtabsPath = @"C:\Program Files\Computers and Structures\ETABS 22\ETABS.exe";
        private static readonly DateTime BaseStart = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        private readonly Queue<IReadOnlyList<ProcessObservation>> _snapshots = new Queue<IReadOnlyList<ProcessObservation>>();
        private IReadOnlyList<ProcessObservation> _last = Array.Empty<ProcessObservation>();

        /// <summary>Snapshot of processes with complete identity; start time derived from the PID.</summary>
        public FakeProcessObserver Then(params int[] processIds)
        {
            var list = new List<ProcessObservation>();
            foreach (var id in processIds) list.Add(new ProcessObservation(id, "ETABS", EtabsPath, BaseStart.AddSeconds(id)));
            _snapshots.Enqueue(list);
            return this;
        }

        /// <summary>Snapshot with explicit observations (e.g. PID reuse or unreadable identity).</summary>
        public FakeProcessObserver Then(params ProcessObservation[] observations)
        {
            _snapshots.Enqueue(observations);
            return this;
        }

        public static ProcessObservation Restarted(int pid) =>
            new ProcessObservation(pid, "ETABS", EtabsPath, BaseStart.AddSeconds(pid).AddMinutes(5));

        public static ProcessObservation Unreadable(int pid) => new ProcessObservation(pid, "ETABS", null, null);

        public IReadOnlyList<ProcessObservation> FindProgramProcesses()
        {
            if (_snapshots.Count > 0) _last = _snapshots.Dequeue();
            return _last;
        }
    }

    /// <summary>Identity resolver mapping paths to scripted file identities (simulates Windows file IDs).</summary>
    public sealed class FakeFileIdentityResolver : IFileIdentityResolver
    {
        private readonly Dictionary<string, (string Canonical, string Serial, string Index)> _map =
            new Dictionary<string, (string, string, string)>(StringComparer.OrdinalIgnoreCase);

        public FakeFileIdentityResolver Map(string path, string canonical, string serial, string index)
        {
            _map[path] = (canonical, serial, index);
            return this;
        }

        public OperationResult<FileIdentity> Resolve(string path) =>
            _map.TryGetValue(path, out var v)
                ? OperationResult<FileIdentity>.Success(new FileIdentity(path, v.Canonical, "win32-file-id", v.Serial, v.Index))
                : OperationResult<FileIdentity>.Failure($"Unmapped path {path}", "file-identity");
    }
}
