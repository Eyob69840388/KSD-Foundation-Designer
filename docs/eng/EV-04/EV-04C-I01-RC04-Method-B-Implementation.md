# EV-04C-I01 | RC04 Method B: controlled candidate implementation

**2026-12-08.** Branch `dev/ev-04c-i01-rc04-method-b`, based on EV-04C-R01 at 635bed7.

**Status: controlled candidate for R1. Production activation: NO.**
- The production seed profile is unchanged: version 0.2.1-draft, hash 4e997d7d…bd8ba.
- In the production seed, P33 and P34 are PendingVerification. RC12 is therefore BLOCKED and never a computed PASS, so Method B is never applied and RC04 uses Method A.
- Method B only takes effect with test or candidate profiles, under the existing NOT VERIFIED / PRELIMINARY gates.

The PM verified the CES 149 clauses directly: §§6.2.1(7), 6.2.2(1), 6.2.2(5), 8.4.3–4, 9.2.1.3(2) and 9.8.2.2. No code text is reproduced here.

## 1. Controlled methodology (RC04 tension-steel eligibility, Figure 6.3)

The check is applied at every RC04 section: d from the support face, both directions, both sides, full width b_w.

| Step | Rule | PM item |
|---|---|---|
| Method A (reference and fallback) | σ_sd = f_yd. Bars are counted only if l_avail ≥ l_bd(f_yd) + d. | 5 |
| Shifted moment envelope | a_l = d (no shear reinforcement). M_A is the moment beyond the section, taken about the section. M_face = M(A − a_l) is the moment beyond the support face, taken about the face. | 2 |
| Axial force | N_t = \|H\| × (plan area beyond the cut / plan area). H is the horizontal base action in the span direction. N_t is always treated as tension, which is conservative. It is added as σ += N_t/A_s. | 2 |
| Lever arm | z = min(z_block(M), z_el).<br>z_block = d − λx/2, with λx = d − √(d² − 2M/(f_cd·b)).<br>z_el = d(1 − ξ/3), with ξ = −α_eρ + √((α_eρ)² + 2α_eρ) and α_e = 200/E_c.<br>E_c is the engineer value if given, otherwise E_cm = 22((f_ck+8)/10)^0.3.<br>0.9d is traced for comparison only and is not assumed to be conservative. If there is no stress-block equilibrium, eligibility is withheld with an open item. | 3 |
| Stresses | σ_A = (M_A/z_A + N_t,A)/A_s and σ_face = (M_face/z_face + N_t,face)/A_s, where A_s is the full-width steel of the direction. | 2 |
| No cap | If σ > f_yd: A_sl = 0, the open item "steel stress exceeds f_yd … flexural resistance inadequate" is raised, the basis is screening, and the result is never a PASS. There is no fallback to A. | 7 |
| B1 | l_avail ≥ l_bd(σ_A) + d | 1 |
| B2 | l_avail ≥ l_bd(σ_face) | 1 |
| l_bd | max(l_b,rqd, 0.3 l_b,rqd, 10φ, 100). l_b,rqd = (φ/4)σ/f_bd. f_bd = 2.25 η1 f_ctd, with η1 = 1, or 0.7 if `BottomBarsPoorBond` is declared. | — |
| RC12 independence | §9.8.2.2 (`Detailing.FootingAnchorage`) is evaluated **before** RC04 for the same combination and reinforcement. Method B requires a computed PASS for the same direction and side. RC12 never reads RC04, so there is no circular dependency. The RC12 records are reported once, in their usual place. | 4 |
| Validated configurations | Method B applies only when all of the following hold. Otherwise Method A is used, with the reason traced (`method_B`).<br>• Persistent/transient ULS (not seismic, EQU or SLS).<br>• Full contact.<br>• 0 < φ ≤ 32.<br>• Bond, f_yd, f_cd and E_c are available.<br>• The section lies inside the plan.<br>• RC12 is a computed PASS. | 8 |
| Moment reversal | If M_A ≤ 0 or M_face ≤ 0, the bottom bars are not the tension steel: A_sl = 0 (for Method A as well). | 10 |
| Method C | V_Rd,c with all steel counted is traced as "DIAGNOSTIC ONLY" when it differs from the result. It is never used. | 6 |

**Selection:** `DetailingInput.ShearEligibility` takes the values `ActualStress` (default: Method B with fallback to A) or `FullYield` (Method A only).

**Trace symbols:** `M_A`, `M_face`, `z_el`, `z_0.9d`, `z_A`, `z_face`, `N_t,A`, `sigma_A`, `sigma_face`, `l_avail`, `l_bd,B1`, `l_bd,B2`, `B1`, `B2`, `RC12`, `A_sl,eligible` (shows the method and the decision), `method_B` (reason for the fallback), `V_Rd,c,C(diag)`.

## 2. Results on the 15 EV-04C-R01 fixtures (regression, item 9)

Expected values come from the independent oracle `evidence/ev-04c-i01/rc04_method_b_regression.py` (output in `…_output.md`). The engine matches every value to a relative tolerance of 1e-9 (`EV04C_MethodBTests.Research_fixture_matches_the_independent_oracle`).

