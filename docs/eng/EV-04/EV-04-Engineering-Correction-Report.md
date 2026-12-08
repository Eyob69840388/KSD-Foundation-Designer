# KSD Foundation Designer | EV-04 Engineering Correction Report

**Rev 01 — 2026-12-08.** Branch `dev/ev-04-engineering-correction`, based on `docs/ev-controlled-rev00` @ 3818913, which itself sits on `dev/batch-11a-c1` @ 7ac00cc (Rev H).

**Status: implementation complete, stopped for PM review.**
- Production activation: **NO**.
- Main merge: NO.
- Batch 11B: not started.
- R1 scope: unchanged (F01/F02).

## 1. Controlling documents (verified unchanged, committed in 3818913)

| File | Bytes | SHA-256 |
|---|---:|---|
| docs/eng/EV-02/EV-02-Rev00.md | 5933 | 9900e6c4bb6a7477d8328075bd8e038f1c7e90e06152da68ad98795a7c28c525 |
| docs/eng/EV-03/EV-03-Rev00.md | 15898 | 17308b584a79def3448df94620ccecaa40d4323f6e5e76fae0112c76f93fd4ec |
| docs/eng/EV-03/EV-03-PR-Rev00.md | 6942 | b90618794836156caa2d0d50d72ff419666a7b6a31f0fd44883f37ede7c07d3c |
| docs/eng/EV-04/EV-04-Rev00.md | 8699 | 870300fdfd8a929f5b71a360f6713dde01b6802c85d3b9e94447f59dac60e7c6 |

`docs/ev-controlled-rev00-1` (f5185f1) is a duplicate upload. It holds byte-identical files under an extra path prefix and was not used. No CES PDF is in the repository.

## 2. Approval history carried forward

- **EV-01 / row 3.3:** reaction transfer, approved for the tested benchmarks.
  - F01: My = 225 + 45 = 270 kN·m.
  - F02: My = 270 + 54 = 324 kN·m.
  - Unchanged by EV-04.
- **EV-02 / row 8.8:** the historical benchmark is approved as a trace comparison. The correction stays **pending** until it has been tested (done here) and signed off (not given).
  - The historical values are reproduced (§4).
  - The values are then regenerated with the corrected backfill.
  - The historical figures are not used as post-correction targets.
- No production compliance is signed.

## 3. Changed checks and code

| # | Change | Disposition | Files | Effect |
|---|---|---|---|---|
| 1 | **EV-02B backfill volume.** The pipeline now deducts the support footprint, clipped to the plan, from the backfill and surcharge area: V_soil = (L·B − A_support)·H. An explicit engineer stem is kept unchanged, and the caller's input is never modified. | ALG | `FootingPipeline.WithSupportStem`, `FootingPipeline.Evaluate`, `LoadAccounting` assumption text | Applies to every check that consumes load accounting (GT01–GT03, AC01, RC03–RC12). Example: N′ drops by γ·H·A_s·γG. |
| 2 | Sizing geotechnical pre-screen uses the same corrected loads. The pruning oracle found the inconsistency: the search had pruned a feasible candidate. | ALG | `Sizing.GeotechFailure` | Search optimum = brute force again. |
| 3 | Stem footprint validation: the footprint must be finite and positive and lie inside the plan, so no negative soil volume is possible (EV02-T07). | APPL | `LoadAccounting.Validate` | Invalid geometry is rejected with a reason. |
| 4 | **RC04 eligible tension steel (CES 149 §6.2.2(1), Figure 6.3).** Only bars extending ≥ l_bd + d beyond the critical section count in ρl; otherwise A_sl = 0 and the v_min branch applies. l_bd uses straight bars, good bond, α = 1 and σ_sd = f_yd (conservative). It comes from the existing bond data (P02/P03/P04/P05 + engineer f_ctk,0.05). If l_bd is unavailable, eligibility is NOT VERIFIED (screening) and the computed failure is kept. New trace: l_bd, l_avail, A_sl,eligible. | ALG | `RcChecks.ShearSteelAnchorage`, `OneWayShear.Evaluate`, `Detailing.ShearAnchorage`, pipeline | See §6, design impact. |
| 5 | **P10 punching-face candidate** {0.4, 0.5} → {0.5}. The production value stays null (PD-1). 0.4 is a diagnostic only. | PARAM | `CodeProfiles` seed | TEST-ONLY RC07 v_Rd,max = 0.5·ν·f_cd (4.488 MPa for C30/37). |
| 6 | TEST-ONLY interface cohesion P31 ("rough") 0.45 → 0.40 (EV-03-PR H01). | PARAM (TEST-ONLY) | `TestOnlyProfile.FixedTestValues` | RC09 TEST-ONLY resistance is slightly lower. |
| 7 | **Undrained sliding** uses the actual compressed contact area A_c, not the bearing effective area A′. It is capped at 0.4·V_d unless water/air access to the interface is excluded with a justification (CES 158 §6.5.3). New input: `UndrainedInterfaceGapExcluded` + `UndrainedInterfaceGapJustification`. | ALG | `Geotechnical.Sliding`, `GeotechnicalInput` | The default is now capped. Partial contact uses A_c (7.5 m², not 5 m² in the I.My1200 fixture). |
| 8 | GT01-ULS warning when e > L/3 or e > B/3 (CES 158 §6.5.4 special precautions). It is a warning, not an automatic failure. | APPL | `Geotechnical.BearingUls` | Trace `large_eccentricity`. |
| 9 | Seed version 0.2.0-draft → **0.2.1-draft**. Hash 0191473f1bd6ad312f5ea648f3b83998fe7d50865fbc806ee3f5b63213a36e5d → 4e997d7d8e4e1d17ee5b20c12c76da25eb7e6cefb89f0e2d94f8253b451bd8ba. | PARAM | `CodeProfiles` | No silent migration. Stored revisions keep their own profile hash. New revisions carry the new hash. |

