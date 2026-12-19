# Automatic sizing against an exhaustive search (engine 5e4c687, columns with moments)

TEST-ONLY parameters. 120 random cases: 60 columns (concentric) and 60 walls (all with a moment, declared permanent load). Up to 16 plans, 6 thicknesses and 81 bar pairs each. Objectives: Balanced 33, MinimumConcrete 40, MinimumSteel 47.

- **Same optimum:** 66/66 cases with a feasible candidate.
- **No feasible candidate:** 54, sizing also found none in 54.
- Restriction, cases: none 120. Same optimum found: none 66.
- No plan allowed by the restriction: 0. Sizing returned InvalidPreferences in 0, of which 0 have no allowed plan.
- Sizing outcomes: Blocked 6, NoFeasibleSolution 48, PreliminaryOptimum 66. Governing check at the optimum: GT01-BEARING-SLS 47, RC04-ONE-WAY-SHEAR 1, RC06-PUNCHING-FOOTING 3, RC11-CRACK-WIDTH 8, RC12-ANCHORAGE 6, RC12-SPACING 1.
- Pipeline evaluations: sizing 18013, exhaustive 519191 (only candidates cheaper than the best so far are evaluated).
