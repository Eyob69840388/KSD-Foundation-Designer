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
| N1 AUD-R1-024, RC09 with undeclared split | DONE | commit "R1-N1" | 694 passed, 0 failed, 0 skipped |
| N2 AUD-R1-022, RC10 and the joint moment | TODO | | |
| N3 W12 design note, G_k from ETABS | TODO | | |
| N4 Gate 4 candidate v2 (inactive) | TODO | | |
| N5 Full regression and evidence | TODO | | |
| N6 Morning report | TODO | | |

## Questions for the PM

1. (N1, raised by the auditor) With no interface moment and G_k not declared, may c·f_ctd alone give a PASS? It assumes N_min > 0. Kept as directed.
