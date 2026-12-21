# KSD-FD R1 audit: engine vs independent oracle (probe results)

Generated 2026-12-21 12:17Z by `audit/r1/probe` against the unmodified production engine. Profile: `ETH-EC-2015-TEST-ONLY` test-candidates-0.2.1-draft (TEST-ONLY candidate values; numerical verification only). Oracle: `audit/r1/oracle` (no KSD references).

Tolerances: closed-form quantities 1e-9 relative (FD-04 TOL-T01 class); grid-quadrature oracle quantities 2e-3 relative; brute-force punching TOL-T09 (|ΔU| ≤ 0.001) applied as 1e-3 relative.

## A1. Reaction sign and moment transfer (EV-01 row 3.3)

| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |
|---|---|---|---|---|---|---|---|
| A1-F01-Fx | applied F_x (kN) | 75 | 75 | 0.00E+000 | 1E-009 | **PASS** |  |
| A1-F01-Fz | applied F_z (kN) | -2100 | -2100 | 0.00E+000 | 1E-009 | **PASS** |  |
| A1-F01-My | founding M_y (kN·m) | 270 | 270 | 0.00E+000 | 1E-009 | **PASS** | EV-01 target 270 |
| A1-F02-Fx | applied F_x (kN) | 90 | 90 | 0.00E+000 | 1E-009 | **PASS** |  |
| A1-F02-Fz | applied F_z (kN) | -1215 | -1215 | 0.00E+000 | 1E-009 | **PASS** |  |
| A1-F02-My | founding M_y (kN·m) | 324 | 324 | 0.00E+000 | 1E-009 | **PASS** | EV-01 target 324 |
| A1-IMP-Fx' | imported F_x' rotated 30° (kN) | 64.95190528 | 64.95190528 | 0.00E+000 | 1E-009 | **PASS** |  |
| A1-IMP-Fy' | imported F_y' rotated 30° (kN) | -37.5 | -37.5 | 0.00E+000 | 1E-009 | **PASS** |  |
| A1-IMP-Mx' | imported M_x' rotated 30° (kN·m) | 135 | 135 | 0.00E+000 | 1E-009 | **PASS** |  |
| A1-IMP-My' | imported M_y' rotated 30° (kN·m) | 233.826859 | 233.826859 | 0.00E+000 | 1E-009 | **PASS** |  |
| D4 | Import completeness with 2 of 3 combinations unmapped | — | Complete = False; Blocked = False; findings: OpenItem [ULS2]: Not mapped and not acknowledged: the engineer must confirm that this combination is not needed for the design (CI-5). / OpenItem [SLS1]: Not mapped and not acknowledged: the engineer must confirm that this combination is not needed for the design (CI-5). | — | — | OBSERVED | |

## A2. Rigid contact (EV-04 §4 contact fixtures; biaxial by independent grid oracle)

| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |
|---|---|---|---|---|---|---|---|
| A2-1-qmax | q_max (kPa), ex = 0.167, ey = 0 m (closed form) | 266.6666667 | 266.6666667 | 0.00E+000 | 1E-009 | **PASS** |  |
| A2-1-A | contact area (m²) | 9 | 9 | 0.00E+000 | 1E-009 | **PASS** |  |
| A2-1-st | engine status | — | FullContact (linear corner min 133.333 kPa) | — | — | OBSERVED | |
| A2-2-qmax | q_max (kPa), ex = 0.5, ey = 0 m (closed form) | 400 | 400 | 0.00E+000 | 1E-009 | **PASS** |  |
| A2-2-A | contact area (m²) | 9 | 9 | 0.00E+000 | 1E-009 | **PASS** |  |
| A2-2-st | engine status | — | FullContact (linear corner min 0 kPa) | — | — | OBSERVED | |
| A2-3-qmax | q_max (kPa), e = 0.6667 m (closed form) | 480 | 480 | 0.00E+000 | 1E-009 | **PASS** |  |
| A2-3-A | contact area (m²) (closed form 3(L/2−e)·B) | 7.5 | 7.5 | 0.00E+000 | 1E-009 | **PASS** |  |
| A2-4-qmax | q_max (kPa), ex = 0.3, ey = 0.3 m (grid oracle) | 440.9068969 | 440.9067277 | 3.84E-007 | 2E-003 | **PASS** |  |
| A2-4-A | contact area (m²) | 8.86803125 | 8.867895648 | 1.53E-005 | 2E-003 | **PASS** |  |
| A2-4-st | engine status | — | PartialContact (linear corner min -40 kPa) | — | — | OBSERVED | |
| A2-5-qmax | q_max (kPa), ex = 0.45, ey = 0.2 m (grid oracle) | 463.1286054 | 463.1284243 | 3.91E-007 | 2E-003 | **PASS** |  |
| A2-5-A | contact area (m²) | 8.68444375 | 8.684451293 | 8.69E-007 | 2E-003 | **PASS** |  |
| A2-5-st | engine status | — | PartialContact (linear corner min -60 kPa) | — | — | OBSERVED | |

