# Batch 04 Report: Geotechnical Bearing, Stability and Flexure (RC01–RC03)

Branch: `dev/batch-04-geotechnical-flexure` (from `18c39ef`). Not merged.
Basis: FD-03 ETD-03 to ETD-06, FD-05 §5/§6/§8 and ADV-01 Rev 0.2 (ALG-C10–C14, C20). Benchmark values come from E04, E06, C04, C06 and ETD-17.
Scope: screening checks only. No live ETABS, no F01–F06 modules, and PD-1 to PD-4 are not resolved.

## 1. Implementation status

| Item | Status | Location |
|---|---|---|
| Bearing: SLS, seismic and ULS kept separate | Done (screening) | `src/Ksd.Engineering/Geotechnical.cs` |
| Sliding (GT02) | Done | same |
| EQU overturning and UPL uplift (AC01) | Done (screening) | same |
| Flexure RC03, with RC01 values and an RC02 cover record | Done (screening) | `src/Ksd.Engineering/Flexure.cs` |
| Structural moment integral (exact polygon second moments) | Done | `LoadAccountingResult.StructuralUpwardMoment` |
| `CalculationSet` (governing record plus all details) and store overload | Done | `Ksd.Domain/Calculations.cs`, `KsdStore.AddCalculationSet(set)` |
| Registry CDR-0.2 | Extended, no mandatory sets | `CodeProfiles.cs` |

### Bearing (ALG-C10/C11/C12)
- Inputs are the accounted loads and the D5 contact solution. The representative maximum pressure is the D5 p′max. Gross pressure = p′max + u.
- Net pressure is p′max − σ′v0 for the effective-stress convention, or (p′max + u) − (σ′v0 + u0) for the total-stress convention.
  - The groundwater convention is a configurable input and is flagged PROVISIONAL in the trace.
  - With groundwater above the founding plane and no convention selected, the check is BLOCKED.
- The engineer-supplied allowable pressure has an explicit basis (net or gross).
  - Seismic combinations use the same value only when the report permits it. There is no automatic increase.
  - The allowable pressure is never used as EC7 design resistance.
- Contact requirement: static SLS requires full contact; partial contact is a FAIL.
  - Seismic or static ULS partial contact needs an engineer-confirmed minimum contact fraction (OD-2 / OD-1); without one it is BLOCKED.
  - No universal limit is adopted. The contact utilization (f_req / f) applies only in partial contact.
- ULS bearing uses the effective area A′ = (L − 2|ex|)(B − 2|ey|) and an engineer-supplied design resistance q_Rd.
  - The profile gate keeps it BLOCKED while P12 (PD-2) is unresolved.
  - Without q_Rd it is NOT VERIFIED.
- The governing combination is selected for each check ID across all cases of that design situation.

### Sliding, overturning and uplift (ALG-C13/C14)
- Sliding demand H_d = √(Hx² + Hy²) against the concurrent effective compression V′d.
  - Resistance is either drained (V′d·tan δd) or undrained (A′·c_ad). Combining the two is BLOCKED as double counting.
  - Passive resistance counts only with a written justification.
  - μ_req is always reported. With no interface strength the result is NOT VERIFIED.
  - Torsion about z, or no effective compression, gives BLOCKED.
  - The result is gated BLOCKED by P12.
- EQU is checked about all four edges. Each vertical contribution counts as stabilizing or destabilizing according to the sign of its moment about the edge. The structural moment (including H × lever arm through D4) is added separately.
- UPL: destabilizing V_dst (water uplift and structural tension) against stabilizing G_stb plus any justified R_d. It is evaluated even when there is no compression.
- Actions are used exactly as imported from the selected EQU combination. No safety factors are introduced.

### Flexure (ALG-C20)
- Moments are taken at the four column faces from the exact integral of the structural pressure field, over the full width.
  - Bottom steel is used for sagging and top steel for hogging.
  - Hogging with no top layer gives NOT VERIFIED and states that top reinforcement is required.
