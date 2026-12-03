# Batch 03 Report: Load Accounting, One-Way Shear, Concentric Punching

Branch: `dev/batch-03-load-accounting-rc-checks` (from `81c429e`). Not merged.
Scope: screening checks only. No live ETABS, no F01–F06 modules, and no pending decision (PD-1…PD-4) resolved.

## 1. Implementation status

| Item | Status | Location |
|---|---|---|
| Foundation load accounting (FD-03 ETD-02) | Done | `src/Ksd.Engineering/LoadAccounting.cs` |
| One-way shear screening (RC04) | Done (screening) | `src/Ksd.Engineering/RcChecks.cs` → `OneWayShear` |
| Concentric punching screening (RC06) | Done (screening) | `RcChecks.cs` → `ConcentricPunching` |
| Punching face crushing (RC07) | **BLOCKED** (PD-1). Demand v_Ed,0 is computed and reported, but no resistance is computed | same |
| Calculation traceability and persistence | Done | `src/Ksd.Domain/Calculations.cs`, `KsdStore` migration 4 |
| Tests | 21 new core tests + 1 persistence test | `tests/Ksd.Core.Tests/Batch03_LoadsAndRcTests.cs`, `D7_PersistenceTests.cs` |

### Load accounting
- Contributions: structural action (D4 point action), foundation concrete, backfill (the stem area is displaced), surcharge, and base water uplift. Each contribution records its characteristic value, factor, design value, centroid and whether it is added to the resultant, with a note. Assumptions are listed explicitly.
- Double counting: `StructuralActionIncludesFoundationWeight/Backfill/Surcharge` must be stated explicitly (null is rejected). A weight that is already included is not added again. The slab, backfill and surcharge pressures still act downward in the structural cuts.
- Groundwater uses the total-stress convention: saturated backfill below the water table plus an explicit base water pressure u. Gross pressure = p′ + u.
- Net pressure is reported only when a reference basis is stated: either the computed original effective overburden or a supplied value. Otherwise it is `NotAvailable`.
- The resultant is transferred to the founding plane through D4 (horizontal force × lever arm). Contact pressure comes from D5 on the effective resultant, with the D5 equilibrium check carried through.
- `StructuralUpwardForce(region)` integrates the D5 pressure field (including partial contact) minus the downward pressures. Shear and punching use it. Geotechnical bearing checks remain separate and are not performed here.

### RC04 one-way shear
- Four sections (X+, X−, Y+, Y−), each at d from the column face across the full width.
- V_Ed comes from the integrated pressure field. The resistance uses V_Rd,c and v_min with k ≤ 2 and ρl ≤ 0.02.
- Each section has a trace of 13 symbols. The governing section is the worst status, then the highest U.

### RC06 concentric punching
- Control perimeters from 0 to 2d (4000-point grid plus golden-section refinement).
- Soil-reaction relief is uniformUp·A(a) − w·(A − A_stem). The resistance uses v_Rd,c = max(C_Rd,c·k·(100ρf_ck)^⅓, v_min)·2d/a.
- The trace records the governing perimeter a*, u, A, ΔV, V_Ed,red, v_Ed and v_Rd, plus 6 sampled perimeters.
- Blocked cases (out of scope): eccentric (nonzero Qx/Qy beyond TOL-T01), offset column, perimeter crossing the edge, stem larger than the column.

### Gating and persistence
- Every check goes through `ProfileGate` with CDR-0.1. Parameters that are provisional or observed keep results PROVISIONAL or NOT VERIFIED and never a final PASS. Unresolved parameters give BLOCKED.
- Each stored `CalculationRecord` carries the computed and gated statuses, profile version and hash, engine version, load case, location and a deterministic trace JSON. The schema migration is v4.
- No mandatory check sets are defined, so the compliance summary cannot report a pass.

## 2. Key numerical benchmarks (all pass)

Tolerances are TOL-T01 for forces and pressures and TOL-T09 for utilization.

| Benchmark | Reference | Result |
|---|---|---|
| E04 dry fixture | gross 230.5 / σ′v0 27 / net 203.5 kPa | matches |
| Groundwater variant (WT 0.5 m above base) | gross 230.5, u 4.905, σ′v0 23.095 kPa | matches; structural ΣV is unchanged (1800 kN) |
| C04 F01 loads (factored self-weight) | gross 320.25 kPa, structural 300 kPa | matches |
| V09 / E06 strip shear | V_Ed 230.4, V_Rd,c 183.248292 kN/m | matches; U = 1.2573 (FAIL) |
| C04 F01 shear X / Y | 201.0 / 234.1, 207.0 / 229.9 kN/m | matches (V_Rd,c to 0.1 kN/m, the precision C04 states) |
| E05 punching | U 0.803369 at a* 0.507746 m; v_Rd,c base 0.448487 MPa | matches |
| C04 F01 punching | U 0.746626 at a* 0.507744 m; ρl 0.004028; k 1.620174 | matches |
| C04 F01 face demand | v_Ed,0 = 2.1635 MPa | matches; resistance BLOCKED (PD-1) |
| C04 F04 per column | U 0.350104 at a* 0.550311 m; q 114.285714 kPa | matches (equivalent pad, see §4) |
| V08 single perimeter | U 1.084305729 | matches to 1e-8 |

## 3. Build and tests

| Suite | Passed | Failed |
|---|---|---|
| Build (Release, `--no-incremental`) | 0 warnings, 0 errors | – |
| Ksd.Core.Tests | 159 | 0 |
| Ksd.Persistence.Tests | 28 | 0 |
| Ksd.P0.Tests | 55 | 0 |
| **Total** | **242** | **0** |

Evidence is in `evidence/batch-03/`: dotnet version, restore, build, console logs and `.trx` for each suite.

## 4. Deviations and limitations
1. **C04 F04** is reproduced per column on an equivalent isolated 3.5 × 3.0 pad that gives the same q = 1200/10.5 kPa. The combined-footing geometry is not modelled (F04 is out of scope).
2. **C04 shear V_Rd,c** is compared at the precision the document states (0.1 kN/m). TOL-T01 is not applicable to a rounded reference.
3. One-way shear uses ρl from the supplied reinforcement. The anchorage beyond the section is not checked.
4. Punching uses ρl = √(ρx·ρy) with uniform reinforcement across the control width. Banded or varying reinforcement is not modelled.
5. RC07 face crushing is BLOCKED pending PD-1. The demand is reported only.
6. No F01–F06 mandatory check sets exist, so the compliance verdict is never PASS. This is by design.
7. Under the total-stress convention, the net pressure with groundwater uses the original effective overburden. Whether to adopt this convention is a project decision.

## 5. Remaining blockers
- PD-1 (P10/P11) is pending, which blocks RC07. PD-2, PD-3 and PD-4 are pending.
- The observed and provisional profile parameters (P03, P07, P08, P09a/b) still need confirmation against the licensed CES text before any result can become final compliance.
- The F01–F06 mandatory check sets are not yet defined (a PM/engineering decision).
- Live ETABS tests remain BLOCKED (no ETABS or Windows host).

## 6. Recommended next assignment
Batch 04:
- Geotechnical bearing and sliding/overturning screening on top of the load accounting (requires the GEO profile parameters).
- Flexure screening (RC01–RC03) with the same tracing.
- Approval of the PD-1 decision, so that RC07 can be activated.
