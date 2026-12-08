# Consolidated Windows real-API acceptance runbook (EV-04 / R1)

**Paste into the local "Footing tester" session only after the PM's RC04 methodology decision.** Windows testing is authorized. The final regression is deliberately deferred until after that decision to avoid duplicated effort.

This runbook supersedes the open rows of `docs/dev/Batch-11A-C1/WINDOWS-RERUN-HANDOFF.md`. Rows already PASSED in Batch 11A or C1 are not repeated unless the code they exercise changed.

---

You are working on the user's Windows PC in `C:\KSD-11A-work\repo`. This is an acceptance run, not development.

**Rules.**
- Do not start Batch 11B. Do not merge into main. Do not activate any production parameter.
- Disposable ETABS models only: the B06 fixtures and copies in `C:\etabs for checking`. Never save, unlock, modify, analyse or close a real project model. If any real model is open, stop and ask the user to close it before rows 6–8.
- Never commit .EDB files, CSI DLLs (`ETABSv1.dll`, `CSiAPIv1.dll`) or secrets. Do not copy CSI DLLs anywhere.
- Keep earlier evidence (`C:\KSD-11A\`, `C:\KSD-11A\C1\`) unchanged. Write new evidence to `C:\KSD-11A\EV04\`.
- Record **PASS / FAIL / NOT RUN / BLOCKED** with the reason for every row. An ETABS call counts as successful only with returned data.

## Steps

1. **Branch.**
   - `git fetch origin <branch named by the PM>`, check it out, and record the commit.
   - Expected: `dev/ev-04c-i01-rc04-method-b` (EV-04C-I01, Method B controlled candidate), unless the PM names another branch.
2. **Clean.** Delete any untracked `ETABSv1.dll` / `CSiAPIv1.dll` copies inside the repo and the tool output folders, and list them.
3. **Real-API build.**
   - Run `dotnet build KSD.FoundationDesigner.sln -c Release -p:EtabsApiDll="<ETABS 22 folder>\ETABSv1.dll"`.
   - Build the same way for `tools\Ksd.Etabs.Plugin`.
   - Save the log as `EV04\01-build.txt`. Expect 0 errors and 0 warnings.
4. **Full regression.**
   - Run `dotnet test KSD.FoundationDesigner.sln -c Release`.
   - Save the output as `EV04\02-tests.txt`.
   - Expect **539 tests** (Core 345, Persistence 31, P0 70, Presentation 63, Reporting 30): the 512 baseline plus 27 EV-04C-I01 tests. All must pass and none may be skipped.
   - Record the exact totals per project.
5. **EV-04 engineering spot checks** in the WPF app, with `$env:KSD_ALLOW_TEST_PROFILE="1"` and Code profile `ETH-EC-2015-TEST-ONLY`.
   - **Row 8.8 project:** F01 3000×3000×600, column 400, depth 1.5, T16@150, cover 60, C30/37, q_a 250 gross, q_Rd 400. Combinations: SLS1 (Fx 50, Fz −1500, My 180) and ULS1 (Fx 75, Fz −2100, My 270, γG 1.35). Expected:
     - GT01-SLS U = 0.950315;
     - GT01-ULS U = 0.741582;
     - RC04 U = 1.020254, a calculated FAIL under a PRELIMINARY/NOT VERIFIED banner;
     - in the RC04 trace: `l_avail = 708`, `A_sl,eligible = 0`, `l_bd = 682.01`, and a `method_B` line saying RC12 is not a computed PASS (Method A fallback);
     - backfill contribution = 143.208 kN (EV-02B).
   - **Method B project (EV-04C-I01):** F01 3000×3000×500, column 600, depth 1.5, T16@100 both ways, cover 60, C30/37, q_a 250 gross. Combinations: SLS (Fz −1500) and ULS (Fz −2100, γG 1.35). Detailing: f_ctk,0.05 = 2.0 MPa, with justification and provenance entered, as for row 8.8. Expected:
     - RC04 governing U = 0.893801 (Method B);
     - the trace shows `sigma_A`, `sigma_face`, `z_A`, `z_el`, `B1 = 1`, `B2 = 1` and `RC12 = 1`;
     - RC12 records appear once per bar direction/side.
   - **RC07 face:** v_Rd,max = 4.488 MPa (P10 candidate 0.5).
   - **Production profile** (variable unset): the same project shows BLOCKED / NOT VERIFIED, never PASS. The TEST-ONLY profile is not offered.
   - Save screenshots and the exported report (DOCX + PDF) with the PRELIMINARY watermark.
6. **PM3 single-instance attach.**
   - Close all ETABS windows (only after the user confirms no real model is open).
   - Start ETABS 22.7 from the Start menu and open one disposable fixture.
   - Run `Ksd.Etabs.Extract` (or the smoke tool) **without** `--etabs-pid`.
   - Record the attach method and the identity (PID, file name, hash unchanged).
7. **"Active instance for API".** In ETABS, set `Tools > Active instance for API`, repeat step 6, and record whether GetObject now succeeds.
8. **PID reaction extraction with available results.** On the disposable fixture:
   - Run the analysis on the **disposable copy only**, so that results exist.
   - In ETABS, select the load combinations for output (Display > Show Tables / Select Load Cases for Output). The operator does this in the disposable model; KSD never changes the output selection.
   - Run the extractor with `--etabs-pid <PID>`.
   - PASS only when `Results.JointReact` returns rc = 0 with rows, and the transferred founding-plane actions for the F01 benchmark match row 3.3: Fx 75, Fz −2100, My 270 (about the founding centroid).
   - Record whether the .EDB hash changed; it is expected to change only on the disposable copy you analysed.
9. **Plug-in smoke** (only if the plug-in or adapter changed since C1; otherwise NOT RUN, unchanged). Load the plug-in in ETABS on a disposable model and confirm read-only behaviour.
10. **Close.** Close only the ETABS windows you opened, without saving real models. If a save prompt appears, answer No and record the file hash (F-C1-1 observation).
11. **Evidence.**
    - Copy sanitized evidence to `evidence/ev-04/windows/`: logs, screenshots, snapshot JSONs and hashes. No .EDB, no DLLs, and no user paths outside `C:\KSD-11A`.
    - Commit to the tested branch with the trailer below and push.
12. **Report.**
    - Post a concise row table on GitHub issue #8: branch, commit, test totals, rows 3–10 status, evidence path.
    - Stop for PM review.

Commit trailer:
```
Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01LVvDBb3nC6pqM8Gnu87YZa
```

## Row register (fill in)

| Row | Item | Status | Evidence |
|---|---|---|---|
| 3 | Real-API build, 0 errors / 0 warnings | | 01-build.txt |
| 4 | Full regression 539 (≥ 512 baseline), 0 failed / 0 skipped | | 02-tests.txt |
| 5 | EV-04 spot checks (8.8, RC07, production gate) | | screenshots, reports |
| 6 | Single-instance attach | | log |
| 7 | Active instance for API | | log |
| 8 | PID extraction with results (row 3.3 match) | | log, JSON |
| 9 | Plug-in (if changed) | | |
| 10 | Close / save prompt / hashes | | hashes |
