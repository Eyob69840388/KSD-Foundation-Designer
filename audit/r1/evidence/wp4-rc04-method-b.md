# KSD-FD R1 overnight audit: wp4 (engine baseline 9e8ecda / code 12f2c68)

Generated 2026-12-17 19:27Z by `audit/r1/probe wp4`; TEST-ONLY profile `ETH-EC-2015-TEST-ONLY` (numerical verification only).

## WP4. RC04 Method B (EV-04C-I01): independent oracle vs engine, X+ section

Oracle (auditor, from CES 149 §6.2.2(1) Figure 6.3, §6.2.2(5) shift a_l = d, §8.4.3–8.4.4): M_A, M_face = p·B·(edge − cut)²/2 (concentric full contact, net structural pressure outside the stem); z = min(stress-block z, cracked elastic z = d(1 − ξ/3), E_cm = 22((f_ck+8)/10)^0.3); σ = (M/z + T)/A_s, T = H·(edge − cut)/L; l_bd = max(φσ/(4f_bd), 0.3·that, 10φ, 100); B1: l_avail ≥ l_bd(σ_A) + d; B2: l_avail ≥ l_bd(σ_face); Method A: l_avail ≥ l_bd(f_yd) + d.

| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |
|---|---|---|---|---|---|---|---|
| B-1-VRd | L 4, h 0.5, Ø25@200, N 3000, H 0: V_Rd,c (kN) [RC12 not PASS → Method A fallback (not eligible); RC12 Fail] | 716.361653 | 716.361653 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.4353 Fail |
| B-2-VRd | L 4, h 0.5, Ø25@200, N 3000, H 200: V_Rd,c (kN) [RC12 not PASS → Method A fallback (not eligible); RC12 Fail] | 716.361653 | 716.361653 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.4353 Fail |
| B-3-VRd | L 4.4, h 0.55, Ø25@150, N 4200, H 0: V_Rd,c (kN) [RC12 not PASS → Method A fallback (not eligible); RC12 Fail] | 851.4677705 | 851.4677705 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.7054 Fail |
| B-4-VRd | L 4, h 0.5, Ø20@200, N 3000, H 0: V_Rd,c (kN) [Method A eligible; RC12 Fail] | 771.1255889 | 771.1255889 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.3309 Fail |
| B-5-sA | L 3, h 0.6, Ø16@150, N 2100, H 0: σ_A (MPa) | 101.7833414 | 101.7833414 | 6.98E-016 | 1E-009 | **PASS** |  |
| B-5-sF | σ_face (MPa) | 291.6358897 | 291.6358897 | 1.95E-016 | 1E-009 | **PASS** |  |
| B-5-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 692 |
| B-5-VRd | L 3, h 0.6, Ø16@150, N 2100, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass] | 626.8583026 | 626.8583026 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8562 Pass |
| W000-sA | L 3, h 0.5, Ø16@100, N 1200, H 0: σ_A (MPa) | 64.09768534 | 64.09768534 | 0.00E+000 | 1E-009 | **PASS** |  |
| W000-sF | σ_face (MPa) | 143.7770607 | 143.7770607 | 1.98E-016 | 1E-009 | **PASS** |  |
| W000-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 592 |
| W000-VRd | L 3, h 0.5, Ø16@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 622.2293952 | 622.2293952 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.5564 Pass |
| W001-sA | L 3, h 0.5, Ø16@100, N 1200, H 150: σ_A (MPa) | 71.54092298 | 71.54092298 | 0.00E+000 | 1E-009 | **PASS** |  |
| W001-sF | σ_face (MPa) | 154.9247669 | 154.9247669 | 1.83E-016 | 1E-009 | **PASS** |  |
| W001-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 592 |
| W001-VRd | L 3, h 0.5, Ø16@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 622.2293952 | 622.2293952 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.5564 Pass |
| W002-sA | L 3, h 0.5, Ø16@100, N 2000, H 0: σ_A (MPa) | 106.9544459 | 106.9544459 | 0.00E+000 | 1E-009 | **PASS** |  |
| W002-sF | σ_face (MPa) | 239.9087546 | 239.9087546 | 0.00E+000 | 1E-009 | **PASS** |  |
| W002-l1 | l_bd,B1 (mm) | 165.4938467 | 165.4938467 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 597.5 |
| W002-VRd | L 3, h 0.5, Ø16@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 622.2293952 | 622.2293952 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.9284 Pass |
| W003-sA | L 3, h 0.5, Ø16@100, N 2000, H 150: σ_A (MPa) | 114.3976835 | 114.3976835 | 1.24E-016 | 1E-009 | **PASS** |  |
| W003-sF | σ_face (MPa) | 251.0564607 | 251.0564607 | 0.00E+000 | 1E-009 | **PASS** |  |
| W003-l1 | l_bd,B1 (mm) | 177.0109932 | 177.0109932 | 1.61E-016 | 1E-009 | **PASS** | l_avail 808 mm, need 609 |
| W003-VRd | L 3, h 0.5, Ø16@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 622.2293952 | 622.2293952 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.9284 Pass |
| W006-sA | L 3, h 0.5, Ø16@125, N 1200, H 0: σ_A (MPa) | 80.23199459 | 80.23199459 | 1.77E-016 | 1E-009 | **PASS** |  |
| W006-sF | σ_face (MPa) | 179.9678147 | 179.9678147 | 0.00E+000 | 1E-009 | **PASS** |  |
| W006-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 592 |
| W006-VRd | L 3, h 0.5, Ø16@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 575.9619634 | 575.9619634 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6011 Pass |
| W007-sA | L 3, h 0.5, Ø16@125, N 1200, H 150: σ_A (MPa) | 89.6169464 | 89.6169464 | 1.59E-016 | 1E-009 | **PASS** |  |
| W007-sF | σ_face (MPa) | 194.0236181 | 194.0236181 | 0.00E+000 | 1E-009 | **PASS** |  |
| W007-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 592 |
| W007-VRd | L 3, h 0.5, Ø16@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 575.9619634 | 575.9619634 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6011 Pass |
| W008-sA | L 3, h 0.5, Ø16@125, N 2000, H 0: σ_A (MPa) | 133.8764181 | 133.8764181 | 2.12E-016 | 1E-009 | **PASS** |  |
| W008-sF | σ_face (MPa) | 300.2972385 | 300.2972385 | 1.89E-016 | 1E-009 | **PASS** |  |
| W008-l1 | l_bd,B1 (mm) | 207.151028 | 207.151028 | 2.74E-016 | 1E-009 | **PASS** | l_avail 808 mm, need 639.2 |
| W008-VRd | L 3, h 0.5, Ø16@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 575.9619634 | 575.9619634 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.0029 Fail |
| W009-sA | L 3, h 0.5, Ø16@125, N 2000, H 150: σ_A (MPa) | 143.2613699 | 143.2613699 | 1.98E-016 | 1E-009 | **PASS** |  |
| W009-sF | σ_face (MPa) | 314.3530419 | 314.3530419 | 1.81E-016 | 1E-009 | **PASS** |  |
| W009-l1 | l_bd,B1 (mm) | 221.6726476 | 221.6726476 | 1.28E-016 | 1E-009 | **PASS** | l_avail 808 mm, need 653.7 |
| W009-VRd | L 3, h 0.5, Ø16@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 575.9619634 | 575.9619634 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.0029 Fail |
| W024-sA | L 3, h 0.6, Ø16@100, N 1200, H 0: σ_A (MPa) | 40.48002155 | 40.48002155 | 7.02E-016 | 1E-009 | **PASS** |  |
| W024-sF | σ_face (MPa) | 115.9858473 | 115.9858473 | 1.23E-016 | 1E-009 | **PASS** |  |
| W024-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 692 |
| W024-VRd | L 3, h 0.6, Ø16@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 686.2643197 | 686.2643197 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4463 Pass |
| W025-sA | L 3, h 0.6, Ø16@100, N 1200, H 150: σ_A (MPa) | 47.06574333 | 47.06574333 | 7.55E-016 | 1E-009 | **PASS** |  |
| W025-sF | σ_face (MPa) | 127.1335535 | 127.1335535 | 1.12E-016 | 1E-009 | **PASS** |  |
| W025-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 692 |
| W025-VRd | L 3, h 0.6, Ø16@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 686.2643197 | 686.2643197 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4463 Pass |
| W026-sA | L 3, h 0.6, Ø16@100, N 2000, H 0: σ_A (MPa) | 67.54562588 | 67.54562588 | 1.05E-015 | 1E-009 | **PASS** |  |
| W026-sF | σ_face (MPa) | 193.5358814 | 193.5358814 | 0.00E+000 | 1E-009 | **PASS** |  |
| W026-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 692 |
| W026-VRd | L 3, h 0.6, Ø16@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 686.2643197 | 686.2643197 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7448 Pass |
| W027-sA | L 3, h 0.6, Ø16@100, N 2000, H 150: σ_A (MPa) | 74.13134766 | 74.13134766 | 7.67E-016 | 1E-009 | **PASS** |  |
| W027-sF | σ_face (MPa) | 204.6835876 | 204.6835876 | 1.39E-016 | 1E-009 | **PASS** |  |
| W027-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 692 |
| W027-VRd | L 3, h 0.6, Ø16@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 686.2643197 | 686.2643197 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7448 Pass |
| W028-sA | L 3, h 0.6, Ø16@100, N 2800, H 0: σ_A (MPa) | 94.61123021 | 94.61123021 | 7.51E-016 | 1E-009 | **PASS** |  |
| W028-sF | σ_face (MPa) | 271.0859156 | 271.0859156 | 0.00E+000 | 1E-009 | **PASS** |  |
| W028-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 692 |
| W028-VRd | L 3, h 0.6, Ø16@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 686.2643197 | 686.2643197 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.0432 Fail |
| W029-sA | L 3, h 0.6, Ø16@100, N 2800, H 150: σ_A (MPa) | 101.196952 | 101.196952 | 7.02E-016 | 1E-009 | **PASS** |  |
| W029-sF | σ_face (MPa) | 282.2336217 | 282.2336217 | 2.01E-016 | 1E-009 | **PASS** |  |
| W029-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 692 |
| W029-VRd | L 3, h 0.6, Ø16@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 686.2643197 | 686.2643197 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.0432 Fail |
| W030-sA | L 3, h 0.6, Ø16@125, N 1200, H 0: σ_A (MPa) | 50.70036704 | 50.70036704 | 5.61E-016 | 1E-009 | **PASS** |  |
| W030-sF | σ_face (MPa) | 145.2698098 | 145.2698098 | 0.00E+000 | 1E-009 | **PASS** |  |
| W030-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 692 |
| W030-VRd | L 3, h 0.6, Ø16@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 635.2354099 | 635.2354099 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4822 Pass |
| W031-sA | L 3, h 0.6, Ø16@125, N 1200, H 150: σ_A (MPa) | 59.0041032 | 59.0041032 | 3.61E-016 | 1E-009 | **PASS** |  |
| W031-sF | σ_face (MPa) | 159.3256132 | 159.3256132 | 0.00E+000 | 1E-009 | **PASS** |  |
| W031-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 692 |
| W031-VRd | L 3, h 0.6, Ø16@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 635.2354099 | 635.2354099 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4822 Pass |
| W032-sA | L 3, h 0.6, Ø16@125, N 2000, H 0: σ_A (MPa) | 84.5994615 | 84.5994615 | 6.72E-016 | 1E-009 | **PASS** |  |
| W032-sF | σ_face (MPa) | 242.3995801 | 242.3995801 | 1.17E-016 | 1E-009 | **PASS** |  |
| W032-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 692 |
| W032-VRd | L 3, h 0.6, Ø16@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 635.2354099 | 635.2354099 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8046 Pass |
| W033-sA | L 3, h 0.6, Ø16@125, N 2000, H 150: σ_A (MPa) | 92.90319766 | 92.90319766 | 6.12E-016 | 1E-009 | **PASS** |  |
| W033-sF | σ_face (MPa) | 256.4553835 | 256.4553835 | 2.22E-016 | 1E-009 | **PASS** |  |
| W033-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 692 |
| W033-VRd | L 3, h 0.6, Ø16@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 635.2354099 | 635.2354099 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8046 Pass |
| W036-sA | L 3, h 0.6, Ø20@100, N 1200, H 0: σ_A (MPa) | 26.5344769 | 26.5344769 | 2.68E-016 | 1E-009 | **PASS** |  |
| W036-sF | σ_face (MPa) | 75.63377629 | 75.63377629 | 0.00E+000 | 1E-009 | **PASS** |  |
| W036-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 730 |
| W036-VRd | L 3, h 0.6, Ø20@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 625.1729743 | 625.1729743 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4912 Pass |
| W037-sA | L 3, h 0.6, Ø20@100, N 1200, H 150: σ_A (MPa) | 30.76031505 | 30.76031505 | 2.31E-016 | 1E-009 | **PASS** |  |
| W037-sF | σ_face (MPa) | 82.76830823 | 82.76830823 | 0.00E+000 | 1E-009 | **PASS** |  |
| W037-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 730 |
| W037-VRd | L 3, h 0.6, Ø20@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 625.1729743 | 625.1729743 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4912 Pass |
| W038-sA | L 3, h 0.6, Ø20@100, N 2000, H 0: σ_A (MPa) | 44.27586205 | 44.27586205 | 6.42E-016 | 1E-009 | **PASS** |  |
| W038-sF | σ_face (MPa) | 126.2037559 | 126.2037559 | 1.13E-016 | 1E-009 | **PASS** |  |
| W038-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 730 |
| W038-VRd | L 3, h 0.6, Ø20@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 625.1729743 | 625.1729743 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8197 Pass |
| W039-sA | L 3, h 0.6, Ø20@100, N 2000, H 150: σ_A (MPa) | 48.50170019 | 48.50170019 | 7.32E-016 | 1E-009 | **PASS** |  |
| W039-sF | σ_face (MPa) | 133.3382878 | 133.3382878 | 2.13E-016 | 1E-009 | **PASS** |  |
| W039-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 730 |
| W039-VRd | L 3, h 0.6, Ø20@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 625.1729743 | 625.1729743 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8197 Pass |
| W040-sA | L 3, h 0.6, Ø20@100, N 2800, H 0: σ_A (MPa) | 62.0172472 | 62.0172472 | 3.44E-016 | 1E-009 | **PASS** |  |
| W040-sF | σ_face (MPa) | 176.7737355 | 176.7737355 | 0.00E+000 | 1E-009 | **PASS** |  |
| W040-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 730 |
| W040-VRd | L 3, h 0.6, Ø20@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 625.1729743 | 625.1729743 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.1481 Fail |
| W041-sA | L 3, h 0.6, Ø20@100, N 2800, H 150: σ_A (MPa) | 66.24308534 | 66.24308534 | 4.29E-016 | 1E-009 | **PASS** |  |
| W041-sF | σ_face (MPa) | 183.9082674 | 183.9082674 | 0.00E+000 | 1E-009 | **PASS** |  |
| W041-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 730 |
| W041-VRd | L 3, h 0.6, Ø20@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 625.1729743 | 625.1729743 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.1481 Fail |
| W042-sA | L 3, h 0.6, Ø20@125, N 1200, H 0: σ_A (MPa) | 33.18840111 | 33.18840111 | 6.42E-016 | 1E-009 | **PASS** |  |
| W042-sF | σ_face (MPa) | 94.60009763 | 94.60009763 | 3.00E-016 | 1E-009 | **PASS** |  |
| W042-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 730 |
| W042-VRd | L 3, h 0.6, Ø20@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 625.1729743 | 625.1729743 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4912 Pass |
| W043-sA | L 3, h 0.6, Ø20@125, N 1200, H 150: σ_A (MPa) | 38.51663182 | 38.51663182 | 7.38E-016 | 1E-009 | **PASS** |  |
| W043-sF | σ_face (MPa) | 103.5958118 | 103.5958118 | 2.74E-016 | 1E-009 | **PASS** |  |
| W043-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 730 |
| W043-VRd | L 3, h 0.6, Ø20@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 625.1729743 | 625.1729743 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4912 Pass |
| W044-sA | L 3, h 0.6, Ø20@125, N 2000, H 0: σ_A (MPa) | 55.37870879 | 55.37870879 | 7.70E-016 | 1E-009 | **PASS** |  |
| W044-sF | σ_face (MPa) | 157.8512698 | 157.8512698 | 3.60E-016 | 1E-009 | **PASS** |  |
| W044-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 730 |
| W044-VRd | L 3, h 0.6, Ø20@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 625.1729743 | 625.1729743 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8197 Pass |
| W045-sA | L 3, h 0.6, Ø20@125, N 2000, H 150: σ_A (MPa) | 60.7069395 | 60.7069395 | 8.19E-016 | 1E-009 | **PASS** |  |
| W045-sF | σ_face (MPa) | 166.846984 | 166.846984 | 5.11E-016 | 1E-009 | **PASS** |  |
| W045-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 730 |
| W045-VRd | L 3, h 0.6, Ø20@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 625.1729743 | 625.1729743 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8197 Pass |
| W046-sA | L 3, h 0.6, Ø20@125, N 2800, H 0: σ_A (MPa) | 77.56901647 | 77.56901647 | 7.33E-016 | 1E-009 | **PASS** |  |
| W046-sF | σ_face (MPa) | 221.102442 | 221.102442 | 2.57E-016 | 1E-009 | **PASS** |  |
| W046-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 730 |
| W046-VRd | L 3, h 0.6, Ø20@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 625.1729743 | 625.1729743 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.1481 Fail |
| W047-sA | L 3, h 0.6, Ø20@125, N 2800, H 150: σ_A (MPa) | 82.89724718 | 82.89724718 | 6.86E-016 | 1E-009 | **PASS** |  |
| W047-sF | σ_face (MPa) | 230.0981561 | 230.0981561 | 2.47E-016 | 1E-009 | **PASS** |  |
| W047-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 730 |
| W047-VRd | L 3, h 0.6, Ø20@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 625.1729743 | 625.1729743 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.1481 Fail |
| W048-sA | L 3, h 0.7, Ø16@100, N 1200, H 0: σ_A (MPa) | 25.64979669 | 25.64979669 | 1.39E-016 | 1E-009 | **PASS** |  |
| W048-sF | σ_face (MPa) | 97.1443858 | 97.1443858 | 1.46E-016 | 1E-009 | **PASS** |  |
| W048-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 608 mm, need 792 |
| W048-VRd | L 3, h 0.7, Ø16@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 709.9297361 | 709.9297361 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3753 Pass |
| W049-sA | L 3, h 0.7, Ø16@100, N 1200, H 150: σ_A (MPa) | 31.37800262 | 31.37800262 | 1.13E-016 | 1E-009 | **PASS** |  |
| W049-sF | σ_face (MPa) | 108.2920919 | 108.2920919 | 1.31E-016 | 1E-009 | **PASS** |  |
| W049-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 608 mm, need 792 |
| W049-VRd | L 3, h 0.7, Ø16@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 709.9297361 | 709.9297361 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3753 Pass |
| W050-sA | L 3, h 0.7, Ø16@100, N 2000, H 0: σ_A (MPa) | 42.79967019 | 42.79967019 | 1.66E-016 | 1E-009 | **PASS** |  |
| W050-sF | σ_face (MPa) | 162.0967107 | 162.0967107 | 1.75E-016 | 1E-009 | **PASS** |  |
| W050-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 608 mm, need 792 |
| W050-VRd | L 3, h 0.7, Ø16@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 709.9297361 | 709.9297361 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6262 Pass |
| W051-sA | L 3, h 0.7, Ø16@100, N 2000, H 150: σ_A (MPa) | 48.52787611 | 48.52787611 | 1.46E-016 | 1E-009 | **PASS** |  |
| W051-sF | σ_face (MPa) | 173.2444168 | 173.2444168 | 1.64E-016 | 1E-009 | **PASS** |  |
| W051-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 608 mm, need 792 |
| W051-VRd | L 3, h 0.7, Ø16@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 709.9297361 | 709.9297361 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6262 Pass |
| W052-sA | L 3, h 0.7, Ø16@100, N 2800, H 0: σ_A (MPa) | 59.94954368 | 59.94954368 | 0.00E+000 | 1E-009 | **PASS** |  |
| W052-sF | σ_face (MPa) | 227.0490355 | 227.0490355 | 1.25E-016 | 1E-009 | **PASS** |  |
| W052-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 608 mm, need 792 |
| W052-VRd | L 3, h 0.7, Ø16@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 709.9297361 | 709.9297361 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8771 Pass |
| W053-sA | L 3, h 0.7, Ø16@100, N 2800, H 150: σ_A (MPa) | 65.6777496 | 65.6777496 | 0.00E+000 | 1E-009 | **PASS** |  |
| W053-sF | σ_face (MPa) | 238.1967416 | 238.1967416 | 1.19E-016 | 1E-009 | **PASS** |  |
| W053-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 608 mm, need 792 |
| W053-VRd | L 3, h 0.7, Ø16@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 709.9297361 | 709.9297361 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8771 Pass |
| W054-sA | L 3, h 0.7, Ø16@125, N 1200, H 0: σ_A (MPa) | 32.14108002 | 32.14108002 | 0.00E+000 | 1E-009 | **PASS** |  |
| W054-sF | σ_face (MPa) | 121.7290536 | 121.7290536 | 0.00E+000 | 1E-009 | **PASS** |  |
| W054-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 608 mm, need 792 |
| W054-VRd | L 3, h 0.7, Ø16@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 709.9297361 | 709.9297361 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3753 Pass |
| W055-sA | L 3, h 0.7, Ø16@125, N 1200, H 150: σ_A (MPa) | 39.36360053 | 39.36360053 | 0.00E+000 | 1E-009 | **PASS** |  |
| W055-sF | σ_face (MPa) | 135.784857 | 135.784857 | 0.00E+000 | 1E-009 | **PASS** |  |
| W055-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 608 mm, need 792 |
| W055-VRd | L 3, h 0.7, Ø16@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 709.9297361 | 709.9297361 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3753 Pass |
| W056-sA | L 3, h 0.7, Ø16@125, N 2000, H 0: σ_A (MPa) | 53.63113169 | 53.63113169 | 2.65E-016 | 1E-009 | **PASS** |  |
| W056-sF | σ_face (MPa) | 203.1190894 | 203.1190894 | 0.00E+000 | 1E-009 | **PASS** |  |
| W056-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 608 mm, need 792 |
| W056-VRd | L 3, h 0.7, Ø16@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 709.9297361 | 709.9297361 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6262 Pass |
| W057-sA | L 3, h 0.7, Ø16@125, N 2000, H 150: σ_A (MPa) | 60.8536522 | 60.8536522 | 4.67E-016 | 1E-009 | **PASS** |  |
| W057-sF | σ_face (MPa) | 217.1748928 | 217.1748928 | 0.00E+000 | 1E-009 | **PASS** |  |
| W057-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 608 mm, need 792 |
| W057-VRd | L 3, h 0.7, Ø16@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 709.9297361 | 709.9297361 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6262 Pass |
| W058-sA | L 3, h 0.7, Ø16@125, N 2800, H 0: σ_A (MPa) | 75.12118336 | 75.12118336 | 0.00E+000 | 1E-009 | **PASS** |  |
| W058-sF | σ_face (MPa) | 284.5091252 | 284.5091252 | 0.00E+000 | 1E-009 | **PASS** |  |
| W058-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 608 mm, need 792 |
| W058-VRd | L 3, h 0.7, Ø16@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 709.9297361 | 709.9297361 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8771 Pass |
| W059-sA | L 3, h 0.7, Ø16@125, N 2800, H 150: σ_A (MPa) | 82.34370387 | 82.34370387 | 0.00E+000 | 1E-009 | **PASS** |  |
| W059-sF | σ_face (MPa) | 298.5649286 | 298.5649286 | 0.00E+000 | 1E-009 | **PASS** |  |
| W059-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 608 mm, need 792 |
| W059-VRd | L 3, h 0.7, Ø16@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 709.9297361 | 709.9297361 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8771 Pass |
| W060-sA | L 3, h 0.7, Ø20@100, N 1200, H 0: σ_A (MPa) | 16.79877537 | 16.79877537 | 4.23E-016 | 1E-009 | **PASS** |  |
| W060-sF | σ_face (MPa) | 63.24332896 | 63.24332896 | 0.00E+000 | 1E-009 | **PASS** |  |
| W060-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 610 mm, need 830 |
| W060-VRd | L 3, h 0.7, Ø20@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 708.2893448 | 708.2893448 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3773 Pass |
| W061-sA | L 3, h 0.7, Ø20@100, N 1200, H 150: σ_A (MPa) | 20.47580336 | 20.47580336 | 3.47E-016 | 1E-009 | **PASS** |  |
| W061-sF | σ_face (MPa) | 70.37786089 | 70.37786089 | 0.00E+000 | 1E-009 | **PASS** |  |
| W061-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 610 mm, need 830 |
| W061-VRd | L 3, h 0.7, Ø20@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 708.2893448 | 708.2893448 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3773 Pass |
| W062-sA | L 3, h 0.7, Ø20@100, N 2000, H 0: σ_A (MPa) | 28.03071127 | 28.03071127 | 3.80E-016 | 1E-009 | **PASS** |  |
| W062-sF | σ_face (MPa) | 105.5288529 | 105.5288529 | 0.00E+000 | 1E-009 | **PASS** |  |
| W062-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 610 mm, need 830 |
| W062-VRd | L 3, h 0.7, Ø20@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 708.2893448 | 708.2893448 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6295 Pass |
| W063-sA | L 3, h 0.7, Ø20@100, N 2000, H 150: σ_A (MPa) | 31.70773927 | 31.70773927 | 3.36E-016 | 1E-009 | **PASS** |  |
| W063-sF | σ_face (MPa) | 112.6633848 | 112.6633848 | 0.00E+000 | 1E-009 | **PASS** |  |
| W063-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 610 mm, need 830 |
| W063-VRd | L 3, h 0.7, Ø20@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 708.2893448 | 708.2893448 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6295 Pass |
| W064-sA | L 3, h 0.7, Ø20@100, N 2800, H 0: σ_A (MPa) | 39.26264717 | 39.26264717 | 5.43E-016 | 1E-009 | **PASS** |  |
| W064-sF | σ_face (MPa) | 147.8143768 | 147.8143768 | 0.00E+000 | 1E-009 | **PASS** |  |
| W064-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 610 mm, need 830 |
| W064-VRd | L 3, h 0.7, Ø20@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 708.2893448 | 708.2893448 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8818 Pass |
| W065-sA | L 3, h 0.7, Ø20@100, N 2800, H 150: σ_A (MPa) | 42.93967517 | 42.93967517 | 4.96E-016 | 1E-009 | **PASS** |  |
| W065-sF | σ_face (MPa) | 154.9489087 | 154.9489087 | 0.00E+000 | 1E-009 | **PASS** |  |
| W065-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 610 mm, need 830 |
| W065-VRd | L 3, h 0.7, Ø20@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 708.2893448 | 708.2893448 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8818 Pass |
| W066-sA | L 3, h 0.7, Ø20@125, N 1200, H 0: σ_A (MPa) | 21.02283131 | 21.02283131 | 6.76E-016 | 1E-009 | **PASS** |  |
| W066-sF | σ_face (MPa) | 79.14587861 | 79.14587861 | 3.59E-016 | 1E-009 | **PASS** |  |
| W066-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 610 mm, need 830 |
| W066-VRd | L 3, h 0.7, Ø20@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 708.2893448 | 708.2893448 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3773 Pass |
| W067-sA | L 3, h 0.7, Ø20@125, N 1200, H 150: σ_A (MPa) | 25.659084 | 25.659084 | 5.54E-016 | 1E-009 | **PASS** |  |
| W067-sF | σ_face (MPa) | 88.14159278 | 88.14159278 | 3.22E-016 | 1E-009 | **PASS** |  |
| W067-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 610 mm, need 830 |
| W067-VRd | L 3, h 0.7, Ø20@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 708.2893448 | 708.2893448 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3773 Pass |
| W068-sA | L 3, h 0.7, Ø20@125, N 2000, H 0: σ_A (MPa) | 35.07904008 | 35.07904008 | 6.08E-016 | 1E-009 | **PASS** |  |
| W068-sF | σ_face (MPa) | 132.0641072 | 132.0641072 | 2.15E-016 | 1E-009 | **PASS** |  |
| W068-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 610 mm, need 830 |
| W068-VRd | L 3, h 0.7, Ø20@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 708.2893448 | 708.2893448 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6295 Pass |
| W069-sA | L 3, h 0.7, Ø20@125, N 2000, H 150: σ_A (MPa) | 39.71529277 | 39.71529277 | 7.16E-016 | 1E-009 | **PASS** |  |
| W069-sF | σ_face (MPa) | 141.0598214 | 141.0598214 | 2.01E-016 | 1E-009 | **PASS** |  |
| W069-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 610 mm, need 830 |
| W069-VRd | L 3, h 0.7, Ø20@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 708.2893448 | 708.2893448 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6295 Pass |
| W070-sA | L 3, h 0.7, Ø20@125, N 2800, H 0: σ_A (MPa) | 49.13524886 | 49.13524886 | 7.23E-016 | 1E-009 | **PASS** |  |
| W070-sF | σ_face (MPa) | 184.9823359 | 184.9823359 | 1.54E-016 | 1E-009 | **PASS** |  |
| W070-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 610 mm, need 830 |
| W070-VRd | L 3, h 0.7, Ø20@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 708.2893448 | 708.2893448 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8818 Pass |
| W071-sA | L 3, h 0.7, Ø20@125, N 2800, H 150: σ_A (MPa) | 53.77150155 | 53.77150155 | 6.61E-016 | 1E-009 | **PASS** |  |
| W071-sF | σ_face (MPa) | 193.97805 | 193.97805 | 2.93E-016 | 1E-009 | **PASS** |  |
| W071-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 610 mm, need 830 |
| W071-VRd | L 3, h 0.7, Ø20@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 708.2893448 | 708.2893448 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8818 Pass |
| W072-sA | L 3.2, h 0.5, Ø16@100, N 1200, H 0: σ_A (MPa) | 69.9184885 | 69.9184885 | 2.03E-016 | 1E-009 | **PASS** |  |
| W072-sF | σ_face (MPa) | 146.2505095 | 146.2505095 | 3.89E-016 | 1E-009 | **PASS** |  |
| W072-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 592 |
| W072-VRd | L 3.2, h 0.5, Ø16@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 664.1878169 | 664.1878169 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.5449 Pass |
| W073-sA | L 3.2, h 0.5, Ø16@100, N 1200, H 150: σ_A (MPa) | 77.1983832 | 77.1983832 | 1.84E-016 | 1E-009 | **PASS** |  |
| W073-sF | σ_face (MPa) | 156.7792829 | 156.7792829 | 1.81E-016 | 1E-009 | **PASS** |  |
| W073-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 592 |
| W073-VRd | L 3.2, h 0.5, Ø16@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 664.1878169 | 664.1878169 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.5449 Pass |
| W074-sA | L 3.2, h 0.5, Ø16@100, N 2000, H 0: σ_A (MPa) | 116.6671332 | 116.6671332 | 2.44E-016 | 1E-009 | **PASS** |  |
| W074-sF | σ_face (MPa) | 244.0359917 | 244.0359917 | 2.33E-016 | 1E-009 | **PASS** |  |
| W074-l1 | l_bd,B1 (mm) | 180.5225814 | 180.5225814 | 1.57E-016 | 1E-009 | **PASS** | l_avail 908 mm, need 612.5 |
| W074-VRd | L 3.2, h 0.5, Ø16@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 664.1878169 | 664.1878169 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.9093 Pass |
| W075-sA | L 3.2, h 0.5, Ø16@100, N 2000, H 150: σ_A (MPa) | 123.9470279 | 123.9470279 | 1.15E-016 | 1E-009 | **PASS** |  |
| W075-sF | σ_face (MPa) | 254.564765 | 254.564765 | 2.23E-016 | 1E-009 | **PASS** |  |
| W075-l1 | l_bd,B1 (mm) | 191.7869825 | 191.7869825 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 623.8 |
| W075-VRd | L 3.2, h 0.5, Ø16@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 664.1878169 | 664.1878169 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.9093 Pass |
| W078-sA | L 3.2, h 0.5, Ø16@125, N 1200, H 0: σ_A (MPa) | 86.11205675 | 86.11205675 | 3.30E-016 | 1E-009 | **PASS** |  |
| W078-sF | σ_face (MPa) | 180.1230611 | 180.1230611 | 3.16E-016 | 1E-009 | **PASS** |  |
| W078-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 592 |
| W078-VRd | L 3.2, h 0.5, Ø16@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 618.2303812 | 618.2303812 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.5854 Pass |
| W079-sA | L 3.2, h 0.5, Ø16@125, N 1200, H 150: σ_A (MPa) | 95.13912618 | 95.13912618 | 1.49E-016 | 1E-009 | **PASS** |  |
| W079-sF | σ_face (MPa) | 193.17874 | 193.17874 | 2.94E-016 | 1E-009 | **PASS** |  |
| W079-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 592 |
| W079-VRd | L 3.2, h 0.5, Ø16@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 618.2303812 | 618.2303812 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.5854 Pass |
| W080-sA | L 3.2, h 0.5, Ø16@125, N 2000, H 0: σ_A (MPa) | 143.687986 | 143.687986 | 0.00E+000 | 1E-009 | **PASS** |  |
| W080-sF | σ_face (MPa) | 300.5562852 | 300.5562852 | 0.00E+000 | 1E-009 | **PASS** |  |
| W080-l1 | l_bd,B1 (mm) | 222.3327635 | 222.3327635 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 654.3 |
| W080-VRd | L 3.2, h 0.5, Ø16@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 618.2303812 | 618.2303812 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.9769 Pass |
| W081-sA | L 3.2, h 0.5, Ø16@125, N 2000, H 150: σ_A (MPa) | 152.7150554 | 152.7150554 | 0.00E+000 | 1E-009 | **PASS** |  |
| W081-sF | σ_face (MPa) | 313.6119641 | 313.6119641 | 0.00E+000 | 1E-009 | **PASS** |  |
| W081-l1 | l_bd,B1 (mm) | 236.3006209 | 236.3006209 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 668.3 |
| W081-VRd | L 3.2, h 0.5, Ø16@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 618.2303812 | 618.2303812 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.9769 Pass |
| W096-sA | L 3.2, h 0.6, Ø16@100, N 1200, H 0: σ_A (MPa) | 45.35170434 | 45.35170434 | 0.00E+000 | 1E-009 | **PASS** |  |
| W096-sF | σ_face (MPa) | 117.9805004 | 117.9805004 | 1.20E-016 | 1E-009 | **PASS** |  |
| W096-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 692 |
| W096-VRd | L 3.2, h 0.6, Ø16@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 732.54077 | 732.54077 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4430 Pass |
| W097-sA | L 3.2, h 0.6, Ø16@100, N 1200, H 150: σ_A (MPa) | 51.8795438 | 51.8795438 | 0.00E+000 | 1E-009 | **PASS** |  |
| W097-sF | σ_face (MPa) | 128.5092737 | 128.5092737 | 0.00E+000 | 1E-009 | **PASS** |  |
| W097-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 692 |
| W097-VRd | L 3.2, h 0.6, Ø16@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 732.54077 | 732.54077 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4430 Pass |
| W098-sA | L 3.2, h 0.6, Ø16@100, N 2000, H 0: σ_A (MPa) | 75.67459545 | 75.67459545 | 1.88E-016 | 1E-009 | **PASS** |  |
| W098-sF | σ_face (MPa) | 196.8641921 | 196.8641921 | 1.44E-016 | 1E-009 | **PASS** |  |
| W098-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 692 |
| W098-VRd | L 3.2, h 0.6, Ø16@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 732.54077 | 732.54077 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7393 Pass |
| W099-sA | L 3.2, h 0.6, Ø16@100, N 2000, H 150: σ_A (MPa) | 82.20243492 | 82.20243492 | 1.73E-016 | 1E-009 | **PASS** |  |
| W099-sF | σ_face (MPa) | 207.3929655 | 207.3929655 | 1.37E-016 | 1E-009 | **PASS** |  |
| W099-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 692 |
| W099-VRd | L 3.2, h 0.6, Ø16@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 732.54077 | 732.54077 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7393 Pass |
| W100-sA | L 3.2, h 0.6, Ø16@100, N 2800, H 0: σ_A (MPa) | 105.9974866 | 105.9974866 | 0.00E+000 | 1E-009 | **PASS** |  |
| W100-sF | σ_face (MPa) | 275.7478839 | 275.7478839 | 2.06E-016 | 1E-009 | **PASS** |  |
| W100-l1 | l_bd,B1 (mm) | 164.0131146 | 164.0131146 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 696 |
| W100-VRd | L 3.2, h 0.6, Ø16@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 732.54077 | 732.54077 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.0355 Fail |
| W101-sA | L 3.2, h 0.6, Ø16@100, N 2800, H 150: σ_A (MPa) | 112.525326 | 112.525326 | 0.00E+000 | 1E-009 | **PASS** |  |
| W101-sF | σ_face (MPa) | 286.2766572 | 286.2766572 | 0.00E+000 | 1E-009 | **PASS** |  |
| W101-l1 | l_bd,B1 (mm) | 174.1138379 | 174.1138379 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 706.1 |
| W101-VRd | L 3.2, h 0.6, Ø16@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 732.54077 | 732.54077 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.0355 Fail |
| W102-sA | L 3.2, h 0.6, Ø16@125, N 1200, H 0: σ_A (MPa) | 55.88720539 | 55.88720539 | 1.27E-016 | 1E-009 | **PASS** |  |
| W102-sF | σ_face (MPa) | 145.3881514 | 145.3881514 | 0.00E+000 | 1E-009 | **PASS** |  |
| W102-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 692 |
| W102-VRd | L 3.2, h 0.6, Ø16@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 681.8537587 | 681.8537587 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4760 Pass |
| W103-sA | L 3.2, h 0.6, Ø16@125, N 1200, H 150: σ_A (MPa) | 63.98172633 | 63.98172633 | 2.22E-016 | 1E-009 | **PASS** |  |
| W103-sF | σ_face (MPa) | 158.4438303 | 158.4438303 | 0.00E+000 | 1E-009 | **PASS** |  |
| W103-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 692 |
| W103-VRd | L 3.2, h 0.6, Ø16@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 681.8537587 | 681.8537587 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4760 Pass |
| W104-sA | L 3.2, h 0.6, Ø16@125, N 2000, H 0: σ_A (MPa) | 93.25430478 | 93.25430478 | 4.57E-016 | 1E-009 | **PASS** |  |
| W104-sF | σ_face (MPa) | 242.5970468 | 242.5970468 | 0.00E+000 | 1E-009 | **PASS** |  |
| W104-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 692 |
| W104-VRd | L 3.2, h 0.6, Ø16@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 681.8537587 | 681.8537587 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7942 Pass |
| W105-sA | L 3.2, h 0.6, Ø16@125, N 2000, H 150: σ_A (MPa) | 101.3488257 | 101.3488257 | 4.21E-016 | 1E-009 | **PASS** |  |
| W105-sF | σ_face (MPa) | 255.6527257 | 255.6527257 | 0.00E+000 | 1E-009 | **PASS** |  |
| W105-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 692 |
| W105-VRd | L 3.2, h 0.6, Ø16@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 681.8537587 | 681.8537587 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7942 Pass |
| W106-sA | L 3.2, h 0.6, Ø16@125, N 2800, H 0: σ_A (MPa) | 130.6214042 | 130.6214042 | 0.00E+000 | 1E-009 | **PASS** |  |
| W106-sF | σ_face (MPa) | 339.8059422 | 339.8059422 | 0.00E+000 | 1E-009 | **PASS** |  |
| W106-l1 | l_bd,B1 (mm) | 202.1144466 | 202.1144466 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 734.1 |
| W106-VRd | L 3.2, h 0.6, Ø16@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 681.8537587 | 681.8537587 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.1125 Fail |
| W107-sA | L 3.2, h 0.6, Ø16@125, N 2800, H 150: σ_A (MPa) | 138.7159251 | 138.7159251 | 2.05E-016 | 1E-009 | **PASS** |  |
| W107-sF | σ_face (MPa) | 352.8616211 | 352.8616211 | 0.00E+000 | 1E-009 | **PASS** |  |
| W107-l1 | l_bd,B1 (mm) | 214.6393435 | 214.6393435 | 1.32E-016 | 1E-009 | **PASS** | l_avail 808 mm, need 746.6 |
| W107-VRd | L 3.2, h 0.6, Ø16@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 681.8537587 | 681.8537587 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.1125 Fail |
| W108-sA | L 3.2, h 0.6, Ø20@100, N 1200, H 0: σ_A (MPa) | 29.71044566 | 29.71044566 | 2.39E-016 | 1E-009 | **PASS** |  |
| W108-sF | σ_face (MPa) | 76.93549147 | 76.93549147 | 1.85E-016 | 1E-009 | **PASS** |  |
| W108-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 730 |
| W108-VRd | L 3.2, h 0.6, Ø20@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 848.5140113 | 848.5140113 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3834 Pass |
| W109-sA | L 3.2, h 0.6, Ø20@100, N 1200, H 150: σ_A (MPa) | 33.89788923 | 33.89788923 | 0.00E+000 | 1E-009 | **PASS** |  |
| W109-sF | σ_face (MPa) | 83.6739064 | 83.6739064 | 1.70E-016 | 1E-009 | **PASS** |  |
| W109-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 730 |
| W109-VRd | L 3.2, h 0.6, Ø20@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 848.5140113 | 848.5140113 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3834 Pass |
| W110-sA | L 3.2, h 0.6, Ø20@100, N 2000, H 0: σ_A (MPa) | 49.57533546 | 49.57533546 | 2.87E-016 | 1E-009 | **PASS** |  |
| W110-sF | σ_face (MPa) | 128.3758191 | 128.3758191 | 2.21E-016 | 1E-009 | **PASS** |  |
| W110-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 730 |
| W110-VRd | L 3.2, h 0.6, Ø20@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 848.5140113 | 848.5140113 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6397 Pass |
| W111-sA | L 3.2, h 0.6, Ø20@100, N 2000, H 150: σ_A (MPa) | 53.76277902 | 53.76277902 | 3.96E-016 | 1E-009 | **PASS** |  |
| W111-sF | σ_face (MPa) | 135.114234 | 135.114234 | 2.10E-016 | 1E-009 | **PASS** |  |
| W111-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 730 |
| W111-VRd | L 3.2, h 0.6, Ø20@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 848.5140113 | 848.5140113 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6397 Pass |
| W112-sA | L 3.2, h 0.6, Ø20@100, N 2800, H 0: σ_A (MPa) | 69.44022525 | 69.44022525 | 2.05E-016 | 1E-009 | **PASS** |  |
| W112-sF | σ_face (MPa) | 179.8161468 | 179.8161468 | 1.58E-016 | 1E-009 | **PASS** |  |
| W112-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 730 |
| W112-VRd | L 3.2, h 0.6, Ø20@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 848.5140113 | 848.5140113 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8960 Pass |
| W113-sA | L 3.2, h 0.6, Ø20@100, N 2800, H 150: σ_A (MPa) | 73.62766881 | 73.62766881 | 1.93E-016 | 1E-009 | **PASS** |  |
| W113-sF | σ_face (MPa) | 186.5545617 | 186.5545617 | 1.52E-016 | 1E-009 | **PASS** |  |
| W113-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 730 |
| W113-VRd | L 3.2, h 0.6, Ø20@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 848.5140113 | 848.5140113 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8960 Pass |
| W114-sA | L 3.2, h 0.6, Ø20@125, N 1200, H 0: σ_A (MPa) | 36.56574747 | 36.56574747 | 1.94E-016 | 1E-009 | **PASS** |  |
| W114-sF | σ_face (MPa) | 94.68736298 | 94.68736298 | 0.00E+000 | 1E-009 | **PASS** |  |
| W114-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 730 |
| W114-VRd | L 3.2, h 0.6, Ø20@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 789.8024133 | 789.8024133 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4119 Pass |
| W115-sA | L 3.2, h 0.6, Ø20@125, N 1200, H 150: σ_A (MPa) | 41.75817749 | 41.75817749 | 3.40E-016 | 1E-009 | **PASS** |  |
| W115-sF | σ_face (MPa) | 103.0429975 | 103.0429975 | 1.38E-016 | 1E-009 | **PASS** |  |
| W115-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 730 |
| W115-VRd | L 3.2, h 0.6, Ø20@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 789.8024133 | 789.8024133 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4119 Pass |
| W116-sA | L 3.2, h 0.6, Ø20@125, N 2000, H 0: σ_A (MPa) | 61.01420415 | 61.01420415 | 2.33E-016 | 1E-009 | **PASS** |  |
| W116-sF | σ_face (MPa) | 157.9968822 | 157.9968822 | 1.80E-016 | 1E-009 | **PASS** |  |
| W116-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 730 |
| W116-VRd | L 3.2, h 0.6, Ø20@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 789.8024133 | 789.8024133 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6873 Pass |
| W117-sA | L 3.2, h 0.6, Ø20@125, N 2000, H 150: σ_A (MPa) | 66.20663417 | 66.20663417 | 2.15E-016 | 1E-009 | **PASS** |  |
| W117-sF | σ_face (MPa) | 166.3525167 | 166.3525167 | 1.71E-016 | 1E-009 | **PASS** |  |
| W117-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 730 |
| W117-VRd | L 3.2, h 0.6, Ø20@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 789.8024133 | 789.8024133 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6873 Pass |
| W118-sA | L 3.2, h 0.6, Ø20@125, N 2800, H 0: σ_A (MPa) | 85.46266083 | 85.46266083 | 1.66E-016 | 1E-009 | **PASS** |  |
| W118-sF | σ_face (MPa) | 221.3064014 | 221.3064014 | 1.28E-016 | 1E-009 | **PASS** |  |
| W118-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 730 |
| W118-VRd | L 3.2, h 0.6, Ø20@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 789.8024133 | 789.8024133 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.9626 Pass |
| W119-sA | L 3.2, h 0.6, Ø20@125, N 2800, H 150: σ_A (MPa) | 90.65509085 | 90.65509085 | 1.57E-016 | 1E-009 | **PASS** |  |
| W119-sF | σ_face (MPa) | 229.6620359 | 229.6620359 | 1.24E-016 | 1E-009 | **PASS** |  |
| W119-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 730 |
| W119-VRd | L 3.2, h 0.6, Ø20@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 789.8024133 | 789.8024133 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.9626 Pass |
| W120-sA | L 3.2, h 0.7, Ø16@100, N 1200, H 0: σ_A (MPa) | 29.73632671 | 29.73632671 | 3.58E-016 | 1E-009 | **PASS** |  |
| W120-sF | σ_face (MPa) | 98.81456223 | 98.81456223 | 1.44E-016 | 1E-009 | **PASS** |  |
| W120-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 792 |
| W120-VRd | L 3.2, h 0.7, Ø16@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 757.2583852 | 757.2583852 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3792 Pass |
| W121-sA | L 3.2, h 0.7, Ø16@100, N 1200, H 150: σ_A (MPa) | 35.51211093 | 35.51211093 | 2.00E-016 | 1E-009 | **PASS** |  |
| W121-sF | σ_face (MPa) | 109.3433356 | 109.3433356 | 0.00E+000 | 1E-009 | **PASS** |  |
| W121-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 792 |
| W121-VRd | L 3.2, h 0.7, Ø16@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 757.2583852 | 757.2583852 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3792 Pass |
| W122-sA | L 3.2, h 0.7, Ø16@100, N 2000, H 0: σ_A (MPa) | 49.61852099 | 49.61852099 | 0.00E+000 | 1E-009 | **PASS** |  |
| W122-sF | σ_face (MPa) | 164.8835943 | 164.8835943 | 1.72E-016 | 1E-009 | **PASS** |  |
| W122-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 792 |
| W122-VRd | L 3.2, h 0.7, Ø16@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 757.2583852 | 757.2583852 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6328 Pass |
| W123-sA | L 3.2, h 0.7, Ø16@100, N 2000, H 150: σ_A (MPa) | 55.39430522 | 55.39430522 | 0.00E+000 | 1E-009 | **PASS** |  |
| W123-sF | σ_face (MPa) | 175.4123677 | 175.4123677 | 1.62E-016 | 1E-009 | **PASS** |  |
| W123-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 792 |
| W123-VRd | L 3.2, h 0.7, Ø16@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 757.2583852 | 757.2583852 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6328 Pass |
| W124-sA | L 3.2, h 0.7, Ø16@100, N 2800, H 0: σ_A (MPa) | 69.50071528 | 69.50071528 | 2.04E-016 | 1E-009 | **PASS** |  |
| W124-sF | σ_face (MPa) | 230.9526265 | 230.9526265 | 1.23E-016 | 1E-009 | **PASS** |  |
| W124-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 792 |
| W124-VRd | L 3.2, h 0.7, Ø16@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 757.2583852 | 757.2583852 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8863 Pass |
| W125-sA | L 3.2, h 0.7, Ø16@100, N 2800, H 150: σ_A (MPa) | 75.2764995 | 75.2764995 | 0.00E+000 | 1E-009 | **PASS** |  |
| W125-sF | σ_face (MPa) | 241.4813998 | 241.4813998 | 0.00E+000 | 1E-009 | **PASS** |  |
| W125-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 792 |
| W125-VRd | L 3.2, h 0.7, Ø16@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 757.2583852 | 757.2583852 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8863 Pass |
| W126-sA | L 3.2, h 0.7, Ø16@125, N 1200, H 0: σ_A (MPa) | 36.66047599 | 36.66047599 | 5.81E-016 | 1E-009 | **PASS** |  |
| W126-sF | σ_face (MPa) | 121.8236846 | 121.8236846 | 2.33E-016 | 1E-009 | **PASS** |  |
| W126-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 792 |
| W126-VRd | L 3.2, h 0.7, Ø16@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 757.2583852 | 757.2583852 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3792 Pass |
| W127-sA | L 3.2, h 0.7, Ø16@125, N 1200, H 150: σ_A (MPa) | 43.82244843 | 43.82244843 | 4.86E-016 | 1E-009 | **PASS** |  |
| W127-sF | σ_face (MPa) | 134.8793635 | 134.8793635 | 0.00E+000 | 1E-009 | **PASS** |  |
| W127-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 792 |
| W127-VRd | L 3.2, h 0.7, Ø16@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 757.2583852 | 757.2583852 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3792 Pass |
| W128-sA | L 3.2, h 0.7, Ø16@125, N 2000, H 0: σ_A (MPa) | 61.17226971 | 61.17226971 | 0.00E+000 | 1E-009 | **PASS** |  |
| W128-sF | σ_face (MPa) | 203.2769922 | 203.2769922 | 0.00E+000 | 1E-009 | **PASS** |  |
| W128-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 792 |
| W128-VRd | L 3.2, h 0.7, Ø16@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 757.2583852 | 757.2583852 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6328 Pass |
| W129-sA | L 3.2, h 0.7, Ø16@125, N 2000, H 150: σ_A (MPa) | 68.33424215 | 68.33424215 | 0.00E+000 | 1E-009 | **PASS** |  |
| W129-sF | σ_face (MPa) | 216.3326711 | 216.3326711 | 0.00E+000 | 1E-009 | **PASS** |  |
| W129-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 792 |
| W129-VRd | L 3.2, h 0.7, Ø16@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 757.2583852 | 757.2583852 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6328 Pass |
| W130-sA | L 3.2, h 0.7, Ø16@125, N 2800, H 0: σ_A (MPa) | 85.68406343 | 85.68406343 | 1.66E-016 | 1E-009 | **PASS** |  |
| W130-sF | σ_face (MPa) | 284.7302997 | 284.7302997 | 2.00E-016 | 1E-009 | **PASS** |  |
| W130-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 792 |
| W130-VRd | L 3.2, h 0.7, Ø16@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 757.2583852 | 757.2583852 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8863 Pass |
| W131-sA | L 3.2, h 0.7, Ø16@125, N 2800, H 150: σ_A (MPa) | 92.84603586 | 92.84603586 | 3.06E-016 | 1E-009 | **PASS** |  |
| W131-sF | σ_face (MPa) | 297.7859787 | 297.7859787 | 1.91E-016 | 1E-009 | **PASS** |  |
| W131-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 708 mm, need 792 |
| W131-VRd | L 3.2, h 0.7, Ø16@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 757.2583852 | 757.2583852 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8863 Pass |
| W132-sA | L 3.2, h 0.7, Ø20@100, N 1200, H 0: σ_A (MPa) | 19.46026583 | 19.46026583 | 1.10E-015 | 1E-009 | **PASS** |  |
| W132-sF | σ_face (MPa) | 64.33145729 | 64.33145729 | 0.00E+000 | 1E-009 | **PASS** |  |
| W132-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 830 |
| W132-VRd | L 3.2, h 0.7, Ø20@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 755.5086344 | 755.5086344 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3811 Pass |
| W133-sA | L 3.2, h 0.7, Ø20@100, N 1200, H 150: σ_A (MPa) | 23.16639404 | 23.16639404 | 9.20E-016 | 1E-009 | **PASS** |  |
| W133-sF | σ_face (MPa) | 71.06987222 | 71.06987222 | 0.00E+000 | 1E-009 | **PASS** |  |
| W133-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 830 |
| W133-VRd | L 3.2, h 0.7, Ø20@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 755.5086344 | 755.5086344 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3811 Pass |
| W134-sA | L 3.2, h 0.7, Ø20@100, N 2000, H 0: σ_A (MPa) | 32.47171778 | 32.47171778 | 2.19E-016 | 1E-009 | **PASS** |  |
| W134-sF | σ_face (MPa) | 107.3445216 | 107.3445216 | 2.65E-016 | 1E-009 | **PASS** |  |
| W134-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 830 |
| W134-VRd | L 3.2, h 0.7, Ø20@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 755.5086344 | 755.5086344 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6359 Pass |
| W135-sA | L 3.2, h 0.7, Ø20@100, N 2000, H 150: σ_A (MPa) | 36.17784599 | 36.17784599 | 1.96E-016 | 1E-009 | **PASS** |  |
| W135-sF | σ_face (MPa) | 114.0829365 | 114.0829365 | 1.25E-016 | 1E-009 | **PASS** |  |
| W135-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 830 |
| W135-VRd | L 3.2, h 0.7, Ø20@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 755.5086344 | 755.5086344 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6359 Pass |
| W136-sA | L 3.2, h 0.7, Ø20@100, N 2800, H 0: σ_A (MPa) | 45.48316973 | 45.48316973 | 3.12E-016 | 1E-009 | **PASS** |  |
| W136-sF | σ_face (MPa) | 150.3575859 | 150.3575859 | 0.00E+000 | 1E-009 | **PASS** |  |
| W136-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 830 |
| W136-VRd | L 3.2, h 0.7, Ø20@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 755.5086344 | 755.5086344 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8907 Pass |
| W137-sA | L 3.2, h 0.7, Ø20@100, N 2800, H 150: σ_A (MPa) | 49.18929794 | 49.18929794 | 2.89E-016 | 1E-009 | **PASS** |  |
| W137-sF | σ_face (MPa) | 157.0960008 | 157.0960008 | 0.00E+000 | 1E-009 | **PASS** |  |
| W137-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 830 |
| W137-VRd | L 3.2, h 0.7, Ø20@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 755.5086344 | 755.5086344 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8907 Pass |
| W138-sA | L 3.2, h 0.7, Ø20@125, N 1200, H 0: σ_A (MPa) | 23.96267918 | 23.96267918 | 1.04E-015 | 1E-009 | **PASS** |  |
| W138-sF | σ_face (MPa) | 79.21546836 | 79.21546836 | 0.00E+000 | 1E-009 | **PASS** |  |
| W138-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 830 |
| W138-VRd | L 3.2, h 0.7, Ø20@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 755.5086344 | 755.5086344 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3811 Pass |
| W139-sA | L 3.2, h 0.7, Ø20@125, N 1200, H 150: σ_A (MPa) | 28.55827816 | 28.55827816 | 9.95E-016 | 1E-009 | **PASS** |  |
| W139-sF | σ_face (MPa) | 87.57110287 | 87.57110287 | 0.00E+000 | 1E-009 | **PASS** |  |
| W139-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 830 |
| W139-VRd | L 3.2, h 0.7, Ø20@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 755.5086344 | 755.5086344 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3811 Pass |
| W140-sA | L 3.2, h 0.7, Ø20@125, N 2000, H 0: σ_A (MPa) | 39.98451831 | 39.98451831 | 7.11E-016 | 1E-009 | **PASS** |  |
| W140-sF | σ_face (MPa) | 132.1802258 | 132.1802258 | 0.00E+000 | 1E-009 | **PASS** |  |
| W140-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 830 |
| W140-VRd | L 3.2, h 0.7, Ø20@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 755.5086344 | 755.5086344 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6359 Pass |
| W141-sA | L 3.2, h 0.7, Ø20@125, N 2000, H 150: σ_A (MPa) | 44.5801173 | 44.5801173 | 4.78E-016 | 1E-009 | **PASS** |  |
| W141-sF | σ_face (MPa) | 140.5358603 | 140.5358603 | 2.02E-016 | 1E-009 | **PASS** |  |
| W141-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 830 |
| W141-VRd | L 3.2, h 0.7, Ø20@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 755.5086344 | 755.5086344 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6359 Pass |
| W142-sA | L 3.2, h 0.7, Ø20@125, N 2800, H 0: σ_A (MPa) | 56.00635745 | 56.00635745 | 2.54E-016 | 1E-009 | **PASS** |  |
| W142-sF | σ_face (MPa) | 185.1449833 | 185.1449833 | 1.54E-016 | 1E-009 | **PASS** |  |
| W142-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 830 |
| W142-VRd | L 3.2, h 0.7, Ø20@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 755.5086344 | 755.5086344 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8907 Pass |
| W143-sA | L 3.2, h 0.7, Ø20@125, N 2800, H 150: σ_A (MPa) | 60.60195643 | 60.60195643 | 2.34E-016 | 1E-009 | **PASS** |  |
| W143-sF | σ_face (MPa) | 193.5006178 | 193.5006178 | 0.00E+000 | 1E-009 | **PASS** |  |
| W143-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 710 mm, need 830 |
| W143-VRd | L 3.2, h 0.7, Ø20@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 755.5086344 | 755.5086344 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8907 Pass |
| W144-sA | L 3.4, h 0.5, Ø16@100, N 1200, H 0: σ_A (MPa) | 75.25403934 | 75.25403934 | 1.89E-016 | 1E-009 | **PASS** |  |
| W144-sF | σ_face (MPa) | 148.4464543 | 148.4464543 | 1.91E-016 | 1E-009 | **PASS** |  |
| W144-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 592 |
| W144-VRd | L 3.4, h 0.5, Ø16@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 706.1456362 | 706.1456362 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.5322 Pass |
| W145-sA | L 3.4, h 0.5, Ø16@100, N 1200, H 150: σ_A (MPa) | 82.35537119 | 82.35537119 | 3.45E-016 | 1E-009 | **PASS** |  |
| W145-sF | σ_face (MPa) | 158.420235 | 158.420235 | 3.59E-016 | 1E-009 | **PASS** |  |
| W145-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 592 |
| W145-VRd | L 3.4, h 0.5, Ø16@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 706.1456362 | 706.1456362 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.5322 Pass |
| W146-sA | L 3.4, h 0.5, Ø16@100, N 2000, H 0: σ_A (MPa) | 125.5701206 | 125.5701206 | 2.26E-016 | 1E-009 | **PASS** |  |
| W146-sF | σ_face (MPa) | 247.7001811 | 247.7001811 | 2.29E-016 | 1E-009 | **PASS** |  |
| W146-l1 | l_bd,B1 (mm) | 194.2984428 | 194.2984428 | 2.93E-016 | 1E-009 | **PASS** | l_avail 1008 mm, need 626.3 |
| W146-VRd | L 3.4, h 0.5, Ø16@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 706.1456362 | 706.1456362 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8881 Pass |
| W147-sA | L 3.4, h 0.5, Ø16@100, N 2000, H 150: σ_A (MPa) | 132.6714524 | 132.6714524 | 2.14E-016 | 1E-009 | **PASS** |  |
| W147-sF | σ_face (MPa) | 257.6739618 | 257.6739618 | 4.41E-016 | 1E-009 | **PASS** |  |
| W147-l1 | l_bd,B1 (mm) | 205.2865482 | 205.2865482 | 2.77E-016 | 1E-009 | **PASS** | l_avail 1008 mm, need 637.3 |
| W147-VRd | L 3.4, h 0.5, Ø16@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 706.1456362 | 706.1456362 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8881 Pass |
| W148-sA | L 3.4, h 0.5, Ø16@100, N 2800, H 0: σ_A (MPa) | 175.8862018 | 175.8862018 | 3.23E-016 | 1E-009 | **PASS** |  |
| W148-sF | σ_face (MPa) | 346.9539078 | 346.9539078 | 0.00E+000 | 1E-009 | **PASS** |  |
| W148-l1 | l_bd,B1 (mm) | 272.1540361 | 272.1540361 | 2.09E-016 | 1E-009 | **PASS** | l_avail 1008 mm, need 704.2 |
| W148-VRd | L 3.4, h 0.5, Ø16@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 706.1456362 | 706.1456362 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.2440 Fail |
| W149-sA | L 3.4, h 0.5, Ø16@100, N 2800, H 150: σ_A (MPa) | 182.9875337 | 182.9875337 | 1.55E-016 | 1E-009 | **PASS** |  |
| W149-sF | σ_face (MPa) | 356.9276885 | 356.9276885 | 1.59E-016 | 1E-009 | **PASS** |  |
| W149-l1 | l_bd,B1 (mm) | 283.1421415 | 283.1421415 | 2.01E-016 | 1E-009 | **PASS** | l_avail 1008 mm, need 715.1 |
| W149-VRd | L 3.4, h 0.5, Ø16@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 706.1456362 | 706.1456362 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.2440 Fail |
| W150-sA | L 3.4, h 0.5, Ø16@125, N 1200, H 0: σ_A (MPa) | 91.3940494 | 91.3940494 | 4.66E-016 | 1E-009 | **PASS** |  |
| W150-sF | σ_face (MPa) | 180.2843103 | 180.2843103 | 4.73E-016 | 1E-009 | **PASS** |  |
| W150-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 592 |
| W150-VRd | L 3.4, h 0.5, Ø16@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 660.4565036 | 660.4565036 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.5691 Pass |
| W151-sA | L 3.4, h 0.5, Ø16@125, N 1200, H 150: σ_A (MPa) | 100.073455 | 100.073455 | 1.42E-016 | 1E-009 | **PASS** |  |
| W151-sF | σ_face (MPa) | 192.4744867 | 192.4744867 | 4.43E-016 | 1E-009 | **PASS** |  |
| W151-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 592 |
| W151-VRd | L 3.4, h 0.5, Ø16@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 660.4565036 | 660.4565036 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.5691 Pass |
| W152-sA | L 3.4, h 0.5, Ø16@125, N 2000, H 0: σ_A (MPa) | 152.5016053 | 152.5016053 | 1.86E-016 | 1E-009 | **PASS** |  |
| W152-sF | σ_face (MPa) | 300.8253482 | 300.8253482 | 3.78E-016 | 1E-009 | **PASS** |  |
| W152-l1 | l_bd,B1 (mm) | 235.9703431 | 235.9703431 | 2.41E-016 | 1E-009 | **PASS** | l_avail 1008 mm, need 668 |
| W152-VRd | L 3.4, h 0.5, Ø16@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 660.4565036 | 660.4565036 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.9495 Pass |
| W153-sA | L 3.4, h 0.5, Ø16@125, N 2000, H 150: σ_A (MPa) | 161.1810109 | 161.1810109 | 0.00E+000 | 1E-009 | **PASS** |  |
| W153-sF | σ_face (MPa) | 313.0155246 | 313.0155246 | 3.63E-016 | 1E-009 | **PASS** |  |
| W153-l1 | l_bd,B1 (mm) | 249.4002497 | 249.4002497 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 681.4 |
| W153-VRd | L 3.4, h 0.5, Ø16@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 660.4565036 | 660.4565036 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.9495 Pass |
| W168-sA | L 3.4, h 0.6, Ø16@100, N 1200, H 0: σ_A (MPa) | 49.87106262 | 49.87106262 | 7.12E-016 | 1E-009 | **PASS** |  |
| W168-sF | σ_face (MPa) | 119.7513521 | 119.7513521 | 1.19E-016 | 1E-009 | **PASS** |  |
| W168-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 692 |
| W168-VRd | L 3.4, h 0.6, Ø16@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 778.816556 | 778.816556 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4374 Pass |
| W169-sA | L 3.4, h 0.6, Ø16@100, N 1200, H 150: σ_A (MPa) | 56.30747576 | 56.30747576 | 5.05E-016 | 1E-009 | **PASS** |  |
| W169-sF | σ_face (MPa) | 129.7251327 | 129.7251327 | 2.19E-016 | 1E-009 | **PASS** |  |
| W169-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 692 |
| W169-VRd | L 3.4, h 0.6, Ø16@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 778.816556 | 778.816556 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4374 Pass |
| W170-sA | L 3.4, h 0.6, Ø16@100, N 2000, H 0: σ_A (MPa) | 83.21567058 | 83.21567058 | 1.71E-016 | 1E-009 | **PASS** |  |
| W170-sF | σ_face (MPa) | 199.8190642 | 199.8190642 | 2.84E-016 | 1E-009 | **PASS** |  |
| W170-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 692 |
| W170-VRd | L 3.4, h 0.6, Ø16@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 778.816556 | 778.816556 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7298 Pass |
| W171-sA | L 3.4, h 0.6, Ø16@100, N 2000, H 150: σ_A (MPa) | 89.65208372 | 89.65208372 | 1.59E-016 | 1E-009 | **PASS** |  |
| W171-sF | σ_face (MPa) | 209.7928449 | 209.7928449 | 2.71E-016 | 1E-009 | **PASS** |  |
| W171-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 692 |
| W171-VRd | L 3.4, h 0.6, Ø16@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 778.816556 | 778.816556 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7298 Pass |
| W172-sA | L 3.4, h 0.6, Ø16@100, N 2800, H 0: σ_A (MPa) | 116.5602785 | 116.5602785 | 0.00E+000 | 1E-009 | **PASS** |  |
| W172-sF | σ_face (MPa) | 279.8867763 | 279.8867763 | 0.00E+000 | 1E-009 | **PASS** |  |
| W172-l1 | l_bd,B1 (mm) | 180.3572419 | 180.3572419 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 712.4 |
| W172-VRd | L 3.4, h 0.6, Ø16@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 778.816556 | 778.816556 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.0223 Fail |
| W173-sA | L 3.4, h 0.6, Ø16@100, N 2800, H 150: σ_A (MPa) | 122.9966917 | 122.9966917 | 0.00E+000 | 1E-009 | **PASS** |  |
| W173-sF | σ_face (MPa) | 289.860557 | 289.860557 | 0.00E+000 | 1E-009 | **PASS** |  |
| W173-l1 | l_bd,B1 (mm) | 190.3164985 | 190.3164985 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 722.3 |
| W173-VRd | L 3.4, h 0.6, Ø16@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 778.816556 | 778.816556 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.0223 Fail |
| W174-sA | L 3.4, h 0.6, Ø16@125, N 1200, H 0: σ_A (MPa) | 60.5993077 | 60.5993077 | 7.04E-016 | 1E-009 | **PASS** |  |
| W174-sF | σ_face (MPa) | 145.5122199 | 145.5122199 | 3.91E-016 | 1E-009 | **PASS** |  |
| W174-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 692 |
| W174-VRd | L 3.4, h 0.6, Ø16@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 728.4254594 | 728.4254594 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4677 Pass |
| W175-sA | L 3.4, h 0.6, Ø16@125, N 1200, H 150: σ_A (MPa) | 68.46603487 | 68.46603487 | 6.23E-016 | 1E-009 | **PASS** |  |
| W175-sF | σ_face (MPa) | 157.7023963 | 157.7023963 | 3.60E-016 | 1E-009 | **PASS** |  |
| W175-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 692 |
| W175-VRd | L 3.4, h 0.6, Ø16@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 728.4254594 | 728.4254594 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4677 Pass |
| W176-sA | L 3.4, h 0.6, Ø16@125, N 2000, H 0: σ_A (MPa) | 101.1169957 | 101.1169957 | 0.00E+000 | 1E-009 | **PASS** |  |
| W176-sF | σ_face (MPa) | 242.8040695 | 242.8040695 | 2.34E-016 | 1E-009 | **PASS** |  |
| W176-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 692 |
| W176-VRd | L 3.4, h 0.6, Ø16@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 728.4254594 | 728.4254594 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7803 Pass |
| W177-sA | L 3.4, h 0.6, Ø16@125, N 2000, H 150: σ_A (MPa) | 108.9837229 | 108.9837229 | 0.00E+000 | 1E-009 | **PASS** |  |
| W177-sF | σ_face (MPa) | 254.9942459 | 254.9942459 | 1.11E-016 | 1E-009 | **PASS** |  |
| W177-l1 | l_bd,B1 (mm) | 168.6338084 | 168.6338084 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 700.6 |
| W177-VRd | L 3.4, h 0.6, Ø16@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 728.4254594 | 728.4254594 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7803 Pass |
| W178-sA | L 3.4, h 0.6, Ø16@125, N 2800, H 0: σ_A (MPa) | 141.6346838 | 141.6346838 | 2.01E-016 | 1E-009 | **PASS** |  |
| W178-sF | σ_face (MPa) | 340.0959191 | 340.0959191 | 1.67E-016 | 1E-009 | **PASS** |  |
| W178-l1 | l_bd,B1 (mm) | 219.155627 | 219.155627 | 2.59E-016 | 1E-009 | **PASS** | l_avail 908 mm, need 751.2 |
| W178-VRd | L 3.4, h 0.6, Ø16@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 728.4254594 | 728.4254594 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.0930 Fail |
| W179-sA | L 3.4, h 0.6, Ø16@125, N 2800, H 150: σ_A (MPa) | 149.501411 | 149.501411 | 0.00E+000 | 1E-009 | **PASS** |  |
| W179-sF | σ_face (MPa) | 352.2860955 | 352.2860955 | 0.00E+000 | 1E-009 | **PASS** |  |
| W179-l1 | l_bd,B1 (mm) | 231.3280517 | 231.3280517 | 0.00E+000 | 1E-009 | **PASS** | l_avail 908 mm, need 763.3 |
| W179-VRd | L 3.4, h 0.6, Ø16@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 728.4254594 | 728.4254594 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.0930 Fail |
| W180-sA | L 3.4, h 0.6, Ø20@100, N 1200, H 0: σ_A (MPa) | 32.65599409 | 32.65599409 | 6.53E-016 | 1E-009 | **PASS** |  |
| W180-sF | σ_face (MPa) | 78.09117515 | 78.09117515 | 3.64E-016 | 1E-009 | **PASS** |  |
| W180-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 910 mm, need 730 |
| W180-VRd | L 3.4, h 0.6, Ø20@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 902.1160146 | 902.1160146 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3784 Pass |
| W181-sA | L 3.4, h 0.6, Ø20@100, N 1200, H 150: σ_A (MPa) | 36.78380946 | 36.78380946 | 1.93E-016 | 1E-009 | **PASS** |  |
| W181-sF | σ_face (MPa) | 84.4743948 | 84.4743948 | 3.36E-016 | 1E-009 | **PASS** |  |
| W181-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 910 mm, need 730 |
| W181-VRd | L 3.4, h 0.6, Ø20@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 902.1160146 | 902.1160146 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3784 Pass |
| W182-sA | L 3.4, h 0.6, Ø20@100, N 2000, H 0: σ_A (MPa) | 54.49032573 | 54.49032573 | 5.22E-016 | 1E-009 | **PASS** |  |
| W182-sF | σ_face (MPa) | 130.3042118 | 130.3042118 | 2.18E-016 | 1E-009 | **PASS** |  |
| W182-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 910 mm, need 730 |
| W182-VRd | L 3.4, h 0.6, Ø20@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 902.1160146 | 902.1160146 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6314 Pass |
| W183-sA | L 3.4, h 0.6, Ø20@100, N 2000, H 150: σ_A (MPa) | 58.6181411 | 58.6181411 | 3.64E-016 | 1E-009 | **PASS** |  |
| W183-sF | σ_face (MPa) | 136.6874314 | 136.6874314 | 2.08E-016 | 1E-009 | **PASS** |  |
| W183-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 910 mm, need 730 |
| W183-VRd | L 3.4, h 0.6, Ø20@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 902.1160146 | 902.1160146 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6314 Pass |
| W184-sA | L 3.4, h 0.6, Ø20@100, N 2800, H 0: σ_A (MPa) | 76.32465736 | 76.32465736 | 3.72E-016 | 1E-009 | **PASS** |  |
| W184-sF | σ_face (MPa) | 182.5172485 | 182.5172485 | 1.56E-016 | 1E-009 | **PASS** |  |
| W184-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 910 mm, need 730 |
| W184-VRd | L 3.4, h 0.6, Ø20@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 902.1160146 | 902.1160146 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8844 Pass |
| W185-sA | L 3.4, h 0.6, Ø20@100, N 2800, H 150: σ_A (MPa) | 80.45247273 | 80.45247273 | 5.30E-016 | 1E-009 | **PASS** |  |
| W185-sF | σ_face (MPa) | 188.9004681 | 188.9004681 | 0.00E+000 | 1E-009 | **PASS** |  |
| W185-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 910 mm, need 730 |
| W185-VRd | L 3.4, h 0.6, Ø20@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 902.1160146 | 902.1160146 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8844 Pass |
| W186-sA | L 3.4, h 0.6, Ø20@125, N 1200, H 0: σ_A (MPa) | 39.633663 | 39.633663 | 1.79E-016 | 1E-009 | **PASS** |  |
| W186-sF | σ_face (MPa) | 94.77706637 | 94.77706637 | 6.00E-016 | 1E-009 | **PASS** |  |
| W186-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 910 mm, need 730 |
| W186-VRd | L 3.4, h 0.6, Ø20@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 843.7471795 | 843.7471795 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4046 Pass |
| W187-sA | L 3.4, h 0.6, Ø20@125, N 1200, H 150: σ_A (MPa) | 44.67877067 | 44.67877067 | 1.59E-016 | 1E-009 | **PASS** |  |
| W187-sF | σ_face (MPa) | 102.5787793 | 102.5787793 | 4.16E-016 | 1E-009 | **PASS** |  |
| W187-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 910 mm, need 730 |
| W187-VRd | L 3.4, h 0.6, Ø20@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 843.7471795 | 843.7471795 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4046 Pass |
| W188-sA | L 3.4, h 0.6, Ø20@125, N 2000, H 0: σ_A (MPa) | 66.13337817 | 66.13337817 | 2.15E-016 | 1E-009 | **PASS** |  |
| W188-sF | σ_face (MPa) | 158.1465627 | 158.1465627 | 0.00E+000 | 1E-009 | **PASS** |  |
| W188-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 910 mm, need 730 |
| W188-VRd | L 3.4, h 0.6, Ø20@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 843.7471795 | 843.7471795 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6751 Pass |
| W189-sA | L 3.4, h 0.6, Ø20@125, N 2000, H 150: σ_A (MPa) | 71.17848584 | 71.17848584 | 2.00E-016 | 1E-009 | **PASS** |  |
| W189-sF | σ_face (MPa) | 165.9482756 | 165.9482756 | 0.00E+000 | 1E-009 | **PASS** |  |
| W189-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 910 mm, need 730 |
| W189-VRd | L 3.4, h 0.6, Ø20@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 843.7471795 | 843.7471795 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6751 Pass |
| W190-sA | L 3.4, h 0.6, Ø20@125, N 2800, H 0: σ_A (MPa) | 92.63309334 | 92.63309334 | 3.07E-016 | 1E-009 | **PASS** |  |
| W190-sF | σ_face (MPa) | 221.5160591 | 221.5160591 | 3.85E-016 | 1E-009 | **PASS** |  |
| W190-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 910 mm, need 730 |
| W190-VRd | L 3.4, h 0.6, Ø20@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 843.7471795 | 843.7471795 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.9456 Pass |
| W191-sA | L 3.4, h 0.6, Ø20@125, N 2800, H 150: σ_A (MPa) | 97.67820101 | 97.67820101 | 1.45E-016 | 1E-009 | **PASS** |  |
| W191-sF | σ_face (MPa) | 229.317772 | 229.317772 | 3.72E-016 | 1E-009 | **PASS** |  |
| W191-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 910 mm, need 730 |
| W191-VRd | L 3.4, h 0.6, Ø20@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 843.7471795 | 843.7471795 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.9456 Pass |
| W192-sA | L 3.4, h 0.7, Ø16@100, N 1200, H 0: σ_A (MPa) | 33.58507492 | 33.58507492 | 2.12E-016 | 1E-009 | **PASS** |  |
| W192-sF | σ_face (MPa) | 100.297334 | 100.297334 | 1.42E-016 | 1E-009 | **PASS** |  |
| W192-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 792 |
| W192-VRd | L 3.4, h 0.7, Ø16@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 846.1859924 | 846.1859924 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3610 Pass |
| W193-sA | L 3.4, h 0.7, Ø16@100, N 1200, H 150: σ_A (MPa) | 39.35656935 | 39.35656935 | 1.81E-016 | 1E-009 | **PASS** |  |
| W193-sF | σ_face (MPa) | 110.2711147 | 110.2711147 | 0.00E+000 | 1E-009 | **PASS** |  |
| W193-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 792 |
| W193-VRd | L 3.4, h 0.7, Ø16@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 846.1859924 | 846.1859924 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3610 Pass |
| W194-sA | L 3.4, h 0.7, Ø16@100, N 2000, H 0: σ_A (MPa) | 56.0406052 | 56.0406052 | 2.54E-016 | 1E-009 | **PASS** |  |
| W194-sF | σ_face (MPa) | 167.3577716 | 167.3577716 | 1.70E-016 | 1E-009 | **PASS** |  |
| W194-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 792 |
| W194-VRd | L 3.4, h 0.7, Ø16@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 846.1859924 | 846.1859924 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6023 Pass |
| W195-sA | L 3.4, h 0.7, Ø16@100, N 2000, H 150: σ_A (MPa) | 61.81209963 | 61.81209963 | 3.45E-016 | 1E-009 | **PASS** |  |
| W195-sF | σ_face (MPa) | 177.3315523 | 177.3315523 | 1.60E-016 | 1E-009 | **PASS** |  |
| W195-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 792 |
| W195-VRd | L 3.4, h 0.7, Ø16@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 846.1859924 | 846.1859924 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6023 Pass |
| W196-sA | L 3.4, h 0.7, Ø16@100, N 2800, H 0: σ_A (MPa) | 78.49613547 | 78.49613547 | 1.81E-016 | 1E-009 | **PASS** |  |
| W196-sF | σ_face (MPa) | 234.4182092 | 234.4182092 | 0.00E+000 | 1E-009 | **PASS** |  |
| W196-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 792 |
| W196-VRd | L 3.4, h 0.7, Ø16@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 846.1859924 | 846.1859924 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8437 Pass |
| W197-sA | L 3.4, h 0.7, Ø16@100, N 2800, H 150: σ_A (MPa) | 84.2676299 | 84.2676299 | 3.37E-016 | 1E-009 | **PASS** |  |
| W197-sF | σ_face (MPa) | 244.3919898 | 244.3919898 | 0.00E+000 | 1E-009 | **PASS** |  |
| W197-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 792 |
| W197-VRd | L 3.4, h 0.7, Ø16@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 846.1859924 | 846.1859924 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8437 Pass |
| W198-sA | L 3.4, h 0.7, Ø16@125, N 1200, H 0: σ_A (MPa) | 40.82676958 | 40.82676958 | 5.22E-016 | 1E-009 | **PASS** |  |
| W198-sF | σ_face (MPa) | 121.9236865 | 121.9236865 | 1.17E-016 | 1E-009 | **PASS** |  |
| W198-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 792 |
| W198-VRd | L 3.4, h 0.7, Ø16@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass] | 804.5870343 | 804.5870343 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3796 Pass |
| W199-sA | L 3.4, h 0.7, Ø16@125, N 1200, H 150: σ_A (MPa) | 47.88081832 | 47.88081832 | 4.45E-016 | 1E-009 | **PASS** |  |
| W199-sF | σ_face (MPa) | 134.1138629 | 134.1138629 | 2.12E-016 | 1E-009 | **PASS** |  |
| W199-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 792 |
| W199-VRd | L 3.4, h 0.7, Ø16@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass] | 804.5870343 | 804.5870343 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3796 Pass |
| W200-sA | L 3.4, h 0.7, Ø16@125, N 2000, H 0: σ_A (MPa) | 68.12421531 | 68.12421531 | 2.09E-016 | 1E-009 | **PASS** |  |
| W200-sF | σ_face (MPa) | 203.4438569 | 203.4438569 | 1.40E-016 | 1E-009 | **PASS** |  |
| W200-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 792 |
| W200-VRd | L 3.4, h 0.7, Ø16@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass] | 804.5870343 | 804.5870343 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6335 Pass |
| W201-sA | L 3.4, h 0.7, Ø16@125, N 2000, H 150: σ_A (MPa) | 75.17826406 | 75.17826406 | 1.89E-016 | 1E-009 | **PASS** |  |
| W201-sF | σ_face (MPa) | 215.6340333 | 215.6340333 | 1.32E-016 | 1E-009 | **PASS** |  |
| W201-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 792 |
| W201-VRd | L 3.4, h 0.7, Ø16@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass] | 804.5870343 | 804.5870343 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6335 Pass |
| W202-sA | L 3.4, h 0.7, Ø16@125, N 2800, H 0: σ_A (MPa) | 95.42166105 | 95.42166105 | 4.47E-016 | 1E-009 | **PASS** |  |
| W202-sF | σ_face (MPa) | 284.9640274 | 284.9640274 | 1.99E-016 | 1E-009 | **PASS** |  |
| W202-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 792 |
| W202-VRd | L 3.4, h 0.7, Ø16@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass] | 804.5870343 | 804.5870343 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8873 Pass |
| W203-sA | L 3.4, h 0.7, Ø16@125, N 2800, H 150: σ_A (MPa) | 102.4757098 | 102.4757098 | 4.16E-016 | 1E-009 | **PASS** |  |
| W203-sF | σ_face (MPa) | 297.1542038 | 297.1542038 | 1.91E-016 | 1E-009 | **PASS** |  |
| W203-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 808 mm, need 792 |
| W203-VRd | L 3.4, h 0.7, Ø16@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass] | 804.5870343 | 804.5870343 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8873 Pass |
| W204-sA | L 3.4, h 0.7, Ø20@100, N 1200, H 0: σ_A (MPa) | 21.96608165 | 21.96608165 | 1.46E-015 | 1E-009 | **PASS** |  |
| W204-sF | σ_face (MPa) | 65.29750788 | 65.29750788 | 2.18E-016 | 1E-009 | **PASS** |  |
| W204-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 830 |
| W204-VRd | L 3.4, h 0.7, Ø20@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 802.7279241 | 802.7279241 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3814 Pass |
| W205-sA | L 3.4, h 0.7, Ø20@100, N 1200, H 150: σ_A (MPa) | 25.66834904 | 25.66834904 | 1.11E-015 | 1E-009 | **PASS** |  |
| W205-sF | σ_face (MPa) | 71.68072752 | 71.68072752 | 1.98E-016 | 1E-009 | **PASS** |  |
| W205-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 830 |
| W205-VRd | L 3.4, h 0.7, Ø20@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 802.7279241 | 802.7279241 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3814 Pass |
| W206-sA | L 3.4, h 0.7, Ø20@100, N 2000, H 0: σ_A (MPa) | 36.65296303 | 36.65296303 | 1.36E-015 | 1E-009 | **PASS** |  |
| W206-sF | σ_face (MPa) | 108.9564894 | 108.9564894 | 2.61E-016 | 1E-009 | **PASS** |  |
| W206-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 830 |
| W206-VRd | L 3.4, h 0.7, Ø20@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 802.7279241 | 802.7279241 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6364 Pass |
| W207-sA | L 3.4, h 0.7, Ø20@100, N 2000, H 150: σ_A (MPa) | 40.35523042 | 40.35523042 | 1.23E-015 | 1E-009 | **PASS** |  |
| W207-sF | σ_face (MPa) | 115.339709 | 115.339709 | 2.46E-016 | 1E-009 | **PASS** |  |
| W207-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 830 |
| W207-VRd | L 3.4, h 0.7, Ø20@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 802.7279241 | 802.7279241 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6364 Pass |
| W208-sA | L 3.4, h 0.7, Ø20@100, N 2800, H 0: σ_A (MPa) | 51.33984441 | 51.33984441 | 1.11E-015 | 1E-009 | **PASS** |  |
| W208-sF | σ_face (MPa) | 152.6154709 | 152.6154709 | 1.86E-016 | 1E-009 | **PASS** |  |
| W208-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 830 |
| W208-VRd | L 3.4, h 0.7, Ø20@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 802.7279241 | 802.7279241 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8914 Pass |
| W209-sA | L 3.4, h 0.7, Ø20@100, N 2800, H 150: σ_A (MPa) | 55.0421118 | 55.0421118 | 1.03E-015 | 1E-009 | **PASS** |  |
| W209-sF | σ_face (MPa) | 158.9986905 | 158.9986905 | 3.58E-016 | 1E-009 | **PASS** |  |
| W209-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 830 |
| W209-VRd | L 3.4, h 0.7, Ø20@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 802.7279241 | 802.7279241 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8914 Pass |
| W210-sA | L 3.4, h 0.7, Ø20@125, N 1200, H 0: σ_A (MPa) | 26.67232557 | 26.67232557 | 1.73E-015 | 1E-009 | **PASS** |  |
| W210-sF | σ_face (MPa) | 79.28753143 | 79.28753143 | 5.38E-016 | 1E-009 | **PASS** |  |
| W210-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 830 |
| W210-VRd | L 3.4, h 0.7, Ø20@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 802.7279241 | 802.7279241 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3814 Pass |
| W211-sA | L 3.4, h 0.7, Ø20@125, N 1200, H 150: σ_A (MPa) | 31.19731905 | 31.19731905 | 1.37E-015 | 1E-009 | **PASS** |  |
| W211-sF | σ_face (MPa) | 87.08924433 | 87.08924433 | 3.26E-016 | 1E-009 | **PASS** |  |
| W211-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 830 |
| W211-VRd | L 3.4, h 0.7, Ø20@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 802.7279241 | 802.7279241 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3814 Pass |
| W212-sA | L 3.4, h 0.7, Ø20@125, N 2000, H 0: σ_A (MPa) | 44.5058786 | 44.5058786 | 1.76E-015 | 1E-009 | **PASS** |  |
| W212-sF | σ_face (MPa) | 132.3004715 | 132.3004715 | 4.30E-016 | 1E-009 | **PASS** |  |
| W212-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 830 |
| W212-VRd | L 3.4, h 0.7, Ø20@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 802.7279241 | 802.7279241 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6364 Pass |
| W213-sA | L 3.4, h 0.7, Ø20@125, N 2000, H 150: σ_A (MPa) | 49.03087208 | 49.03087208 | 1.59E-015 | 1E-009 | **PASS** |  |
| W213-sF | σ_face (MPa) | 140.1021843 | 140.1021843 | 4.06E-016 | 1E-009 | **PASS** |  |
| W213-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 830 |
| W213-VRd | L 3.4, h 0.7, Ø20@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 802.7279241 | 802.7279241 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6364 Pass |
| W214-sA | L 3.4, h 0.7, Ø20@125, N 2800, H 0: σ_A (MPa) | 62.33943162 | 62.33943162 | 1.60E-015 | 1E-009 | **PASS** |  |
| W214-sF | σ_face (MPa) | 185.3134115 | 185.3134115 | 4.60E-016 | 1E-009 | **PASS** |  |
| W214-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 830 |
| W214-VRd | L 3.4, h 0.7, Ø20@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 802.7279241 | 802.7279241 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8914 Pass |
| W215-sA | L 3.4, h 0.7, Ø20@125, N 2800, H 150: σ_A (MPa) | 66.8644251 | 66.8644251 | 1.49E-015 | 1E-009 | **PASS** |  |
| W215-sF | σ_face (MPa) | 193.1151244 | 193.1151244 | 5.89E-016 | 1E-009 | **PASS** |  |
| W215-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 810 mm, need 830 |
| W215-VRd | L 3.4, h 0.7, Ø20@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1 False, B2 True; RC12 Pass] | 802.7279241 | 802.7279241 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8914 Pass |
| W240-sA | L 3.8, h 0.6, Ø16@100, N 1200, H 0: σ_A (MPa) | 57.94727987 | 57.94727987 | 2.45E-016 | 1E-009 | **PASS** |  |
| W240-sF | σ_face (MPa) | 122.7567018 | 122.7567018 | 0.00E+000 | 1E-009 | **PASS** |  |
| W240-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1108 mm, need 692 |
| W240-VRd | L 3.8, h 0.6, Ø16@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 871.3665607 | 871.3665607 | 1.30E-016 | 1E-009 | **PASS** | engine U 0.4221 Pass |
| W241-sA | L 3.8, h 0.6, Ø16@100, N 1200, H 150: σ_A (MPa) | 64.1448141 | 64.1448141 | 2.22E-016 | 1E-009 | **PASS** |  |
| W241-sF | σ_face (MPa) | 131.7770856 | 131.7770856 | 0.00E+000 | 1E-009 | **PASS** |  |
| W241-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1108 mm, need 692 |
| W241-VRd | L 3.8, h 0.6, Ø16@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 871.3665607 | 871.3665607 | 1.30E-016 | 1E-009 | **PASS** | engine U 0.4221 Pass |
| W242-sA | L 3.8, h 0.6, Ø16@100, N 2000, H 0: σ_A (MPa) | 96.69177874 | 96.69177874 | 0.00E+000 | 1E-009 | **PASS** |  |
| W242-sF | σ_face (MPa) | 204.83384 | 204.83384 | 0.00E+000 | 1E-009 | **PASS** |  |
| W242-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1108 mm, need 692 |
| W242-VRd | L 3.8, h 0.6, Ø16@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 871.3665607 | 871.3665607 | 1.30E-016 | 1E-009 | **PASS** | engine U 0.7043 Pass |
| W243-sA | L 3.8, h 0.6, Ø16@100, N 2000, H 150: σ_A (MPa) | 102.889313 | 102.889313 | 1.38E-016 | 1E-009 | **PASS** |  |
| W243-sF | σ_face (MPa) | 213.8542237 | 213.8542237 | 1.33E-016 | 1E-009 | **PASS** |  |
| W243-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1108 mm, need 692 |
| W243-VRd | L 3.8, h 0.6, Ø16@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 871.3665607 | 871.3665607 | 1.30E-016 | 1E-009 | **PASS** | engine U 0.7043 Pass |
| W244-sA | L 3.8, h 0.6, Ø16@100, N 2800, H 0: σ_A (MPa) | 135.4362776 | 135.4362776 | 0.00E+000 | 1E-009 | **PASS** |  |
| W244-sF | σ_face (MPa) | 286.9109782 | 286.9109782 | 0.00E+000 | 1E-009 | **PASS** |  |
| W244-l1 | l_bd,B1 (mm) | 209.5646458 | 209.5646458 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1108 mm, need 741.6 |
| W244-VRd | L 3.8, h 0.6, Ø16@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 871.3665607 | 871.3665607 | 1.30E-016 | 1E-009 | **PASS** | engine U 0.9864 Pass |
| W245-sA | L 3.8, h 0.6, Ø16@100, N 2800, H 150: σ_A (MPa) | 141.6338118 | 141.6338118 | 2.01E-016 | 1E-009 | **PASS** |  |
| W245-sF | σ_face (MPa) | 295.9313619 | 295.9313619 | 0.00E+000 | 1E-009 | **PASS** |  |
| W245-l1 | l_bd,B1 (mm) | 219.1542778 | 219.1542778 | 2.59E-016 | 1E-009 | **PASS** | l_avail 1108 mm, need 751.2 |
| W245-VRd | L 3.8, h 0.6, Ø16@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 871.3665607 | 871.3665607 | 1.30E-016 | 1E-009 | **PASS** | engine U 0.9864 Pass |
| W246-sA | L 3.8, h 0.6, Ø16@125, N 1200, H 0: σ_A (MPa) | 71.03455856 | 71.03455856 | 0.00E+000 | 1E-009 | **PASS** |  |
| W246-sF | σ_face (MPa) | 150.4810605 | 150.4810605 | 1.89E-016 | 1E-009 | **PASS** |  |
| W246-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1108 mm, need 692 |
| W246-VRd | L 3.8, h 0.6, Ø16@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 812.5324851 | 812.5324851 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4526 Pass |
| W247-sA | L 3.8, h 0.6, Ø16@125, N 1200, H 150: σ_A (MPa) | 78.67818411 | 78.67818411 | 0.00E+000 | 1E-009 | **PASS** |  |
| W247-sF | σ_face (MPa) | 161.6062004 | 161.6062004 | 1.76E-016 | 1E-009 | **PASS** |  |
| W247-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1108 mm, need 692 |
| W247-VRd | L 3.8, h 0.6, Ø16@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 812.5324851 | 812.5324851 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.4526 Pass |
| W248-sA | L 3.8, h 0.6, Ø16@125, N 2000, H 0: σ_A (MPa) | 118.529426 | 118.529426 | 1.20E-016 | 1E-009 | **PASS** |  |
| W248-sF | σ_face (MPa) | 251.0951582 | 251.0951582 | 1.13E-016 | 1E-009 | **PASS** |  |
| W248-l1 | l_bd,B1 (mm) | 183.4041632 | 183.4041632 | 1.55E-016 | 1E-009 | **PASS** | l_avail 1108 mm, need 715.4 |
| W248-VRd | L 3.8, h 0.6, Ø16@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 812.5324851 | 812.5324851 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7552 Pass |
| W249-sA | L 3.8, h 0.6, Ø16@125, N 2000, H 150: σ_A (MPa) | 126.1730515 | 126.1730515 | 1.13E-016 | 1E-009 | **PASS** |  |
| W249-sF | σ_face (MPa) | 262.2202981 | 262.2202981 | 2.17E-016 | 1E-009 | **PASS** |  |
| W249-l1 | l_bd,B1 (mm) | 195.2313761 | 195.2313761 | 1.46E-016 | 1E-009 | **PASS** | l_avail 1108 mm, need 727.2 |
| W249-VRd | L 3.8, h 0.6, Ø16@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 812.5324851 | 812.5324851 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7552 Pass |
| W250-sA | L 3.8, h 0.6, Ø16@125, N 2800, H 0: σ_A (MPa) | 166.0242934 | 166.0242934 | 3.42E-016 | 1E-009 | **PASS** |  |
| W250-sF | σ_face (MPa) | 351.7092558 | 351.7092558 | 1.62E-016 | 1E-009 | **PASS** |  |
| W250-l1 | l_bd,B1 (mm) | 256.894407 | 256.894407 | 4.43E-016 | 1E-009 | **PASS** | l_avail 1108 mm, need 788.9 |
| W250-VRd | L 3.8, h 0.6, Ø16@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 812.5324851 | 812.5324851 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.0579 Fail |
| W251-sA | L 3.8, h 0.6, Ø16@125, N 2800, H 150: σ_A (MPa) | 173.6679189 | 173.6679189 | 4.91E-016 | 1E-009 | **PASS** |  |
| W251-sF | σ_face (MPa) | 362.8343958 | 362.8343958 | 1.57E-016 | 1E-009 | **PASS** |  |
| W251-l1 | l_bd,B1 (mm) | 268.7216199 | 268.7216199 | 4.23E-016 | 1E-009 | **PASS** | l_avail 1108 mm, need 800.7 |
| W251-VRd | L 3.8, h 0.6, Ø16@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 812.5324851 | 812.5324851 | 0.00E+000 | 1E-009 | **PASS** | engine U 1.0579 Fail |
| W252-sA | L 3.8, h 0.6, Ø20@100, N 1200, H 0: σ_A (MPa) | 37.91832007 | 37.91832007 | 5.62E-016 | 1E-009 | **PASS** |  |
| W252-sF | σ_face (MPa) | 80.0525568 | 80.0525568 | 1.78E-016 | 1E-009 | **PASS** |  |
| W252-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1110 mm, need 730 |
| W252-VRd | L 3.8, h 0.6, Ø20@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1009.318206 | 1009.318206 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3650 Pass |
| W253-sA | L 3.8, h 0.6, Ø20@100, N 1200, H 150: σ_A (MPa) | 41.8915338 | 41.8915338 | 6.78E-016 | 1E-009 | **PASS** |  |
| W253-sF | σ_face (MPa) | 85.82560239 | 85.82560239 | 1.66E-016 | 1E-009 | **PASS** |  |
| W253-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1110 mm, need 730 |
| W253-VRd | L 3.8, h 0.6, Ø20@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1009.318206 | 1009.318206 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3650 Pass |
| W254-sA | L 3.8, h 0.6, Ø20@100, N 2000, H 0: σ_A (MPa) | 63.27112891 | 63.27112891 | 6.74E-016 | 1E-009 | **PASS** |  |
| W254-sF | σ_face (MPa) | 133.5770053 | 133.5770053 | 2.13E-016 | 1E-009 | **PASS** |  |
| W254-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1110 mm, need 730 |
| W254-VRd | L 3.8, h 0.6, Ø20@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1009.318206 | 1009.318206 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6090 Pass |
| W255-sA | L 3.8, h 0.6, Ø20@100, N 2000, H 150: σ_A (MPa) | 67.24434264 | 67.24434264 | 6.34E-016 | 1E-009 | **PASS** |  |
| W255-sF | σ_face (MPa) | 139.3500509 | 139.3500509 | 2.04E-016 | 1E-009 | **PASS** |  |
| W255-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1110 mm, need 730 |
| W255-VRd | L 3.8, h 0.6, Ø20@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1009.318206 | 1009.318206 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6090 Pass |
| W256-sA | L 3.8, h 0.6, Ø20@100, N 2800, H 0: σ_A (MPa) | 88.62393775 | 88.62393775 | 8.02E-016 | 1E-009 | **PASS** |  |
| W256-sF | σ_face (MPa) | 187.1014538 | 187.1014538 | 3.04E-016 | 1E-009 | **PASS** |  |
| W256-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1110 mm, need 730 |
| W256-VRd | L 3.8, h 0.6, Ø20@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1009.318206 | 1009.318206 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8531 Pass |
| W257-sA | L 3.8, h 0.6, Ø20@100, N 2800, H 150: σ_A (MPa) | 92.59715147 | 92.59715147 | 6.14E-016 | 1E-009 | **PASS** |  |
| W257-sF | σ_face (MPa) | 192.8744994 | 192.8744994 | 2.95E-016 | 1E-009 | **PASS** |  |
| W257-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1110 mm, need 730 |
| W257-VRd | L 3.8, h 0.6, Ø20@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1009.318206 | 1009.318206 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8531 Pass |
| W258-sA | L 3.8, h 0.6, Ø20@125, N 1200, H 0: σ_A (MPa) | 46.42424525 | 46.42424525 | 6.12E-016 | 1E-009 | **PASS** |  |
| W258-sF | σ_face (MPa) | 98.01013133 | 98.01013133 | 2.90E-016 | 1E-009 | **PASS** |  |
| W258-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1110 mm, need 730 |
| W258-VRd | L 3.8, h 0.6, Ø20@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 941.1697294 | 941.1697294 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3914 Pass |
| W259-sA | L 3.8, h 0.6, Ø20@125, N 1200, H 150: σ_A (MPa) | 51.32454218 | 51.32454218 | 5.54E-016 | 1E-009 | **PASS** |  |
| W259-sF | σ_face (MPa) | 105.1302209 | 105.1302209 | 2.70E-016 | 1E-009 | **PASS** |  |
| W259-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1110 mm, need 730 |
| W259-VRd | L 3.8, h 0.6, Ø20@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 941.1697294 | 941.1697294 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3914 Pass |
| W260-sA | L 3.8, h 0.6, Ø20@125, N 2000, H 0: σ_A (MPa) | 77.46425475 | 77.46425475 | 7.34E-016 | 1E-009 | **PASS** |  |
| W260-sF | σ_face (MPa) | 163.5413078 | 163.5413078 | 1.74E-016 | 1E-009 | **PASS** |  |
| W260-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1110 mm, need 730 |
| W260-VRd | L 3.8, h 0.6, Ø20@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 941.1697294 | 941.1697294 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6531 Pass |
| W261-sA | L 3.8, h 0.6, Ø20@125, N 2000, H 150: σ_A (MPa) | 82.36455169 | 82.36455169 | 5.18E-016 | 1E-009 | **PASS** |  |
| W261-sF | σ_face (MPa) | 170.6613974 | 170.6613974 | 1.67E-016 | 1E-009 | **PASS** |  |
| W261-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1110 mm, need 730 |
| W261-VRd | L 3.8, h 0.6, Ø20@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 941.1697294 | 941.1697294 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6531 Pass |
| W262-sA | L 3.8, h 0.6, Ø20@125, N 2800, H 0: σ_A (MPa) | 108.5042643 | 108.5042643 | 7.86E-016 | 1E-009 | **PASS** |  |
| W262-sF | σ_face (MPa) | 229.0724843 | 229.0724843 | 4.96E-016 | 1E-009 | **PASS** |  |
| W262-l1 | l_bd,B1 (mm) | 209.8649094 | 209.8649094 | 8.13E-016 | 1E-009 | **PASS** | l_avail 1110 mm, need 739.9 |
| W262-VRd | L 3.8, h 0.6, Ø20@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 941.1697294 | 941.1697294 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.9148 Pass |
| W263-sA | L 3.8, h 0.6, Ø20@125, N 2800, H 150: σ_A (MPa) | 113.4045612 | 113.4045612 | 6.27E-016 | 1E-009 | **PASS** |  |
| W263-sF | σ_face (MPa) | 236.1925738 | 236.1925738 | 4.81E-016 | 1E-009 | **PASS** |  |
| W263-l1 | l_bd,B1 (mm) | 219.3428813 | 219.3428813 | 6.48E-016 | 1E-009 | **PASS** | l_avail 1110 mm, need 749.3 |
| W263-VRd | L 3.8, h 0.6, Ø20@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 941.1697294 | 941.1697294 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.9148 Pass |
| W264-sA | L 3.8, h 0.7, Ø16@100, N 1200, H 0: σ_A (MPa) | 40.57849071 | 40.57849071 | 1.75E-016 | 1E-009 | **PASS** |  |
| W264-sF | σ_face (MPa) | 102.8137565 | 102.8137565 | 4.15E-016 | 1E-009 | **PASS** |  |
| W264-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 792 |
| W264-VRd | L 3.8, h 0.7, Ø16@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 946.741787 | 946.741787 | 1.20E-016 | 1E-009 | **PASS** | engine U 0.3552 Pass |
| W265-sA | L 3.8, h 0.7, Ø16@100, N 1200, H 150: σ_A (MPa) | 46.24541414 | 46.24541414 | 3.07E-016 | 1E-009 | **PASS** |  |
| W265-sF | σ_face (MPa) | 111.8341402 | 111.8341402 | 3.81E-016 | 1E-009 | **PASS** |  |
| W265-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 792 |
| W265-VRd | L 3.8, h 0.7, Ø16@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 946.741787 | 946.741787 | 1.20E-016 | 1E-009 | **PASS** | engine U 0.3552 Pass |
| W266-sA | L 3.8, h 0.7, Ø16@100, N 2000, H 0: σ_A (MPa) | 67.70993314 | 67.70993314 | 4.20E-016 | 1E-009 | **PASS** |  |
| W266-sF | σ_face (MPa) | 171.5567153 | 171.5567153 | 1.66E-016 | 1E-009 | **PASS** |  |
| W266-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 792 |
| W266-VRd | L 3.8, h 0.7, Ø16@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 946.741787 | 946.741787 | 1.20E-016 | 1E-009 | **PASS** | engine U 0.5927 Pass |
| W267-sA | L 3.8, h 0.7, Ø16@100, N 2000, H 150: σ_A (MPa) | 73.37685657 | 73.37685657 | 3.87E-016 | 1E-009 | **PASS** |  |
| W267-sF | σ_face (MPa) | 180.577099 | 180.577099 | 3.15E-016 | 1E-009 | **PASS** |  |
| W267-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 792 |
| W267-VRd | L 3.8, h 0.7, Ø16@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 946.741787 | 946.741787 | 1.20E-016 | 1E-009 | **PASS** | engine U 0.5927 Pass |
| W268-sA | L 3.8, h 0.7, Ø16@100, N 2800, H 0: σ_A (MPa) | 94.84137557 | 94.84137557 | 1.50E-016 | 1E-009 | **PASS** |  |
| W268-sF | σ_face (MPa) | 240.299674 | 240.299674 | 1.18E-016 | 1E-009 | **PASS** |  |
| W268-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 792 |
| W268-VRd | L 3.8, h 0.7, Ø16@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 946.741787 | 946.741787 | 1.20E-016 | 1E-009 | **PASS** | engine U 0.8302 Pass |
| W269-sA | L 3.8, h 0.7, Ø16@100, N 2800, H 150: σ_A (MPa) | 100.508299 | 100.508299 | 0.00E+000 | 1E-009 | **PASS** |  |
| W269-sF | σ_face (MPa) | 249.3200578 | 249.3200578 | 1.14E-016 | 1E-009 | **PASS** |  |
| W269-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 792 |
| W269-VRd | L 3.8, h 0.7, Ø16@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 946.741787 | 946.741787 | 1.20E-016 | 1E-009 | **PASS** | engine U 0.8302 Pass |
| W270-sA | L 3.8, h 0.7, Ø16@125, N 1200, H 0: σ_A (MPa) | 49.76456306 | 49.76456306 | 0.00E+000 | 1E-009 | **PASS** |  |
| W270-sF | σ_face (MPa) | 126.0885158 | 126.0885158 | 1.13E-016 | 1E-009 | **PASS** |  |
| W270-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 792 |
| W270-VRd | L 3.8, h 0.7, Ø16@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass] | 899.2443324 | 899.2443324 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3740 Pass |
| W271-sA | L 3.8, h 0.7, Ø16@125, N 1200, H 150: σ_A (MPa) | 56.75376862 | 56.75376862 | 0.00E+000 | 1E-009 | **PASS** |  |
| W271-sF | σ_face (MPa) | 137.2136557 | 137.2136557 | 2.07E-016 | 1E-009 | **PASS** |  |
| W271-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 792 |
| W271-VRd | L 3.8, h 0.7, Ø16@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass] | 899.2443324 | 899.2443324 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3740 Pass |
| W272-sA | L 3.8, h 0.7, Ø16@125, N 2000, H 0: σ_A (MPa) | 83.03796366 | 83.03796366 | 1.71E-016 | 1E-009 | **PASS** |  |
| W272-sF | σ_face (MPa) | 210.3933592 | 210.3933592 | 0.00E+000 | 1E-009 | **PASS** |  |
| W272-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 792 |
| W272-VRd | L 3.8, h 0.7, Ø16@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass] | 899.2443324 | 899.2443324 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6240 Pass |
| W273-sA | L 3.8, h 0.7, Ø16@125, N 2000, H 150: σ_A (MPa) | 90.02716922 | 90.02716922 | 1.58E-016 | 1E-009 | **PASS** |  |
| W273-sF | σ_face (MPa) | 221.5184992 | 221.5184992 | 0.00E+000 | 1E-009 | **PASS** |  |
| W273-l1 | l_bd,B1 (mm) | 160 | 160 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1008 mm, need 792 |
| W273-VRd | L 3.8, h 0.7, Ø16@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass] | 899.2443324 | 899.2443324 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.6240 Pass |
| W274-sA | L 3.8, h 0.7, Ø16@125, N 2800, H 0: σ_A (MPa) | 116.3113643 | 116.3113643 | 2.44E-016 | 1E-009 | **PASS** |  |
| W274-sF | σ_face (MPa) | 294.6982027 | 294.6982027 | 1.93E-016 | 1E-009 | **PASS** |  |
| W274-l1 | l_bd,B1 (mm) | 179.9720893 | 179.9720893 | 3.16E-016 | 1E-009 | **PASS** | l_avail 1008 mm, need 812 |
| W274-VRd | L 3.8, h 0.7, Ø16@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass] | 899.2443324 | 899.2443324 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8740 Pass |
| W275-sA | L 3.8, h 0.7, Ø16@125, N 2800, H 150: σ_A (MPa) | 123.3005698 | 123.3005698 | 2.31E-016 | 1E-009 | **PASS** |  |
| W275-sF | σ_face (MPa) | 305.8233426 | 305.8233426 | 1.86E-016 | 1E-009 | **PASS** |  |
| W275-l1 | l_bd,B1 (mm) | 190.7866983 | 190.7866983 | 2.98E-016 | 1E-009 | **PASS** | l_avail 1008 mm, need 822.8 |
| W275-VRd | L 3.8, h 0.7, Ø16@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass] | 899.2443324 | 899.2443324 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.8740 Pass |
| W276-sA | L 3.8, h 0.7, Ø20@100, N 1200, H 0: σ_A (MPa) | 26.51772063 | 26.51772063 | 0.00E+000 | 1E-009 | **PASS** |  |
| W276-sF | σ_face (MPa) | 66.9370361 | 66.9370361 | 2.12E-016 | 1E-009 | **PASS** |  |
| W276-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1010 mm, need 830 |
| W276-VRd | L 3.8, h 0.7, Ø20@100, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1096.903568 | 1096.903568 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3071 Pass |
| W277-sA | L 3.8, h 0.7, Ø20@100, N 1200, H 150: σ_A (MPa) | 30.15134345 | 30.15134345 | 0.00E+000 | 1E-009 | **PASS** |  |
| W277-sF | σ_face (MPa) | 72.71008169 | 72.71008169 | 0.00E+000 | 1E-009 | **PASS** |  |
| W277-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1010 mm, need 830 |
| W277-VRd | L 3.8, h 0.7, Ø20@100, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1096.903568 | 1096.903568 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3071 Pass |
| W278-sA | L 3.8, h 0.7, Ø20@100, N 2000, H 0: σ_A (MPa) | 44.24790227 | 44.24790227 | 0.00E+000 | 1E-009 | **PASS** |  |
| W278-sF | σ_face (MPa) | 111.692233 | 111.692233 | 0.00E+000 | 1E-009 | **PASS** |  |
| W278-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1010 mm, need 830 |
| W278-VRd | L 3.8, h 0.7, Ø20@100, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1096.903568 | 1096.903568 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.5125 Pass |
| W279-sA | L 3.8, h 0.7, Ø20@100, N 2000, H 150: σ_A (MPa) | 47.88152508 | 47.88152508 | 0.00E+000 | 1E-009 | **PASS** |  |
| W279-sF | σ_face (MPa) | 117.4652786 | 117.4652786 | 0.00E+000 | 1E-009 | **PASS** |  |
| W279-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1010 mm, need 830 |
| W279-VRd | L 3.8, h 0.7, Ø20@100, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1096.903568 | 1096.903568 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.5125 Pass |
| W280-sA | L 3.8, h 0.7, Ø20@100, N 2800, H 0: σ_A (MPa) | 61.9780839 | 61.9780839 | 2.29E-016 | 1E-009 | **PASS** |  |
| W280-sF | σ_face (MPa) | 156.4474299 | 156.4474299 | 1.82E-016 | 1E-009 | **PASS** |  |
| W280-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1010 mm, need 830 |
| W280-VRd | L 3.8, h 0.7, Ø20@100, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1096.903568 | 1096.903568 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7179 Pass |
| W281-sA | L 3.8, h 0.7, Ø20@100, N 2800, H 150: σ_A (MPa) | 65.61170671 | 65.61170671 | 2.17E-016 | 1E-009 | **PASS** |  |
| W281-sF | σ_face (MPa) | 162.2204755 | 162.2204755 | 1.75E-016 | 1E-009 | **PASS** |  |
| W281-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1010 mm, need 830 |
| W281-VRd | L 3.8, h 0.7, Ø20@100, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1096.903568 | 1096.903568 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7179 Pass |
| W282-sA | L 3.8, h 0.7, Ø20@125, N 1200, H 0: σ_A (MPa) | 32.48240621 | 32.48240621 | 0.00E+000 | 1E-009 | **PASS** |  |
| W282-sF | σ_face (MPa) | 81.99332163 | 81.99332163 | 1.73E-016 | 1E-009 | **PASS** |  |
| W282-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1010 mm, need 830 |
| W282-VRd | L 3.8, h 0.7, Ø20@125, N 1200, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1022.841387 | 1022.841387 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3294 Pass |
| W283-sA | L 3.8, h 0.7, Ø20@125, N 1200, H 150: σ_A (MPa) | 36.96387434 | 36.96387434 | 0.00E+000 | 1E-009 | **PASS** |  |
| W283-sF | σ_face (MPa) | 89.11341119 | 89.11341119 | 1.59E-016 | 1E-009 | **PASS** |  |
| W283-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1010 mm, need 830 |
| W283-VRd | L 3.8, h 0.7, Ø20@125, N 1200, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1022.841387 | 1022.841387 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.3294 Pass |
| W284-sA | L 3.8, h 0.7, Ø20@125, N 2000, H 0: σ_A (MPa) | 54.20067415 | 54.20067415 | 0.00E+000 | 1E-009 | **PASS** |  |
| W284-sF | σ_face (MPa) | 136.8153972 | 136.8153972 | 0.00E+000 | 1E-009 | **PASS** |  |
| W284-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1010 mm, need 830 |
| W284-VRd | L 3.8, h 0.7, Ø20@125, N 2000, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1022.841387 | 1022.841387 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.5496 Pass |
| W285-sA | L 3.8, h 0.7, Ø20@125, N 2000, H 150: σ_A (MPa) | 58.68214228 | 58.68214228 | 0.00E+000 | 1E-009 | **PASS** |  |
| W285-sF | σ_face (MPa) | 143.9354868 | 143.9354868 | 0.00E+000 | 1E-009 | **PASS** |  |
| W285-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1010 mm, need 830 |
| W285-VRd | L 3.8, h 0.7, Ø20@125, N 2000, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1022.841387 | 1022.841387 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.5496 Pass |
| W286-sA | L 3.8, h 0.7, Ø20@125, N 2800, H 0: σ_A (MPa) | 75.91894209 | 75.91894209 | 0.00E+000 | 1E-009 | **PASS** |  |
| W286-sF | σ_face (MPa) | 191.6374728 | 191.6374728 | 2.97E-016 | 1E-009 | **PASS** |  |
| W286-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1010 mm, need 830 |
| W286-VRd | L 3.8, h 0.7, Ø20@125, N 2800, H 0: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1022.841387 | 1022.841387 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7699 Pass |
| W287-sA | L 3.8, h 0.7, Ø20@125, N 2800, H 150: σ_A (MPa) | 80.40041022 | 80.40041022 | 1.77E-016 | 1E-009 | **PASS** |  |
| W287-sF | σ_face (MPa) | 198.7575624 | 198.7575624 | 2.86E-016 | 1E-009 | **PASS** |  |
| W287-l1 | l_bd,B1 (mm) | 200 | 200 | 0.00E+000 | 1E-009 | **PASS** | l_avail 1010 mm, need 830 |
| W287-VRd | L 3.8, h 0.7, Ø20@125, N 2800, H 150: V_Rd,c (kN) [Method B: B1, B2 satisfied; RC12 Pass; **eligibility changes V_Rd,c**] | 1022.841387 | 1022.841387 | 0.00E+000 | 1E-009 | **PASS** | engine U 0.7699 Pass |
| WP4-sum | sweep summary | — | 293 cases (5 fixed + 288 sweep): Method B path (Method A fails, RC12 PASS) in 217; Method B eligibility actually raises V_Rd,c above v_min in 132; 72 further sweep cases (not on the Method B path) agree on V_Rd,c to 1e-9 and are not tabulated. | — | — | OBSERVED | |

**Totals:** 872 PASS, 0 FAIL (oracle disagreement), 1 OBSERVED.