| Fixture | U Method B | U Method A | Method used at the governing section |
|---|---:|---:|---|
| F01-R88 (row 8.8) | 1.020254 | 1.020254 | A (RC12 not PASS) |
| F01-S550 | **0.893801** | 1.036640 | B |
| F01-LOCK | **0.978053** | 1.067655 | B |
| F01-P40 | 0.875013 | 0.875013 | B (A also eligible) |
| F01-FLX | 0.611154 | 0.611154 | B, B1 not met |
| F01-SML | 0.781395 | 0.781395 | A (RC12 not PASS) |
| F01-LRG | **0.923830** | 0.958669 | B |
| F01-HVY | 1.186111 | 1.186111 | A (RC12 not PASS) |
| F01-LGT | 1.064319 | 1.064319 | A (RC12 not PASS) |
| F01-ECC | 1.070205 | 1.070205 | A (RC12 not PASS) |
| F01-RCT | 1.203973 | 1.203973 | A (RC12 not PASS) |
| F01-BIX | 1.205939 | 1.205939 | A (RC12 not PASS) |
| F02-NAR | 0.466033 | 0.466033 | B, B1 not met |
| F02-WID | **0.772439** | 0.791521 | B |
| F02-ECC | 0.700947 | 0.700947 | B, B1 not met |

**Differences from the EV-04C-R01 research:**
1. **RC12 condition.** In 7 fixtures, the §9.8.2.2 check on the h/2 strip fails for the same bars, so Method B is unavailable. HVY therefore no longer recovers the 1.106 found by the research.
2. **Lever arm.** The cracked elastic z governs in every fixture (z_el < z_block). In these fixtures z_el exceeds 0.9d.
3. **No stress cap.** LGT, flagged σ_face > f_yd in R01, now falls back to A because RC12 is not PASS.

In every fixture, U under Method B is never greater than under Method A.

## 3. Boundary tests (item 10): `tests/Ksd.Core.Tests/EV04C_MethodBTests.cs`

| Boundary | Test | Result |
|---|---|---|
| Minimum anchorage | S550 X+: l_bd,B1 = 160 = 10φ floor; l_bd,B2 = 335.876 | as oracle |
| Poor bond | S550 with η1 = 0.7: 0 sections eligible; U = 1.036640 = Method A | as oracle |
| Unequal effective depths | S550: d_X = 432, d_Y = 416, each used in its own direction | pass |
| Moment reversal | N 300, M_y 300, D_f 3.0 (full contact): M_A ≤ 0 at X−, so A_sl = 0 | pass |
| Insufficient anchorage | FLX Y+: B1 = 0, B2 = 1, so A_sl = 0 | pass |
| Missing inputs | No RC12 result, seismic restriction, φ > 32 or f_ctk missing → fallback to A, or screening with an open item; never a PASS | pass |
| Excessive steel stress | A_s 150 mm²/m: σ_face > f_yd reported uncapped; A_sl = 0; open item; not a PASS; no fallback | pass |
| Axial force | H = 300 kN: N_t,A = H × fraction; σ_A rises by N_t/A_s exactly | pass |
| RC12 failure | HVY: RC12 not PASS → Method A trace; RC12 records reported once (4 records) | pass |
| Method C | traced "DIAGNOSTIC ONLY"; the result stays the Method A/B value | pass |
| Lever arm | z_A = min(stress block, z_el) = 402.005 mm, against 0.9d = 388.8 mm (S550 X+) | as oracle |

## 4. Consistency (item 11)

- **Sizing and manual design.** Both call `FootingPipeline.Evaluate`. A test confirms that the S550 sizing candidate at h = 500 and `Design()` give identical RC04 utilizations and eligible areas per section.
- **Grouping.** Common candidates evaluate each member through the same pipeline, so no separate path exists.
- **Directional pruning.** The B8/11A pruning oracle tests still pass. RC04 under Method B depends only on its own direction's bars and on RC12 for the same direction.
- **Reporting.** The report renders the stored RC04 trace. New test `RC04_report_carries_the_stored_eligibility_method_trace` checks this. The figure code reads RC12 `l_bd` only from RC12 records.

## 5. Changed expectations (no tolerance relaxed)

| Test | Before (EV-04) | Now | Reason |
|---|---|---|---|
| B8 `Thickness_governed_by_one_way_shear` | h 550 | Method A pinned: **550** (unchanged); Method B default: **500** | R01 F01-S550 h_req: A 550 / B 500 |
| B8 `Thickness_governed_by_punching` | at h 450, {RC04, RC06} fail | A pinned: {RC04, RC06}; B: {RC06} | the bars qualify at their actual stress |
| B8 `Budget_expiry_is_reported_honestly` | L2700-B2700-h550-X14@100-Y14@100 | B: L2700-B2700-h500-X16@100-Y16@100; A pinned: h550-X14 (unchanged) | as above |
| Reporting `Layout_places_every_footing_at_its_stored_coordinates` | hard-coded F1 width of 2.7 m | scale read from F1's stored L | the sample sizing now selects a different plan; the test measures coordinates, not the plan |
| EV-04 row 8.8 (U 1.0202541182879972; l_bd 682.01; l_avail 708; A_sl 0) | — | unchanged | RC12 is not PASS → Method A |

## 6. Open items for PM / Product Owner

1. P33 (0.15) and P34 (0.9) remain PendingVerification. Method B depends on RC12 and is inactive in production until they are verified.
2. Method selection is not exposed in the WPF form. The engine default is Method B with fallback, and Method A can be selected through `DetailingInput.ShearEligibility`. Adding a UI selector would be a scope decision.
3. The in-plane tension N_t is a conservative distributed-friction model. A refined model would need a PM decision.
4. Seismic combinations use Method A until a seismic basis for Method B is approved.
