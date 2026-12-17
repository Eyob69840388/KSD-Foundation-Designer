# R1 corrective programme: consolidated morning report

- **Date:** 2026-12-17/18 (overnight).
- **Branch:** `dev/r1-audit-corrections`.
- **Audit baseline:** `9e8ecda`.
- **Audit commit:** `a4e07aa` (branch `audit/r1-independent-acceptance`).
- **Disposition at audit:** NOT QUALIFIED.

Nothing is merged. There was no production activation and no Batch 11B execution. No ETABS or native testing was done, no real model was touched, and there was no expenditure. The auditor's files (`audit/r1/**`, including the oracle and the probe) are unmodified.

## 1. Frozen corrective commit references (for the independent delta verification)

**Delta range:** `a4e07aa..1c19ddf` (code and evidence). This report is committed on top of it.

| Commit | Work package | Audit item | Kind |
|---|---|---|---|
| `bb38044` | W03: SDK pin (`global.json` 8.0.100, latestFeature), LangVersion 12.0, `Enumerable.Reverse` syntax fix, `.gitattributes` for evidence, SHA-256 integrity tests | CI-3 (AUD-R1-006), CI-9 (AUD-R1-010) | **Correction** |
| `ed33a69` | Overnight checkpoint and continuation record | — | Process |
| `89ed5a1` | W01: RC06/RC07 concentric scope is decided from the action at the column–slab interface (moments and horizontal force, TOL-T01), as well as the base first moments | CI-1 (AUD-R1-001) | **Correction** |
| `d6ebfbf` | W02: RC09 joint stress from N and the biaxial interface moments. Joint tension is BLOCKED (starter bars not verified). Under partial joint compression, c = 0, and σ_n and v_Edi are taken on A_comp. Declared starter bars are not counted. | CI-2 (AUD-R1-002) | **Correction** |
| `edc7d9d` | W06: A_s,min benchmark rows on the engine formula basis, an engine-driven regression test, and the f_ctm basis note in the register | CI-8 (AUD-R1-007) | **Evidence correction** |
| `941aad9` | W04: eccentric punching candidate (Eq. 6.51), **inactive**, with independent benchmarks and methodology EP-1 to EP-6 | Gate 4 | Prepared, not activated |
| `2bf7836` | W05: analytical applicability candidate criteria AC-1 to AC-4, an **inactive** classifier, and a diagnostic Winkler-plate study | Gate 5 | Prepared, not activated |
| `88d01ed` | W07: opt-in γ_G,inf for GT02 (CI-6) and an opt-in stem-weight declaration (CI-10). Defaults are unchanged. CI-5 and CI-7 are specified. | CI-5, CI-6, CI-7, CI-10 | Prepared, PO decisions |
| `4ff03b0` | W08: RC04 Method B production-status guard test and gate analysis G7-1 to G7-6 | Gate 7 (AUD-R1-014) | Investigation |
| `1c19ddf` | W09: FD-01 to FD-05 Rev04 requirement identifier index (88 IDs, with source SHA-256) and a presence test | CI-11 (AUD-R1-015) | **Correction** |

**Not done, deliberately:**

- **CI-4 (option C extraction implementation):** the instruction was "no permanent ETABS extraction policy before native feasibility evidence". It waits for R02 D6.
- **CI-12 (oracle as a CI benchmark):** `tools/r1-delta-probe` is a developer copy that runs against the unmodified oracle. Wiring it into CI is a PM choice.

## 2. Tests

| Point | Total | Notes |
|---|---:|---|
| Audited baseline | 574 | |
| After W03 | 579 | |
| After W01 | 589 | |
| After W02 | 597 | One baseline test (B7 RC09 hand calculation) updated to the corrected closed form. The full-compression variant keeps the original values. No acceptance weakened. |
| After W06 | 601 | |
| After W04 | 616 | |
| After W05 | 620 | |
| After W07 | 626 | |
| After W08 | 627 | |
| **After W09 (final)** | **628** | 0 failed, 0 skipped. Build: 0 errors, 0 warnings. |

Final breakdown: Core 393, P0 107, Presentation 67, Persistence 31, Reporting 30.

