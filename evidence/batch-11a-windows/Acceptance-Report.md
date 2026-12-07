# Batch 11A — Windows / ETABS acceptance report (for PM)

**Date:** 2026-12-07 · **Commit:** 107ac7a (dev/batch-11a-integration, detached; no code changed, no branch, no merge, no Batch 11B)
**Setup:** Windows 11 · ETABS Ultimate 22.7.0 (ETABSv1.dll 2.10.0.0) · .NET SDK 8.0.428 (pinned by a global.json outside the repo)
**Evidence:** `C:\KSD-11A\` (D: is an empty optical drive, so nothing could go to `D:\KSD-11A\`). The full detail is in `Results-Interim.md`, which this report summarises.
**Operator:** the user, with Claude driving ETABS and the WPF app on the user's PC under the user's authorisation for this test only.

**This is not an engineering release.** Every report carries "PRELIMINARY — NOT FOR CONSTRUCTION". The code parameters still need controlled CES verification.

## Verdict
Items 1–8 are **not all PASS**:
- **Failures:** 1.3 (7 test failures, F-1), 4.1 row 12 in part, and 8.7 in part (F-4).
- **Not run:** 3.3 and 8.8 need the engineer. 4.1 row 7 needs a TEST-ONLY profile, which the UI does not offer. Row 11 is partly not run: no design is feasible, so nothing could be recommended.
- **Effect on the status matrix:** "Real API compile" can be marked PASS. "ETABS live" and "Windows visual" are PASS apart from the findings listed below.

## Results
| Item | Result |
|---|---|
| 0 Preparation, inventory | PASS (evidence on C:) |
| 1.1 Build against the real ETABSv1.dll | PASS (0 errors, 0 warnings) |
| 1.2 Real-API compile errors | PASS: none, no code change |
| 1.3 Automated tests | **FAIL**: 451 run, 444 passed, 7 failed. All 7 are Windows file-lock IOExceptions on `.ksdproj` (F-1) |
| 1.4 P0-01 attach (F01, F02) | PASS (model stays locked, hash unchanged) |
| 2.1–2.3 Extraction, protection, L1–L5 | PASS |
| 3.1 Base reactions | PASS: API values and the operator's GUI table agree (F01 ULS1 FX −75, FZ 2100, MY −225; F02 ULS1 FX −90, FZ 1215) |
| 3.2 Live-snapshot test | PASS |
| 3.3 Sign convention (engineer) | NOT RUN |
| 4.1 B09 rows 1–15 | Partial: rows 1–6, 8–10 and 13–15 PASS. Row 7 NOT RUN (no TEST-ONLY profile in the UI). Row 11 partly NOT RUN (no feasible design). **Row 12 FAIL in part**: moving F-3 inside F-1's outline reported no overlap (O-1) |
| 4.2 Production preflight | PASS: BLOCKED at once, message names P12 and P10 |
| 4.3 Code tables P18/P22/P31/P32 | PASS: every row PENDING |
| 4.4 Live extraction from the UI | PASS: the snapshot loads only when extraction passes; a wrong-model negative test aborted (exit 2) and loaded nothing |
| 5.1–5.5 Native ETABS plug-in | PASS. Registered via Tools > Add/Show Plugins… with Status OK. It starts KSD with the model path and the "does not read or change" notice; ETABS stays responsive, locked, units unchanged. The negative test shows "KSD shell not found…"; fixture hash unchanged. The save prompt on close also appears with no plug-in run, so it is ETABS behaviour, not the plug-in |
| 6.1 Save, close, reopen | PASS: statuses, U and revisions identical |
| 6.2 Older revision's report after a new save | PASS: content-sha256 identical (66b23058…). The UI cannot re-export an older revision (U-5), so this was checked through the product library on a copy |
| 6.3 Save As | PASS: the copy has all revisions; overwriting an existing file is refused |
| 7.1–7.6 DOCX in Word vs PDF | PASS: no repair prompt; diagonal watermark on every page; header and "Page X of Y" footer; table headers repeat; figures, RC04/RC06 values, U and combination identical; page counts 16/2/1 in both. The PDF pages were not compared side by side as images (no PDF rasteriser on the PC) |
| 8.1–8.6 F01/F02 workflow and negatives | PASS. 8.5 names P31[rough]/P32[rough] only after a test f_ctk,0.05 value, because P18 blocks first |
| 8.7 Invalid input | **FAIL in part**: text in f_ck is rejected; a negative q_a (−100 kPa) is accepted with no message (F-4) |
| 8.8 Engineer hand check | NOT RUN |

## Findings for PM review (none fixed in this checkpoint)
- **F-1** `.ksdproj` file handles stay open after Dispose because of SQLite connection pooling. A failed open also leaks the handle. On Windows this causes the 7 test failures. Users may be unable to delete or rename a project while KSD runs.
- **F-2** ETABSv1.dll is referenced with Private=false and there is no resolver, so the smoke and extract tools crash outside the ETABS folder. Test workaround: the DLL was copied into the untracked bin folders.
- **F-3** `GetObject` returns null for an ETABS started normally (GUI); only API-started instances or `GetObjectProcess(pid)` work. This affects UI extraction in real use; in this test 4.4 used an API-started instance. ETABS 22 has a Tools menu item, "Active instance for API", that may be the intended mechanism (not tested).
- **F-4** Project setup accepts a negative allowable bearing pressure without any message.
- **O-1** Overlap not reported (B09 row 12), and F-3's manual Re-evaluate did not apply. **O-2** The PDF text layer cannot map ² and §. **O-3** The Report preview can show an older sizing result while the export uses the saved manual revision.
- **U-1** Mouse wheel doesn't scroll Project setup. **U-2** The RSA-X tick reverts. **U-3** Pages don't refresh after actions. **U-4** Unformatted floats. **U-5** No UI re-export of an older revision. The Import time appears to be UTC.

## Provenance and safety
- The F01/F02 fixtures were **built by a test-only script** (`C:\KSD-11A\fixture-builder`, not part of KSD), not by hand. **Unlock was used only on the disposable L4 copy.**
- Only disposable models were opened: the sample copy, for the read-only identity test only, and the F01/F02 fixtures and their copies. Every ETABS session was closed without saving. SHA-256 before and after every test is in `fixtures-sha256-log.txt` and `sample-model-sha256.log`; all hashes are unchanged.
- The user's own models were never opened or touched. The user closed them personally before 4.4 and 5.
- Test-only helpers live outside the repo: `hist-harness` (6.2/6.3) and the read-only Word inspection scripts in `item7\`.
- State changed on the PC:
  - the ETABS plug-in registration remains in ETABS;
  - the user variable `KSD_SHELL` was set for item 5, then cleared;
  - `ETABSv1.dll` copies sit in untracked tool bin folders (F-2);
  - the untracked `evidence/batch-06-live/` folder is in the clone.
- CES 141/142/149/158/159/160 hashes and provenance are in issue #3 and were not requested again.
