# EV-04C-I02: targeted Windows acceptance (F-EV04-1, F-EV04-2 corrections)

- **Branch:** `dev/ev-04c-i02-windows-corrections`
- **Tested commit:** c6c59d9c6fbf35d5aa2880f2dcfef6963233d9c1
- **Date:** 2026-12-08
- **Environment:** Windows 11 Pro, ETABS Ultimate 22.7.0, ETABSv1.dll 2.10.0.0 from the ETABS 22 installation (SHA-256 recorded in `01-build.txt`).
- **Disposable model:** `C:\KSD-11A\EV04\etabs-disposable\B06-F01-EV04.EDB`, already analysed. It was opened in one ETABS instance (PID 36116) and Run was not pressed.
- **Instructions followed:** `docs/dev/EV-04/WINDOWS-TEST-PROMPT-EV-04C-I02.md`, plus the PM decision of 2026-12-08 on how R3–R5 and R8 are recorded.

The rows that already passed at ded1072 were not repeated (row 5 engineering spot checks, rows 6, 7, 10). The ETABS rows were run once each and not repeated after the R4 finding, as the PM decided. No source code, tests or tolerances were changed.

## Row register

| Row | Result | Summary |
|---|---|---|
| R1 Real-API build | **PASS** | The solution and `tools/Ksd.Etabs.Extract` both build against the real ETABSv1.dll with 0 errors and 0 warnings. The new CSI members compile. |
| R2 Full regression | **PASS** | 559 passed, 0 failed, 0 skipped (Core 345, Persistence 31, P0 86, Presentation 67, Reporting 30). |
| R3 PID reaction extraction | **PASS (numerical extraction)** | Verdict PASS. The log shows "Original output selection captured", "set and verified", "Reaction rows read: 2" and "restored and verified". ULS1 matches row 3.3. `baselineRc` = 1. The .EDB hash and lock state were unchanged. |
| R4 Original selection restored | **FAIL** | After R3, the ETABS Show Tables selection differs from the R3 baseline screenshot. |
| R5 Failure-path restoration | **CONDITIONAL PASS (from the post-R3 state)** | Verdict BLOCKED with no snapshot. The log shows the injected failure and "Original output selection restored and verified". The Show Tables selection equals its state just before R5, which is the post-R3 state, not the R3 baseline. The hash was unchanged. |
| R6 Gate refusals | **PASS** | With the variable unset: BLOCKED, "not authorized ... Nothing was attached or changed". With a wrong `--registered-sha256`: BLOCKED, "differs from the registered ... Output selection not changed". The hash and Show Tables selection were unchanged. |
| R7 Project rejection and recovery (F-EV04-1) | **PASS** | The rejection message is exactly as expected. In the same instance, the current project and "unsaved changes" are kept, edits raise no error and update the status bar, and both New and Open of a production project work. |
| R8 Production restrictions | **PASS (WPF), extractor part: observed state difference** | Without the variable, the TEST-ONLY profile is not offered and the production project shows no PASS. The extractor without the variable or `--select-combos` did not change the selection, but the result differs from the original rc 1 (see below). This is a state difference, not an authorization failure. |
| R9 Plug-in smoke | **NOT RUN** | `git diff --stat ded1072..HEAD -- tools/Ksd.Etabs.Plugin` is empty. |

## R3: PID reaction extraction (`row8/`)

**Command:**

```
Ksd.Etabs.Extract --fixture C:\KSD-11A\EV04\etabs-disposable\B06-F01-EV04.EDB --out C:\KSD-11A\EV04I02\row8 --etabs-pid 36116 --select-combos SLS1,ULS1 --registered-sha256 AA11735F…DA60
```

The command ran with `KSD_ALLOW_OUTPUT_SELECTION_TRANSACTION=1`.

**Transaction summary:** `captured=True; changed=True; restoreVerified=True; restorationFailed=False; baselineRc=1; accepted=True`

| Step | Value |
|---|---|
| Baseline read with the original selection | `Results.JointReact` rc = 1 (the original F-EV04-2 failure) |
| Original API selection captured | case:Dead=on, case:Live=on, case:Modal=on, case:~LLRF=on, combo:ULS1=off, combo:SLS1=off, combo:ENV1=off |
| Set and verified | only combo:ULS1, combo:SLS1 |
| Reaction rows read | 2 |
| Restore | "Original output selection restored and verified" |

**Raw ULS1 reaction at support 1** (N, mm; reaction-on-structure): F1 = −75 000, F2 = 0, F3 = +2 100 000, M1 = 0, M2 = −225 000 000, M3 = 0. In kN and kNm: F1 −75, F3 +2100, M2 −225.

**Raw SLS1 reaction:** F1 = −50 kN, F3 = +1500 kN, M2 = −150 kNm.

**Transferred to the founding centroid** (`ReactionImport.Map`, F01, founding level −0.6 m), checked with `Batch06_ReactionImportTests.Live_snapshots_match_fixture_equilibrium_when_present` within ±0.01:

| Quantity | Row 3.3 benchmark | Transferred value |
|---|---|---|
| Fx | 75 kN | 75 kN |
| Fz | −2100 kN | −2100 kN |
| My | 270 kNm | 270 kNm |

The check reported "LIVE ETABS VALIDATION PASSED: B06-reactions-20261208T180740Z.json (B06-F01)". The snapshot was copied into the local `evidence/batch-06-live/` only for that test run and removed afterwards (see `row8/row33-comparison.txt`).

