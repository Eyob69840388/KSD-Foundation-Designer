# EV-04C-I01 consolidated Windows real-API acceptance (2026-12-08)

- Branch: `dev/ev-04c-i01-rc04-method-b`, tested commit **2c03389d1572d51eedb2382c141a2c6bf08db30d**.
- Machine: Windows 11 Pro, .NET SDK 8.0.428, ETABS Ultimate 22.7.0, `ETABSv1.dll` 2.10.0.0 (SHA-256 7CFBC7F3…AB6D, used in place, not copied).
- Followed: `docs/dev/EV-04/WINDOWS-TEST-PROMPT-EV-04C-I01.md` and `WINDOWS-REAL-API-ACCEPTANCE-RUNBOOK.md` steps 1–12.
- Raw evidence: `C:\KSD-11A\EV04\` (left in place). This folder is the sanitized copy: no .EDB, no DLLs, no .ksdproj, no user paths.
- No engineering code, tests or tolerances changed. No merge, no production activation, no Batch 11B.

## Row register

| Row | Item | Status | Evidence |
|---|---|---|---|
| 3 | Real-API build, 0 errors / 0 warnings | **PASS**: solution and `tools\Ksd.Etabs.Plugin` built against `ETABS 22\ETABSv1.dll`, 0 warnings, 0 errors each | `logs/01-build.txt` |
| 4 | Full regression 539, 0 failed / 0 skipped | **PASS**: 539 passed, 0 failed, 0 skipped (Core 345, Persistence 31, P0 70, Presentation 63, Reporting 30) | `logs/02-tests.txt` |
| 5 | EV-04 spot checks (8.8, Method B, RC07, production gate) | **PASS**, with observation F-EV04-1 (see below) | `ui/`, `reports/` |
| 6 | Single-instance attach | **PASS**: one ETABS (PID 31760, `B06-F01-EV04.EDB`, disposable copy), extractor without `--etabs-pid` attached via `GetObject (instance registered for the API)`; identity verified; hash unchanged 67DAA44F…E59D | `etabs/row6/` |
| 7 | Active instance for API | **PASS**: Tools menu shows “Active instance for API (Process ID: 31760)” greyed (already active); repeat run attaches via GetObject again; hash unchanged | `etabs/row7/` |
| 8 | PID extraction with results (row 3.3 match) | **FAIL**: attach by PID OK (GetObjectProcess, identity verified) but `Results.JointReact` rc = 1 in 3 attempts, although ETABS’s own Joint Reactions table shows ULS1 FX −75 / FZ 2100 and SLS1 FX −50 / FZ 1500 with all 3 combos selected in Show Tables. No rows returned, so the row 3.3 comparison could not be made by KSD | `etabs/row8/` |
| 9 | Plug-in (if changed) | **NOT RUN**: `tools/`, `src/Ksd.Infrastructure.Etabs`, `src/Ksd.Application`, `src/Ksd.Abstractions` unchanged since C1 (f11cd59..2c03389) | `git diff --stat` |
| 10 | Close / save prompt / hashes | **PASS**: closed only PID 31760 after user confirmation; save prompt “B06-F01-EV04 has changed” answered **No**; hash before/at prompt/after = AA11735F…DA60 (changed only by Run Now on the disposable copy in row 8); fixture-master unchanged 67DAA44F…E59D; no ETABS left running | `logs/etabs-hashes.txt`, `etabs/row10-close-save-prompt.jpg` |

## Row 5 details (WPF, Release build of 2c03389)

Inputs entered in the UI. Reactions came from the original B06-F01 snapshot (`B06-reactions-20261204T153553Z.json`, SHA-256 7AEF8E4D…). Support offset 0.6 m. Engineer inputs matched the Presentation test document: q_a 250 gross, q_Rd 400, tan δ 0.4, XC2/S4, c_min,dur 25, Δc_dev 10, prepared ground, w_max 0.3, short-term, f_ctk,0.05 2.0 MPa with justification and provenance, no laps, rough interface. Fixed candidates via the manual override (re-evaluated by the engine). Values were read with UI Automation (`ui/*.txt`).

**Row 8.8** (`KSD_ALLOW_TEST_PROFILE=1`, ETH-EC-2015-TEST-ONLY; F01 3000×3000×600, column 400, T16@150, SLS1 Fx 50 / Fz −1500 / My 180, ULS1 γG 1.35 Fx 75 / Fz −2100 / My 270):

| Check | Expected | WPF (unrounded) | Result |
|---|---|---|---|
| GT01-SLS U | 0.950315 | 0.95031466666666686 | match |
| GT01-ULS U | 0.741582 | 0.74158190977307381 | match |
| RC04 U | 1.020254 FAIL | 1.0202541182879974, computed Fail, banner BLOCKED – CALCULATED FAIL | match |
| RC04 trace | l_avail 708, A_sl,eligible 0, l_bd 682.01, method_B fallback | 708; 0; 682.01193520886625; “method_B 0 – Method B not applicable: RC12 §9.8.2.2 anchorage … is not a computed PASS; Method A (full yield) used as the conservative fallback” | match |
| Backfill | 143.208 kN | GT01-SLS N′ = 1778.208 = 1500 + 135 + **143.208**; report load table “Backfill weight 143.21” | match |

Other checks (not in the runbook): RC11 crack width U 1.3390 and RC12 anchorage U 1.0617 are calculated FAILs. RC06/RC07 are BLOCKED because the load is eccentric (Eq. 6.51 outside scope).

**Method B** (TEST-ONLY; F01 3000×3000×500, column 600, T16@100 both ways, SLS Fz −1500, ULS Fz −2100 γG 1.35):

| Check | Expected | WPF | Result |
|---|---|---|---|
| RC04 governing U | 0.893801 | 0.89380058488098479 (Y+, ULS1), banner PRELIMINARY | match |
| RC04 trace | sigma_A, sigma_face, z_A, z_el, B1 1, B2 1, RC12 1 | sigma_A 95.0306, sigma_face 222.6352 MPa, z_A = z_el 386.6304 mm, B1 1, B2 1, RC12 1, A_sl,eligible 1943.60 mm²/m | match |
| RC12 records | once per bar direction/side | X−, X+, Y−, Y+ once each (U 0.8421, Pass) + column starters (NOT VERIFIED: B6 inputs not entered) + laps (N/A) | match |
| RC07 v_Rd,max | 4.488 MPa | 4.488 (= P10 0.5 · ν 0.528 · f_cd 17) | match |

**Production profile** (variable removed from the process environment):
- The Code profile note reads “Available: ETH-EC-2015” only; TEST-ONLY is not offered.
- Opening the TEST-ONLY project is refused: “Code profile 'ETH-EC-2015-TEST-ONLY' is not available.”
- The same Method B project was re-entered under ETH-EC-2015. All 17 formal statuses are NOT VERIFIED or BLOCKED; **none is PASS**. Banner: BLOCKED – CALCULATED FAIL.
- RC04 computes 1.0366: RC12 is blocked, so `method_B` = 0 and the engine uses the Method A conservative fallback.

Reports (DOCX + PDF + JSON) for both TEST-ONLY projects are in `reports/`, with SHA-256 values in `reports/SHA256.md`. The DOCX header and every PDF page carry PRELIMINARY / NOT FOR CONSTRUCTION, and the body carries TEST-ONLY.

## Findings

- **F-EV04-1 (observation, UI robustness, fails safe).** In the production app, after the refused Open of a TEST-ONLY project, the same instance stays inconsistent:
  - The status bar still shows “New project | 0 foundation(s)” after an import.
  - Every committed Project setup edit raises “unexpected error: Code profile 'ETH-EC-2015-TEST-ONLY' is not available.”
  - Nothing is computed or shown as PASS. A fresh instance works normally.
  - Evidence: `ui/F-EV04-1-observation.txt`, `ui/prod-F-EV04-1-unexpected-error-after-refused-open.jpg`.
- **F-EV04-2 (row 8 FAIL).** `Results.JointReact` returns rc = 1 although results exist and all combos are selected in ETABS Show Tables.
  - The ETABS API output selection (`Results.Setup`) appears independent of the Show Tables selection.
  - The adapter deliberately never sets it (runbook: “KSD never changes the output selection”).
  - PM decision needed: either an operator procedure that sets the API output selection, or authorization for KSD to select combos for output on the disposable copy only. The same rc = 1 was seen in C1.
- **F-C1-1 (repeated, accepted observation).** ETABS asks to save at close. Answered No; hashes are recorded.
- The disposable copy’s .EDB hash changed when Run Now was pressed (67DAA44F… → AA11735F…). Only the copy at `C:\KSD-11A\EV04\etabs-disposable\` was affected; the masters and all real models were untouched.
