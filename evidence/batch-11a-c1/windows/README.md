# Batch 11A-C1 Windows native acceptance (2026-12-08)

The branch was tested on Windows 11 Pro 22621 with ETABS Ultimate 22.7.0 and .NET SDK 8.0.428 (pinned by global.json). Tools and the app are net48 x64.
- Base commit: 6f959f5c5a001ef0c20f1ec7a64543566513c215. The fixes listed below are in the same commit as this evidence.
- Disposable model: `C:\KSD-B06\fixture\B06-F01.EDB` only, opened by the tester in ETABS PID 17692 and closed without saving.
- Two other ETABS instances (the user's own) were running throughout. They were never attached to, clicked or closed.
- B06-F01.EDB SHA-256 was 67DAA44F…E59D before, during and after every run (`logs/fixtures-sha256-log.txt`).

Evidence was sanitized: the machine name, volume serial, user-profile paths and the project's personal names were replaced by `<redacted-…>`, `<user-profile>`, `<engineer>` and `<client>`. No .EDB, DLL, PDF, DOCX or .ksdproj file is committed. PDFs are represented by `pdftotext` excerpts that record each PDF's SHA-256.

## Results by PM item

**PM1. Real API build and regression: PASS**
- The build log shows both "compiling against …\ETABS 22\ETABSv1.dll" lines, with 0 errors and 2 warnings (xUnit1031, CS0105).
- Baseline: **488/488** passed (Core 299, Persistence 31, P0 67, Presentation 62, Reporting 29).
- After the PM9 fixes: **491/491** passed (P0 70).
- Files: `logs/01-build.txt`, `logs/02-tests.txt`, `logs/09-*.txt`, `logs/trx-*`.

**PM2. DLL discovery: PASS**
- The tools were run from `C:\KSD-11A\C1\toolrun\` with 0 CSI DLLs present.
- The adapter reports `ETABSv1 1.0.0.0 from C:\Program Files\Computers and Structures\ETABS 22\ETABSv1.dll, x64`, both without and with `KSD_ETABS_API_DIR` (set to the ETABS install folder).
- Files: `pm3/smoke-pid*.txt`, `pm3/d*/`.
- The first runs (`pm2/`) were BLOCKED by defect D1.

**PM3. Attach: PARTIAL**
- (a) No-PID run with a single ETABS: **NOT RUN.** It needs every other ETABS closed, and the user's own model was open.
- (b) "Active instance for API" with GetObject: **NOT RUN**, for the same reason.
- (c) No PID with 3 instances running: **PASS.** BLOCKED with "Running ETABS PIDs: 17692, 23480, 24884" (`pm3/smoke-nopid.txt`).
- (d) `--etabs-pid 17692` with 3 instances running: **PASS** (`pm3/smoke-pid.txt`).
  - Output: "attach: GetObjectProcess (PID 17692, operator-selected); identity verified (window title names the model)".
  - The model path and canonical identity equal the declared fixture. SHA-256, lock (true) and units (N_mm_C) are unchanged across both reads.
  - Precedence over "Active instance for API" holds by construction: an explicit PID skips GetObject. A two-instance registration test was not run.
- Save prompt: **FINDING F-C1-1.** At close, ETABS asked "B06-F01 has changed. Save current changes?" (`ui/pm3-close-save-prompt-B06-F01.jpg`).
  - The tester answered No. .EDB SHA-256 is unchanged.
  - ETABS rewrote B06-F01.Y, .Y_, .Y$$ and .Y_1 at close.
  - The session consisted of API reads only: two P0-01 smoke runs and one B06 extract. The extract ran `Results.JointReact` and returned rc=1, because no output was selected; it was correctly BLOCKED and the selection was not changed.
  - Cause not isolated. It goes to PM review.
- Extract with `--etabs-pid`: BLOCKED as designed ("Results.JointReact(1) returned non-zero … nothing selected for output"). KSD never changes the output selection.

**PM4. Engine rejection: PASS**
- The tests pass.
- In WPF, −100 and 0 for f_ck, allowable bearing pressure and q_Rd each show "… must be greater than zero" and leave the value unchanged (`ui/pm4-*`).
- Cosmetic: the Validation column cuts the message short.

**PM5. Overlap after changes: PASS**
- The Phase 1 case (F-3 inside F-1) is reported: "F-1 and F-3 overlap in plan by 1600 mm".
- After moving F-3 to X = 13 m: no issues.
- After resizing F-2 to 4000×4000: "F-2 and F-3 overlap in plan by 200 mm". After resizing back: no issues, no stale entries.
- F3 manual message: "F-3: re-evaluated under 2 combination(s): FAILED." (`ui/pm5-*`).

**PM6. TEST-ONLY rows 7 and 11: PASS**
- Without the variable, the note offers only "Available: ETH-EC-2015".
- With `KSD_ALLOW_TEST_PROFILE=1`, `ETH-EC-2015-TEST-ONLY` is offered and accepted.
- Row 7: F-1, F-2 and F-3 each give "PRELIMINARY - not verified, not for construction", optimality established, "Preliminary screening optimum … Not a verified optimum". None is VERIFIED.
- Row 11: G01 (F-1, F-2) "GROUP ACCEPTED (preliminary)"; G02 (F-3) SINGLE.
- The PDF carries the "PRELIMINARY — NOT FOR CONSTRUCTION" watermark on every page and the "TEST-ONLY CODE PROFILE" banner.
- Note: the Phase 1 "no feasible design" came from the empty Advanced engineering inputs (cover, exposure, crack, f_ctk, roughness). With the unit-test values entered, sizing succeeds.

**PM7. Preview/export consistency: PASS**

| State | Preview | Exported PDF |
|---|---|---|
| Saved | "Export source: saved revision 59f89fc6…dd5 (matches this preview)" | Revision 59f89fc6…dd5; 2700×2700×550; RC04 U = 0.98095074357111622; GT01-SLS U = 0.94644526748971181 |
| Manual 2800×2800×600, not saved | "WARNING: this preview shows the CURRENT design; the export uses saved revision 59f89fc6…" | not exported |
| After Save | "saved revision ae35f1e8…80fb (matches)" | Revision ae35f1e8…80fb (parent 59f89fc6); 2800×2800×600; RC04 0.86913570192168643; GT01-SLS 0.89010612244897969 |

Files: `ui/pm7-*`.

**PM8. Original snapshots: DONE (reduced scope)**
- Reactions files are committed unchanged.
- Protection files are committed with machineName and volumeSerial redacted.
- Original and committed SHA-256 values are in `item8-B06-originals/SHA256.md`.
- The engineer package was not edited.

**PM9. Defects: 3 fixed** (see below). Full suite 491/491.

## Handoff step 10 UI items

| Item | Result |
|---|---|
| U-1 | PASS: the mouse wheel scrolls Project setup with the pointer over the grid. |
| U-2 | PASS after fix D3: the RSA-X tick is disabled and the Note explains why (`ui/u2-*`). |
| U-3 | PASS: Refresh/F5 rebuilds the page. |
| U-4 | PASS: supports show "column 500×500"; γ and forces are plain numbers. |
| UTC labels | PASS: "Captured (UTC)", "Imported (UTC)", grouping history "UTC". |
| O-2 | PASS: ² and § extract correctly from the exported PDF text layer (pdftotext, UTF-8). |
| O-3 | PASS: the preview ends with the "Export source / WARNING" line. |

## Defects fixed (PM9)

**D1.** `SourceProtectionCheck` refused an explicit `--etabs-pid` whenever more than one ETABS was running ("attach target is ambiguous").
- Fix: with a selected PID, it now requires that PID to be running with complete identity, then tracks only that process. Other instances are logged as "not attached and not tracked".
- Without a PID the refusal is unchanged, and now lists the PIDs.
- Wired through `ReactionExtraction` and both tools.
- Tests: `C1_selected_pid_*` (3).

**D2.** The P0-01 evidence took its adapter description before the attach ("attach: not attached"), so the attach method and identity check were never recorded.
- Fix: it is refreshed and logged after the attach ("Adapter after attach: …").
- Test assertion added.

**D3.** U-2: the Note was only filled after a tick attempt, which the disabled check box prevents, so it never appeared.
- Fix: it now always explains non-concurrent rows, naming the combination type.
- Test assertion added.

## Open findings and observations (not fixed)

- **F-C1-1:** the ETABS save prompt after the read-only session (see PM3).
- Observations:
  - The Code verification status block shows the old profile until F5 after a profile change.
  - "Recommend groups" adds no grouping-history entry.
  - A foundation-list Sel tick takes two clicks (the first selects the row).
  - The Validation column cuts off messages.
  - The P0-01 identity reports `versionNumber: 0` next to programVersion "22.7.0".
