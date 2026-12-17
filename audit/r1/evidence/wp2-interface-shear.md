# KSD-FD R1 overnight audit: wp2 (engine baseline 9e8ecda / code 12f2c68)

Generated 2026-12-17 19:25Z by `audit/r1/probe wp2`; TEST-ONLY profile `ETH-EC-2015-TEST-ONLY` (numerical verification only).

## WP2-A. RC09 engine formula (Eq. 6.25, α = 90°), TEST-ONLY c = 0.40, μ = 0.70 (rough)

| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |
|---|---|---|---|---|---|---|---|
| WP2-F1 | v_Rdi, N 300, H 60, A_s — mm² | 1.772072947 | 1.772072947 | 2.51E-016 | 1E-009 | **PASS** | engine Pass, U 0.2116 |
| WP2-F2 | v_Rdi, N 300, H 60, A_s 1608.5 mm² | 4.488 | 4.488 | 0.00E+000 | 1E-009 | **PASS** | engine Pass, U 0.0836 |
| WP2-F3 | v_Rdi, N 3000, H 150, A_s — mm² | 4.488 | 4.488 | 0.00E+000 | 1E-009 | **PASS** | engine Pass, U 0.2089 |
| WP2-F4 | v_Rdi, N 120, H 90, A_s 804.2 mm² | 2.514301208 | 2.514301208 | 0.00E+000 | 1E-009 | **PASS** | engine Pass, U 0.2237 |

## WP2-B. Engine RC09 sensitivity to the column moment (N = 600 kN, H = 60 kN at the slab top, c = 0.4 m)

Auditor reference model (an **interpretation** of §6.2.5(1), not a code-mandated algorithm): linear compression-only joint stress; for e = M/N > c/6 part of the joint is in tension, so c·f_ctd = 0 (§6.2.5(1): "when σ_n is tensile c f_ctd should be taken as 0"); friction μ·N acts on the compressed zone; no starter steel declared. Resistance as a force: V_Rdi = c f_ctd A_i (only when e ≤ c/6) + μ N, capped at 0.5 ν f_cd × compressed area.

| ID | M (kN·m) | e/c | Engine status | Engine U | Reference-model U | Note |
|---|---|---|---|---|---|---|
| WP2-M0 | 0 | 0 | Pass | 0.1216 | 0.1216 | joint fully compressed |
| WP2-M20 | 20 | 0.083 | Pass | 0.1216 | 0.1216 | joint fully compressed |
| WP2-M40 | 40 | 0.167 | Pass | 0.1216 | 0.1216 | joint fully compressed |
| WP2-M60 | 60 | 0.25 | Pass | 0.1216 | 0.1429 | partial joint tension |
| WP2-M90 | 90 | 0.375 | Pass | 0.1216 | 0.2228 | partial joint tension |
| WP2-M120 | 120 | 0.5 | Pass | 0.1216 | ∞ (BLOCK) | resultant outside the joint: no compression-only equilibrium |
| WP2-M150 | 150 | 0.625 | Pass | 0.1216 | ∞ (BLOCK) | resultant outside the joint: no compression-only equilibrium |
| WP2-M200 | 200 | 0.833 | Pass | 0.1216 | ∞ (BLOCK) | resultant outside the joint: no compression-only equilibrium |
| WP2-B | conclusion | — | Engine U is constant (0.1216) for every M: the moment does not enter RC09. Reference model: U = 0.1429 (x1.18) at e = c/4 and 0.2228 (x1.83) at e = 0.375c; for e >= c/2 no compression-only joint equilibrium exists, yet the engine still reports PASS. | — | — | OBSERVED | |

## WP2-C. Normal force basis (§6.2.5(1): minimum normal force acting simultaneously with the shear)

| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |
|---|---|---|---|---|---|---|---|
| WP2-C1 | v_Rdi with σ_n from the γ_G = 1.35 combination (engine basis) | 4.488 | 4.488 | 0.00E+000 | 1E-009 | **PASS** |  |
| WP2-C2 | v_Rdi with σ_n from γ_G,inf = 1.0 on the same permanent column load (hypothesis: governing companion) | — | 3.7003 MPa → U 0.2534 vs engine 0.2089 (21.3% higher); the engine has no minimum-N basis (AUD-R1-005 family) | — | — | OBSERVED | |

**Totals:** 5 PASS, 0 FAIL (oracle disagreement), 2 OBSERVED.
