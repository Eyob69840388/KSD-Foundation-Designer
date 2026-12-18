# N5: full regression and tool runs

- **Commit tested:** `90a7658` (source, tests and tools as committed; full rebuild, 0 warnings, 0 errors)
- **When:** 2026-12-18, between 21:25 and 21:29 EAT. Windows, .NET SDK 8.0.428, ETABS stub build. ETABS was not used.
- **How:** one project at a time, because the PC was at its memory limit.

## Tests

```
Ksd.Core.Tests: passed 492 failed 0 skipped 0
Ksd.P0.Tests: passed 107 failed 0 skipped 0
Ksd.Persistence.Tests: passed 31 failed 0 skipped 0
Ksd.Presentation.Tests: passed 67 failed 0 skipped 0
Ksd.Reporting.Tests: passed 30 failed 0 skipped 0
TOTAL passed 727 failed 0 skipped 0
```

Start of the night (`e54f422`): 641. New tests: 86. No existing test, expected value or tolerance was changed.

## Tools

| Tool | Result | File |
|---|---|---|
| `r1-delta-probe` | 45 PASS, 7 disagreements, 13 observed (was 46 / 6 / 13) | `r1-delta-probe.md` |
| `r1-gate4-impact` | Identical to the W11 evidence | `r1-gate4-impact.md` |
| `r1-gate4-v2` | Identical to the N4 evidence | `r1-gate4-v2.md` |

**New disagreement in the delta probe: A3-RC10.** The probe expects A_c0·f_cd = 2720 kN for row 8.8. RC10 now uses the area that is effective under the joint moment and gives 1262.857 kN (0.4 × (0.4 − 2 × 225/2100) × 17 000). This is the intended change for AUD-R1-022, on a PROVISIONAL basis. Row 8.8 now also lists RC10 among its underlying failures.

The other 6 disagreements are unchanged from `probe-after-AUD-020.md`.

## Not run

- The auditor's own probes on the new commits.
- A build against the real ETABS API, and all native ETABS tests.
