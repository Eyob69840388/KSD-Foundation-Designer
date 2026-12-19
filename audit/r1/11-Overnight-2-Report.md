# Overnight 2 report (2026-12-18/19)

| | |
|---|---|
| **Disposition** | **NOT QUALIFIED** |
| Developer head reviewed | `045b7dd` (`dev/r1-audit-corrections`), all of R1-N1 to R1-N6 |
| Last fetch | 2026-12-19 07:02 EAT: no commit after `045b7dd` |
| Code basis | EN text only, CES wording NOT CONFIRMED. The CES repository was still empty at 2026-12-18 21:05 EAT. |
| Limits kept | No ETABS, no merge, no production authorization, no edits to dev/* or research/* |

## 1. Why NOT QUALIFIED

1. **Native ETABS acceptance has not been run.** AUD-R1-003 (HIGH), 008 and 009 stay open, as do NA-01 to NA-11 and R02.
2. **A false PASS is possible in two places.** Laps in poor bond (AUD-R1-028, new), and RC09 without a moment when the permanent load is not declared (AUD-R1-024, remaining part). Both were found with TEST-ONLY parameters.
3. **Owner decisions are open:** code parameters, gate 4 (EP-1 to EP-6), gate 5 limits, P33/P34 and gate G7-2, favourable load factors, the RC10 area basis, and the G_k import design.
4. **Common cases end in BLOCKED.** Punching is BLOCKED for footings with a column moment or with a 2d perimeter reaching the edge. RC09 is BLOCKED for imported combinations with a joint moment, because no permanent load is imported. This is safe, but no verified design is possible there.

## 2. What the developer delivered and what was verified

| Item | Commit | Result |
|---|---|---|
| N1: RC09 undeclared permanent load with a moment | `5c152ad` | Verified. Columns 400/400, walls 300/300. AUD-R1-024 partly closed. |
| N2: RC10 effective area under a joint moment | `8cda4f5` | Verified. Columns 400/400, walls 300/300. AUD-R1-022 closed; the area basis is provisional. |
| N3: G_k design note | `1b7ef75` | Structure sound. Two statements about the safe direction are wrong (AUD-R1-025). |
| N4: gate 4 candidate v2 | `90a7658` | Numbers verified 4404/4404. Confirmed inactive. One gap (AUD-R1-026). |
| N5, N6: evidence and report | `399fcb6`, `921ba90`, `045b7dd` | Hashes match. |

- **Regression:** 727 passed, 0 failed at `90a7658` (the floor is 641). Source, tests and tools are identical at `045b7dd`.
- **Existing tests:** no expected value or tolerance changed in N1 to N6.
- **Commit messages:** no AI model names in the seven commits.

## 3. New findings

| ID | Severity | Finding | Action before release |
|---|---|---|---|
| AUD-R1-028 | MEDIUM | Lap length always assumes good bond. Laps in top bars, or in bottom bars declared in poor bond, can be 30 % too short and still show PASS (47 of 600 random layouts). | Fix, or return NOT VERIFIED for these laps |
| AUD-R1-025 | MEDIUM | The G_k design note calls two kinds of error conservative when they are not. | Correct before G_k import is built |
| AUD-R1-026 | LOW | Candidate v2 omits the one-edge and corner perimeters of Figure 6.15. | Correct before activation |
| AUD-R1-027 | LOW | RC12 can lose one bar, so U is up to 10 % too high. Safe side. | Fix when convenient |

025 and 026 concern this night's work. 027 and 028 were there before it.

## 4. Status of all 28 findings

- **Closed (9):** 001, 002, 006, 007, 010, 014, 015, 020, 022.
- **Partly closed (1):** 024.
- **Open (18):** 003, 004, 005, 008, 009, 011, 012, 013, 016, 017, 018, 019, 021, 023 (observation only), 025, 026, 027, 028.

## 5. Independent checks without new commits

Each uses the auditor's own calculation on random footings with TEST-ONLY parameters.

| Check | Result |
|---|---|
| RC04 Method A and Method B with moments | 2384/2384 and 2379/2384; the 5 are AUD-R1-027 |
| RC03 flexure, RC11 crack width, with moments | All agree; 4 non-yielding sections correctly BLOCKED |
| RC03, RC11 in partial contact and hogging | All agree |
| Section forces, partial contact about both axes | All agree (600 footings) |
| Bearing, sliding, overturning, uplift | All agree (600 footings) |
| Cover, spacing, steel limits, anchorage, starters | All agree |
| Laps | Good bond agrees; poor bond is AUD-R1-028 |
| Automatic sizing against exhaustive search | Same optimum 167/167, and 103/103 with plan modes and locks |

- **AUD-R1-005 measured for overturning:** unfavourable factors on stabilising loads give no warning. Against 0.9 on permanent load and no surcharge, U is up to 1.86 times higher.
- **Where my own calculation was corrected:** the RC03 minimum steel and yield rules were added after reading the engine, and a groundwater height error was mine. Both are recorded in the register.
- **Not checked:** ETABS, the user interface, grouping, persistence, reports, CES wording.

## 6. Decisions needed

1. **PO:** may laps be declared in R1? If yes, AUD-R1-028 blocks the release.
2. **PO:** RC09 for a joint without a moment and without a declared permanent load: BLOCK it, or accept cohesion alone?
3. **PO:** RC10 area basis (provisional now), gate 4 EP-1 to EP-6, gate 5 limits, P33/P34.
4. **PO:** favourable load factors for sliding, overturning and uplift (AUD-R1-005).
5. **PM:** schedule corrections for 025, 027 and 028, and the native ETABS acceptance.

Evidence: `evidence/`, `09-Delta-Reviews.md` (DR-06 to DR-08), `02-Findings-Register.md` (addenda 8 to 15).
