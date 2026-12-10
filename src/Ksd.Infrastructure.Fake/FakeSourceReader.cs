using System;
using System.Collections.Generic;
using Ksd.Abstractions;

namespace Ksd.Infrastructure.Fake
{
    /// <summary>
    /// Scriptable in-memory source reader. Each call to <see cref="Identify"/> returns the next
    /// scripted identity (the last one repeats), so tests can simulate state changes.
    /// </summary>
    public sealed class FakeSourceReader : IReactionReader, IOutputSelectionCapable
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
        /// <summary>EV-04C-I02: fail only the joint-reaction read (supports and combinations still succeed).</summary>
        public string? FailReactions { get; set; }
        /// <summary>Optional hook run on each reaction read (e.g. to simulate a side effect on the fixture file).</summary>
        public Action? OnRead { get; set; }

        public OperationResult<IReadOnlyList<SourceSupport>> ReadSupports() => Read<IReadOnlyList<SourceSupport>>(Supports);
        public OperationResult<IReadOnlyList<SourceCombination>> ReadCombinations() => Read<IReadOnlyList<SourceCombination>>(Combinations);
        public OperationResult<IReadOnlyList<SourceReactionRow>> ReadReactions(IReadOnlyList<string> supportNames)
        {
            if (FailReactions != null) { OnRead?.Invoke(); return OperationResult<IReadOnlyList<SourceReactionRow>>.Failure(FailReactions, "fake-reactions", apiReturnCode: 1); }
            var rows = Rows.FindAll(r => System.Linq.Enumerable.Contains(supportNames, r.SupportName));
            if (Output != null && Output.ReadRequiresSelection)
            {
                // simulates ETABS: only items selected for output return rows; nothing selected → rc 1
                rows = rows.FindAll(r => Output.Selected(r.LoadCase));
                if (FailReads == null && !Output.AnySelected) { OnRead?.Invoke(); return OperationResult<IReadOnlyList<SourceReactionRow>>.Failure("JointReact returned 1 (nothing selected for output)", "fake-reactions", apiReturnCode: 1); }
            }
            return Read<IReadOnlyList<SourceReactionRow>>(rows);
        }

        // ---------------- EV-04C-I02: scripted output selection (stub tests only) ----------------
        /// <summary>Null: the grant is refused.</summary>
        public FakeOutputPort? Output { get; set; }
        public int GrantCalls { get; private set; }

        public IOutputSelectionPort? GrantOutputSelection(OutputSelectionAuthorization authorization, out string? refusal)
        {
            GrantCalls++;
            refusal = authorization == null ? "No authorization." : Output == null ? "Fake: output selection not available." : null;
            return refusal == null ? Output : null;
        }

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

    /// <summary>EV-04C-I02 scriptable output selection with failure injection.</summary>
    public sealed class FakeOutputPort : IOutputSelectionPort, IOutputDisplayProbe
    {
        public Dictionary<string, bool> Cases { get; } = new Dictionary<string, bool>(StringComparer.Ordinal);
        public Dictionary<string, bool> Combos { get; } = new Dictionary<string, bool>(StringComparer.Ordinal);
        public bool ReadRequiresSelection { get; set; } = true;
        public OutputItemKind? FailNamesFor { get; set; }
        public string? FailGetFor { get; set; }
        /// <summary>Fail SetSelected for this name when setting this value (e.g. the restore value).</summary>
        public (string Name, bool Value)? FailSet { get; set; }
        public string? ThrowOnSetFor { get; set; }
        /// <summary>Report this name as selected regardless of its state (read-back mismatch).</summary>
        public string? LieOnGetFor { get; set; }
        /// <summary>SetSelected for this name and value returns success but changes nothing (silent failure).</summary>
        public (string Name, bool Value)? IgnoreSet { get; set; }
        public List<string> Calls { get; } = new List<string>();
        public List<string> Diagnostics { get; } = new List<string> { "case Dead run status 4" };

        private Dictionary<string, bool> Map(OutputItemKind k) => k == OutputItemKind.LoadCase ? Cases : Combos;
        public bool Selected(string name) => (Cases.TryGetValue(name, out var a) && a) || (Combos.TryGetValue(name, out var b) && b);
        public bool AnySelected { get { foreach (var v in Cases.Values) if (v) return true; foreach (var v in Combos.Values) if (v) return true; return false; } }
        public int SetCalls { get; private set; }

        public OperationResult<IReadOnlyList<string>> Names(OutputItemKind kind)
        {
            Calls.Add("Names " + kind);
            return FailNamesFor == kind ? OperationResult<IReadOnlyList<string>>.Failure("GetNameList returned 1", "fake-output", apiReturnCode: 1)
                                        : OperationResult<IReadOnlyList<string>>.Success(new List<string>(Map(kind).Keys));
        }

        public OperationResult<bool> IsSelected(OutputItemKind kind, string name)
        {
            Calls.Add($"Get {kind} {name}");
            if (FailGetFor == name) return OperationResult<bool>.Failure("Get*SelectedForOutput returned 1", "fake-output", apiReturnCode: 1);
            if (LieOnGetFor == name) return OperationResult<bool>.Success(!Map(kind)[name]);
            return Map(kind).TryGetValue(name, out var v) ? OperationResult<bool>.Success(v) : OperationResult<bool>.Failure("unknown item", "fake-output", apiReturnCode: 1);
        }

        public OperationResult<bool> SetSelected(OutputItemKind kind, string name, bool selected)
        {
            SetCalls++;
            Calls.Add($"Set {kind} {name} {selected}");
            if (ThrowOnSetFor == name) throw new InvalidOperationException("COM fault (fake)");
            if (FailSet is (string n, bool v) && n == name && v == selected) return OperationResult<bool>.Failure("Set*SelectedForOutput returned 1", "fake-output", apiReturnCode: 1);
            if (!(IgnoreSet is (string i, bool iv) && i == name && iv == selected)) Map(kind)[name] = selected;
            return OperationResult<bool>.Success(selected);
        }

        public OperationResult<IReadOnlyList<string>> ResultDiagnostics() => OperationResult<IReadOnlyList<string>>.Success(Diagnostics);

        /// <summary>EV-04C-R02: display selection (Show Tables); independent of <see cref="Cases"/>/<see cref="Combos"/> unless a test links them.</summary>
        public List<string> DisplayCases { get; } = new List<string>();
        public List<string> DisplayCombos { get; } = new List<string>();
        public bool FailDisplay { get; set; }
        public OperationResult<IReadOnlyList<string>> DisplaySelected(OutputItemKind kind) =>
            FailDisplay ? OperationResult<IReadOnlyList<string>>.Failure("display selection read returned 1", "fake-output", apiReturnCode: 1)
                        : OperationResult<IReadOnlyList<string>>.Success(new List<string>(kind == OutputItemKind.LoadCase ? DisplayCases : DisplayCombos));
    }
}
