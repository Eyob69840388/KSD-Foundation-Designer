# Trial 1 checkpoint (T1 to T13)

- Branch `dev/r1-trial-1` from `045b7dd`. Baseline: **727 passed, 0 failed, 0 skipped** (2026-12-19). The first attempt ran out of memory while compiling; the second was complete.
- Build and test one project at a time. Never close the owner's programs.

| Item | Status | Commit | Tests |
|---|---|---|---|
| T1 Decision record | DONE | `bcdebaf` | 727 |
| T2 P1 punching RC06/RC07 | DONE | `3b57ca8` | 742 |
| T2a AUD-R1-029 (auditor): k of the moment parallel to the edge | DONE | `10c1af4` | 755 with T4 |
| T3 P2 RC09 cohesion only | DONE | `fdbf186` | 744 |
| T4 Manual G_k | DONE | `096f1ac` | 764 with T5 |
| T5 P3 RC10 | DONE | `6849395` | 764 |
| T6 P4 laps | DONE | `fab4c59` | 766 with T7 |
| T7 RC12 bar count | DONE | `7615bc7` | 766 |
| T8 P5 classifier | DONE | `2a6ca49` | 773 |
| T9 P6 Method B | DONE | `c401cfb` | 790 with T10 |
| T10 P7/P8 | DONE | `5e4c687` | 790 |
| T11 Regression and evidence | DONE | `9590022` | 790 |
| T12 Trial package | DONE | `3843bc9` | 790, start test of the UI |
| T13 Report | DONE | this commit | Issue #8 text on the Desktop; not posted |
| AUD-R1-030 Sizing preference (PO 2026-12-21) | DONE | `8cca823` | 795 |
| T2b §6.4.3(4)–(5) for asymmetric cuts only (PM 2026-12-21 15:10) | DONE | `d602dbd` | 816 |
| T2c Per-footing switch "Allow thinner footing" (PM 2026-12-21 15:30) | DONE | `abd4716` | 832 |
| T2d AUD-R1-031: stale designs in every report (PM 2026-12-21 16:00) | DONE | `feeee8f` | 840 |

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
| `B5.C04_local_bearing…` | F_Rdu 6120 kN | 12240 kN (k 2.0) | T5 (P3, §6.7 enhancement) |
| `R1Audit_LocalBearingMomentTests`, DR-04 part B and other U values | U from min(A_comp, A_eff) | the same U divided by k (2.5; 2.25 for 0.3 × 0.6 m). Row 8.8: 1.6629 FAIL → 0.6652 NOT VERIFIED. N 1000, M 120, G_k 700: 1.8015 → 0.7206 | T5 (P3) |
| same, text "PROVISIONAL" in the method | present | removed; the method is approved, P01/P03 stay provisional | T5 (P3) |
| `tools/r1-delta-probe`, row A3-RC10 | 2720 kN (full area, no k) | 3157.1 kN (A_eff with k 2.5). R1-T5 first wrote 6800 kN, which left out A_eff; corrected in T11 | T5, T11 (P3) |
| `B7.B6_top_bars_starters_and_laps` | l_0 1205.6 mm (Ø20 bottom, good bond) | 1377.9 mm (Ø16 top, poor bond) governs; bottom stays 1205.6, 1722.3 in poor bond | T6 (P4, AUD-R1-028) |
| `EV04.Row_8_8…` GT01-SLS | U 0.9503 | 1.0168 (× 1.07), so FAIL | T8 (P5, peak pressure × 1.07) |
| `B6.Stub_extraction…` q_gross,max | 232.78 kPa | 249.07 kPa | T8 (× 1.07) |
| `B8` F01 square, budget; `B11A` test profile; `B9` (2), `B10` persistence | plan 2700 mm (also 2400 and 2900) | 2800 mm (2500 and 3000), by hand from 250/1.07 = 233.64 kPa | T8 (× 1.07) |
| `B8` F02 width | from 250 kPa (900 mm) | from 250/1.07 kPa (1000 mm) | T8 (× 1.07) |
| `B8.Larger_thickness…` sample plan | 2700 mm | 2800 mm, because 2700 fails GT01 now | T8 (× 1.07) |
| `R1Audit_PunchingScopeTests` −45 case; `…CandidateTests.Concentric…` | RC06 PASS | NOT VERIFIED "FEM required", same U (overhang/h 2.17) | T8 (P5) |
| `B5.Minimum_steel…`, `B4.C04_F01_flexure…` | A_s,min 798.3 / 768.1 mm²/m | 799.2 / 769.1 mm²/m | T10 (P8, f_ctm 2.9 from the table instead of 2.896) |
| `R1Audit_MinimumReinforcementTests` | 2128.71 mm² (formula) for C25 | 2157.79 mm² (table); grades C20 to C50 | T10 (P8) |
| `B8.Reinforcement_governed_by_flexure…` | A_s,min 951.7 mm²/m | 953.1 mm²/m | T10 (P8) |
| `R1Audit_FavourablePermanentTests`, default | U 0.07574 | 0.07884 (γ_G,inf = 1.0) | T10 (P7) |
| `B6` import (2 tests), `B9` import | complete without an acknowledgement | the unmapped combinations must be acknowledged | T10 (P8, CI-5) |
| Test fixtures and tools | nothing declared | SLS declared quasi-permanent, stem weight declared as included; results unchanged | T10 (P8, CI-7, CI-10) |
| `B8.Thickness_governed_by_punching` | sizing gives h 500 mm | 750 mm (overhang 1500 / 2.0); 500 mm is still shown as the lightest passing thickness, governed by punching | AUD-R1-030 (PO 2026-12-21) |
| `B8.Thickness_governed_by_one_way_shear` | h 550 / 500 mm (Method A / B) | 600 mm (overhang 1200 / 2.0); 550 / 500 still shown as the lightest passing | AUD-R1-030 |
| `B8.Budget_expiry…` | 2800 × 2800 × 500 (Method A 550), 500 evaluations not enough | 2600 × 2900 × 600; 500 evaluations are enough now, so the test uses one less than the full search | AUD-R1-030 |
| `B8.Exhaustive_oracle…`, `B11A` brute-force oracles | rank by quantity | rank by overhang/h ≤ 2.0 first, then by quantity | AUD-R1-030 |
| `AUD_R1_029_parallel_moment_uses_the_larger_k` (S32) | production U ≥ 0.3473 | U ≥ 0.3473 where the rule is applied; production equals the linear sum | R1-T2b (PM 2026-12-21): S32 has a centred column |
| `Edge_column_rule_result_is_reproduced_by_hand` | production result | same formula and values, with the rule switched on for the comparison | R1-T2b |
| `A_version_1_file_opens_with_G_k_not_declared` | schema `ksd.project/2`; version 3 refused | schema `ksd.project/3`; version 4 refused | R1-T2c: new declaration in the project file |

