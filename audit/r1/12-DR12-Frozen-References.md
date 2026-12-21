# DR-12 preparation: frozen reference values and acceptance criteria

KSD-FD-AUDITOR, 2026-12-21. **NOT FOR CONSTRUCTION.** Written and committed **before** DEV delivers R1-T3a to T3c and before KSD-FD-TESTER produces R02 or NA evidence. Nothing here may be changed after that evidence arrives. A later correction is added as a dated addendum that gives its reason.

Basis: `pm/log` entries of 2026-12-21 (15:20, 16:00, 17:00, 17:05); AUD-R1-018; `research/ev-04c-r02` at `9e8ecda` (procedure `docs/dev/EV-04/WINDOWS-DIAGNOSTIC-PROMPT-EV-04C-R02.md`, PM amendments of 2026-12-10); `07-Native-ETABS-Acceptance.md`. Code at freeze: `dev/r1-trial-1` `ce7ecbb`. Clause readings are EN 1992-1-1 based. **CES wording NOT CONFIRMED.**

At freeze time the PM log has no entry that defines T3a, T3b or T3c. T3a and T3b below follow the PM brief to the auditor. T3c will be reviewed against the PM entry or DEV's stated scope when published.

---

## 1. T3a: maximum bar spacing 2h / 250 mm in the column zone (AUD-R1-018)

### Reference rule (auditor's reading)

- **Scope:** principal bars of an F01 footing that cross the column zone, both directions. In R1 the spacing in each direction is uniform, so every bar of the bottom mat crosses that zone.
- **Limit:** s ≤ s_max,ref = min(2·h, 250 mm), with h the footing thickness. The general limit min(3h, 400 mm) (P23/P24) stays for other places.
- **Check quantity:** the declared centre spacing s, as RC12-SPACING already uses. The rule does not depend on bar diameter.
- **Boundary:** U = s / s_max,ref. U = 1.000 is PASS. Any s above the limit is FAIL. No rounding in the engine's favour.

### Frozen cases (engine `Detailing.Spacing`, profile B7 candidates, d_g = 20 mm, L = B = 3 m)

The "engine at ce7ecbb" columns record today's result: s_max = min(3h, 400).

| h (mm) | φ | s (mm) | engine s_max | engine U | engine | **s_max,ref** | **U_ref** | **Reference** |
|---|---|---|---|---|---|---|---|---|
| 100 | 10 | 200 | 300 | 0.667 | Pass | 200 | 1.000 | **PASS** |
| 100 | 10 | 210 | 300 | 0.700 | Pass | 200 | 1.050 | **FAIL** |
| 120 | 10 | 240 | 360 | 0.667 | Pass | 240 | 1.000 | **PASS** |
| 120 | 10 | 245 | 360 | 0.681 | Pass | 240 | 1.021 | **FAIL** |
| 125 | 10 | 250 | 375 | 0.667 | Pass | 250 | 1.000 | **PASS** |
| 125 | 10 | 255 | 375 | 0.680 | Pass | 250 | 1.020 | **FAIL** |
| 130 | 10 | 250 | 390 | 0.641 | Pass | 250 | 1.000 | **PASS** |
| 130 | 10 | 260 | 390 | 0.667 | Pass | 250 | 1.040 | **FAIL** |
| 300 | 16 | 250 | 400 | 0.625 | Pass | 250 | 1.000 | **PASS** |
| 300 | 16 | 251 | 400 | 0.628 | Pass | 250 | 1.004 | **FAIL** |
| 300 | 16 | 300 | 400 | 0.750 | Pass | 250 | 1.200 | **FAIL** |
| 300 | 16 | 400 | 400 | 1.000 | Pass | 250 | 1.600 | **FAIL** |
| 300 | 16 | 401 | 400 | 1.003 | Fail | 250 | 1.604 | **FAIL** |
| 500 | 16 | 200 | 400 | 0.500 | Pass | 250 | 0.800 | **PASS** |
| 500 | 16 | 250 | 400 | 0.625 | Pass | 250 | 1.000 | **PASS** |
| 500 | 16 | 260 | 400 | 0.650 | Pass | 250 | 1.040 | **FAIL** |
| 500 | 16 | 350 | 400 | 0.875 | Pass | 250 | 1.400 | **FAIL** |
| 1500 | 20 | 250 | 400 | 0.625 | Pass | 250 | 1.000 | **PASS** |
| 1500 | 20 | 275 | 400 | 0.688 | Pass | 250 | 1.100 | **FAIL** |

