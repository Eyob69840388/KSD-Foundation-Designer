# W12: RC10 local bearing with the joint moment (R1-N2, AUD-R1-022)

- **Status:** implemented. The effective-area basis is PROVISIONAL until the PO confirms it. RC10 stays a screening check and never gives PASS.
- **Code:** `Detailing.LocalBearing`; `RestrictedDomain.JointStress` (the joint solution, now shared by RC09 and RC10).
- **Tests:** `tests/Ksd.Core.Tests/R1Audit_LocalBearingMomentTests.cs`.

## Rule

F_Rdu = A·f_cd, still without the √(A_c1/A_c0) enhancement.

| Joint | A |
|---|---|
| No moment (TOL-T01) | A_c0, as before |
| Moment, resultant inside the joint | min(A_comp, A_eff), with A_eff = (c_x − 2e_x)(c_y − 2e_y) |
| Resultant on or outside the joint | BLOCKED (starter bars are not verified in R1) |

- A_comp is the compressed area from the same compression-only solution as RC09.
- The moments are taken at the joint (slab top), r × F from the imported action.
- For a moment about one axis, A_eff is the auditor's c_y(c_x − 2e). The product form for two axes is the direct extension and is the developer's reading.

## Results on the auditor's DR-04 part B cases

Column 0.4 × 0.4 m, C30/37.

| N, M_int | U before | U on A_comp | U now (A_eff governs) | Status now |
|---|---|---|---|---|
| 2100, 225 (row 8.8) | 0.7721 | 1.1086 | 1.6629 | FAIL |
| 2100, 0 | 0.7721 | 0.7721 | 0.7721 | NOT VERIFIED |
| 2100, 140 | 0.7721 | 0.7721 | 1.1581 | FAIL |
| 2100, 300 | 0.7721 | 1.8015 | 2.7022 | FAIL |
| 2600, 390 | 0.9559 | 2.5490 | 3.8235 | FAIL |
| 600, 90 | 0.2206 | 0.5882 | 0.8824 | NOT VERIFIED |

## Readings to confirm

1. **Minimum normal force.** With the moments kept, a lower N gives a larger eccentricity and can give a higher U. Where G_k is declared, RC10 therefore evaluates both the combination N and N_min (the RC09 state), and reports the worse. It is BLOCKED if the resultant under N_min leaves the joint.
2. **G_k not declared.** RC10 is evaluated with the combination N only, and an open item says that the minimum-force state is missing. It is not BLOCKED, because a FAIL found with the combination N is real information and RC10 cannot give PASS.
3. **Enhancement.** The clause allows up to 3·f_cd with load spread. It is still not used, so a FAIL here does not prove that the footing side is inadequate. Row 8.8 is such a case.

## Consequences

- Footings with a column moment can now FAIL in RC10 where they were NOT VERIFIED. Automatic sizing cannot repair this by changing the footing plan or bottom bars; it needs a larger column, a higher concrete class, or the enhancement decision.
- The `F_Rdu` row of the delta probe uses row 8.8, so it no longer shows 2720 kN. See the N5 evidence.
- The CES 149 §6.7 wording was not checked by the developer. The auditor quoted EN 1992-1-1.
