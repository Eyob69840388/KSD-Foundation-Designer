# KSD-FD R1 overnight audit: wp8 (engine baseline 9e8ecda / code 12f2c68)

Generated 2026-12-17 19:31Z by `audit/r1/probe wp8`; TEST-ONLY profile `ETH-EC-2015-TEST-ONLY` (numerical verification only).

## WP8. EQU overturning, UPL uplift (EQU combination, γ_G = 0.9) and GT02 with biaxial H

Fixture: row 8.8 geometry (3 × 3 × 0.6 m, c 0.4, D_f 1.5, γ_c 25, γ_s 18); W_c = 135 kN, W_b = 143.208 kN (stem-deducted), both at the centroid. Action at the slab top (z = 0.6 m).

| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |
|---|---|---|---|---|---|---|---|
| WP8-E1-x+ | E1 N 1000, H (100, 0), M (0, 200) at top: E_dst/E_stb about edge x = +L/2 | 0.1386237266 | 0.1386237266 | 2.00E-016 | 1E-009 | **PASS** | engine NotVerified |
| WP8-E1-x- | E1 N 1000, H (100, 0), M (0, 200) at top: E_dst/E_stb about edge x = −L/2 | 0 | 0 | 0.00E+000 | 1E-009 | **PASS** | engine NotVerified |
| WP8-E1-y+ | E1 N 1000, H (100, 0), M (0, 200) at top: E_dst/E_stb about edge y = +B/2 | 0 | 0 | 0.00E+000 | 1E-009 | **PASS** | engine NotVerified |
| WP8-E1-y- | E1 N 1000, H (100, 0), M (0, 200) at top: E_dst/E_stb about edge y = −B/2 | 0 | 0 | 0.00E+000 | 1E-009 | **PASS** | engine NotVerified |
| WP8-E2-x+ | E2 N 600, H (80, -120), M (250, 300) at top: E_dst/E_stb about edge x = +L/2 | 0.2728169003 | 0.2728169003 | 0.00E+000 | 1E-009 | **PASS** | engine NotVerified |
| WP8-E2-x- | E2 N 600, H (80, -120), M (250, 300) at top: E_dst/E_stb about edge x = −L/2 | 0 | 0 | 0.00E+000 | 1E-009 | **PASS** | engine NotVerified |
| WP8-E2-y+ | E2 N 600, H (80, -120), M (250, 300) at top: E_dst/E_stb about edge y = +B/2 | 0 | 0 | 0.00E+000 | 1E-009 | **PASS** | engine NotVerified |
| WP8-E2-y- | E2 N 600, H (80, -120), M (250, 300) at top: E_dst/E_stb about edge y = −B/2 | 0.2524340285 | 0.2524340285 | 0.00E+000 | 1E-009 | **PASS** | engine NotVerified |
| WP8-E3-x+ | E3 N 300, H (150, 0), M (0, 500) at top: E_dst/E_stb about edge x = +L/2 | 0.7146484027 | 0.7146484027 | 0.00E+000 | 1E-009 | **PASS** | engine NotVerified |
| WP8-E3-x- | E3 N 300, H (150, 0), M (0, 500) at top: E_dst/E_stb about edge x = −L/2 | 0 | 0 | 0.00E+000 | 1E-009 | **PASS** | engine NotVerified |
| WP8-E3-y+ | E3 N 300, H (150, 0), M (0, 500) at top: E_dst/E_stb about edge y = +B/2 | 0 | 0 | 0.00E+000 | 1E-009 | **PASS** | engine NotVerified |
| WP8-E3-y- | E3 N 300, H (150, 0), M (0, 500) at top: E_dst/E_stb about edge y = −B/2 | 0 | 0 | 0.00E+000 | 1E-009 | **PASS** | engine NotVerified |
| WP8-U1 | UPL: column tension 200 kN, γ_G,stb 0.9: V_dst/G_stb | 0.7987628761 | 0.7987628761 | 1.39E-016 | 1E-009 | **PASS** | engine NotVerified |
| WP8-U2 | UPL: column tension 300 kN, γ_G,stb 0.9: V_dst/G_stb | 1.198144314 | 1.198144314 | 1.85E-016 | 1E-009 | **PASS** | engine Fail |
| WP8-S1 | GT02 with H = (60, 80) kN: |H|/(V' tan δ), tan δ 0.4 | 0.1332920448 | 0.1332920448 | 0.00E+000 | 1E-009 | **PASS** | engine Pass |

**Totals:** 15 PASS, 0 FAIL (oracle disagreement), 0 OBSERVED.
