# Batch 11A Windows acceptance: detailed results (items 0-8), rev 3
Repo 107ac7a (detached, = origin/dev/batch-11a-integration), C:\KSD-11A-work\repo. Evidence: C:\KSD-11A (D: is an empty optical drive).
ETABS Ultimate 22.7.0. SDK 8.0.428 (pinned by C:\KSD-11A-work\global.json, outside the repo). Real API: ETABS 22\ETABSv1.dll SHA256 7CFBC7F3...6AB6D.
Rev 2 corrects the test total (rev 1 wrongly said 401/408: an arithmetic error, no suite was missing) and splits item 3.1.

## Results
| Item | Result | Evidence |
|---|---|---|
| 0 prep | PASS (evidence folder on C: instead of D:) | inventory\*.json |
| 1.1 real-API build | PASS (0 err / 0 warn; both "compiling against" lines) | 01-build.txt (attempt 1 picked SDK 11 and failed in a test file: 01-build-attempt1-sdk11.txt) |
| 1.2 CSI member errors | PASS (none; no code change, no dev branch) | 01-build.txt |
| 1.3 automated tests | FAIL: 451 run, 444 passed, 7 failed (F-1) | 01-tests.txt, trx\ |
| 1.4 P0-01 attach | PASS on F01 and F02 (locked, hash unchanged). See F-3 for GUI-started ETABS | smoke-F01, smoke-F02, smoke-sample(-2), smoke-N3 |
| 2.1 extraction F01/F02 | PASS (exit 0, snapshot + protection JSON) | B06-evidence\ |
| 2.2 open/locked, units + selection unchanged, hash unchanged | PASS (API read by PID after extraction; save prompt not observable because script-owned instances were closed with ApplicationExit(false)) | F01/F02-check-after-extract.txt, fixtures-sha256-log.txt |
| 2.3 L1-L5 | PASS: L1 ENV1 BLOCKED (not concurrent, RSA notice); L2 SLS1 BLOCKED (not selected for output); L3 exit 2 "not restrained joints"; L4 exit 2 "not locked"; L5 kN_m_C and N_mm_C snapshots give identical kN | L*-*.txt, 02-L1-L2-import.txt, 03-live-snapshots.txt |
| 3.1 Base Reactions ULS1 | API values PASS (Results.BaseReact). GUI Base Reactions table PASS, read by operator on 2026-12-07: F01 ULS1 FX -75, FZ 2100, MY -225 kN(m); F02 ULS1 FX -90, FZ 1215 (MY -2092.5 about origin) | 03-1-gui-base-reactions.txt, fixture-F0x-build.txt, F0x-prepare.txt |
| 3.2 Live_snapshots test | PASS (F01, F02, L5) | 03-live-snapshots.txt, trx\03-live-snapshots.trx |
| 3.3 engineer sign convention | NOT RUN (engineer) | |

