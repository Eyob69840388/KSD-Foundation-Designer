# T-009 (AUD-R1-009) native checks and trial package: Windows evidence

- **Run:** 2026-12-30, 05:21 to 19:15 EAT with a long break and a PC restart, on the owner's Windows PC (8 GB), ETABS 22.7.0.
- **Under test:** `dev/r1-trial-1` at `0594c20` (code `9ed58fd`). `src`, `tests` and `tools` were not changed.
- **Instruction:** PM log 2026-12-30 05:20 (T-009), 06:45 (ruling on (a)) and 06:50 (Part B).
- **Copies:** disposable copies in `C:\KSD-CI4\` only. The owner confirmed that no real project was open. "No" was answered at every save prompt when closing.
- **Redacted:** user profile names, also blacked out in one screenshot. No `.EDB`, result file, model text file or CSI DLL is included.

## Results

| Row | Status | Observed | Evidence |
|---|---|---|---|
| Release build | PASS | 3 builds, 0 warnings, 0 errors | `P1-build.txt`, `P1-hashes.txt` |
| Tests | PASS | 1052 passed, 0 failed (Core 600, P0 256, Presentation 118, Reporting 47, Persistence 31) | `P2-tests.txt` |
| (a) rotated support axes | **NOT APPLICABLE on ETABS 22.7** | A joint's local axes cannot be rotated: see below. KSD's refusal was **not** tested on real ETABS; only the unit test in `Batch06_ReactionImportTests.cs:184` was seen to cover it | `9A/`, `screens/9A-…` |
| (b) RSA combination | PASS | RSA1 (Dead + 0.3 Live + response spectrum): "Not importable: 2 rows per support (R1 allows one)", box disabled with the reason as tooltip. A click does not tick it. Mapped on purpose in a separate check: Blocked | `9B/import-list.txt`, `value-check.txt`, `screens/9B-…` |
| (b) nonlinear, several saved states | PASS | NLM1: same text, box disabled, Blocked when mapped | same |
| (b) nonlinear, final state only | **FAIL as written** | NLS1 (one P-Delta static case) is listed "Importable (engineer confirmation required)". The box can be ticked, and the mapping accepts it (Fz −1500 kN). See finding 1 | same |
| (c) kN-m, template copy | PASS | Live session kN_m_C, copy N_mm_C, exit PASS. Row 3.3 values match within 0.01 | `9E/`, `value-check.txt` |
| (c) kN-m, support at X = 6 m | PASS | Extra run. Live X = 6 (m), copy X = 6000 (mm), shown as 6 m in KSD. The 1 mm point check passed. Values match | `9D/`, `value-check.txt` |
| (c) import straight after File > Save | **BLOCKED (product finding)** | "The live model path is not an absolute .EDB path: …B06-F01-EV04.$et". See finding 2 | `9C/`, `screens/9C-attempt-2-…` |
| Part B, package | PASS | 87 files installed, 0 hash mismatches, no CSI DLL and no model file | `part-B-trial-package/` |
| Part B, Presentation tests | PASS | 118 passed, 0 failed | `part-B-trial-package/presentation-tests.txt` |
| Part B, start test | PASS | All 9 pages open, the sample snapshot loads, no error window | `part-B-trial-package/start-test.txt` |
| ETABS import **from the package folder** | NOT RUN | The same binaries were tested from the build folders | |

**Row 3.3 values** (at the founding plane, 0.6 m below the support): ULS1 75 / −2100 kN / 270 kNm; SLS1 50 / −1500 kN / 180 kNm. All four snapshots (9B, 9C attempt 1, 9D, 9E) match. This is a supplementary check by the tester, outside the repository; its source is in `tools-used/`.

## (a) Why rotated axes are not applicable

- **API:** `cPointObj` has `GetLocalAxes` but no `SetLocalAxes`.
- **Menu:** Assign > Joint has Restraints, Springs, Diaphragms, Panel Zone, Additional Mass and Joint Floor Meshing Options only.
- **Model text file (e2k), about one minute of ETABS time:** LOCALAXES, LOCALAXIS, ANG and ANGLE were added to the joint line. ETABS imports the file with rc 0 and ignores them; the axes stay 0 0 0. Control: a changed restraint on the same line did take effect, so the edited line is read.
- These four keywords were guesses. No documentation of the e2k format was available.

## (c) What "model units kN-m" can mean in ETABS

| Attempt | What was done | Result |
|---|---|---|
| 9C, 1 | Present units kN-m set by the API, saved, reopened | The unit is not stored: live and copy N_mm_C. **Not a kN-m test** |
| 9C, 2 | Consistent units kN, m, C set in the ETABS window, File > Save | The plug-in still reads N_mm_C. **Not a kN-m test.** The import was BLOCKED (finding 2) |
| 9D, first set-up | Model text file exported and imported with kN-m as present units | Database units stay N_mm_C |
| 9D | New model started with `InitializeNewModel(kN_m_C)` | Database units stay N_mm_C |
| **9E, 9D** | Present units set to kN-m by the API in the open session, as another plug-in could do; nothing saved | The plug-in reads kN_m_C. **Valid kN-m tests** |

So the copy that KSD opens reported N_mm_C in every run. The unit conversion that ran on real ETABS is: live points in m, reactions in N and mm. **Reactions read in kN-m were not tested on real ETABS**, because no such copy could be made.

## Findings for the PM

1. **Final-state nonlinear results are importable.** KSD looks at the combination type and the number of rows, not at the case type. The notice on the page says that nonlinear output is unsupported. One final-state row is one concurrent set of forces, so the PM and the auditor must decide: refuse it, or correct the notice and the brief.
2. **Import right after File > Save is blocked.** After a save in the ETABS window, ETABS reported the model path as `….$et`, not `….EDB`. KSD then stops: "not an absolute .EDB path". Nothing wrong is imported, but the engineer is told to save first and then import, so this can happen in normal use. After closing and reopening, the path is `.EDB` again. Seen once; not repeated.
3. **The BLOCKED text is now correct** ("No reactions imported…", "No separate ETABS instance was started").

## Runs

| Run | Files / bytes | Live / copy PID | ETABS open | Total | Free before / after (KSD) | Lowest free, sampled |
|---|---|---|---|---|---|---|
| 9B | 25 / 479,483 | 9468 / 6464 | 15.10 s | 15.82 s | 1.83 / 1.28 GB | 1.23 GB |
| 9C, attempt 1 | 21 / 451,598 | 4972 / 20004 | 14.99 s | 15.70 s | 1.74 / 1.47 GB | 1.42 GB |
| 9C, attempt 2 | 0 (blocked) | 4972 / none | – | 2 ms | – / 1.79 GB | 1.79 GB |
| 9E | 21 / 451,029 | 15028 / 17392 | 15.15 s | 16.02 s | 1.89 / 1.50 GB | 1.41 GB |
| 9D | 21 / 451,112 | 6692 / 20904 | 15.53 s | 16.47 s | 1.84 / 1.43 GB | 1.40 GB |

- All runs in parallel mode, chosen by hand at KSD's memory question. No per-run folder was left.
- **Files:** KSD reported the originals unchanged in every run. Compared with H0, ETABS rewrites `.ebk` when it opens a changed model, and the time stamps of `.Y`, `.Y$$`, `.Y_`, `.Y_1` when it closes. In 9C the `.ebk` change was already there before KSD ran.

## Deviations

- **Save and Run on copies:** the brief needs new cases and units, so the copies were saved and analysed through the API. The owner approved this for new disposable copies only. In 9C the tester also used File > Save in ETABS.
- **9D is not derived from the template.** It is a new model with the same column, loads and combinations, at X = 6 m. 9E, from the template, is the run that answers the brief.
- **ETABS settings on the owner's PC were reset during the test.** ETABS failed while closing after a tester set-up run (18:54). At 18:56 its plug-in list was empty and `ETABS.ini` had default contents. Likely cause: that failure. The plug-in list is restored from the tester's backup (same hash). **There was no backup of `ETABS.ini`**, so the recent-files list and any personal ETABS options may be lost.
- **PC restart:** the first 9A session ended with it, so its close was not observed. 9B and 9C were still equal to H0 afterwards.
- **Memory:** at the owner's request the tester closed Edge and Task Manager normally. Every import run was opened with at least 2.5 GB free; the tester waited when it was less. With ETABS open it was lower, as recorded.
- Some set-up attempts were discarded (`first-setup/`, `9D/setup-*.txt`, `9A/e2k-attempt-1-tool-error.txt`). `first-build-6ca90c4/` is from before the update to `0594c20`.
- One script message stands in the log for 9E ("ETABS crashed at exit") as the tester's reading at that time.

## State of the PC after the test

- 0 ETABS, 0 KSD processes. Template equal to T0 (21 files). Fixture master unchanged (`67DAA44F…E59D`).
- Plug-in list as before the test, without the test plug-in. `KSD_EXTRACT_TOOL` is not set.
- The earlier trial package (87 files) is kept in `C:\KSD-CI4\KSD-Trial-1-backup-2026-12-29`. The copies and the full output are in `C:\KSD-CI4\`.
