# DR-07 probe (engine 90a7658)

**Totals.** Candidate v2 agrees with the auditor's search in 4404 of 4404 evaluations.

600 narrow footings: one-edge or corner perimeter gives a higher U than the candidate in 5 of 600; largest ratio 1.079; candidate PASS but Figure 6.15 FAIL in 0. 40-case sweep: one-edge or corner perimeter gives a higher U than the candidate in 0 of 40; largest ratio 1.000; candidate PASS but Figure 6.15 FAIL in 0. 

D2/D3 order, 300 actions (18 without upper limit under the candidate): lower than equilibrium at mid-depth in 0 (largest ratio 1.000); lower than the envelope in 11, of which the envelope has no upper limit in 7 (largest finite ratio 1.005).

## A. Candidate v2 against the auditor's search

Agreement: overall U within 1e-4 (relative), or both without upper limit, or both out of scope (partial contact). PASS / FAIL and governing type are the auditor's counts.

| Set | D3 | Shapes | Agree | Out of scope | PASS / FAIL | Inside / edge / corner | No upper limit | Type differs | Worst rel. diff |
|---|---|---|---|---|---|---|---|---|---|
| 40 sweep | deducted | both | 40/40 | 0 | 36 / 4 | 40 / 0 / 0 | 0 | 0 | 1.9E-8 |
| 40 sweep | deducted | offset line | 40/40 | 0 | 36 / 4 | 40 / 0 / 0 | 0 | 0 | 1.9E-8 |
| 40 sweep | kept | both | 40/40 | 0 | 36 / 4 | 40 / 0 / 0 | 0 | 0 | 1.9E-8 |
| 40 sweep | kept | offset line | 40/40 | 0 | 36 / 4 | 40 / 0 / 0 | 0 | 0 | 1.9E-8 |
| 160 moment | deducted | both | 160/160 | 0 | 136 / 24 | 160 / 0 / 0 | 0 | 0 | 1.5E-8 |
| 160 moment | deducted | offset line | 160/160 | 0 | 136 / 24 | 160 / 0 / 0 | 0 | 0 | 1.5E-8 |
| 160 moment | kept | both | 160/160 | 0 | 112 / 48 | 136 / 0 / 24 | 24 | 0 | 1.5E-8 |
| 160 moment | kept | offset line | 160/160 | 0 | 112 / 48 | 136 / 0 / 24 | 24 | 0 | 1.5E-8 |
| 600 narrow | deducted | both | 600/600 | 0 | 346 / 254 | 119 / 481 / 0 | 0 | 0 | 1.7E-8 |
| 600 narrow | deducted | offset line | 600/600 | 0 | 348 / 252 | 130 / 470 / 0 | 0 | 0 | 7.3E-8 |
| 600 narrow | kept | both | 600/600 | 0 | 346 / 254 | 119 / 481 / 0 | 0 | 0 | 1.7E-8 |
| 600 narrow | kept | offset line | 600/600 | 0 | 348 / 252 | 130 / 470 / 0 | 0 | 0 | 7.3E-8 |
| Rows 3.3, 8.8 | deducted | both | 1/1 | 0 | 1 / 0 | 1 / 0 / 0 | 0 | 0 | 9.2E-9 |
| Rows 3.3, 8.8 | deducted | offset line | 1/1 | 0 | 1 / 0 | 1 / 0 / 0 | 0 | 0 | 9.2E-9 |
| Rows 3.3, 8.8 | kept | both | 1/1 | 0 | 1 / 0 | 1 / 0 / 0 | 0 | 0 | 9.7E-9 |
| Rows 3.3, 8.8 | kept | offset line | 1/1 | 0 | 1 / 0 | 1 / 0 / 0 | 0 | 0 | 9.7E-9 |
| 300 random H and M | deducted | both | 300/300 | 0 | 235 / 65 | 282 / 0 / 18 | 18 | 0 | 1.8E-8 |
| 300 random H and M | deducted | offset line | 300/300 | 0 | 235 / 65 | 282 / 0 / 18 | 18 | 0 | 1.8E-8 |
| 300 random H and M | kept | both | 300/300 | 0 | 207 / 93 | 251 / 0 / 49 | 46 | 0 | 3.7E-8 |
| 300 random H and M | kept | offset line | 300/300 | 0 | 207 / 93 | 251 / 0 / 49 | 46 | 0 | 3.7E-8 |

## B. Figure 6.15 with one edge or one corner (concentric)

The candidate has the offset line cut at the edge and straight lines across the full width. It does not have the U-shaped (one edge) or L-shaped (corner) perimeter of Figure 6.15.

- 600 narrow footings: one-edge or corner perimeter gives a higher U than the candidate in 5 of 600; largest ratio 1.079; candidate PASS but Figure 6.15 FAIL in 0.
- 40-case sweep: one-edge or corner perimeter gives a higher U than the candidate in 0 of 40; largest ratio 1.000; candidate PASS but Figure 6.15 FAIL in 0.

## C. Order of D2 and D3 (300 random actions with H)

The candidate picks the larger of M_int and M_int + H·t/2 first and then deducts. Compared with: (1) equilibrium at mid-depth, |M_mid − M_base·r|; (2) deducting from both moments and keeping the larger result.

r = I(inside)/I(footing). Base friction is ignored.

D2/D3 order, 300 actions (18 without upper limit under the candidate): lower than equilibrium at mid-depth in 0 (largest ratio 1.000); lower than the envelope in 11, of which the envelope has no upper limit in 7 (largest finite ratio 1.005).
