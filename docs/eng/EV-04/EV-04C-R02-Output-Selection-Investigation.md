# EV-04C-R02: output-selection investigation (bounded)

- **Authorization:** PM decision on issue #8, 2026-12-10 (EV-04C-R02).
- **Branch:** `research/ev-04c-r02`, based on evidence commit `e6725ee`.
- **Status:** RESEARCH COMPLETE, for PM decision. No live run has been made. Every ETABS statement below is either taken from the I02 evidence or labelled as a hypothesis.
- **Not done:** no permanent extraction policy, no writes to real models, no production activation, no merge and no Batch 11B.

## 1. Question

In EV-04C-I02 R3, the controlled transaction extracted the correct ULS1 reaction, matching row 3.3. It then reported "Original output selection restored and verified". Despite that, ETABS did not return to its prior state (R4 FAIL):
- the Show Tables selection changed;
- later reads succeeded where the first read had failed;
- ETABS asked to save on close.

This investigation looks at why the read-back passed while the observed state changed. It compares three ways forward:
- **A:** complete restoration.
- **B:** explicitly authorized session-only selection changes.
- **C:** extraction from an isolated disposable copy.

It also prepares a minimal diagnostic procedure to settle the open hypotheses.

## 2. Evidence (I02, disposable copy B06-F01-EV04, PID 36116, ETABS 22.7.0)

Source files: `evidence/ev-04/windows-i02/` (README, `operator-log.txt`, `row8/`, `row-r5/`, `row-r8-extract/` console and JSON, `screens/`).

| # | Moment | Results.Setup Get flags (API) | Show Tables (GUI) | `Results.JointReact` |
|---|---|---|---|---|
| E1 | Before R3 | not read before R3; the R3 capture (E2) is the first reading | cases 0 of 3, combos 0 of 3 (`R3-selection-before*.jpg`) | rc 1, no rows (R3 baseline read) |
| E2 | R3 capture | Dead, Live, Modal, ~LLRF **on**; ULS1, SLS1, ENV1 **off** | (as E1) | n/a |
| E3 | R3 during | set: cases off, ULS1 and SLS1 on; read-back matches | not observed | rc 0, **2 rows** (SLS1, ULS1) |
| E4 | R3 end | restored to E2; read-back matches | cases **3 of 3**, combos **2 of 3** (SLS1, ULS1) (`R4-*.jpg`) | n/a |
| E5 | R5 baseline | R5 capture identical to E2 (combos **off**) | 3 of 3 / 2 of 3 | rc 0, **5 rows** |
| E6 | R5 end | restored to E2; read-back matches | 3 of 3 / 2 of 3 | (injected, no read) |
| E7 | R8, no Set call | not read (last reading: E6, combos off) | 3 of 3 / 2 of 3 | rc 0, 5 rows: **Dead, Live, Modal, SLS1, ULS1** |
| E8 | Close | n/a | n/a | ETABS asks "B06-F01-EV04 has changed. Save current changes?"; answered No |
| E9 | Throughout | n/a | n/a | .EDB SHA-256 AA11735F…DA60 unchanged; locked = true |
| E10 | R5 | `Analyze.GetCaseStatus`: Dead, Live, Modal and ~LLRF all status 4 (finished) | n/a | n/a |

Other recorded facts:
- The API enumerates **4** load cases (including `~LLRF`), while the GUI counts **3**.
- The operator opened the Show Tables and Set Combo Selection dialogs during R4. A mis-click highlighted ENV1, the dialog was cancelled with Escape, and nothing was applied. The 3 of 3 / 2 of 3 counts were seen *before* that dialog was opened.
- Between E6 and E7, only the R6 refusals ran, and they made no Set call.

## 3. Findings and hypotheses

### 3.1 API selection versus GUI selection

**Evidence-based finding F1.** The values returned by `Results.Setup.Get*SelectedForOutput` did not describe the state that `Results.JointReact` used, at two separate moments:
- **E1 and E2:** Get reported all four cases on, yet JointReact returned rc 1 with no rows.
- **E6 and E7:** Get last reported SLS1 and ULS1 off, yet JointReact returned SLS1 and ULS1 rows without any intervening Set call.

So a Get read-back, which is what I02 "verified", is **not a sufficient oracle** for restoration. This is the direct reason R3 logged "restored and verified" while R4 failed.

**Evidence-based finding F2.** In every observation, the set of names JointReact returned equals the Show Tables selection:
- E1: 0 + 0 selected, rc 1.
- E7: 3 cases + SLS1 and ULS1, 5 rows.

