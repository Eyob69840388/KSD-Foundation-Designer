# R1 / V0.1 Status and Task Queue (Amendment A1)

**Rev G (Batch 11A).** Nothing is merged into main. Batches 01 to 10, ENG-01 and ENG-02 are integrated on `dev/batch-11a-integration`. R1 is **not** released.

## Evidence status matrix (Batch 11A)

| Evidence stream | Status | Basis |
|---|---|---|
| Automated regression | **PASS** | 451 tests, 0 failed; Release build 0 warnings (`evidence/batch-11a/`) |
| Real ETABS API compile | **BLOCKED** | No CSI `ETABSv1.dll` in the development environment. Adapter, extraction tool and plug-in compile only against the compile-shape stub |
| Windows visual (WPF, Word) | **NOT RUN** | `docs/dev/Batch-11A/OPERATOR-ACCEPTANCE-Windows.md` items 4, 6, 7 |
| ETABS live (extraction, reactions, plug-in) | **NOT RUN** | Same procedure, items 1, 2, 3, 5, 8 |
| Controlled CES verification | **BLOCKED** | Controlled documents not supplied (C02-01). All P-values and table rows pending |
| Engineering release | **NOT READY** | Needs all of the above
Scope: F01 isolated column footing and F02 isolated rectangular wall footing. F03 to F06, FEM/RSA, stepped foundations, advanced optimization, licensing and drawings are R2/R3.

## Status by A1 priority

| Priority | Area | Status |
|---|---|---|
| 1 | Engine | Done (Batches 01 to 05, conditionally accepted) |
| 2 | Live ETABS connection and reaction extraction | **Batch 06 code complete, stub-tested; live run NOT RUN** (operator runbook `docs/dev/Batch-06/RUNBOOK-ETABS-Reactions.md`) |
| 3 | F01/F02 modules | **Batch 07 done:** B1 to B12 methods implemented (parameters pending verification), R1 domain restrictions explicit, F01/F02 models and design summary |
| 4 | Basic sizing and grouping | **Batch 08 done:** deterministic F01/F02 sizing (preliminary optima until controlled verification), grouping, plan coordination (`outputs/Batch-08-Report.md`) |
| 5 | UI | **Batch 09 code complete:** presentation layer (tested on Linux) and code-only WPF shell (compiles; Windows visual test NOT RUN, runbook `docs/dev/Batch-09/RUNBOOK-Windows-UI.md`) |
| 6 | Reports | **Batch 10 code complete:** report content model from stored revisions; footing, group, project-summary and quantity reports; DOCX, PDF, JSON, SVG (`outputs/Batch-10-Report.md`). Rendering checked on Linux (PDF rasterized, DOCX via LibreOffice); Microsoft Word NOT checked |
| 7 | Integrated verification and release | **Batch 11A done** (`outputs/Batch-11A-Report.md`): integration, sizing preflight (RR-2), CR-T1 (RR-4), plug-in launcher (stub-compiled, NOT VERIFIED), report trace audit, pruning oracle (RR-3), operator procedure. Batch 11B (release decision) not started |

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

**Batch 09 status:** code complete (`outputs/Batch-09-Report.md`). PM finding 1 is implemented in the UI: a calculated failure under a formal BLOCKED or NOT VERIFIED status is labelled "… - CALCULATED FAIL" with failure severity, and listed separately on the Review page. Wall-group confirmation (follow-up 2) and the incomplete-import display (follow-up 5) are in the Import and Foundations pages. CR-T1 was not started (no engine change in Batch 09).

## Release-risk queue (Batch 09)