**Hashes and lock state:**
- .EDB SHA-256 before and after: AA11735FC242B01EA42AF6559DA146A67E2D6A005D62F28973E78EE011D2DA60.
- Lock state: locked = true in both metadata reads.
- Snapshot SHA-256: c18ede3057815a0be2e9522a007c334c23221e0207841551ecec57bc312a9b68.

## R4: state difference after R3 (FAIL)

| Show Tables (Display > Show Tables) | Before R3 (`screens/R3-selection-before*.jpg`) | After R3 (`screens/R4-*.jpg`) |
|---|---|---|
| Load patterns | 3 of 3 | 3 of 3 |
| Load cases (results) | 0 of 3 | 3 of 3 |
| Combos | 0 of 3 | 2 of 3 (SLS1, ULS1 highlighted) |

**What the extractor logged:** the API selection values it captured (cases on, combos off) were restored and verified by readback.

**What was observed afterwards:**
- The ETABS Show Tables selection did not return to its baseline.
- Results reads with the restored selection now behave differently. The baseline read returned rc 1 in R3, but rc 0 with 5 rows in R5. In R8, without any transaction, the read also returned rc 0 with 5 rows, including the combos SLS1 and ULS1.
- On closing, ETABS reported "B06-F01-EV04 has changed. Save current changes?". The prompt was answered No (`screens/close-save-prompt.jpg`).

**Interpretation:** the readback of the captured selection does not cover all the ETABS state that changed. The cause has not been diagnosed and was not addressed in this session.

**Observation, not assumed to be a cause:** during the R4 check, a mis-click in the Set Combo Selection dialog highlighted ENV1 in the list. The dialog was closed with Escape, nothing was applied, and the combo count still read 2 of 3 afterwards. The 3 of 3 / 2 of 3 counts had already been seen in the Show Tables dialog before that dialog was opened.

## R5: injected failure (`row-r5/`)

- **Transaction summary:** `captured=True; changed=True; restoreVerified=True; restorationFailed=False; baselineRc=0; accepted=False`
- **Verdict:** BLOCKED, with no snapshot written.
- **Log:** "FAIL[injected] TEST-ONLY injected failure after selection (restoration check)" and "Original output selection restored and verified".
- **Diagnostics line:** "case Dead/Live/Modal/~LLRF run status 4".
- **Wording observation:** for the injected path, the message also says "output selection is therefore not the cause". That conclusion does not apply to an injected failure.
- **Selection and hash:** Show Tables read 3 of 3 / 2 of 3 both before and after R5. The hash was unchanged.

## R6: gate refusals (`row-r6/`)

Both runs exited with code 2. The wrong-hash run attached, refused, detached, and left the hash unchanged. Show Tables read 3 of 3 / 2 of 3 afterwards, unchanged.

## R7: project rejection and recovery (`screens/R7-*`)

The app was started without `KSD_ALLOW_TEST_PROFILE`; it was unset at process, user and machine level. Steps:

1. Opened the production copy `EV04-MethodB-F01-PRODUCTION.ksdproj`. Edited Number to R7-1; the status bar showed "unsaved changes".
2. Opened the TEST-ONLY copy `EV04-MethodB-F01-production-copy.ksdproj`. The app asked "Discard unsaved changes?" and I answered Yes.
3. The app showed: "Could not open the project: Code profile 'ETH-EC-2015-TEST-ONLY' is not available. The current project is unchanged."
4. After that, the status bar still showed "EV04 Method B PRODUCTION … unsaved changes", and Number was still R7-1.
5. Edited Engineer: no error. Edited the allowable SLS pressure from 250 to 260: no error, and the status bar changed to "0 designed, 1 stale".
6. New, then Open of the production copy: both worked.

Nothing was saved. The project copy hashes were unchanged (CA69CD74…AC75, B7FE0FC0…4D27).

## R8: production restrictions

- **Profile:** the Project setup Code profile note reads "Available: ETH-EC-2015" only (`screens/R8-profile-offered-production-zoom.jpg`).
- **Production Review (F-1):** overall "BLOCKED - CALCULATED FAIL". All 17 check rows have a formal status of Blocked (8) or NotVerified (9), with no PASS (`screens/R8-production-review*.{jpg,txt}`).
- **Extractor without the variable or `--select-combos`** (`row-r8-extract/`):
  - Verdict PASS, "Reaction rows read: 5 (output selection not changed by KSD)".
  - Show Tables was unchanged at 3 of 3 / 2 of 3.
  - The original rc 1 was not reproduced because of the post-R3 state difference described under R4. This is recorded as a state difference, not an authorization failure.

## Hashes

| Item | SHA-256 |
|---|---|
| Disposable .EDB (start of I02, after R3/R5/R6/R8, after close) | AA11735FC242B01EA42AF6559DA146A67E2D6A005D62F28973E78EE011D2DA60 |
| Master fixture `C:\KSD-B06\fixture-master\B06-F01.EDB` | 67DAA44F934441B3529016BAA45F1BACDE2014B25B19747E81AAC8A82CB4E59D (unchanged) |

## Close

- The user confirmed that no real model was open before ETABS PID 36116 was closed.
- The save prompt was answered No.
- The KSD app was closed with no unsaved changes.
- No real model was opened, saved, analysed, unlocked or closed.

Raw evidence, including the .ksdproj copies, is in `C:\KSD-11A\EV04I02\`. No .EDB files, CSI DLLs or CES PDFs are committed.
