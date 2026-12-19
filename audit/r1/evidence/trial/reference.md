# Frozen references for trial items T4 to T8

Written from the decisions file only. No engine code is used.

## T4. N_min

| N | γ_G | G_k | N_var | N_min |
|---|---|---|---|---|
| 600 | 1.35 | 1200 | -1020.0 | 180.0 |
| 600 | 1.35 | 600 | -210.0 | 390.0 |
| 1000 | 1 | 1000 | 0.0 | 1000.0 |
| 900 | 0.9 | 1000 | 0.0 | 900.0 |
| 2100 | 1.35 | 1000 | 750.0 | 1000.0 |
| 600 | 1.35 | 200 | 330.0 | 200.0 |

## T5. RC10

A_c0 = min(A_comp, A_eff). A_c1 is similar to the effective rectangle and concentric with it: scale k = min(3, 1 + h/b₁, 1 + h/d₁, plan limits), so F_Rdu = k·A_c0·f_cd.

| Column | N | M_x / M_y at the joint | Footing | A_comp | A_eff | k | U without enhancement | U |
|---|---|---|---|---|---|---|---|---|
| 0.4 × 0.4 | 2100 | 0 / 225 | 3 × 3 × 0.6 | 0.11143 | 0.07429 | 2.5000 | 1.6629 | 0.6652 |
| 0.4 × 0.4 | 2100 | 0 / 0 | 3 × 3 × 0.6 | 0.16000 | 0.16000 | 2.5000 | 0.7721 | 0.3088 |
| 0.4 × 0.4 | 2100 | 0 / 60 | 3 × 3 × 0.6 | 0.16000 | 0.13714 | 2.5000 | 0.9007 | 0.3603 |
| 0.4 × 0.4 | 2100 | 60 / 60 | 3 × 3 × 0.6 | 0.16000 | 0.11755 | 2.7500 | 1.0509 | 0.3821 |
| 0.4 × 0.4 | 2100 | 150 / 150 | 3 × 3 × 0.6 | 0.12232 | 0.06612 | 3.0000 | 1.8682 | 0.6227 |
| 0.3 × 0.6 | 2000 | 150 / 0 | 3 × 3 × 0.6 | 0.18000 | 0.13500 | 2.3333 | 0.8715 | 0.3735 |
| 0.4 × 0.4 | 2100 | 0 / 225 | 3 × 3 × 0.3 | 0.11143 | 0.07429 | 1.7500 | 1.6629 | 0.9502 |
| 0.4 × 0.4 | 2100 | 0 / 60 | 0.9 × 0.7 × 0.6 | 0.16000 | 0.13714 | 1.7500 | 0.9007 | 0.5147 |
| 0.4 × 0.4 | 1000 | 0 / 225 | 3 × 3 × 0.6 | - | - | - | - | outside the column: no resistance |

## T6. Laps, C30/37, B500, α₆ = √2, f_ctk,0.05 = 2.0 (Table 3.1), α_ct = 0.85

| Layer | l_0 (mm) |
|---|---|
| Top Ø16, poor | 1377.9 |
| Bottom Ø20, good | 1205.6 |
| Bottom Ø20, poor | 1722.3 |

## T7. Declared bars

36 Ø12 = 4071.5 mm². 35 Ø12 = 3958.4 mm².

## T8. Gate 5

| Overhang / h | Class |
|---|---|
| 1.5 | inside: analytical, bearing peak × 1.07 |
| 1.999999 | inside: analytical, bearing peak × 1.07 |
| 2 | inside: analytical, bearing peak × 1.07 |
| 2.000001 | outside: NOT VERIFIED, FEM required |
| 2.5 | outside: NOT VERIFIED, FEM required |
