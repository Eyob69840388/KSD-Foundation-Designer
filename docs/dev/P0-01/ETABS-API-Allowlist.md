# ETABS API allowlist: P0-01 (read-only)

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
| P | Process name `ETABS` (observer) | `ETABS.exe` | Process ownership evidence | yes | | | n/a | Confirm the exact process name per version |

**Runtime assumption to confirm:** releasing the adapter's COM references (`Marshal.FinalReleaseComObject` on the `cOAPI` and `cSapModel` wrappers) does not close ETABS or the model. This is checked in runbook §4 step 4.

## Proposed read-only model fingerprint (not implemented; for P0-02 approval)

The current gate cannot prove that the in-memory model is unchanged (PM review #4, finding 5). Proposed additional evidence:
- **Object inventory:** before and after counts and sorted name lists of points, frames, areas, load patterns, load cases and combinations, using read-only `Count`/`GetNameList` members.
- **Definition-table digest:** a SHA-256 of normalized read-only database table exports for a fixed set of definition tables (materials, sections, load cases), read before and after.
- **Display-state check:** the present units and the output case/combination selection read before and after; nothing is set.

Each needs new allowlist entries and live confirmation that the read itself changes no display or selection state. It must be accepted by the PM before implementation. Until then, the narrowed claim in runbook §0 applies.