## A3. Row 8.8 corrected fixture (EV-02 §3; EV-02B backfill) — full pipeline

| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |
|---|---|---|---|---|---|---|---|
| A3-N'S | N'_SLS (kN) | 1778.208 | 1778.208 | 0.00E+000 | 1E-009 | **PASS** | EV-02 1778.208 |
| A3-N'U | N'_ULS (kN) | 2475.5808 | 2475.5808 | 0.00E+000 | 1E-009 | **PASS** | EV-02 2475.5808 |
| A3-GT01S | GT01-SLS U = 1.07 q_max/250 (gross) | 1.016836693 | 1.016836693 | 0.00E+000 | 1E-009 | **PASS** | without 1.07: 0.9503147; P5, R1-T8 |
| A3-GT01U | GT01-ULS U = V/(q_Rd·L'B') | 0.7415819098 | 0.7415819098 | 0.00E+000 | 1E-009 | **PASS** |  |
| A3-GT02 | GT02 sliding U = H/(V'_fav·tanδ), tanδ 0.4 | 0.07884087515 | 0.07884087515 | 0.00E+000 | 1E-009 | **PASS** | with γ_G on all weights: 0.0757398; P7, R1-T10 |
| A3-RC04-V | RC04 X+ V_Ed at d from face (kN) | 639.5547648 | 639.5547648 | 5.33E-016 | 1E-009 | **PASS** |  |
| A3-RC04-VR | RC04 X+ V_Rd,c (kN) [oracle: l_bd+d = 1214 mm vs l_avail 708 → A_sl = 0, v_min] | 626.8583026 | 626.8583026 | 0.00E+000 | 1E-009 | **PASS** |  |
| A3-RC04-U | RC04 X+ U (computed FAIL preserved) | 1.020254118 | 1.020254118 | 6.53E-016 | 1E-009 | **PASS** | engine status Fail; EV-04 1.0202541 |
| A3-RC04-MB | RC04 Method B decision (engine trace) | — | method_B: Method B not applicable: RC12 §9.8.2.2 anchorage for the same bars and combination (X+) is not a computed PASS; Method A (full yield) used as the conservative fallback; A_sl,eligible: Method A: bars extend 708 mm < l_bd + d = 1214.0119352088664 mm: not counted, A_sl = 0 (v_min branch) | — | — | OBSERVED | |
| A3-RC03-m | RC03 X+ m_Ed at column face (kN·m/m) | 232.891464 | 232.891464 | 0.00E+000 | 1E-009 | **PASS** |  |
| A3-RC03-MRd | RC03 X+ M_Rd (kN·m/m), λ 0.8, η 1 | 300.0538505 | 300.0538505 | 1.89E-016 | 1E-009 | **PASS** |  |
| A3-RC03-mY | RC03 Y+ m_Ed (kN·m/m) | 196.8381307 | 196.8381307 | 2.89E-016 | 1E-009 | **PASS** |  |
| A3-RC12-R | §9.8.2.2 R over x = h/2 (kN) | 258.25008 | 258.25008 | 6.60E-016 | 1E-009 | **PASS** |  |
| A3-RC12-Fs | §9.8.2.2 F_s = R z_e/z_i (kN) | 653.2009123 | 653.2009123 | 3.48E-016 | 1E-009 | **PASS** |  |
| A3-RC12-lbd | §9.8.2.2 l_bd at σ_sd (mm) | 254.8042991 | 254.8042991 | 3.35E-016 | 1E-009 | **PASS** | l_avail 240 mm → U = 1.0617 |
| A3-RC11-s | RC11 X+ σ_s (MPa) SLS1 | 243.9096146 | 243.9096146 | 0.00E+000 | 1E-009 | **PASS** |  |
| A3-RC11-wk | RC11 X+ w_k (mm) SLS1 | 0.4016959681 | 0.4016959681 | 2.76E-016 | 1E-009 | **PASS** |  |
| A3-RC10 | RC10 F_Rdu = A_eff f_cd k, A_eff = 0.4 (0.4 − 2·225/2100), k = 1 + h/c = 2.5 (kN) | 3157.142857 | 3157.142857 | 0.00E+000 | 1E-009 | **PASS** | EV-04 2720 (full area, no k); P3, R1-T5 |
| A3-RC09 | RC09 v_Rdi = min(c f_ctd + μσ_n, 0.5νf_cd) (MPa) | 4.488 | 0 | 1.00E+000 | 1E-009 | **FAIL** |  |
| A3-RC09-U | RC09 U = v_Edi/v_Rdi | 0.1044451872 | NaN | NaN | 1E-009 | **FAIL** | engine Blocked |
| A3-verdict | row 8.8 summary verdict (engine) | — | Fail; underlying failures: GT01-BEARING-SLS, RC04-ONE-WAY-SHEAR, RC11-CRACK-WIDTH, RC12-ANCHORAGE; RC06: NotVerified (Screening only: U = 0.97022138622635 ≤ 1.0 is not a final PASS; open: FEM required: overhang/h = 2.167 > 2.0, outside the domain of the rigid-footing method (gate 5, P5).) | — | — | OBSERVED | |

## A4. Concentric punching (row 8.8 geometry, concentric ULS N = 2100 kN, γG 1.35)

| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |
|---|---|---|---|---|---|---|---|
| A4-RC06-U | RC06 governing U | 0.8226791529 | 0.8226791529 | 2.10E-012 | 1E-003 | **PASS** | oracle a* = 0.5061 m; engine a* = 0.5061 m |
| A4-RC06-vRd | RC06 v_Rd at oracle a* (MPa) vs engine v_Rd(a*) | 0.8169077837 | 0.8169095666 | 2.18E-006 | 2E-003 | **PASS** |  |
| A4-RC07-vEd | RC07 v_Ed,0 = N/(u0 d) (MPa) | 2.504770992 | 2.504770992 | 0.00E+000 | 1E-009 | **PASS** |  |
| A4-RC07-vmax | RC07 v_Rd,max = 0.5 ν f_cd (P10 TEST 0.5) | 4.488 | 4.488 | 0.00E+000 | 1E-009 | **PASS** | EV-04 4.488 |

## D1. Punching scope gate: column moment cancelled at the base by H·h (defect probe)

| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |
|---|---|---|---|---|---|---|---|
| D1-base | base first moments Q_x, Q_y (kN·m) | — | 0, -0 (column moment at slab top = 45 kN·m) | — | — | OBSERVED | |
| D1-eng | engine RC06 status / U | — | NotVerified, U = 0.8501002681829085 (concentric screening applied; final basis before profile gate) | — | — | OBSERVED | |
| D1-U | RC06 U with M_Ed = 45 kN·m (Eq. 6.51, k = 0.6) vs engine concentric U | 0.8501002682 | 0.8501002682 | 7.65E-014 | 1E-003 | **PASS** | oracle a* = 0.4997 m; engine under-estimates U by -0.00% |
| D1-N2500 | N = 2500 kN, H = 150 kN at 0.6 m, M_top = 90 kN·m: oracle Eq. 6.51 U vs engine (status Fail) | 1.034562978 | 1.034562978 | 2.88E-014 | 1E-003 | **PASS** |  |
| D1-N2550 | N = 2550 kN, H = 150 kN at 0.6 m, M_top = 90 kN·m: oracle Eq. 6.51 U vs engine (status Fail) | 1.054179436 | 1.054179436 | 2.84E-013 | 1E-003 | **PASS** |  |

## D2. RC09 interface shear with a large column moment (defect probe)

| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |
|---|---|---|---|---|---|---|---|
| D2-eng | engine RC09 | — | status Blocked: Joint tension: the resultant of N and the interface moments lies on or outside the support–footing joint (e_x = 0.25 m, e_y = 0 m; ResultantNotAdmissible). Equilibrium needs tension in the starter bars, whose tension and anchorage check is not available in R1 (open item: starter bars not verified). RC09 BLOCKED (R1 audit CI-2). | — | — | OBSERVED | |
| D2-oracle | oracle | — | e = M/N = 150/600 = 0.25 m > c/2 = 0.20 m: the resultant lies outside the interface; no compression-only stress field exists on the joint, so c·f_ctd over A_i and μ·N/A_i over A_i are not available. A_s,crossing is undeclared (0). RC09 must be BLOCKED or evaluated on the compression zone with the tension in the starters. | — | — | OBSERVED | |

## D3. RC13 A_s,min: engine f_ctm formula vs EV-04 tabulated f_ctm (C25/30)

| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |
|---|---|---|---|---|---|---|---|
| D3-formula | A_s,min with f_ctm = 0.30 f_ck^(2/3) (mm²), engine basis until R1-T10 | — | 2128.714856 | — | — | OBSERVED | |
| D3-table | A_s,min with tabulated f_ctm 2.6 MPa as in EV-04 benchmark (mm²) | 2157.792 | 2157.792 | 0.00E+000 | 1E-009 | **PASS** | EV-04 B.As,min target basis; engine basis since R1-T10 (P8) |

## A5. F02 wall footing: L 6 m along wall, B 2.4 m, h 0.5 m, wall 0.3 m, D_f 1.2 m, N = 1200/900 kN (ULS γG 1.35 / SLS)

| ID | Quantity | Oracle | Engine | rel. diff | tol | Result | Note |
|---|---|---|---|---|---|---|---|
| A5-N'S | N'_SLS (kN) | 1238.76 | 1238.76 | 0.00E+000 | 1E-009 | **PASS** |  |
| A5-GT01S | GT01-SLS U = 1.07 (N'/A)/250 | 0.368187 | 0.368187 | 0.00E+000 | 1E-009 | **PASS** |  |
| A5-RC03 | RC03 Y+ m_Ed at wall face (kN·m/m) = p a²/2 | 44.76540469 | 44.76540469 | 3.17E-016 | 1E-009 | **PASS** |  |
| A5-RC04 | RC04 Y+ V_Ed at d from face (kN) = p (a − d) L | 301.115865 | 301.115865 | 5.66E-016 | 1E-009 | **PASS** |  |
| A5-X | X± (wall reaches footing ends) RC03/RC11 status | — | X+ column face at x = 3 m, bottom steel: NotApplicable; X− column face at x = -3 m, bottom steel: NotApplicable | — | — | OBSERVED | |
| A5-P | RC06 for F02 | — | NotVerified — Missing mandatory input(s): F02 full-length wall: punching is not applicable only when the engineer declares, with justification, that there is no localized loading or wall-end load concentration (B11)., FEM required: overhang/h = 2.1 > 2.0, outside the domain of the rigid-footing method (gate 5, P5) | — | — | OBSERVED | |

**Totals:** 49 PASS, 2 FAIL (oracle disagreement), 14 OBSERVED.
