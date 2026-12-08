# Prompt for the local "Footing tester" session (paste as-is)

Run the consolidated Windows real-API acceptance for KSD Foundation Designer, EV-04C-I01.

**Repository and branch:**
- Repository: Eyob69840388/ksd-foundation-designer.
- Branch: `dev/ev-04c-i01-rc04-method-b`. Fetch it by name, check it out and record the commit (expected 48afcae or later on this branch).

**Follow:** `docs/dev/EV-04/WINDOWS-REAL-API-ACCEPTANCE-RUNBOOK.md`, steps 1–12, and fill in its row register (rows 3–10).

**Expected results:**
- Real-API build: 0 errors and 0 warnings, for the solution and for `tools\Ksd.Etabs.Plugin`.
- `dotnet test KSD.FoundationDesigner.sln -c Release`: **539 passed, 0 failed, 0 skipped** (Core 345, Persistence 31, P0 70, Presentation 63, Reporting 30).
- WPF, with `KSD_ALLOW_TEST_PROFILE=1` and profile ETH-EC-2015-TEST-ONLY:
  - **Row 8.8:** RC04 U = 1.020254 (FAIL); the trace shows l_avail 708, A_sl,eligible 0, l_bd 682.01, and a `method_B` line saying RC12 is not a computed PASS (Method A fallback). GT01-SLS U = 0.950315. GT01-ULS U = 0.741582. Backfill 143.208 kN.
  - **Method B project:** F01 3000×3000×500, column 600, T16@100 both ways, C30/37, f_ctk,0.05 2.0 MPa with justification. RC04 governing U = 0.893801. The trace shows sigma_A, sigma_face, z_A, z_el, B1 = 1, B2 = 1 and RC12 = 1.
  - **RC07:** v_Rd,max = 4.488 MPa.
  - **Production profile:** never shows PASS.
- ETABS rows 6–10 exactly as the runbook says: single-instance attach, Active instance for API, PID JointReact with results matching row 3.3 (Fx 75 / Fz −2100 / My 270), plug-in only if changed, close without saving.

**Rules (mandatory):**
- Never save, unlock, modify, analyse or close the user's real project models. Use disposable copies only, and close only windows you opened. If a save prompt appears, answer No and record the hash.
- Do not commit .EDB files, CSI DLLs, secrets or CES PDFs. Do not redistribute CSI DLLs.
- Do not change engineering code, tests or tolerances. Record any failure as found.
- No merge to main, no production activation, no Batch 11B.

**Evidence:**
- Raw evidence goes to `C:\KSD-11A\EV04\`.
- Sanitized evidence goes to `evidence/ev-04/windows/`.
- Commit to the same branch with these trailer lines:
  ```
  Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
  Claude-Session: https://claude.ai/code/session_01LVvDBb3nC6pqM8Gnu87YZa
  ```
- Push, then post the row table (branch, commit, totals, rows 3–10, evidence path) on GitHub issue #8. Stop for PM review.
