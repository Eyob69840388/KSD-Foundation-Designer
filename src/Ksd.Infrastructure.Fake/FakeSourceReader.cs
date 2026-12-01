using System;
using System.Collections.Generic;
using Ksd.Abstractions;

namespace Ksd.Infrastructure.Fake
{
    /// <summary>
    /// Scriptable in-memory source reader. Each call to <see cref="Identify"/> returns the next
    /// scripted identity (the last one repeats), so tests can simulate state changes.
    /// </summary>
    public sealed class FakeSourceReader : ISourceReader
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
            if (_identities.Count > 0) _last = _identities.Dequeue();
            return _last ?? OperationResult<SourceIdentity>.Failure("No identity scripted.", "test-setup");
        }

        public void Detach() => DetachCalls++;

        public void Dispose() { }
    }

    /// <summary>Scriptable process observer.</summary>
    public sealed class FakeProcessObserver : IProcessObserver
    {
        private readonly Queue<IReadOnlyList<ProcessObservation>> _snapshots = new Queue<IReadOnlyList<ProcessObservation>>();
        private IReadOnlyList<ProcessObservation> _last = Array.Empty<ProcessObservation>();

        public FakeProcessObserver Then(params int[] processIds)
        {
            var list = new List<ProcessObservation>();
            foreach (var id in processIds) list.Add(new ProcessObservation(id, "ETABS", @"C:\Program Files\Computers and Structures\ETABS 22\ETABS.exe", null));
            _snapshots.Enqueue(list);
            return this;
        }

        public IReadOnlyList<ProcessObservation> FindProgramProcesses()
        {
            if (_snapshots.Count > 0) _last = _snapshots.Dequeue();
            return _last;
        }
    }
}