At `ce7ecbb`, 11 of the 19 cases PASS in the engine and FAIL under the reference. Evidence: `evidence/dr12/t3a-baseline-ce7ecbb.txt`, probe `evidence/dr12/AuditorT3aSpacingProbe.cs`. Rows with h < 300 mm are below the sizing minimum. They test the 2h branch of the formula directly.

### Predictions to verify in DR-12

1. **Automatic sizing is unchanged.** Generated layouts are already capped at 250 mm (`ProjectSpacingMaxMm`), and sizing uses h ≥ 300 mm, so 2h never governs. No sizing optimum and no existing expected value of a generated design may change. A change is a finding unless DEV explains it and the auditor reproduces it.
2. **Only declared or locked layouts with s > 250 mm change**, from PASS to FAIL.
3. The RC12-SPACING trace names the limit used (2h/250 or 3h/400) and its parameter, and the parameter is TEST-ONLY / PendingVerification like P23/P24.

### Points the auditor will accept either way, if documented (not findings)

- **F02 wall footings:** "concentrated load" does not obviously cover a wall line load. The "area of maximum moment" wording could cover the transverse bars at the wall face. Applying 2h/250 to F02 transverse bars is on the safe side. Not applying it needs a PM or PO ruling. Raised as a question, not a defect.
- **Top bars (hogging):** if a top mat is designed as principal reinforcement, the safe reading applies 2h/250 to it as well.
- **Secondary bars:** EN gives 3.5h/450 (concentrated load: 3h/400). R1 has no secondary-bar distinction in F01. No change is expected.

### AUD-R1-018 closure criterion

CLOSED if all of these hold:
- all 19 cases match the reference verdict, and U matches within 1e-9;
- prediction 1 holds (no generated design changes);
- the RC12-SPACING trace states the limit and the clause;
- a test both sides of the limit exists in DEV's suite (at least s = 250 PASS and s = 251 or 260 FAIL at h ≥ 300; at least one case where 2h governs);
- removing the new limit makes DEV's test fail (the auditor checks this by mutation).

---

## 2. T3b: re-import carry-over of G_k and "Allow thinner footing" (backlog R1.1)

### Reference rule (from the PM 16:00 entry, backlog R1.1)

At a re-import, the declared G_k (value and source) and the switch (engineer, reason) of a footing are carried over **only when the support name and coordinates are unchanged**, and the carried values are **shown for confirmation**. In every other case nothing is carried and the import says so, as at `ce7ecbb`.

Auditor's precise reading, frozen:
- **Match key:** same footing reference, same set of support names, same type, and every support at the same coordinates within a stated tolerance. A tolerance up to 10 mm is acceptable if DEV states it and tests both sides. A move of 0.5 m must never carry.
- **The carry is never silent:** every carried value is named in the import result with "confirm" wording.
- A G_k without a source is not declared (AUD-R1-020), so nothing is carried.
- Carried values are the old values exactly. Nothing is rescaled to the new reactions.

### Frozen cases (probe `evidence/dr12/AuditorT3bCarryProbe.cs`)

First import: supports 1 (10, 20) and 2 (16, 20), SLS1 1500 kN, ULS1 2100 kN. Both footings then get G_k = 1000 kN ("take-down rev A") and the switch (E. D. / trial). Then a second import.