| # | Risk | Effect on R1 | Mitigation / owner |
|---|---|---|---|
| RR-1 | Eccentric and edge punching restrictions (**unchanged in 11A; regression tests added**) | RC06/RC07 are BLOCKED for any moment or horizontal force, an off-centroid loaded area, 2d perimeters reaching a free edge, and F02 localized loading. Most real column footings carry moments, so these footings cannot reach VERIFIED FEASIBLE in R1 | The UI explains the condition (UnsupportedR1) with the action "change the geometry or verify independently". Decide in Batch 11 whether eccentric/truncated-perimeter punching enters R1 or remains a documented restriction |
| RR-2 | Production-profile sizing blocked by unresolved parameters (**11A: dependency preflight returns Blocked at once, naming the parameters**) | With the production seed every candidate is BLOCKED. Sizing returns Blocked, or SEARCH INCOMPLETE when the budget expires first (about 4 s per footing at 20 000 evaluations), never an optimum. The production UI is therefore a screening tool only until controlled verification | Controlled CES verification of P01 to P42. Possible R1 refinement: stop the search early when every candidate is BLOCKED by the same profile parameter, so the outcome is always "Blocked" with the parameter named |
| RR-3 | Independent validation of optimization pruning (**11A: 54 randomized brute-force cases, 0 counterexamples; oracle shares the evaluator and domain generators, so an independent reviewer is still open**) | Pruning correctness rests on the Batch 08 proofs and one 864-candidate exhaustive oracle | Batch 11: a wider randomized brute-force comparison (F01 and F02, all plan modes) by an independent reviewer |
| RR-4 | Controlled table-valued code parameters (CR-T1) (**11A: implemented; all rows pending, none activated**) | P18, P22 and P31/P32 cannot be activated as tables; dependent checks stay BLOCKED or use engineer overrides | CR-T1 (engine, small); allocate with Batch 10 or the controlled-verification stream |
| RR-5 | Live ETABS verification (**11A: single coordinated procedure; still NOT RUN**) | Batch 06 live extraction (allowlist rows 8 to 14, reaction sign, `JointReact` step type) and the Batch 09 Windows UI run are both NOT RUN. All import results so far are simulated or stub-based | Operator runbooks: `docs/dev/Batch-06/RUNBOOK-ETABS-Reactions.md`, `docs/dev/Batch-09/RUNBOOK-Windows-UI.md`. Evidence is evaluated in Batch 11 |

**Batch 10: calculation reports.** Same PM finding 1 in reports. B3 convention display. Clause and provenance for every check.

**Batch 10 status:** code complete (`outputs/Batch-10-Report.md`). PM finding 1 is shown in every report (banner, check label, summary). Batch 09 PM findings:

| Finding | Status |
|---|---|
| Normal Save and Save As with immutable revisions | Done: `Save As…` copies the whole store (SQLite `VACUUM INTO`); the original is unchanged, an existing file is refused, work continues in the copy; approved revisions are never modified |
| Historical results reproducible without silent replacement | Done: each revision stores an immutable engine record at save time (`ksd.revision-record`); reports read only stored data; reopening recomputes for display, compares exactly and lists differences without replacing the record |
| Native ETABS plug-in launch mechanism | **Allocated to Batch 11** (needs ETABS). Expected mechanism per CSI documentation: a .NET Framework x64 class library with a public `cPlugin` class implementing `cPluginContract` (`Main(ref cSapModel, ref cPluginCallback)`, `Info(ref string)`), registered under Tools > Add/Show Plug-Ins, calling `Finish(0)` on exit. The current design keeps CSI types in the separate read-only extraction process; a plug-in would be a thin launcher passing the model path and starting the KSD shell. NOT VERIFIED |
| Production-profile sizing limitations (RR-2) | **Allocated to Batch 11**: dependency preflight before the search (if every candidate must be BLOCKED by the same pending parameters, return Blocked at once naming them; aggregate `SizingResult.Evaluated` reasons). No gate is bypassed |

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
| Used so far in R1 (Batch 04 corrections, 05 to 11A) | about 15 (Batch 11A used about 2) |
| Batch 06 live follow-up, Batch 09 Windows UI and Batch 10 Word follow-up (evaluating returned evidence, fixes) | 1 to 1.5 |
| Batch 11B: evaluate operator evidence, fixes, release decision | 1 to 2 |
| **Estimated remaining** | **about 2 to 3.5** of the 5 left, with about 1.5 to 3 windows of contingency |

Schedule risks:
- operator availability for the ETABS live run;
- availability of the controlled CES documents. Without them, the B-items stay NOT VERIFIED; this does not block development.
