# R1 Trial 1: full regression and tool runs (T11)

- **Commit tested:** `5e4c687` (`src` and `tests` as committed; Debug build, 0 warnings). Only `tools`, documents and evidence change in T11.
- **When:** 2026-12-19, 22:52 to 23:00 EAT. Windows, .NET SDK 8.0.428, ETABS stub build. ETABS was not used.
- **How:** one project at a time, because of the memory limit of the PC.

## Tests

| Project | Passed | Failed | Skipped |
|---|---|---|---|
| Ksd.Core.Tests | 535 | 0 | 0 |
| Ksd.P0.Tests | 107 | 0 | 0 |
| Ksd.Persistence.Tests | 31 | 0 | 0 |
| Ksd.Presentation.Tests | 80 | 0 | 0 |
| Ksd.Reporting.Tests | 37 | 0 | 0 |
| **Total** | **790** | **0** | **0** |

The baseline at `045b7dd` was 727 / 0 / 0. Full log: `regression.txt`. The changed expected values and their reasons are in `TRIAL-1-CHECKPOINT.md`. No tolerance was changed.

## Tools

| Tool | Result | File |
|---|---|---|
| `r1-delta-probe`, old expected values | 45 PASS, 7 disagreements, 13 observed | `r1-delta-probe-before-expectation-update.md` |
| `r1-delta-probe`, updated expected values | 49 PASS, 2 disagreements, 14 observed | `r1-delta-probe.md` |
| `r1-gate4-impact` | Production gives a verdict in 42 of 42 cases and in 160 of 160 moment cases | `r1-gate4-impact.md` |
| `r1-gate4-v2` | Identical to the N4 and N5 evidence | `r1-gate4-v2.md` |

### Delta probe: the changed rows

| Row | Old expected | New expected | Reason |
|---|---|---|---|
| A3-GT01S | 0.9503147 | 1.0168367 | Peak pressure × 1.07 (P5) |
| A5-GT01S | 0.3441 | 0.368187 | Peak pressure × 1.07 (P5) |
| A3-GT02 | 0.0757398 | 0.0788409 | γ_G,inf = 1.0 on slab and backfill (P7) |
| A3-RC10 | 2720 kN (6800 kN after R1-T5) | 3157.14 kN | A_eff = 0.4 × (0.4 − 2 × 225/2100) m², with k = 2.5 (P3). The R1-T5 edit left out A_eff; that mistake in the tool was corrected here |
| D3-formula | 2128.71 mm², a comparison | an observation | The engine uses the tabulated f_ctm (P8). D3-table (2157.79) now agrees |

The three D1 rows (moment at the slab top) now agree with the auditor's oracle: U = 0.8501, 1.0346 and 1.0542.

**Remaining disagreements (2): A3-RC09 and A3-RC09-U.** They are intended and unchanged since N5. The probe uses the full N, but row 8.8 has a joint moment and no declared G_k, so RC09 is BLOCKED (AUD-R1-020).

### Gate 4 impact

- The closed-perimeter columns (b), (c1) and (c2) are identical to N5 for the 42 cases.
- 42 cases, production: 38 PASS, 4 FAIL. Higher than (c2) in 2 cases (at most +0.97 %, row 8.8), equal in 40.
- 160 moment cases, production: 119 PASS, 41 FAIL; (c2) gives 136 PASS, 24 FAIL. The difference comes from cut perimeters and from the §6.4.3(4)–(5) rule (see W14 and reading 1 in the checkpoint).
- In 77 of the 160 cases production is lower than (c2), by at most 1.17 %, because the approved method deducts the soil-pressure moment inside the perimeter.
- The tool crashed at first, because its set "no production verdict" is now empty. It now selects by the applied moment. The engine was not changed for this.

## Not run

- All native ETABS tests.
- The auditor's own probes (the auditor runs them in a separate clone).

## Release build (T12)