The match covers both counts and names (ETABS shows the hidden `~LLRF` case in neither).

**Hypotheses (not established):**

| ID | Statement | E1 | E3 | E4 | E5/E7 | Discriminating diagnostic |
|---|---|---|---|---|---|---|
| H1 | JointReact follows the database-tables display selection that Show Tables shows. A `Set*SelectedForOutput(name, true)` adds the item to that selection; `Set…(name, false)` does not remove it. | fits (empty, rc 1) | fits (ULS1 and SLS1 added, 2 rows) | fits (cases re-added on restore, combos not removed) | fits (5 rows = display list) | D3 (on, then off: H1 predicts ULS1 still shown and still read), D4 |
| H2 | Results.Setup keeps an internal selection that Get does not report faithfully, for example a default "on" for never-touched cases. Set calls overwrite it, and Set(false) on combos does not take effect. | fits | fits | partly (does not explain the GUI change unless the GUI shows that internal state) | fits | D1 (display getter versus Get), D3 |
| H3 | Results are loaded lazily: the first Set call (or first results access after the GUI opened) loads results, after which reads succeed. | fits | fits | does not explain the GUI change | **contradicted by E7 contents:** the rows include combos that Get reported off | D1 (rc 1 again on a fresh copy with no Set) |

H1 is the most economical explanation of all ten observations. However, it rests on one session with a single run per row, so it is a hypothesis for D1–D4 to test, not a finding.

### 3.2 Enumeration

- `LoadCases.GetNameList` returns `~LLRF`, which ETABS hides in the GUI.
- The transaction captures and restores it like any other item, which is harmless.
- However, any comparison against GUI counts must exclude it, and option A's "complete" capture must decide whether hidden cases are in scope.
- D1 records the display getter's list for comparison.

### 3.3 Results availability

- At R5, all cases had run status 4 and the model was locked (analysed).
- No evidence shows the results were unavailable. The rc 1 at E1 coincides with an empty display selection, not with missing results.
- **Not established:** the run status at E1 itself, because diagnostics were only collected after a failed post-selection read. D1 records it on a fresh copy.

### 3.4 Dirty (modified) state

- ETABS reported the model as changed on close, while the .EDB on disk was unchanged throughout. The modification is in memory only.
- **Not established:** which action marked it modified. Candidates:
  - any `Set*SelectedForOutput` call, even one later reversed;
  - the operator opening the Show Tables or Set Combo Selection dialogs, even when cancelled;
  - attaching with `GetObjectProcess` and reading;
  - ETABS prompting for any analysed model.
- Controls D0a (no interaction), D0b (GUI dialog only) and D1 (KSD read-only) separate these from the Set calls (D2–D4).
- **Constraint:** KSD has no permitted way to clear the modified flag. `Save` is forbidden, and no "mark clean" member is in scope. If the Set calls mark the model modified, no in-session restoration can be complete.

### 3.5 Corrections made on this branch (wording only)

These corrections change no behaviour. The baseline is preserved: 559 tests unchanged, plus 15 new, giving 574 passing.

- **Injected-failure diagnostic (README R5 "wording observation").** For an injected failure, the message now says it is a TEST-ONLY injected failure in place of the read, that no ETABS read was made, and that it "says nothing about the cause of any results-read failure". It no longer appends case run-status diagnostics.
- **Unsupported causal wording.** "Output selection is therefore not the cause" is replaced: "The cause is NOT established: the read-back covers the Results.Setup flags only, not the ETABS display selection or other results state".
- **Restore wording.** "Original output selection restored and verified" becomes "Captured Results.Setup output flags restored and read back". Each restore line now states what the read-back does **not** cover: display selection, later results-read behaviour and the modified state.
- **Extractor header.** The header comment no longer claims the tool never changes the output selection.

## 4. Option comparison

