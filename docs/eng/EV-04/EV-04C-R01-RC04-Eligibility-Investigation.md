# KSD Foundation Designer | EV-04C-R01 — RC04 reinforcement eligibility investigation

**Rev 01 — 2026-12-08.** Branch `dev/ev-04c-r01-rc04-eligibility`, based on `dev/ev-04-engineering-correction` @ 2daf80a.

**Status:** research only. Method B is **not implemented** in production. That needs PM review and Product Owner approval. Production activation and Batch 11B stay blocked, and R1 scope is unchanged.

**Evidence:**
- Script: `evidence/ev-04c-r01/rc04_eligibility_study.py` (independent closed form; never imports or calls the engine).
- Output: `evidence/ev-04c-r01/rc04_eligibility_output.md` (tables plus an unrounded CSV of all 56 sections).

## 1. Clause review

**Source status:**
- CES 149:2015 is an adaptation of EN 1992-1-1:2004. Clause numbers below are the printed EN/CES numbers.
- EV-03 (supplied text, status T) quotes §6.2.2(1) with Figure 6.3, §8.4.2–4 and §9.8.2.2 with Figure 9.13.
- §6.2.1(7), §6.2.2(5) and §9.2.1.3 are **not** quoted in EV-03. Their content below follows the EN 1992-1-1:2004 basis and must be confirmed against the controlled CES 149 copy (blocker R1-1). No CES text is reproduced here.

| Clause | Content relevant to eligibility | Consequence for RC04 |
|---|---|---|
| §6.2.1(7) | The longitudinal tension reinforcement must be able to resist the additional tensile force caused by shear (reference §9.2.1.3). | Shear eligibility cannot use a tension force smaller than the shifted (shear-enhanced) force. |
| §6.2.2(1), Figure 6.3 | A_sl is the tension steel extending ≥ l_bd + d beyond the section considered. | The "+d" is the geometric allowance for the inclined crack. l_bd is the design anchorage length of that steel. |
| §6.2.2(5) | For longitudinal reinforcement in the flexurally cracked region, the M_Ed line is shifted by a_l = d in the unfavourable direction (members without shear reinforcement; see §9.2.1.3(2)). | For footings without links, the shear-induced extra tension is represented by the shift a_l = d. The ΔF_td = 0.5·V_Ed·cot θ form belongs to members *with* shear reinforcement (§6.2.3(7)) and is not applicable. |
| §8.4.3 | l_b,rqd = (φ/4)(σ_sd/f_bd), where σ_sd is the design stress of the bar **at the position from which the anchorage is measured**. | The code itself measures the anchorage from a position with an actual design stress; full yield is not mandatory. |
| §8.4.4 | l_bd = α1…α5·l_b,rqd ≥ l_b,min = max(0.3·l_b,rqd, 10φ, 100 mm) in tension. | With low stress, l_bd = l_b,min, i.e. 10φ for φ ≥ 10. The minimum length always applies. |
| §8.4.2 | f_bd = 2.25·η1·η2·f_ctd. Bottom bars of a footing are in good bond conditions (η1 = 1). | Applied with η1 = 1, η2 = 1 (φ ≤ 32). No α reduction is credited. |
| §9.8.2.2, Figure 9.13 | Footing edge anchorage: F_s = R·z_e/z_i for the ground-pressure resultant R over a strip x from the edge (z_i = 0.9d, e = 0.15b, x_min = h/2 for straight bars). | This is a model for the **end** anchorage at the free edge (strut-and-tie behaviour), not for the force at the RC04 section. It cannot by itself establish RC04 eligibility. Because the tie force in a footing does not decay like the beam moment, it must hold **concurrently** (RC12 FootingAnchorage PASS for the same combination). |

## 2. Methods

At every RC04 section A, which lies at d from the support face in both directions and on both sides:

- **A (implemented; conservative reference).** σ_sd = f_yd. Eligible if l_avail ≥ l_bd(f_yd) + d.
- **B (actual stress, including the shear-related tension).** The envelope of two anchorage requirements, both using the shifted moment line (a_l = d):
  - **B1, Figure 6.3 literally.** At A + d the shifted tension is M(A)/z, so σ_A = M(A)/(z·A_s). Need l_avail ≥ l_bd(σ_A) + d.
  - **B2, at the section A.** The shifted tension is M(A − d)/z = M(face)/z, so σ_face = M(face)/(z·A_s). Need l_avail ≥ l_bd(σ_face).
  - Eligible only if B1 **and** B2 hold.
  - σ is capped at f_yd. If σ_face > f_yd, flexure is inadequate and B gives no relief.
  - z = d(1 − 0.5ω), the yield lever arm, which is conservative for σ < f_yd.
