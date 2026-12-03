# Batch 07 Report: F01/F02 Engineering Completion and Module Packaging (R1)

Branch `dev/batch-07-f01-f02-engineering`, branched from `e857fb1`. Not merged.
B1–B12 are implemented as **owner-approved methods**. Every new code coefficient is a profile parameter that is **PENDING VERIFICATION (null)** in the seed profile, so the checks that depend on it return BLOCKED. Nothing unverified is active. The benchmarks use a test-only profile built from the informational candidate values.

## 1. Implemented

| Item | Implementation |
|---|---|
| Registry CDR-0.3 (B12) | RC09, RC10, RC11, RC12-ANCHORAGE, RC12-SPACING, RC13 and GT03 are registered. Each has ID/version, clause, parameters, inputs, applicability, method, acceptance and benchmarks (`CheckDefinitionMetadata`, `verified = false`) |
| Profile parameters | P18–P27 and P29–P40 are added as `PendingVerification` (a value is rejected). Candidate values are informational only |
| B1 | Static ULS partial contact is no longer blocked when no fraction is given. The optional fraction is range-checked (0 < f ≤ 1); contact below it is a FAIL. Missing geotechnical acceptance (with provenance) gives NOT VERIFIED with U retained, never PASS |
| B2 | The seismic minimum contact needs a justification and range validation; no default (BLOCKED otherwise) |
| B3 | Both conventions are labelled "owner-approved B3"; the convention source (report reference) is traced |
| B4/B5 | A_s,min = max(P39·f_ctm/f_yk, P40)·b_t·d, per layer and direction, using the actual bars and actual d. A_s,max = P19·A_c per direction. The top layer is checked only when it is required tension reinforcement; otherwise it is NOT APPLICABLE, with the reason |
| B6 | §9.8.2.2: at x = min(h/2, projection), F_s = R·z_e/z_i (P33/P34), per ULS/seismic combination, using the actual bars. The full-yield screen is kept in the trace. Also covered: required top bars (poor bond); column or wall starters; laps (α6, l0,min); hooks treated as straight. Unsupported geometry is BLOCKED. F02 bars along a full-length wall are NOT APPLICABLE |
| B7 | The 0.7·f_ctm fallback is removed. The engineer must supply f_ctk,0.05 with justification and provenance; otherwise the check is BLOCKED (P18 table pending verification) |
| B8 | Full §7.3.4 method: h_c,ef, ρ_p,eff, ε_sm − ε_cm, k_t (load duration), s_r,max including the wide-spacing rule, w_k and U. w_max needs provenance. The not-required rule needs a justification (NOT APPLICABLE) |
| B9 | Clear spacing max(P26·φ, d_g + P27, 20); s_max = min(P23·h, P24); φ_min P25; vertical fit of the mats. The catalogue is a traced preference only |
| B10 | Exposure class, structural class, c_min,dur, Δc_dev, special minima and casting condition. Prepared-ground and against-soil minima (P29/P30) apply to c_nom. A shortfall is a FAIL and is not waivable (P17 is a preference only) |
| B11 | Applicability table `CAR-0.1` for all 18 CCS-0.1 checks. F02 punching depends on geometry: a full-length wall is NOT APPLICABLE (RC04 governs); an end margin ≥ 2d is evaluated; 0 < margin < 2d is BLOCKED. CCS-0.1 is marked as the owner-approved basis, not activated |
| Settlement and interface shear | GT03 uses an engineer-declared settlement against a limit, both with provenance (screening only). RC09 checks compression joints, v_Rdi = c·f_ctd + μσ_n + ρf_ydμ (P31/P32). The 0.5νf_cd limit is open, and tension joints are BLOCKED |
| Seismic (PD-4) | Explicit R1 restriction. Seismic RC checks (RC03/04/06/07/10/12/09) are BLOCKED unless the action basis (capacity-design derived or elastic non-dissipative) is declared with provenance. KSD does not derive capacity-design actions |
| Constructibility | One finite arrangement is used everywhere. The layer and mat fit is checked; a non-fitting layout gives no actual layout (BLOCKED) |
| Packaging | `F01ColumnFootingModel` and `F02WallFootingModel` provide `Validate()`, `ToDesignInput()` (which refuses invalid models) and `Design()`. `FootingDesignSummary` gives the gated status, computed status, U, governing case and an **underlying-failure flag** per check, plus the registry and applicability versions |