- Effective depths come from cover, bar diameters and layer order, per E06 §3.
- Stress block λ = 0.8, η = 1.0, valid for fck ≤ 50 MPa (otherwise BLOCKED). Steel yield is verified with εcu3 = 0.0035 and Es = 200 GPa; non-yielding sections are BLOCKED.
- The trace reports the following, with U = max(U_M, U_min):
  - A_s,req (sizing indicator);
  - M_Rd of the provided steel;
  - A_s,min = max(0.26 fctm/fyk, 0.0013)·b·d.
- RC01 values fcd, fyd and fctm are reported in every trace.
- RC02-COVER is BLOCKED by PD-3 (P13); cover is used for effective depths only.

### Registry and gating (CDR-0.2)
- RC02 {P13, P17}; RC03 {P01, P03, P04, P05}; GT01-ULS {P12}; GT02 {P12}.
- GT01-SLS, GT01-SEISMIC, AC01-EQU and AC01-UPL have no code parameters and use the screening basis (never a final PASS).
- No mandatory sets are defined. Unmapped IDs (for example GT03 settlement) are gated BLOCKED.

## 2. Key numerical benchmarks (all pass; TOL-T01/T09 unless stated)

| Benchmark | Reference | Result |
|---|---|---|
| E04-04 dry net | 203.5 kPa (σ′v0 27) | matches; U = 0.814 at 250 kPa; FAIL at 200 kPa (U = 1.0175) |
| C04 F01 SLS gross | 232.778 kPa | 2095/9 kPa exact |
| E04-01 full contact | corners 0 / 400 kPa | matches; governing combination selected |
| ETD-17 / E04-02 partial contact | 83.333 %, 480 kPa | matches. SLS FAIL (U_contact 1.2). Seismic BLOCKED without a contact limit and NOT VERIFIED without a net reference. With a 0.75 limit, U = 0.9 |
| Groundwater conventions | u = u0: identical; γ_u = 0.9: difference u − u0 | matches |
| ULS effective area | e = 0.1 m, A′ = 8.4 m², R_d = 4200 kN | U = 0.68625, gated BLOCKED (P12) |
| C06 sliding | H_d 291.55 kN, μ_req 0.1458 | matches; NOT VERIFIED without strength |
| EQU, H at 3 m | E_dst 900, E_stb 2700 kN·m | U = 1/3 about +x; 0 about −x |
| C04 F01 flexure | m 216 kN·m/m; As req/min X 959.6/798.3, Y 999.1/768.1 | matches (0.1 mm²/m) |
| E06 layers | d 432/416; x 38.109/39.694; z 416.756/400.123; As 1192.064/1241.620 | matches (0.001) |
| Partial-contact moment | analytical triangular-pressure integral; separated side −30.5·0.72 | matches; top steel required (E06-03) |

## 3. Build and tests

| Suite | Passed | Failed |
|---|---|---|
| Build (Release, `--no-incremental`) | 0 warnings, 0 errors | – |
| Ksd.Core.Tests | 200 | 0 |
| Ksd.Persistence.Tests | 30 | 0 |
| Ksd.P0.Tests | 55 | 0 |
| **Total** | **285** | **0** |

There are 22 new tests (21 core, 1 persistence). Evidence is in `evidence/batch-04/`.

## 4. Deviations and limitations
1. **Accepted test updated (justified):** `Hardening02_RegressionTests` pinned the registry to the three Batch 02 IDs. It now pins the CDR-0.2 list and allows parameter-free definitions only for the four screening-basis checks.
2. **Maximum steel is not checked.** ALG-C20 says maximum steel comes "from the profile", and the profile has no such parameter. The trace records this.
3. **A_s,min footing applicability (RC13) is pending.** A_s,min constants, λ, η, εcu3 and Es are taken from FD-03/E06/ALG-C20 as provisional and are not profile parameters. RC03 is gated NOT VERIFIED regardless.
4. **Flexure assumptions:**
   - moments are distributed uniformly across the full width (no strip concentration);
   - the face is the supplied column footprint (pass the pedestal footprint where one exists);
   - no compression steel or N–M analysis (ALG-C32).