- **C (diagnostic only).** All provided steel counts. This was the engine behaviour before EV-04.

**Common basis:**
- Loads follow the EV-02B corrected KSD convention: γG = 1.35 on slab and backfill, D_f = 1.5 m, γc 25, γs 18.
- Rigid linear contact; all fixtures are in full contact.
- f_ctk,0.05 from Table 3.1.
- Cover 60 mm; straight bars ending at cover.
- V_Rd,c both branches with the ρ_l cap of 0.02.

**Cross-checks against the engine:**
- Method A reproduces row 8.8 exactly: U = 1.0202541182879972, the same as the engine's EV-04 test.
- Method A reproduces the 500 → 550 mm sizing case: U(500) = 1.0366, U(550) = 0.8968.
- Method C gives 500 mm, matching the pre-EV-04 engine.

## 3. Results (15 fixtures: 12 F01, 3 F02)

Utilisation is at the fixture thickness, governing section per method. "h_req" is the minimum thickness for RC04 alone, with the same bars, in 50 mm steps. The full section data (σ, l_bd, l_avail, eligible A_sl, V_Ed, V_Rd,c) is in the output file.

| Fixture | Description | U A | U B | U C | h_req A / B / C (mm) | Concrete saved B vs A (m³) |
|---|---|---:|---:|---:|---|---:|
| F01-R88 | row 8.8 | 1.0203 | 1.0203 | 1.0203 | 650 / 650 / 650 | 0 |
| F01-S550 | 500 → 550 sizing case | 1.0366 | 0.8938 | 0.8938 | 550 / 500 / 500 | 0.450 |
| F01-LOCK | 3200×2400 locked plan, T16@100 | 1.0677 | 0.9781 | 0.9781 | 650 / 600 / 600 (all edge → punching BLOCKED) | 0.384 |
| F01-P40 | punching-governed, C40/50 | 0.8750 | 0.8750 | 0.8750 | 450 / 450 / 450 | 0 |
| F01-FLX | flexure-governed, T16@200 | 0.6112 | 0.6112 | 0.6112 | 550 / 550 / 550 | 0 |
| F01-SML | 2.0 m, C25/30, T12@150 | 0.7814 | 0.7814 | 0.7814 | 350 / 350 / 350 | 0 |
| F01-LRG | 4.0 m, 4000 kN, T20@150 | 0.9587 | 0.9238 | 0.9238 | 800 / 800 / 800 | 0 |
| F01-HVY | T25@100 (high ρ) | 1.1861 | 1.1063 | 0.7745 | 650 / 450 / 450 | 1.800 |
| F01-LGT | T12@200, C20/25 (σ_face > f_yd: flexure inadequate) | 1.0643 | 1.0643 | 1.0643 | 600 / 600 / 600 | 0 |
| F01-ECC | My 400 kN·m | 1.0702 | 1.0702 | 1.0561 | 650 / 650 / 650 | 0 |
| F01-RCT | 3600×2600 | 1.2040 | 1.2040 | 1.2040 | 750 / 750 / 750 (edge) | 0 |
| F01-BIX | biaxial, C25/30, T20@200 | 1.2059 | 1.2059 | 1.1462 | 700 / 700 / 700 | 0 |
| F02-NAR | wall 0.25, B 1.8 | 0.4660 | 0.4660 | 0.4660 | 300 / 300 / 300 | 0 |
| F02-WID | wall 0.30, B 2.6 | 0.7915 | 0.7724 | 0.7724 | 450 / 400 / 400 | 0.390 |
| F02-ECC | wall, Mx 120 kN·m | 0.7009 | 0.7009 | 0.6529 | 400 / 350 / 350 | 0.360 |

For F02, "edge" means the wall runs the full footing length, so punching is NOT APPLICABLE or BLOCKED by geometry (B11). It is not a sizing consequence.

**Findings:**
1. **B never exceeds C and never falls below A.** It recovers the historical thickness in all 15 fixtures. The thickness penalty of A, between 50 and 200 mm, appears in 5 of 15 fixtures.
   - The largest penalty is F01-HVY: 650 vs 450 mm, 1.8 m³. With heavy reinforcement, A discards all the steel, while B keeps it because the actual stress is low (σ_face ≈ 110 MPa, l_bd = l_b,min = 250 mm).
