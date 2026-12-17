# KSD-FD R1 overnight audit: wp1 (engine baseline 9e8ecda / code 12f2c68)

Generated 2026-12-17 19:24Z by `audit/r1/probe wp1`; TEST-ONLY profile `ETH-EC-2015-TEST-ONLY` (numerical verification only).

## WP1. Concentric punching parametric sweep (RC06), engine vs brute-force oracle (200 000 perimeters)

| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |
|---|---|---|---|---|---|---|---|
| S00 | L 2.6×2.08, h 0.45, c 0.3×0.6, Ø25@250, C40, N 761, γ 1.35 | 0.3403664708 | 0.3403664708 | 5.95E-012 | 1E-004 | **PASS** | engine Pass, a* 0.3951 vs 0.3951; v_base 0.5734 |
| S01 | L 2.2×2.43, h 0.6, c 0.6×0.4, Ø25@200, C30, N 1082, γ 1: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S02 | L 2.2×2.42, h 0.8, c 0.3×0.4, Ø25@150, C30, N 705, γ 1.35: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S03 | L 2.2×2.21, h 0.8, c 0.3×0.6, Ø14@200, C37, N 906, γ 1: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S04 | L 2.6×2.78, h 0.7, c 0.5×0.5, Ø20@150, C37, N 1510, γ 1: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S05 | L 2.6×3.15, h 0.6, c 0.4×0.5, Ø25@250, C25, N 1858, γ 1.35 | 0.6606325131 | 0.6606325131 | 2.60E-013 | 1E-004 | **PASS** | engine Pass, a* 0.4864 vs 0.4864; v_base 0.4125 |
| S06 | L 1.8×1.69, h 0.9, c 0.3×0.4, Ø16@125, C40, N 738, γ 1.35: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S07 | L 3×2.61, h 0.45, c 0.4×0.6, Ø16@200, C20, N 1582, γ 1 | 1.119508984 | 1.119508984 | 9.41E-013 | 1E-004 | **PASS** | engine Fail, a* 0.4759 vs 0.4759; v_base 0.3637 |
| S08 | L 2.6×2, h 0.8, c 0.5×0.4, Ø12@200, C37, N 614, γ 1: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S09 | L 2.2×2.34, h 0.5, c 0.5×0.4, Ø14@250, C25, N 1250, γ 1.35: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S10 | L 1.8×1.7, h 0.5, c 0.4×0.3, Ø16@150, C37, N 639, γ 1: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S11 | L 2.6×3.12, h 0.8, c 0.4×0.5, Ø20@100, C20, N 826, γ 1.35: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S12 | L 3×3.65, h 0.6, c 0.3×0.3, Ø14@125, C20, N 1601, γ 1 | 0.8960556821 | 0.8960556821 | 6.00E-013 | 1E-004 | **PASS** | engine Pass, a* 0.5359 vs 0.5359; v_base 0.3219 |
| S13 | L 2.6×3.18, h 0.6, c 0.4×0.3, Ø20@125, C25, N 1517, γ 1.35 | 0.562430115 | 0.562430115 | 8.59E-014 | 1E-004 | **PASS** | engine Pass, a* 0.4818 vs 0.4818; v_base 0.4420 |
| S14 | L 3.4×2.88, h 0.6, c 0.6×0.3, Ø16@125, C20, N 2319, γ 1 | 0.9820177039 | 0.9820177039 | 3.27E-014 | 1E-004 | **PASS** | engine Pass, a* 0.5307 vs 0.5307; v_base 0.3523 |
| S15 | L 4×4.49, h 0.5, c 0.6×0.3, Ø16@125, C25, N 3281, γ 1.35 | 2.023909459 | 2.023909459 | 2.67E-012 | 1E-004 | **PASS** | engine Fail, a* 0.7007 vs 0.7007; v_base 0.4244 |
| S16 | L 3.4×3.25, h 0.9, c 0.6×0.3, Ø12@125, C37, N 2612, γ 1: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S17 | L 2.6×2.16, h 0.5, c 0.6×0.4, Ø25@250, C40, N 688, γ 1 | 0.2351035439 | 0.2351035439 | 1.24E-012 | 1E-004 | **PASS** | engine Pass, a* 0.4000 vs 0.4000; v_base 0.5420 |
| S18 | L 3×2.38, h 0.8, c 0.3×0.4, Ø20@250, C20, N 951, γ 1: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S19 | L 3×2.99, h 0.9, c 0.6×0.3, Ø20@100, C37, N 993, γ 1.35: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S20 | L 1.8×1.65, h 0.45, c 0.5×0.3, Ø20@150, C25, N 592, γ 1.35: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S21 | L 3.4×4.02, h 0.8, c 0.3×0.3, Ø20@200, C40, N 3182, γ 1.35 | 0.7606723062 | 0.7606723062 | 1.03E-012 | 1E-004 | **PASS** | engine Pass, a* 0.5889 vs 0.5889; v_base 0.4177 |
| S22 | L 3.4×3.58, h 0.8, c 0.6×0.4, Ø16@125, C40, N 2065, γ 1: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S23 | L 2.6×3.15, h 0.6, c 0.3×0.6, Ø25@100, C37, N 2012, γ 1.35 | 0.4674712611 | 0.4674712611 | 9.23E-012 | 1E-004 | **PASS** | engine Pass, a* 0.4869 vs 0.4869; v_base 0.6330 |
| S24 | L 3×3.32, h 0.45, c 0.3×0.6, Ø14@125, C40, N 1367, γ 1.35 | 0.7898377132 | 0.7898377132 | 3.72E-012 | 1E-004 | **PASS** | engine Pass, a* 0.5350 vs 0.5350; v_base 0.5034 |
| S25 | L 3.4×3.62, h 0.6, c 0.6×0.3, Ø12@250, C20, N 2755, γ 1 | 1.333156605 | 1.333156605 | 8.93E-013 | 1E-004 | **PASS** | engine Fail, a* 0.5907 vs 0.5907; v_base 0.3214 |
| S26 | L 4×3.87, h 0.9, c 0.6×0.6, Ø14@250, C37, N 1894, γ 1: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S27 | L 3×2.38, h 0.45, c 0.6×0.3, Ø14@250, C30, N 1225, γ 1 | 0.7445726228 | 0.7445726228 | 2.01E-012 | 1E-004 | **PASS** | engine Pass, a* 0.4551 vs 0.4551; v_base 0.4360 |
| S28 | L 1.8×1.55, h 0.8, c 0.5×0.3, Ø16@100, C37, N 600, γ 1.35: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S29 | L 4×4.46, h 0.7, c 0.4×0.3, Ø20@100, C20, N 3510, γ 1.35 | 1.160519412 | 1.160519412 | 6.53E-012 | 1E-004 | **PASS** | engine Fail, a* 0.6750 vs 0.6750; v_base 0.4046 |
| S30 | L 1.8×1.38, h 0.6, c 0.5×0.4, Ø16@150, C25, N 329, γ 1.35: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S31 | L 2.6×2.38, h 0.7, c 0.3×0.3, Ø14@150, C30, N 984, γ 1: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S32 | L 2.2×1.83, h 0.5, c 0.3×0.6, Ø25@125, C30, N 626, γ 1: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S33 | L 4×3.26, h 0.8, c 0.4×0.4, Ø12@200, C25, N 2196, γ 1.35: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| S34 | L 3.4×3.03, h 0.5, c 0.5×0.6, Ø12@250, C37, N 976, γ 1 | 0.4226083722 | 0.4226083722 | 2.54E-012 | 1E-004 | **PASS** | engine Pass, a* 0.5459 vs 0.5459; v_base 0.4651 |
| S35 | L 2.2×2.53, h 0.5, c 0.4×0.3, Ø12@150, C20, N 1245, γ 1 | 0.7987658255 | 0.7987658255 | 9.92E-012 | 1E-004 | **PASS** | engine Pass, a* 0.4003 vs 0.4003; v_base 0.3419 |
| EDGE-IN | L 2.4979999999999998×2.4979999999999998, h 0.6, c 0.4×0.4, Ø16@150, C30, N 1500, γ 1.35 | 0.5324572126 | 0.5324572126 | 9.51E-012 | 1E-004 | **PASS** | engine Pass, a* 0.4246 vs 0.4246; v_base 0.3945 |
| EDGE-OUT | L 2.494×2.494, h 0.6, c 0.4×0.4, Ø16@150, C30, N 1500, γ 1.35: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |
| RHO-CAP | L 3×3, h 0.45, c 0.4×0.4, Ø25@75, C30, N 2000, γ 1.35 | 0.814900402 | 0.814900402 | 1.21E-012 | 1E-004 | **PASS** | engine Pass, a* 0.5061 vs 0.5061; v_base 0.7818 |
| VMIN | L 3.4×3.4, h 0.9, c 0.5×0.5, Ø12@250, C20, N 2500, γ 1.35: oracle BLOCKED (edge) | 1 | 1 | 0.00E+000 | 0E+000 | **PASS** | engine Blocked: Control perimeters within 2d reach a free edge: unsupported edge condition (not in scope). |

**Totals:** 40 PASS, 0 FAIL (oracle disagreement), 0 OBSERVED.
