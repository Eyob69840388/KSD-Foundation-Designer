# Batch 05 Report: R1 Essential Engineering Completion

Branch: `dev/batch-05-r1-essential-engineering`, branched from `8999f72` (Batch 04 corrections `20ffd59` plus the A1 upload). Not merged.
Amendment A1 is adopted. It changes only the sequence, roles and schedule. FD-01 to FD-05 Rev 0.4 and ADV-01 remain the technical basis.

What this batch does not do:
- No live ETABS operation.
- No new code parameter, waiver or mandatory set.
- PD-1 to PD-4 and OD-1, OD-2 and OD-8 stay unresolved.
- No F03 to F06 work.

## 1. Implemented

| Feature | Implementation (`src/`) | Status semantics |
|---|---|---|
| Actual bar arrangement | `BarArrangement`: n = ⌊(W − 2c − φ)/s⌋ + 1, actual A_s, edge distance. `Detailing.WithActualArrangement` feeds RC03, RC04 and RC06 | Layout does not fit (fewer than 2 bars): BLOCKED |
| Effective depths | Layer-order d (E06 §3), carried through all checks | n/a |
| Minimum/maximum steel (RC13-REINF-LIMITS) | A_s,min baseline uses the actual A_s per layer. A_s,max is not in the profile | U > 1: FAIL. Otherwise NOT VERIFIED (open: A_s,max, RC13 applicability) |
| Cover (RC02, DR-03) | c_nom,req = max(φ, c_min,dur, 10) + Δc_dev, per face | Below required: FAIL. Missing c_min,dur/Δc_dev: NOT VERIFIED. Gate keeps P13 BLOCKED |
| Spacing/detailing (RC12-SPACING, ALG-C30) | Clear spacing ≥ max(φ, d_g + 5, 20); FD-05 §8 default bars and spacings; uniform per direction | FAIL when violated. s_max (NDP) open, so NOT VERIFIED. Non-default bar or spacing needs engineer confirmation |
| Anchorage (RC12-ANCHORAGE, ALG-C26) | f_bd = 2.25η1η2f_ctd (P02, P03); l_b,rqd with σ_sd = f_yd; α = 1; l_b,min. Bottom bars at both sides in each direction, and column starters | U > 1: FAIL. No projection: BLOCKED. Starter data missing: NOT VERIFIED |
| Crack control (RC11-CRACK-WIDTH, ALG-C29) | SLS cracked-section x, z and σ_s at each face, for every SLS combination | Always NOT VERIFIED (w_max, load duration, k3/k4 open) |
| Local bearing (RC10, ALG-C27) | F_Rdu = A_c0·f_cd with no enhancement | Screening |
| Integrated F01/F02 pipeline | `Ksd.Engineering.Pipeline.FootingPipeline`. Concurrent action vectors are kept per combination. GT/AC run by design situation; RC03/04/06/07/10 run on ULS and seismic; RC11 runs on SLS; RC02/12/13 run on the layout. Each check gets one `CalculationSet` with every combination and location | Missing situation, GT03 settlement and RC09 interface: explicit NOT VERIFIED. Module errors become BLOCKED |
| Completeness framework | `FoundationType {F01, F02}`, `CandidateCheckSets` (CCS-0.1, 18 IDs, **unapproved**, cannot be approved from outside the domain assembly), `CheckCompleteness`. Store schema v6: immutable `revision_scope` (Draft only); `SetRevisionScope` and `GetCompleteness(rev)` | Verdict is never PASS in R1. An unbound revision is BLOCKED |
| Domain helper | `CheckResult.ScreeningWithOpenItems`: keeps U together with the list of open prerequisites | Never PASS |

RC10, RC11, RC12 and RC13 have no controlled definition (FD-05 status "Pending"). The gate therefore stores them BLOCKED, and the computed status is retained.

## 2. Independent benchmarks (all pass)

| Benchmark | Reference | Result |
|---|---|---|
| E06 Ø16 anchorage | f_bd 2.55 MPa; l_b,rqd 682.0 mm | matches |
| C04 Ø20 anchorage | 852.5 mm vs 1140 mm available | matches; 1.6 m pad gives FAIL; edge column gives BLOCKED |
| C04 SLS crack section | σ_s 151.1 MPa (d 530, x 104.0); 157.3 MPa (d 510, x 101.8) | matches (±0.05) |
| C04 local bearing | 6120 kN > 2700 kN | matches |
| C04 clear spacing | 130 mm vs 25 mm (d_g 20) | matches |
| C04 A_s,min | 798.3 mm²/m | matches |
| C04 face moment (pipeline) | 216 kN·m/m | matches |
| Arrangement | 3.0 m: 20 bars (Ø20 at 150); 2.9 m: 14 bars (Ø20 at 200), 1516.6 < 1570.8 mm²/m nominal | matches |

## 3. Build and tests

| Suite | Passed | Failed |
|---|---|---|
| Build (Release, `--no-incremental`) | 0 warnings, 0 errors | – |
| Ksd.Core.Tests | 220 | 0 |
| Ksd.Persistence.Tests | 31 | 0 |
| Ksd.P0.Tests | 55 | 0 |
| **Total** | **306** | **0** |

There are 16 new tests (15 core, 1 persistence). Evidence is in `evidence/batch-05/`.

Justified updates to accepted tests: `D7_PersistenceTests` schema pins 5 → 6, and the synthetic future/bad migrations 6 → 7 (caused by the schema bump only).

## 4. Limitations
- Flexure and crack moments use full-width uniform distribution.
- Anchorage uses straight bars, full f_yd, and side cover equal to face cover.
- Top-bar anchorage and laps are not checked.
- Seismic combinations are used as imported; no capacity design (γ_Rd, PD-4).
- Punching for F02 wall footings is evaluated, but its applicability awaits the owner (B11).
- **RC02 gating:** a DR-03 FAIL is gated to BLOCKED while P13 is unresolved. The computed status still records FAIL.

## 5. Decisions and next steps
- Owner decisions are listed in `outputs/R1-Engineering-Decisions-Checkpoint.md` (B1 to B12).
- The status, task queue and window estimate are in `outputs/R1-Status-and-Task-Queue.md`.
