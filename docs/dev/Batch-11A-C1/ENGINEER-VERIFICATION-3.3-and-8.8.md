# Batch 11A-C1: Engineer verification packages, rows 3.3 and 8.8

**Status: APPROVAL PENDING.** This document gives the values, equations and expected results so that a qualified engineer can verify them. The developer has checked them independently by recomputation (see §3), but that is not engineering approval. Fill in the sign-off boxes by hand. The calculations use the **TEST-ONLY** candidate code profile, so the result is PRELIMINARY and not for construction.

## 1. Row 3.3: reaction sign convention and transfer to the founding plane

### 1.1 Source values (confirmed from the original operator evidence)
**Source:** the ETABS 22.7 GUI Base Reactions table, read by the operator on 2026-12-07 and pasted verbatim into `evidence/batch-11a-windows/03-1-gui-base-reactions.txt` (branch `dev/eng-review-batch-11a`). File SHA-256: `73da6b84ea4540ff8315fb71d77c6dd49b566d3e8f3c9b91f86358c20abaabf2`.

The operator also found that the API values (Results.BaseReact) match this table (Results-Interim.md, row 3.1), and the `Live_snapshots` test passed on the live snapshots (row 3.2).

| Fixture | Combination | FX (kN) | FZ (kN) | MY (kN·m), about the global origin | MY about the footing centre | Package value | Status |
|---|---|---|---|---|---|---|---|
| F01 | ULS1 | −75 | +2100 | −225 | −225 (column at the origin) | −75 / +2100 / −225 | **Confirmed** |
| F02 | ULS1 | −90 | +1215 | −2092.5 | −2092.5 − (r_c × F)_y = −2092.5 + 1.5·1215 = **−270** | −90 / +1215 / −270 | **Confirmed** (MY now confirmed too) |
| F02 | SLS1 | −60 | +900 | −1530 | −1530 + 1.5·900 = −180 | (not used in 3.3) | recorded |

Here r_c = (1.5, 0, 0) m is the wall centre, and M_c = M_o − r_c × F, so (r_c × F)_y = −x_c·F_z = −1822.5 kN·m for ULS1.

