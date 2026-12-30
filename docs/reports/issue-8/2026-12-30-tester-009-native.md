# KSD-FD-TESTER: T-009 native checks (AUD-R1-009) and trial package, report for issue #8

**Branch:** `evidence/r1-009-native`, from `0594c20` (code under test `9ed58fd`). **Where:** owner's Windows PC, ETABS 22.7.0, 2026-12-30.
**Instruction:** PM log 2026-12-30 05:20, 06:45 and 06:50. Disposable copies only. `src`, `tests` and `tools` unchanged.

## Summary

RSA combinations are refused and kN-m sessions import with correct values. Two points need a PM decision: a nonlinear case with only its final state is importable, and an import straight after File > Save is blocked.

| Row | Status |
|---|---|
| Release build, tests | PASS (0 warnings; 1052 passed, 0 failed) |
| (a) Rotated support axes | **NOT APPLICABLE on ETABS 22.7:** no API call, no menu command, and four guessed e2k keywords are ignored. KSD's refusal was not tested on real ETABS; a unit test covers it (`Batch06_ReactionImportTests.cs:184`) |
| (b) RSA combination | PASS: "Not importable", box disabled with the reason, refused when mapped |
| (b) Nonlinear, several saved states | PASS: same |
| (b) Nonlinear, final state only | **FAIL as written:** listed "Importable", can be ticked, accepted by the mapping |
| (c) kN-m session, template copy | PASS: ULS1 75 / −2100 kN / 270 kNm, SLS1 50 / −1500 kN / 180 kNm |
| (c) kN-m session, support at X = 6 m (extra) | PASS: same values, position correct |
| (c) Import straight after File > Save | **BLOCKED, product finding** |
| Part B: package, Presentation tests, start test | PASS (87 files, 0 hash mismatches; 118 tests; 9 pages) |
| ETABS import from the package folder | NOT RUN |

## For the PM to decide

1. **Final-state nonlinear results.** KSD checks the combination type and the row count, not the case type. The page notice says nonlinear is unsupported. Refuse them, or correct the notice and the expected result?
2. **`.$et` path after a save.** After File > Save, ETABS reported the model as `….$et`, and KSD stops with "not an absolute .EDB path". No wrong value comes in, but "save, then import" is the normal order of work. Reopening the model clears it. Seen once.

## Limits of the kN-m test

ETABS does not store kN-m in the model file by any route tried, so KSD's copy always reported N-mm. The live side was in kN-m. Reactions read in kN-m were not tested on real ETABS.

## Deviations

- The copies were saved and analysed to add cases and units. The owner approved this for disposable copies only.
- The X = 6 m model is new, not derived from the template. The template copy gives the required result.
- **The owner's ETABS settings were reset during the test**, probably because ETABS failed while closing after a tester set-up run. The plug-in list is restored. `ETABS.ini` had no backup, so the recent-files list and personal options may be lost.
- The PC was restarted during the session; the close of the first 9A session was not observed.

## Trial package

`KSD-Trial-1` in the owner's folder is rebuilt from `0594c20`. The earlier package is kept in `C:\KSD-CI4\KSD-Trial-1-backup-2026-12-29`.

Nothing here closes an audit item. Evidence: `evidence/r1-009-native/README.md`. Not merged. Not posted on issue #8 by this session. Stopped for PM review.

## Hashes (SHA-256, tested and packaged)

- `KsdFoundationDesigner.exe` `863C9458B1986116FC98B2496255AA98B214E899455440E6E4D307194FE47153`
- `Ksd.Etabs.Extract.exe` `A7EA9EA845F10DFAE8F592E8C68A91AA883A46F18EC32F92E89015C9C00F02BE`
- `KsdEtabsPlugin.dll` `95C42108E2D75355E47D3AE4E392D65DDF81BD9A4A100BF9FB6B74AB245C97B4`