### Batch 06 follow-ups

| # | Follow-up | Status |
|---|---|---|
| 1 | Unsupported RSA and non-concurrent combinations | Done. Every rejection states the R1 restriction (`ReactionImport.UnsupportedNotice`) |
| 2 | Automatic wall grouping | Done. `WallSupportGrouping.Propose` groups by elevation, gap and collinearity. A proposal is advisory until `Confirm(engineer)`; a non-collinear group cannot be confirmed |
| 3 | Combination factor extraction | Investigated. Needs `RespCombo.GetCaseList` (case names and scale factors), `LoadCases.StaticLinear.GetLoads` and `LoadPatterns.GetLoadType`. All are read-only but are new `[UNVERIFIED-API]` members. Proposed: allowlist entries after the live run confirms rows 8–14; implement in Batch 08 as a **proposal** of γ_G/γ_Q per combination that the engineer confirms. The factors stay engineer-confirmed until then |
| 4 | Result availability | Done. The import is BLOCKED when there are no reaction rows for the footing supports, whatever the lock state. Per-combination rows were already required |
| 5 | Incomplete import cannot PASS | Done. `ReactionImport.ApplyTo(import, model)` sets `ImportComplete = false`, and the pipeline then adds an open item to every check, so the summary cannot be a final PASS |

## 2. Results

| Suite | Passed | Failed |
|---|---|---|
| Build (Release, `--no-incremental`) | 0 warnings, 0 errors | – |
| Ksd.Core.Tests | 251 | 0 |
| Ksd.Persistence.Tests | 31 | 0 |
| Ksd.P0.Tests | 59 | 0 |
| **Total** | **341** | **0** |

There are 20 new tests. Evidence is in `evidence/batch-07/`. The ETABS adapter is unchanged, so the compile-shape stub build was not re-run.

Updated regression tests, each justified by an owner decision:
- the registry pins (CDR-0.3, B12);
- OD-2 → B2 justification;
- PROVISIONAL → B3;
- the RC13, RC12-SPACING and RC11 seed results (now BLOCKED on pending parameters; the test-profile benchmarks keep the C04/E06 values);
- the f_ctk override provenance (B7);
- persistence: RC11 computed BLOCKED.

Independent hand-calculation benchmarks:
- C04 crack width: w_k = 0.2142 mm (s_r,max 472.40, ε 4.534e-4);
- C04 §9.8.2.2: F_s = 645.28 kN, σ_sd = 102.70 MPa, l_b,rqd = 201.37 mm;
- A_s,max = 72 000 mm²;
- cover against soil: 75 mm (FAIL with 60 mm);
- s_max = 400 or 300 mm;
- RC09: v_Rdi = 4.399 MPa;
- laps: α6 = √2, l0 = 1205.6 mm;
- top-bar poor bond.

## 3. Verified parameters
**None.** P18–P40 remain PENDING VERIFICATION, and P01–P17 remain provisional (uncontrolled public copies). The C04/E06 benchmarks show that the arithmetic is correct; they do not verify any code value.

## 4. Remaining blockers
- **Controlled documents**, by clause:
  - CES 149:2015 with national annex: Table 3.1 (P18 f_ctk,0.05), §4.4.1.2–3 (c_min,dur table, P29/P30), §6.2.5 (P31/P32, ν), §7.3.1 Table 7.1N (P22) and §7.3.4 (P20/P21/P35–P38), §8.2 (P26/P27), §8.4/§8.7, §9.2.1.1 (P19/P39/P40), §9.3.1.1 (P23/P24), §9.8.2 (P33/P34, P25);
  - CES 158 (P12, §6.6);
  - CES 160-5:2023 (PD-4).
- **Table-valued parameters** (P18, P22, P31/P32 by roughness) need a tabulated-parameter CR. Until then, R1 uses engineer values with provenance.
- **Live ETABS run** (operator).
- **Activation of CCS-0.1/CAR-0.1** after verification.

## 5. Live testing
**NOT RUN.** No Windows or ETABS machine is available. The runbook `docs/dev/Batch-06/RUNBOOK-ETABS-Reactions.md` is ready; a pre-flight checklist has been added and test L1 now expects the R1 RSA notice. All Batch 07 results are simulated (test objects) or stub-based.