R1-T2d changed no existing expected value.

## Readings to confirm

1. T2: §6.4.3(4)–(5) is applied only to edges nearer than 2d, with u1* as drawn in Fig. 6.20. It alone causes 17 of 41 FAIL results in the 160 moment cases. Is it intended for centred columns in small footings? See W14. **Decided 2026-12-21 (PM): no, only for asymmetric cuts.** Done in T2b: all 17 change to PASS.
2. T2: cut and straight lines that meet two opposite edges keep the linear sum, because the clause gives no u1* for them.
3. T3: without G_k and without a moment, a computed U > 1 from cohesion alone stays FAIL. Only the former PASS becomes NOT VERIFIED.
4. T4: KSD cannot check G_k or γ_G against the model, so that finding is always shown. A new import of a footing does not carry the declared G_k over. Designs saved before this build show STALE, because the input hash now includes G_k.
5. T5: A_c1 uses one scale k for both directions ("similar" area), concentric with the line of action, so a wall over the full footing length gets no enhancement. RC10 stays a screening check (never PASS): P01/P03 are provisional, and the transverse tension of §6.7(4) is an open item.
6. T8: the 1.07 is applied to the checks that use the peak pressure (GT01 SLS and seismic). GT01 ULS compares V_d with q_Rd·A' and has no peak pressure, so it is not factored.
7. T8: outside the domain a computed FAIL stays FAIL, and a check blocked by an unresolved parameter stays BLOCKED. RC07, RC09, RC10 and sliding do not use the linear pressure and are not flagged.
8. T8: automatic sizing may still choose a footing outside the domain, because NOT VERIFIED candidates are allowed. The note "FEM required" then appears. **Decided 2026-12-21: yes, prefer them.** Sizing now searches inside the limit first, for every member of a group. It searches outside only when nothing inside is feasible, and then says "FEM required". While nothing inside is found, the inside search may use at most half of the evaluation budget.
9. T9: Method B was already possible with the TEST-ONLY profile. This item adds the proof for both profiles and changes no engine code.
10. T10, CI-6: γ_G,inf = min(1.0, γ_G), so a combination with γ_G = 0.9 keeps 0.9. It covers the weights that KSD adds (foundation, backfill, stem). The permanent part of the column force keeps the factor of the combination. EQU and UPL stay open under AUD-R1-005.
11. T10, CI-7: if no SLS combination is declared quasi-permanent, RC11 is NOT VERIFIED. KSD never guesses the type.
12. T10, CI-10: "mandatory" means an open item on every check that uses the stem weight. The calculation still runs, with the weight treated as included. If KSD adds the weight, it is left out of N_min (RC09, RC10), because G_k does not contain it.
13. T10, CI-5: in the import page the acknowledgement covers the names that are unmapped when the engineer enters their name. A later change of the selection needs a new entry. Projects imported before this build keep their old import record, so import them again.
14. T10, f_ctm: the table is used for C12 to C50. Grades above C50 are still refused by the checks. f_ctk,0.05 stays an engineer input (the decision names f_ctm only).
