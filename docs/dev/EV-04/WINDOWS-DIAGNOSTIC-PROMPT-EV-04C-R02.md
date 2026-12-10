# Prompt for the local "Footing tester" session: EV-04C-R02 diagnostics (paste as-is ONLY after PM authorization)

> **STATUS: AUTHORIZED by the PM (2026-12-10), with the amendments in the section "PM amendments" below, which take precedence over the rest of this file.** Code under test: commit `12f2c68` (this file was amended later; documentation only). Background: `docs/eng/EV-04/EV-04C-R02-Output-Selection-Investigation.md`.

EV-04C-R02 output-selection diagnostics. This is observation only, not an acceptance run. The aim is to separate three things:
- the API selection (Results.Setup) from the Show Tables (display) selection;
- what `Results.JointReact` returns;
- what makes ETABS report the model as changed.

Every diagnostic starts from a **fresh copy in a fresh ETABS instance**, so no diagnostic inherits another's state.

**Branch:** `git fetch origin research/ev-04c-r02`, check it out and record the commit.

## SAFETY (mandatory)

- Disposable copies only. Never open, save, analyse, modify, unlock or close a real project model. Ask the user to confirm that no real model is open before you start or close any ETABS instance.
- Exactly one ETABS instance at a time. Close it (answer **No** to any save prompt) and confirm 0 ETABS processes before the next diagnostic.
- Never press Run in ETABS. Never apply anything in an ETABS dialog: open it, read it, screenshot it, then Cancel or Escape.
- Never register a real model. `--registered-sha256` is the hash of the copy being tested.
- Do not commit .EDB files or results files, CSI DLLs, secrets or CES PDFs. Do not change code, tests or tolerances. No merge, no production activation, no Batch 11B.

## Preparation

