# W14: gate 4 activation (R1-T2, PO decision P1)

- **Status:** ACTIVE in production RC06 and RC07 from R1-T2. Parameter values stay TEST-ONLY. The CES 149 wording is NOT CONFIRMED.
- **Decision:** `PO-Decisions-2026-12-19.md`, P1. **Method of candidate v2:** `W13-Gate4-Candidate-v2.md`.
- **Code:** `EccentricPunchingCandidateV2.cs`, called by `ConcentricPunching` in `RcChecks.cs`.
- **Evidence:** `evidence/r1-trial-1/t2/punching-activation.md`.

## What RC06 evaluates

The search covers all 0 < a ≤ 2d and keeps the highest U over these shapes:

| Shape | Used when | β with a moment |
|---|---|---|
| Closed offset line | inside the footing | Table 6.1, linear sum |
| Offset line cut at two or four edges | a reaches an edge | Table 6.1, linear sum |
| Two straight lines across the footing | a reaches the two near edges | Table 6.1, linear sum |
| One-edge shape (new, AUD-R1-026) | shorter than the closed line at the same a | Table 6.1, linear sum; with an asymmetric cut the larger of it and §6.4.3(4) (R1-T2b) |
| Corner shape (new, AUD-R1-026) | shorter than the closed line at the same a | Table 6.1, linear sum; with an asymmetric cut the larger of it and §6.4.3(5) (R1-T2b) |

- **M_Ed per axis:** the larger of M_int and M_int + H·t/2, from the same combination.
- **Soil-pressure moment:** deducted. If it acts with M_Ed it is added.
- **No upper limit:** where a moment remains when the perimeter shrinks to the corners, RC06 reports FAIL. The trace says so.
- **Column face nearer than d to an edge:** open item (edge reinforcement, §9.3.1.4). The result is then never a final PASS.
- **RC07:** v_Ed,0 = β·N/(u0·d). β is the linear sum on the column-face perimeter u0. The four faces lie inside the footing, so u0 is not a cut perimeter.

**Still BLOCKED:** partial base contact, off-centre columns, wall ends nearer than 2d, column tension.

## Readings used, for PM confirmation

1. **Where §6.4.3(4)–(5) applies.** The clause covers edge and corner columns, and the decision does not say how near the edge must be. It is applied when the footing edges cut the 2d perimeter asymmetrically, every edge faced is nearer than 2d and the eccentricity is towards the interior. Otherwise the linear sum is used. **Decided by the PM on 2026-12-21, see "R1-T2b" below.**
2. **u1\* for a column away from the edge.** Fig. 6.20 draws the column at the edge. Here the lines towards the edge count for min(1.5d, 0.5c1) only, as drawn. This was severe for a centred column; since R1-T2b it is not applied there.
3. **Cut lines and straight lines.** They meet two opposite edges. §6.4.3(4)–(5) has no u1\* for this, so the linear sum is used.
4. **One-edge and corner shapes.** W is taken about the centroid of the perimeter. The vertical relief includes the linear part of the pressure. The offset between the column and the centroid is not added as a moment; §6.4.3(4)–(5) is the rule that covers it. Without a moment β = 1, as in the auditor's study.
5. **k for the moment parallel to the edge (R1-T2a, AUD-R1-029).** In §6.4.3(4) the engine uses the larger k of the ordinary ratio and c1/(2c2), with c1 perpendicular to the edge.

## R1-T2b: only asymmetric cuts (PM ruling, 2026-12-21 15:10)

**Ruling:** §6.4.3(4)–(5) is for edge and corner columns, not for centred columns in small footings. Source: `docs/pm/PM-LOG.md` on branch `pm/log`.

| 2d perimeter cut on | Rule in the engine |
|---|---|
| one side | larger of the linear sum and §6.4.3(4) |
| two adjacent sides | larger of the linear sum and §6.4.3(4)–(5) |
| two opposite sides or all four sides, centred column | Table 6.1 linear sum, W of the actual cut perimeter |
| three sides | larger of the two rules, for the single side and the corners next to it |

- **Test in the code (`AsymmetricCut`):** every edge faced is nearer than 2d, and at least one of them is nearer than the opposite edge (TOL-T01).
- **Reading:** if opposite sides are both cut but at different distances, the column is off-centre. The test then still treats it as an edge column, so that a real edge case never gets a lower U.
- **Today the rule never governs in production.** RC06 supports centred columns only, and their cuts are always symmetric. Off-centre columns stay BLOCKED. The rule, with AUD-R1-029, stays in the code and its tests for later use.
- **RC07:** unchanged. The perimeter u0 is not cut, so it has the linear sum already.
- **AUD-R1-029, case S32:** U ≥ 0.3473 holds where §6.4.3(4) is applied. S32 has a centred column, so production now reports the lower linear-sum value.
- **Observation for the auditor:** for a one-edge or corner shape around a centred column, the offset between the column and the centroid of the shape is not added as a moment. §6.4.3(4)–(5) covered this before. The ruling treats the free body as symmetric. In the 160 moment cases a closed perimeter governs every changed verdict.

| Set | PASS / FAIL at `406032f` | PASS / FAIL now | U lower / equal / higher |
|---|---:|---:|---:|
| 160 moment cases | 119 / 41 | 136 / 24 | 83 / 77 / 0 |
| 40-case sweep (concentric) | 36 / 4 | 36 / 4 | 0 / 40 / 0 |
| 600 narrow footings (concentric) | 346 / 254 | 346 / 254 | 0 / 600 / 0 |
| Rows 3.3 and 8.8 | 2 / 0 | 2 / 0 | 0 / 2 / 0 |

**All 17 edge-rule FAIL results change to PASS.** In 12 the perimeter is cut on all four sides, in 5 on two opposite sides. The other 24 FAIL results do not come from this rule and stay. List: `evidence/r1-trial-1/t2b/edge-rule-scope.md`.

## Effect at R1-T2 (before R1-T2b)

| Set | PASS / FAIL before §6.4.3(4)–(5) | PASS / FAIL now | FAIL only because of §6.4.3(4)–(5) |
|---|---:|---:|---:|
| 40-case sweep (concentric) | 36 / 4 | 36 / 4 | 0 |
| 160 moment cases | 136 / 24 | 119 / 41 | **17** |
| 600 narrow footings (concentric) | 346 / 254 | 346 / 254 | 0 |
| Rows 3.3 and 8.8 | 2 / 0 | 2 / 0 | 0 |

- **Rows 3.3 and 8.8:** U = 0.9702, unchanged from candidate v2.
- **AUD-R1-026:** the new shapes govern in 5 of the 600 narrow footings, by up to 7.9 %, as the auditor found. No verdict changes.
- **§6.4.3(4)–(5) governs 83 of the 160 moment cases** and raises U by up to 2.23 times. It also creates a step: U jumps when a small moment appears, or when an edge comes nearer than 2d. The trace entry `U_table61` shows U without this rule.

**Question for the PM (answered on 2026-12-21: only for columns at an edge, see R1-T2b):** is this rule intended for centred columns in small footings, or only for columns that stand at an edge?

## Sizing

- The search skips bar options with a smaller d after an RC07 failure. β on u0 does not depend on d or the bars at given L, B and h, so RC07 still falls as d grows and the rule stays valid.
- A new test compares the search with brute force for 12 moment-column cases (8 feasible): same optimum in all.
