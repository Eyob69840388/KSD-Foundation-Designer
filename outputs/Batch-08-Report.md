# Batch 08 Report: Automatic Sizing and Grouping (R1)

Branch `dev/batch-08-sizing-grouping`, branched from `ff40bc2`. Not merged.
The existing pipeline is reused: every candidate goes through `FootingPipeline` under all of its combinations. No ETABS model is touched. The production seed profile is unchanged apart from two new parameters added as PENDING VERIFICATION (P41, P42).

## 1. Implemented

### Sizing (`src/Ksd.Engineering/Sizing.cs`, FD-03 / ALG-C34)
- **Plan modes:** independent L/B, square, and equal projection.
- **Geometry preferences:**
  - locked L, B and thickness, and locked bar layers;
  - minimum and maximum L and B; minimum projection;
  - thickness from 300 mm up to the founding depth;
  - plan increment 100 mm, thickness increment 50 mm.
- **F02:** the wall may run to the footing ends (no projection is required along the wall).
- **Reinforcement:** actual constructible arrangements only. Bar diameters and spacings are editable preferences (the catalogue). Code limits stay inside the checks.
- **Objectives:**
  - minimum concrete;
  - minimum steel (requires a concrete cap);
  - balanced J = M_s + r·V_c, where r must be supplied explicitly. There is no default; a missing r gives `InvalidPreferences`.
- **Search:**
  - deterministic, lexicographic and bounded;
  - triples are ordered by a proven lower bound (exact V_c and the lightest bar pair), and the search stops when that bound exceeds the incumbent;
  - every candidate is evaluated against all combinations;
  - utilization is kept unrounded.
- **Proven pruning only:**
  - geotechnical failures (independent of reinforcement) end the triple;
  - failures independent of the bottom-bar option end the triple;
  - directional bar failures retire that direction's option;
  - RC07 face failure prunes smaller d (U decreases with d).
  - There is no thickness monotonicity: a thicker section can become BLOCKED. This is tested.
- **Candidate classes:** VERIFIED FEASIBLE, PRELIMINARY SCREENING, FAILED and BLOCKED.
- **Outcomes:**
  - `VerifiedOptimum`;
  - `PreliminaryOptimum` (always carries a "not a verified optimum" message);
  - `NoFeasibleSolution` (domain exhausted);
  - `Blocked`;
  - `SearchIncomplete` (budget expired before any feasible candidate; not reported as "no solution");
  - `InvalidPreferences`.
- **Optimality:** `OptimalityEstablished` is false when the budget expired or a cheaper candidate was BLOCKED.
- **Warm start:** in independent mode, square plans are searched first. This changes only the visiting order, not the bounds.
- **Initial plan from bearing** is reported.

### Grouping (`Grouping.cs`, ALG-C35)
- **Recommendation:**
  - by dimension similarity of the individual optima (editable tolerances: 200/200/100 mm);
  - only for the same foundation type, f_ck, cover, outer layer and top layer;
  - never by load, area or utilization alone.
- **Common candidate:**
  - searched over the intersection of the member domains, with a proven floor at each member's established optimum;
  - every member is re-verified under all of its own combinations, so the largest footing is never assumed to work.
- **Acceptance:**
  - objective metric increase ≤ `MaxMaterialIncrease` (initially 10 %, configurable);
  - concrete and steel increases are reported separately;
  - individual and grouped quantities are listed per member.
- **Statuses:** `Accepted`, `Single`, `RejectedMaterialIncrease`, `RejectedEngineeringFailure`, `RejectedBlocked`, `RejectedConflict` (incompatible locks or materials) and `SearchIncomplete`.
- **Governing table:** governing member, combination and location per check.
- **Excluded members:** members with no feasible individual design, or with an incomplete import, are excluded with a reason.
- **Manual changes:** `Merge` and `Split` re-optimize the affected groups.

### Geometry coordination (`Coordination.cs`)
- **Overlap:** oriented-rectangle overlap (separating-axis penetration depth), with the founding-level difference reported.
- **Clearance:** exact Euclidean clear distance.
- **Per-footing checks:** support outside the footing; projection below the minimum; locked-dimension conflicts; reinforcement constructibility; missing placement.
- **Reporting only:** conflicts are reported, and the message names F04/F05/F06 (R2) for consideration. There is never an automatic conversion.

### Batch 07 PM findings
| Finding | Action |
|---|---|
| F02 punching: localized loading and wall-end effects, not length alone | New declaration `WallLocalizedLoading` (NotDeclared / NoneDeclared / Present) with a justification. Full-length wall: NOT APPLICABLE only with a justified "none" declaration; undeclared gives NOT VERIFIED; declared localized loading gives BLOCKED (any wall length). A full-length wall's along-wall flexure and crack sections are now NOT APPLICABLE (distribution bars; RC13/RC12-SPACING still apply) instead of BLOCKED |
| RC09 maximum resistance limit | v_Rdi = min(c·f_ctd + μσ_n + ρf_ydμ, 0.5·ν·f_cd), with ν = P41·(1 − f_ck/P42). Final basis when resolved. The same ν now completes the RC07 face resistance (DR-01: P10·ν·f_cd) |
| Controlled table-valued parameters | Added to the R1 queue as a CR item (P18, P22, P31/P32 tables) |
| Declared and calculated settlement | `SettlementBasis` (EngineerDeclared / CalculatedExternally) is required; it is traced and shown in the location text. KSD still does not compute settlement |
| Gates | Preserved. P41/P42 are PENDING VERIFICATION (null) in the seed; candidates 0.6 and 250 MPa are informational only |

### Batch 06 follow-up 3 (combination factor extraction)
Deferred: there is no live verification of allowlist rows 8 to 14. The engineer-confirmed manual factor workflow is unchanged.