## Items 4, 6, 7 (WPF, driven on the user's PC by computer-use; snapshot = Batch 06 live sample snapshot, see windows\B09-table.md)
| Item | Result | Evidence |
|---|---|---|
| 4.1 B09 rows 1-15 | Partial: rows 1-6, 8-10, 13-15 PASS; row 7 NOT RUN (UI offers no TEST-ONLY profile); row 11 NOT RUN in part (no feasible design to recommend); row 12 FAIL in part (overlap of F-3 moved inside F-1 not reported; O-1) | windows\B09-table.md, windows\*.png |
| 4.2 production preflight BLOCKED P12/P10 | PASS | windows\B09-table.md |
| 4.3 P18/P22/P31/P32 PENDING | PASS | windows\B09-table.md |
| 4.4 UI live extraction | PASS (after the user closed their two ETABS models). F01 opened locked in a script-started ETABS (PID 35244, API instance because of F-3). Import > "Extract from ETABS (read-only)…" > B06-F01.EDB > disposable-copy confirmation Yes: snapshot loaded (captured 2026-12-07 17:12:14Z, locked yes, file SHA-256 unchanged). Negative: same tool with B06-F02.EDB declared while F01 is open -> "Extraction did not PASS (exit 2) … Attached model B06-F01.EDB is not the declared fixture B06-F02.EDB. Aborted without further API calls." Nothing new loaded. Fixture hash unchanged; ETABS closed ApplicationExit(false) | 4-4-ui-extraction\, 4-4-F01-prepare.txt, 4-4-close-35244.txt |
| 6.1 save/close/reopen identical | PASS (F-1 FAILED, U=1.1698137108854505, rev ac9981751ff5 Draft) | windows\B09-table.md row 15, windows\project-hashes.txt |
| 6.2 earlier revision content hash unchanged | PASS. Before: UI export, footing-F-1-ac9981751ff5.pdf content-sha256 66b23058...b124. F-1 re-evaluated 2800x2800x550 T16@150 (U=1.0380766269180934, BLOCKED-CALCULATED FAIL), Save -> new revision 1b907960d424. After: same content-sha256 66b23058...b124; JSON differs only in GeneratedUtc; figure SVGs byte-identical. **U-5**: the UI export writes only the latest revision of each footing, so the "after" export of the old revision was made by a TEST-ONLY harness (C:\KSD-11A\hist-harness, net48 x64 like the app) that calls the product's ReportBuilder.Footing(revisionId) on a COPY of the saved project. A net8 run of the same harness gave a different hash only because .NET 8 formats doubles differently (6.760000000000001 vs 6.7600000000000007): the hash depends on the runtime, not on the stored data. | reports-before-6.2\, reports-after-6.2\, historical-export\compare.txt, hashes.txt |
| 6.3 Save As | PASS. Save As to B11A-test-saveas.ksdproj; the app continues in the copy; a snapshot of the copy exports both revisions (ac9981751ff5 -> 66b23058..., 1b907960 -> 4f2c03a3...). Save As over an existing file refused ("KSD never overwrites an existing project file...") | saveas-check\result.txt, windows\B09-table.md row 15 |
| 7.1 no repair prompt | PASS (footing F-1, project summary, quantity schedule; Word GUI + hidden read-only Word instance) | item7\docx-inspection.txt |
| 7.2 watermark/header/footer | PASS: diagonal VML watermark "PRELIMINARY — NOT FOR CONSTRUCTION" (rotation 315, red) in the only section's default header -> every page; header "KINSTRUCT / KSD Foundation Designer / title / PRELIMINARY..."; footer "project / ref / Report revision <id> Page X of Y" built from PAGE and NUMPAGES fields | item7\docx-inspection.txt |
| 7.3 repeating table headers | PASS: every table with a column header repeats it (19/55); the 2 tables crossing a page without a repeat row (T12, T50) are label/value tables with no header row | item7\tables-footing.txt |
| 7.4 figures | PASS: DOCX has 5 PNG figures, PDF has 5 figures (pages 3,4,5,6,10); labels/values identical (e.g. Figure 5 RC04 X± 0.732 PASS, Y± 0.716 FAIL, RC06 a*=0.476 m u=4.99 m). Visual side-by-side of PDF pages not done (no PDF rasteriser on the PC) | item7\fig\, item7\pdf-text.txt |
| 7.5 RC04 and RC06 DOCX vs PDF | PASS: every number in both blocks appears in both; governing U=1.0380766269180934 at Y− (ULS1) in both; units identical. Only rendering differences: PDF shows the en dash in "Eq. 6.47–6.51" as a hyphen, and its text layer cannot map ² and § (copy/search shows a replacement char; O-2) | item7\rc04-rc06-compare.txt |
| 7.6 page counts | DOCX 16 / 2 / 1 = PDF 16 / 2 / 1 (footing F-1, project summary, quantity schedule) | item7\docx-inspection.txt, item7\pdf-pages.txt |

