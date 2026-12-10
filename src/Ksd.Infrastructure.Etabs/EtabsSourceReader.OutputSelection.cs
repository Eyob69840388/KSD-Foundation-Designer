using System;
using System.Collections.Generic;
using System.IO;
using Ksd.Abstractions;
#if KSD_ETABS_API
using ETABSv1;
#endif

namespace Ksd.Infrastructure.Etabs
{
    /// <summary>
    /// EV-04C-I02: the ONLY place where KSD may change the ETABS analysis-results output selection (Results.Setup), and only
    /// through the controlled transaction in Ksd.Application.OutputSelectionTransaction (capture, select, read, restore, verify).
    /// Gate (all required, checked here in addition to the caller's path + saved-file SHA-256 check):
    ///   * environment variable KSD_ALLOW_OUTPUT_SELECTION_TRANSACTION = "1" (TEST-ONLY);
    ///   * a valid <see cref="OutputSelectionAuthorization"/> naming the registered disposable .EDB;
    ///   * the attached model's file path is that registered path.
    /// Never saves, unlocks, analyses or modifies the model; DeselectAllCasesAndCombosForOutput is never used (items are set and
    /// restored individually). EV-04C-R02 adds two read-only DatabaseTables display-selection getters for the diagnostic. Static audit: <c>OutputSelectionAuditTests</c>. The default read path (EtabsSourceReader.cs) is unchanged.
    /// </summary>
    public sealed partial class EtabsSourceReader : IOutputSelectionCapable
    {
        public IOutputSelectionPort? GrantOutputSelection(OutputSelectionAuthorization authorization, out string? refusal)
        {
            refusal = null;
            if (authorization == null) { refusal = "No output-selection authorization."; return null; }
            if (Environment.GetEnvironmentVariable(OutputSelectionAuthorization.EnvironmentVariable) != "1")
            { refusal = OutputSelectionAuthorization.EnvironmentVariable + " is not \"1\" in this process (TEST-ONLY gate)."; return null; }
#if KSD_ETABS_API
            if (_model == null) { refusal = "Not attached."; return null; }
            string? path;
            try { path = _model.GetModelFilename(true); }                                   // [UNVERIFIED-API] read-only
            catch (Exception ex) { refusal = $"Model path unreadable ({ex.GetType().Name})."; return null; }
            if (string.IsNullOrWhiteSpace(path) || !string.Equals(Path.GetFullPath(path), authorization.RegisteredModelPath, StringComparison.OrdinalIgnoreCase))
            { refusal = $"Attached model '{path}' is not the registered disposable model."; return null; }
            return new EtabsOutputPort(_model);
#else
            refusal = "ETABS API not available in this build (EtabsApiDll not supplied).";
            return null;
#endif
        }

#if KSD_ETABS_API
        private sealed class EtabsOutputPort : IOutputSelectionPort, IOutputDisplayProbe
        {
            private readonly cSapModel _model;
            public EtabsOutputPort(cSapModel model) { _model = model; }

            public OperationResult<IReadOnlyList<string>> Names(OutputItemKind kind)
            {
                try
                {
                    int n = 0; string[] names = new string[0];
                    int rc = kind == OutputItemKind.LoadCase
                        ? _model.LoadCases.GetNameList(ref n, ref names)                      // [UNVERIFIED-API] read-only
                        : _model.RespCombo.GetNameList(ref n, ref names);                     // [UNVERIFIED-API] read-only
                    if (rc != 0) return OperationResult<IReadOnlyList<string>>.Failure($"{kind} GetNameList returned non-zero.", "etabs-output-selection", apiReturnCode: rc);
                    var list = new List<string>();
                    for (int i = 0; i < n && names != null && i < names.Length; i++) list.Add(names[i]);
                    return OperationResult<IReadOnlyList<string>>.Success(list);
                }
                catch (Exception ex) { return OperationResult<IReadOnlyList<string>>.Failure($"{ex.GetType().Name}: {ex.Message}", "etabs-output-selection"); }
            }