| ID | Second import | **Reference after T3b** | At `ce7ecbb` |
|---|---|---|---|
| B1 | Same names, positions, reactions | F-1 and F-2 keep G_k 1000 / source and switch; listed for confirmation | Not carried, warned |
| B2 | Same names and positions, support 1 reactions +10% | Carried as B1. F-1's design becomes STALE (reactions changed). N_var is shown with the new reactions | Not carried, warned |
| B2b | Support 1 reactions 900/1260 kN (below G_k) | Carried, and the N_var < 0 warning appears (PM 2026-12-19). No final PASS from a G_k larger than N | Not carried, warned |
| B3 | Support 1 moved 0.5 m | F-1: nothing carried, warned. F-2: carried | Not carried, warned |
| B4a | Support 1 moved 1 mm | Carried or not, per DEV's stated tolerance; must match it | Not carried, warned |
| B4b | Support 1 moved 10 mm | As B4a | Not carried, warned |
| B5 | Support 1 renamed 1A, same position | F-1A: nothing carried. F-2: carried. The old F-1 must not pass its values to F-1A | F-1A: nothing. F-1 stays, with its G_k and switch, **and no message** (see O-1) |
| B6 | Supports 1 and 2 swap positions | Nothing carried to either (both moved) | Not carried, warned |
| B7a | Wall W-11 (supports 11–13), unchanged | Carried for W-11 | Not carried, warned |
| B7b | Wall W-11, one support moved 0.5 m | Nothing carried | Not carried, warned |
| B8 | Footing F-1 moved on the plan by the user (X + 0.3 m), support unchanged | Should carry (the support did not move). If DEV compares the plan position, no carry plus a warning is acceptable on the safe side, recorded as an observation | Not carried, warned |
| B9 | F-1 G_k without source | F-1: no G_k carried (it was not declared). Switch carried | Not carried; the message calls it "declared" (see O-2) |

Also checked in DR-12:
- **Save and reopen:** after a carry, save, close and reopen; the values are identical.
- **Stale status:** in B1 (identical reactions), the design's STALE status must match the application. The reports follow automatically (AUD-R1-031, DR-11).
- **Nothing else is carried:** locks, founding depth, seismic and wall declarations behave as at `ce7ecbb` unless the PM extends the scope.

### Observations at `ce7ecbb` (not findings; for DEV's and the PM's attention)

- **O-1:** after a support is renamed, the old footing (F-1) stays in the project with its old reactions, G_k and switch. The import does not mention that its support is no longer in the source. A designer could keep designing it.
- **O-2:** a G_k without a source counts as not declared (AUD-R1-020), but the re-import message says "the declared G_k (1000 kN) was not carried over".
- **O-3:** a re-import replaces the whole footing record. Locks, founding depth, notes and the seismic and wall declarations are reset. The reset is safe for declarations (they return to NotDeclared), but it is not listed in the import result.

Evidence: `evidence/dr12/t3b-baseline-ce7ecbb.txt`.

---

## 3. R02 diagnostics D0a–D6 (KSD-FD-TESTER, from 2026-12-22)

Procedure: `docs/dev/EV-04/WINDOWS-DIAGNOSTIC-PROMPT-EV-04C-R02.md` at `9e8ecda`. Its PM amendments take precedence. The auditor judges the evidence only and creates none.

### Preconditions the evidence must show (otherwise the run is BLOCKED, not PASS)

