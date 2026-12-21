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

Implemented in `8cca823`; evidence in `406032f`; 795 tests. Awaiting audit.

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
