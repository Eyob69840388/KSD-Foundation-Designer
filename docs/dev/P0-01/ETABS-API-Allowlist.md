# ETABS API allowlist: P0-01 and Batch 06 (read-only)

**Status: UNVERIFIED.** These are the only CSI members the KSD adapter may use in P0-01. The static test `EtabsApiAllowlistAuditTests` enforces the list, and the denylist test `ForbiddenEtabsApiAuditTests` rejects mutating members.

Names and shapes follow the publicly documented ETABS v1 OAPI naming. They have been compiled only against the compile-shape stub (`tests/EtabsApiCompileShapeStub`), **never against the real CSI assembly**. The operator completes the "Confirmed" columns on the Windows test PC (runbook §3, P0-01-C).

Adding a member requires all of the following:
- a change to this table;
- a change to `EtabsApiAllowlistAuditTests.Allowlist`;
- the `[UNVERIFIED-API]` tag in code;
- live confirmation before use in a gated test.

| # | Member (as used) | Assumed shape | Intended use | Read-only? | Confirmed exists (22.5 / 22.7) | Confirmed signature | Return-code convention | Notes |
|---|---|---|---|---|---|---|---|---|
| 1 | `new ETABSv1.Helper()` (`cHelper`) | class implementing `cHelper` | API entry helper | yes (no model access) | | | n/a | |
| 2 | `cHelper.GetObject(string)` | `cOAPI GetObject(string typeName)` with `"CSI.ETABS.API.ETABSObject"` | Attach to a **running** instance; must not start ETABS | must be confirmed | | | null on failure? | Record behaviour when 0 or 2 instances are running |
| 3 | `cOAPI.SapModel` | property `cSapModel` | Model handle | yes | | | n/a | |
| 4 | `cSapModel.GetVersion(ref string, ref double)` | `int` return (0 = OK) | Program version | yes | | | | |
| 5 | `cSapModel.GetModelFilename(bool IncludePath)` | `string` | Model file path | yes | | | n/a | Verify path form (long/short, drive/UNC) |
| 6 | `cSapModel.GetModelIsLocked()` | `bool` | Lock (analysis-run) indicator; **not** proof of result availability | yes | | | n/a | |
| 7 | `cSapModel.GetPresentUnits()` | `eUnits` enum | Present units | yes | | | n/a | Must not be confused with `SetPresentUnits` (forbidden) |
| 8 | `cSapModel.PointObj.GetNameList(ref int, ref string[])` | `int` (0 = OK) | Batch 06: list joints | yes | | | | |
| 9 | `cPointObj.GetRestraint(string, ref bool[6])` | `int` | Batch 06: identify supports | yes | | | | |
| 10 | `cPointObj.GetCoordCartesian(string, ref x, ref y, ref z, "Global")` | `int`; present units | Batch 06: support coordinates | yes | | | | |
| 11 | `cPointObj.GetLocalAxes(string, ref a, ref b, ref c, ref bool)` | `int` | Batch 06: reject rotated joint axes | yes | | | | |
| 12 | `cSapModel.RespCombo.GetNameList(ref int, ref string[])` | `int` | Batch 06: list combinations | yes | | | | |
| 13 | `cCombo.GetTypeOAPI(string, ref int)` | `int`; 0 linear add, 1 envelope, 2 abs add, 3 SRSS, 4 range | Batch 06: concurrency gate | yes | | | | Confirm the type codes |
| 14 | `cAnalysisResults.JointReact(name, eItemTypeElm.ObjectElm, ref n, ref obj, ref elm, ref case, ref stepType, ref stepNum, ref F1..M3)` | `int`; present units; joint local axes; reaction on the structure | Batch 06: six-component reactions of the cases/combinations **already selected by the operator** | yes (selection not changed) | | | | Confirm the step type for linear combinations, the sign convention and the units |
| 15 | `cHelper.GetObjectProcess(string, int)` | `cOAPI GetObjectProcess(string typeName, int pid)` with `"CSI.ETABS.API.ETABSObject"` | Batch 11A-C1 F-3: attach to a normally started ETABS by process ID when `GetObject` returns null (no instance registered for the API). Used only for an operator-given PID or the single running ETABS; several instances are refused | yes (attach only; must not start ETABS) | 22.7: worked live (Batch 11A operator session); 22.5 not tested | | null on failure | Never guesses between instances; preserves model identity, lock, read-only and hash checks |
| P | Process name `ETABS` (observer) | `ETABS.exe` | Process ownership evidence | yes | | | n/a | Confirm the exact process name per version |

