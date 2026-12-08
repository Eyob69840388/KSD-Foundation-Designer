using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Ksd.Abstractions;
#if KSD_ETABS_API
using ETABSv1;
#endif

namespace Ksd.Infrastructure.Etabs
{
    /// <summary>
    /// Read-only ETABS adapter, P0-01 subset (attach + identify).
    ///
    /// SAFETY RULES (FD-01 SRS-18, FD-02 §5) - enforced by the static audit test
    /// <c>ForbiddenEtabsApiAuditTests</c>:
    ///   * attach only to an instance the operator already started; never ApplicationStart;
    ///   * never ApplicationExit, File.Save/OpenFile/NewBlank, InitializeNewModel,
    ///     SetModelIsLocked, Analyze.*, SetPresentUnits, or any Set*/Add*/Delete* call;
    ///   * every CSI return code is surfaced (0 = success in the CSI OAPI convention).
    ///
    /// API VERIFICATION STATUS: every CSI member used below is marked [UNVERIFIED-API].
    /// The names follow the publicly documented ETABS v1 OAPI, but they have NOT been compiled
    /// against, or executed with, an installed ETABS 22.5/22.7 in this session (no Windows/ETABS
    /// available). P0-01 live execution must confirm each one against the installed
    /// "CSI API ETABS v1" documentation and record the result in the evidence file.
    /// </summary>
    public sealed partial class EtabsSourceReader : IReactionReader
    {
        public const string EtabsProgId = "CSI.ETABS.API.ETABSObject"; // [UNVERIFIED-API]

        private readonly int? _requestedPid;

        /// <param name="processId">Batch 11A-C1 F-3: attach to this ETABS process only (operator's choice, e.g. --etabs-pid). Null: the
        /// instance registered for the API (Tools > Active instance for API), else the single running ETABS; several are refused.</param>
        public EtabsSourceReader(int? processId = null) { _requestedPid = processId; }

        /// <summary>How the attach was made (evidence).</summary>
        public string AttachMethod { get; private set; } = "not attached";

        /// <summary>Running ETABS processes (PID, window title); BCL only, no CSI call.</summary>
        public static IReadOnlyList<(int Pid, string Title)> RunningEtabs()
        {
            var list = new List<(int, string)>();
            foreach (var p in Process.GetProcessesByName("ETABS"))
                using (p) { string t; try { t = p.MainWindowTitle ?? ""; } catch (InvalidOperationException) { t = ""; } list.Add((p.Id, t)); }
            return list;
        }

#if KSD_ETABS_API
        private int? _attachedPid;
        private cOAPI? _app;
        private cSapModel? _model;

        public string AdapterDescription =>
            "EtabsSourceReader (ETABSv1 " + typeof(cSapModel).Assembly.GetName().Version + " from " + (EtabsApiResolver.ResolvedPath ?? typeof(cSapModel).Assembly.Location) + ", " +
            (Environment.Is64BitProcess ? "x64" : "x86") + ", CLR " + Environment.Version + "; attach: " + AttachMethod + ")";

        public OperationResult<bool> AttachToRunningInstance()
        {
            object? helperObj = null;
            try
            {
                cHelper helper = new Helper();                         // [UNVERIFIED-API]
                helperObj = helper;
                if (_requestedPid == null)
                {
                    _app = helper.GetObject(EtabsProgId);              // [UNVERIFIED-API] attaches to the registered API instance; does not start ETABS
                    if (_app != null) AttachMethod = "GetObject (instance registered for the API)";
                }
                if (_app == null)
                {
                    // F-3: an ETABS started from its icon is not registered for GetObject; attach by process ID, never by guessing
                    var choice = EtabsLocation.ChooseInstance(_requestedPid, RunningEtabs());
                    if (choice.Pid is int pid)
                    {
                        _app = helper.GetObjectProcess(EtabsProgId, pid);   // [UNVERIFIED-API] attaches to that running process; does not start ETABS
                        _attachedPid = pid;
                        AttachMethod = $"GetObjectProcess (PID {pid}{(_requestedPid != null ? ", operator-selected" : ", only running instance")})";
                    }
                    else
                    {
                        ReleaseAll();
                        return OperationResult<bool>.Failure(choice.Reason ?? "No ETABS instance selected.", "etabs-attach", retryable: true);
                    }
                }
                if (_app == null)
                {
                    ReleaseAll();
                    return OperationResult<bool>.Failure(
                        "ETABS did not return an API object for the selected instance. Open the disposable fixture in that ETABS and retry.",
                        "etabs-attach", retryable: true);
                }
                _model = _app.SapModel;                                // [UNVERIFIED-API]
                if (_model == null)
                {
                    ReleaseAll();                                      // finding 3: no partial references retained
                    return OperationResult<bool>.Failure("Attached, but SapModel is null.", "etabs-attach");
                }
                if (_attachedPid is int apid)
                {
                    // PM item 3: verify that the API object belongs to the selected process (its window names the same model)
                    var title = RunningEtabs().FirstOrDefault(r => r.Pid == apid).Title;
                    var file = _model.GetModelFilename(true);         // [UNVERIFIED-API] IncludePath=true (allowlist row 5)
                    if (EtabsLocation.WindowShowsModel(title, file) == false)
                    {
                        ReleaseAll();
                        return OperationResult<bool>.Failure($"Source identity mismatch: ETABS PID {apid} shows \"{title}\" but the attached API object reports model \"{file}\". Nothing was read.", "etabs-attach");
                    }
                    AttachMethod += EtabsLocation.WindowShowsModel(title, file) == true ? "; identity verified (window title names the model)" : "; identity by window title not decidable (fixture path/hash checks apply)";
                }
                return OperationResult<bool>.Success(true);
            }
            catch (Exception ex)
            {
                ReleaseAll();                                          // finding 3: release whatever was acquired
                return OperationResult<bool>.Failure($"{ex.GetType().Name}: {ex.Message}", "etabs-attach", retryable: true);
            }
            finally
            {
                ReleaseIfCom(helperObj);
            }
        }