**Still to attach:** the SHA-256 of the original `B06-reactions-*.json` / `B06-protection-*.json` snapshots. They are on the operator PC under `C:\KSD-11A\B06-evidence\` and are not on GitHub. The Windows session copies them, sanitized, to `evidence/batch-11a-c1/windows/`.

### 1.2 Convention
1. ETABS reports the reaction **on the structure**. The action **on the footing** is its negative: A = −R.
2. The action at the support joint S is moved to the footing centre O on the founding plane, a distance e = 0.6 m below the joint (fixture setting). The moment equation is **M_O = M_S + (r_S − r_O) × F**, with r_S − r_O = (0, 0, +e).
3. Signs: global axes; compression is negative Fz (downward on the footing).

### 1.3 Substitution
| Fixture | Action at S (kN, kN·m) | (r_S − r_O) × F | Action at O | Expected (B06 §6) | Tolerance |
|---|---|---|---|---|---|
| F01 | Fx = +75, Fz = −2100, My = +225 | (0, 0, 0.6) × (75, 0, −2100) = (0, **+45**, 0) | Fx = 75, Fz = −2100, **My = 270** | 75 / −2100 / 270 | 1e-6 relative (D3 registry) |
| F02 | Fx = +90, Fz = −1215, My = +270 (about the wall centre x = 1.5 m) | (0, 0, 0.6) × (90, 0, −1215) = (0, **+54**, 0) | Fx = 90, Fz = −1215, **My = 324** | 90 / −1215 / 324 | 1e-6 relative |

F02 closed form: the dead-load moments of the three 405 kN joint loads cancel about x = 1.5 m. The live load gives 1.5 × 60 = 90 kN at z = 3 m, so My = 3 × 90 = 270 kN·m, and 270 + 0.6 × 90 = 324 kN·m.

Automated check: `Live_snapshots_match_fixture_equilibrium_when_present` (Ksd.Core.Tests) runs the live snapshots through the import.

| Engineer sign-off, row 3.3 | Name | Date | Agree (Y/N) | Notes |
|---|---|---|---|---|
| | | | | |

## 2. Row 8.8: hand checks of one RC04 and one GT01 calculation

### 2.1 Case
These are the F01 benchmark actions at the founding plane (§1):
- **ULS1:** Fx = 75 kN, Fz = −2100 kN, My = 270 kN·m; γ_G = 1.35 on the self-weight and backfill.
- **SLS1:** Fx = 50 kN, Fz = −1500 kN, My = 180 kN·m.

The design is **manual**: L = B = 3000 mm, h = 600 mm, bottom T16@150 both ways (X bars outer). Column 400 × 400. Founding depth 1.5 m, cover 60 mm, f_ck = 30 MPa, γ_c = 25 kN/m³, backfill 18 kN/m³, no water, no surcharge. q_allow = 250 kPa (gross); q_Rd = 400 kPa.

Sizing finds no feasible candidate for this case, because R1 BLOCKS RC06 eccentric punching when moments act (row 8.3). That is why a fixed design is checked here. The engine's full output is in `evidence/batch-11a-c1/engine-trace-F01-B06-3000x3000x600.txt`.

**Weights.** Footing: 3·3·0.6·25 = 135 kN. Backfill over the full plan: 3·3·0.9·18 = 145.8 kN.
- N′_SLS = 1500 + 135 + 145.8 = **1780.8 kN**.
- N′_ULS = 2100 + 1.35·280.8 = **2479.08 kN**.

**Note for the engineer:** the backfill is taken over the full plan, without deducting the column area (0.16 m², 2.6 kN). Confirm that this is acceptable.

### 2.2 GT01-BEARING-SLS
| Step | Equation | Substitution | Engine | Unit |
|---|---|---|---|---|
| Mean pressure | N′/A | 1780.8 / 9 | 197.867 | kPa |
| Moment term | 6·M / (B·L²) | 6·180 / (3·3²) | 40.000 | kPa |
| p_max | N′/A + 6M/(BL²) | 197.867 + 40 | **237.867** | kPa |
| p_min | N′/A − 6M/(BL²) | 197.867 − 40 | 157.867 (> 0, full contact) | kPa |
| U | p_max / q_allow | 237.867 / 250 | **0.95147** | − |

Expected: U = 0.951467. Tolerance: 1e-6 relative. The formal status is NOT VERIFIED because the profile is TEST-ONLY.

### 2.3 GT01-BEARING-ULS (effective area, CES 158 Annex D)
| Step | Equation | Substitution | Engine | Unit |
|---|---|---|---|---|
| e_x | M / N′ | 270 / 2479.08 | 0.108911 | m |
| L′ | L − 2·e_x | 3 − 0.217823 | 2.782177 | m |
| A′ | L′·B′ | 2.782177·3 | 8.346532 | m² |
| R_d | q_Rd·A′ | 400·8.346532 | 3338.613 | kN |
| U | V_d / R_d | 2479.08 / 3338.613 | **0.742548** | − |

Expected: U = 0.742548 (PASS). Tolerance: 1e-6 relative.

### 2.4 RC04-ONE-WAY-SHEAR, governing section X+ (CES 149 §6.2.2)
| Step | Equation | Substitution | Engine | Unit |
|---|---|---|---|---|
| d | h − c − φ/2 (X bars outer) | 600 − 60 − 8 | 532 | mm |
| x_cr | column face + d | 0.200 + 0.532 | 0.732 | m |
| p(x) | N′/A + M·x / I_y, with I_y = B·L³/12 = 6.75 m⁴ | 275.453 + 40·x | | kPa |
| w_down | γ_G·(h·γ_c + 0.9·γ_s) | 1.35·(15 + 16.2) | 42.12 | kPa |
| V_Ed | B·∫(p − w_down)dx from 0.732 to 1.5 | 3·[233.333·0.768 + 20·(1.5² − 0.732²)] | **640.451** | kN |
| k | 1 + √(200/d) ≤ 2 | 1 + √(200/532) | 1.613139 | − |
| ρ_l | A_s / (b·d) ≤ 0.02 | (π·8²/0.150) / (1000·532) = 1340.41 / 532000 | 0.0025196 | − |
| v_Rd,c,1 | C_Rd,c·k·(100·ρ_l·f_ck)^(1/3) | 0.12·1.613139·(7.5587)^(1/3) | 0.379900 | MPa |
| v_min | 0.035·k^1.5·√f_ck | 0.035·2.04886·5.47723 | 0.392768 | MPa |
| V_Rd,c | max(v_Rd,c,1, v_min)·b_w·d | 0.392768·3000·532 / 1000 | **626.858** | kN |
| U | V_Ed / V_Rd,c | 640.451 / 626.858 | **1.02168** | − |

Expected: U = 1.021683, a **calculated FAIL** (shown under the formal NOT VERIFIED). Tolerance: 1e-6 relative.

C_Rd,c = 0.18/γ_c (P07) and k1 (P08) are **TEST-ONLY candidate values**. The engineer must confirm them against CES 149 national choices before any production use. They are unresolved in the production profile, so production shows BLOCKED here.

| Engineer sign-off, row 8.8 | Name | Date | GT01 agree (Y/N) | RC04 agree (Y/N) | Notes |
|---|---|---|---|---|---|
| | | | | | |

## 3. Developer recomputation
Every row above was recomputed independently from the input data, not from the engine output, and agrees with the engine trace to at least 6 significant figures. This is a consistency check only. It does not replace the engineer's check or the CES verification of P07 and P08.

## 4. EV-04 addendum (2026-12-08): row 8.8 regenerated after the EV-02B backfill correction

Sections 1 to 3 above are the **historical** trace. They are kept unchanged (EV-02 §3) and are reproduced by `EV02_T01_historical_reproduction_without_support_footprint`.

EV-02B deducts the column footprint from the backfill: V_soil = (9 − 0.16)·0.9 = 7.956 m³, giving W_b = 143.208 kN (2.592 kN less). This section is regenerated from independent closed-form values (`evidence/ev-04/ev04_benchmarks.py`). The engine (`Row_8_8_regenerated_after_backfill_correction_preserves_the_computed_RC04_failure`) agrees to 1e-9 relative. The historical values are **not** used as targets.

| Quantity | Historical | Corrected | Unit |
|---|---:|---:|---|
| Backfill W_b | 145.8 | 143.208 | kN |
| N′_SLS = 1500 + 135 + W_b | 1780.8 | 1778.208 | kN |
| N′_ULS = 2100 + 1.35·(135 + W_b) | 2479.08 | 2475.5808 | kN |
| SLS q_max / q_min (M = 180) | 237.867 / 157.867 | 237.578667 / 157.578667 | kPa |
| GT01-SLS U = q_max / 250 | 0.951467 | **0.9503146666666666** | − |
| e_x ULS = 270 / N′ | 0.108911 | 0.10906531509696633 | m |
| A′ = (3 − 2e_x)·3 | 8.346535 | 8.345608109418203 | m² |
| GT01-ULS U = N′ / (400·A′) | 0.742548 | **0.7415819097730736** | − |
| RC04 V_Ed (X+, d = 532 outer layer) | 640.451 | 639.5547648 | kN |
| RC04 V_Rd,c (v_min branch) | 626.858 | 626.8583025895385 | kN |
| RC04 U | 1.021683 | **1.0202541182879972** (calculated FAIL preserved) | − |

**EV-04 C, eligible tension steel (CES 149 Figure 6.3).** At the X+ section the bars extend 1500 − 732 − 60 = 708 mm. This is less than l_bd + d = 682.01 + 532 = 1214.01 mm, so A_sl,eligible = 0 and the v_min branch applies. v_min already governed historically (0.392768 > 0.379900 MPa), so V_Rd,c is unchanged.

Row 8.8 status:
- the correction is implemented and tested;
- the **engineer sign-off stays PENDING**;
- P07/P08 are still TEST-ONLY candidates;
- production stays BLOCKED / NOT VERIFIED.

| Engineer sign-off, row 8.8 (corrected) | Name | Date | GT01 agree (Y/N) | RC04 agree (Y/N) | Notes |
|---|---|---|---|---|---|
| | | | | | |
