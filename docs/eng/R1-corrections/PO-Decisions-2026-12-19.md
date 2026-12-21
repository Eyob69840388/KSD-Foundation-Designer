# Product Owner decisions, 2026-12-19 (P1 to P8) and PM answers

- **Authority:** the Product Owner approved P1–P8 as recommended by the PM. The PM answered the developer's questions in the same instruction.
- **Branch:** `dev/r1-trial-1`, from `dev/r1-audit-corrections` @ `045b7dd`.
- **Limits that stay in force:** all parameter values are TEST-ONLY. The CES wording is NOT CONFIRMED. The approved methods may be activated in the engine. Nothing becomes a final "approved design", and reports keep the NOT FOR CONSTRUCTION stamp.

The wording below is copied from the instruction. The work item that carries each decision out is in brackets.

## P1: gate 4, punching (T2)

> P1 gate 4: production RC06 uses candidate v2. Search all 0 < a <= 2d.
> Evaluate every Fig. 6.15 shape: offset line, straight lines, one-edge and corner (closes AUD-R1-026); take the highest U.
> M_Ed per axis = max(|M_int|, |M_int + H·t/2|), signs from the same combination.
> Deduct the soil-pressure moment inside the perimeter, taken from the same free body; if the deduction would increase |M|, use the larger.
> Cut perimeters with moment: the larger of the Table 6.1 linear-sum β and the §6.4.3(4)–(5) rule. RC07 uses the same β rule.
> Column face nearer than d to an edge: open item (edge reinforcement §9.3.1.4), not BLOCK.
> The W01 gate stops blocking on M/H once these are handled. Keep the concentric regression tests.

## P2: RC09 without a moment and without G_k (T3)

> P2 RC09: with no interface moment and no declared G_k the result is NOT VERIFIED (no PASS from cohesion alone). Closes the rest of AUD-R1-024.

## Manual G_k entry, PM answer (T4)

> Manual G_k entry: per column on the Foundations page, with a required source text. Store it in the project file (versioned migration), print it in the report, and pass it into RC09/RC10.
> Show G_k, N_var and N_min, with a warning when N_var < 0.
> Correct W12 per AUD-R1-025 (no "safe direction" claims) and add its two acceptance tests.
> RespCombo.GetCaseList: approved as [UNVERIFIED-API] read-only, but do NOT implement it now; only update the W12 plan.

## P3: RC10 local bearing (T5)

> P3 RC10: resistance on min(A_comp, A_eff), with the two-axis form (c_x − 2e_x)(c_y − 2e_y), plus the §6.7 enhancement: F_Rdu = A_c0·f_cd·sqrt(A_c1/A_c0) <= 3·f_cd·A_c0, with A_c1 per Fig. 6.29 and limited by the footing plan and depth.
> Also evaluate the N_min state when G_k is declared, and report the worse. Undeclared G_k with a moment gives an open item (never a final PASS). Report the new row 8.8 value.

## P4: laps (T6)

> P4 laps (AUD-R1-028): l_0 per layer with that layer's bond condition (bottom: BottomBarsPoorBond; top: poor for h > 250 mm); report the governing layer. Acceptance: 1377.9 mm top, 1205.6 mm bottom, 1722.3 mm bottom in poor bond. Update B6_top_bars_starters_and_laps with the stated reason.

## Bar count in RC12, PM instruction (T7)

> AUD-R1-027: RC12 uses the declared bar count. Acceptance: A_s 4072 mm² in the example. No change where W/n >= 2c + φ.

## P5: gate 5, analytical domain (T8)

> P5 gate 5: activate the classifier with overhang/h <= 2.0. Inside the limit: analytical, with peak contact pressure × 1.07 for bearing checks. Outside: NOT VERIFIED (not BLOCKED), with a "FEM required" note. Leave the K_r criterion out. Record the E_c basis used.

## P6: RC04 Method B (T9)

> P6 Method B (P33/P34): enabled in the TEST-ONLY profile only; the production profile keeps them unresolved, pending the CES 149 §9.8.2.2(3) wording.

## P7 and P8 (T10)

> P7/P8: CI-6 option (a), γ_G,inf = 1.0 on sliding GT02, by default.
> CI-5: an unmapped-combination acknowledgement is required before design.
> CI-7: RC11 crack control on quasi-permanent combinations only.
> CI-10: stem-weight declaration mandatory.
> f_ctm from EC2 Table 3.1 for the listed grades.

## Added on 2026-12-21: sizing (AUD-R1-030)

Question to the Product Owner: "Should sizing prefer footings with overhang/h ≤ 2.0?" Answer:

> Yes, prefer them

**Switch per footing (R1-T2c):** the PM instruction of 2026-12-21 15:30 adds the declaration "Allow thinner footing (outside analytical domain)", with the engineer's name and a reason. Off by default. Source: `docs/pm/PM-LOG.md` on branch `pm/log`. Method: W05, "R1-T2c".

## Added on 2026-12-21: scope of §6.4.3(4)–(5) (PM ruling, limits P1)

The rule applies only where the footing edges cut the 2d perimeter asymmetrically (edge and corner columns). A centred column in a small footing keeps the Table 6.1 linear sum. Source: `docs/pm/PM-LOG.md` on branch `pm/log`, entry 2026-12-21 15:10. Method and effect: W14, "R1-T2b".

## Not authorized

> Do NOT: touch ETABS or .EDB files, merge, start Batch 11B, edit audit/** or research/ev-04c-r02, weaken tests or tolerances, or rewrite history.
