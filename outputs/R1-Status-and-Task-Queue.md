# R1 / V0.1 Status and Task Queue (Amendment A1)

**Rev I (EV-04 engineering correction, 2026-12-08). Stopped for PM review.**
- The EV-04 corrections are on `dev/ev-04-engineering-correction`, based on `docs/ev-controlled-rev00` @ 3818913 → `dev/batch-11a-c1` @ 7ac00cc.
- Nothing is merged into main. R1 is **not** released. Batch 11B is not started. Production activation: NO.
- Rev H content follows unchanged except where the EV-04 register below supersedes it.

## EV-04 acceptance register (Rev I)

| Item | Status | Basis / note |
|---|---|---|
| EV documents EV-02, EV-03, EV-03-PR, EV-04 Rev00 | **VERIFIED UNCHANGED** | SHA-256 in `docs/eng/EV-04/EV-04-Engineering-Correction-Report.md` §1; duplicate branch `docs/ev-controlled-rev00-1` not used |
| Audit matrix before calculation changes | **DONE** | `docs/eng/EV-04/EV-04-Parameter-and-Implementation-Matrix.md` (all 66 EV-03-PR rows mapped or deferred) |
| A: parameter mapping/provenance | **DONE (candidates only)** | P10 candidate 0.5 (0.4 diagnostic only); TEST-ONLY P31 rough 0.40; seed 0.2.1-draft, new hash; register `docs/eng/EV-04/Controlled-Parameter-Register-Rev01.md` |
| B: EV-02B backfill | **IMPLEMENTED + TESTED** | Support footprint deducted in the pipeline and the sizing pre-screen; stem validation; EV02-T01–T08 tests; T09 via immutable revisions and the version bump. Open: self-weight declaration with provenance at import (blocker 6) |
| C: concrete resistance | **IMPLEMENTED + TESTED** | RC04 eligible steel (l_bd + d, Figure 6.3); both resistance branches and the ρ cap benchmarked; face 0.5 candidate; eccentric/truncated punching **still BLOCKED** |
| D: detailing | **AUDITED: already correct** | Cover max(c_min + Δc_dev, casting 40/75), 60 = preference; bond/laps α6; crack wide/narrow; interface; local bearing screen. Keyed tables deferred |
| E: geotechnical | **IMPLEMENTED + TESTED** | Undrained sliding on A_c with the conditional 0.4·V_d cap; e > dimension/3 warning; DA/γR route stays engineer-supplied (P12 PD-2 pending) |
| F: seismic | **AUDITED: no change** | Engineer-supplied actions with provenance; no capacity generation/scaling; CES 160-5 unavailable → seismic geotechnics BLOCKED |
| G: reporting/regression | **PASS** | 512/512 (491 baseline + 21 new), 0 skipped; Release build 0 errors, 0 warnings (Linux, stub shape). Windows/real-API rerun NOT RUN (needs PM authorization) |
| Independent benchmarks | **PASS** | `evidence/ev-04/ev04_benchmarks.py` (115 values, 59 checks, 0 FAIL); engine agreement to 1e-9 relative |
| Row 3.3 (EV-01) | **Approved for the tested benchmarks; sign-off pending** | Unchanged |
| Row 8.8 (EV-02) | **Correction tested; sign-off PENDING** | Regenerated: GT01-SLS U 0.9503147, GT01-ULS U 0.7415819, RC04 U 1.0202541 (calculated FAIL preserved). Package §4 addendum |
| Design-impact flag | **FOR ENGINEER/PM REVIEW** | RC04 full-yield l_bd: bending steel is rarely eligible in ordinary pads → v_min branch, thicker sizing (report §6) |