2. **Where v_min governs, the methods give the same U.** This applies to row 8.8, FLX, SML and P40 at its thickness. Under B, row 8.8 is still **ineligible**: B1 needs 722 mm > 708 mm available. Its outcome is unchanged (U = 1.0203, calculated FAIL).
3. **B is not a blanket relaxation.**
   - In HVY, ECC, BIX and F02-ECC, the B1 requirement (l_b,min + d) or B2 (σ_face) still excludes steel that C would count. HVY U 1.106 vs 0.775; BIX 1.206 vs 1.146.
   - For short projections, l_b,min = 10φ plus d is the binding limit. Larger bar diameters lose eligibility first.
4. **3200×2400 locked plan:** with T16@100 every method needs h ≥ 600. At that thickness the 2d punching perimeter reaches the edge (punching BLOCKED). B alone does not make this plan feasible with these bars. The historical feasibility came from the sizer choosing heavier bars under C. Under B those heavier bars are only partly eligible; a bar-by-bar engine sizing run would be needed to confirm.
5. F01-LGT shows that the flexure check (RC03) still controls when σ_face > f_yd. B correctly gives no credit there.

## 4. Can the footing-specific model (§9.8.2.2) support RC04 eligibility?

**Not on its own.**
- Figure 9.13 gives the tie force for the anchorage length within the edge strip x. It does not provide the stress at the RC04 section.
- The strut-and-tie reading behind §9.8.2.2 also warns that the tension near the edge can exceed the beam-theory value. That is a reason to keep B2 (σ from the face moment) and to require RC12 FootingAnchorage to PASS concurrently.
- §9.8.2.2 is therefore a **necessary companion check**, not a substitute for the Figure 6.3 / §8.4.3 eligibility rule.

## 5. Recommendation for the PM / Product Owner decision

1. Keep **A** as the implemented conservative reference. It is the current production behaviour.
2. Method **B** (envelope B1 ∧ B2, a_l = d, σ ≤ f_yd, good bond, α = 1, l_b,min enforced) is consistent with the clause set reviewed. It would be acceptable for R1 provided **all** of the following hold:
   - (a) §6.2.1(7), §6.2.2(5) and §9.2.1.3(2) are confirmed in the controlled CES 149 copy;
   - (b) RC12 FootingAnchorage (§9.8.2.2) passes for the same combination, otherwise eligibility is withheld;
   - (c) the trace reports σ_A, σ_face, z, l_bd for B1/B2, l_avail and the decision;
   - (d) the engineer approves the yield-lever-arm simplification;
   - (e) the eligibility of every bar layer and direction uses that layer's d and A_s.
3. **C** is never used for a result. It stays diagnostic only.
4. **If B is approved**, implement it in a separate change, EV-04C-I01:
   - add `ShearSteelAnchorage` method selection;
   - make the TEST-ONLY default A until the profile authorizes B;
   - turn these 15 fixtures into engine regression tests;
   - rerun the sizer benchmarks.

   The engine outcomes changed in EV-04 would then return toward their pre-EV-04 values only where B shows relief (S550 → 500, Budget/Locked cases to be recomputed).

## 6. Open items (precise)

| ID | Item |
|---|---|
| R1-1 | Confirm the CES 149 text of §6.2.1(7), §6.2.2(5) and §9.2.1.3(2) (not quoted in EV-03). The user can verify locally; PDFs are never committed. |
| R1-2 | Engineer acceptance of z = d(1 − 0.5ω) versus the cracked-section z at the actual stress. |
| R1-3 | Engineer decision on whether B2 (σ at the section from the face moment) is required in addition to the literal B1. This study recommends yes. |
| R1-4 | Product Owner approval before any production implementation of B. |

## 7. Regression and gates

- No production code changed in this investigation.
- The 512-test baseline from EV-04 (2daf80a) is unchanged; no rerun is needed for documentation-only changes.
- All unresolved gates are preserved.
- The Windows real-API acceptance runbook is prepared at `docs/dev/EV-04/WINDOWS-REAL-API-ACCEPTANCE-RUNBOOK.md`. Per the PM instruction, the final regression runs only after the RC04 methodology decision.