**Unchanged by design:**
- check IDs;
- eccentric punching (BLOCKED);
- seismic route provenance (no automatic capacity actions or scaling);
- EN 1998-5 status (supplementary; CES 160-5 unavailable);
- source-model protection;
- read-only ETABS safeguards.

## 4. Independent benchmarks

The script is `evidence/ev-04/ev04_benchmarks.py`, run with `python3 -I`. It uses closed-form calculations only and never imports or calls the engine. Its output is in `evidence/ev-04/ev04_benchmarks_output.txt`: 115 values, with 59 expectation checks PASS and 0 FAIL.

The engine is compared with these values in `tests/Ksd.Core.Tests/EV04_EngineeringCorrectionTests.cs` (20 test cases) and `EV04_TestOnlyCandidateTests` (1). Tolerance is 1e-9 relative unless stated; the rigid-contact iteration uses 1e-6. No tolerance was relaxed and no rounded display value is used as an oracle.

| Fixture | Independent value | Engine | Result |
|---|---|---|---|
| EV02 dry backfill (9 − 0.16)·0.9·18 | 143.208 kN; difference 2.592; ×1.35 = 3.4992 | same | PASS |
| 8.8 historical N′ SLS / ULS (no footprint) | 1780.8 / 2479.08 kN | same | PASS (T01) |
| 8.8 corrected N′ SLS / ULS | 1778.208 / 2475.5808 kN | same | PASS |
| 8.8 corrected GT01-SLS U (q_max 237.578667 / 250) | 0.9503146666666666 (historical 0.95147) | same | PASS |
| 8.8 corrected GT01-ULS U | 0.7415819097730736 (historical 0.74255) | same | PASS |
| 8.8 corrected RC04 (X+, d = 532 outer layer) | V_Ed 639.5547648 kN; V_Rd,c 626.8583026 kN; **U = 1.0202541182879972** (historical 1.0216831) | same; computed **FAIL** preserved | PASS |
| 8.8 RC04 eligibility | l_avail 708 mm < l_bd + d = 682.01 + 532 → A_sl,eligible = 0; v_min already governed, so V_Rd,c is unchanged | same | PASS |
| Groundwater total vs effective (z_w 1.2 / 0.6 / 2.0 m) | effective = total − U: 251.721 / 204.051 / 278.208 kN | same | PASS (3 cases) |
| Eccentric support backfill centroid | x̄ = −A_s·x0/(A − A_s) | same | PASS |
| Shear b1000 d500 C30/37 | A_sl 1000: 199.922059 (v_min); 3000: 256.694627 (v1); 12000: 383.450840 (ρ cap); A_sl 0: 199.922059 | same | PASS |
| Eligibility boundary | 800 mm = 300 + 500: counted; 300.001: not counted | same | PASS |
| l_bd Ø16 C30/37 full yield | 682.0119352 mm (f_bd 2.55; poor bond 1.785 → 974.30) | same | PASS |
| Punching face 0.5·ν·f_cd | 4.488 MPa (0.4 → 3.5904, diagnostic) | same | PASS |
| Perimeter U at a = d / 2d | 0.8266641496 / 0.5224769243; uniform-relief numerical/analytic = 1.000 | same | PASS |
| Cover S4 XC2 Ø16 Δ10 | blinding 40: 60 acceptable; direct soil 75: 60 FAILS; unknown casting not PASS | same | PASS |
| Undrained A_c 9 m², c_u,d 100, V 1000 | raw 900; capped 400; justified 900; partial contact A_c 7.5 m² | same | PASS |
| Contact N 1800, My 300 / 1200; biaxial e = 0.3 | 266.667 / 133.333 kPa; 480 kPa, A_c 7.5 m²; index 1.2 → partial | same | PASS |
| Large eccentricity | My 1200: no warning (e = 0.667 ≤ 1.0); My 2000: warning e/L = 0.370 | same | PASS |

