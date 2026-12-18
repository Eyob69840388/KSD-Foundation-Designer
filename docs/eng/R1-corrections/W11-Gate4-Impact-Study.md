# W11: Gate 4 impact study

- **Status:** analysis only. Nothing is activated, and RC06 is unchanged.
- **Tool:** `tools/r1-gate4-impact` (not in the product solution).
- **Full results, case by case:** `evidence/r1-corrections/w11/gate4-impact.md`.
- **Values:** TEST-ONLY parameters. PASS and FAIL below are computed check results, not approved verdicts.

## Result

| Set | (a) Today | (b) Perimeters inside the footing | (c1) Candidate, today's edge rule | (c2) Candidate and perimeters inside the footing |
|---|---|---|---|---|
| 40-case sweep | 18 (14 PASS, 4 FAIL) | 40 (36 PASS, 4 FAIL) | 18 (14 PASS, 4 FAIL) | 40 (36 PASS, 4 FAIL) |
| Row 3.3 and row 8.8 | 0 | 0 | 2 PASS | 2 PASS |
| **All 42** | **18** | **40** | **20** | **42** |

- **The edge rule** blocks 22 of the 40 sweep cases.
- **The moment gate** blocks row 3.3 and row 8.8. With the candidate, both give U 0.9609.
- **Neither change alone covers all cases.**

The auditor's sweep is concentric, so the candidate changes nothing there. As a supplement, the 40 cases were run with the auditor's four moment sets (M = N·min(L, B)/30 at the slab top, no shear):

| Set | (a) Today | (b) | (c1) | (c2) |
|---|---|---|---|---|
| 160 cases with moment | 0 | 0 | 72 (48 PASS, 24 FAIL) | 160 (136 PASS, 24 FAIL) |

## What was compared

- **(b)** searches 0 < a ≤ min(2d, clearance from the column face to the nearest edge). Resistance, soil relief and search method are those of RC06.
- **(c1)** uses `EccentricPunchingCandidate` as it is, where the interface has a moment or shear.
- **(c2)** uses the candidate's formula over the range in (b).
- **Row 3.3** is a reaction-transfer benchmark with no footing of its own. It was placed on the row 8.8 footing with the action at the slab top. That is the same physical action as row 8.8, so the two rows are not independent. The F02 wall benchmark in row 3.3 was not included.

## Reading the 22 newly evaluated cases

- **The governing perimeter is never at the edge limit.** It lies inside the footing in all 22 cases, and in all 88 supplement cases that (c2) adds.
- **Punching is not close to the limit.** The highest U is 0.6029 in the sweep and 0.7190 in the supplement.
- **One-way shear is higher in 19 of the 22.** The exceptions are S03, S06 and S28; for S06 and S28 the RC04 demand is zero.

## Limits

- Perimeters cut by an edge (three-sided or corner) are not checked in (b) or (c2). Whether RC04 covers them is part of the decision.
- Most of the newly evaluated footings are compact. The rows with a/h > 2 still depend on gate 5 (AUD-R1-017).
- The candidate keeps its EP-1 to EP-6 assumptions. This study does not decide them.
- The sweep is a sample, so the counts are not frequencies for real projects.

## Cross-checks

| Comparison | Cases | Largest relative difference |
|---|---|---|
| Production RC06, where it gives a verdict | 18 | 0 |
| Candidate, where in scope | 79 | 0 |
| Auditor's oracle, brute force (concentric and uniaxial) | 203 searches | 4.5E-10 |

Biaxial results were not compared with the oracle here, because it handles one moment axis at a time.

## AUD-R1-021: two ways to treat H consistently

Today the W01 gate blocks on any interface H because of H·t/2 about the slab mid-depth. The candidate counts only the moment at the slab top. These are options only; no choice is made here.

| | Option 1: moment at the slab top | Option 2: moment at the slab mid-depth |
|---|---|---|
| M_Ed | M_int | M_int and H·t/2 combined |
| Change to the gate | Stops blocking on H alone | None in principle: H goes to the eccentric method |
| Change to the candidate | None | Adds H·t/2 (the EP-6 alternative) |
| H with M_int = 0 | Treated as concentric | Treated as eccentric |
| Effect on U | H·t/2 is left out | Higher when the moments add |
| Still to settle | Justification for leaving H·t/2 out | Sign rule: 2a signed sum, or 2b sum of magnitudes |

U on the 3 × 3 × 0.6 m footing (column 0.4 m, t/2 = 0.3 m):

| N, H, M_int | Option 1 | Option 2a, signed | Option 2b, magnitudes |
|---|---|---|---|
| 2100, 75, 225 (rows 3.3 and 8.8) | 0.9609 | 0.9749 | 0.9749 |
| 2100, 75, −45 | 0.8501 | 0.8364 | 0.8639 |
| 2500, 150, −90 | 1.0346 | 1.0071 | 1.0622 |
| 2550, 150, −90 | 1.0542 | 1.0267 | 1.0818 |
| 2100, 75, 0 | 0.8227 | 0.8364 | 0.8364 |

With a signed sum, H can reduce U when it opposes the moment. With magnitudes it never does. No verdict in this table changes between the options.

## Decisions this informs

1. Gate 4: whether RC06 may search only perimeters inside the footing, and what covers perimeters cut by an edge.
2. Gate 4: EP-1 to EP-6 for the candidate.
3. AUD-R1-021: option 1, 2a or 2b.
