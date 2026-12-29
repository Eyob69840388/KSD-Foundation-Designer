# R1-CI4 native test and T3c: Windows evidence

- **Run:** 2026-12-29, 23:00 to 23:55 EAT, on the owner's Windows PC (8 GB, one Windows user signed in), ETABS 22.7.0. Every row below ran on this PC.
- **Under test:** `dev/r1-trial-1` at `dacf49c` (code `435d054`). `src`, `tests` and `tools` were not changed.
- **Procedure:** `docs/dev/CI-4/NATIVE-TEST-CI4.md` at that commit, and the TESTER brief (step 4) of the PM log, 2026-12-29 23:00.
- **Copies:** each run used its own fresh disposable copy in `C:\KSD-CI4\`. "No" was answered at every save prompt, and Run was never pressed. The owner confirmed before the start that no real project was open.
- **Redacted:** machine name, volume serial, user profile. The large model (row L) belongs to the owner: its name, reactions, coordinates and screenshots are **not** included; they stay on the PC in `C:\KSD-CI4\out\L\`. No `.EDB`, result file or CSI DLL is included.

## Results

| Row | Status | Observed | Evidence |
|---|---|---|---|
| Pre-checks | PASS | One Windows user, 0 ETABS, 3.00 GB free | `operator-log.txt` |
| P1 build with the real ETABSv1.dll | PASS | 3 builds, 0 warnings, 0 errors | `P1-build.txt` |
| P2 tests | PASS | 1040 passed, 0 failed, 0 skipped (Core 599, P0 248, Presentation 115, Reporting 47, Persistence 31), as in the DEV report | `P2-tests.txt` |
| P3 template | PASS | 21 files, equal to the R02 template; unchanged at the end | `P3-T0.txt` |
| P4 fresh copies | PASS | Every full copy equalled T0 | `*/H0.txt` |
| P5 plug-in | PASS | Registered, status OK. `KSD_EXTRACT_TOOL` set | (screenshot not included: it shows other programs) |
| N0 A, B | PASS | Cases 0 of 3, combos 0 of 3 | `operator-log.txt`, `screens/B-N0…` |
| N1 A, B | PASS | Model path, `locked true`, N_mm_C, 4 cases at status 4, point 1 at (0, 0, 0), no error line | `A/live-*`, `B/live-*` |
| N2 A, B | PASS, with a deviation | Exit 0, 2 ETABS processes during the run and 1 after, no licence dialog. **Deviation:** the mode question appeared, because one open ETABS leaves less than 2.5 GB free. The tester chose parallel, so the mode text is not "parallel (default)". B2 and L ran in the default mode without the question | `A/`, `B/`, `screens/A-N2…` |
| N3 A, B | PASS | No per-run folder left | `operator-log.txt` |
| N4 A, B | PASS | Still 0 of 3 and 0 of 3 | `screens/A-N4…`, `screens/B-N4…` |
| N5 A, B | PASS | R02 build, hash `4290E3EA…5F08`. State as in D1: cases on, combos off, display-selection read rc 1, JointReact rc 1 | `A/N5/`, `B/N5/` |
| N6 A, B, S | **FAIL as written** | The named test stops before it compares any number: "OpenItem [ENV1]: Not mapped and not acknowledged … (CI-5)". See finding 1. A separate check with ENV1 acknowledged: all values match within 0.01 | `N6-test.txt`, `N6-supplementary.txt` |
| N7 A, B | Recorded | Prompt "B06-F01-EV04 has changed. Save current changes?" (Yes / No / Cancel). Answer No | `operator-log.txt` |
| N8 A, B | **FAIL as written** (time stamps only) | Before the close: identical to H0. After the close: same 21 files, SHA-256 and lengths; the time stamps of `.Y`, `.Y$$`, `.Y_`, `.Y_1` are new. **ETABS does this itself:** control C0, without the plug-in and without KSD, gives the same four changes | `*/H1-before-close.txt`, `*/H1.txt`, `C0/` |
| S0 | PASS | As N0 and N1 | `screens/S-S0…`, `S/live-*` |
| S1 | PASS | Way (a): question at 2.41 GB free; Yes | `screens/S-S1…` |
| S2 | PASS | KSD waited 25.2 s and did not close ETABS. The tester closed it with No. Never more than one ETABS process. Exit 0. Mode "sequential: recommended by KSD at 2.41 GB free memory; chosen by the engineer" | `S/`, `screens/S-S2…` |
| S3 | As N3, N6, N8 | N3 PASS; N6 FAIL as written, values match; N8 FAIL as written, time stamps only | `S/` |
| S4 | PASS | 0 of 3 and 0 of 3 after reopening | `screens/S-S4…` |
| S5 | PASS | After 600.7 s: BLOCKED, "…KSD never closes it". ETABS still open, nothing copied | `S5/`, `screens/S5…` |
| B1 | PASS | BLOCKED by R3, "The live model is not locked…". Nothing copied. The `.EDB` is unchanged. ETABS added a `.ebk` file when it opened the model, one minute before the import | `B1/` |
| B2 | PASS | Windows allowed the rename. BLOCKED "The copy opened unlocked: not analysed…". Copy closed without saving, run folder gone, files renamed back and equal to H0 | `B2/` |
| B3 | PASS | **The R3 message appeared** ("The live model is not locked…"). `live-*.txt`: `locked false`, unsaved X = 10 mm. See finding 5 | `B3/` |
| B4 | PASS | BLOCKED "No point is selected in ETABS: select the support points…" | `B4/` |
| B5 | **FAIL as written** | Expected PASS with rows for both points. Got BLOCKED: "point 2 is not a restrained joint of the saved model". See finding 2 | `B5/` |
| L N0 to N3 | PASS | Owner's model, 23 files, 131.3 MB (125.2 MiB), 60 combinations, 61 cases at status 4, 5 supports. Default parallel mode. 535 rows for all 5 supports. Extra: Show Tables 56 of 56 and 60 of 60 before **and** after the import | `L/` |
| L N8 | **FAIL as written** (time stamps, and one ETABS file) | Before the close: only a new `.ebk`, written by ETABS when it opened the model. After the close: also the four time stamps, as in C0. The owner's original files are unchanged | `L/` |
| T3c Release build | PASS | 3 builds, 0 warnings, 0 errors. Same hashes as the build tested above | `trial-1/T3c-build.txt` |
| T3c Presentation tests on the PC | PASS | 115 passed, 0 failed, 0 skipped | `trial-1/T3c-presentation-tests.txt` |
| T3c trial package | PASS | 87 files installed, all hashes correct, no CSI DLL | `trial-1/SHA256SUMS.txt`, `trial-1/T3c-package.txt` |
| T3c start test | PASS | The installed program opens all 9 pages and loads the sample snapshot, no error window | `trial-1/T3c-ui-start.txt` |
| ETABS import **from the package folder** | NOT RUN | The same binaries were tested from the build folders | |

## Times, sizes and memory

| Run | Mode | Files / bytes | Copy | ETABS open | Extraction | Close | Total | Free before / after (KSD) | Lowest free, sampled |
|---|---|---|---|---|---|---|---|---|---|
| A | parallel (chosen) | 21 / 451,029 | 18 ms | 14.33 s | 164 ms | 0.85 s | 15.42 s | 2.30 / 1.97 GB | 1.91 GB |
| B | parallel (chosen) | 21 / 451,029 | 21 ms | 14.01 s | 153 ms | 0.68 s | 14.92 s | 2.36 / 2.03 GB | 1.96 GB |
| S | sequential | 21 / 451,029 | 21 ms | 14.37 s | 174 ms | 0.69 s | 40.54 s, of which 25.24 s waiting | 2.40 / 2.31 GB | 2.29 GB |
| B5 | parallel (chosen) | 21 / 451,029 | 19 ms | 14.42 s | – | 0.69 s | 15.24 s | 2.18 / 1.91 GB | 1.67 GB |
| B2 | parallel (default) | 11 / 384,123 | 11 ms | 14.73 s | – | 0.85 s | 15.67 s | 2.49 / 2.13 GB | not sampled |
| L | parallel (default) | 23 / 131,642,927 | 76 ms | 15.48 s | 251 ms | 0.98 s | 21.75 s | 2.55 / 2.54 GB | 2.07 GB |

- **Licence (AUD-R1-033):** no licence dialog or message in any of the 5 runs with two instances (A, B, B2, B5, L). The window titles of ETABS were sampled during A, B, B5 and L (`samples.csv`).
- **Peak ETABS memory:** about 0.6 GB for one instance, 1.08 to 1.16 GB for two (working set). The 0.5 GB stop limit was never near.
- **"Copy instance positively identified":** in both modes, always a new PID that differs from the live PID. A 8656, B 4948, S 13068, B5 19216, B2 12572, L 10252.
- **O-2:** all cases were finished in every run that passed (4 of 4; L 61 of 61). A model with an unfinished case was not tested.
- **O-3:** "SOURCE CHANGED" never appeared. ETABS did not rewrite companion files while the model was open. It writes the four `.Y…` time stamps when it closes, after the answer No.

## Findings for the PM

1. **The N6 test is out of date.** `Live_snapshots_match_fixture_equilibrium_when_present` does not acknowledge ENV1. The CI-5 rule of `5e4c687` needs that. In the cloud there is no live snapshot, so the test ends early and passes. The test was not changed.
2. **B5 does not fit the fixture.** Point 2 is the free top of the column. The B06 fixture has one support only. Row L covers the purpose with 5 supports. KSD's advice in this case ("re-run the analysis") does not help the user; the fix is to select supports only.
3. **"Importable" is shown for combinations that the import refuses.** In L, 37 of the 60 combinations are linear-additive with two rows per support (Max and Min). The list shows "Importable". The import then blocks them correctly: "2 result rows (step types Max/Min)… not concurrent". No wrong value came in. A footing with 0 combinations is still added, marked INCOMPLETE. For this model, 13 of 60 combinations can be imported.
4. **The text of a BLOCKED run is misleading.** It still says "Reactions read from a disposable copy" and "Copy closed without saving: NO" when nothing was copied or opened (B1, B3, B4, S5).
5. **B3, the procedure text:** ETABS does not unlock by itself when a point is moved. While the model is locked, Edit > Move is not available. The user must unlock first. **Unlocking deletes 15 of the 21 files from the disk at once** (`.K_*`, `.msh`, `.Y*`), before any save, and "No" does not bring them back. KSD did not write anything. The TRIAL-GUIDE now warns about this.
6. **The 2.5 GB limit on this PC:** with one ETABS open, free memory was 2.0 to 2.6 GB, so the question appears in most runs. Parallel mode worked every time, down to 1.67 GB. B2 started in the default mode and then warned at 2.49 GB.
7. **ETABS shows "Plugin completed succesfully." behind the KSD window.** In the sequential mode the user must close this notice before ETABS can be closed.

## Deviations from the procedure

- The models were opened with the Windows default open action from a script, not with a physical double-click.
- One attempt of run A was abandoned before any import (setup error of the tester: ETABS had started without `KSD_EXTRACT_TOOL`). Its copy was deleted while its ETABS was still open, so there is no hash comparison for it. The N0 screenshot of run A was taken in that attempt and is not included; the counts of the valid run A are in the log.
- B3: the first plug-in run had no selected point (`first-try-no-selection-live-*`). It was repeated with the point selected; only then was the import started.
- Free memory was at least 2.5 GB before each model was opened. With ETABS open it was lower, as recorded.
- Extra work, not in the procedure: control C0, the supplementary N6 check (outside the repository) and the combination check in L.

## State of the PC after the test

- 0 ETABS, 0 KSD processes. The user variable `KSD_EXTRACT_TOOL` is removed and the ETABS plug-in list is as before the test.
- The earlier trial package is kept in `C:\KSD-CI4\KSD-Trial-1-backup-2026-12-21`. The disposable copies and the full output are in `C:\KSD-CI4\`.
