# KSD-FD R1 overnight audit: wp9 (engine baseline 9e8ecda / code 12f2c68)

Generated 2026-12-17 19:40Z by `audit/r1/probe wp9`; TEST-ONLY profile `ETH-EC-2015-TEST-ONLY` (numerical verification only).

## WP9-W01. Punching scope gate at the column–slab interface (expected outcomes are the auditor's)

| ID | Case | Expected | Engine | Verdict | Reason (engine) |
|---|---|---|---|---|---|
| W01-1 | M_y = 1e-7 kN·m at the slab top, no H (below the TOL-T01 floor 1e-6) | evaluated (not BLOCKED) | Pass | **MET** | U = 0.8226791528609247 ≤ 1.0. |
| W01-2 | M_y = 1e-3 kN·m at the slab top, no H (above the floor) | BLOCKED | Blocked | **MET** | Eccentric loading (non-zero first moments at the base): eccentric punching (Eq. 6.51) is outside this concentric screening. |
| W01-3 | M_x = 45 at the slab top, H_y = 75 → base M_x = 0 (cancelled) | BLOCKED | Pass | **NOT MET** | U = 0.8226791528609247 ≤ 1.0. |
| W01-4 | Action at the founding plane (z = 0): H_x = 75 only, base M_y = 0; slab-top moment −h·H_x = −45 | BLOCKED | Pass | **NOT MET** | U = 0.8226791528609247 ≤ 1.0. |
| W01-5 | Pure N at the slab top (concentric control) | evaluated (not BLOCKED) | Pass | **MET** | U = 0.8226791528609247 ≤ 1.0. |
| W01-6 | Pure N at the founding plane (concentric control) | evaluated (not BLOCKED) | Pass | **MET** | U = 0.8226791528609247 ≤ 1.0. |
| W01-7 | Imported: reaction F1 -75, M2 45 at z 0.6, plan rotation 30°; base M = (0, 0) | BLOCKED | Pass | **NOT MET** | U = 0.8226791528609247 ≤ 1.0. |
| W01-8 | Imported: reaction F1 0, M2 0 at z 0.6, plan rotation 30°; base M = (0, 0) | evaluated (not BLOCKED) | Pass | **MET** | U = 0.8226791528609247 ≤ 1.0. |

## WP9-W02. RC09 joint-stress acceptance (auditor criteria)

| ID | N, H, M_x, M_y (slab top) | 6e_x/c + 6e_y/c | Reference U | Engine status | Engine U | Verdict | Engine reason / trace note |
|---|---|---|---|---|---|---|---|
| J0 | 600, 60, 0, 0 | 0 | 0.1216 | Pass | 0.1216 | **MET** | U = 0.1215727448935617 ≤ 1.0. |
| J1 | 600, 60, 0, 30 | 0.75 | 0.1216 | Pass | 0.1216 | **MET** | U = 0.1215727448935617 ≤ 1.0. |
| J2 | 600, 60, 0, 60 | 1.5 | 0.1429 | Pass | 0.1216 | **NOT MET** | U = 0.1215727448935617 ≤ 1.0. |
| J3 | 600, 60, 0, 90 | 2.25 | 0.1429 | Pass | 0.1216 | **NOT MET** | U = 0.1215727448935617 ≤ 1.0. |
| J4 | 600, 60, 0, 150 | 3.75 | ∞ (no equilibrium) | Pass | 0.1216 | **NOT MET** | U = 0.1215727448935617 ≤ 1.0. |
| J5 | 600, 60, 30, 30 | 1.5 | 0.1429 | Pass | 0.1216 | **NOT MET** | U = 0.1215727448935617 ≤ 1.0. |
| J6 | 600, 60, -45, 45 | 2.25 | 0.1429 | Pass | 0.1216 | **NOT MET** | U = 0.1215727448935617 ≤ 1.0. |

**Totals:** 0 PASS, 0 FAIL (oracle disagreement), 0 OBSERVED.
