# W04: Eccentric punching methodology (candidate, gate 4)

- **Status:** candidate only. **Not activated.** RC06 stays BLOCKED for eccentric loading, as required by R1 audit CI-1 and gate 4.
- **Date:** 2026-12-17.
- **Branch:** `dev/r1-audit-corrections`.
- **Implementation:** `src/Ksd.Engineering/EccentricPunchingCandidate.cs`. It has no check id and no CheckResult, and nothing in the pipeline references it.
- **Benchmarks:** `tests/Ksd.Core.Tests/R1Audit_EccentricPunchingCandidateTests.cs`.

## Basis

CES 149:2015 is used, with clause numbering per EN 1992-1-1:

- §6.4.3(3), Eq. 6.51: β = 1 + k·(M_Ed/V_Ed)·u₁/W₁.
- §6.4.4(2), the footing form: v_Ed = V_Ed,red/(u d)·[1 + k·M_Ed·u/(V_Ed,red·W)].
- The governing perimeter is found by searching 0 < a ≤ 2d. v_Rd = v_Rd,c·2d/a (Eq. 6.50).

The resistance, relief and perimeter search are the same as concentric RC06. The only addition is the factor β.

## Decisions required before activation (PO/PM)

| Id | Question | Candidate choice (conservative) | Alternative |
|---|---|---|---|
| EP-1 | Which moment M_Ed? | The column moment at the column–slab interface (slab top, column centroid). It is not reduced by the soil-pressure moment inside the control perimeter. | Net M_Ed, reduced by the moment of the soil reaction inside A(a). Common practice for footings, but not explicit in CES 149. |
| EP-2 | k for c₁/c₂ between Table 6.1 values | Linear interpolation, clamped to the range 0.45–0.80. c₁ is the side parallel to the eccentricity. | Step to the next higher tabulated value. |
| EP-3 | W at perimeter offsets a ≠ 2d | W₁(a) = c₁²/2 + c₁c₂ + 2c₂a + 4a² + πac₁ (Eq. 6.41 with 2d replaced by a). This matches the auditor's oracle. | Integrate W = ∫|e| dl numerically for each a. This gives the same result for a rectangle with rounded corners. |
| EP-4 | Biaxial moments | Linear sum of the two axis terms: β = 1 + k_x·M_y·u/(V·W_x) + k_y·M_x·u/(V·W_y). | Eq. 6.43 SRSS form, which is defined only for the basic 2d perimeter of interior columns. |
| EP-5 | Scope | Full contact; column at the base centroid; perimeters within 2d clear of the edges; V_Ed,red > 0. Anything else is out of scope (BLOCKED). | Extend to partial contact by integrating the non-linear pressure over A(a). |
| EP-6 | Horizontal force at the interface | Included only through the interface moment supplied (r × F to the slab top). No H·t/2 increment. | Add H·t/2 (the moment about the slab mid-depth) to M_Ed. |

Under full contact, with the column at the base centroid, the linear pressure terms integrate to zero over the symmetric area A(a). The relief therefore equals the uniform-pressure relief that RC06 uses. This is exact, not an approximation.

## Independent numerical benchmarks

The references are the auditor's oracle values for probe D1 (AUD-R1-001): the D1 fixture, k = 0.6, governing a.

| N (kN) | H (kN) at 0.6 m | M_top (kN·m) | Oracle U | Candidate U | RC06 status |
|---|---|---|---|---|---|
| 2100 | 75 | −45 | 0.8501 | within 1e-3 | BLOCKED |
| 2500 | 150 | −90 | 1.0346 | within 1e-3 | BLOCKED |
| 2550 | 150 | −90 | 1.0542 | within 1e-3 | BLOCKED |

The test file also covers:

- β checked against a closed-form hand calculation at a = 2d (Eq. 6.41);
- Table 6.1 interpolation;
- additivity of the biaxial terms, and that the sign of M is irrelevant;
- the candidate equalling RC06 exactly for concentric loading;
- partial contact being out of scope.

## Activation path (not done)

Activation needs all of the following:

1. PO/PM decisions EP-1 to EP-6.
2. Gate 4 approval.
3. Wiring the candidate into RC06 in place of the interface-moment BLOCK, with a check-definition entry.
4. A second independent benchmark set: a biaxial case and a rectangular column with c₁/c₂ ≠ 1.

Until then, the R1 audit CI-1 scope gate stays authoritative.
