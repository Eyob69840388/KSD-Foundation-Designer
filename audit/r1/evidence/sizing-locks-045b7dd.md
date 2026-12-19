# Automatic sizing against an exhaustive search (engine 045b7dd)

TEST-ONLY parameters. 240 random cases: 120 columns (concentric) and 120 walls (all with a moment, declared permanent load). Up to 16 plans, 6 thicknesses and 81 bar pairs each. Objectives: Balanced 79, MinimumConcrete 78, MinimumSteel 83.

- **Same optimum:** 103/103 cases with a feasible candidate.
- **No feasible candidate:** 137, sizing also found none in 137.
- Restriction, cases: equal projection 40, locked bars 40, locked L and B 40, locked thickness 40, none 40, square 40. Same optimum found: equal projection 19, locked bars 4, locked L and B 10, locked thickness 18, none 31, square 21.
- No plan allowed by the restriction: 35. Sizing returned InvalidPreferences in 35, of which 35 have no allowed plan.
- Sizing outcomes: Blocked 33, InvalidPreferences 35, NoFeasibleSolution 69, PreliminaryOptimum 103. Governing check at the optimum: GT01-BEARING-SLS 58, RC04-ONE-WAY-SHEAR 6, RC06-PUNCHING-FOOTING 1, RC11-CRACK-WIDTH 14, RC12-ANCHORAGE 23, RC13-REINF-LIMITS 1.
- Pipeline evaluations: sizing 31783, exhaustive 240592 (only candidates cheaper than the best so far are evaluated).