5. **EQU and UPL take actions as imported.** Favourable or unfavourable factor splitting is the responsibility of the selected EQU combination.
6. **Representative pressure is the rigid-base D5 maximum.** C01 flexible-plate amplification (up to 1.16) is not applied; it needs the FEM/rigidity gate (P4-02).
7. **Not implemented:**
   - seismic EC8-5 bearing capacity (P14 / PD-4);
   - settlement (GT03);
   - lateral earth/water pressures on the sides (assumed self-balancing, as in Batch 03).

## 5. Remaining blockers
- PD-1 (face crushing stays BLOCKED), PD-2 (ULS bearing and sliding BLOCKED), PD-3 (cover) and PD-4 (EC8-5).
- Open decisions: OD-1 static ULS contact policy, OD-2 seismic minimum contact, OD-8 report net convention, and approval of the groundwater net convention.
- The provisional profile parameters still need controlled CES verification. Footing minimum-steel rules (RC13) and maximum steel are undefined.
- The F01–F06 mandatory check sets are not defined. Live ETABS is blocked.

## 7. Targeted corrections (PM review of `8f1f2ef`, comment 7373267648)

| # | Correction | Implementation |
|---|---|---|
| 1 | EQU/UPL validity | New `LoadAccountingResult.ActionsAccounted`: true only when inputs passed validation and every action was accounted into a finite resultant. It does not depend on the compression-only contact solution. EQU/UPL are BLOCKED when actions are not accounted or the contact input is invalid. They are evaluated for legitimate no-compression or overturning cases; the trace records `contact_valid = 0` with the contact status. Concurrent signs, eccentric moments and declared factors are preserved (regression tests cover tension + moment and γG = 0.9). |
| 2 | RC03 finality | All RC03 results are now on the screening basis. A computed U ≤ 1 is NOT VERIFIED because RC13 footing minimum steel, maximum reinforcement and RC02 cover (PD-3) are open; the trace records `final_pass_prerequisites_open`. U > 1 remains a FAIL. M_Rd, A_s,req and A_s,min are kept as diagnostics. A column face at or outside the foundation edge is BLOCKED; previously it was downgraded to NOT VERIFIED. |
| 3 | Numerical and resistance guards | H_d uses a scaled hypot, so squaring cannot overflow. These are checked to be finite before use: μ_req, R_friction, R_adhesion and effective area, R_d, bearing demand and utilization, ULS eccentricity, effective area and R_d, EQU moment sums, and the UPL balance. A guard wrapper turns any remaining overflow or non-finite trace value into a BLOCKED record with the reason, never an exception. Declared passive and uplift resistance now need both a justification and a documented design-basis provenance. They are traced as "DECLARED (engineer input, not verified by KSD)", and sliding stays gated BLOCKED by P12. |

New tests: 5 focused regressions in `B4C_CorrectionTests`. Four existing Batch 04 expectations were updated for the corrected semantics (RC03 screening status, BLOCKED outside-geometry section, provenance fields). No Batch 03 code was changed apart from the additive `ActionsAccounted` flag on the load-accounting result.

| Suite (corrections) | Passed | Failed |
|---|---|---|
| Build | 0 warnings, 0 errors | – |
| Ksd.Core.Tests | 205 | 0 |
| Ksd.Persistence.Tests | 30 | 0 |
| Ksd.P0.Tests | 55 | 0 |
| **Total** | **290** | **0** |

Evidence: `evidence/batch-04-corrections/`. The original `evidence/batch-04/` is preserved.

## 6. Recommended next assignment
Batch 05:
- anchorage and bond (ALG-C26);
- crack control (ALG-C29);
- cover/spacing detailing (ALG-C30) using the RC02 record;
- integration of the per-footing check pipeline (RC03/RC04/RC06/GT) over all imported combinations into one revision.

In parallel, the PO should decide PD-2 and OD-1/OD-2.
