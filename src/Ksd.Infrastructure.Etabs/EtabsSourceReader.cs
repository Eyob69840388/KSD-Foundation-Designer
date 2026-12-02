using System;
using System.Collections.Generic;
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
    public sealed class EtabsSourceReader : ISourceReader
    {
        public const string EtabsProgId = "CSI.ETABS.API.ETABSObject"; // [UNVERIFIED-API]

#if KSD_ETABS_API
        private cOAPI? _app;
        private cSapModel? _model;

        public string AdapterDescription =>
            "EtabsSourceReader (ETABSv1 " + typeof(cSapModel).Assembly.GetName().Version + ", " +
            (Environment.Is64BitProcess ? "x64" : "x86") + ", CLR " + Environment.Version + ")";

        public OperationResult<bool> AttachToRunningInstance()
        {
            object? helperObj = null;
            try
            {
                cHelper helper = new Helper();                         // [UNVERIFIED-API]
                helperObj = helper;
                _app = helper.GetObject(EtabsProgId);                  // [UNVERIFIED-API] attaches; does not start ETABS
                if (_app == null)
                {
                    ReleaseAll();
                    return OperationResult<bool>.Failure(
                        "No running ETABS instance registered for API attach. Start ETABS manually and open the disposable fixture.",
                        "etabs-attach", retryable: true);
                }
                _model = _app.SapModel;                                // [UNVERIFIED-API]
                if (_model == null)
                {
                    ReleaseAll();                                      // finding 3: no partial references retained
                    return OperationResult<bool>.Failure("Attached, but SapModel is null.", "etabs-attach");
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
#endif

        public void Dispose() => Detach();
    }
}