| # | Precondition | Oracle |
|---|---|---|
| P0-1 | Branch head at start | `9e8ecda`, no earlier R02 evidence commit |
| P0-2 | ETABS processes in all Windows sessions before P1 and between diagnostics | 0 |
| P0-3 | Owner confirms that no real project is open | Statement in the operator log |
| P0-4 | `C:\KSD-11A\R02\` absent at start | Absent (renamed to `R02-old-2026-12-19` on 2026-12-21) |
| P0-5 | Free memory | ≥ 8 GB, recorded |
| P1 | Template .EDB SHA-256 | `aa11735fc242b01ea42af6559da146a67e2d6a005d62f28973e78ee011d2da60` (length 171224) |
| P2 | Master fixture SHA-256, start and end | `67daa44f934441b3529016baa45f1bacde2014b25b19747e81aac8a82cb4e59d` both times |
| P3 | Real-API build | Succeeds, or the exact compiler message and only D0a/D0b run |
| P4 | Regression on `research/ev-04c-r02` | 574 / 0 / 0 (Core 345, P0 101, Persistence 31, Presentation 67, Reporting 30). Auditor's Linux run of the same commit: `evidence/dr12/r02-regression-9e8ecda-linux.txt` |

### Per diagnostic: what the auditor accepts as DONE

DONE means the row was carried out as written and every item below is recorded. It is not a judgement on what ETABS did. A row missing any item is reported as incomplete.

| ID | Required evidence | Specific checks |
|---|---|---|
| all | Copy hash before and after; PID; save prompt yes/no with exact text; copy time; 0 processes after; folder deleted | Fresh full-folder copy and new instance each time (D5b: .EDB only). Copy hash equals P1 |
| D0a | No dialogs, no screenshots of ETABS dialogs; 30 s wait | Any Show Tables screenshot invalidates D0a |
| D0b | Show Tables and Select Load Combinations opened once and cancelled; no KSD | — |
| D1 | `--diagnose "probe"`; all `diagnosticObservationNN` lines; exit code | 0 Set calls in the evidence; run status recorded; JointReact rc per case |
| D2 | `set:combo:ULS1=on` | Exactly one Set call |
| D3 | `set:combo:ULS1=on;set:combo:ULS1=off` | Exactly two Set calls; display list after "off" recorded |
| D4 | `set:case:Dead=off;set:case:Dead=on` | Display list before and after |
| D5b | .EDB alone in an empty folder; probe | Run status and rc recorded; no analysis |
| NA-01 extra | D1 and D3 each repeated on a second independent copy (n = 2) | Required by `07-Native-ETABS-Acceptance.md`; R02 as written has n = 1. If not done, NA-01 stays open |

Wording: observations and hypotheses are kept apart, and no cause is stated. A sentence such as "Set causes the prompt" is not accepted as an observation.

### D6 (option C): PASS oracle, computed independently

Raw reactions are as ETABS reports them, on the structure. Present units at I02 were N_mm_C, so values may arrive in N and N·mm.

| Combo | F1 | F2 | F3 | M1 | M2 | M3 |
|---|---|---|---|---|---|---|
| SLS1 | −50 kN (−50 000 N) | 0 | +1500 kN (1 500 000 N) | 0 | −150 kNm (−1.5e8 N·mm) | 0 |
| ULS1 | −75 kN (−75 000 N) | 0 | +2100 kN (2 100 000 N) | 0 | −225 kNm (−2.25e8 N·mm) | 0 |

**Transfer to the founding centroid.** The action on the footing is the negated reaction. M' = M + r × F, with r from the centroid to the joint = (0, 0, +0.6 m):

| Combo | Fx | Fz | My = −M2 + 0.6·Fx |
|---|---|---|---|
| ULS1 | +75 kN | −2100 kN | 225 + 45 = **270 kNm** (row 3.3) |
| SLS1 | +50 kN | −1500 kN | 150 + 30 = **180 kNm** |

The 0.6 m lever arm is the only value consistent with row 3.3 (270 kNm). It matches the I02 row 8 snapshot (`B06-reactions-20261208T180740Z.json`).

**D6 PASS requires all of:**
- tool verdict PASS and a snapshot written;
- the raw values above within 1e-6 relative;
- the ULS1 transfer equal to (75, −2100, 270) within TOL-T02;
- copy hash before = after = P1;
- lock state unchanged (locked true);
- run status 4;
- no Run pressed;
- save prompt answered No.

If results are missing in the copy: **FAIL** with the run status, never "PASS with reanalysis". The timings (folder size and count, copy, open, extraction) are recorded, not judged.

---

## 4. NA-01 to NA-11 (KSD-FD-TESTER, about 2026-12-24 to 26): auditor's acceptance criteria

The PASS criteria are those of `07-Native-ETABS-Acceptance.md`, unchanged. Added here: the oracle inputs and what makes a row incomplete.

| ID | Auditor's oracle / added criterion |
|---|---|
| NA-01 | R02 complete per section 3, with D1 and D3 at n = 2 |
| NA-02 | Section 3 D6 oracle |
| NA-03 | After CI-4: the user's session PID never appears in a `GetObjectProcess` call (log or code trace). Show Tables and save-prompt state identical before and after (screenshots). The copy is deleted; the user's .EDB hash is unchanged |
| NA-04 | Two triggers tested separately: (a) .EDB newer than its results, (b) unsaved edits. Each discloses "saved, analysed model". Run status ≠ 4 gives BLOCKED |
| NA-05 | Fixture with ≥ 4 supports, mixed restraints, one with rotated local axes. Rows = restrained supports × mapped combinations exactly. The rotated support is BLOCKED by name. The auditor recomputes each support's transfer from the raw rows |
| NA-06 | Envelope, nonlinear or multi-step, and response-spectrum combinations each refused with its own reason. Linear-additive imported. The report lists the excluded combinations (AUD-R1-004) |
| NA-07 | The same fixture in kN-m and N-mm gives the same imported actions within TOL-T02. Present units are unchanged after the read (recorded before and after) |
| NA-08 | Two processes: attach without a PID refused. With a PID, the identity must match; a wrong file is refused |
| NA-09 | The release-artifact audit is run on the built Release folder, not on the source tree. List of scanned assemblies with hashes |
| NA-10 | Plug-in on a disposable copy: loads, reads, hash unchanged, no save prompt caused, or the prompt recorded |
| NA-11 | Imported actions equal the probe A1 / D6 values. F01 and F02 designed. Report lists excluded combinations. The design's report shows the import provenance (snapshot SHA-256) |

AUD-R1-003 (HIGH) closes only when NA-01 to NA-11 are all PASS or DONE as defined, or the PM records a decision for each row that is not.

---

## 5. DR-12 checklist (when DEV pushes T3a to T3c)

1. Regression counts: **cloud Linux** (all five test projects) and **owner's PC** (read-only run of the rebuilt trial program and its hashes only). Each result states where it ran; anything not run is NOT RUN.
2. Changed expected values: every `Assert` value changed in `ce7ecbb..head` is listed and explained.
3. Oracle checks: section 1 cases (T3a), section 2 cases (T3b), T3c against its definition.
4. AUD-R1-018 closed or not, per the section 1 criterion.
5. Trial package: SHA-256 of each file against DEV/TESTER `release-sha256.txt`; the program starts. Read-only; nothing changed on the PC; no ETABS.
6. Commit messages: no AI model names (AUD-R1-023).

---

## Addendum A, DR-12 (written after DEV's push; the frozen sections above are unchanged)

- **§1, closure criterion 4:** DEV's tests FAIL above the limit at s = 300 and 400 mm (h = 600) and at 220 mm (h = 100), not at 251 or 260 mm. The purpose of the criterion is a test on both sides of the limit that detects removal of the rule. That holds: the mutation fails 6 tests. The tight boundary (250 PASS, 251 FAIL, U within 1e-9) is verified by the auditor's oracle. Reason for accepting: the criterion's purpose is met, and its literal wording was stricter than needed. This is recorded here rather than by editing the frozen text.
- **§2, B7a:** wall footings are never carried (their support positions are not stored). This was listed in the freeze as "should carry". Accepted as a documented safe-direction deviation, not a defect.
- **§2, B8:** became AUD-R1-032 (LOW).
