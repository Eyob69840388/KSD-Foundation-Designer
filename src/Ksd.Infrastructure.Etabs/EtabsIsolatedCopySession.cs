using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Ksd.Abstractions;
#if KSD_ETABS_API
using ETABSv1;
#endif

namespace Ksd.Infrastructure.Etabs
{
    /// <summary>
    /// R1-CI4 (option C, PM log 2026-12-29 19:10): a SEPARATE ETABS instance that KSD starts for a disposable copy of the saved model.
    /// This is the only place where KSD may start ETABS (CreateObjectProgID + ApplicationStart), open a file (OpenFile, the copy only),
    /// select cases and combinations for output (the copy only), and exit ETABS (ApplicationExit(false): never with a save).
    /// It never attaches to a running ETABS: GetObject / GetObjectProcess are not used here. Static audit: <c>IsolatedCopyAuditTests</c>.
    /// Every CSI member is [UNVERIFIED-API] until NATIVE-TEST-CI4 confirms it on ETABS 22.7.
    /// </summary>
    public sealed class EtabsIsolatedCopyLauncher : IIsolatedEtabsLauncher
    {
        public string Description =>
#if KSD_ETABS_API
            "EtabsIsolatedCopySession (separate ETABS instance on a disposable copy; ETABSv1 " + typeof(cSapModel).Assembly.GetName().Version + ")";
#else
            "EtabsIsolatedCopySession (BLOCKED stub: built without ETABSv1.dll)";
#endif

        public OperationResult<IIsolatedEtabsSession> Start()
        {
#if KSD_ETABS_API
            return EtabsIsolatedCopySession.Start();
#else
            return OperationResult<IIsolatedEtabsSession>.Failure("ETABS API not available in this build (EtabsApiDll not supplied).", "etabs-api-unavailable");
#endif
        }
    }

#if KSD_ETABS_API
    internal sealed class EtabsIsolatedCopySession : IIsolatedEtabsSession
    {
        private cOAPI? _app;
        private cSapModel? _model;
        private string? _copy;
        private bool _closed;

        private EtabsIsolatedCopySession(cOAPI app, int? pid) { _app = app; ProcessId = pid; }

        public int? ProcessId { get; }

        internal static OperationResult<IIsolatedEtabsSession> Start()
        {
            var before = EtabsSourceReader.RunningEtabs().Select(p => p.Pid).ToArray();
            cOAPI? app = null;
            object? helperObj = null;
            try
            {
                cHelper helper = new Helper();                                                     // [UNVERIFIED-API]
                helperObj = helper;
                app = helper.CreateObjectProgID(EtabsSourceReader.EtabsProgId);                    // [UNVERIFIED-API] a new instance object; does not attach
                if (app == null) return OperationResult<IIsolatedEtabsSession>.Failure("CreateObjectProgID returned null.", "isolated-start");
                int rc = app.ApplicationStart();                                                   // [UNVERIFIED-API] starts the separate instance
                var started = EtabsSourceReader.RunningEtabs().Select(p => p.Pid).Except(before).ToArray();
                int? pid = started.Length == 1 ? started[0] : (int?)null;
                var session = new EtabsIsolatedCopySession(app, pid);
                if (rc != 0)
                {
                    session.ReleaseWithoutExit();   // AUD-R1-034: not identified as KSD's own instance: no ApplicationExit
                    return OperationResult<IIsolatedEtabsSession>.Failure("ApplicationStart returned non-zero; nothing was opened; close any extra ETABS yourself.", "isolated-start", apiReturnCode: rc);
                }
                app = null;   // owned by the session from here
                return OperationResult<IIsolatedEtabsSession>.Success(session);
            }
            catch (Exception ex)
            {
                ReleaseIfCom(app);   // AUD-R1-034: an instance that was never identified is released, never exited
                return OperationResult<IIsolatedEtabsSession>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-start");
            }
            finally { ReleaseIfCom(helperObj); }
        }

