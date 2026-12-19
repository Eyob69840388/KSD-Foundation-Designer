# Trial 1 checkpoint (T1 to T13)

- Branch `dev/r1-trial-1` from `045b7dd`. Baseline: **727 passed, 0 failed, 0 skipped** (2026-12-19). The first attempt ran out of memory while compiling; the second was complete.
- Build and test one project at a time. Never close the owner's programs.

| Item | Status | Commit | Tests |
|---|---|---|---|
| T1 Decision record | DONE | `bcdebaf` | 727 |
| T2 P1 punching RC06/RC07 | DONE | `3b57ca8` | 742 |
| T2a AUD-R1-029 (auditor): k of the moment parallel to the edge | DONE | `10c1af4` | 755 with T4 |
| T3 P2 RC09 cohesion only | DONE | `fdbf186` | 744 |
| T4 Manual G_k | DONE | "R1-T4" | 764 with T5 |
| T5 P3 RC10 | TODO | | |
| T6 P4 laps | TODO | | |
| T7 RC12 bar count | TODO | | |
| T8 P5 classifier | TODO | | |
| T9 P6 Method B | TODO | | |
| T10 P7/P8 | TODO | | |
| T11 Regression and evidence | TODO | | |
| T12 Trial package | TODO | | |
| T13 Report | TODO | | |

## Changed expected values

| Test | Old | New | Reason |
|---|---|---|---|
| `R1Audit_PunchingScopeTests`, −45 / −90 / −90 kN·m cases | BLOCKED | U 0.8501 PASS, 1.0346 FAIL, 1.0542 FAIL | T2 (P1). Values published by the auditor |
| same, face check with moment | BLOCKED | β by hand, RC07 evaluated | T2 (P1) |
| same, M_x, biaxial, H only | BLOCKED | evaluated; symmetry, linear sum and auditor bounds | T2 (P1) |
| `R1Audit_EccentricPunchingCandidateTests.D1` | RC06 BLOCKED | RC06 equals the same oracle values | T2 (P1) |
| `R1Audit_EccentricPunchingCandidateV2Tests`, inactive test | no production use; BLOCKED | row 8.8 gives 0.9702 in production | T2 (P1) |
| `B3.Out_of_scope_cases_are_blocked` | M 100 kN·m and near edge BLOCKED | M 1800 (partial contact) BLOCKED; near edge evaluated | T2 (P1) |
| `B8.Larger_thickness…` | h 700 BLOCKED (edge within 2d) | evaluated; the principle is now shown with RC13 at 500 and 800 mm | T2 (P1) |
| `B11A` eccentric sizing | RC06 BLOCKED, no optimum | evaluated, PRELIMINARY optimum with G_k declared | T2 (P1) |
| `B10` report, sample F4 | RC06 BLOCKED, not drawn | evaluated and drawn; a partial-contact sample keeps the BLOCKED test | T2 (P1) |
| `R1Audit_UndeclaredSplitTests`, the 9 actions without a moment | PASS | NOT VERIFIED, same U | T3 (P2, AUD-R1-024) |

## Readings to confirm

1. T2: §6.4.3(4)–(5) is applied only to edges nearer than 2d, with u1* as drawn in Fig. 6.20. It alone causes 17 of 41 FAIL results in the 160 moment cases. Is it intended for centred columns in small footings? See W14.
2. T2: cut and straight lines that meet two opposite edges keep the linear sum, because the clause gives no u1* for them.
3. T3: without G_k and without a moment, a computed U > 1 from cohesion alone stays FAIL. Only the former PASS becomes NOT VERIFIED.
4. T4: KSD cannot check G_k or γ_G against the model, so that finding is always shown. A new import of a footing does not carry the declared G_k over. Designs saved before this build show STALE, because the input hash now includes G_k.
