# KSD-FD R1 overnight audit: wp3 (engine baseline 9e8ecda / code 12f2c68)

Generated 2026-12-17 19:26Z by `audit/r1/probe wp3`; TEST-ONLY profile `ETH-EC-2015-TEST-ONLY` (numerical verification only).

## WP3-A. Moment sign convention: offset vertical load vs the equivalent couple at the centroid

Statics: a downward load P at (x0, y0) equals P at the origin with M_x = −P·y0 and M_y = +P·x0 (right-hand rule, z up). Expected first moments of the contact pressure: Q_x = ∫x q = P·x0 (+ self-weight term 0), Q_y = ∫y q = P·y0.

| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |
|---|---|---|---|---|---|---|---|
| WP3-Y+-Qx | Q_x (couple M_x = -450, M_y = 0) | 0 | 0 | 0.00E+000 | 1E-009 | **PASS** |  |
| WP3-Y+-Qy | Q_y (couple) | 450 | 450 | 0.00E+000 | 1E-009 | **PASS** |  |
| WP3-Y+-Qy' | Q_y (offset load at (0, 0.3)) | 450 | 450 | 0.00E+000 | 1E-009 | **PASS** |  |
| WP3-Y+-Qx' | Q_x (offset load) | 0 | 0 | 0.00E+000 | 1E-009 | **PASS** |  |
| WP3-X+-Qx | Q_x (couple M_x = -0, M_y = 450) | 450 | 450 | 0.00E+000 | 1E-009 | **PASS** |  |
| WP3-X+-Qy | Q_y (couple) | 0 | -0 | 0.00E+000 | 1E-009 | **PASS** |  |
| WP3-X+-Qy' | Q_y (offset load at (0.3, 0)) | 0 | -0 | 0.00E+000 | 1E-009 | **PASS** |  |
| WP3-X+-Qx' | Q_x (offset load) | 450 | 450 | 0.00E+000 | 1E-009 | **PASS** |  |
| WP3-XY-Qx | Q_x (couple M_x = 375, M_y = 300) | 300 | 300 | 0.00E+000 | 1E-009 | **PASS** |  |
| WP3-XY-Qy | Q_y (couple) | -375 | -375 | 0.00E+000 | 1E-009 | **PASS** |  |
| WP3-XY-Qy' | Q_y (offset load at (0.2, -0.25)) | -375 | -375 | 0.00E+000 | 1E-009 | **PASS** |  |
| WP3-XY-Qx' | Q_x (offset load) | 300 | 300 | 0.00E+000 | 1E-009 | **PASS** |  |

## WP3-B. Rigid-base domain indicators for the WP1 sample geometries (no engine gate exists)

Indicator only (auditor recommendation, not a code clause): cantilever projection a_max / h. A common practice limit for treating a pad footing as rigid with a linear contact pressure is a/h ≤ 2 (no CES clause; gate 5 is open). The engine applies the rigid model to every geometry.

| Case | L × B (m) | h (m) | c (m) | a_max/h |
|---|---|---|---|---|
| S00 | 2.6 × 2.08 | 0.45 | 0.3×0.6 | 2.56 **> 2** |
| S01 | 2.2 × 2.43 | 0.6 | 0.6×0.4 | 1.69 |
| S02 | 2.2 × 2.42 | 0.8 | 0.3×0.4 | 1.26 |
| S03 | 2.2 × 2.21 | 0.8 | 0.3×0.6 | 1.19 |
| S04 | 2.6 × 2.78 | 0.7 | 0.5×0.5 | 1.63 |
| S05 | 2.6 × 3.15 | 0.6 | 0.4×0.5 | 2.21 **> 2** |
| S06 | 1.8 × 1.69 | 0.9 | 0.3×0.4 | 0.83 |
| S07 | 3 × 2.61 | 0.45 | 0.4×0.6 | 2.89 **> 2** |
| S08 | 2.6 × 2 | 0.8 | 0.5×0.4 | 1.31 |
| S09 | 2.2 × 2.34 | 0.5 | 0.5×0.4 | 1.94 |
| S10 | 1.8 × 1.7 | 0.5 | 0.4×0.3 | 1.40 |
| S11 | 2.6 × 3.12 | 0.8 | 0.4×0.5 | 1.64 |
| S12 | 3 × 3.65 | 0.6 | 0.3×0.3 | 2.79 **> 2** |
| S13 | 2.6 × 3.18 | 0.6 | 0.4×0.3 | 2.40 **> 2** |
| S14 | 3.4 × 2.88 | 0.6 | 0.6×0.3 | 2.33 **> 2** |
| S15 | 4 × 4.49 | 0.5 | 0.6×0.3 | 4.19 **> 2** |
| S16 | 3.4 × 3.25 | 0.9 | 0.6×0.3 | 1.64 |
| S17 | 2.6 × 2.16 | 0.5 | 0.6×0.4 | 2.00 |
| S18 | 3 × 2.38 | 0.8 | 0.3×0.4 | 1.69 |
| S19 | 3 × 2.99 | 0.9 | 0.6×0.3 | 1.49 |
| S20 | 1.8 × 1.65 | 0.45 | 0.5×0.3 | 1.50 |
| S21 | 3.4 × 4.02 | 0.8 | 0.3×0.3 | 2.33 **> 2** |
| S22 | 3.4 × 3.58 | 0.8 | 0.6×0.4 | 1.99 |
| S23 | 2.6 × 3.15 | 0.6 | 0.3×0.6 | 2.13 **> 2** |
| S24 | 3 × 3.32 | 0.45 | 0.3×0.6 | 3.02 **> 2** |
| S25 | 3.4 × 3.62 | 0.6 | 0.6×0.3 | 2.77 **> 2** |
| S26 | 4 × 3.87 | 0.9 | 0.6×0.6 | 1.89 |
| S27 | 3 × 2.38 | 0.45 | 0.6×0.3 | 2.67 **> 2** |
| S28 | 1.8 × 1.55 | 0.8 | 0.5×0.3 | 0.81 |
| S29 | 4 × 4.46 | 0.7 | 0.4×0.3 | 2.97 **> 2** |
| S30 | 1.8 × 1.38 | 0.6 | 0.5×0.4 | 1.08 |
| S31 | 2.6 × 2.38 | 0.7 | 0.3×0.3 | 1.64 |
| S32 | 2.2 × 1.83 | 0.5 | 0.3×0.6 | 1.90 |
| S33 | 4 × 3.26 | 0.8 | 0.4×0.4 | 2.25 **> 2** |
| S34 | 3.4 × 3.03 | 0.5 | 0.5×0.6 | 2.90 **> 2** |
| S35 | 2.2 × 2.53 | 0.5 | 0.4×0.3 | 2.23 **> 2** |
| EDGE-IN | 2.498 × 2.498 | 0.6 | 0.4×0.4 | 1.75 |
| EDGE-OUT | 2.494 × 2.494 | 0.6 | 0.4×0.4 | 1.75 |
| RHO-CAP | 3 × 3 | 0.45 | 0.4×0.4 | 2.89 **> 2** |
| VMIN | 3.4 × 3.4 | 0.9 | 0.5×0.5 | 1.61 |
| WP3-B | summary | — | 17 of 40 sample geometries have a/h > 2; all are designed with the rigid-base pressure without warning. | — | — | OBSERVED | |

**Totals:** 12 PASS, 0 FAIL (oracle disagreement), 1 OBSERVED.