Fixtures computed in the script but **not** wired to a new engine change (the existing algorithms are unchanged and covered by existing tests): materials, minimum steel, bond/laps α6, interface v_Rdi 1.762029 MPa, local bearing 2720 kN, seismic γRd/Ω arithmetic.

## 5. Regression and build

| Suite | Baseline (7ac00cc) | EV-04 |
|---|---:|---:|
| Core | 299 | 319 |
| Persistence | 31 | 31 |
| P0 | 70 | 70 |
| Presentation | 62 | 63 |
| Reporting | 29 | 29 |
| **Total** | **491** | **512 passed, 0 failed, 0 skipped** |

- Release build of the full solution, net48 WPF and tools included (Linux, compile-shape stub): **0 errors, 0 warnings**.
- The real ETABS API build and the Windows rerun were not performed. No ETABS code changed. A rerun needs PM authorization (EV-04 §5).
- Log summary: `evidence/ev-04/regression-summary.txt`.

**Existing tests whose expected values changed.** Each is explained; none was weakened.

| Test | Old | New | Reason |
|---|---|---|---|
| B8 `Reinforcement_governed_by_flexure_hand_calculation` | m_Ed = 2100/3.4²·1.4²/2 = 178.03 | (2100 − 1.35·18·0.8·0.36)/3.4²·1.4²/2 = 177.434 | Corrected backfill hand calculation |
| B8 `F01/F02 sizing … bearing hand calculation` | A ≥ N/(q_a − γc·h − γs·H) | A ≥ (N − γs·H·A_s)/(…) | Corrected backfill; outcomes unchanged |
| B8 `Thickness_governed_by_one_way_shear` | h 500 | h 550 (500 fails RC04 only) | Eligible-steel rule |
| B8 `Thickness_governed_by_punching` | {RC06} fails at 450 | {RC04, RC06} fail at 450; 500 still governed by RC06 | Eligible-steel rule |
| B8 `Larger_thickness_does_not_always_improve…` | 2700/500 feasible | 2700/600 feasible; 700 still BLOCKED | Eligible-steel rule |
| B8 `Locked_geometry_is_respected…` | lock 3200 × 2400 | lock 3200 × 2800 | 3200 × 2400 has no R1-feasible h now: RC04 fails ≤ 600; from 650 the 2d perimeter reaches the edge (BLOCKED) |
| B8 `Budget_expiry_is_reported_honestly` | L2700-h500-X16@100-Y16@100 | L2700-h550-X14@100-Y14@100 | Eligible-steel rule |
| B3 C04 / gate tests | implicit: all steel counted | explicit fixture anchorage `B3.Anchored` (C04 historical basis) | The rule now needs eligibility declared |
| D2 `P10` candidates | {0.4, 0.5} | {0.5} | EV-03-PR D04 |
| B11A `Seed.Version` | 0.2.0-draft | 0.2.1-draft | Version bump |
| B10 graphics | governing RC04 section assumed in x | either direction accepted | The governing direction of the sample changed |