        public OperationResult<SourceIdentity> Identify()
        {
            if (_model == null)
                return OperationResult<SourceIdentity>.Failure("Not attached.", "etabs-identify");
            var notes = new List<string>();
            try
            {
                string version = "";
                double versionNumber = 0;
                int rc = _model.GetVersion(ref version, ref versionNumber); // [UNVERIFIED-API]
                if (rc != 0)
                    return OperationResult<SourceIdentity>.Failure("GetVersion returned non-zero.", "etabs-identify", apiReturnCode: rc);

                string? path = _model.GetModelFilename(true);              // [UNVERIFIED-API] IncludePath=true
                if (string.IsNullOrWhiteSpace(path)) { path = null; notes.Add("Model has no file name (unsaved)."); }

                bool locked = _model.GetModelIsLocked();                    // [UNVERIFIED-API] read-only query
                string units = _model.GetPresentUnits().ToString();         // [UNVERIFIED-API] read-only query

                return OperationResult<SourceIdentity>.Success(new SourceIdentity(
                    "ETABS", version, versionNumber, path, locked, units, DateTime.UtcNow, notes));
            }
            catch (Exception ex)
            {
                return OperationResult<SourceIdentity>.Failure($"{ex.GetType().Name}: {ex.Message}", "etabs-identify");
            }
        }

        public void Detach() => ReleaseAll();

        // ------------------------------------------------------------------ Batch 06: read-only reaction extraction
        // Values are returned in the PRESENT units (never changed). Reactions are read only for the cases/combinations
        // the operator selected for output in ETABS: KSD never calls the output-selection API (audited).

        public OperationResult<IReadOnlyList<SourceSupport>> ReadSupports()
        {
            if (_model == null) return OperationResult<IReadOnlyList<SourceSupport>>.Failure("Not attached.", "etabs-supports");
            try
            {
                int n = 0; string[] names = new string[0];
                int rc = _model.PointObj.GetNameList(ref n, ref names);                              // [UNVERIFIED-API]
                if (rc != 0) return OperationResult<IReadOnlyList<SourceSupport>>.Failure("PointObj.GetNameList returned non-zero.", "etabs-supports", apiReturnCode: rc);
                var list = new List<SourceSupport>();
                for (int i = 0; i < n; i++)
                {
                    bool[] r = new bool[6];
                    rc = _model.PointObj.GetRestraint(names[i], ref r);                              // [UNVERIFIED-API]
                    if (rc != 0) return OperationResult<IReadOnlyList<SourceSupport>>.Failure($"PointObj.GetRestraint({names[i]}) returned non-zero.", "etabs-supports", apiReturnCode: rc);
                    if (r == null || r.Length != 6 || !Array.Exists(r, b => b)) continue;
                    double x = 0, y = 0, z = 0;
                    rc = _model.PointObj.GetCoordCartesian(names[i], ref x, ref y, ref z, "Global");  // [UNVERIFIED-API]
                    if (rc != 0) return OperationResult<IReadOnlyList<SourceSupport>>.Failure($"PointObj.GetCoordCartesian({names[i]}) returned non-zero.", "etabs-supports", apiReturnCode: rc);
                    double a = 0, b2 = 0, c = 0; bool adv = false;
                    rc = _model.PointObj.GetLocalAxes(names[i], ref a, ref b2, ref c, ref adv);      // [UNVERIFIED-API]
                    bool? rotated = rc != 0 ? (bool?)null : (adv || a != 0 || b2 != 0 || c != 0);
                    list.Add(new SourceSupport(names[i], x, y, z, r, rotated));
                }
                return OperationResult<IReadOnlyList<SourceSupport>>.Success(list);
            }
            catch (Exception ex)
            {
                return OperationResult<IReadOnlyList<SourceSupport>>.Failure($"{ex.GetType().Name}: {ex.Message}", "etabs-supports");
            }
        }

