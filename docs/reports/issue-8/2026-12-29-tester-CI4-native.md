# KSD-FD-TESTER: native CI-4 test and T3c, report for issue #8

**Branch:** `evidence/r1-ci4-native`, from `dacf49c` (code under test `435d054`). **Where:** owner's Windows PC, ETABS 22.7.0, 2026-12-29.
**Instruction:** PM log 2026-12-29 23:00, TESTER brief (step 4). Disposable copies only. `src`, `tests` and `tools` unchanged.

## Summary

The isolated-copy import works on real ETABS in both modes. The values match row 3.3. The engineer's session, display selection and files were not changed by KSD. Three procedure rows FAIL as written (N6, N8, B5). In all three, the cause found is the test, ETABS itself or the fixture, not a wrong KSD result. The PM decides on them.

| Row | Status |
|---|---|
| P1 to P5 | PASS (1040 tests, 0 failed; 0 build warnings) |
| N0, N1, N3, N4, N5 (runs A, B) | PASS |
| N2 (A, B) | PASS, with a deviation: the memory question appeared (below 2.5 GB free), so parallel was chosen by hand. The default mode ran in B2 and L |
| N6 | **FAIL as written:** the test does not acknowledge ENV1 (CI-5, since `5e4c687`). A separate check of A, B and S matches: ULS1 75 / −2100 kN / 270 kNm, SLS1 50 / −1500 kN / 180 kNm |
| N7 | Recorded: the save prompt appears; answered No |
| N8 | **FAIL as written:** after closing ETABS, four files have new time stamps; contents are identical. A control without KSD gives the same. Before closing, everything was identical |
| S0, S1, S2, S4, S5 | PASS. S5: BLOCKED after 600.7 s, ETABS left open |
| S3 | As N3 (PASS), N6 and N8 (FAIL as written, same causes) |
| B1, B2, B3, B4 | PASS (BLOCKED with the expected messages) |
| B5 | **FAIL as written:** BLOCKED, because point 2 of the fixture is not a support |
| L (125 MB model, copy) | N0 to N3 PASS in the default mode, 5 supports, 60 combinations, 21.7 s. N8 as above, plus a `.ebk` file that ETABS writes on opening |
| T3c: Release build, Presentation tests, package, start test | PASS (115 tests; 87 files, hashes correct). Same binaries as tested |
| ETABS import from the package folder; model with an unfinished case (O-2) | NOT RUN |

## Required records

- **Licence (AUD-R1-033):** no licence dialog or message with two instances, 5 runs.
- **"Copy instance positively identified":** logged in both modes, always a new PID that differs from the live PID.
- **B3 message:** R3, "The live model is not locked…". `live-*.txt` shows `locked false` and the unsaved X = 10 mm.
- **O-2:** all cases were finished in every passing run (4 of 4, 61 of 61).
- **O-3:** no "SOURCE CHANGED". ETABS changed companion files only when it closed.
- **Probe after import:** state as in D1.
- **Lowest free memory:** parallel 1.67 GB, sequential 2.29 GB. Two ETABS instances use about 1.1 GB together.

## Findings

1. The N6 test needs the ENV1 acknowledgement.
2. B5 needs a fixture with two supports, or another expected result.
3. The import list shows "Importable" for combinations with Max and Min rows (37 of 60 in L). The import refuses them correctly. The label is wrong, not the result.
4. A BLOCKED run still prints "Reactions read from a disposable copy" and "Copy closed without saving: NO" when nothing was copied.
5. ETABS does not unlock on a move; the user must unlock first. Unlocking deletes the result files from the disk at once, even without saving. The TRIAL-GUIDE warns about this. The B3 text of the procedure should be corrected.
6. On this 8 GB PC the 2.5 GB question appears in most runs, but parallel mode worked every time.

Nothing here closes an audit item; the PM and the auditor decide on 003, 008, 009 and 033.

## Trial package

`KSD-Trial-1` in the owner's folder is rebuilt with the CI-4 import, the ETABS plug-in, the updated `TRIAL-GUIDE.md` and `SHA256SUMS.txt`. The earlier package is kept in `C:\KSD-CI4\`. Projects saved by this version cannot be opened by the older one.

Evidence: `evidence/r1-ci4-native/README.md`. Not merged. Not posted on issue #8 by this session. Stopped for PM review.
