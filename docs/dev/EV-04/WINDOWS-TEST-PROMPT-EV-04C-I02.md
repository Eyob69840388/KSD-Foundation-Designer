# Prompt for the local "Footing tester" session: EV-04C-I02 (paste as-is)

EV-04C-I02 Windows acceptance of the F-EV04-1 and F-EV04-2 corrections. Authorized by the PM. Do NOT repeat the rows that already PASSED at ded1072 (row 5 engineering spot checks, rows 6, 7 and 10).

**Branch:** `git fetch origin dev/ev-04c-i02-windows-corrections`, check it out and record the commit.

**SAFETY (mandatory)**
- Use disposable ETABS copies only. Never save, analyse, modify, unlock or close a real project model.
- Ask the user before closing any ETABS window, and answer No to save prompts.
- Never register a real model for the transaction.
- Do not commit .EDB files, CSI DLLs, secrets or CES PDFs.
- Do not change engineering code, tests or tolerances. Record failures exactly as found.
- No merge, no production activation, no Batch 11B.

**ROWS**
- **R1. Real-API build.** Run:
  ```
  dotnet build KSD.FoundationDesigner.sln -c Release -p:EtabsApiDll="<ETABS 22>\ETABSv1.dll"
  ```
  Also build `tools\Ksd.Etabs.Extract` the same way. Expect 0 errors and 0 warnings. If a new CSI member does not compile (LoadCases.GetNameList, Results.Setup.Get/Set*SelectedForOutput, Analyze.GetCaseStatus), record the exact compiler message and mark the row FAIL. Do not edit code.
- **R2. Full regression.** Run `dotnet test KSD.FoundationDesigner.sln -c Release`. Expect **559 passed**, 0 failed, 0 skipped (Core 345, Persistence 31, P0 86, Presentation 67, Reporting 30).
- **R3. Row 8, PID reaction extraction (the fix).**
  - Use the analysed disposable copy `C:\KSD-11A\EV04\etabs-disposable\B06-F01-EV04.EDB`, opened in ONE ETABS 22.7. Do not press Run again unless results are missing.
  - Record its SHA-256 (Get-FileHash).
  - In ETABS, note the current output selection (Display > Show Tables > Select Load Cases / Combos for output). Screenshot it.
  - `$env:KSD_ALLOW_OUTPUT_SELECTION_TRANSACTION="1"`
  - Run:
    ```
    Ksd.Etabs.Extract --fixture <that path> --out C:\KSD-11A\EV04I02\row8 --etabs-pid <PID> --select-combos SLS1,ULS1 --registered-sha256 <hash>
    ```
  - PASS requires all of:
    - verdict PASS;
    - the log shows "Original output selection captured", "set and verified", "Reaction rows read" and "restored and verified";
    - the snapshot ULS1 row matches the **row 3.3 benchmark: Fx 75 kN, Fz −2100 kN, My 270 kNm** at the founding centroid (record the raw F1/F3/M2 and the transferred values; signs follow the reaction-on-structure convention, as in row 3.3);
    - the .EDB hash is unchanged before and after;
    - the lock state is unchanged.
  - Record `baselineRc` from the evidence JSON. It is the diagnosis of the original rc = 1.
  - If the read still fails with the selection verified, record the diagnostics line (case run status). That means output selection was NOT the cause: row FAIL, with the evidence.
    - *EV-04C-R02 correction:* that conclusion is not supported. The read-back covers the Results.Setup flags only (see `docs/eng/EV-04/EV-04C-R02-Output-Selection-Investigation.md` §3.1). Record such a failure as "cause not established".
- **R4. Original selection restored.** After R3, check in ETABS (Show Tables, Select Load Cases/Combos) that the output selection equals the R3 screenshot. Screenshot it.
- **R5. Failure-path restoration.** Repeat R3 adding `--inject-failure-after-select`. Expect:
  - verdict BLOCKED with no snapshot;
  - the log shows "injected failure" AND "Original output selection restored and verified";
  - the ETABS selection equals the screenshot;
  - the hash is unchanged.
- **R6. Gate refusals.** Run R3 once with the variable unset and once with a wrong `--registered-sha256`. Both must be BLOCKED, with "not authorized" / "differs from the registered", and nothing changed (selection screenshot unchanged).
- **R7. Project rejection and recovery (F-EV04-1).**
  - Start the WPF app without `KSD_ALLOW_TEST_PROFILE`.
  - Create or open a production project and make an unsaved edit.
  - Open the TEST-ONLY project `EV04-MethodB-F01-production-copy.ksdproj`. Expect "Could not open the project: Code profile 'ETH-EC-2015-TEST-ONLY' is not available. The current project is unchanged."
  - Then, in the SAME instance: the status bar still shows the current project and "unsaved changes"; a Project setup edit raises NO error and updates the status bar; New works; Open of a compatible production project works. Screenshot each.
- **R8. Production restrictions.**
  - Without the variable, the TEST-ONLY profile is not offered.
  - A production project never shows PASS.
  - Without `KSD_ALLOW_OUTPUT_SELECTION_TRANSACTION`, the extractor never changes the output selection: rerun the original command without `--select-combos` and expect the original behaviour (rc 1 / BLOCKED), with the selection unchanged.
- **R9. Plug-in smoke.** NOT RUN unless `tools/Ksd.Etabs.Plugin` changed. Check with `git diff --stat ded1072..HEAD -- tools/Ksd.Etabs.Plugin`; it is expected to be empty.

**EVIDENCE / REPORT**
- Raw evidence goes to `C:\KSD-11A\EV04I02\`. Sanitized evidence goes to `evidence/ev-04/windows-i02/`.
- Keep the earlier `evidence/ev-04/windows/` unchanged.
- Commit to the branch with these trailer lines, then push:
  ```
  Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
  Claude-Session: https://claude.ai/code/session_01LVvDBb3nC6pqM8Gnu87YZa
  ```
- Report rows R1–R9 as PASS / FAIL / BLOCKED / NOT RUN. If gh is unavailable, message session user-8f with the table so it can post to issue #8. Then STOP for PM review.