- **P1.** Template: copy the WHOLE folder `C:\KSD-11A\EV04\etabs-disposable\` (the .EDB and all its analysis result files with the same base name) to `C:\KSD-11A\R02\template\`. Record a file list with sizes, and the SHA-256 of `B06-F01-EV04.EDB` (expected AA11735F…DA60). Do not open the template in ETABS.
- **P2.** Record the SHA-256 of the master fixture `C:\KSD-B06\fixture-master\B06-F01.EDB` (expected 67DAA44F…E59D) at the start and at the end.
- **P3. Real-API build.** Build the solution and `tools\Ksd.Etabs.Extract` with `-p:EtabsApiDll="<ETABS 22>\ETABSv1.dll"`.
  - The new read-only members `DatabaseTables.GetLoadCasesSelectedForDisplay` and `DatabaseTables.GetLoadCombinationsSelectedForDisplay` are assumed shapes.
  - If they do not compile, record the exact compiler message, mark P3 FAIL, run only D0a and D0b (no KSD), and stop. Do not edit code.
- **P4. Regression.** `dotnet test KSD.FoundationDesigner.sln -c Release`. Expect **574 passed**, 0 failed, 0 skipped (Core 345, Persistence 31, P0 101, Presentation 67, Reporting 30).

## Procedure

For each diagnostic Dn:

1. Copy `C:\KSD-11A\R02\template\` to a new folder `C:\KSD-11A\R02\Dn\`. For D5b, copy the .EDB only.
2. Hash the copy's .EDB.
3. Open it by double-clicking it in Explorer (no API open), in a NEW ETABS instance, and note the PID.
4. Before any action, screenshot Display > Show Tables, recording load cases "x of y" and combos "x of y", and the Select Load Cases / Select Load Combinations lists. Cancel.
5. Do the action listed for that diagnostic.
6. Screenshot Show Tables again (same views). Cancel.
7. Close ETABS. Record whether the save prompt appears and its exact text, and answer No.
8. Hash the .EDB again, confirm 0 ETABS processes, and delete the `Dn` folder.

Run the KSD commands in a PowerShell session with `$env:KSD_ALLOW_OUTPUT_SELECTION_TRANSACTION="1"`. Use this command form:

```
Ksd.Etabs.Extract --fixture C:\KSD-11A\R02\Dn\B06-F01-EV04.EDB --out C:\KSD-11A\R02\out\Dn --etabs-pid <PID> --registered-sha256 <copy hash> --diagnose "<steps>"
```

| ID | Purpose | Action (step 5) | Expected to show |
|---|---|---|---|
| D0a | No-interaction control | None: wait 30 s | Whether ETABS prompts to save with no interaction at all |
| D0b | GUI-dialog control | Skip steps 4 and 6. Open Show Tables and the Select Load Combinations dialog once, then Cancel | Whether opening and cancelling the dialogs alone causes the save prompt |
| D1 | **KSD read-only control** | `--diagnose "probe"` (0 Set calls) | Results.Setup flags versus the display selection versus the JointReact rc on an untouched copy (does rc 1 reproduce?), run status, and whether attach + read alone causes the save prompt |
| D2 | One Set(true) | `--diagnose "set:combo:ULS1=on"` | Whether one Set call changes the display selection, the read and the save prompt |
| D3 | Net no-op | `--diagnose "set:combo:ULS1=on;set:combo:ULS1=off"` | H1 predicts ULS1 still in the display list and still read after "off"; whether a reversed change still causes the save prompt |
| D4 | Case toggle | `--diagnose "set:case:Dead=off;set:case:Dead=on"` | Whether re-setting a case that the API reports as on adds it to the display list (I02 E4) |
| D5b | Option C feasibility | .EDB copied alone into an empty folder; `--diagnose "probe"` | Whether results are available without the results files (run status, rc) |

D1 itself is the D5a check: it is a relocated copy of the full folder, so its run status shows whether results survive a full-folder copy.

## PM amendments (2026-12-10; these take precedence)

1. **D0a is a genuine no-interaction control.** Skip steps 4 and 6 entirely: no Show Tables, no dialogs and no screenshots of ETABS dialogs, before or after. Open the copy, wait 30 s without touching ETABS, then close it and record the save prompt.
2. **D6, option C demonstration (extraction from an isolated copy, no reanalysis).**
   - Use a separate fresh **full-folder** copy, `C:\KSD-11A\R02\D6\`, opened by double-click in a new ETABS instance. Never press Run.
   - Skip step 4: no dialogs before the extraction, so the starting state is untouched.
   - With `$env:KSD_ALLOW_OUTPUT_SELECTION_TRANSACTION="1"`, run:
     ```
     Ksd.Etabs.Extract --fixture C:\KSD-11A\R02\D6\B06-F01-EV04.EDB --out C:\KSD-11A\R02\out\D6 --etabs-pid <PID> --select-combos SLS1,ULS1 --registered-sha256 <copy hash>
     ```
   - **PASS** requires all of:
     - verdict PASS and a snapshot is written;
     - SLS1 raw F1 −50 kN, F3 +1500 kN, M2 −150 kNm;
     - ULS1 raw F1 −75 kN, F3 +2100 kN, M2 −225 kNm;
     - ULS1 transferred to the founding centroid matches row 3.3 (Fx 75 kN, Fz −2100 kN, My 270 kNm), checked as in I02 `row8/row33-comparison.txt`;
     - the copy hash and lock state are unchanged;
     - the case run status in the copy is 4 (no reanalysis).
   - Then do step 6 (screenshot only), step 7 (record the save prompt, answer No) and step 8.
   - If results are missing in the copy, record it as **FAIL** with the run status. Do NOT analyse.
3. **Timings.** For D6, record:
   - the template folder size (bytes and file count, `Get-ChildItem -Recurse | Measure-Object Length -Sum`);
   - the copy time (`Measure-Command { Copy-Item ... -Recurse }`);
   - the ETABS opening time, from the double-click until the model is loaded and the title bar names it (stopwatch; state the method);
   - the extraction time (`Measure-Command` around the extractor).

   Also record the copy time for D1–D5b.
4. **Independence and wording.** Every diagnostic, including D6, starts from its own fresh copy in its own new ETABS instance, with 0 ETABS processes between diagnostics. In the report, keep **observations** (what was seen, with evidence file) separate from any **hypothesis** (label it "hypothesis"). Do not state causes.

Order: P1–P4, D0a, D0b, D1, D2, D3, D4, D5b, D6. Report D0a–D5b as DONE / BLOCKED / NOT RUN, and D6 as PASS / FAIL / BLOCKED.

## Report (per diagnostic)

Record each item as observed, without interpretation:
- the .EDB hash before and after;
- the save prompt (yes or no, with its text);
- the Show Tables counts and lists before and after;
- each `diagnosticObservationNN` line from the evidence JSON (Results.Setup flags, display selection, JointReact rc and rows per case, run status);
- the exit code;
- anything unexpected.

Mark each diagnostic DONE, BLOCKED (with the reason) or NOT RUN.

## Evidence

- Raw evidence goes to `C:\KSD-11A\R02\out\`. Sanitized evidence goes to `evidence/ev-04/r02-diagnostics/` (JSON, console output, screenshots, operator log).
- Commit with these trailer lines:
  ```
  Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
  Claude-Session: https://claude.ai/code/session_01LVvDBb3nC6pqM8Gnu87YZa
  ```
- Push. If gh is unavailable, send the table to the cloud session so it can post to issue #8. Then STOP for PM decision.