- Release build of `src/Ksd.App.Wpf` and `tools/Ksd.Etabs.Extract` with the installed ETABS 22 `ETABSv1.dll` as a build reference: 0 warnings, 0 errors. The source is the same as in `5e4c687`. No CSI file is in the output or in the repository.
- SHA-256 values: `release-sha256.txt`.
- Start test of the WPF program on this PC, with the TEST-ONLY profile enabled (`ui-smoke.txt`): the window and all nine pages open with no error window. The sample snapshot loads. The new SLS type column, the acknowledgement field and the G_k panel are present. The test process was then stopped.
- **Not tested in the window:** a full design, saving, and the report export (unit tests cover their logic). The extraction tool was built but not run. ETABS was not started or used.

## Sizing preference, 2026-12-21 (AUD-R1-030)

- **Commit tested:** `8cca823`. `src` and `tests` changed after `5e4c687`: `Sizing.cs`, the sizing tests, and five new tests.
- **Tests:** 795 passed, 0 failed, 0 skipped (Core 540, P0 107, Persistence 31, Presentation 80, Reporting 37). Log: `regression-sizing-preference.txt`.
- The brute-force comparisons of the search (random domains, all modes and objectives) agree with the new ranking.
- The Release build was repeated and the trial folder updated; `release-sha256.txt` holds the new values. The start test was repeated with no error.
- The check methods did not change, so `r1-delta-probe` and the gate 4 tools were not run again.

## T2b, 2026-12-21: edge-column punching rule for asymmetric cuts only

- **Commit tested:** `d602dbd`. `src` and `tests` changed after `8cca823`. Base: `406032f`.
- **Tests:** 816 passed, 0 failed, 0 skipped (Core 561, P0 107, Persistence 31, Presentation 80, Reporting 37). Log: `t2b/regression.txt`.
- **`t2b/edge-rule-scope.md`:** all 17 edge-rule FAIL results change to PASS. 160 moment cases: 136 PASS, 24 FAIL (before 119 / 41). Concentric cases and rows 3.3 and 8.8 are identical. No U is higher.
- **`t2b/r1-delta-probe.md`:** identical to the earlier run, except for its date line.
- **`t2b/r1-gate4-impact.md`:** the supplement now gives the same verdict counts as (c2), 136 PASS and 24 FAIL.
- **`r1-gate4-v2.md`:** run again, identical.
- **Release build and trial folder:** updated; new values in `release-sha256.txt`. The start test was repeated with no error.
- `t2/punching-activation.md` and the earlier gate 4 impact file show the state before T2b.

## T2c, 2026-12-21: per-footing switch "Allow thinner footing"

- **Commit tested:** `abd4716`. `src` and `tests` changed after `d602dbd`. Base: `c3e9cdd`.
- **Tests:** 832 passed, 0 failed, 0 skipped (Core 568, P0 107, Persistence 31, Presentation 88, Reporting 38). Log: `t2c/regression.txt`.
- **Existing tests:** one changed, for the new project schema number only. No sizing, check or report result changed.
- **Window test (`t2c/ui-declaration.txt`):** the panel refuses an empty name and reason, stores the declaration, and turns it off again.
- **Release build and trial folder:** updated; new values in `release-sha256.txt`. The start test was repeated with no error.
- The check methods did not change, so the delta probe and the gate 4 tools were not run again.

## T2d, 2026-12-21: stale designs in every report (AUD-R1-031)

- **Commit tested:** `feeee8f`. `src` and `tests` changed after `abd4716`. Base: `1c9cad3`.
- **Tests:** 840 passed, 0 failed, 0 skipped (Core 568, P0 107, Persistence 31, Presentation 88, Reporting 46). Log: `t2d/regression.txt`. No existing expected value changed.
- **New tests (8):** the exported DOCX, PDF and JSON files are read back in five states: designed, one input changed, designed again, allowable pressure changed from 250 to 100 kPa, designed again. In each state the reports agree with the application.
- **The tests find the defect:** with the hash comparison switched off, all 8 fail.
- **Samples:** `t2d/project-summary-F2-stale.json` and `t2d/quantity-schedule-F2-stale.json`. Footing F2 has a changed load and no new design. TEST-ONLY values. The PDF files of the same export were checked by eye.
- **Release build and trial folder:** updated; new values in `release-sha256.txt`. The start test was repeated with no error.
- The check methods did not change, so the delta probe and the gate 4 tools were not run again.
- **Not run:** the export button in the window, and the auditor's probe `probe-dr10u`.
