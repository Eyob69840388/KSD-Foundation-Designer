# R1 overnight 2: morning report (R1-N6)

- **Finished:** 2026-12-18, before the 07:00 EAT hard stop. All items N1 to N6 are done and none is BLOCKED.
- **Checkpoint:** `OVERNIGHT-CHECKPOINT-2.md`.
- **Interruption:** the first two baseline attempts ended with out-of-memory errors on the PC and gave no test result. The baseline was then confirmed by building and testing one project at a time.
- **Commit identity:** commits of this run use the neutral author `KSD-FD-DEV`, with no AI names and no model trailer (AUD-R1-023). Older commits were not rewritten.
- **Left uncommitted on the PC:** `evidence/r1-corrections/probe-check.md`, from an earlier probe check.

The text below is the full comment for issue #8.

---

## R1 overnight 2 (R1-N1 to R1-N6): AUD-R1-024, AUD-R1-022, G_k design note, gate 4 candidate v2

**KSD-FD-DEV, 2026-12-18.** Branch `dev/r1-audit-corrections`.

- **Start:** `e54f422`, 641 passed, 0 failed, 0 skipped (confirmed before starting).
- **Commit tested:** `90a7658`. **Evidence commit:** `399fcb6`.
- **Tests:** **727 passed, 0 failed, 0 skipped** (Core 492, P0 107, Presentation 67, Persistence 31, Reporting 30). 86 new. No existing test, expected value or tolerance was changed.
- **Frozen range for the delta re-audit:** `e54f422..399fcb6`. Production behaviour changed only in `5c152ad` (N1) and `8cda4f5` (N2). `90a7658` (N4) adds one uncalled class under `src`. The later N6 commits change documents only.

### Results

| Item | Commit | Result |
|---|---|---|
| Baseline 641 at `e54f422` | — | PASS |
| N1 AUD-R1-024: undeclared G_k with a joint moment is BLOCKED; no moment: c·f_ctd only | `5c152ad` | PASS |
| N1 auditor's DR-05 part B: 36 actions with a moment now BLOCKED, 9 without keep their values, declared splits unchanged | `5c152ad` | PASS |
| N2 AUD-R1-022: RC10 uses min(A_comp, A_eff) from the RC09 joint solution (PROVISIONAL); resultant outside: BLOCKED | `8cda4f5` | PASS |
| N2 auditor's DR-04 part B: all six cases reproduced | `8cda4f5` | PASS |
| N3 design note, G_k from ETABS load cases (no code) | `1b7ef75` | PASS (document only) |
| N4 gate 4 candidate v2, INACTIVE | `90a7658` | PASS |
| N5 full rebuild and regression | `399fcb6` | PASS |
| N5 `r1-delta-probe`: 45 agree / 7 disagree / 13 observed (was 46 / 6 / 13) | `399fcb6` | 1 new expected disagreement, A3-RC10 |
| N5 `r1-gate4-impact` | `399fcb6` | PASS, identical to W11 |
| Production RC06 with moment, H or an edge within 2d | — | BLOCKED, unchanged (gate 4) |
| Auditor's own probes on the new commits | — | NOT RUN |
| Real ETABS API build and native ETABS tests | — | NOT RUN |

### Effects to know about

- **RC09:** every imported combination with a joint moment is now BLOCKED, because the import supplies no G_k.
- **RC10:** row 8.8 changes from U 0.772 (NOT VERIFIED) to **U 1.663 (FAIL)**. The basis is provisional and takes no load-spread enhancement, so this does not prove the footing inadequate. Sizing cannot fix such a FAIL by changing the footing plan or bottom bars.

### Gate 4 candidate v2 (computed check results, not approved verdicts)

| Set | Soil-pressure moment | PASS | FAIL | Inside governs | Edge-cut | Corner |
|---|---|---:|---:|---:|---:|---:|
| 40-case sweep | either | 36 | 4 | 40 | 0 | 0 |
| 160 moment cases | deducted | 136 | 24 | 160 | 0 | 0 |
| 160 moment cases | not deducted | 112 | 48 | 136 | 0 | 24 |
| 600 narrow footings | either | 346 | 254 | 119 | 481 | 0 |
| Rows 3.3 and 8.8 | either | 2 | 0 | 2 | 0 | 0 |

- Rows 3.3 and 8.8: U 0.9702 deducted, 0.9749 not deducted.
- Without the deduction, U has no upper limit in 24 of the 160 cases, because the perimeter shrinks to the corners.
- An inside-only search would miss 87 of the 600 narrow footings.
- **For the auditor:** two published counts differ by one (470 against 471, 85 against 86). The cause is arc resolution in three cases (N41, N530, N548) and rounding at the edge distance in one (N417). Details are in W13.

### Questions

**PO**
1. RC10: confirm min(A_comp, A_eff) and the two-axis form (c_x − 2e_x)(c_y − 2e_y). Decide on the §6.7 enhancement, up to 3·f_cd.
2. RC09 without a moment and without G_k: may c·f_ctd alone give a PASS? It assumes N_min > 0.
3. Gate 4: accept the soil-pressure deduction?
4. Which ETABS case types count as permanent (prestress, settlement, earth pressure)?

**PM**
5. RC10: confirm that N_min is also evaluated when G_k is declared, and that an undeclared G_k gives an open item, not BLOCKED.
6. G_k: allow `RespCombo.GetCaseList` (a new CSI member) to check γ_G? May manual G_k entry go ahead before CI-4?
7. Gate 4: keep both perimeter shapes near an edge with the higher U? Add the soil moment when it opposes M_Ed? Which β rule applies to cut perimeters?
8. Edge-reinforcement flag: open item or BLOCK? RC07 also needs a decision on β before activation.

### Not done

- No gate 4 activation, and nothing on CI-5, CI-6, CI-7, CI-10, f_ctm or G7.
- No ETABS, `.EDB`, merge, production activation or Batch 11B. No change to `audit/**` or `research/ev-04c-r02`. History was not rewritten.
- The CES 149 text was not opened. Clause content follows the auditor's reading of EN 1992-1-1.
- The W11 report (`ae04c7d..e54f422`) was never posted here because the sign-in was not completed. DR-05 has already reviewed that range.

### Evidence

`docs/eng/R1-corrections/` (W11-RC09, W12-RC10, W12-Gk, W13) and `evidence/r1-corrections/n4/`, `n5/`.

| File | SHA-256 |
|---|---|
| `n5/r1-delta-probe.md` | `8a9045c43dafa121e1168187d10bd78997f43116a0f7fc3176e7b2d1d69a17e2` |
| `n5/r1-gate4-impact.md` | `c1fd6c91d6243fedc681d6a88c133389a57a258d556146316e9b85566ff9bbeb` |
| `n5/r1-gate4-v2.md` (same as `n4/gate4-v2.md`) | `4b4a105b863abedc05d76a61e2d9457817dbcd35aae45971caf33c9f74bd2cc7` |

Stopped for PM review.