| EV-04C-R01 RC04 eligibility investigation | **RESEARCH COMPLETE, for PM/PO decision** | `docs/eng/EV-04/EV-04C-R01-RC04-Eligibility-Investigation.md`; 15 fixtures, Methods A/B/C. B (actual stress, a_l = d envelope) recovers the historical thickness in 5/15 cases and never exceeds C. Not implemented; A remains production |
| EV-04C-I01 RC04 Method B controlled candidate | **IMPLEMENTED, for PM review** | branch `dev/ev-04c-i01-rc04-method-b`; `docs/eng/EV-04/EV-04C-I01-RC04-Method-B-Implementation.md`. B1+B2 mandatory, shifted envelope plus axial tension, equilibrium lever arm, no stress cap, RC12 PASS for the same bars required, Method A fallback, C diagnostic. 539 tests (512 baseline + 27). Inactive in production (RC12 needs P33/P34) |
| EV-04C-I01 Windows real-API acceptance | **ROWS 3–7, 10 PASS; ROW 8 FAIL; ROW 9 NOT RUN** | evidence `ded1072` (`evidence/ev-04/windows/`); F-EV04-1 (project-open state) and F-EV04-2 (JointReact rc 1) raised |
| EV-04C-I02 Windows acceptance corrections | **IMPLEMENTED, for PM review; Windows rerun pending** | branch `dev/ev-04c-i02-windows-corrections`. F-EV04-2: TEST-ONLY controlled output-selection transaction (capture, select, read, restore and verify in finally; restoration failure = FAIL with no snapshot). F-EV04-1: validate-then-commit project open. 559 tests (539 + 20). Prompt: `docs/dev/EV-04/WINDOWS-TEST-PROMPT-EV-04C-I02.md` |
| EV-04C-I02 Windows acceptance | **PARTIAL ACCEPTANCE (PM 2026-12-10)** | evidence `e6725ee`. F-EV04-1 closed; numerical extraction and row 3.3 accepted for the tested fixture; **R4 FAIL open** (Results.Setup read-back passed, but the Show Tables selection, later reads and the modified state changed); R5 conditional; production restrictions accepted for the tested operations |
| EV-04C-R02 output-selection investigation | **RESEARCH COMPLETE, for PM decision; live diagnostics NOT authorized** | branch `research/ev-04c-r02`; `docs/eng/EV-04/EV-04C-R02-Output-Selection-Investigation.md`. Finding: the Get read-back is not an oracle for the state JointReact uses. Hypothesis H1: reads follow the display selection. Recommendation: C (isolated disposable copy) for real models, B only TEST-ONLY, A not pursued as a guarantee; depends on D1–D5. Wording corrected (injected failure, causal claims, restore scope). TEST-ONLY `--diagnose` with read-only display getters. 574 tests (559 + 15). Procedure: `docs/dev/EV-04/WINDOWS-DIAGNOSTIC-PROMPT-EV-04C-R02.md` |
| Windows real-API acceptance runbook | **PREPARED; execution deferred until the RC04 decision** | `docs/dev/EV-04/WINDOWS-REAL-API-ACCEPTANCE-RUNBOOK.md` |

**Remaining release gates:**
1. CES national choices and amendments;
2. CES 160-5;
3. the geotechnical project basis (DA, q_Rd, settlement);
4. the eccentric punching methodology and benchmark;
5. analytical domain calibration;
6. self-weight provenance at import;
7. the RC04 actual-stress route decision;
8. keyed parameter rows;
9. native ETABS (single instance, Active Instance, successful PID extraction, Windows rerun);
10. the 3.3/8.8 sign-off;
11. production profile authorization;
12. Batch 11B and final R1 acceptance.

---

**Rev H (Batch 11A-C1, PM conditional acceptance of 461f684).** Batches 01 to 10, ENG-01 and ENG-02 are integrated on `dev/batch-11a-integration`; the Batch 11A-C1 corrections are on `dev/batch-11a-c1` @ 461f684 (Windows evidence f11cd59).

## Evidence status matrix (Batch 11A-C1)