## Item 5 native ETABS plug-in (ETABS started from ETABS.exe with B06-F01 only; screenshots in the session)
| Item | Result |
|---|---|
| 5.1 registration | PASS. Menu path: **Tools > Add/Show Plugins…** opens "External Plugin Data" with fields Plugin Name, Menu Text, Plugin Path, a Browse button and a Status column. Entered Plugin Name `KsdEtabsPlugin`, path `…\tools\Ksd.Etabs.Plugin\bin\Release\net48\KsdEtabsPlugin.dll` (Browse fills Menu Text as `myKsdEtabsPlugin`); Add -> row with Status **OK**; OK. Tools menu then lists `myKsdEtabsPlugin`; the registration persists across ETABS restarts (stored in %LOCALAPPDATA%\Computers and Structures\ETABS 22\ETABSv22.settings). Note: this dialog's buttons responded to keyboard (Space) more reliably than to mouse clicks |
| 5.2 launch | PASS. ETABS first shows its standard "Plugin Warning" (external plug-in not supplied by CSI, recommends saving, Yes/No). After Yes, KSD starts as a separate process (`KsdFoundationDesigner.exe --etabs-model "C:\KSD-B06\fixture\B06-F01.EDB"`, parent = ETABS) with the message "Started from the ETABS plug-in for model: C:\KSD-B06\fixture\B06-F01.EDB. KSD does not read or change the open model. To import reactions, run the read-only extraction on a DISPOSABLE analysed copy (Import > Live extraction; Batch 06 runbook)." |
| 5.3 control returns, locked, no save prompt, units | PASS with note. ETABS stays responsive and shows "Plugin completed succesfully." (one OK); API check by PID afterwards: locked=True, units N_mm_C (as saved). On closing, ETABS asks "B06-F01 has changed. Save current changes?" (answered No) — but a control session (open B06-F01, no action, close) asks the same, so the prompt is ETABS behaviour for this fixture, not caused by the plug-in |
| 5.4 negative | PASS. KSD_SHELL cleared (no shell.txt existed), ETABS restarted: running the plug-in shows "KSD shell not found. Set KSD_SHELL, or put its path in Ksd.Etabs.Plugin.shell.txt beside the plug-in. Tried …\net48\KsdFoundationDesigner.exe", then ETABS "Plugin failed to run … Error code: 1"; ETABS returns control |
| 5.5 close without saving, hash | PASS. All three sessions closed with "No" to the save prompt; B06-F01 SHA-256 67DAA44F…E59D unchanged after each (fixtures-sha256-log.txt) |
State left: plug-in registration remains in ETABS (remove with Tools > Add/Show Plugins > Delete if not wanted); user variable KSD_SHELL cleared (as for 5.4).
F-3 note: ETABS 22's Tools menu shows "Active instance for API (Process ID: n)". This may be the CSI mechanism that decides which GUI instance GetObject attaches to; worth checking in the F-3 fix (not tested here).

## Item 8 (live F01/F02 snapshots, production profile; manual evaluations because sizing is BLOCKED; details item8\item8-notes.txt)
| Item | Result |
|---|---|
| 8.1 F01 import/design/group/report, PRELIMINARY | PASS (sizing BLOCKED; manual F-1 RC04 calculated FAIL; grouping excludes F-1, no feasible design; all reports PRELIMINARY) |
| 8.2 F02 wall grouping/design/report | PASS (W-1 wall group of 3 joints; reports PRELIMINARY) |
| 8.3 F01 RC06 eccentric BLOCKED, not drawn | PASS |
| 8.4 F02 wall-end margin < 2d: RC06 BLOCKED | PASS (300 mm < 2d = 648 mm) |
| 8.5 RC09 roughness: P31[cat], P32[cat] | PASS with note: names P31[rough], P32[rough] only after a TEST f_ctk,0.05 override; before that RC09 blocks on P18 and lists P31/P32 "[no key]" |
| 8.6 envelope cannot be imported | PASS (Include refused; listed as Excluded, not "Blocked") |
| 8.7 invalid input rejected | FAIL in part: text in f_ck rejected, value unchanged; negative q_a (-100 kPa) accepted without message (F-4) |
| 8.8 engineer hand check | NOT RUN (engineer) |

## 1.3 Per-suite totals (all five suites ran; no build failure, no filter)
| Suite | Total | Passed | Failed |
|---|---|---|---|
| Ksd.Core.Tests | 289 | 289 | 0 |
| Ksd.Persistence.Tests | 31 | 31 | 0 |
| Ksd.P0.Tests | 63 | 63 | 0 |
| Ksd.Presentation.Tests | 42 | 36 | 6 |
| Ksd.Reporting.Tests | 26 | 25 | 1 |
| **Total** | **451** | **444** | **7** |
Matches the Linux count of 451 at 107ac7a.

