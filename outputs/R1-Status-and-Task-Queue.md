# R1 / V0.1 Status and Task Queue (Amendment A1)

Status as of Batch 05 (branch `dev/batch-05-r1-essential-engineering`). Nothing has been merged.
Scope: F01 isolated column footing and F02 isolated wall footing. F03 to F06, FEM/RSA, stepped foundations, optimization, licensing and drawings are R2/R3.

## Status by A1 priority

| Priority | Area | Status |
|---|---|---|
| 1 | Engine (units, tolerances, load transfer, contact, accounting, gate, persistence) | Done: Batches 01 to 04, accepted |
| 1 | Engineering checks F01/F02 | GT01, GT02, AC01, RC03, RC04 and RC06 done (screening). Batch 05 adds RC02 (DR-03), RC10, RC11, RC12 and RC13 (screening, NOT VERIFIED or BLOCKED pending decisions) |
| 2 | Live ETABS connection and reaction extraction | **Not started.** P0 adapter skeleton and runbook exist; needs operator/Windows sessions |
| 3 | F01/F02 modules | Integrated pipeline done (`FootingPipeline`), bound to type and revision. Module packaging (input model, validation, UI binding) not started |
| 4 | Basic sizing and grouping | Not started |
| 5 | UI | Not started |
| 6 | Reports | Not started (calculation traces are persisted and ready to render) |
| 7 | Integrated verification and internal release | Not started |

## Task queue (in order)
1. **Owner decisions** B1 to B12 (`R1-Engineering-Decisions-Checkpoint.md`), plus controlled CES verification of the provisional parameters. These run in parallel with development.
2. **Batch 06: live ETABS reaction extraction.** Disposable model only, operator-run. Map reactions and combinations to `FootingCombination` with design situations; snapshot and hash.
3. **Batch 07: F01/F02 module packaging.** Input model and validation, pedestal option, wall-footing specifics; register RC10 to RC13 definitions once approved.
4. **Batch 08: basic sizing and grouping.** Plan size from SLS bearing, thickness from shear and punching, bar selection within the FD-05 §8 defaults; grouping by envelope.
5. **Batch 09: UI** (project, import, footing list, results with statuses and traces).
6. **Batch 10: reports** (calculation report from stored traces, compliance and completeness pages).
7. **Batch 11: integrated disposable-model tests**, then corrections and the release decision.

## Usage-window estimate (R1 allowance: up to 20 productive windows)

| Item | Windows |
|---|---|
| Used in R1 so far (Batch 04 corrections, Batch 05) | ~2 to 3 |
| ETABS extraction | 2 to 3 |
| F01/F02 packaging | 2 |
| Sizing and grouping | 2 |
| UI | 3 |
| Reports | 2 |
| Integration tests, corrections, release | 3 |
| **Estimated remaining** | **~14 to 15** (fits within the remaining ~17, with 2 to 3 windows of contingency) |

Risks to the estimate: ETABS operator availability (Windows/licence), and slow owner decisions B1 to B12 (checks stay NOT VERIFIED; this does not block development).
