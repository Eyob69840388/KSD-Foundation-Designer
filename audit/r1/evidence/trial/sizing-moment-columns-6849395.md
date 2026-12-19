# Automatic sizing against an exhaustive search (engine under DR-09, columns with moments)

TEST-ONLY parameters. 120 random cases: 60 columns (concentric) and 60 walls (all with a moment, declared permanent load). Up to 16 plans, 6 thicknesses and 81 bar pairs each. Objectives: Balanced 33, MinimumConcrete 40, MinimumSteel 47.

- **Same optimum:** 84/84 cases with a feasible candidate.
- **No feasible candidate:** 36, sizing also found none in 36.
- Restriction, cases: none 120. Same optimum found: none 84.
- No plan allowed by the restriction: 0. Sizing returned InvalidPreferences in 0, of which 0 have no allowed plan.
- Sizing outcomes: Blocked 13, NoFeasibleSolution 23, PreliminaryOptimum 84. Governing check at the optimum: GT01-BEARING-SLS 56, RC04-ONE-WAY-SHEAR 1, RC06-PUNCHING-FOOTING 1, RC11-CRACK-WIDTH 9, RC12-ANCHORAGE 13, RC12-SPACING 2, RC13-REINF-LIMITS 2.
- Pipeline evaluations: sizing 43727, exhaustive 436481 (only candidates cheaper than the best so far are evaluated).
