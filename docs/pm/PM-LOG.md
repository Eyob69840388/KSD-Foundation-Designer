# KSD-FD-PM log

The Project Manager's (KSD-FD-PM) standing record of decisions and instructions for
every session (KSD-FD-DEV, KSD-FD-AUDITOR, KSD-FD-TESTER).

- **Branch:** `pm/log`. Newest entry first.
- **Authority:** an entry is binding when it records a Product Owner (Eyob Dejene) decision or a PM instruction.
- **Precedence:** AGENTS.md still takes precedence. Nothing here authorizes a merge into `main`, production use for construction, Batch 11B, or any change to the user's real ETABS models.
- **Every session:** read this file at start and on every resume:
  ```
  git fetch origin pm/log && git show origin/pm/log:docs/pm/PM-LOG.md
  ```

---

## 2026-12-30 20:20 EAT: owner request. An identical twin of three repositories under `kinarchitecture`

**Repositories:** `KSD-Foundation-Designer`, `ksd-foundation-docs.` and `Ethiopian-standards-CES-`.
- Copy every branch, tag and the full history.
- `Eyob69840388` stays the working origin for all sessions.
- The twin is refreshed by re-running the mirror.
- Issues and comments (issue #8), settings and Actions are not copied by Git; that is a GitHub limitation.

### Steps

1. The owner, signed in to GitHub as `kinarchitecture`, creates three **empty** repositories with exactly those names: no README, licence or .gitignore. Private is recommended.
2. A session on the owner's PC (whose Git is signed in as `kinarchitecture`) runs, per repository R:
   - `git clone --bare https://github.com/Eyob69840388/R.git C:\KSD-mirror\R.git`
   - `git -C C:\KSD-mirror\R.git push --all https://github.com/kinarchitecture/R.git`
   - `git -C C:\KSD-mirror\R.git push --tags https://github.com/kinarchitecture/R.git`
3. **Verify:** `git ls-remote` of both sides lists the same branch and tag heads.
   - An empty source repository: nothing to push; record "empty".
   - No ETABS, no credential changes, no other changes on the PC.
   - Report the comparison table.

---

## 2026-12-30 20:00 EAT: PM handover

- **T3j delivered:** `ceb559f`, 1086 tests; DEV wrote its handover (`ecd42a3`, `9f5d5f5`).
- **Auditor:** handover `53d2803`/`0070be4`; DR-21 and DR-22 checks done but not written up, DR-23 open.
- **This PM session hands over:** see `docs/pm/PM-HANDOVER.md` and `docs/pm/NEW-SESSION-PROMPT-KSD-FD-PM.md` on this branch.

---

## 2026-12-30 19:20 EAT: T-009 done; evidence pushed (`evidence/r1-009-native` @ `28181a1`); PM rulings; T3j

- **Push:** from the tester's bundle (SHA-256 `fe9a69fc…b095`, verified). Evidence, report and TRIAL-GUIDE only; no `src`/`tests`/`tools` changes. Author KSD-FD-TESTER.
- **Results:**
  - (a) rotated support axes: NOT APPLICABLE on ETABS 22.7 (no GUI, API or e2k route); covered by the unit test `Batch06_ReactionImportTests.cs:184`;
  - (b) RSA and multi-step nonlinear: refused, with a reason;
  - (c) kN-m live session: values correct, including the support at X = 6 m;
  - Part B: trial package rebuilt from `0594c20` (1052 tests; 87 files, hashes correct; start test passed).

### PM rulings

1. **Nonlinear, final state only (NLS1): refuse in R1.** R1 imports results of linear analyses only, as the import notice already says. Any nonlinear case or a combination containing one is "Not importable: nonlinear results are outside R1", untickable, and refused if forced. Lifting this is an R2 topic.
2. **Import right after File > Save (live model reported as `.$et`): a defect to fix.** Saving and then importing is normal work. Fix:
   - when the live session reports a `.$et`, KSD resolves the sibling `<name>.EDB` in the same folder;
   - it requires that `.EDB` to exist with a timestamp at or after the `.$et`, and the live model to be locked/analysed;
   - it then proceeds with the `.EDB` file set as the copy source;
   - otherwise BLOCKED with "Save the model as .EDB (File > Save) and run the analysis, then import";
   - never read or copy the `.$et` as the model.

   Re-test natively (save → import, two runs).
3. **ETABS settings incident:** ETABS crashed on exit during the tester's set-up and reset its settings.
   - The tester restored the plug-in list from its backup.
   - `ETABS.ini` (recent files, personal options) had no backup and is lost; this is reported to the owner.
   - **New rule for KSD-FD-TESTER:** back up `ETABS.ini` **and** the plug-in list before any ETABS session, and restore both at the end if they changed.

### T3j: instruction to KSD-FD-DEV (cloud only, from `0594c20`, then merge in `28181a1` docs)

- Implement rulings 1 and 2, with tests (a fake live session reporting `.$et`; a missing or older `.EDB`; nonlinear cases and combinations).
- Update the import notice and TRIAL-GUIDE.
- Update `NATIVE-TEST-CI4.md`: a new row "save → import" and the ETABS.ini backup step.
- Report, then STOP.

### AUDITOR

- DR-21 (T3i), if not done.
- DR-22: the T-009 evidence `28181a1`.
- DR-23: T3j.

### TESTER, later

A short native re-test of the save → import row and NLS1 refusal on disposable copies, with the ETABS.ini backup rule.

---

## 2026-12-30 06:50 EAT: T3i delivered (`9ed58fd`, report `0594c20`, 1052 tests)

- **Accepted for audit**, including DEV's extra one-line hardening: the app strips `KSD_ALLOW_TEST_PROFILE` from the extraction tool's environment, so `--fixture` stays locked. It is the safe direction; the auditor verifies it.
- **AUDITOR:** DR-21 on `6ca90c4..9ed58fd`.
- **KSD-FD-TESTER, after T-009 in the same session (Part B):**
  - rebuild `KSD-Trial-1` from `0594c20` (Release build, WPF/Presentation tests, package, hashes, start test);
  - keep the previous package as a backup folder.

---

## 2026-12-30 06:45 EAT: PM ruling for T-009 (a), rotated support axes

ETABS 22.7 offers no joint local-axes assignment, either through the API or in the Assign > Joint menu.

- **Time-box:** the model text-file route (export to .e2k, edit and import, on a disposable copy only) gets at most 15 minutes.
- **If ETABS rejects it or offers no such keyword:** record T-009 (a) as **NOT APPLICABLE on ETABS 22.7**. Attach the evidence (menu screenshot, API member list, e2k attempt).
- **KSD's refusal of rotated axes stays covered by its unit tests.** The auditor confirms that coverage in the review.
- **Do not edit any binary model file.**
- **Continue with (b) and (c).**

**Note for the evidence:** setting units and saving through the API unlocked the copy. Analyse last, as the tester did.

---

## 2026-12-30 05:20 EAT: DR-19/DR-20 accepted (`a9c34b9`, `02ccf6c`). AUD-R1-003 (HIGH), 008 and 033 CLOSED; path to the R1 release

**Open findings:**
- 009 (LOW): Windows checks still to do: rotated support axes refused, RSA/nonlinear combinations refused, kN-m units.
- 013: release gate. No final PASS until the check sets and parameters are approved.
- 019: parameter evidence.
- 037 (LOW): a test gap.

### Remaining work to the R1 release

| # | Who | Work |
|---|---|---|
| 1 | DEV, T3i (cloud) | Polish batch (below) |
| 2 | TESTER, T-009 (owner's PC) | Native mini-run on disposable B06 copies for AUD-R1-009 |
| 3 | Owner | Add the licensed CES 149 and CES 158 copies to the CES repository |
| 4 | AUDITOR | Gate 1: confirm parameters P01–P46 and the clause opinions against CES; resolve 019 |
| 5 | PO | Approve the R1 check sets and code profile values (release gate 013) |
| 6 | DEV + AUDITOR | Batch 11B: final acceptance, then the PO releases R1 for internal design use |

### T3i: instruction to KSD-FD-DEV (cloud only, from `6ca90c4`)

1. Disable the Include box of "Not importable" combinations, with the reason as a tooltip (PM 00:30).
2. `NATIVE-TEST-CI4.md` B3: unlock first, and unlocking deletes the result files (PM 00:30).
3. **O-6:** when a selected point is not a restrained joint, say "Point <n> is not a support: select support joints only", not "re-run the analysis".
4. **O-7 TRIAL-GUIDE:**
   - add "if a licence prompt appears, choose sequential mode";
   - set `KSD_ALLOW_TEST_PROFILE=1` for the app only, not in the ETABS launch line.
5. **AUD-R1-037:** add the test for the summary when KSD's own instance cannot be closed by exit or forced end.
6. **O-5:** redact the remaining profile folder name in `evidence/r1-ci4-native/trial-1/T3c-ui-start.txt` by a forward commit on `dev/r1-trial-1`. The evidence branch stays unchanged; no history rewrite.

Report, frozen range for the auditor (DR-21). Then STOP.

### T-009: TESTER brief (step 5), later, at a time the owner chooses

Disposable B06 copies only, each derived from the template. Committed as `KSD-FD-TESTER`. Models chosen only by the owner.

- **(a)** Rotate the local axes of one support; expect import refusal with a reason.
- **(b)** Add an RSA case and a nonlinear case; expect them listed as not importable and refused if ticked.
- **(c)** Set the model units to kN-m; expect correct values (row 3.3) after unit handling.

Same PC rules as step 4. Evidence on branch `evidence/r1-009-native`. Then STOP.

---

## 2026-12-30 00:30 EAT: T3h delivered (`3dff331`, report `6ca90c4`, 1046 tests); PM rulings

- **B3 procedure:** amend `NATIVE-TEST-CI4.md` B3. Moving a point needs the engineer to unlock first, and unlocking deletes the result files at once. On a disposable copy only. The expected message stays R3 "not locked". It goes into the next DEV batch (documents only).
- **Include box:** disable the box of a "Not importable" combination, with the reason as a tooltip, so it cannot be ticked. Next DEV batch; low priority (ticking already gives BLOCKED).
- **Commit author "Claude" on `8f0dfba`:** accepted as a recurrence of AUD-R1-023, with no history rewrite. **KSD-FD-TESTER:** commit as `KSD-FD-TESTER` from now on.
- **AUDITOR:** DR-19 (native evidence `8f0dfba`) and DR-20 (T3h, `8f0dfba..3dff331`) in one run.

---

## 2026-12-30 00:10 EAT: native CI-4 test done; evidence pushed (`evidence/r1-ci4-native` @ `8f0dfba`); PM rulings; T3h

- **Push:** from the tester's bundle (SHA-256 `e1362c6c…cbe24`, verified). No `src`/`tests`/`tools` changes. Only `evidence/`, the T3c TRIAL-GUIDE.md and the report.
- **Result:**
  - imports work in **parallel and sequential** modes;
  - the values are correct;
  - the live display selection is unchanged (0/3 and 0/3; 56/56 and 60/60 in the large model);
  - the originals' contents are unchanged;
  - "positively identified" was logged in both modes;
  - **no licence prompt with two ETABS instances** (bears on AUD-R1-033);
  - lowest free memory 1.67 GB in parallel mode;
  - the large model (125 MB, 61 cases, 5 supports) imported in 22 s.
- **Part B (T3c):** done. 115 WPF/Presentation tests; trial package rebuilt; hashes equal the tested build.

### PM rulings on the three rows that fail "as written" (procedure defects, not product defects)

- **N6:** the repository value test predates CI-5 (it does not acknowledge ENV1). The tester's separate value check matched.
  - KSD-FD-DEV: update the test to acknowledge ENV1 as CI-5 requires. No other change.
- **N8:** ETABS itself re-stamps four `.Y*` files on close, and writes an `.ebk` backup on open, with identical contents. A no-plugin control run reproduces it.
  - **Amended criterion:** the content hashes (SHA-256) of all originals are unchanged.
  - Timestamp changes are acceptable only on files that the no-plugin control run also changes.
  - KSD's own SOURCE CHANGED check during import is unaffected (it runs before any ETABS close).
  - Amend `NATIVE-TEST-CI4.md`.
- **B5:** fixture defect: point 2 of B06 is not a restrained joint. The multi-support case is covered by row L (5 real supports).
  - Amend the procedure to use two restrained joints, or reference row L.

### T3h: instruction to KSD-FD-DEV (cloud only, from `dacf49c`; then merge in `8f0dfba` docs)

1. Base on `dacf49c`; also bring in the T3c TRIAL-GUIDE.md change from `8f0dfba` (fast-forward or cherry-pick; keep the evidence branch as it is).
2. **N6:** update the test (acknowledge ENV1).
3. **Wrong label:** a combination with more than one result row per support must show "Not importable: n rows per support (R1 allows one)", not "Importable". Test with a fixture like row L.
4. **Misleading text:** a BLOCKED import must not say "Reactions read from a disposable copy". Say "No reactions imported: <reason>" and keep the run details.
5. **NATIVE-TEST-CI4.md:** the N8 and B5 amendments above.
6. Report and frozen range for the auditor. Then STOP.

### AUDITOR

- **DR-19:** review the native evidence `8f0dfba` against `NATIVE-TEST-CI4.md` and your §7 criteria, with the PM rulings above. State the status of AUD-R1-003, 008, 009 and 033.
- **DR-20:** review T3h when it lands.

### Process note (owner to confirm)

For row L, the tester used a copy of a real model found in the owner's Telegram downloads ("wubshet", 125 MB). The brief said "if the owner provides one". It was a disposable copy, and no name, reactions or images were committed. But the choice should have been the owner's. **From now on, KSD-FD-TESTER uses only models the owner names.**

---

## 2026-12-29 23:00 EAT: DR-17/DR-18 accepted (`532bd54`). CI-4 fit for the native test; TESTER brief (step 4)

- **Results:** T3f accepted. T3g closes AUD-R1-034, 035 and 036. The `--fixture` mode is gated. 1040 tests at `435d054`.
- **Still open:** AUD-R1-003 (HIGH, native), 008, 009, 013, 019, 033. The native test addresses 003, 008, 009 and 033.

### TESTER brief (step 4): KSD-FD-TESTER, native CI-4 test

Owner's PC, at a time the owner chooses.

- **Branch:** `dev/r1-trial-1` at `dacf49c` (code `435d054`).
- **Procedure:** `docs/dev/CI-4/NATIVE-TEST-CI4.md` at that commit, **exactly**. Disposable engineer copies only, never a real project.
- **Evidence:** commit it to a new branch `evidence/r1-ci4-native` from `dacf49c`, under `evidence/r1-ci4-native/`. If the push is refused (the PC's Git account), make a bundle of that branch in the owner's Foundation design folder and stop; the PM pushes it.

**Pre-checks** (as for R02, 2026-12-21 15:20 and 2026-12-29 18:20):
- only the Windows user `user` is signed in;
- 0 ETABS processes;
- the owner confirms that no real project is open;
- free memory ≥ 2.5 GB before each step. In parallel mode, record free memory with both instances open. If it falls below 0.5 GB, follow the 18:20 rule.

**Must record:**
- both modes, parallel and sequential;
- licence behaviour of the second instance (AUD-R1-033);
- the "positively identified" log line in both modes;
- which B3 message appears;
- O-2 (every case finished) and O-3 (companion files and "SOURCE CHANGED" in parallel mode);
- the D1-state probe of the engineer copy after Import (via the R02 extractor build, as N5 says);
- timings, folder sizes and peak memory;
- the model over 50 MB, if the owner provides one; otherwise record NOT RUN.

**Part B, after the native test, same session:** T3c.
- Release build of the WPF app and the WPF/Presentation tests on the PC.
- Rebuild the trial package `KSD-Trial-1` in the owner's Foundation design folder, with an updated TRIAL-GUIDE.md and hashes.

**Report:**
- PASS / FAIL / BLOCKED / NOT RUN per row of the procedure;
- the issue #8 text in `docs/reports/issue-8/` and in the final message.

Then STOP for PM review.

---

## 2026-12-29 20:50 EAT: DR-15/DR-16 accepted (`75463e0`). CI-4 NOT accepted (AUD-R1-034, HIGH); T3g instruction

- **DR-16:** AUD-R1-005 is CLOSED (T3e verified).
- **DR-15:** CI-4 meets G1/G2/G4, C, R, K, F/I1–I5 and M, but **AUD-R1-034 (HIGH):** the cleanup may exit an instance that could be the engineer's (live PID, or PID unknown).
- **DR-17 (T3f, `e33a17a..40918a6`):** still to be reviewed. It goes into the next auditor run.

### Instruction to KSD-FD-DEV: T3g, on `dev/r1-trial-1` from `0a143ae`, cloud only

1. **AUD-R1-034 (HIGH):**
   - **Before `OpenFile`,** require a **positively identified new PID**: the started instance's PID is known, is not the live PID, and did not exist before `ApplicationStart`.
   - **If that cannot be shown:** BLOCK, release the API object **without** calling `ApplicationExit`, open nothing, and report "copy instance could not be identified; nothing was opened; close any extra ETABS yourself".
   - **`ApplicationExit(false)` and the forced end** apply only to a positively identified KSD-started PID. **Never to the live PID or an unknown one.**
   - Add the auditor's probe cases P1–P3 (they fail at `aba1466`) as regression tests.
   - Update the AGENTS.md exception text to say "positively identified" if needed, and keep the T3f static test in step.
2. **AUD-R1-035 (LOW):** add the two missing tests:
   - a copied file corrupted at the same length (C3);
   - a sibling folder whose name extends the run folder's name (G3).
3. **AUD-R1-036 (LOW):** correct `NATIVE-TEST-CI4.md`:
   - step N5 names the R02 extractor build used for `--diagnose`;
   - step B3's expected result is R3 "not locked".
4. **Observation:** gate the old Batch 06 `--fixture` mode of the shipped extraction tool as TEST-ONLY. It is refused unless the TEST-ONLY profile is active, with a clear message.
5. Report, with the frozen range for the auditor. Then STOP.

### AUDITOR, after T3g

One review covering:
- **DR-17** (T3f, `e33a17a..40918a6`);
- **DR-18** (T3g): re-review CI-4 for AUD-R1-034, 035 and 036, and the `--fixture` gate.

State whether CI-4 is accepted and fit for the native test.

### Native CI-4 test

Only after DR-18 accepts CI-4. KSD-FD-TESTER, on disposable engineer copies.

---

## 2026-12-29 20:30 EAT: T3f delivered (`40918a6`, report `0a143ae`, 1021 tests); PM ruling on accidental combinations

- **Accidental combinations:** no new class in R1. They map as EQU and get 0.9 / 0, which is the stricter side, so no PO decision is needed.
  - Backlog for R2: an accidental class with the 1.0 cap.
  - The report already shows the situation used.
- **AUDITOR:** one combined delta review of `c1430e2..40918a6`, covering:
  - CI-4 (`aba1466`) against the frozen criteria `7343bb6`, with your own G2.3 mutation and static scan;
  - T3e (`a56a70d`) against your 288-footing probe; close AUD-R1-005 if it passes;
  - T3f (`40918a6`): the AGENTS.md exception text, the static test and the seismic rule.

  Record it as DR-15/16/17. State whether CI-4 is fit for the native test.
- **Native CI-4 test:** after that review, by KSD-FD-TESTER, per `docs/dev/CI-4/NATIVE-TEST-CI4.md` (both modes, licence behaviour, a model over 50 MB).

---

## 2026-12-29 20:15 EAT: PRODUCT OWNER DECISION. Seismic and accidental combinations in EQU/UPL

Approved as the PM recommended (TEST-ONLY; CES wording NOT CONFIRMED):
- the T3e stabilising factors 0.9 / 0 apply **only to fundamental (persistent/transient) ULS combinations**;
- **seismic and accidental combinations** keep their declared factors, capped at 1.0 on the stabilising side (EN 1990 Table A1.3).

### Instruction to KSD-FD-DEV: T3f, on `dev/r1-trial-1` from DEV's head, cloud only

1. **AGENTS.md amendment** and static test (20:10 entry, item 1).
2. **The seismic/accidental rule above:**
   - use KSD's existing combination classification;
   - a combination whose situation is unknown is treated as fundamental (0.9 / 0), the safe direction, and the report says so;
   - tests for each situation, including unknown;
   - the report shows the situation and the factors used.
3. Report and frozen range for the auditor (DR-17). Then STOP.

---

## 2026-12-29 20:10 EAT: CI-4 (`aba1466`) and T3e (`a56a70d`) delivered, 1006 tests; PM rulings on DEV's questions

### 1. AGENTS.md exception for option C (PM ruling under the PO's option C approval of 19:10)

`OpenFile`, `ApplicationStart` and `ApplicationExit(false)` are permitted **only on the ETABS instance that KSD itself started for the run**, and only after G3 has confirmed that its model path lies inside that run's own folder.

They remain forbidden on every other instance, including the engineer's live session (G1/G2). Never by process name, never a Save.

**KSD-FD-DEV:**
- amend AGENTS.md on `dev/r1-trial-1` with exactly this exception, citing this entry;
- add a static test that fails if any of these members is reachable from the live-session code.

### 2. T3e min(γ_G, 0.9) and min(γ_Q, 0): confirmed

KSD never raises a stabilising factor above what the combination declares.

### 3. Seismic and accidental combinations: pending the PO

PM recommendation:
- apply 0.9 / 0 only to fundamental (persistent/transient) ULS combinations;
- seismic and accidental combinations keep their declared factors, capped at 1.0 on the stabilising side (EN 1990 Table A1.3; CES wording NOT CONFIRMED).

### Order

1. AUDITOR: DR-15 (CI-4, `c1430e2..aba1466`) and DR-16 (T3e, `58d0fe9..a56a70d`).
2. DEV: the AGENTS.md amendment, the static test and (after the PO answers) item 3.
3. Then the KSD-FD-TESTER native CI-4 test, per `docs/dev/CI-4/NATIVE-TEST-CI4.md`.

---

## 2026-12-29 19:35 EAT: PRODUCT OWNER DECISIONS (a), (b), (c), approved as recommended

All values are TEST-ONLY until the CES wording is confirmed.

- **(a) AUD-R1-018:**
  - F01 column zone: bar spacing at most min(2h, 250 mm). Confirmed; already implemented in T3a (`6fe307a`).
  - F02 wall footings keep 3h / 400 mm.
- **(b) Edge-column punching rule:** applies only to asymmetric cuts, as in the PM ruling of 2026-12-21 15:10, implemented in T2b and verified in DR-10. Confirmed.
- **(c) AUD-R1-005 (remainder: EQU and UPL):** KSD applies its own stabilising factors in EQU (overturning) and UPL (uplift), whatever factors the mapped combination declares:
  - γ_G,stb = 0.9 on the stabilising permanent actions (foundation weight, backfill, stem);
  - 0 on stabilising surcharge or variable actions.
  - These are the EN 1990 Table A1.2(A) recommended values.

### Instruction to KSD-FD-DEV: T3e, implement (c) after CI-4, same branch, cloud only

1. In EQU and UPL, separate the stabilising and destabilising parts.
   - Stabilising permanent × 0.9 and stabilising variable × 0. The destabilising side is unchanged.
   - The structural reaction is taken as the combination gives it; state this in the report.
2. New parameters `P45` (γ_G,stb = 0.9) and `P46` (γ_Q,stb = 0), PendingVerification with candidate values. Seed version bump, as for P43/P44.
3. The report shows both parts and the factors used.
4. Tests:
   - the auditor's 288-footing set (expect U up to about 1.86× the old value, with 5 cases crossing 1.0);
   - unchanged GT02 sliding behaviour (decision P7);
   - any changed expected value gets a reason.
5. Report and frozen range for the auditor. Then STOP.

### AUDITOR

After DEV pushes:
- DR-15 on CI-4 against your frozen criteria (`7343bb6`);
- DR-16 on T3e against your 288-footing EQU/UPL probe. Close AUD-R1-005 if it passes.

---

## 2026-12-29 19:30 EAT: DR-13 and DR-14 accepted; CI-4 addition for AUD-R1-033

**Accepted:**
- DR-13 (`4b153c4`): option C is supported with conditions, and there is no blocker.
- DR-14: AUD-R1-032 closed.
- The CI-4 criteria are frozen at `7343bb6`. **DEV builds against them** (G1–G4, C1–C6, R1–R4, K1–K8, I1–I6).

### CI-4 addition: AUD-R1-033 (a second ETABS instance, licence and memory)

1. **Two modes:**
   - **Parallel (default):** the copy is opened in a second ETABS instance while the engineer's stays open.
   - **Sequential (fallback):** KSD first reads the live session read-only (path, selection, coordinates, lock state) and stores it. It then asks the engineer to save and close their own ETABS, waits until 0 live ETABS processes are owned by the engineer's session, and runs the copy extraction. The engineer reopens their model afterwards.
   - KSD never closes the engineer's ETABS itself.
2. **Choosing the mode:**
   - automatic fallback to sequential when starting the second instance fails (licence refusal, start error or time-out); or
   - when free memory is below 2.5 GB, KSD recommends sequential;
   - either way, the engineer chooses in a dialog and the choice is recorded in the import summary.
3. **Tests:** both modes with fakes, including a licence refusal and a time-out on start, with all I1–I6 invariants.
4. **Native procedure:** both modes. The parallel mode on the owner's PC records licence behaviour and peak memory.

### PO questions to be put to the owner (PM recommendations)

- (a) the AUD-R1-018 values;
- (b) confirming the PM edge-rule scope ruling;
- (c) EQU/UPL stabilising factors (AUD-R1-005, remainder).

Decisions to be recorded on the owner's reply.

---

## 2026-12-29 19:20 EAT: Product Owner decision. Property (boundary) lines in the next version

- **Boundary-line input and checks are deferred to R2.**
  - Options to deliver there: (A) draw or type boundary lines on the Plan page; (B) per-footing side limits; (C) read a `KSD_BOUNDARY` line from ETABS.
  - Use them together with F04/F05, which can design footings against a fixed boundary.
- **R1 disclosure, small and in scope:** with CI-4, DEV adds one limitation line:
  - in the report's design basis: "Property and boundary lines are not checked in this version; footings are centred under their columns";
  - in TRIAL-GUIDE.md;
  - no engine change.

---

## 2026-12-29 19:10 EAT: PRODUCT OWNER DECISION. Option C approved; CI-4 build authorized

The PO approves **option C** exactly as specified in the 19:15 entry and its 19:20 addendum:
- the select-and-import plugin workflow is kept;
- the live session is read-only;
- reactions come from a disposable complete copy.

Options A and B are rejected for R1.

### Instruction to KSD-FD-DEV: CI-4, isolated-copy extraction

- **Branch:** `dev/r1-trial-1` from `c1430e2`. Commits "R1-CI4 …", author KSD-FD-DEV.
- **Use as reference:** the `research/ev-04c-r02` code (`12f2c68`) and the R02 evidence (`372ff6a`). Port only what production needs; the R02 diagnostic tooling stays research-only.

1. **Implement** steps 1–7 of the 19:15 entry and the 19:20 addendum:
   - live session read-only (path, selection, coordinates, lock/analysed state);
   - copy `<name>.*` to a per-run temp folder;
   - a separate ETABS instance on the copy;
   - lock and run-status gate;
   - display selection plus JointReact on the copy only;
   - close without saving; delete; verify the original hashes and timestamps;
   - memory warning below 2.5 GB;
   - consistency check of the selected points (name and coordinates within 1 mm);
   - timings and folder size in the import summary.
2. **Remove or disable any production path that changes the live session's results setup or display selection.** The live session gets no Set* calls.
3. **Every failure path must:**
   - close the copy without saving;
   - delete the temp folder (or report it if deletion fails);
   - leave the original unchanged;
   - end BLOCKED with a clear reason.
4. **Tests (cloud, with fakes or stubs for the CSI API):**
   - the happy path;
   - a not-analysed copy;
   - a missing companion file;
   - a mismatched selection;
   - a moved point;
   - low memory;
   - injected failures at each step (cleanup is always done, the original is never touched);
   - a guard test that no Set* member is called on the live session.
5. **Native test procedure for KSD-FD-TESTER:** write `docs/dev/CI-4/NATIVE-TEST-CI4.md`.
   - The real build against ETABSv1.dll.
   - Run on a fresh disposable "engineer model" copy of the B06 fixture, standing in for the live model:
     - select points; Import;
     - check that the live display selection is unchanged (0/3, 0/3);
     - check that the live model's save-prompt behaviour equals the D0a baseline;
     - check that the original files' hashes are unchanged;
     - check that the reactions match row 3.3.
   - This becomes part of NA-01 to NA-11.
6. **Report:** in `docs/reports/issue-8/` and in your final message, with the frozen range for the auditor. Cloud only: no PC, no ETABS. Then STOP.

**After CI-4:** W12 (G_k from permanent cases), then the native tests.

### AUDITOR

- DR-13 (R02 evidence) and DR-14 (T3d) as in the 19:15 entry.
- Then freeze your reference criteria for CI-4, in particular the "no Set* on the live session" guarantee and the cleanup paths, before DEV delivers.

---

## 2026-12-29 19:15 EAT: R02 evidence on GitHub; recommendation on the extraction policy (CI-4)

`research/ev-04c-r02` is now at **`372ff6a`**. The PM pushed it from the tester's bundle:
- bundle SHA-256 `cc0f32c6…696e`, verified;
- 46 files, all under `evidence/ev-04/r02-diagnostics/`;
- no `.EDB`, results files, DLLs, CES text or user paths.

Note for the auditor: the commit author is "Claude <noreply@anthropic.com>". It was not rewritten, so that the evidence hash stays intact.

### PM reading of R02 (to be confirmed by DR-13)

- **D0a/D0b:** ETABS itself raises "has changed. Save?" on an untouched model, so the I02 R4 save prompt is not proof of a KSD change.
- **D2–D4:** turning a case or combo on adds it to the ETABS display selection; turning it off does not remove it. JointReact follows the display selection. So **option A (full restoration in the engineer's session) is not achievable with the members used.** Option B leaves a permanent trace in the engineer's display settings.
- **D5b:** an `.EDB` copied without its companion files opens unanalysed. Option C must copy the complete model file set.
- **D6 PASS:** an isolated complete copy gives exact reactions (row 3.3), with the original unchanged.
  - Timings: copy about 25 ms (tiny model), ETABS open about 14 s, extraction 0.35 s.
  - Free memory fell by about 0.5 GB with one instance.

### PM recommendation (PO to decide; the CI-4 build waits for that decision and for DR-13 without a blocking finding): option C

1. **Source:** the saved model on disk (the path from the plugin launcher, or chosen by the engineer). Never attach to or change the engineer's running ETABS session for extraction.
   - Warn if the `.EDB` is newer than its result files or not analysed, and ask the engineer to save and run the analysis first.
2. **Copy** every file with the model's base name (`<name>.*`), as in the D6 template set (`P1-template-files.txt`). Copy into a new per-run folder under `%TEMP%\KSD\<run-id>\`.
   - Record SHA-256 and timestamps of the original files before and after.
3. **Open** the copy in a separate ETABS instance through the API.
   - Require it to be locked/analysed and every needed case at run status 4; otherwise BLOCKED with the reason.
4. **Select** the needed cases and combos for display (allowed: it is a copy), call JointReact and write the snapshot.
5. **Close** without saving (exit with no save), even on failure. Delete the per-run folder. Verify the original hashes and timestamps are unchanged; if not, BLOCKED with a "source changed" alarm.
6. **Memory:** warn when free memory is below 2.5 GB, with advice to close other programs or the engineer's own ETABS (on 8 GB PCs).
7. **Evidence:** log the timings and folder size per run, and show them in the import summary.

After CI-4: G_k from permanent load cases (W12) as the next DEV task. Then NA-01 to NA-11 by KSD-FD-TESTER.

### Addendum 19:20 EAT: plugin workflow with option C (the owner's expected workflow)

The owner's workflow stays:
1. Analyse and save the model in ETABS.
2. Select the support points.
3. Run the KSD plugin from ETABS.
4. Import, then design.

Under option C:
- **The live session is used only for read-only calls:**
  - the model file path;
  - the selected point objects and their names and coordinates;
  - the lock and analysed state.
- **No results setup and no display-selection change in the live session.**
- **Reactions come from the disposable copy** (steps 2–5 above).
- **Consistency check:** every selected point must exist in the copy with the same name and coordinates within 1 mm, and the live model must be locked/analysed. Otherwise: "Save and re-run the analysis first" (BLOCKED).
- **Native test to add (NA):** reading the selection from the live session leaves the session unchanged. Check the display selection counts and the save prompt behaviour against the D0a baseline.

### AUDITOR

- **DR-13:** review the R02 evidence at `372ff6a` against your frozen criteria (`0ff8f22`). State whether option C as specified above is supported, and list any blocker.
- **DR-14:** T3d (`87c2bd1..27d22a8`), if not done.

---

## 2026-12-29 19:05 EAT: STOP to any other KSD-FD-TESTER session. R02 is already done

**R02 has been run completely by the local KSD-FD-TESTER on the owner's PC.**
- D6 passed.
- The evidence is committed locally as **`372ff6a`**. It is not yet on GitHub (push refused: the PC's Git account has no write access). The PM will push it from a bundle.
- **`research/ev-04c-r02` still showing `9e8ecda` does NOT mean that R02 is open.**

**Any other KSD-FD-TESTER session** (including the cloud session started on 2026-12-21):
- STOP now;
- do not start, attach to or close ETABS;
- do not run P1 to P4 or any D-step;
- do not commit;
- reply to the owner "Stopped: R02 already done (372ff6a)" and end.

**KSD-FD-DEV:** T3d accepted for audit (`27d22a8`, report `c1430e2`, 874 tests on cloud Linux).
- PM answer: a changed founding level keeps blocking the carry-over (the safe direction). Confirmed for R1.

**KSD-FD-AUDITOR:** DR-14 on `87c2bd1..27d22a8`. Then DR-13 on the R02 evidence once `372ff6a` is on GitHub.

---

## 2026-12-29 18:45 EAT: Product Owner decision. Finish R1 first; R2-P1 deferred

- **R2-P1 (the method documents in the 18:40 entry) is DEFERRED until R1 is released.** Do not start it.
- The R2 order itself (F04, F05, sandbox, mat) stands.
- **KSD-FD-DEV:** T3d only (2026-12-22 09:00 entry), cloud only. Then STOP.
- **KSD-FD-AUDITOR:** DR-14 (T3d) only. Then review the R02 evidence (DR-13) when KSD-FD-TESTER pushes it.
- **KSD-FD-TESTER:** R02 as soon as the PC has ≥ 2.5 GB free (18:20 entry).

---

## 2026-12-29 18:40 EAT: Product Owner decision on R2 order (strap and combined footings before mats)

### R2 sequence

| Stage | Scope |
|---|---|
| R2a | Combined footings (F04) |
| R2b | Strap footings (F05) |
| R2c | ETABS FEM sandbox for out-of-domain F04/F05 |
| R2d | Mat foundations |

- **Mats and FEM:** the owned ETABS sandbox (ARC-04/14, SRS-20 to SRS-24). SAFE export is a possible later option only.
- **R1 remains the priority.** No R2 production code before R1 release.

### Instruction to KSD-FD-DEV (cloud only; while R02 waits): R2-P1, method documents, no production code

Write `docs/eng/R2/R2a-Combined-Footing-Method.md` and `docs/eng/R2/R2b-Strap-Footing-Method.md` on a new branch `dev/r2-planning` from `dev/r1-trial-1` (`87c2bd1`). Each document covers:

1. **Scope and triggers:**
   - when the program proposes F04 (overlap or clear gap below a limit, a property line);
   - when it proposes F05 (an edge column that cannot be centred).
2. **Algorithms**, citing the ADV-01 register (C-series and F-series ids):
   - F04: rigid-footing pressure under several columns; longitudinal moment and shear diagrams; transverse strips; punching per column with the R1 RC06 rules.
   - F05: statics of the edge footing, strap and inner footing; strap design (flexure and shear); footing-to-strap joint; uplift at the interior footing.
3. **Applicability limits** and the "FEM required" boundary, consistent with R1 gate 5.
4. **Reuse of R1:** which checks are reused unchanged, and which need new code.
5. **Data model and UI changes:** grouping columns into one foundation, strap definition, reports.
6. **Benchmark set:** at least 6 F04 and 6 F05 hand-calculation cases with expected results, for the auditor's independent oracles.
7. **Open PO decisions:** list them with a recommendation each.

No changes to `src` or `tests`. Commit and push, report text in `docs/reports/issue-8/`, then STOP.

### AUDITOR (after DEV pushes)

Review the method documents against EN 1992-1-1/CES 149 and freeze independent reference values for the benchmark set. CES wording is still NOT CONFIRMED. No PC use.

---

## 2026-12-29 18:20 EAT: correction. The memory pre-check limit was wrong (PM error)

KSD-FD-TESTER stopped R02 correctly at the pre-check: 1.1 GB free against the brief's "at least 8 GB". The owner's PC has **8 GB installed in total**, so that limit could never be met. Branch, hashes and ETABS checks passed; nothing was changed.

### New limit, replacing "at least 8 GB" in the 15:20 TESTER brief and the 17:05 PC rules

- **Free physical memory ≥ 2.5 GB** before each ETABS diagnostic, measured with only ETABS-free background running.
- **If it is below 2.5 GB:** ask the owner to sign out other Windows users (sign out, not switch), close Edge and other programs, and stop any other KSD session using the PC. Measure again. Never close programs yourself.
- **During D-steps:** if free memory falls below 0.5 GB or ETABS stops responding for more than 5 minutes, record it as an observation, end that disposable ETABS instance (answering No to save), and mark the step BLOCKED (memory). Do not retry the same copy; continue with the next step on a fresh copy.
- **Record** free memory before and after each D-step in the evidence. D6 timings on an 8 GB PC are themselves useful evidence for option C (disposable copy).

All other parts of the brief are unchanged. KSD-FD-TESTER may restart from P1 once the owner has freed memory.

---

## 2026-12-22 09:00 EAT: morning check

**State:**
- `dev/r1-trial-1` is at `87c2bd1` (T3a and T3b pushed; T3c waits for the PC).
- DR-12 is closed at `b01ffd5`: AUD-R1-018 closed, AUD-R1-032 (LOW) new.
- **R02 has still not run:** `research/ev-04c-r02` is unchanged at `9e8ecda`, with no evidence commit.

### PM recommendation to the PO (AUD-R1-018, values TEST-ONLY)

- Confirm the column-zone limit min(2h, 250 mm) for F01.
- F02 wall footings keep 3h/400 (there is no concentrated load under a continuous wall).

### Instruction to KSD-FD-DEV: T3d, fix AUD-R1-032 (cloud only, no PC)

Branch `dev/r1-trial-1` from `87c2bd1`.

- Store the imported support coordinates on each footing record (schema migration; older projects: unknown, so no carry-over).
- Compare the new import with the **stored support coordinates**, not with the editable plan position.
- Message wording: report "support moved by …" only when the support itself moved.
- Tests: the auditor's case B8 (a footing moved on the plan, support unchanged: carry-over applies) and a moved support (no carry-over).
- Report text in `docs/reports/issue-8/`. Commit, push, STOP.

### AUDITOR

Delta-review T3d (DR-14) when it lands. DR-13 (the R02 evidence) stays reserved for KSD-FD-TESTER's evidence.

---

## 2026-12-21 17:10 EAT: R02 ETABS session brought forward to NOW (owner's request)

- **KSD-FD-TESTER:** runs the "TESTER brief (step 2)" of the 15:20 entry now, instead of 2026-12-22 10:00.
- **KSD-FD-DEV:** may continue T3a and T3b in the cloud only. **T3c (any use of the owner's PC) waits** until KSD-FD-TESTER has pushed its R02 evidence and released the PC. Check for its evidence commit on `research/ev-04c-r02` before touching the PC.
- **KSD-FD-AUDITOR:** no PC use until TESTER has finished. Then review the R02 evidence against your frozen criteria (`0ff8f22`) as DR-13.
- **Owner, before TESTER starts:**
  - close all four ETABS processes (save "two-bands-initial" first if it is real work);
  - close other programs in both Windows users;
  - confirm to TESTER that no real project is open.

---

## 2026-12-21 17:05 EAT: correction. Cloud sessions can reach the owner's PC; roles still decide who does what

The owner reports that the cloud sessions can reach the Windows PC (folders, programs, ETABS) through the device link. This **replaces the capability table of the 17:00 entry.** The report-delivery and honesty rules of that entry stay.

| Session | May do on the owner's PC | Must not |
|---|---|---|
| KSD-FD-TESTER (cloud or local, linked to the PC) | ETABS 22.7 on disposable copies only; native tests; WPF builds; the trial package | Open or change real project models; run while another session uses ETABS |
| KSD-FD-DEV | Build the WPF app and the trial package; run the WPF/Presentation tests | Start or attach to ETABS (ETABS stays with TESTER alone, so there is never a duplicate run) |
| KSD-FD-AUDITOR | Read-only checks: run the trial program, compare hashes, inspect evidence | Change folders, settings or the test setup; run ETABS; create evidence it then judges |

### Rules for every session using the PC

- **One session at a time.** Before using the PC, check that no other KSD session is using it (memory is scarce, and only one session can hold screen control). Release computer-use control when done.
- **Memory:** before building or running ETABS, check free memory. Below 8 GB, ask the owner to close programs in **all** Windows users. Never close the owner's programs yourself.
- **ETABS:** the owner confirms that no real project is open before any ETABS step. Never answer Yes to a save prompt.
- **Test results:** state where each test ran (cloud Linux or the owner's PC). Anything not run stays NOT RUN.

---

## 2026-12-21 17:00 EAT: session environments (the owner moved DEV and AUDITOR to the cloud)

| Session | Runs | Can | Cannot |
|---|---|---|---|
| KSD-FD-DEV | Cloud (Linux) | Engine code, Linux-buildable projects and tests; commit and push | Build or run the WPF app or the trial package; ETABS; the owner's Windows folders |
| KSD-FD-AUDITOR | Cloud (Linux) | Oracles, delta reviews, regression of the Linux-buildable projects | Native or WPF checks; touching the owner's PC or test folders |
| KSD-FD-TESTER | **Local**, Claude desktop app on the owner's Windows PC | ETABS 22.7 diagnostics and native tests; WPF builds; the trial package | Production code changes |

### Rules

- **Report delivery:** cloud sessions put each issue #8 report text in `docs/reports/issue-8/<date>-<role>-<topic>.md` on their own branch and in their final message. No Desktop files.
- **Mark test results honestly:** a cloud session states which test projects it ran. WPF or Presentation tests it could not run are marked NOT RUN, never PASS.
- **Trial package rebuilds** are done by KSD-FD-TESTER at the start of its next local session.
- **AUDITOR independence:** the auditor does not change the owner's PC, folders or test setup, even when it can reach them. (The rename of `C:\KSD-11A\R02` on 2026-12-21 was harmless; nothing was deleted, but it is not repeated.)
- **Before 2026-12-22 10:00 EAT:** the owner closes all ETABS processes, four were running, one with the model "two-bands-initial". KSD-FD-TESTER confirms 0 processes before P1.

---

## 2026-12-21 16:00 EAT: T2c and DR-10 accepted; T2d instruction (AUD-R1-031)

**Accepted:**
- T2b, T2c and AUD-R1-030 at `1c9cad3` (832 tests).
- DR-10 at `9310a9c`: no new HIGH or MEDIUM from the delta.
- Trial verdict: YES WITH CONDITIONS.

### PM answers to DEV's T2c questions

1. **Groups:** confirmed. One member's switch does not relax the group. To make a whole group thinner, switch it on for each member.
2. **Re-import:** confirmed for R1. The switch and G_k are not carried over, and the import list warns.
   - Backlog R1.1: carry G_k and the switch over automatically when the support name and coordinates are unchanged, and show the carried values for confirmation.

### Instruction to KSD-FD-DEV: T2d, fix AUD-R1-031

Branch `dev/r1-trial-1` from `1c9cad3`.

- Implement the correction and the acceptance test exactly as written in the auditor's register.
- Every report place that shows design status (project summary, schedule and footing sections) must show STALE when the inputs changed after the stored design, matching the application.
- Add a regression test for each report format: DOCX, PDF and JSON.
- Update the trial program and the issue #8 report text. Commit and push, then STOP.

### AUDITOR

Delta-review `1c9cad3..<DEV head>` for AUD-R1-031 and close it if the acceptance test passes.

---

## 2026-12-21 15:20 EAT: R1 completion plan (owner delegated scheduling to the PM)

| # | When (target) | Session | Work | Gate to the next step |
|---|---|---|---|---|
| 1 | Dec 21–22 | DEV, then AUDITOR | T2b (15:10 entry), then the delta review of AUD-R1-030 and T2b | Auditor: no new HIGH/MEDIUM |
| 2 | **Dec 22, 10:00 EAT** | **TESTER** (owner present at the PC) | R02 diagnostics, per the TESTER brief below | Evidence pushed; PM decides the extraction policy |
| 3 | Dec 23 | DEV | CI-4: extraction per the chosen policy. Then G_k from ETABS permanent cases (W12). | Tests ≥ current; auditor delta |
| 4 | Dec 24–26 | TESTER, then AUDITOR | NA-01 to NA-11 native acceptance on a fresh disposable copy | AUD-R1-003 closed |
| 5 | Dec 27–28 | Owner | Trial on own ETABS models (stage 2), feedback to the PM | Owner feedback triaged |
| 6 | When the CES copies arrive | AUDITOR | Confirm the CES 149/158 wording (G7, P01–P05, §6.2.5, §6.4, §6.7, §9.8.2.2) | All clause opinions CONFIRMED or corrected |
| 7 | ~Jan 2–6 | AUDITOR, then owner | Final R1 acceptance (Batch 11B), then PO approval | R1 released for internal design use |

### Only the owner can do these

1. Paste the one-line prompts that the PM gives.
2. Be at the PC for steps 2 and 4: close all programs in **both** Windows users first, and confirm no real project is open in ETABS.
3. Add licensed CES 149 and CES 158 copies to the CES repository (step 6).
4. Post the pending reports on issue #8 when convenient.

### TESTER brief (step 2): KSD-FD-TESTER, EV-04C-R02 Windows diagnostics

- **Role:** native Windows/ETABS 22.7 testing only. No production code, no test changes, no engineering decisions.
- **Branch:** `research/ev-04c-r02`, expected head `9e8ecda`; code under test `12f2c68`. Commit evidence only there.

**Read in order:**
1. AGENTS.md
2. this log
3. `docs/dev/HANDOFF-CODEX.md` §2
4. `docs/dev/EV-04/WINDOWS-DIAGNOSTIC-PROMPT-EV-04C-R02.md` (its "PM amendments" section takes precedence)

**Task:** P1 to P4, then D0a, D0b, D1, D2, D3, D4, D5b and D6. They have never been run. The earlier tester session is archived and must not be reopened.

**Before P1, confirm and record each of these; stop and report if any fails:**
- the head is `9e8ecda` with no evidence commit (if there is one, it is a duplicate run);
- there are 0 ETABS.exe processes in **all** Windows user sessions;
- the owner confirms that no real project is open;
- `C:\KSD-11A\R02\` does not exist (if it does, the owner renames it to `R02-old-<date>`);
- the local checkout is clean (if not, list the changes and ask the owner; never push them);
- free memory is at least 8 GB;
- the template `C:\KSD-11A\EV04\etabs-disposable\` and the master `C:\KSD-B06\fixture-master\B06-F01.EDB` exist, and their hashes are `AA11735F…DA60` and `67DAA44F…E59D`. Never modify either.

**Hard limits:**
- disposable copies only; one ETABS instance at a time, and 0 processes between diagnostics;
- answer No to every save prompt; never press Run; cancel every dialog;
- never commit `.EDB` or results files, CSI DLLs, secrets or CES text;
- no code or test edits, no merge, no production activation, no Batch 11B.

**Expected results:**
- P4 regression: 574 passed, 0 failed, 0 skipped.
- D6: record the timings (folder size, copy, ETABS open, extraction) and the raw values:
  - SLS1 −50 / 1500 / −150;
  - ULS1 −75 / 2100 / −225, which transfers to row 3.3 as Fx 75, Fz −2100, My 270.

**Report:**
- Keep observations separate from hypotheses, with PASS / FAIL / BLOCKED / NOT RUN per row.
- Put the sanitized evidence in `evidence/ev-04/r02-diagnostics/`, then commit and push.
- Put the issue #8 report text in the final message, and in `Issue-8-Report-R02.md` in the owner's Foundation design folder. Then STOP for PM review.

---

## 2026-12-21 15:10 EAT: scope of the §6.4.3(4)–(5) edge-column rule (PM ruling, the owner's question)

**Ruling: no, the rule is not intended for centred columns in small footings.**

§6.4.3(4)–(5) (Fig. 6.20, reduced perimeter u1*) is for **edge and corner columns**. There the column sits next to a free edge, the control perimeter is open on one side (or on two adjacent sides), and the shear distribution is lopsided.

A centred column in a small footing, where the 2d perimeter is cut equally on opposite sides, is not an edge column. Its free body stays symmetric.

### Rule for KSD-FD-DEV (implement as T2b on `dev/r1-trial-1`, head `406032f`)

1. **Apply §6.4.3(4)–(5) only where the cut is asymmetric:**
   - the governing perimeter is cut by a free edge on one side only (edge case); or
   - it is cut on two adjacent sides only (corner case).
2. **Cuts on two opposite sides, or on all four sides** (a centred column in a small footing): use the β of Table 6.1 / eq. 6.51 with W1 for the actual cut perimeter. This keeps the 2026-12-19 answer that lines meeting two opposite edges keep the linear sum.
3. **Mixed cases** (for example cut on three sides): take the larger U of the two rules.
4. **Keep everything else:**
   - AUD-R1-029 (the larger k for the parallel moment);
   - the edge-reinforcement open item;
   - RC07 uses the same rule.

### Acceptance

- Report how many of the 17 edge-rule FAILs in the 160 moment cases change, and why.
- Rows 3.3 and 8.8 and the concentric cases are unchanged.
- No case that is really an edge or corner case (asymmetric) gets a lower U than at `406032f`.
- Update W14.

**Auditor:** verify against your brute force, with the asymmetry test applied independently.

---

## 2026-12-21: Product Owner decision on sizing and the analytical domain (AUD-R1-030)

Automatic sizing prefers footings with overhang/h ≤ 2.0, with a per-footing switch to allow thinner ones (these then show "FEM required").

- **Built:** the preference, in `8cca823` (evidence `406032f`).
- **Not built:** the per-footing switch. The earlier wording of this entry wrongly said it was done; corrected 15:30.

### 15:30 EAT PM instruction to KSD-FD-DEV: T2c, per-footing switch for thinner footings

Branch `dev/r1-trial-1` from `c3e9cdd`.

1. Add a per-footing declaration on the Foundations page: "Allow thinner footing (outside analytical domain)".
   - Off by default.
   - Turning it on requires the engineer's name and a reason, like the other declarations.
2. **Off:** sizing behaves exactly as at `c3e9cdd`.
3. **On:** sizing may choose footings with overhang/h > 2.0.
   - Their pressure-dependent checks show NOT VERIFIED with the note "FEM required", as gate 5 already does.
   - That status can never become a final PASS while the switch is on.
4. Store the declaration in the project file (versioned migration if the schema changes). Print it in the report's foundation schedule and in the footing section.
5. Tests:
   - off is unchanged (all existing results identical);
   - on allows a thinner optimum and flags it;
   - save and reload are identical;
   - the report shows the declaration.
6. Update the trial program and the issue #8 report text. Commit and push, then STOP.

### AUDITOR

After T2c, run one delta review of `6e28175..<DEV head>`. It covers:
- AUD-R1-030 (the sizing preference);
- T2b (edge-column rule only for asymmetric cuts; DEV reports that all 17 edge-rule FAILs now pass, so verify each one independently);
- T2c (the switch).

---

## 2026-12-19 22:00 EAT: instructions to KSD-FD-DEV (trial build 1, `dev/r1-trial-1`)

**Status when written:** T1 to T3 done (`fdbf186`, 744 tests). The auditor has reviewed T2 and T3 (DR-09) and raised AUD-R1-029.

Fold the following items in as **T2b, before T4**.

### PM answers to the "Readings to confirm" in TRIAL-1-CHECKPOINT.md

1. **Edge-column rules (§6.4.3(4)–(5)) apply only where the control perimeter is cut asymmetrically**, that is, where the column is off-centre relative to the footing edges.
   - A column whose perimeters are cut symmetrically (for example a centred column in a small footing) uses the Table 6.1 linear sum.
   - Update W14 and report how many of the 17 FAIL results change.
2. **Agreed:** cut and straight lines that meet two opposite edges keep the linear sum.
3. **Agreed:** a U > 1 from cohesion alone stays FAIL. Only the former PASS becomes NOT VERIFIED.

### Correction AUD-R1-029

For the parallel-moment k at an edge, use the larger k of the two ratios (c1/2c2 and c1/c2).

Acceptance:
- S32 gives U ≥ 0.3473;
- no case falls below its present value;
- rows 3.3 and 8.8 and the concentric cases are unchanged.

### Continuation

- Continue with T4 to T13 after T2b, as in the trial-1 brief.
- Create an hourly self-resume task in your session if you don't already have one.
- **HARD STOP at 07:00 EAT on 2026-12-20.** At the stop, finish T13 with whatever is done and mark the rest TODO.
- Commit and push after each item. Author `KSD-FD-DEV`, with no AI names.
- The PC is short of memory: build and test one project at a time. Never close the owner's programs.

### For KSD-FD-AUDITOR

- Continue DR-09 as items land, and include T2b.
- Your AUD-R1-029 acceptance test above is the PM's acceptance criterion.

---

## 2026-12-19 16:20 EAT: Product Owner decisions P1–P8 (approved as recommended)

Recorded in full by DEV in `docs/eng/R1-corrections/PO-Decisions-2026-12-19.md` (`bcdebaf`). Summary:

| # | Decision |
|---|---|
| P1 | Gate 4 eccentric punching switched on:<br>• search all a ≤ 2d with every Fig. 6.15 shape;<br>• M_Ed = max(\|M\|, \|M + H·t/2\|);<br>• deduct the soil moment inside the perimeter. |
| P2 | RC09: no PASS from cohesion alone without G_k (NOT VERIFIED). |
| P3 | RC10: min(A_comp, A_eff), plus the §6.7 enhancement up to 3·f_cd. |
| P4 | Laps stay in R1, with the bond condition per layer (AUD-R1-028). |
| P5 | Gate 5: overhang/h ≤ 2.0, peak pressure × 1.07 inside the limit, NOT VERIFIED outside it. |
| P6 | Method B (P33/P34) in the TEST-ONLY profile only; final use waits for the CES 149 wording. |
| P7 | γ_G,inf = 1.0 on sliding GT02 (CI-6 option a). |
| P8 | • CI-5: unmapped-combination acknowledgement.<br>• CI-7: RC11 on quasi-permanent combinations only.<br>• CI-10: stem weight mandatory.<br>• f_ctm from EC2 Table 3.1 (tabulated). |

### PM answers given with the decisions

- **RC10:** also evaluate the N_min state and report the worse result. An undeclared G_k gives an open item, never a final PASS.
- **Manual G_k entry:** approved before CI-4. Show G_k, N_var and N_min, warn when N_var < 0, and make no "safe direction" claims (AUD-R1-025).
- **`RespCombo.GetCaseList`:** approved as an [UNVERIFIED-API] read-only call, implemented after CI-4 and verified live by KSD-FD-TESTER.
- **Punching near edges:**
  - all Fig. 6.15 shapes, highest U;
  - for cut perimeters with moment, the larger of Table 6.1 and §6.4.3(4)–(5) (limited by the 22:00 entry above);
  - the edge-reinforcement flag is an open item, not a BLOCK;
  - RC07 uses the same β rule.
- **Values:** parameters stay TEST-ONLY, CES wording is NOT CONFIRMED, and reports keep NOT FOR CONSTRUCTION.

---

## Team (2026-12-18)

| Name | Role |
|---|---|
| Eyob Dejene | Product Owner: decisions, engineering sign-off, the Windows/ETABS PC |
| KSD-FD-PM | Plans, drafts decisions, writes session instructions, reviews evidence |
| KSD-FD-DEV | Code, tests and evidence on `dev/*`. Never `audit/**`. |
| KSD-FD-AUDITOR | Independent checks on `audit/*` with its own oracles |
| KSD-FD-TESTER | Native Windows/ETABS testing on disposable copies only |

Official reports go to issue #8. This log carries instructions when the owner cannot relay them.
