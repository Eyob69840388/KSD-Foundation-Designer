# Standards opinions: numerical evidence (engine e54f422)

## A. F01-S550 (3 × 3 × 0.5 m, column 0.6 m, Ø16@100, C30/37, N 2100 kN)

| Direction | d mm | V_Ed kN | U Method A | RC12 σ at x = h/2, MPa | l_bd / available mm | σ_A, σ_face MPa | B1 need / have mm | B2 need / have mm | U Method B | Engine U |
|---|---|---|---|---|---|---|---|---|---|---|
| X+ | 432 | 535.4 | 0.989210 | 89.6 | 160 / 190 | 87.7, 214.1 | 592 / 708 | 336 / 708 | 0.860391 | 0.860391 |
| Y+ | 416 | 546.5 | 1.036640 | 93.0 | 160 / 190 | 95.0, 222.6 | 576 / 724 | 349 / 724 | 0.893801 | 0.893801 |

Anchorage for straight bars at every x from h/2 to the column face (Y direction), and sensitivity to e and z_i (worst l_bd(σ)/(x − 60)):

| e/b | z_i/d | Worst U over x | at x m | U at x = h/2 |
|---|---|---|---|---|
| 0.15 | 0.9 | 0.842 | 0.250 | 0.842 |
| 0.25 | 0.9 | 0.842 | 0.250 | 0.842 |
| 0.5 | 0.9 | 0.906 | 0.250 | 0.906 |
| 0.15 | 0.8 | 0.864 | 0.250 | 0.864 |
| 0.5 | 0.7 | 1.165 | 0.250 | 1.165 |

Compression zone for N_Ed at e = 0.15b: depth 0.3b = 180 mm; force 899 kN; mean stress 8.3 MPa against f_cd 17 MPa.

## B. Perimeters cut by the footing edge

Cross-check on the cases that are not blocked: numerical search against the WP1 oracle, largest relative difference 3.9E-6.

**40-case sweep, concentric.** 22 cases have perimeters within 2d that cross an edge. Cut perimeter governs (higher U than the inside ones) in 0. Largest U inside 0.6028, largest U cut 0.3118, largest ratio cut/inside 0.824.

**Same cases with the four moment sets.** 88 cases; cut governs in 24; largest ratio 53.460; largest U inside 0.7190, cut 7.3197.

The large ratios come from keeping the full moment while the retained perimeter shrinks to the corners. With the moment reduced by the linear soil pressure inside the perimeter (equilibrium; EN 1992-1-1 6.4.4(2) does not give this reduction): cut governs in 0 of 88; largest ratio 0.808; largest U inside 0.7117, cut 0.3558. Full moment, cut U > 1 in 24 cases.

Column face nearer than d to an edge (6.4.2(5)): S06, S28, S30.

| Case | L × B × h | Column | Clearance / 2d | U inside, a | U cut, a | One-way U at d |
|---|---|---|---|---|---|---|
| S01 | 2.2 × 2.43 × 0.6 | 0.6 × 0.4 | 0.78 | 0.2721, 0.389 | 0.1627, 0.812 | 0.4300 |
| S02 | 2.2 × 2.42 × 0.8 | 0.3 × 0.4 | 0.66 | 0.1256, 0.392 | 0.0460, 0.955 | 0.1325 |
| S03 | 2.2 × 2.21 × 0.8 | 0.3 × 0.6 | 0.55 | 0.1414, 0.374 | 0.0702, 0.815 | 0.1375 |
| S04 | 2.6 × 2.78 × 0.7 | 0.5 × 0.5 | 0.85 | 0.3174, 0.456 | 0.1262, 1.057 | 0.4138 |
| S06 | 1.8 × 1.69 × 0.9 | 0.3 × 0.4 | 0.39 | 0.0894, 0.295 | 0.0433, 0.652 | 0.0000 |
| S08 | 2.6 × 2 × 0.8 | 0.5 × 0.4 | 0.55 | 0.0968, 0.386 | 0.0625, 0.820 | 0.1263 |
| S09 | 2.2 × 2.34 × 0.5 | 0.5 × 0.4 | 1.00 | 0.6028, 0.384 | 0.2757, 0.852 | 0.8279 |
| S10 | 1.8 × 1.7 × 0.5 | 0.4 × 0.3 | 0.83 | 0.2537, 0.296 | 0.0999, 0.735 | 0.3030 |
| S11 | 2.6 × 3.12 × 0.8 | 0.4 × 0.5 | 0.76 | 0.1651, 0.484 | 0.0835, 1.113 | 0.2278 |
| S16 | 3.4 × 3.25 × 0.9 | 0.6 × 0.3 | 0.85 | 0.4149, 0.562 | 0.1487, 1.519 | 0.4826 |
| S18 | 3 × 2.38 × 0.8 | 0.3 × 0.4 | 0.69 | 0.2658, 0.450 | 0.1684, 1.021 | 0.3836 |
| S19 | 3 × 2.99 × 0.9 | 0.6 × 0.3 | 0.73 | 0.1375, 0.509 | 0.0573, 1.211 | 0.1690 |
| S20 | 1.8 × 1.65 × 0.45 | 0.5 × 0.3 | 0.88 | 0.2543, 0.288 | 0.1026, 0.697 | 0.3386 |
| S22 | 3.4 × 3.58 × 0.8 | 0.6 × 0.4 | 0.97 | 0.3867, 0.591 | 0.1677, 1.413 | 0.4941 |
| S26 | 4 × 3.87 × 0.9 | 0.6 × 0.6 | 0.99 | 0.2826, 0.668 | 0.0944, 1.642 | 0.3279 |
| S28 | 1.8 × 1.55 × 0.8 | 0.5 × 0.3 | 0.43 | 0.0826, 0.278 | 0.0337, 0.669 | 0.0000 |
| S30 | 1.8 × 1.38 × 0.6 | 0.5 × 0.4 | 0.47 | 0.0806, 0.254 | 0.0573, 0.502 | 0.0812 |
| S31 | 2.6 × 2.38 × 0.7 | 0.3 × 0.3 | 0.83 | 0.2976, 0.417 | 0.1187, 1.048 | 0.3465 |
| S32 | 2.2 × 1.83 × 0.5 | 0.3 × 0.6 | 0.74 | 0.1820, 0.337 | 0.1499, 0.646 | 0.3146 |
| S33 | 4 × 3.26 × 0.8 | 0.4 × 0.4 | 0.98 | 0.5804, 0.600 | 0.3118, 1.455 | 0.7427 |
| EDGE-OUT | 2.494 × 2.494 × 0.6 | 0.4 × 0.4 | 1.00 | 0.5320, 0.424 | 0.1749, 1.048 | 0.6249 |
| VMIN | 3.4 × 3.4 × 0.9 | 0.5 × 0.5 | 0.88 | 0.5158, 0.576 | 0.1906, 1.516 | 0.5772 |

