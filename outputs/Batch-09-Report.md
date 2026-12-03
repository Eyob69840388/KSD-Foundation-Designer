# Batch 09 Report: Functional User Interface (R1)

The work is on branch `dev/batch-09-ui`, created from `76ea627`. It is not merged.

No ETABS model was touched, and no code parameter was activated. The production profile is unchanged: the UI uses the production seed profile, and the UI tests inject a test-only profile through `ICodeProfileProvider`.

## 1. Architecture
The FD-02 layers are reused, and the UI performs no engineering calculation of its own.

| Layer | Project | Notes |
|---|---|---|
| Presentation logic | `src/Ksd.Presentation` (netstandard2.0) | View models, workspace, status presentation, import session, persistence integration. Has no UI-framework types and is unit-tested on Linux |
| Desktop shell | `src/Ksd.App.Wpf` (net48 x64, code-only WPF) | Runs on the approved ETABS-compatible runtime. Has no XAML, so it compiles with reference assemblies. Only draws and binds |
| Engine | `Ksd.Engineering` | Two additive changes. Cancellation-token overloads for `FootingSizer.Size` and `FootingGrouper.Group` (the existing signatures are unchanged). Public `GroupingResult.MemberRefs` |
| Persistence | `Ksd.Persistence` | Adds `KsdStore.GetProjects()`. Everything else is reused: content-addressed snapshots, revisions, calculation sets, approval |
| Live ETABS | Accepted `tools/Ksd.Etabs.Extract` | Started as a separate read-only process (`KSD_EXTRACT_TOOL`). The UI never loads CSI assemblies. This is audited |

**Workflow.** Import → Design → Group → Review → Report is the main path in the navigation bar. Project setup, Foundations, Design settings and Plan are each one click away.

## 2. Pages
| Page | Implemented |
|---|---|
| A. Project setup | Project information, materials, code profile, bearing resistance, groundwater, founding depth, cover, settlement declarations. Typed fields reject invalid entries without changing the project. Code-verification table showing each parameter's value, clause, source and status (PENDING → BLOCKED, PROVISIONAL → NOT VERIFIED). Revision history. Save and reopen |
| B. ETABS import | Snapshot file or live extraction tool. Model identity, lock state, units, file hash before and after. Result availability per combination. Non-concurrent rows cannot be included, and the R1 RSA notice is shown in red. Situation proposals are advisory, and each included row needs the engineer's name. Support selection with column and wall-group proposals (walls need confirmation). The support-to-founding-plane distance is required, with no default. Imported, excluded and blocked lists. Snapshot provenance |
| C. Foundation list | F01/F02, support geometry, coordinates, rotation, founding level, number of combinations, maximum N, design, status badge, missing-input count and text. Filtering by text, type and missing input, and sorting. Select all, shared selection, bulk locks, position and F02 declarations. Reaction editing per foundation. Add and delete |
| D. Design settings | Plan mode, minimum and maximum L/B, projection, increments, thickness range, bar catalogue and spacings, objective (balanced r and concrete cap have no default), evaluation budget, grouping tolerances, material-increase limit, clearance. An Advanced section holds cover, crack width, f_ctk, starters, laps, roughness and partial contact. All approved defaults are pre-filled |
| E. Automatic sizing | Design selected or all foundations, in the background with progress and cancellation. Per row: status, candidate, unrounded maximum U, governing check and combination, optimality, evaluations against the budget, messages. Manual dimension and bar override, re-evaluated by the engine and labelled "manual (not optimized)" |
| F. Grouping | Recommended groups with status, Δ concrete, Δ steel and Δ objective. Individual versus grouped design and quantities for each member. Governing member and combination for each check. Merge and split with re-optimization. Apply (accepted groups only, and each member is re-evaluated under its own combinations). Excluded members, history, stale warning |
| G. Plan coordination | Outlines drawn from the same corner geometry as the engine. Supports, rotation, dimension and group labels. Overlap and clearance issues in red, plus an issue table. Click and Ctrl-click selection, shared with the list. No automatic conversion |
| H. Engineering results | Overall badge, a separate red list of underlying failures, summary reasons. For every check: formal and computed status, unrounded U, governing combination and location, reason, and a "What to do" explanation linked to the page that resolves it. All combinations and locations, and the calculation trace. Report preview for Batch 10 |

