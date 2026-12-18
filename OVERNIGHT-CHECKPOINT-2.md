# Overnight checkpoint 2 (R1-N1 to R1-N6)

- Branch: `dev/r1-audit-corrections`. Start head: `e54f422`.
- HARD STOP: 2026-12-19 07:00 EAT (04:00 UTC). Then delete the hourly task and finish with N6.
- On resume: continue from the first item not marked DONE. Never redo a DONE item.

## Baseline

`e54f422`: **641 passed, 0 failed, 0 skipped** (Core 406, P0 107, Persistence 31, Presentation 67, Reporting 30), 2026-12-18 21:08 EAT.
Two earlier attempts the same evening produced no test result: the build stopped with `OutOfMemoryException` (PC at its memory limit).
Build and tests are therefore run one project at a time (`-m:1 -nr:false -p:UseSharedCompilation=false`, then `dotnet test --no-build`).

## Work queue

| Item | Status | Commit | Tests |
|---|---|---|---|
| N1 AUD-R1-024, RC09 with undeclared split | DONE | `5c152ad` | 694 passed, 0 failed, 0 skipped |
| N2 AUD-R1-022, RC10 and the joint moment | DONE | `8cda4f5` | 708 passed, 0 failed, 0 skipped |
| N3 W12 design note, G_k from ETABS | DONE | `1b7ef75` | no code change |
| N4 Gate 4 candidate v2 (inactive) | DONE | `90a7658` | 727 passed, 0 failed, 0 skipped |
| N5 Full regression and evidence | DONE | `399fcb6` | 727 passed, 0 failed, 0 skipped |
| N6 Morning report | DONE | commit "R1-N6" | documents only |

## Questions for the PM

1. (N1, raised by the auditor) With no interface moment and G_k not declared, may c·f_ctd alone give a PASS? It assumes N_min > 0. Kept as directed.
2. (N2) RC10 evaluates the N_min state as well when G_k is declared, and reports the worse. Confirm.
3. (N2) With G_k not declared and a moment, RC10 is evaluated with the combination N plus an open item, not BLOCKED. Confirm.
4. (N2, PO) Confirm min(A_comp, A_eff), and its two-axis form (c_x − 2e_x)(c_y − 2e_y). Decide on the §6.7 enhancement (up to 3·f_cd).
5. (N3) Approve `RespCombo.GetCaseList` to check γ_G per permanent case, or engineer confirmation only in the interim?
6. (N3) May manual G_k entry (storage, screen, report) go ahead before CI-4?
7. (N3, PO) Which case types count as permanent (prestress, settlement, permanent earth pressure)?
8. (N4) Perimeter near an edge: keep both shapes (offset line and straight lines of Fig. 6.15) with the higher U?
9. (N4, PO) Accept the soil-pressure deduction (D3)? Without it U has no upper limit at the corners (24 of 160 cases).
10. (N4) Soil moment opposing M_Ed is added. Confirm.
11. (N4) Which β rule applies to cut perimeters with moment (Table 6.1 with a linear sum, or §6.4.3(4)-(5))?
12. (N4) Edge-reinforcement flag: open item or BLOCK? And β for RC07 must be decided before activation.

All items are DONE. The hourly task is removed. Stopped for PM review.