| Evidence stream | Status | Basis |
|---|---|---|
| Automated regression | **PASS** | 491/491 on Windows with the real API (f11cd59) and on Linux (461f684); 0 warnings (`evidence/batch-11a-c1/`) |
| Real ETABS API compile | **PASS** | ETABS Ultimate 22.7.0 `ETABSv1.dll`: adapter, tools and plug-in compile, 0 errors (`evidence/batch-11a-c1/windows/logs/01-build.txt`) |
| Windows visual (WPF, Word) | **PASS** (C1 scope) | Batch 11A items 4, 6, 7 plus C1 PM4–PM7 and U-items (`evidence/batch-11a-windows/`, `evidence/batch-11a-c1/windows/`) |
| ETABS live (attach, extraction, reactions, plug-in) | **PARTIAL** | Batch 11A: extraction, reactions (3.1/3.2) and plug-in PASS. C1: explicit-PID attach and multiple-instance refusal PASS; single-instance attach and "Active instance for API" NOT RUN; the PID reaction extraction was BLOCKED (see the gate register) |
| Engineering verification 3.3 / 8.8 | **PENDING SIGN-OFF** | `docs/dev/Batch-11A-C1/ENGINEER-VERIFICATION-3.3-and-8.8.md` (values confirmed against the original evidence) |
| Controlled CES verification | **BLOCKED** | Unresolved CES parameters (all P-values and table rows pending). Remains an R1 engineering blocker |
| Eccentric punching (RC06 with moments) | **BLOCKED** | Applicability not established in R1; BLOCKED by design. Remains an R1 engineering blocker |
| Engineering release | **NOT READY** | Needs the CES verification, the eccentric punching resolution, the 3.3/8.8 sign-off and the remaining PM3 rows |

## Batch 11A-C1 gate register (PM conditional acceptance, 461f684)

| Gate | Status | Basis / note |
|---|---|---|
| PM1 Real-API build + full regression | **PASS** | 488/488 baseline, 491/491 after the PM9 fixes |
| PM2 DLL discovery outside the ETABS folder | **PASS** | Resolved from the ETABS 22 install; no CSI DLL copied or redistributed |
| PM3 Attach | **PARTIAL** | Explicit-PID attach with identity verification and multiple-instance refusal: PASS. Single-instance attach and "Active instance for API": **NOT RUN** (the user's own models were open) |
| PM4 Engine rejection of q ≤ 0 / non-finite | **PASS** | Engine-level tests + UI |
| PM5 Overlap after move/resize | **PASS** | No stale coordination issues |
| PM6 TEST-ONLY rows 7 and 11 | **PASS** | PRELIMINARY only; watermark + banner; offered only with `KSD_ALLOW_TEST_PROFILE=1` |
| PM7 Preview/export consistency | **PASS** | Revision, dimensions and U identical before and after a new save |
| PM8 Original snapshot recovery | **COMPLETE; sign-off PENDING** | SHA-256 recorded (`evidence/batch-11a-c1/windows/item8-B06-originals/`); values match the package §1.1 |
| PM9 Defects within C1 scope | **PASS** | D1 (`--etabs-pid` with several instances), D2 (attach evidence), D3 (U-2 note), all with tests |
| PID reaction extraction (C1) | **BLOCKED (recorded as such)** | `Results.JointReact` returned rc=1 because no output was selected for the session; KSD does not change the output selection. This was **not** a successful reaction extraction. The reactions evidence remains the Batch 11A extraction (items 2.1, 3.1, 3.2) |
| F-C1-1 ETABS save prompt at close | **Accepted observation, not a confirmed KSD defect** | The prompt appeared after an API-read-only session; answered No; the .EDB hash is unchanged. The same prompt appeared in the Batch 11A open/close control run. The read-only and file-hash safeguards are preserved unchanged |
| Engineering verification 3.3 and 8.8 | **PENDING formal sign-off** | Engineer package; approval not given |
| Unresolved CES parameters | **R1 engineering blocker** | Not activated; TEST-ONLY candidates are confined to the test profile |
| Eccentric punching applicability | **R1 engineering blocker** | RC06 with moments stays BLOCKED |

**Deferred minor UI findings** (recorded only; not part of this corrective batch):
- U-5: no UI re-export of an older revision;
- automatic page refresh after actions (Refresh/F5 provided);
- the code-profile status block updates only after F5;
- "Recommend groups" adds no grouping-history entry;
- a foundation-list Sel tick needs two clicks;
- the Validation column truncates messages;
- the identity reports `versionNumber: 0` next to "22.7.0" (E-6).

No new implementation is authorized. Batch 11B is not started.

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