## 3. Status presentation
- **Distinct states:** VERIFIED FEASIBLE, PRELIMINARY ("not verified, not for construction"), PASS, FAILED, BLOCKED, NOT VERIFIED, N/A, SEARCH INCOMPLETE, NO FEASIBLE SOLUTION, INVALID SETTINGS, STALE and NOT DESIGNED.
- **Compliance:** `PresentableAsCompliant` is true only for VERIFIED FEASIBLE. Every group badge is preliminary.
- **Underlying failures (PM finding 1):** a computed FAIL under a formal BLOCKED or NOT VERIFIED status is shown as "BLOCKED - CALCULATED FAIL" or "NOT VERIFIED - CALCULATED FAIL", with failure severity.
- **Explanations:** each one is classified as code verification, missing input, unsupported in R1 (eccentric, free edge, off-centroid, R1 domain), import, calculated failure or screening.
- **Approval:** refused unless the current, non-stale design is VERIFIED FEASIBLE. The report preview prints "NOT A VERIFIED DESIGN - NOT FOR CONSTRUCTION" otherwise.

## 4. Persistence
- **Stale results:** every edit goes through `ProjectWorkspace.Edit`. A design is stale when the SHA-256 of its inputs differs: record, project settings, sizing preferences and profile hash. Plan position and notes are excluded. Stale results are never shown as current, and grouping has its own stale hash.
- **Saving:** an input snapshot, then one revision per fresh design (scope = footing) with all calculation sets and the profile hash and engine version, then a grouping-history snapshot. An existing file is never overwritten.
- **Approved revisions** are never changed. A new design becomes a Draft descendant, and the save reports this.
- **Reopen** re-derives every result from the engine, so the statuses and unrounded utilizations are identical to the original session (tested).

## 5. Build and tests
| Suite | Passed | Failed |
|---|---|---|
| Build (Release, `--no-incremental`, 15 projects including the WPF shell) | 0 warnings, 0 errors | – |
| Ksd.Core.Tests | 274 | 0 |
| Ksd.Persistence.Tests | 31 | 0 |
| Ksd.P0.Tests | 60 (+1 architecture audit) | 0 |
| Ksd.Presentation.Tests (new) | 37 | 0 |
| **Total** | **402** | **0** |

The evidence is in `evidence/batch-09/`.

**Test types:**

| Type | Status | Scope |
|---|---|---|
| Automated UI-logic tests (Linux) | 37 | Project creation and reopening; import and input validation; individual and bulk sizing; progress, background thread and cancellation (between and within footings); manual overrides; group recommend, split, merge and apply; plan overlap, clearance, rotation and selection sync; stale invalidation; every status presentation and explanation category; error handling (unreadable snapshot or project, invalid units, unlocked model, refused overrides and groups); UI-to-engine consistency (same candidate, same unrounded U, same evaluation count as a direct engine call) |
| Compile check | Done | WPF shell (net48 x64) built on Linux against the reference assemblies |
| Windows visual test and ETABS live UI | **NOT RUN** | No Windows machine available. Operator runbook: `docs/dev/Batch-09/RUNBOOK-Windows-UI.md`, with a simulated fixture `sample-snapshot.json` |

**Screenshots:** none. The shell has not been rendered, and nothing here is claimed as visually verified.

## 6. Observed behaviour
- **Test profile:** F01 1500 kN gives 2700² (matching the hand calculation), PRELIMINARY, optimality established.
- **Production profile:** sizing returns BLOCKED, or SEARCH INCOMPLETE when the 20 000-evaluation budget runs out first (about 4 s). It never returns an optimum. This is honest, but it is a usability limit: see RR-2.

## 7. Release-risk queue
Recorded in `outputs/R1-Status-and-Task-Queue.md`, Rev E:

| # | Risk |
|---|---|
| RR-1 | Eccentric and edge punching restrictions |
| RR-2 | Production-profile sizing blocked by unresolved parameters |
| RR-3 | Independent validation of optimization pruning |
| RR-4 | Controlled table-valued parameters (CR-T1; not started) |
| RR-5 | Live ETABS verification (Batch 06 extraction and Batch 09 UI, both NOT RUN) |

## 8. Remaining blockers
- **Windows UI verification:** NOT RUN, so the shell's layout and binding behaviour are unverified.
- **Live ETABS extraction:** NOT RUN (Batch 06).
- **Controlled CES verification of P01 to P42:** without it, no design can be VERIFIED FEASIBLE in production.
- **Punching scope (RR-1):** footings with moments cannot be verified in R1.
- **CR-T1** is pending.
