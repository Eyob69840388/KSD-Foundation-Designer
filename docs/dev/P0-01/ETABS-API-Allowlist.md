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
