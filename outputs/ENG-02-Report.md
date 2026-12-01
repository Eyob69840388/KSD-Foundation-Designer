# ENG-02 — Targeted code evidence and punching moment verification (OD-4)

**Issue:** #3 · **Author:** Claude Chat (engineering advisor) · **Branch:** `dev/eng-02-od4-code-evidence` · **Date:** 1 December 2026
**Status:** research report. No code parameter is activated, no controlled verification is claimed, and nothing is merged.

## 1. Summary

1. **OD-4 (reduced vs unreduced MEd in EC2 Eq. 6.51).** Two technically defensible alternatives exist:
   - **A (unreduced):** use the column moment MEd, as in the literal first-generation EC2 expression.
   - **B (reduced):** use MEd,red = MEd − ΔMEd, where ΔMEd is the moment of the net soil pressure inside the control perimeter. This is consistent with treating the soil reaction inside the perimeter as relief, as Model Code 2010 does for the shear force.

   **No controlled or code-text evidence found permits B under the first-generation EC2 / CES 149.** B is an inference from mechanics and from secondary practice.
2. **Impact is small for rigid, full-contact pads.** In the benchmark (§4), B lowers the governing utilisation by **0.5 %, 0.9 % and 1.5 %** for M = 150, 300 and 600 kNm on a 3 × 3 m pad. **The alternatives are therefore not material** for routine F01 cases, and **no owner decision is needed now**.
3. **Recommendation (for PM/QA review; not an owner decision):**
   - Keep **A** as the governing rule in ALG-C22.
   - Compute **B** only as a traced diagnostic, never used for the verdict.
   - For biaxial moments, use the **additive two-axis form** as conservative screening under ALG-C23 (VR).
   - Re-open OD-4 only if EC-1 or C23 cases show a difference of more than 5 % or a change of verdict.
