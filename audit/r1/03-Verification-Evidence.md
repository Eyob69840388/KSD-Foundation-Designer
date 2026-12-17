# KSD-FD R1: engineering verification and benchmark evidence

## 1. Baseline and toolchain

| Item | Value |
|---|---|
| Audited baseline | `origin/research/ev-04c-r02` at 9e8ecda6af4efd2b47de913f3b3aa84a79fa3a18 (docs only after 12f2c68) |
| Code under test | 12f2c68144332db5ca084e92f94d5e14658a817f |
| Lineage | ded1072 (I01) → 08ef07e, c6c59d9, e6725ee (I02 evidence) → 12f2c68 (R02) → 923cf6d → 9e8ecda. Nothing merged to `main`. |
| Later developer commits | None as of 2026-12-17 (`git fetch`). Nothing awaits delta review. |
| OS / SDK | Windows 11 Pro 22621. .NET SDK 8.0.428, pinned by a `global.json` placed **outside** the repository. The machine default SDK 11.0.100 fails (AUD-R1-006). |
| Build (SDK 8) | `KSD.FoundationDesigner.sln`: 0 errors, against the compile-shape ETABS stub (no CSI DLL). |
| Regression (SDK 8) | **574 passed, 0 failed, 0 skipped**: Core 345, P0 101, Presentation 67, Persistence 31, Reporting 30. This equals the developer baseline. Passing tests are not evidence of compliance. |

## 2. Independent oracle

- **Location:** `audit/r1/oracle/Oracle.cs`, project `Ksd.Audit.Oracle`, net8.0, with **no reference to any KSD project**.
- **Source of the formulas:** written by the auditor from CES 149:2015 and CES 158:2015 and from first principles, not copied from the engine.

**Contents:**
- **Materials:**
  - f_cd = α_cc f_ck/γ_c with α_cc 0.85 and γ_c 1.5;
  - f_yd = 500/1.15;
  - f_ctm = 0.30 f_ck^(2/3);
  - f_ctd with α_ct 0.85 on the declared f_ctk,0.05;
  - f_bd = 2.25 η₁ η₂ f_ctd;
  - l_b,rqd = (φ/4)(σ_sd/f_bd);
  - k, v_min and V_Rd,c (§6.2.2, C_Rd,c = 0.18/γ_c).
- **Load transfer:** M′ = M + r × F, derived independently (EV-01 row 3.3).
- **Contact:**
  - closed form for full contact and uniaxial partial contact (L_c = 3(L/2 − e), q_max = 2N/(L_c B));
  - biaxial cases by a 1200 × 1200 midpoint grid with a finite-difference Newton solve, a different algorithm from the engine's Green-polygon integrals.
- **Row 8.8:** closed-form N′, A₀, the slab and backfill pressures, the section force and moment integrals, the bar counts and d_x/d_y.
- **Punching:**
  - a brute-force search over 400 000 control perimeters a ∈ (0, 2d] (§6.4.2–§6.4.4, Eq. 6.50, V_Ed,red);
  - Eq. 6.51, with W₁ for a rectangular column at distance a: W = c₁²/2 + c₁c₂ + 2c₂a + 4a² + π a c₁, and k = 0.6 for c₁/c₂ = 1.

## 3. Probe

- **Location:** `audit/r1/probe/Program.cs`, project `Ksd.Audit.Probe`.
- **What it does:** builds production engine inputs through the public API and runs the unmodified engine (TEST-ONLY profile `ETH-EC-2015-TEST-ONLY`, numerical verification only).
- **Output:** a comparison with the oracle in `evidence/probe-results.md`.
- **Reproduce:** from the repository root, with SDK 8:

```
dotnet build audit/r1/probe
dotnet run --project audit/r1/probe --no-build -- audit/r1/evidence/probe-results.md
```

**Tolerances:**

| Quantity type | Tolerance |
|---|---|
| Closed form | 1e-9 relative |
| Grid oracle | 2e-3 relative |
| Brute-force punching | 1e-3 relative (TOL-T09 class) |

## 4. Results (48 agree, 4 disagree, 13 observations)