| Criterion | A. Complete restoration | B. Authorized session-only changes | C. Isolated disposable copy |
|---|---|---|---|
| Effect on the user's open model | Changes it, then tries to undo | Changes it (in memory), with explicit consent | **None**: the user's ETABS session is never attached |
| Can it be complete? | **Not by construction** if Set calls dirty the model (no permitted way to clear the flag). Needs an oracle for the read-path state (F1); the display getters are unverified, and restoring the display selection would need display **setters**, a new write surface. | Does not claim restoration; the change is disclosed | Nothing to restore: the copy is closed unsaved and deleted |
| Fits the standing rule "never modify real models" | Only if restoration is proven complete, which it is not today | **No** for real models; yes for disposable models | **Yes** |
| Save-prompt risk | Remains unless proven otherwise | Remains; the operator must answer No | Confined to the copy |
| API surface | Adds display getters and probably setters, plus a behavioural check | Existing I02 site (proven numerically in R3) | Existing I02 site, plus a way to open the copy: operator-opened for now; `OpenFile`/`ApplicationStart` would need a separate PM allowlist decision |
| Prerequisites | D1–D4 must show a complete, verifiable restore path | Operator consent per run | **D5**: results must survive the copy (results files travel with the .EDB); a second ETABS instance (licence, time) |
| Data represented | Live session | Live session | The **saved** analysed model. The copy hash must equal the source hash, and the run status in the copy must be 4. Unsaved edits in the user's session are deliberately excluded. |
| Complexity / burden | High; open-ended | Low | Medium (copy, open, attach by PID, discard) |
| Evidence today | R4 FAIL | R3 numerical PASS; R4 shows the side effects are real | Operators already work on disposable copies; that copied results travel is **unverified** |

### Recommendation

**C** should be the target for any extraction from a real project. It is the only option that meets the standing protection rule without relying on a restoration that the evidence shows cannot currently be verified, and may not be completable at all (§3.4).

- **B** is kept, but only as the TEST-ONLY mode on registered disposable copies (the I02 behaviour, with the corrected wording). Inside option C, B's changes happen on the copy, so B becomes an implementation detail of C.
- **A** is not pursued as a guarantee. The finally-block restore stays as hygiene, and its log now says exactly what it covers.

The recommendation depends on the diagnostics:
- **If D5 shows results do not survive copying:** C needs re-analysis of the copy, which is outside the current allowlist and needs a PM decision. Until then, the operator must supply an analysed disposable copy, which is C done manually.
- **If D1–D4 show H1 and that Set calls do not dirty the model:** a verifiable A becomes conceivable, but it needs display setters. That is a separate PM decision.

**Independent improvement (proposed, not implemented, because PM excluded a permanent policy):** a behavioural restoration check. After the restore, repeat the baseline read and compare the return code and returned case names with the baseline. On the I02 evidence this check would have reported R3 as a FAIL automatically, since the baseline was rc 1 and the post-restore read rc 0 with rows.

## 5. Diagnostic tests prepared

**Code (TEST-ONLY, gated exactly like the I02 transaction).**
- `Ksd.Etabs.Extract --diagnose "<steps>" --registered-sha256 <SHA>`, which requires `KSD_ALLOW_OUTPUT_SELECTION_TRANSACTION=1` and the registered disposable path and hash.
- Steps are `probe` or `set:case|combo:NAME=on|off`.
- After every step the tool records:
  - the Results.Setup flags for all items;
  - the display selection, from two new **read-only** getters (`DatabaseTables.GetLoadCasesSelectedForDisplay` and `GetLoadCombinationsSelectedForDisplay`, [UNVERIFIED-API]);
  - the JointReact return code and rows per case;
  - the case run status.
- It restores nothing: the copy is fresh and is closed unsaved. It never writes a snapshot.

**Audits.**
- Display-selection setters, `SetTableForEditing…` and `ApplyEditedTables` are banned everywhere.
- `DatabaseTables` may appear only in the gated site.
- The gated-site allowlist is extended by the two getters only.

**Tests.** `tests/Ksd.P0.Tests/EV04C_R02_DiagnosticTests.cs` adds 15 stub tests:
- step parsing;
- probe is a read-only control (0 Set calls);
- raw divergence is recorded;
- nothing is restored;
- a failed step stops the run;
- a display read failure is reported;
- a wrong hash is refused before the grant;
- the read-only audit.

The existing I02 tests were updated for the new wording, and the assertions are stricter: they also assert the old wording is absent.

**Windows procedure:** `docs/dev/EV-04/WINDOWS-DIAGNOSTIC-PROMPT-EV-04C-R02.md`. It has independent fresh copies, a no-KSD control, a GUI-only control and a KSD read-only control. **It must not be run until the PM authorizes it.**

## 6. Limits

- One live session (I02) with a single run per row; no live run in R02.
- All ETABS behaviour above H1–H3 is hypothesis.
- The `DatabaseTables` member names and signatures are assumed. The Windows R1 build against the real `ETABSv1.dll` is the first check; if it fails, record the error and stop, without editing code.
- This investigation used one bounded working window, as instructed.