**Stress sweep beyond the 40 cases** (600 footings, short-side clearance 0.1d to 1.9d, L/B up to 3.5, concentric, 400 kPa): cut perimeter governs in 471 of 600. Inside-only would give PASS while a cut perimeter gives FAIL in 86. In the 471 cut-governed cases one-way shear at d has an equal or higher U in 407; cut FAIL with one-way PASS in 0. Where one-way U is lower than cut U, the largest cut U is 0.180.

| L × B × h | Column | U inside | U cut | One-way U at d |
|---|---|---|---|---|
| 1.391 × 0.488 × 0.45 | 0.3 × 0.4 | 0.0393 | 0.2271 | 0.3850 |
| 2.286 × 0.759 × 0.7 | 0.6000000000000001 × 0.6000000000000001 | 0.0431 | 0.2406 | 0.3526 |
| 2.204 × 0.758 × 0.6 | 0.5 × 0.6000000000000001 | 0.0630 | 0.3324 | 0.6063 |
| 1.422 × 0.686 × 0.5 | 0.6000000000000001 × 0.6000000000000001 | 0.0199 | 0.1033 | 0.0000 |
| 1.26 × 0.675 × 0.45 | 0.5 × 0.6000000000000001 | 0.0212 | 0.1072 | 0.0000 |
| 2.051 × 0.869 × 0.8 | 0.6000000000000001 × 0.4 | 0.0655 | 0.1376 | 0.0000 |
| 1.943 × 0.604 × 0.8 | 0.5 × 0.3 | 0.0442 | 0.1369 | 0.0000 |
| 1.533 × 0.658 × 0.7 | 0.3 × 0.4 | 0.0519 | 0.1290 | 0.0000 |
| 1.626 × 0.568 × 0.6 | 0.6000000000000001 × 0.4 | 0.0298 | 0.1197 | 0.0000 |
| 1.767 × 1.046 × 0.7 | 0.6000000000000001 × 0.6000000000000001 | 0.0658 | 0.1143 | 0.0000 |

## C. Horizontal shear

| N, H, M_int | M_int only | M_int + H·t/2 | Larger of the two magnitudes |
|---|---|---|---|
| 2100, 75, 225 | 0.9609 | 0.9749 | 0.9749 |
| 2100, 75, -45 | 0.8501 | 0.8364 | 0.8501 |
| 2500, 150, -90 | 1.0346 | 1.0071 | 1.0346 |
| 2550, 150, -90 | 1.0542 | 1.0267 | 1.0542 |
| 2100, 75, 0 | 0.8227 | 0.8364 | 0.8364 |

Free body inside the governing perimeter (row 8.8, a = 0.475 m, area 1.63 m² of 9): M_int 225; H·t/2 = 22.5; base friction on that area × t/2 = +4.1; pressure gradient on that area = −8.9 kN·m (area taken as a square of equal size; friction taken as uniform). Net about mid-depth 242.7 kN·m.
