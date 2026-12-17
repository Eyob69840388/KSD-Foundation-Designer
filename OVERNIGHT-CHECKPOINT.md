# R1 overnight corrective programme: checkpoint

- **Branch:** `dev/r1-audit-corrections`, based on audit commit `a4e07aa` (audited baseline `9e8ecda`).
- **Authority:** the PM corrective programme and the autonomous overnight programme (2026-12-17).
- **Stop time:** 07:00 EAT (Africa/Addis_Ababa) on 2026-12-18, which is 04:00 UTC.
- **Resume rule:** read this file, continue from **Current**, and never redo a task marked DONE. Commit and push after each work package, and update this file each time.

## Restrictions (always apply)

- R1 only. No screen interaction, no native ETABS or GUI testing, no real-model changes.
- No merge, production activation, Batch 11B execution or extra expenditure. No paid API use.
- Preserve the auditor's files (`audit/r1/**`, oracle and probe unmodified) and the pending R02 branch `research/ev-04c-r02`.
- No permanent ETABS extraction policy before native feasibility evidence.
- Do not weaken tests or acceptance criteria. Do not activate unresolved methods: new methods stay BLOCKED or candidate-only.

## Work queue

| ID | Item | Audit ref | Status | Commit |
|---|---|---|---|---|
| W01 | Punching scope gate: interface moments and H lever, Mx/My/H-only tests | CI-1, AUD-R1-001 | **DONE** | (see git log `R1-W01`) |
| W02 | RC09 joint stress (N, Mx, My biaxial), tension gives c = 0 or BLOCKED, starter-bar open item | CI-2, AUD-R1-002 | **DONE** (engineering decision ED-1 below) | (see git log `R1-W02`) |
| W03 | SDK pin, LangVersion pin, Reverse fix, `.gitattributes`, integrity tests | CI-3, CI-9 | **DONE** | `bb38044` |
| W04 | Eccentric punching: methodology, candidate implementation (inactive), independent benchmarks | gate 4 | DONE (candidate inactive; gate 4 open) | |
| W05 | Analytical applicability criteria and verification | gate 5 | DONE (candidate inactive; gate 5 open) | |
| W06 | A_s,min benchmark against the engine, f_ctm basis recorded | CI-8, AUD-R1-007 | DONE | |
| W07 | Solutions (PO decision) for unmapped combinations, γ_G,inf, crack combination type, pedestal weight | CI-5, 6, 7, 10 | DONE (CI-6/CI-10 opt-in; CI-5/CI-7 specified; PO decisions) | |
| W08 | RC04 Method B: remaining verification | gate 7, AUD-R1-014 | DONE (guard test + gate analysis; gate 7 open) | |
| W09 | Recover FD01–FD05 requirements (IDs) | CI-11, AUD-R1-015 | DONE (index committed; docs found in the owner's docs repo) | |
| W10 | Full regression, audit probe delta run, Batch 11B readiness preparation (not execution), morning report, frozen refs on #8 | — | DONE (report docs/dev/R1-Corrections-Morning-Report.md; posted on #8) | |

## Current

ALL WORK PACKAGES DONE. Awaiting PM/PO decisions and the auditor's delta re-audit. Hourly resume disabled.

## Tests

- Baseline: 574.
- After W03: **579 passed**, 0 failed, 0 skipped.
- After W01: **589 passed** (+10).
- After W02: **597 passed** (+8). Delta probe (`tools/r1-delta-probe`, `evidence/r1-corrections/probe-after-W02.md`): D2 BLOCKED (joint tension); A3-RC09 v_Rdi 4.488 unchanged. Audit probe: D1 is BLOCKED in all three cases; A4 is unchanged at U 0.8226791529 (`evidence/r1-corrections/probe-after-W01.md`).
- After W04: **616 passed** (Core 382). The eccentric punching candidate reproduces oracle D1 U 0.8501/1.0346/1.0542 within 1e-3; RC06 stays BLOCKED. Decisions EP-1…EP-6 are in docs/eng/R1-corrections/W04-Eccentric-Punching-Methodology.md.
- After W05: **620 passed** (Core 386). Winkler-plate diagnostic: rigid-method face moment conservative in all 48 cases; peak pressure up to 6.3 % under-estimated at overhang/h ≤ 2. Decisions AC-1…AC-4.
- After W07: **626 passed** (Core 392). CI-6 row 8.8 favourable gives GT02 U = 0.0788409 (the audit prints 0.078838, a 3e-6 slip); CI-10 stem 3.6 kN. Defaults unchanged.
- After W08: **627 passed** (Core 393). Production-status P33/P34 → RC12 BLOCKED → Method A (S550 U 1.03664).
- After W09: **628 passed** (P0 107). FD01–FD05 Rev04 found in `ksd-foundation-docs.` (d798d4d); 88 identifiers indexed with source SHA-256.
- Final: **628 passed**, 0 failed, 0 skipped. Delta probe `evidence/r1-corrections/probe-final.md`: 47/5/13 (all 5 expected: D1×3 BLOCKED, ED-1, D3-table).
- After W06: **601 passed** (+4 tests, of which one is a 4-case theory: Core 367). EV-04 benchmark script: 120 values, 64 PASS, 0 FAIL (formula rows added; table rows kept as diagnostic).

## Blockers / notes

- **ED-1 (engineering decision, RC09).** The audit expects row 8.8 to stay at U 0.10445, on the premise "M = 0 at the interface". The probe's row 8.8 action (H 75 and M 270, stated at the founding plane) gives M_y = 225 kN·m at the joint, so e = 0.107 m > c/6 and the joint is partly in tension. The corrected method (c = 0, compressed zone A_comp = 111 429 mm²) keeps v_Rdi = 4.488 but gives U = 0.14997. With M truly 0 at the interface, 0.10445 is reproduced exactly (test). The PM/auditor must confirm the compressed-zone basis (v_Edi = H/A_comp).
- **The auditor's probe stops at D2** after CI-2, because it reads `sigma_n` from a BLOCKED record. A developer copy, `tools/r1-delta-probe` (one-line change, documented), is used for the delta.

- **Native work for the morning** (not tonight): the R02 diagnostics D0a–D6, and NA-01…NA-11 (`audit/r1/07-Native-ETABS-Acceptance.md`).
- **Continuation (configured, existing subscription only):**
  - `trig_0117GqKuAXvBAKALSRbSdW5u` "R1 overnight resume": hourly at :13 EAT, 23:13–06:13, bound to this session. It waits if a turn is running and acts as the retry after a usage reset.
  - `trig_01WdZWrtEiCEkhKPt675eTFM`: one-shot at 07:05 EAT that stops the work, disables the hourly task and posts the morning report.
  - There is no paid API use and no local scheduler.
  - **Limits:** a tick that fires while usage is exhausted may fail; the next hourly tick retries. Single-instance protection comes from the session itself, because one session runs one turn at a time.
