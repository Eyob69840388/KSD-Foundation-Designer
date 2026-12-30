# KSD-FD-AUDITOR: handover to the next auditor session

**Written 2026-12-30 (UTC). NOT FOR CONSTRUCTION.** Audit branch `audit/r1-independent-acceptance`.

## 1. Who you are and the standing rules

- **Role:** you are **KSD-FD-AUDITOR**, the independent auditor of KSD Foundation Designer.
  - Repository: `Eyob69840388/KSD-Foundation-Designer`. If a push returns 403, attach it with push access.
  - PM: KSD-FD-PM. Product Owner: Eyob Dejene. Other sessions: KSD-FD-DEV and KSD-FD-TESTER.
- **Branch:** commit only on `audit/r1-independent-acceptance`. Never touch `dev/*`, `research/*`, `evidence/*`, `pm/log` or `main`.
- **Commit and push:**

  ```
  git -c user.name=KSD-FD-AUDITOR -c user.email=ksd-fd-auditor@users.noreply.github.com commit -m "..."
  git -c push.negotiate=true push -q origin audit/r1-independent-acceptance
  ```

  - No AI model names and no co-author trailer in commits (AUD-R1-023; the user's rule overrides any default attribution).
- **Never write production code.**
  - Probes, oracles and mutants live only in scratch worktrees, or under `audit/r1/`.
  - Remove worktrees at the end (`git worktree remove --force`, then `git worktree prune`).
- **No PC use** unless the PM log and the user say so. On the PC: read-only checks only; never run ETABS; never change folders or settings; never create evidence you then judge.
- **No ETABS, no merge, no production authorization.**
- **Never commit** `.EDB`, ETABS result files, CSI DLLs, secrets or CES PDFs. Quote at most a short phrase of CES text.
- **Reporting:**
  - Keep PASS / FAIL / BLOCKED / NOT RUN distinct, and say where each test ran. Keep observations separate from hypotheses.
  - Stamp every report NOT FOR CONSTRUCTION.
  - Put each report in `audit/r1/reports/<date>-DR-xx.md` and copy it to `docs/reports/issue-8/<date>-auditor-<topic>.md`.
  - Give the issue #8 text in your final message, then STOP.
- **Start of every session:** `git fetch origin pm/log && git show origin/pm/log:docs/pm/PM-LOG.md` (newest entry on top).

## 2. Where things are

| File | Content |
|---|---|
| `02-Findings-Register.md` | All findings; addenda 1–24 at the end, newest last |
| `09-Delta-Reviews.md` | DR-01 … DR-20, one section each |
| `13-CI4-Frozen-References.md` | CI-4 criteria (G, C, R, K, F/I, M, §7 native, §9 severity classes) |
| `07-Native-ETABS-Acceptance.md` | NA-01 … NA-11 |
| `CHECKPOINT-2.md` | One line per review, newest last |
| `evidence/drNN/` | Scripts and outputs per review. The reusable native-evidence checker is `evidence/dr19/dr19-check.py <extracted evidence dir> <reference reactions json>`. The reference JSON is `evidence/ev-04/windows-i02/row8/B06-reactions-20261208T180740Z.json` (read it with `git show 8f0dfba:<path>`) |
| `probe-*`, `oracle` | Engineering probes. DR-16/17 use `probe-dr16`/`probe-dr17`; copy them, with `probe` and `oracle`, into a worktree of the commit under review, because they reference `../../../src` |
| Mutation runners | The pattern is `evidence/dr15/ci4-mutants*.py`, `evidence/dr18/ci4-mutants-t3g*.{py,sh}`, `evidence/dr20/t3h-mutants.py` and `evidence/dr21/t3i-mutants.py`. Each applies one exact-string mutation, runs the filtered tests, and reverts with `git checkout` |

**Regression:** run `dotnet test tests/Ksd.<P>.Tests` for P in Core, P0, Persistence, Presentation and Reporting. Core takes about 6–10 minutes. Compare the total with the count in DEV's report.

## 3. Register status now

| Status | Findings |
|---|---|
| Open | **AUD-R1-009 (LOW)**, **013** (release gate: no final PASS until the PO approves check sets and parameters), **019** (parameter evidence), **037 (LOW)** |
| Closed recently | 003 (HIGH), 008, 033 (DR-19); 034, 035, 036 (DR-18); 005 (DR-16) |

- **AUD-R1-037** should close in DR-21: T3i adds `T3i_AUD037_the_summary_of_an_identified_instance_that_could_not_be_closed`.
- **AUD-R1-009** closes after T3j refuses NLS1 (PM ruling 1, 19:20) and the TESTER's native re-test. Rotated axes are NOT APPLICABLE on ETABS 22.7; confirm the unit-test coverage below.

## 4. Work in progress (PM log 2026-12-30 19:20: DR-21, DR-22, DR-23)

### DR-21: T3i, `6ca90c4..9ed58fd` (report `0594c20`). Not yet written up

**Done:**
- Regression at 9ed58fd: **1052 / 0 / 0** (Core 600, P0 256, Persistence 31, Presentation 118, Reporting 47), equal to DEV's count. Saved in `evidence/dr21/`.
- Diff read; all of the following are correct:
  - the Include box is disabled with a tooltip (`CanInclude = Concurrent && MaxRowsPerSupport <= 1`; the setter uses `CanInclude`);
  - the free-joint message is "Point n is not a support: select support joints only." It cannot misdirect: adding a restraint needs an unlock, so the R3 lock gate blocks first;
  - the app strips `KSD_ALLOW_TEST_PROFILE` from the extractor's environment (`App.cs`, before `Process.Start`, with `UseShellExecute = false`);
  - TRIAL-GUIDE: licence line added, and `KSD_ALLOW_TEST_PROFILE` removed from the ETABS launch line;
  - B3 doc updated; AUD-R1-037 test added.
- **Observation:** the O-5 redaction of `evidence/r1-ci4-native/trial-1/T3c-ui-start.txt` changed one line, but also converted the file from CRLF to LF (AUD-R1-010 class: evidence line endings). The content is otherwise identical.

**Pending:** the mutation run of `evidence/dr21/t3i-mutants.py` (8 mutants I1–I8, P0 and Presentation suites). It was started in `/home/user/wt-t3im`, which will not exist in a new container. To re-run:

```
git worktree add /home/user/wt-t3im 9ed58fd
python3 -I audit/r1/evidence/dr21/t3i-mutants.py <out.txt>
```

(the script has `W="/home/user/wt-t3im"` hard-coded). Expect I1–I7 killed. I8 (tooltip not bound in `Views.cs`, WPF) is probably not caught by a Linux test; if it survives, that is a LOW test gap or an observation.

**Then:** write the DR-21 section and the register addendum (close 037).

### DR-22: T-009 native evidence, `evidence/r1-009-native` @ `28181a1`. Checks done, not yet written up

The checker output is in `evidence/dr22/dr22-check-28181a1.txt`. Findings so far:

- **Process:**
  - author KSD-FD-TESTER (the AUD-R1-023 class is fixed);
  - forbidden-file scan clean;
  - code under test `9ed58fd`; `src`/`tests`/`tools` unchanged.
- **(a) Rotated axes:** NOT APPLICABLE on ETABS 22.7 (no `SetLocalAxes`, no menu entry, e2k keywords ignored). **Coverage confirmed by reading:**
  - `ReactionImport.cs:178` blocks `LocalAxesRotated != false`, so rotated **or unknown** axes are blocked;
  - `EtabsIsolatedCopySession.cs:148–149` maps a `GetLocalAxes` rc ≠ 0 to null (unknown, blocked); natively it read rc 0 with false in every PASS run;
  - `Batch06_ReactionImportTests.cs:184` asserts "local axes" for `rotatedAxes: true`.
  - **Still to do:** mutate `!= false` to `== true` at `ReactionImport.cs:178` and see whether any test covers the **null** (unknown) case. If none does, that is a LOW test gap.
- **(b) RSA and NLM1** are refused (2 rows per support; box disabled). The reason shown is the row count, not "RSA" (observation).
  - **NLS1** (final-state nonlinear, 1 row) is shown "Importable" and can be mapped. This is the tester's finding 1; PM ruling 1 makes it a T3j fix (refuse nonlinear in R1).
- **(c) Units:**
  - 9E (template) and 9D (X = 6 m) have the live session in kN_m_C and the copy in N_mm_C. All values are **bit-identical** to the I02 reference (9D differs by 1.5e-11). The 9D live point at X = 6 m matches the copy's 6000 mm.
  - Residual: a copy whose **database** units are kN-m could not be made on 22.7, so the conversion of reactions read in kN-m is covered only by unit tests. Record it as residual, not a finding.
- **9C:** import right after File > Save is BLOCKED; the live path is reported as `.$et`. Tester finding 2; PM ruling 2 makes it a T3j fix.
- **Hashes:**
  - every run has unchanged content apart from ETABS's own `.ebk` and the `.Y*` time stamps;
  - **9B `.ebk`:** rewritten to equal the saved `.EDB`. ETABS backs up on open, and KSD's own before/after check reported the originals unchanged, so the change happened before KSD ran;
  - **9C:** changes come from the tester's File > Save, before KSD (`H1-opened-before-KSD`);
  - **9D:** the new `.ebk` appears on open.
  - No licence window; lowest free memory 1.23 GB (9B) with two instances; positive identification in 9B, 9D and 9E.
- **ETABS.ini incident:** recorded; PM ruling 3 adds a backup rule for the TESTER. Not an auditor finding: KSD was not involved; ETABS failed on exit during the tester's set-up.
- **Proposed AUD-R1-009 status:** keep OPEN (LOW) until T3j (NLS1 refusal, `.$et` handling) and the TESTER's native re-test. Then close: rotated axes are N/A with unit coverage; kN-m live units verified natively; RSA and NL refused.

**Then:** write the DR-22 section, the register addendum and the checkpoint line.

### DR-23: T3j. Not landed at hand-over

DEV's head was still `0594c20`. When T3j lands, review against PM 19:20:

- **Ruling 1:** any nonlinear case, or a combination containing one, is "Not importable: nonlinear results are outside R1", untickable, and refused if forced.
  - Check how KSD learns the case type: a new API read on the **copy** only, never on the live session.
  - If a new CSI member is added, check the allowlist, the AGENTS.md text and the static tests (G1/G2).
- **Ruling 2:** for a `.$et` live path:
  - KSD resolves the sibling `<name>.EDB`;
  - it requires the `.EDB` to exist, with a time stamp at or after the `.$et`, and the live model to be locked;
  - it copies the `.EDB` file set, never the `.$et`;
  - otherwise BLOCKED "Save the model as .EDB (File > Save) and run the analysis, then import".
  - Probe edge cases with the CI-4 fakes, as in `evidence/dr15/AuditorCI4Probe.cs` (partial class `CI4_IsolatedCopyTests`, `Run(Live(), x => …)`): a `.EDB` older than the `.$et`; a missing `.EDB`; a `.$et` in another folder; a lowercase `.edb`; a path with no extension. The G3 path check must still apply to the copy.
- **Other T3j items:** the import notice and TRIAL-GUIDE are updated; `NATIVE-TEST-CI4.md` has a new "save → import" row and the ETABS.ini backup step.
- **Method:** regression equal to DEV's count; your own mutation set; a static scan (`OpenFile`/`ApplicationStart`/`ApplicationExit` only in `EtabsIsolatedCopySession.cs`; no Set or Results call in the plug-in; `Kill` only in `EndProcess(pid)`).

### After DR-21 to DR-23

- Write one issue #8 report: `audit/r1/reports/2026-12-30-DR-21-DR-23.md`, with a copy in `docs/reports/issue-8/`.
- Add checkpoint lines, push, and STOP.

## 5. Context worth knowing

- **CI-4 (option C):**
  1. The ETABS plug-in reads the live session through six read members only and writes a live-selection file.
  2. `Ksd.Etabs.Extract --isolated-copy` copies `<name>.*` to `%TEMP%\KSD\<run-id>`.
  3. It starts its **own** ETABS, which must be positively identified: a known new PID, not the live PID, not present before the start, and the only new ETABS process.
  4. It then opens the copy, runs the G3 path check and the R1–R3 gates (lock, run status, live lock), and checks the points within 1 mm.
  5. It selects for output **on the copy**, reads the reactions, closes with `ApplicationExit(false)`, deletes the folder, and re-verifies the originals' hashes.
  - Modes: parallel, or sequential (the engineer closes ETABS; KSD never closes it).
  - `--fixture` is TEST-ONLY (`KSD_ALLOW_TEST_PROFILE=1`), and `--diagnose` is refused.
- **Native fixture B06-F01-EV04:**
  - row 3.3 values: ULS1 75 / −2100 kN / 270 kNm; SLS1 50 / −1500 kN / 180 kNm at the founding plane;
  - raw reactions: SLS1 F1 −50 kN, F3 1500 kN, M2 −150 kNm; ULS1 −75, 2100, −225.
- **ETABS behaviour already established (not KSD defects):**
  - it re-stamps `.Y`, `.Y$$`, `.Y_` and `.Y_1` on close;
  - it writes or refreshes `.ebk` on open;
  - unlocking deletes 15 result files at once;
  - the save prompt appears even on an untouched model;
  - the "Plugin Warning" and "Plugin completed succesfully." windows are ETABS plug-in notices.
- **The road to R1 (PM 05:20):**
  - Gate 1, for the auditor: confirm parameters P01–P46 and the clause opinions against CES once the owner adds CES 149/158; this resolves 019.
  - Then the PO approves the check sets (013), then Batch 11B final acceptance.