## 6. Design impact requiring engineer/PM attention

The RC04 eligible-steel rule follows the EV-03 §4 text literally. It uses σ_sd = f_yd because no reliable actual-stress route is approved. For ordinary pad footings, the straight length beyond the d-section (projection − d − cover) is usually shorter than l_bd + d. The provided bending steel therefore no longer raises V_Rd,c above the v_min branch. Thicker sections result in several sizing benchmarks (500 → 550 mm), and some locked plans become infeasible within the R1 punching domain.

The rule is conservative and approved. Before production activation, the engineer should still confirm two things:
1. The full-yield l_bd basis.
2. Whether an actual-stress l_bd route (σ_sd from the section moment at the bar location) should be authorized. This would be a new methodology decision; it is not implemented.

Row 8.8 is unaffected in outcome: v_min governed before and after.

## 7. Parameter status

The production seed is unchanged in substance. No pending value was populated, and every PendingDecision / PendingVerification row stays null. Two TEST-ONLY values changed: P10 → 0.5 and P31 rough → 0.40. The register is in `docs/eng/EV-04/Controlled-Parameter-Register-Rev01.md`, and the full mapping is in the implementation matrix.

## 8. Remaining blockers (precise)

1. **CES national choices and amendments:**
   - the National Annex / amendment status and controlled-copy applicability of CES 149/158/160 (all T/N rows);
   - the CES 141/142 action factors (accidental/SLS keyed γc/γs rows);
   - CES 159.
2. **CES 160-5 / ES EN 1998-5:2015:** unavailable. Seismic geotechnical checks (GT01-SEISMIC, seismic sliding, tie forces) stay BLOCKED / NOT VERIFIED; EN 1998-5:2004 is supplementary only.
3. **Geotechnical project basis:**
   - the design approach DA1/DA2/DA3 (P12, PD-2);
   - q_Rd, tan δd and c_u,d with provenance;
   - settlement by external calculation or justified simplified route;
   - the characteristic + γR route is not implemented.
4. **Eccentric punching:** the full internal perimeter methodology (Eq. 6.51, W, Table 6.1 k, biaxial combination) and an independent benchmark. RC06 with moments stays BLOCKED; edge/corner/truncated perimeters stay BLOCKED.
5. **Analytical domain calibration/holdout** and the rigid-foundation applicability (§6.8): no rigidity threshold was added.
6. **Self-weight provenance at import (B6):** the Workspace/Import paths set "imported action includes foundation weight/backfill/surcharge" = false without a per-import declaration. The engine already rejects unknown flags. A UI/import declaration with provenance is needed before verified status.
7. **RC04 actual-stress anchorage route:** an engineer decision (§6).
8. **Keyed parameter rows not encoded:**
   - Table 4.4N durability (engineer c_min,dur input instead);
   - P22/P31/P32 rows (pending);
   - concentrated/secondary spacing rows;
   - accidental/SLS material factors.
9. **Native ETABS:**
   - single-instance attach;
   - "Active instance for API";
   - a successful PID reaction extraction with available results;
   - a Windows rerun of this branch (after PM authorization).
10. **Row 3.3 / 8.8 formal sign-off**, formal production profile authorization, Batch 11B and final R1 acceptance.

## 9. Evidence paths

- `docs/eng/EV-04/EV-04-Parameter-and-Implementation-Matrix.md`
- `docs/eng/EV-04/Controlled-Parameter-Register-Rev01.md`
- `evidence/ev-04/ev04_benchmarks.py`, `ev04_benchmarks_output.txt`, `regression-summary.txt`
- `tests/Ksd.Core.Tests/EV04_EngineeringCorrectionTests.cs`; `tests/Ksd.Presentation.Tests/Batch11AC1_TestProfileTests.cs` (EV04_TestOnlyCandidateTests)
- `docs/dev/Batch-11A-C1/ENGINEER-VERIFICATION-3.3-and-8.8.md` §EV-04 addendum
- `outputs/R1-Status-and-Task-Queue.md` Rev I