**Delta probe** (`evidence/r1-corrections/probe-final.md`, the auditor's probe logic against the unmodified oracle): 47 PASS / 5 "FAIL" / 13 OBSERVED. The audit baseline was 48 / 4 / 13. All five rows are expected:

| Row | Oracle | Engine | Why |
|---|---|---|---|
| D1-U, D1-N2500, D1-N2550 | 0.8501 / 1.0346 / 1.0542 | **BLOCKED** (NaN) | AUD-R1-001 corrected. The false PASS is gone. The inactive W04 candidate reproduces all three within 1e-3. |
| A3-RC09-U | 0.10445 | 0.14997 | **ED-1** (below). v_Rdi 4.488 agrees. |
| D3-table | 2157.79 | 2128.71 | The audit's own demonstration row (tabulated f_ctm). The engine is on the formula basis, which is the intended state of AUD-R1-007. |

## 3. Engineering decisions required (PM / PO)

1. **ED-1: RC09 basis for row 8.8.**
   - The audit expects U 0.10445, on the premise of zero moment at the interface.
   - The probe's row 8.8 action, stated at the founding plane (H 75, M 270), gives an interface moment M_y = 225 kN·m. Then e = 0.107 m > c/6, and the joint is in partial compression.
   - The corrected method gives U 0.14997, with v_Rdi unchanged at 4.488.
   - With M = 0 at the interface, 0.10445 is reproduced exactly (test `R1Audit_InterfaceShearTests`).
   - Decision: confirm the compressed-zone basis (A_comp, c = 0), or state the intended interface action for row 8.8.
2. **Gate 4 (eccentric punching):** EP-1 to EP-6 in `docs/eng/R1-corrections/W04-Eccentric-Punching-Methodology.md`.
   - EP-1: which M_Ed (unreduced versus reduced by the soil moment).
   - EP-2: k interpolation.
   - EP-3: W at a ≠ 2d.
   - EP-4: biaxial combination (linear sum versus SRSS).
   - EP-5: scope.
   - EP-6: H·t/2.
3. **Gate 5 (analytical domain):** AC-1 to AC-4 in `docs/eng/R1-corrections/W05-Analytical-Applicability.md`.
   - AC-1: overhang/h limit (candidate 2.0).
   - AC-2: K_r limit (candidate 0.5).
   - AC-3: E_c basis.
   - AC-4: outcome outside the domain.
   - A gate-5 calibration reference and holdout set are still needed.
   - Note: the row 8.8 geometry (λ = 2.17) would fall outside the candidate λ = 2.0.
4. **CI-6:** option (a) γ_G,inf = 1.0 always on GT02 (recommended), (b) a required favourable combination, or (c) report only. The audit prints 0.078838; its own formula gives 0.0788409.
5. **CI-5:** adopt the unmapped-combination acknowledgement and its open-item severity (the auditor recommends this before release).
6. **CI-7:** RC11 on quasi-permanent combinations only, or keep the conservative behaviour.
7. **CI-10:** make the stem-weight declaration mandatory, or keep the default.
8. **f_ctm for A_s,min:** formula (the engine basis) or tabulated values (register note).
9. **Gate 7:**
   - G7-1: confirm the wording of CES 149 §9.8.2.2(3) for e = 0.15b and z_i = 0.9d. EV-03 records them as values the clause permits, which would make P33 and P34 PublicObserved.
   - G7-2: production RC04 method.
   - Note: closing G7-1 changes production verdicts. For example, S550 goes from 1.0366 to 0.8938.

## 4. Release gates (audit §4): status after this programme

| Gate | Status |
|---|---|
| AUD-R1-001 / 002 corrected | **Done.** Awaiting the auditor's delta re-audit (blocker 1) and ED-1. |
| AUD-R1-003 native extraction | Open. Native work is required (R02 D0a–D6, then option C acceptance). |
| AUD-R1-006 reproducible build | **Done** (`bb38044`). Re-verify on the auditor's SDK 11 machine. |
| 1 CES national choices / production values | Open (PO) |
| 2 CES 160-5 seismic | Open |
| 3 geotechnical basis | Open |
| 4 eccentric punching | Candidate prepared. EP decisions needed. |
| 5 analytical domain | Candidate criteria and a diagnostic study prepared. Calibration needed. |
| 6 self-weight provenance at import | Open. The CI-10 opt-in is a partial aid. |
| 7 RC04 actual stress | Analysis plus a guard test. G7-1 and G7-2 needed. |
| 8 keyed parameter rows | Open |
| 9 native ETABS | Open (morning) |
| 10 3.3 / 8.8 sign-off | Open. ED-1 affects row 8.8 RC09. |
| 11 production profile authorization | Open (PO) |
| 12 Batch 11B / final acceptance | Gated. Readiness is listed in §6. |

## 5. Morning native testing requirements (Windows, disposable models only)

1. **R02 diagnostics D0a–D6** on commit `923cf6d`'s procedure (`docs/dev/HANDOFF-CODEX.md`), with the PM amendments.
   - D0a: no GUI dialogs.
   - D6: a fresh full-folder copy, with SLS1/ULS1 extraction and no reanalysis.
   - Timings: size, copy, open and extract.
   - n = 2 for D1 and D3 (audit NA-01).
2. **Audit native items NA-01 to NA-11** (`audit/r1/07-Native-ETABS-Acceptance.md`):
   - NA-02: option C feasibility (SLS1 −50/1500/−150, ULS1 −75/2100/−225).
   - NA-03 and NA-04: only after CI-4 is implemented following D6.
   - NA-05 to NA-08: supports, combination types, units, single instance.
   - NA-09: release-package audit.
   - NA-10: plug-in smoke on ETABS 22.7.
   - NA-11: end to end.
3. A build and test on the Windows toolchain with this branch: `dotnet --version` should resolve SDK 8 through `global.json`, and 628 tests should pass.

The R02 diagnostic branch `research/ev-04c-r02` is preserved and untouched.

## 6. Batch 11B readiness (preparation only, not executed)

Prerequisites before any Batch 11B start:

1. Auditor delta re-audit of `a4e07aa..1c19ddf`, with a disposition.
2. ED-1 resolved.
3. R02 D0a–D6 complete, and an extraction policy decided (then CI-4 implemented and NA-03/NA-04 run).
4. PO decisions on gates 1, 3, 4, 5, 7, 8 and 11 (or an explicit R1 restriction for each).
5. Row 3.3 and row 8.8 sign-off (gate 10).
6. PM authorization of Batch 11B.

## 7. Overnight continuation

- **Hourly resume (scheduled task, this session):** 23:13–06:13 EAT.
- **One-shot stop:** 07:05 EAT.
- **Single instance:** guaranteed, because one session runs one turn at a time.
- **Usage limits:** a tick that fails is retried at the next tick.
- **No paid API use and no bypass of usage limits.**

All ten work packages were completed in the first window (by 23:15 EAT). The hourly scheduled task is therefore disabled and the report has been posted. The 07:05 stop task remains as a no-op check.