**Runtime assumption to confirm:** releasing the adapter's COM references (`Marshal.FinalReleaseComObject` on the `cOAPI` and `cSapModel` wrappers) does not close ETABS or the model. This is checked in runbook §4 step 4.

## Proposed read-only model fingerprint (not implemented; for P0-02 approval)

The current gate cannot prove that the in-memory model is unchanged (PM review #4, finding 5). Proposed additional evidence:
- **Object inventory:** before and after counts and sorted name lists of points, frames, areas, load patterns, load cases and combinations, using read-only `Count`/`GetNameList` members.
- **Definition-table digest:** a SHA-256 of normalized read-only database table exports for a fixed set of definition tables (materials, sections, load cases), read before and after.
- **Display-state check:** the present units and the output case/combination selection read before and after; nothing is set.

Each needs new allowlist entries and live confirmation that the read itself changes no display or selection state. It must be accepted by the PM before implementation. Until then, the narrowed claim in runbook §0 applies.

**Batch 06:** KSD never calls `Results.Setup` (output selection) or `DatabaseTables`. `EtabsApiAllowlistAuditTests.Reaction_reads_use_only_allowlisted_sub_members_and_never_touch_output_setup` enforces this.

## EV-04C-I02 addendum: controlled output-selection transaction (TEST-ONLY, PM-authorized)

The default read path is unchanged. `EtabsSourceReader.cs` still never touches `Results.Setup`, and the Batch 06 audit still enforces this.

One gated site, `EtabsSourceReader.OutputSelection.cs`, may use the members below. It is audited by `OutputSelectionAuditTests`.

| Member | Kind | Purpose |
|---|---|---|
| `LoadCases.GetNameList` | read | capture: all load cases |
| `RespCombo.GetNameList` | read | capture: all combinations |
| `Results.Setup.GetCaseSelectedForOutput` / `GetComboSelectedForOutput` | read | capture and verify the original selection |
| `Results.Setup.SetCaseSelectedForOutput` / `SetComboSelectedForOutput` | **controlled** | select only the required items; restore each item individually |
| `Analyze.GetCaseStatus` | read | diagnostics when a results read fails with the selection verified |

**Gate.** All of the following are required:
- `KSD_ALLOW_OUTPUT_SELECTION_TRANSACTION=1`;
- a registered absolute disposable `.EDB` path and its SHA-256, both of which must match the attached model and the saved file;
- the lock gate and before/after file hash of the protected session;
- the transaction must be invoked explicitly by `Ksd.Etabs.Extract` (`--select-combos/--select-cases --registered-sha256`).

**Never used:** `DeselectAllCasesAndCombosForOutput`, `Save`, `SetModelIsLocked`, `RunAnalysis` and `Unlock`. The WPF app, the plug-in and the smoke tool cannot request the transaction (audited).

**Status:** every member is [UNVERIFIED-API] until the Windows rerun of EV-04C-I02 row 8.

## EV-04C-R02 addendum: read-only display-selection getters (TEST-ONLY diagnostic)

Two read-only members were added at the same gated site (`EtabsSourceReader.OutputSelection.cs`), used only by `Ksd.Etabs.Extract --diagnose`:

| Member | Kind | Purpose |
|---|---|---|
| `DatabaseTables.GetLoadCasesSelectedForDisplay` | read | diagnostic: load cases in the display (Show Tables) selection |
| `DatabaseTables.GetLoadCombinationsSelectedForDisplay` | read | diagnostic: combinations in the display selection |

- **Gate:** the same as the I02 transaction.
- **Banned everywhere (audited by `EV04C_R02_DiagnosticTests`):** `Set*SelectedForDisplay`, `SetTableForEditing*` and `ApplyEditedTables`. `DatabaseTables` may appear only in the gated site.
- **Status:** both members are [UNVERIFIED-API]. Their signatures are assumed and not yet compiled against the real DLL; the R02 diagnostic step P3 is the first check.
- **I02 correction:** the Results.Setup Get read-back is not evidence that the ETABS display selection, later results-read behaviour or the modified state were restored (EV-04C-I02 R4; EV-04C-R02 §3.1).

## R1-CI4 addendum: option C, isolated-copy extraction (PO decision, PM log 2026-12-29 19:10)

**I02 and R02 sites disabled.** `EtabsSourceReader.OutputSelection.cs` now refuses every grant and has no CSI code. An attached ETABS session receives no `Results.Setup` or `DatabaseTables` call. `Ksd.Etabs.Extract` refuses `--select-combos`, `--select-cases`, `--diagnose` and `--inject-failure-after-select` before it attaches. The diagnostic tooling stays on `research/ev-04c-r02`.

### Live session: read-only members, in the plug-in only (`tools/Ksd.Etabs.Plugin/cPlugin.cs`)

Exactly these members may be used, and no `Set*`, `Clear*`, `Deselect*`, `Delete*`, `Save*`, `Run*` or `Unlock*` call may appear anywhere in the plug-in.

Frozen criterion G2 is met in four ways:
- **G2.1, type separation.** The members below sit in one wrapper, `LiveModelReads`, which implements `ILiveModelReads` (`src/Ksd.Abstractions/LiveSelectionFile.cs`). That interface has exactly these six reads. `LiveSessionReader.Read` is the only code that calls it. The extraction (`IsolatedCopyExtraction`) receives only the data that was read, and has no handle on the live session.
- **G2.2, recording-fake guard.** `CI4_IsolatedCopyTests.G2_guard_*` uses a `DispatchProxy` over `ILiveModelReads` that records every call and fails on any member outside the allowlist. It runs on the happy path and on every live failure path, in both modes.
- **G2.3, mutation.** Locally, adding `SetComboSelectedForOutput` or `JointReact` to the live path made 15 and 13 tests fail respectively, the guard tests among them.
- **G2.4, static scan.** `EtabsPluginLauncherAuditTests.Plugin_uses_only_the_contract_and_read_only_live_members_each_tagged_unverified` and `CI4_StaticScanTests`.

| Member | Kind | Purpose |
|---|---|---|
| `GetModelFilename(true)` | read | model path (unchanged) |
| `GetModelIsLocked()` | read | live lock state (the gate: "save and re-run the analysis first") |
| `GetPresentUnits()` | read | units of the point coordinates |
| `Analyze.GetCaseStatus` | read | live run status of every case |
| `SelectObj.GetSelected(ref n, ref int[] type, ref string[] name)` | read, **new** | the selected objects; type 1 = point |
| `PointObj.GetCoordCartesian(name, ref x, ref y, ref z, "Global")` | read | coordinates of each selected point |

### Separate instance on the disposable copy only (`src/Ksd.Infrastructure.Etabs/EtabsIsolatedCopySession.cs`)

Audited by `IsolatedCopyAuditTests`. In `ForbiddenEtabsApiAuditTests`, this file is the only exception, and only for the members marked **new** or **copy only** below.

| Member | Kind | Purpose |
|---|---|---|
| `cHelper.CreateObjectProgID("CSI.ETABS.API.ETABSObject")` | **new** | a new instance object. `GetObject` and `GetObjectProcess` are never used here |
| `cOAPI.ApplicationStart()` | **new, copy only** | starts the separate instance |
| `cSapModel.File.OpenFile(copyModelPath)` | **new, copy only** | opens the copy in the per-run folder, never the original |
| `GetVersion`, `GetModelFilename`, `GetModelIsLocked`, `GetPresentUnits` | read | identity; the path must be the copy's, and the copy must be locked |
| `Analyze.GetCaseStatus` | read | every case at status 4 |
| `PointObj.GetNameList`, `GetRestraint`, `GetCoordCartesian`, `GetLocalAxes` | read | supports and the consistency check (name, coordinates within 1 mm) |
| `RespCombo.GetNameList`, `GetTypeOAPI` | read | combinations |
| `RespCombo.GetCaseList(name, ref n, ref eCNameType[], ref string[], ref double[])` | read, **R1-T3j** | the cases and nested combinations of each combination, to refuse any containing a nonlinear case (PM log 2026-12-30 19:20, ruling 1). Approved by the PO as [UNVERIFIED-API] read-only (PM log, `RespCombo.GetCaseList` entry). Scale factors are not used |
| `LoadCases.GetNameList`, `LoadCases.GetTypeOAPI(name, ref eLoadCaseType, ref int)` | read, **R1-T3j** | the analysis type of every case. Classified by its enum name (`SourceLoadCase.Classify`): "Nonlinear…" and staged construction are nonlinear; a type not known to be linear, or one that cannot be read, also makes a combination not importable. `GetTypeOAPI` is a **new member** (needed by ruling 1; for PM confirmation); the 3-argument shape is assumed |
| `Results.Setup.SetCaseSelectedForOutput(name, true)` / `SetComboSelectedForOutput(name, true)` | **copy only** | select the combinations (and any requested cases). Per R02 D2 to D4 this also enters the copy's display selection, which is what JointReact reads |
| `Results.JointReact` | read | reactions of the selected points |
| `cOAPI.ApplicationExit(false)` | **new, copy only** | Always FileSave = false. Called once on every path, including failures, with a time-out (1 min). If it fails or times out, KSD ends **only the PID it started** (`EtabsProcesses.EndProcess`, `src/Ksd.Infrastructure.Local`; not a CSI member; refused for a non-ETABS process, never the live PID, never by name). The run is then BLOCKED (frozen F12) |

- **Path check (G3):** the copy's `GetModelFilename` must lie inside this run's folder before any `Set` or `Results` call. Otherwise BLOCKED, with 0 `Set` calls.
- **Units (K8):** `GetPresentUnits` and `GetModelIsLocked` are read again after `JointReact`. A change gives BLOCKED.
- **Sequential mode (19:30):** no CSI call is involved. KSD counts the ETABS processes in the user's Windows session (`EtabsProcesses.CountInUserSession`) and waits for 0; it never closes them.

- **Never used:** `Save`, `SetModelIsLocked`, `RunAnalysis`, `Unlock`, `DeleteResults`, `SetRunCaseFlag`, `SetPresentUnits`, `DeselectAllCasesAndCombosForOutput`, `DatabaseTables` or `SelectObj`.
- **Status:** every member is [UNVERIFIED-API]. They have been compiled only against the compile-shape stub. `docs/dev/CI-4/NATIVE-TEST-CI4.md` is the first live check.
- **AGENTS.md exception (R1-T3f, PM log 2026-12-29 20:10, item 1):** `OpenFile`, `ApplicationStart` and `ApplicationExit(false)` are permitted only on the instance KSD started for the run, after the path check. They stay forbidden on every other instance. `T3f_AgentsExceptionTests` pins this:
  - the three calls appear only in this file;
  - none of them is in the live-session code;
  - the path KSD opens is checked to lie inside the run folder before `OpenFile`, and G3 runs before any Set or Results call.
- **Positive identification (R1-T3g, PM log 2026-12-29 20:50, AUD-R1-034):** before `OpenFile`, the started instance's PID must be known, must not be the live PID, and must be the only ETABS process that appeared since before `ApplicationStart`. Otherwise KSD releases the API object without `ApplicationExit` (`ReleaseWithoutExit`) and opens nothing. `ApplicationExit(false)` is called only in `CloseWithoutSaving`, only for an identified instance; a failed `ApplicationStart` or a late start is released, never exited.
