# RC04 Methods A and B with moments (engine 045b7dd)

TEST-ONLY parameters, P33 = 0.15 and P34 = 0.9 accepted for the test. No horizontal force (covered for X+ by WP4).

600 footings in full contact (72 random draws in partial contact left out), 2384 sections. Method B (default, with fallback): 2379/2384 agree. Method A: 2384/2384 agree. Worst relative difference 3.3E-14.

Method B lowers U in 167 sections and the governing RC04 result in 41 footings. It changes a computed FAIL to PASS in 6 of 600.

RC12 at x = h/2: with the actual bars the oracle agrees in 1934 of 2384; with the bars counted a second time from the equivalent spacing it agrees in 2384, and RC04 Method B in 2384. The engine RC12 U is higher than the actual-bar value in 445 sections (largest ratio 1.100). RC12 verdict differs in 22, of which on the unsafe side 0.

Path taken by the oracle: A (RC12 not PASS) 1469; B, bars counted 305; B, bars not counted 610.

Disagreements (first 12):

- M39 X-: oracle A 0.857246, B 0.821324 (B, bars counted); engine A 0.857246, B 0.857246
- M297 X+: oracle A 1.590461, B 1.419960 (B, bars counted); engine A 1.590461, B 1.590461
- M605 X+: oracle A 1.741125, B 1.543474 (B, bars counted); engine A 1.741125, B 1.741125
- M664 Y+: oracle A 0.907585, B 0.863053 (B, bars counted); engine A 0.907585, B 0.907585
- M664 Y-: oracle A 0.907585, B 0.863053 (B, bars counted); engine A 0.907585, B 0.907585

## Footings whose RC04 verdict changes (first 8)

| Case | L Ã B Ã h | Column | Bars | N | M_x / M_y | U, Method A | U, Method B |
|---|---|---|---|---|---|---|---|
| M83 | 3.94 Ã 4.5 Ã 0.7 | 0.6 Ã 0.6 | Ã16@100, C20 | 2129 | 770 / 634 | 1.1291 | 0.9907 |
| M165 | 3.15 Ã 3.26 Ã 0.45 | 0.6 Ã 0.6 | Ã16@100, C20 | 1183 | 0 / 286 | 1.0063 | 0.7912 |
| M239 | 3.8 Ã 4.17 Ã 0.6 | 0.3 Ã 0.6 | Ã20@100, C20 | 2269 | -46 / -594 | 1.3130 | 0.9597 |
| M294 | 3.23 Ã 2.75 Ã 0.6 | 0.5 Ã 0.5 | Ã20@150, C20 | 1688 | 67 / -211 | 1.0903 | 0.9127 |
| M477 | 3.56 Ã 4.07 Ã 0.7 | 0.3 Ã 0.4 | Ã20@100, C30 | 3038 | 0 / -138 | 1.1131 | 0.9004 |
| M491 | 3.54 Ã 3.53 Ã 0.6 | 0.4 Ã 0.6 | Ã16@100, C30 | 1756 | -632 / -646 | 1.0036 | 0.9179 |
