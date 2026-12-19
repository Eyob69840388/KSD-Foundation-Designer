# Automatic sizing against an exhaustive search (engine 045b7dd)

TEST-ONLY parameters. 240 random cases: 120 columns (concentric) and 120 walls (all with a moment, declared permanent load). Up to 16 plans, 6 thicknesses and 81 bar pairs each. Objectives: Balanced 77, MinimumConcrete 86, MinimumSteel 77.

- **Same optimum:** 167/167 cases with a feasible candidate.
- **No feasible candidate:** 73, sizing also found none in 73.
- Sizing outcomes: Blocked 32, NoFeasibleSolution 41, PreliminaryOptimum 167. Governing check at the optimum: GT01-BEARING-SLS 110, RC04-ONE-WAY-SHEAR 5, RC11-CRACK-WIDTH 15, RC12-ANCHORAGE 28, RC12-SPACING 8, RC13-REINF-LIMITS 1.
- Pipeline evaluations: sizing 101734, exhaustive 920258 (only candidates cheaper than the best so far are evaluated).