| Area | Cases | Result |
|---|---|---|
| A1 reaction sign and moment transfer | F01 row 3.3 (My 270), F02 (My 324), and an end-to-end `ReactionImport.Map` with a plan rotation of 30° and a support 0.6 m above the founding level | 10/10 agree at 1e-9 |
| A2 rigid contact | Full contact (e = L/6, e = L/6 limit), uniaxial partial (e = 0.667: L_c 2.5, q_max 480, A 7.5), and two biaxial partial cases | 10/10 agree; biaxial q_max within 4e-7 and area within 2e-5 of the grid oracle |
| A3 row 8.8 (EV-02B corrected) | N′ SLS/ULS, GT01 SLS/ULS, GT02, RC04 X+ (V_Ed, V_Rd,c, U = 1.0202541, Method A → v_min), RC03 X+/Y+ m_Ed and M_Rd, §9.8.2.2 R/F_s/l_bd (U 1.0617), RC11 σ_s and w_k (0.4017 mm), RC10 2720 kN, RC09 v_Rdi 4.488 and U 0.10445 | 20/20 agree at 1e-9 |
| A4 concentric punching | Row 8.8 geometry, N = 2100: RC06 U 0.82268 (a* 0.5061 m), v_Rd(a*), RC07 v_Ed,0 2.5048 and v_Rd,max 4.488 | 4/4 agree |
| A5 F02 wall footing | N′, GT01-SLS, RC03 Y+ m_Ed, RC04 Y+ V_Ed; X± ends NotApplicable; RC06 NotVerified pending the declaration | 4/4 agree |
| D1 punching scope (defect probe) | The column moment cancelled at the base | 3 disagree. The engine misses the Eq. 6.51 β; **false PASS at N = 2500 and 2550** (AUD-R1-001) |
| D2 RC09 with joint tension | e = 0.25 m > c/2 | Engine PASS where the stress field is invalid (AUD-R1-002) |
| D3 A_s,min basis | Formula versus tabulated f_ctm | The engine equals the formula oracle; the table basis (EV-04 benchmark) differs by 1.35 % (AUD-R1-007) |
| D4 import completeness | 2 of 3 combinations unmapped | `Complete = True` (AUD-R1-004) |

**What the engine reports correctly:** on row 8.8 it reports the computed failures RC04 (U 1.020), RC11 (w_k 0.402 > 0.3) and RC12 (U 1.062). Its summary verdict is `Blocked`. These values agree with the oracle, so the engine does not hide them.

## 5. Hand verification (independent of both programs)

- **Row 8.8 corrected:**
  - N′_SLS = 1500 + 25·0.6·9 + 18·0.9·(9 − 0.16) = 1778.208 kN;
  - N′_ULS = 2100 + 1.35·(135 + 143.208) = 2475.5808 kN.
- **GT01-ULS:**
  - the action is applied at the founding level (z = 0), so M_base = 270 kN·m and e = 270/2475.58 = 0.10907 m;
  - A′ = (3 − 0.21813)·3 = 8.3456 m²;
  - U = 2475.58/(400·8.3456) = 0.74158.
- **RC04 X+:** l_bd = (16/4)(434.78/2.55) = 682.0 mm; with d 532 the need is 1214 mm > 708 mm, so v_min = 0.035 k^1.5 √f_ck = 0.39278 MPa and V_Rd = 626.86 kN.
- **Transfer row 3.3:** M_y = −(−225) + 0.6·75 = 270 kN·m.

## 6. ETABS evidence integrity (I02, committed)

| File | Recorded SHA-256 | Committed blob SHA-256 | Raw values versus row 3.3 |
|---|---|---|---|
| `row8/B06-reactions-20261208T180740Z.json` | c18ede30… | c18ede30… (match) | SLS1 F1 −50, F3 1500, M2 −150; ULS1 F1 −75, F3 2100, M2 −225 kN·m (N-mm converted). The transfer gives 75 / −2100 / 270 (oracle A1). |
| `row-r8-extract/B06-reactions-20261208T181016Z.json` | b5f33691… | b5f33691… (match) | 5 rows (cases and combos), read without a transaction after the R3 state change |

The Windows working-tree copies differ because of CRLF conversion (AUD-R1-010).

## 7. Limits of this evidence

**Not run:**
- no native ETABS (by instruction);
- no WPF GUI;
- no live persistence round-trip on a production profile.

**Not independently re-derived:**
- seismic GT01 (no profile values);
- settlement GT03 (always screening);
- EQU/UPL numbers (code reviewed only);
- the sizing and grouping optimizer (reviewed by reading and by its 345 Core tests only).

**Basis of the probe values:** they use TEST-ONLY candidate parameters (for example P10 = 0.5 and P31 = 0.40). The agreement verifies the formulas, not the national choices (release gate 1).
