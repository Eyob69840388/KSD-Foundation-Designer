# W13: gate 4 candidate v2 (R1-N4)

- **Status:** INACTIVE and NOT APPROVED. Production RC06 is unchanged and still BLOCKED for eccentric loads, horizontal force and perimeters that reach an edge.
- **Code:** `src/Ksd.Engineering/EccentricPunchingCandidateV2.cs`. Only tests and `tools/r1-gate4-v2` call it, and a test checks that no other file under `src` names it.
- **Evidence:** `evidence/r1-corrections/n4/gate4-v2.md`. Parameter values are TEST-ONLY.
- **Source limit:** the CES 149 text was not opened. Clause content follows the auditor's reading of EN 1992-1-1 in `10-Standards-Opinions.md`. The CES wording must be confirmed before any activation.

## Options implemented (recommended by the PM, not approved)

| Option | Implementation |
|---|---|
| **D1** search | Concentric and eccentric, all 0 < a ≤ 2d. Perimeters that meet an edge follow §6.4.2(4) and Fig. 6.15, and the unsupported edge is not counted in u. `EdgeReinforcementRequired` is set when a column face is nearer than d to an edge (§6.4.2(5)). |
| **D2** moment | Per axis: M_Ed = max(\|M_int\|, \|M_int + H·t/2\|), with signs from the same combination. Both values come from r × F, at the slab top and at mid-depth. |
| **D3** switch | `DeductSoilPressureMoment`: the moment of the linear soil pressure inside the perimeter is deducted (default, PM recommendation) or not. |

Unchanged from candidate v1: Eq. 6.51, k from Table 6.1, W = ∫\|e\|dl, a linear sum for two axes, full contact, centred column.

### Two perimeter shapes near an edge

Fig. 6.15 shows lines that run perpendicular to the edge. The auditor cut the normal offset line where it meets the edge. The straight shape has a shorter or equal u, but it also encloses more soil, so neither always governs. The candidate evaluates **both and keeps the higher U**. The results below also give the offset line alone, to compare with the auditor.

### Deduction rule (D3)

- The deducted moment is M·I(inside)/I(footing), where M is the smaller of \|M_Ed\| and the moment at the founding plane.
- It is signed. If the moment at the founding plane opposes M_Ed, the soil moment is added.
- Friction on the base is not used.

## Results

Counts of evaluated cases. All cases were evaluated; none was out of scope.

| Set | D3 | PASS | FAIL | Inside governs | Edge-cut | Corner |
|---|---|---:|---:|---:|---:|---:|
| 40-case sweep | either | 36 | 4 | 40 | 0 | 0 |
| 160 moment cases | deducted | 136 | 24 | 160 | 0 | 0 |
| 160 moment cases | not deducted | 112 | 48 | 136 | 0 | 24 |
| 600 narrow footings (concentric) | either | 346 | 254 | 119 | 481 | 0 |
| Rows 3.3 and 8.8 | either | 2 | 0 | 2 | 0 | 0 |

- **Today**, RC06 evaluates 18 of the 40 cases and none of the 160. See `W11-Gate4-Impact-Study.md`.
- **Rows 3.3 and 8.8:** M_Ed = 247.5 kN·m. U = **0.9702** deducted and **0.9749** not deducted.
- **Edge reinforcement flag:** 3 of 40 (S06, S28, S30, as the auditor found), 12 of 160 and 298 of 600.
- **Offset line only, narrow set:** 348 PASS and 252 FAIL. The straight shape turns 2 more cases into FAIL.

### What the results say about D3

Without the deduction, the full moment stays on a perimeter that shrinks to the footing corners, so U has **no upper limit**. This happens in 24 of the 160 cases, and all are FAIL. It comes from the model, not from the footing. With the deduction, no case is governed by a cut perimeter in this set. The deduction is equilibrium and is not stated in §6.4.4(2), so it needs a decision.

### Inside-only search is not enough

In the narrow set, 87 footings PASS inside and FAIL on a perimeter that meets an edge (85 with the offset line only). This agrees with the auditor's advice against an inside-only rule.

## Comparison with the auditor

| Quantity | Auditor | Candidate v2 (offset line) |
|---|---|---|
| Sweep: cases with cut perimeters; governing | 22; 0 | 22; 0 |
| 88 moment cases, deducted: governing | 0 | 0 |
| 88 moment cases, not deducted: governing | 24 | 24 |
| Narrow: cut governs | 471 | 470 |
| Narrow: inside PASS, cut FAIL | 86 | 85 |
| D2 column (five actions) | 0.9749, 0.8501, 1.0346, 1.0542, 0.8364 | the same |

**The two differences of one are explained.** The auditor's settings were re-run here and gave 471 and 86.
- **N41, N530, N548:** the auditor's perimeter uses 400 arc points, which makes u slightly short and U up to about 0.4 % high. With 20 000 points its method moves to the candidate's side in all three.
- **N417:** at exactly the edge distance, rounding in the auditor's method drops the side facing the edge already in the inside search (1.131 against 0.995). The candidate takes that state as the start of the cut search, so the overall result is the same FAIL.

At the same a, 2790 values agree with the auditor's method at 40 000 points: the largest relative difference is 1.7E-8 inside and 7.0E-5 for cut perimeters.

## What would change in production on activation

Line numbers are for commit `90a7658` (R1-N4). **None of this was done.**

| File and lines | Change |
|---|---|
| `RcChecks.cs` 568–569 | Remove the BLOCK for first moments at the base |
| `RcChecks.cs` 575–577 | Remove the BLOCK for moment at the slab top |
| `RcChecks.cs` 578–581 | Remove the BLOCK for horizontal force |
| `RcChecks.cs` 584–586 | Remove the BLOCK for perimeters that reach an edge |
| `RcChecks.cs` 490–509 | Replace the concentric search with the candidate's search. The centroid and stem checks (582–583, 587–589) stay. |
| `RcChecks.cs` 511–540 | Trace: add M_Ed per axis, β, W, perimeter type and the deducted moment; `u(a*)` and `A(a*)` from the cut geometry |
| `RcChecks.cs` 422–428 | RC07 shares the scope BLOCK, so removing it would also evaluate the column face **without β**. RC07 needs its own decision first (Eq. 6.53 includes β). |
| `RcChecks.cs` 390–398 | Scope text in the class summary |
| `CodeProfiles.cs` 430 | RC06 definition: scope and registry version |
| `Completeness.cs` 87–89 | RC06 and RC07 applicability text |
| `FootingPipeline.cs` 174–183 | Pass the edge-reinforcement condition on as an open item |
| `Sizing.cs` 398–407 | Recheck the pruning rules. RC07 is listed there as independent of the footing geometry, based on today's scope. |
| `ReportBuilder.cs` 466–486 | Draw cut and straight perimeters |
| Tests | The W01 tests that expect BLOCKED would need PM approval to change |

Partial contact, off-centre columns and walls (F02) stay BLOCKED.

## Questions for the PM and PO

1. **Shape near an edge:** keep both shapes with the higher U, or one of them?
2. **D3:** accept the soil-pressure deduction? If not, how should perimeters near the corners be treated?
3. **Opposite signs:** confirm that the soil moment is added when it opposes M_Ed.
4. **Cut perimeters with moment:** the candidate keeps k from Table 6.1 and the linear sum. §6.4.3(4)–(5) gives other rules for edge and corner columns. Which applies to a centred column in a small footing?
5. **Edge reinforcement:** should the flag be an open item or a BLOCK?
6. **RC07:** decide β at the column face before activation.
