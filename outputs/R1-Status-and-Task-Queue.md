# R1 / V0.1 Status and Task Queue (Amendment A1)

**Rev D (Batch 08).** Nothing is merged.
Scope: F01 isolated column footing and F02 isolated rectangular wall footing. F03 to F06, FEM/RSA, stepped foundations, advanced optimization, licensing and drawings are R2/R3.

## Status by A1 priority

| Priority | Area | Status |
|---|---|---|
| 1 | Engine | Done (Batches 01 to 05, conditionally accepted) |
| 2 | Live ETABS connection and reaction extraction | **Batch 06 code complete, stub-tested; live run NOT RUN** (operator runbook `docs/dev/Batch-06/RUNBOOK-ETABS-Reactions.md`) |
| 3 | F01/F02 modules | **Batch 07 done:** B1 to B12 methods implemented (parameters pending verification), R1 domain restrictions explicit, F01/F02 models and design summary |
| 4 | Basic sizing and grouping | **Batch 08 done:** deterministic F01/F02 sizing (preliminary optima until controlled verification), grouping, plan coordination (`outputs/Batch-08-Report.md`) |
| 5 | UI | Batch 09 |
| 6 | Reports | Batch 10 |
| 7 | Integrated verification and release | Batch 11 |

## Batch allocation

**Batch 06: ETABS integration.** Done, pending the live run:
- model identity and lock;
- units conversion;
- supports and wall groups;
- combination gate and engineer classification;
- six-component reactions;
- transfer to the founding plane;
- protected snapshot;
- mapping to `FootingPipeline`.

**Batch 07: F01/F02 engineering completion, controlled definitions and packaging:**
- B1 to B12 code changes (register §B);
- PM finding 2: top-bar anchorage, starter anchorage and laps (B6);
- PM finding 3: geometry-dependent F02 punching applicability (B11);
- PM finding 4: seismic capacity design, applied where applicable or explicitly restricted for R1 (PD-4; capacity actions verified separately);
- PM finding 6: one constructible bar arrangement used consistently in every calculation;
- applicability-rule table and CR registration of RC10 to RC13;
- footing input model and validation.

**Batch 07 status:** done (`outputs/Batch-07-Report.md`). The Batch 06 follow-ups 1, 2, 4 and 5 are done; follow-up 3 has been investigated and is allocated to Batch 08.

**Batch 06 follow-ups (allocation):**

| # | Follow-up | Batch |
|---|---|---|
| 1 | Unsupported RSA and non-concurrent message | 07 (done) |
| 2 | Wall grouping proposal with confirmation | 07 (done); UI confirmation in 09 |
| 3 | Combination factor extraction (`RespCombo.GetCaseList`, load pattern types) as an engineer-confirmed proposal | **Deferred** (Batch 08): no live verification; manual engineer-confirmed factors retained. Re-open after the live run confirms allowlist rows 8 to 14 |
| 4 | Result availability from reaction rows | 07 (done) |
| 5 | Incomplete import cannot PASS | 07 (done); UI/report display in 09/10 |

**Batch 08: basic sizing and grouping.** PM finding 5, plus follow-up 3:
- basic deterministic sizing optimization (plan from bearing and contact, thickness from shear and punching, bars from the catalogue preference within code limits);
- verified grouping by envelope.

**Batch 08 status:** done. The Batch 07 PM findings are addressed:
- F02 localized-loading declaration;
- RC09 maximum limit (and RC07 face resistance via P41/P42);
- settlement basis;
- gates preserved.

**R1 queue items added (Batch 08):**
- **CR-T1, controlled table-valued parameters.** Profile support for tabulated parameters (f_ctk,0.05 by grade P18, w_max by exposure P22, c/μ by roughness P31/P32), keyed by the selecting input, with per-row clause and verification status. Needed before those checks can leave BLOCKED. Allocate to Batch 09 (engine part; small) or to the controlled-verification stream.
- Punching for eccentric loading and truncated perimeters stays outside R1 (BLOCKED). Sizing reports such footings as Blocked.

**Batch 09: functional UI.** PM finding 1: underlying calculated failures shown prominently even when the formal status is BLOCKED.

**Batch 10: calculation reports.** Same PM finding 1 in reports. B3 convention display. Clause and provenance for every check.

**Batch 11: integrated disposable-model verification, corrections and release decision.**

**In parallel:** controlled CES verification, which needs the documents listed in the register §C.

## Batch 05 PM findings (recorded)
1. Underlying calculated failures shown prominently even when the formal status is BLOCKED (Batches 09 and 10; the data is already stored as `computed_status`).
2. Applicable top-bar anchorage, starter anchorage and laps (Batch 07).
3. Geometry-dependent F02 punching applicability (Batch 07).
4. Applicable seismic capacity design, or an explicit R1 domain restriction (Batch 07).
5. Basic deterministic sizing optimization retained in R1, with verified grouping (Batch 08).
6. Constructible arrangements used consistently (Batch 07).

## Usage windows (R1 allowance: 20)

| Item | Windows |
|---|---|
| Used so far in R1 (Batch 04 corrections, 05, 06, 07, 08) | about 8 |
| Batch 06 live follow-up (evaluating returned evidence, fixes) | 0.5 to 1 |
| Batch 09 UI | 3 |
| Batch 10 reports | 2 |
| Batch 11 integration and release | 2 to 3 |
| CR-T1 table-valued parameters | 0.5 |
| **Estimated remaining** | **about 8 to 9.5** of the 12 left, with about 2.5 windows of contingency |

Schedule risks:
- operator availability for the ETABS live run;
- availability of the controlled CES documents. Without them, the B-items stay NOT VERIFIED; this does not block development.