## F-1: the 7 failures (all System.IO.IOException "The process cannot access the file '<temp>.ksdproj' because it is being used by another process.")
| # | Test | Where it fails | Classification |
|---|---|---|---|
| 1 | Presentation B9_ProjectLifecycleTests.Create_save_reopen_preserves_inputs_designs_and_engine_results | File.Delete in finally, Batch09_UiLogicTests.cs:140, after every repository is disposed | Test cleanup symptom; cause is product behaviour: KsdStore.Dispose leaves the file open (Microsoft.Data.Sqlite connection pooling). Passed with a pool clear in Dispose (diagnostic) |
| 2 | Presentation B9_ProjectLifecycleTests.Approved_revision_is_never_overwritten_and_unverified_designs_cannot_be_approved | File.Delete in finally, :188 | Same as #1; passed with the diagnostic |
| 3 | Presentation B9_ProjectLifecycleTests.Grouping_history_and_calculation_revisions_are_persisted | File.Delete in finally, :204 | Same as #1; passed with the diagnostic |
| 4 | Presentation B10_PersistenceTests.Reopen_compares_recalculation_with_the_stored_record_and_keeps_the_record | File.Delete in finally, Batch10_PersistenceTests.cs:69 | Same as #1; passed with the diagnostic |
| 5 | Presentation B9_ProjectLifecycleTests.Create_refuses_to_overwrite_an_existing_file_and_open_errors_are_reported_not_thrown | File.Delete in finally, :159; with the diagnostic it moves to :156 (deleting the junk file after vm.Open(junk) reported "Could not open") | Product defect suspected: a FAILED open also leaves the file handle open. Plus #1 |
| 6 | Presentation B10_PersistenceTests.Save_as_continues_in_the_copy_and_leaves_the_original_file_unchanged | File.Delete in finally, :40; with the diagnostic it moves to the SHA-256 read of the open project (File.OpenRead) | Mixed: #1 plus a test that hashes a database file the repository still holds open (Windows share mode). Needs developer analysis |
| 7 | Reporting B10_HistoryTests.Save_as_copies_all_revisions_and_leaves_the_original_unchanged | File.OpenRead in R.Sha (Batch10_ReportTests.cs:26) of the ORIGINAL project while t.Repo still holds it open | Test-harness issue (hashing an open SQLite file; Linux allows it, Windows denies FileShare.Read against the writer). Not shown to be a product defect |
Caveat: for #1-#6 the exception is thrown in `finally`, which masks any earlier assertion failure in the same test, so the original run alone does not prove their assertions passed. The diagnostic run (SqliteConnection.ClearPool in KsdStore.Dispose, applied temporarily, then reverted; tree clean) shows #1-#4 passing all assertions on Windows. Logs: 01b-diagnostic-*.txt. No code was changed.
User-visible effect (product): while KSD runs, a closed or failed-to-open .ksdproj can stay locked, so Windows cannot delete, rename or overwrite it. Possible impact on item 6.3 (Save As).

## Findings for PM review (not fixed in this checkpoint)
- **F-1** File handles kept on .ksdproj (above).
- **F-2** ETABSv1.dll is not resolvable at runtime: the reference is Private=false and there is no resolver, codeBase or GAC entry, so the smoke/extract tools crashed with FileNotFoundException. Test workaround: the same real DLL was copied into the untracked bin folders (workarounds.log).
- **F-3** `Helper.GetObject("CSI.ETABS.API.ETABSObject")` returns null for an ETABS started from ETABS.exe (GUI); it works for an instance started through the API (CreateObjectProgID + ApplicationStart). `GetObjectProcess(progId, pid)` works for both. Affects the native plug-in workflow and the UI extraction (KSD_EXTRACT_TOOL) whenever the engineer starts ETABS normally. Evidence: smoke-sample.txt (GUI-started: "No running ETABS instance registered"), smoke-sample-2.txt (API-started: attached), close-sample-4712.txt (GetObjectProcess on the GUI-started PID).
- **F-4** Project setup accepts a negative allowable bearing pressure (-100 kPa) with no message (generic numeric field, no sign check; ViewModels.cs:161). Engine behaviour with it not tested.
- **O-3** Report preview text can show the sizing result (BLOCKED, dependency preflight) after a later manual evaluation was saved; the export shows the saved manual revision.
- **U-5** Report export (UI) writes only the latest revision of each footing; there is no UI way to re-export a historical revision (6.2 was verified through the library on a copy).
- **O-2** PDF text layer: ² and § are not mapped to Unicode (pdftotext shows a replacement char); the DOCX has them. Visual rendering not affected as far as checked.
- Note: GetVersion returns versionNumber = 0. Fixtures reopen with present units N_mm_C.

## Fixture provenance
- B06-F01 and B06-F02 were built by a TEST-ONLY script (C:\KSD-11A\fixture-builder, not part of the KSD product), not by hand, per B06 Â§2 (kN_m_C, Dead self-weight 0, ULS1/SLS1 linear add, ENV1 envelope). Each was built, saved and analysed in its own script-started ETABS, which was then closed without saving. Masters: C:\KSD-B06\fixture-master (hashes in fixtures-sha256-after-build.txt).
- The script's operator-role steps (open, run analysis if unlocked, output selection, present units for L5) were used only on the fixtures. The **unlock** mode was used **only on the disposable L4 copy** C:\KSD-B06\L4-unlocked\B06-F01-L4-unlocked.EDB (the code refuses any other path).
- The sample model C:\KSD-11A-work\sample etabs.EDB was used only for the read-only identity test (ETABS 22.7.0, not locked, N_mm_C). Its SHA-256 was unchanged at every checkpoint (sample-model-sha256.log).