        public OperationResult<IReadOnlyList<SourceCombination>> ReadCombinations()
        {
            if (_model == null) return OperationResult<IReadOnlyList<SourceCombination>>.Failure("Not attached.", "etabs-combos");
            try
            {
                int n = 0; string[] names = new string[0];
                int rc = _model.RespCombo.GetNameList(ref n, ref names);                             // [UNVERIFIED-API]
                if (rc != 0) return OperationResult<IReadOnlyList<SourceCombination>>.Failure("RespCombo.GetNameList returned non-zero.", "etabs-combos", apiReturnCode: rc);
                var list = new List<SourceCombination>();
                for (int i = 0; i < n; i++)
                {
                    int t = -1;
                    rc = _model.RespCombo.GetTypeOAPI(names[i], ref t);                              // [UNVERIFIED-API]
                    var type = rc != 0 ? SourceComboType.Unknown : t switch
                    {
                        0 => SourceComboType.LinearAdditive, 1 => SourceComboType.Envelope, 2 => SourceComboType.AbsoluteAdditive,
                        3 => SourceComboType.Srss, 4 => SourceComboType.RangeAdditive, _ => SourceComboType.Unknown,
                    };
                    list.Add(new SourceCombination(names[i], type, rc != 0 ? "rc=" + rc : t.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                }
                return OperationResult<IReadOnlyList<SourceCombination>>.Success(list);
            }
            catch (Exception ex)
            {
                return OperationResult<IReadOnlyList<SourceCombination>>.Failure($"{ex.GetType().Name}: {ex.Message}", "etabs-combos");
            }
        }

        public OperationResult<IReadOnlyList<SourceReactionRow>> ReadReactions(IReadOnlyList<string> supportNames)
        {
            if (_model == null) return OperationResult<IReadOnlyList<SourceReactionRow>>.Failure("Not attached.", "etabs-reactions");
            if (supportNames == null) return OperationResult<IReadOnlyList<SourceReactionRow>>.Failure("Support names required.", "etabs-reactions");
            try
            {
                var list = new List<SourceReactionRow>();
                foreach (var name in supportNames)
                {
                    int n = 0;
                    string[] obj = new string[0], elm = new string[0], lc = new string[0], st = new string[0];
                    double[] sn = new double[0], f1 = new double[0], f2 = new double[0], f3 = new double[0], m1 = new double[0], m2 = new double[0], m3 = new double[0];
                    int rc = _model.Results.JointReact(name, eItemTypeElm.ObjectElm, ref n, ref obj, ref elm,    // [UNVERIFIED-API]
                        ref lc, ref st, ref sn, ref f1, ref f2, ref f3, ref m1, ref m2, ref m3);
                    if (rc != 0) return OperationResult<IReadOnlyList<SourceReactionRow>>.Failure($"Results.JointReact({name}) returned non-zero (results unavailable or nothing selected for output).", "etabs-reactions", apiReturnCode: rc);
                    for (int i = 0; i < n; i++)
                        list.Add(new SourceReactionRow(name, lc[i], st[i] ?? "", sn[i], f1[i], f2[i], f3[i], m1[i], m2[i], m3[i]));
                }
                return OperationResult<IReadOnlyList<SourceReactionRow>>.Success(list);
            }
            catch (Exception ex)
            {
                return OperationResult<IReadOnlyList<SourceReactionRow>>.Failure($"{ex.GetType().Name}: {ex.Message}", "etabs-reactions");
            }
        }

        /// <summary>
        /// Releases this process's runtime-callable wrappers only. Releasing a COM proxy decrements
        /// our reference to the out-of-process ETABS server; it does not call ApplicationExit and
        /// is not expected to close ETABS or the model. [UNVERIFIED-RUNTIME] - confirm live
        /// (runbook §4: same process identity, model still open after the smoke run).
        /// </summary>
        private void ReleaseAll()
        {
            var model = _model; var app = _app;
            _model = null; _app = null;
            ReleaseIfCom(model);
            ReleaseIfCom(app);
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        private static void ReleaseIfCom(object? o)
        {
            if (o == null) return;
            try { if (Marshal.IsComObject(o)) Marshal.FinalReleaseComObject(o); }
            catch (Exception) { /* best effort; never escalate to closing ETABS */ }
        }
#else
        public string AdapterDescription => "EtabsSourceReader (BLOCKED stub: built without ETABSv1.dll)";

        private static OperationResult<T> Blocked<T>() => OperationResult<T>.Failure(
            "ETABS API not available in this build (EtabsApiDll not supplied). Live ETABS tests are BLOCKED.",
            "etabs-api-unavailable");

        public OperationResult<bool> AttachToRunningInstance() => Blocked<bool>();
        public OperationResult<SourceIdentity> Identify() => Blocked<SourceIdentity>();
        public void Detach() { }
        public OperationResult<IReadOnlyList<SourceSupport>> ReadSupports() => Blocked<IReadOnlyList<SourceSupport>>();
        public OperationResult<IReadOnlyList<SourceCombination>> ReadCombinations() => Blocked<IReadOnlyList<SourceCombination>>();
        public OperationResult<IReadOnlyList<SourceReactionRow>> ReadReactions(IReadOnlyList<string> supportNames) => Blocked<IReadOnlyList<SourceReactionRow>>();
#endif

        public void Dispose() => Detach();
    }
}