## 2. Independent benchmarks
All use the TEST-ONLY profile `B8.Profile`: unresolved parameters take their candidate or textbook values. All are in `tests/Ksd.Core.Tests/Batch08_SizingGroupingTests.cs`.

| Benchmark | Independent reference | Result |
|---|---|---|
| F01 sizing (square) | A ≥ N/(q_a − γ_c·h − γ_s(D − h)) = 1500/219.5 = 6.834 m² → 2700 mm; 2600 fails GT01-SLS | Pass |
| F02 sizing (L locked 3.0 m) | B ≥ N/(L(q_a − …)), rounded up to 100 mm; B − 100 fails GT01-SLS | Pass (1000 mm) |
| Thickness governed by punching | c = 0.4 m, f_ck 40, plan 3.4 m, T16@100: h* = 500; at 450 **only** RC06 fails | Pass |
| Thickness governed by one-way shear | c = 0.6 m, plan 3.0 m, T16@100: h* = 500; at 450 only RC04 fails | Pass |
| Reinforcement governed by flexure | m_Ed = (2100/3.4²)·1.4²/2 = 178.03 kN·m/m; A_s,min = 0.26·2.896/500·1000·632 = 951.9 mm²/m. Chosen T16@200 (A_s,prov 1005); T16@225 fails RC03 | Pass |
| Exhaustive oracle (864 candidates) | Same optimum as brute force; fewer evaluations | Pass |
| Larger is not always better | 2700², h 500 feasible; h 700 BLOCKED (perimeter reaches the free edge) | Pass |
| Locked geometry | 3200 × 2400 honoured; lock below the support gives `InvalidPreferences` | Pass |
| No feasible candidate | Plan ≤ 2500 mm gives `NoFeasibleSolution` | Pass |
| Budget expiry | Budget 2 gives `SearchIncomplete`. Independent mode with budget 500 gives a feasible incumbent, optimality not established | Pass |
| Grouping, different governing combinations | GT01-SLS governed by A/SLS; RC04 governed by B/ULS2; both members re-verified; accepted | Pass |
| Group rejected by material increase | Increase > 10 % gives rejection with separate concrete and steel figures; a 50 % preference accepts | Pass |
| Group rejected by engineering failure | Member bounds cap the plan at 2300 mm, so no common candidate | Pass |
| Incomplete evidence | Seed profile gives `Blocked` (no optimum); incomplete import is never verified and is excluded from groups | Pass |
| Overlapping foundations | 200 mm overlap; 45° rotated 114 mm overlap; 300 mm clearance flagged; corner distance 500 mm accepted | Pass |
| Determinism | Two runs give identical ID, counts and utilization; grouping is independent of member order | Pass |

**Observed behaviour (test profile):** no candidate reaches VERIFIED FEASIBLE in R1. The intrinsic screening checks (GT01-SLS, RC03 and RC10 screening basis) and the provisional parameters keep every result PRELIMINARY. This is correct and is reported explicitly.

## 3. Build and tests
| Suite | Passed | Failed |
|---|---|---|
| Build (Release, `--no-incremental`) | 0 warnings, 0 errors | – |
| Ksd.Core.Tests | 274 | 0 |
| Ksd.Persistence.Tests | 31 | 0 |
| Ksd.P0.Tests | 59 | 0 |
| **Total** | **364** | **0** |

There are 23 new tests. Four existing tests were updated for the intended behaviour changes:
- RC07 reason text;
- RC09 now final basis (PASS);
- the F02 punching declaration;
- the settlement basis.

Evidence is in `evidence/batch-08/`.

## 4. Performance
Release build, single thread, this container. Median of 3 runs (`evidence/batch-08/07-performance.txt`). Pipeline cost is about 0.7 ms per candidate.

| Case | Time | Pipeline evaluations | Result |
|---|---|---|---|
| F01 square, 6 m domain | 0.42 s | 189 | 2700² h500, optimal |
| F01 equal projection | 0.24 s | 189 | same |
| F01 independent, L/B ≤ 3.6 m, h ≤ 1.2 m | 4.9 s | 6 208 | 2700 × 2600 h500, optimal |
| F01 independent, balanced r = 60 | 7.7 s | 14 824 | 2600 × 2700 h550, optimal |
| F01 independent, 6 m domain | 13.4 s | 20 000 (budget) | feasible 2700² incumbent; optimality not established |
| F02, L locked | 0.28 s | 867 | B 1000 h400 |
| 8 footings: individual sizing (square) + grouping | 1.16 s + 0.23 s | – | 3 groups accepted (ΔV ≤ 8.7 %) |

The independent mode over a wide domain is dominated by elongated plans that fail in their long direction. Recommended practice: use square or equal-projection mode, or bounds. An aspect-ratio bound or an analytic shear pre-screen is a possible R2 optimization.

## 5. Remaining blockers
- **Controlled verification:** every check stays NOT VERIFIED or BLOCKED for production until the controlled CES 149/158/160-5 documents verify P01 to P42, so sizing can only give PRELIMINARY optima. P41/P42 have been added.
- **Punching scope (R1):** RC06/RC07 are BLOCKED for:
  - eccentric loading (any moment or horizontal force);
  - loaded area off the centroid;
  - 2d perimeters reaching a free edge;
  - F02 localized loading.
  So sizing cannot return a feasible design for such footings. Truncated-perimeter and eccentric punching are not implemented.
- **Live ETABS:** the Batch 06 live run (allowlist rows 8 to 14, reaction sign, `JointReact` step type) is still NOT RUN. Combination-factor extraction is deferred until then.
- **Table-valued parameter CR:** needed before P18, P22 and P31/P32 can be activated.