            public OperationResult<bool> IsSelected(OutputItemKind kind, string name)
            {
                try
                {
                    bool sel = false;
                    int rc = kind == OutputItemKind.LoadCase
                        ? _model.Results.Setup.GetCaseSelectedForOutput(name, ref sel)       // [UNVERIFIED-API] read-only
                        : _model.Results.Setup.GetComboSelectedForOutput(name, ref sel);     // [UNVERIFIED-API] read-only
                    return rc != 0 ? OperationResult<bool>.Failure($"Get{(kind == OutputItemKind.LoadCase ? "Case" : "Combo")}SelectedForOutput({name}) returned non-zero.", "etabs-output-selection", apiReturnCode: rc)
                                   : OperationResult<bool>.Success(sel);
                }
                catch (Exception ex) { return OperationResult<bool>.Failure($"{ex.GetType().Name}: {ex.Message}", "etabs-output-selection"); }
            }

            public OperationResult<bool> SetSelected(OutputItemKind kind, string name, bool selected)
            {
                try
                {
                    int rc = kind == OutputItemKind.LoadCase
                        ? _model.Results.Setup.SetCaseSelectedForOutput(name, selected)      // [UNVERIFIED-API] CONTROLLED (session state only)
                        : _model.Results.Setup.SetComboSelectedForOutput(name, selected);    // [UNVERIFIED-API] CONTROLLED (session state only)
                    return rc != 0 ? OperationResult<bool>.Failure($"Set{(kind == OutputItemKind.LoadCase ? "Case" : "Combo")}SelectedForOutput({name}, {selected}) returned non-zero.", "etabs-output-selection", apiReturnCode: rc)
                                   : OperationResult<bool>.Success(selected);
                }
                catch (Exception ex) { return OperationResult<bool>.Failure($"{ex.GetType().Name}: {ex.Message}", "etabs-output-selection"); }
            }

            // EV-04C-R02 diagnostic, read-only: the database-tables display selection (believed to be what Show Tables shows; unverified)
            public OperationResult<IReadOnlyList<string>> DisplaySelected(OutputItemKind kind)
            {
                try
                {
                    int n = 0; string[] names = new string[0];
                    int rc = kind == OutputItemKind.LoadCase
                        ? _model.DatabaseTables.GetLoadCasesSelectedForDisplay(ref n, ref names)          // [UNVERIFIED-API] read-only (EV-04C-R02)
                        : _model.DatabaseTables.GetLoadCombinationsSelectedForDisplay(ref n, ref names);  // [UNVERIFIED-API] read-only (EV-04C-R02)
                    if (rc != 0) return OperationResult<IReadOnlyList<string>>.Failure($"{kind} display selection read returned non-zero.", "etabs-output-selection", apiReturnCode: rc);
                    var list = new List<string>();
                    for (int i = 0; i < n && names != null && i < names.Length; i++) list.Add(names[i]);
                    return OperationResult<IReadOnlyList<string>>.Success(list);
                }
                catch (Exception ex) { return OperationResult<IReadOnlyList<string>>.Failure($"{ex.GetType().Name}: {ex.Message}", "etabs-output-selection"); }
            }

            public OperationResult<IReadOnlyList<string>> ResultDiagnostics()
            {
                try
                {
                    int n = 0; string[] names = new string[0]; int[] status = new int[0];
                    int rc = _model.Analyze.GetCaseStatus(ref n, ref names, ref status);    // [UNVERIFIED-API] read-only (1 not run, 2 could not start, 3 not finished, 4 finished)
                    if (rc != 0) return OperationResult<IReadOnlyList<string>>.Failure("Analyze.GetCaseStatus returned non-zero.", "etabs-output-selection", apiReturnCode: rc);
                    var list = new List<string>();
                    for (int i = 0; i < n && i < names.Length && i < status.Length; i++) list.Add($"case {names[i]} run status {status[i]}");
                    return OperationResult<IReadOnlyList<string>>.Success(list);
                }
                catch (Exception ex) { return OperationResult<IReadOnlyList<string>>.Failure($"{ex.GetType().Name}: {ex.Message}", "etabs-output-selection"); }
            }
        }
#endif
    }
}