4. **CES provenance.** Claude Code reports having extracted the relevant clauses from Product-Owner-supplied CES copies (comment on #1). A provenance-note request is posted on #3, and a template is in Appendix A.
5. **CES 160-5:2023.** It is **listed** in the 2026 IES catalogue. **No free copy was found**, and purchase is not authorised, so access stays **BLOCKED**. The catalogue title matches the *first-generation* EN 1998-5 title, while CES 160-4:2026 carries the *second-generation* title. This is an inference, recorded in §5.

## 2. Evidence classification

| Statement | Source | Evidence level (FD-05 §2) |
| --- | --- | --- |
| Eq. 6.51: vEd = VEd,red/(u·d)·[1 + k·MEd·u/(VEd,red·W)], k from Table 6.1, W "similar to W1 but for perimeter u" | EN 1992-1-1:2004 §6.4.4(2), as reproduced in public implementations (e.g. a code library describing Eq. 6.51 as the punching stress for eccentric loading of slabs and column bases, with parameters VEd,red, u, d, k, MEd, W) | PUBLIC OBSERVED / REPORTED |
| CES 149 contains Eq. 6.51 and Table 6.1 | Claude Code, issue #1 comment, from PO-supplied copies; hashes to be filed (Appendix A) | REPORTED (uncontrolled; provenance pending) |
| MEd in the EC2 β expression is the moment about the centroidal axis of the control perimeter | Secondary software documentation | PUBLIC OBSERVED (secondary) |
| No explicit EC2 (1st gen) rule reduces MEd by the soil-pressure moment | Absence in the reviewed text and secondary sources | INFERENCE (negative finding; to be confirmed against controlled CES 149) |
| MC2010 takes the design shear force as the support reaction reduced by actions inside the basic control perimeter, including soil pressure at footings | fib MC2010 final draft §7.3.5.2 | PUBLIC OBSERVED (not an Ethiopian code) |
| MC2010 eccentricity uses the resultant of shear forces relative to the control-perimeter centroid (worked example: eu = Md/Vd − Δe) | EPFL MC2010 design example | PUBLIC OBSERVED (slab example; extension to footings is inference) |
| German practice: soil relief 100 % with an iterative perimeter, 50 % for a simplified 1.0d perimeter; biaxial extension NA.6.39.1 | DIN EN 1992-1-1/NA via secondary documentation | PUBLIC OBSERVED (foreign NA; not applicable in Ethiopia) |

Sources for the public items:
- Code library describing Eq. 6.51 parameters: "Calculation of punching shear stress for eccentric loading of slabs and column bases without shear reinforcement. EN 1992-1-1:2004 art.6.4.4(2) - Formula (6.51)" ([source](https://blueprints.readthedocs.io/en/stable/API%20reference/codes/eurocode/en_1992_1_1_2004/chapter_6_ultimate_limit_state/formula_6_51/))
- Secondary definition of MEd: "MEd = the moment around the centroidal axis of the control perimeter" ([source](https://dlubal.com/en/support-and-learning/support/knowledge-base/001389))
- MC2010 design shear force: "the support reaction reduced by the actions applied inside the basic control perimeter (such as gravity loads, soil pressure at footings and deviation forces of prestressing cables)." ([source](https://ibeton.epfl.ch/MC2010Punching/2011-09-23_MC2010_Final_draft.pdf))
- MC2010 worked example: "eu = − Δe = − 0 = 12 mm" ([source](https://www.scribd.com/document/476002915/NMC-Example-111215-pdf)), with Md/Vd in the same expression.
- German practice on soil relief: "the sum of the soil pressures within the punching cone may be assumed as having an unloading effect of 100% if the critical perimeter in the punching shear design of the foundation slab is determined iteratively. If, to simplify the calculation, the constant control perimeter is taken at a distance of 1.0 d, 50% of the sum of the soil pressures within the constant control perimeter may be assumed as having an unloading effect." ([source](https://dlubal.com/en/support-and-learning/support/knowledge-base/000781))
- German biaxial extension: "the German Annex [2] provides the expanded Expression (NA.6.39.1) for considering biaxial load eccentricity" ([source](https://dlubal.com/en/support-and-learning/support/knowledge-base/001389))

## 3. Pressure integration (governing method for ALG-C22 relief terms)

**Region.** The rounded control region of a c1 × c2 loaded area at offset a, centred on the column.

| Quantity | Closed form |
| --- | --- |
| Area | A(a) = c1·c2 + 2(c1 + c2)·a + π·a² |
| Second moment (x² about the column axis) | I(a) = c2·c1³/12 + 2·c2·[(c1/2 + a)³ − (c1/2)³]/3 + 2·a·c1³/12 + 4·[(c1/2)²·π·a²/4 + 2·(c1/2)·a³/3 + π·a⁴/16] |
| Perimeter | u(a) = 2(c1 + c2) + 2π·a |
| Perimeter modulus | W(a) = c1²/2 + c1·c2 + 2·c2·a + 4·a² + π·a·c1 (equals EC2 Eq. 6.41 at a = 2d) |

**Linear net pressure** p(x,y) = p0 + gx·x + gy·y, untruncated full contact:
- ∫p dA = p0·A(a), so Vred = NEd − p0·A(a). The gradient terms integrate to zero by symmetry.
- ∫x·p dA = gx·I(a), so ΔMEd,y = gx·I(a). Similarly ΔMEd,x = gy·Ix(a), with c1 and c2 swapped.

**Not valid for:**
- partial contact (clip the region by the active half-plane, including arcs);
- a perimeter truncated by a free edge;
- a stepped region;
- FEM pressure fields.

In those cases, integrate the actual field numerically with refinement to TOL-T01/T09, or sum FEM spring reactions and their moments inside the region. The perimeter centroid shift (MC2010 Δe) applies only to clipped perimeters, which fall under ALG-C23 (VR).

## 4. Benchmarks (research oracle; `tools/eng02/od4_benchmark.py`, SHA-256 9fc504f143c7ce4a…)

**Common data (C04 F01):**
- pad 3 × 3 m, column 0.6 × 0.6 m, d = 0.52 m;
- C30/37, ρ = 0.004028, γc = 1.5;
- k(Table 6.1) = 0.60;
- NEd = 2700 kN;
- rigid net structural pressure p0 = 300 kPa;
- search 0 < a ≤ 2d on 2000 steps.

| ID | Case | Result |
| --- | --- | --- |
| ENG02-B1 | Closed-form A, I vs independent grid quadrature (n = 1200) | Relative difference ≤ 3.5 × 10⁻⁵ at all four tested offsets. Agreement to the 10⁻⁵ level only; a TOL-T01 oracle needs an analytic or adaptive independent implementation |
| ENG02-B2 | Concentric (M = 0) | max U = 0.746652 at a = 0.5075 m, vs C04 0.746626 (Δ = 2.6 × 10⁻⁵ ≤ TOL-T09) |
| ENG02-B3 | M = 150 kNm (6e/L = 0.11) | U(A) = 0.807069; U(B) = 0.803111; B/A = 0.9951 |
| ENG02-B3 | M = 300 kNm (6e/L = 0.22) | U(A) = 0.867586; U(B) = 0.859934; B/A = 0.9912 |
| ENG02-B3 | M = 600 kNm (6e/L = 0.44) | U(A) = 0.988890; U(B) = 0.974497; B/A = 0.9854 |
| ENG02-B4 | Biaxial Mx = My = 212.132 kNm (resultant 300) | Additive A 0.917790; additive B 0.907250; SRSS A 0.867585 (= the uniaxial resultant, a symmetry check) |

**Observations.**
- The relief moment at the governing perimeter (a ≈ d) is small: about 7 % of M. It grows with a, reaching 46 % of M at a = 2d, where utilisation is low.
- The governing perimeter shifts slightly inward under B (0.497 → 0.487 m at M = 300).
- The difference may become larger under partial contact, steep gradients or clipped perimeters. These remain outside ALG-C22 scope.

**Proposed further independent benchmarks** (not executed; for the FD-04 corrective suite, mapped to P2-03, C23 and EC-1):

| ID | Proposal |
| --- | --- |
| ENG02-B5 | Partial-contact case (6e/L ≈ 1.2): numerical integration over the clipped rounded region vs a separately authored oracle |
| ENG02-B6 | FEM cross-check from the EC-1A pilot model: spring-reaction sum and moment inside the perimeter vs §3 closed form |
| ENG02-B7 | Edge-clipped perimeter (C23) |
| ENG02-B8 | Independent re-implementation of B1–B4 by another author, required before any result is used as a TOL-T01/T09 oracle |

## 5. CES 160-5:2023 availability (no cost)

| Finding | Evidence | Level |
| --- | --- | --- |
| CES 160-5:2023 exists in the catalogue | "CES 160-5 : 2023, "DESIGN OF STRUCTURES FOR EARTHQUAKE RESISTANCE PART 5: FOUNDATIONS, RETAINING STRUCTURES AND GEOTECHNICAL ASPECTS." No amendment listed." ([source](https://w.ethiostandards.org/sites/default/files/2026-06/2026%20Compulsory%20Ethiopian%20standards%20Catalogue.pdf)) | PUBLIC OBSERVED (identification) |
| Its title matches the first-generation EN 1998-5:2004 title | "Eurocode 8: Design of structures for earthquake resistance – Part 5: Foundations, retaining structures and geotechnical aspects" ([source](https://gso.org.sa/store/standards/GSO:547197/GSO%20EN%201998-5:2011?lang=en)) (GSO adoption of the 2004 text) | INFERENCE: CES 160-5:2023 likely adopts the 2004 text |
| The second generation has a different title and supersedes 2004 | "Part 5: Geotechnical aspects, foundations, retaining and underground structures … Supersedes EN 1998-5:2004" ([source](https://webstore.ansi.org/preview-pages/BSI/preview_30439960.pdf)) | PUBLIC OBSERVED |
| CES 160-4:2026 carries the second-generation title under "Part 5" | "CES 160-4 : 2026, "DESIGN OF STRUCTURES FOR EARTHQUAKE RESISTANCE - PART 5: GEOTECHNICAL ASPECTS, FOUNDATIONS" followed by "RETAINING AND UNDERGROUND STRUCTURES."" ([source](https://w.ethiostandards.org/sites/default/files/2026-06/2026%20Compulsory%20Ethiopian%20standards%20Catalogue.pdf)) | INFERENCE: possible 2nd-gen adoption, mislabelled; must not be mixed with the first-generation ETH-EC-2015 profile (FD-05 §1) |
| Free copy | None found in public search; commercial EN 1998-5 copies are priced | **BLOCKED** (no paid services authorised) |

**Next no-cost steps (for the PM):**
- Ask the Product Owner whether a CES 160-5:2023 copy is held, or can be obtained from IES or a client or university library.
- If obtained: file the edition, SHA-256 and clause list in a provenance note. Never commit the text.

C38 and PD-4 remain unchanged (BLOCKED).

## 6. Effect on ADV-01 (proposals; no controlled change)

| ALG | Proposal | Status |
| --- | --- | --- |
| C22 | Keep unreduced MEd (A) as governing. Add trace fields ΔMEd(a) and MEd,red (diagnostic only). Use §3 closed forms for full-contact untruncated regions | Readiness unchanged (IR-P) |
| C23 | Biaxial: additive two-axis β as screening; partial contact and clipped regions by numerical integration | Unchanged (VR) |
| OD-4 | Recommendation: close as "A governs"; revisit only on EC-1 or C23 evidence of > 5 % difference or a verdict change | Open until PM/QA accepts; no owner decision needed |
| C38 / PD-4 | No change; availability BLOCKED | Unchanged |

## Appendix A — CES provenance note: request and template (for Claude Code)

The file is to be created by the lead developer, who handled the PO-supplied copies, at `evidence/CES/CES-provenance-note.md`. It contains clause references and short quotations only; **no copyrighted text and no standard files** in the public repository (PM instruction on #2).

| Field | Content |
| --- | --- |
| Standard | e.g. CES 149:2015 (ES EN 1992-1-1:2015) |
| Edition / endorsement date | as printed |
| Source of copy | PO-supplied; how received |
| File name and SHA-256 | — |
| Controlled? | No (until the PO confirms provenance) |
| Clauses observed | §6.4.4(2) Eq. 6.51; Table 6.1; §6.4.5(3) note (recommended vRd,max); §6.4.3(3) definition of MEd |
| Short quotation (≤ 15 words) | only where wording is decisive |
| National Annex status | as stated in the foreword |
| Recorded by / date | — |

Standards to cover: CES 141, 142, 149, 158, 159 and 160:2015. CES 160-5:2023 is to be added if a copy is obtained.
