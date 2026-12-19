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
| One-edge shape (new, AUD-R1-026) | shorter than the closed line at the same a | larger of the linear sum and §6.4.3(4) |
| Corner shape (new, AUD-R1-026) | shorter than the closed line at the same a | larger of the linear sum and §6.4.3(5) |

- **M_Ed per axis:** the larger of M_int and M_int + H·t/2, from the same combination.
- **Soil-pressure moment:** deducted. If it acts with M_Ed it is added.
- **No upper limit:** where a moment remains when the perimeter shrinks to the corners, RC06 reports FAIL. The trace says so.
- **Column face nearer than d to an edge:** open item (edge reinforcement, §9.3.1.4). The result is then never a final PASS.
- **RC07:** v_Ed,0 = β·N/(u0·d). β is the linear sum on the column-face perimeter u0. The four faces lie inside the footing, so u0 is not a cut perimeter.

**Still BLOCKED:** partial base contact, off-centre columns, wall ends nearer than 2d, column tension.

## Readings used, for PM confirmation

1. **Where §6.4.3(4)–(5) applies.** The clause covers edge and corner columns, and the decision does not say how near the edge must be. It is applied when every edge faced is nearer than 2d and the eccentricity is towards the interior. Further away, the linear sum is used.
2. **u1\* for a column away from the edge.** Fig. 6.20 draws the column at the edge. Here the lines towards the edge count for min(1.5d, 0.5c1) only, as drawn. This is severe for a centred column.
3. **Cut lines and straight lines.** They meet two opposite edges. §6.4.3(4)–(5) has no u1\* for this, so the linear sum is used.
4. **One-edge and corner shapes.** W is taken about the centroid of the perimeter. The vertical relief includes the linear part of the pressure. The offset between the column and the centroid is not added as a moment; §6.4.3(4)–(5) is the rule that covers it. Without a moment β = 1, as in the auditor's study.
5. **k for the moment parallel to the edge (R1-T2a, AUD-R1-029).** In §6.4.3(4) the engine uses the larger k of the ordinary ratio and c1/(2c2), with c1 perpendicular to the edge.

## Effect

| Set | PASS / FAIL before §6.4.3(4)–(5) | PASS / FAIL now | FAIL only because of §6.4.3(4)–(5) |
|---|---:|---:|---:|
| 40-case sweep (concentric) | 36 / 4 | 36 / 4 | 0 |
| 160 moment cases | 136 / 24 | 119 / 41 | **17** |
| 600 narrow footings (concentric) | 346 / 254 | 346 / 254 | 0 |
| Rows 3.3 and 8.8 | 2 / 0 | 2 / 0 | 0 |

- **Rows 3.3 and 8.8:** U = 0.9702, unchanged from candidate v2.
- **AUD-R1-026:** the new shapes govern in 5 of the 600 narrow footings, by up to 7.9 %, as the auditor found. No verdict changes.
- **§6.4.3(4)–(5) governs 83 of the 160 moment cases** and raises U by up to 2.23 times. It also creates a step: U jumps when a small moment appears, or when an edge comes nearer than 2d. The trace entry `U_table61` shows U without this rule.

**Question for the PM:** is this rule intended for centred columns in small footings, or only for columns that stand at an edge?

## Sizing

- The search skips bar options with a smaller d after an RC07 failure. β on u0 does not depend on d or the bars at given L, B and h, so RC07 still falls as d grows and the rule stays valid.
- A new test compares the search with brute force for 12 moment-column cases (8 feasible): same optimum in all.