        public OperationResult<bool> OpenCopy(string copyModelPath)
        {
            if (_app == null) return OperationResult<bool>.Failure("Not started.", "isolated-open");
            try
            {
                _model = _app.SapModel;                                                            // [UNVERIFIED-API]
                if (_model == null) return OperationResult<bool>.Failure("SapModel is null.", "isolated-open");
                int rc = _model.File.OpenFile(copyModelPath);                                      // [UNVERIFIED-API] the disposable copy only
                if (rc != 0) return OperationResult<bool>.Failure("OpenFile returned non-zero.", "isolated-open", apiReturnCode: rc);
                _copy = copyModelPath;
                return OperationResult<bool>.Success(true);
            }
            catch (Exception ex) { return OperationResult<bool>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-open"); }
        }

        private OperationResult<T> NotOpen<T>(string scope) => OperationResult<T>.Failure("The copy is not open.", scope);

        public OperationResult<SourceIdentity> Identify()
        {
            if (_model == null || _copy == null) return NotOpen<SourceIdentity>("isolated-identify");
            try
            {
                string version = ""; double number = 0;
                int rc = _model.GetVersion(ref version, ref number);                               // [UNVERIFIED-API]
                if (rc != 0) return OperationResult<SourceIdentity>.Failure("GetVersion returned non-zero.", "isolated-identify", apiReturnCode: rc);
                string path = _model.GetModelFilename(true);                                       // [UNVERIFIED-API]
                bool locked = _model.GetModelIsLocked();                                           // [UNVERIFIED-API]
                string units = _model.GetPresentUnits().ToString();                                // [UNVERIFIED-API]
                return OperationResult<SourceIdentity>.Success(new SourceIdentity("ETABS", version, number, path, locked, units, DateTime.UtcNow));
            }
            catch (Exception ex) { return OperationResult<SourceIdentity>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-identify"); }
        }

        public OperationResult<IReadOnlyList<CaseRunStatus>> ReadCaseStatus()
        {
            if (_model == null) return NotOpen<IReadOnlyList<CaseRunStatus>>("isolated-status");
            try
            {
                int n = 0; string[] names = new string[0]; int[] status = new int[0];
                int rc = _model.Analyze.GetCaseStatus(ref n, ref names, ref status);               // [UNVERIFIED-API] read-only
                if (rc != 0) return OperationResult<IReadOnlyList<CaseRunStatus>>.Failure("Analyze.GetCaseStatus returned non-zero.", "isolated-status", apiReturnCode: rc);
                var list = new List<CaseRunStatus>();
                for (int i = 0; i < n && i < names.Length && i < status.Length; i++) list.Add(new CaseRunStatus(names[i], status[i]));
                return OperationResult<IReadOnlyList<CaseRunStatus>>.Success(list);
            }
            catch (Exception ex) { return OperationResult<IReadOnlyList<CaseRunStatus>>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-status"); }
        }

        public OperationResult<IReadOnlyList<SourceSupport>> ReadSupports()
        {
            if (_model == null) return NotOpen<IReadOnlyList<SourceSupport>>("isolated-supports");
            try
            {
                int n = 0; string[] names = new string[0];
                int rc = _model.PointObj.GetNameList(ref n, ref names);                            // [UNVERIFIED-API]
                if (rc != 0) return OperationResult<IReadOnlyList<SourceSupport>>.Failure("PointObj.GetNameList returned non-zero.", "isolated-supports", apiReturnCode: rc);
                var list = new List<SourceSupport>();
                for (int i = 0; i < n; i++)
                {
                    bool[] r = new bool[6];
                    rc = _model.PointObj.GetRestraint(names[i], ref r);                            // [UNVERIFIED-API]
                    if (rc != 0) return OperationResult<IReadOnlyList<SourceSupport>>.Failure($"PointObj.GetRestraint({names[i]}) returned non-zero.", "isolated-supports", apiReturnCode: rc);
                    if (r == null || r.Length != 6 || !Array.Exists(r, b => b)) continue;
                    double x = 0, y = 0, z = 0;
                    rc = _model.PointObj.GetCoordCartesian(names[i], ref x, ref y, ref z, "Global"); // [UNVERIFIED-API]
                    if (rc != 0) return OperationResult<IReadOnlyList<SourceSupport>>.Failure($"PointObj.GetCoordCartesian({names[i]}) returned non-zero.", "isolated-supports", apiReturnCode: rc);
                    double a = 0, b2 = 0, c = 0; bool adv = false;
                    rc = _model.PointObj.GetLocalAxes(names[i], ref a, ref b2, ref c, ref adv);    // [UNVERIFIED-API]
                    list.Add(new SourceSupport(names[i], x, y, z, r, rc != 0 ? (bool?)null : (adv || a != 0 || b2 != 0 || c != 0)));
                }
                return OperationResult<IReadOnlyList<SourceSupport>>.Success(list);
            }
            catch (Exception ex) { return OperationResult<IReadOnlyList<SourceSupport>>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-supports"); }
        }

        public OperationResult<IReadOnlyList<SourceCombination>> ReadCombinations()
        {
            if (_model == null) return NotOpen<IReadOnlyList<SourceCombination>>("isolated-combos");
            try
            {
                int n = 0; string[] names = new string[0];
                int rc = _model.RespCombo.GetNameList(ref n, ref names);                           // [UNVERIFIED-API]
                if (rc != 0) return OperationResult<IReadOnlyList<SourceCombination>>.Failure("RespCombo.GetNameList returned non-zero.", "isolated-combos", apiReturnCode: rc);
                var list = new List<SourceCombination>();
                for (int i = 0; i < n; i++)
                {
                    int t = -1;
                    rc = _model.RespCombo.GetTypeOAPI(names[i], ref t);                            // [UNVERIFIED-API]
                    var type = rc != 0 ? SourceComboType.Unknown : t switch
                    {
                        0 => SourceComboType.LinearAdditive, 1 => SourceComboType.Envelope, 2 => SourceComboType.AbsoluteAdditive,
                        3 => SourceComboType.Srss, 4 => SourceComboType.RangeAdditive, _ => SourceComboType.Unknown,
                    };
                    list.Add(new SourceCombination(names[i], type, rc != 0 ? "rc=" + rc : t.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                }
                return OperationResult<IReadOnlyList<SourceCombination>>.Success(list);
            }
            catch (Exception ex) { return OperationResult<IReadOnlyList<SourceCombination>>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-combos"); }
        }

        /// <summary>R1-T3j: the analysis type of every load case (read only; the enum name is classified by <see cref="SourceLoadCase.Classify"/>).</summary>
        public OperationResult<IReadOnlyList<SourceLoadCase>> ReadLoadCaseTypes()
        {
            if (_model == null) return NotOpen<IReadOnlyList<SourceLoadCase>>("isolated-case-types");
            try
            {
                int n = 0; string[] names = new string[0];
                int rc = _model.LoadCases.GetNameList(ref n, ref names);                           // [UNVERIFIED-API]
                if (rc != 0) return OperationResult<IReadOnlyList<SourceLoadCase>>.Failure("LoadCases.GetNameList returned non-zero.", "isolated-case-types", apiReturnCode: rc);
                var list = new List<SourceLoadCase>();
                for (int i = 0; i < n; i++)
                {
                    eLoadCaseType t = default; int sub = 0;
                    rc = _model.LoadCases.GetTypeOAPI(names[i], ref t, ref sub);                   // [UNVERIFIED-API] read-only
                    list.Add(new SourceLoadCase(names[i], rc != 0 ? "rc=" + rc : t.ToString()));   // unreadable -> Unknown -> not importable
                }
                return OperationResult<IReadOnlyList<SourceLoadCase>>.Success(list);
            }
            catch (Exception ex) { return OperationResult<IReadOnlyList<SourceLoadCase>>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-case-types"); }
        }

        /// <summary>R1-T3j: the cases and nested combinations of one combination (read only; scale factors are not used).</summary>
        public OperationResult<IReadOnlyList<SourceComboItem>> ReadCombinationItems(string combination)
        {
            if (_model == null) return NotOpen<IReadOnlyList<SourceComboItem>>("isolated-combo-items");
            try
            {
                int n = 0; eCNameType[] types = new eCNameType[0]; string[] names = new string[0]; double[] sf = new double[0];
                int rc = _model.RespCombo.GetCaseList(combination, ref n, ref types, ref names, ref sf);   // [UNVERIFIED-API] read-only
                if (rc != 0) return OperationResult<IReadOnlyList<SourceComboItem>>.Failure("RespCombo.GetCaseList returned non-zero.", "isolated-combo-items", apiReturnCode: rc);
                var list = new List<SourceComboItem>();
                for (int i = 0; i < n; i++) list.Add(new SourceComboItem(names[i], types[i] == eCNameType.LoadCombo));
                return OperationResult<IReadOnlyList<SourceComboItem>>.Success(list);
            }
            catch (Exception ex) { return OperationResult<IReadOnlyList<SourceComboItem>>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-combo-items"); }
        }

        public OperationResult<bool> SelectForOutput(IReadOnlyCollection<string> cases, IReadOnlyCollection<string> combinations)
        {
            if (_model == null) return NotOpen<bool>("isolated-select");
            try
            {
                foreach (var c in cases)
                {
                    int rc = _model.Results.Setup.SetCaseSelectedForOutput(c, true);               // [UNVERIFIED-API] the disposable copy only
                    if (rc != 0) return OperationResult<bool>.Failure($"SetCaseSelectedForOutput({c}) returned non-zero.", "isolated-select", apiReturnCode: rc);
                }
                foreach (var c in combinations)
                {
                    int rc = _model.Results.Setup.SetComboSelectedForOutput(c, true);              // [UNVERIFIED-API] the disposable copy only
                    if (rc != 0) return OperationResult<bool>.Failure($"SetComboSelectedForOutput({c}) returned non-zero.", "isolated-select", apiReturnCode: rc);
                }
                return OperationResult<bool>.Success(true);
            }
            catch (Exception ex) { return OperationResult<bool>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-select"); }
        }

        public OperationResult<IReadOnlyList<SourceReactionRow>> ReadReactions(IReadOnlyList<string> supportNames)
        {
            if (_model == null) return NotOpen<IReadOnlyList<SourceReactionRow>>("isolated-reactions");
            try
            {
                var list = new List<SourceReactionRow>();
                foreach (var name in supportNames)
                {
                    int n = 0;
                    string[] obj = new string[0], elm = new string[0], lc = new string[0], st = new string[0];
                    double[] sn = new double[0], f1 = new double[0], f2 = new double[0], f3 = new double[0], m1 = new double[0], m2 = new double[0], m3 = new double[0];
                    int rc = _model.Results.JointReact(name, eItemTypeElm.ObjectElm, ref n, ref obj, ref elm,  // [UNVERIFIED-API]
                        ref lc, ref st, ref sn, ref f1, ref f2, ref f3, ref m1, ref m2, ref m3);
                    if (rc != 0) return OperationResult<IReadOnlyList<SourceReactionRow>>.Failure($"Results.JointReact({name}) returned non-zero.", "isolated-reactions", apiReturnCode: rc);
                    for (int i = 0; i < n; i++)
                        list.Add(new SourceReactionRow(name, lc[i], st[i] ?? "", sn[i], f1[i], f2[i], f3[i], m1[i], m2[i], m3[i]));
                }
                return OperationResult<IReadOnlyList<SourceReactionRow>>.Success(list);
            }
            catch (Exception ex) { return OperationResult<IReadOnlyList<SourceReactionRow>>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-reactions"); }
        }

        public OperationResult<bool> CloseWithoutSaving()
        {
            if (_closed) return OperationResult<bool>.Success(true);
            var app = _app; var model = _model;
            _app = null; _model = null;
            try
            {
                if (app == null) { _closed = true; return OperationResult<bool>.Success(true); }
                int rc = app.ApplicationExit(false);                                               // [UNVERIFIED-API] FileSave = false: the copy is never saved
                if (rc != 0) return OperationResult<bool>.Failure("ApplicationExit(false) returned non-zero.", "isolated-close", apiReturnCode: rc);
                _closed = true;
                return OperationResult<bool>.Success(true);
            }
            catch (Exception ex) { return OperationResult<bool>.Failure($"{ex.GetType().Name}: {ex.Message}", "isolated-close"); }
            finally
            {
                ReleaseIfCom(model); ReleaseIfCom(app);
                GC.Collect(); GC.WaitForPendingFinalizers();
            }
        }

        public void ReleaseWithoutExit()
        {
            var app = _app; var model = _model;
            _app = null; _model = null; _closed = true;
            ReleaseIfCom(model); ReleaseIfCom(app);   // AUD-R1-034: references only; no ApplicationExit
            GC.Collect(); GC.WaitForPendingFinalizers();
        }

        private static void ReleaseIfCom(object? o)
        {
            if (o == null) return;
            try { if (Marshal.IsComObject(o)) Marshal.FinalReleaseComObject(o); }
            catch (Exception) { }
        }
    }
#endif
}
