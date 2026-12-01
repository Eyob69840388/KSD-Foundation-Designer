# ADV-01 — Governing Engineering Algorithm Register

**KSD Foundation Designer · ENG-01 / audit finding A01 closure · Revision 0.3 · 1 December 2026**
Prepared for: Project Manager · Status: submitted for technical review (not an approved implementation baseline) · Supersedes: ADV-01 Rev 0.2 · Change log: `outputs/ADV-01-Rev03-Change-Log.md`

---

## 0. Source manifest

All inputs were read from `Eyob69840388/ksd-foundation-docs.` (commit `d798d4d`). The Rev 0.4 SHA-256 prefixes match the manifest in the Master Development Plan §12.

| Document | SHA-256 (first 16) | Role in this register |
| --- | --- | --- |
| KSD-FD-01 Rev 0.4 | d05c74bdd3c125d5 | Requirements (SRS-01–27) |
| KSD-FD-02 Rev 0.4 | 474e2131d8d32814 | Architecture (ARC-01–18) |
| KSD-FD-03 Rev 0.4 | 28a6b5c4ac033a06 | Algorithms; §1 is the governing override table |
| KSD-FD-04 Rev 0.4 | 68ac864153cf73d9 | Tests T01–T46, V01–V06, corrective suites, tolerance register VVS-02 |
| KSD-FD-05 Rev 0.4 | bc4a2e79918bbdc3 | Code parameters P01–P11, clause register RC/AC/GT/EQ |
| C01–C06 Rev 0.1 | see §15 | Corrective research |
| E01–E11 | — | Historical technical basis |
| Master Development Plan Rev 0.1 | — | Phases P0–P7, audit findings A01–A09 |
| Public CES evidence (1 Dec 2026) | — | Catalogue and uncontrolled ES EN 1992-1-1:2015 copy; see §13 |

**No controlled CES text** was available to this register. Clause numbers are first-generation EN numbering, as in FD-05. **No code-profile verification status is changed in Rev 0.3** (§13).

---

## 1. Summary for the Project Manager

1. **Scope.** The register fixes one governing calculation method for each of **45 algorithms**: 38 common, 6 foundation systems (F01–F06) and the single-step option. Rev 0.2 had 44; seismic ALG-C06 is now split into EN 1998-1 capacity design (C06) and EN 1998-5 geotechnical verification (new C38). Each entry carries two separate fields, **implementation readiness** and **engineering verification status**, plus a dependency map (§3, §14).
2. **Readiness.**

   | Status | Count | Meaning |
   | --- | --- | --- |
   | IR | 10 | Can be implemented now |
   | IR-P | 17 | Can be implemented now; parameters provisional, results labelled PROVISIONAL |
   | VR | 13 | Need validation before a result may PASS |
   | PD | 5 | Wait for a decision or a validated method |

   All six foundation systems remain VR. Their analytical domains are not yet validated.
3. **Phase 0 is untouched.** No Rev 0.3 change affects P0-01. The early calibration track proposed in §12 starts only after P0-03 and P0-04 pass, and uses the Phase 0 adapter without changing it.
4. **PM corrections applied.**

   | Item | Change | Where |
   | --- | --- | --- |
   | 1 | EN 1998-1 capacity design (C06) is no longer blocked by PD-4. PD-4 now covers only EN 1998-5 / CES 160-5 geotechnical checks (C38) and supplementary seismic references. The catalogue lists CES 160-5:2023, but controlled text is still required. | C06, C38, §10 |
   | 2 | The documents available to me show **catalogue identification** of CES 141/142/149/158/159/160:2015 plus **one uncontrolled public copy** of ES EN 1992-1-1:2015. They do not show controlled access to all six texts. I could not locate the "initial engineering report" in either repository. Statuses are unchanged pending controlled evidence. | §13 |
   | 3 | Static ULS partial contact is **conditionally permitted** per SRS-06, subject to verified bearing, equilibrium, stability and geotechnical requirements. There is no universal minimum contact percentage. OD-1 is closed; an optional project limit is allowed. | C10, §10 |
   | 4–5 | A practical **F01/F02 validation strategy**, with an **early 2-D calibration track (EC-1)** after P0-03/P0-04: about 250 cases, roughly 750 runs, and acceptance criteria and dependencies stated. | §12 |
   | 6 | Mandatory FEM applies **only until** a domain is validated; it is not a permanent requirement. | C08, F01–F06 |
   | 7 | The nine documentation defects are now a proposed correction register, CR-01 to CR-09. The Rev 0.4 documents are not modified. | §11 |
   | 8 | PD-1 to PD-4 are preserved. Every recommendation is labelled as a recommendation. | §10 |
   | 9 | All entries were re-reviewed. Six readiness and dependency inconsistencies were corrected. | §14 |

5. **New open item.** **OD-9 Bearing-check basis.** C01 shows flexible peak contact pressure up to 1.16 × the rigid average. Whether the allowable pressure from the geotechnical report applies to average (rigid) pressure or to local peak pressure decides how much of F01/F02 can be cleared analytically. This needs a Product Owner and geotechnical decision.

---

## 2. Register conventions

### 2.1 Authority and precedence

These follow Master Plan §1 and FD-03 §1.

1. Product Owner decisions and approved requirements (FD-01 Rev 0.4).
2. FD-05 Rev 0.4 for every code parameter. No coefficient may be hard-coded outside the profile.
3. FD-03 Rev 0.4 §1, then this register to choose the governing block where FD-03 §2–§9 still carries conflicting historical text.
4. FD-04 Rev 0.4 VVS-02 as the sole numerical tolerance authority.
5. E01–E11 and C01–C06 as evidence only.

If a contradiction remains, record it and BLOCK the affected verdict. Never pick the favourable value.

### 2.2 Implementation readiness, verification status and dependencies

Each algorithm has two independent fields.

**Implementation readiness** answers whether the logic can be coded and unit-tested now:

| Code | Meaning | Developer action |
| --- | --- | --- |
| IR | Implementation-ready | Implement and test |
| IR-P | Ready, provisional parameters | Implement; read the flagged FD-05/project parameters; label results PROVISIONAL |
| VR | Validation required | Implement behind a capability flag; results NOT VERIFIED until validation passes |
| PD | Pending decision or method | Data contracts only; the check returns BLOCKED with the decision ID |

**Engineering verification status** records the evidence that exists today. All plugin tests are NOT RUN, so this field reports research evidence only, using these labels:

- *Arithmetic checked* — a research fixture was recomputed.
- *Executed (research)* — a research script ran.
- *Live pending (P0-xx)*
- *No benchmark*
- *Controlled BLOCKED (C02-01)*

**Dependency rule.** A check's final verdict can be no stronger than the weakest dependency it needs. Readiness to *code* is assessed separately. Section 14 tabulates the dependencies.

### 2.3 Tolerance identifiers

FD-04 VVS-02 tolerances are written **TOL-T01 … TOL-T11**, to avoid colliding with the test IDs T01–T46. Values are quoted for convenience only; FD-04 governs.

| ID | Class | Target |
| --- | --- | --- |
| TOL-T01 | Exact arithmetic | rel 10⁻⁶, dimensional floor 10⁻⁶ |
| TOL-T02 | Code oracle | 0.1 %, same verdict |
| TOL-T03 | Live load extraction | 0.1 % |
| TOL-T04 | Rigid contact | scaled residual ≤ 10⁻⁶ |
| TOL-T05 | Linear FEM | scaled residual ≤ 10⁻⁴ |
| TOL-T06 | Nonlinear FEM | scaled residual ≤ 10⁻³ |
| TOL-T07 | Mesh refinement | ≤ 2 % change |
| TOL-T08 | Analytical vs FEM | 5 % investigation trigger |
| TOL-T09 | Punching search | absolute ΔU ≤ 0.001 |
| TOL-T10 | Geometry / export | ≤ 1 mm |
| TOL-T11 | Modal reconstruction | 0.5 % provisional |

### 2.4 Universal rules

- Compare unrounded utilisation with 1.0; never round before the verdict (C02-03).
- Engineering verdicts are PASS, FAIL, NOT VERIFIED, BLOCKED and NOT APPLICABLE (FD-05 §9).
- Test statuses are PASS, FAIL, BLOCKED, NOT RUN and N/A (FD-04 VVS-01).
- Screening PASS ≠ final PASS. A tolerance never converts a code FAIL into PASS.
- Units: kN, m, kPa, kN/m³ globally; N, mm, MPa for section resistance. One conversion layer.
- Notation: L along x, B along y. Qx and Qy are first moments about the plan centroid. Iy = BL³/12, Ix = LB³/12. Use h or D for total thickness, Df for embedment and d for effective depth.

### 2.5 Entry format

Each entry gives:

- **Sys.**: applicable systems
- **Spec**: FD-03 Rev 0.4 section
- **Code**: FD-05 IDs and EN clause
- **Method**: governing method and alternatives
- **Inputs**
- **Applies**: applicability conditions
- **Seq**: calculation sequence
- **Accept**: acceptance criteria
- **Tests**: FD-04 test IDs
- **Supersedes**
- **Open**: outstanding uncertainties
- **Readiness**
- **MDP**: Master Plan session

To avoid duplicated values drifting apart, each entry's **engineering verification status** is held only in §3 and its **dependencies** only in §14.

---

## 3. Register index

| ID | Algorithm | Sys. | Readiness | Verification status | MDP |
| --- | --- | --- | --- | --- | --- |
| ALG-C01 | Units, axes, sign conventions | All | IR | Not run | P0-02, P1-02 |
| ALG-C02 | Code profile and material properties † | All | IR-P | Arithmetic checked (C02-02); controlled BLOCKED (C02-01) | P1-02 |
| ALG-C03 | Action import and transfer to base | All | IR | Arithmetic checked (E02-T01); live pending P0-02 | P0-01/02, P2-01 |
| ALG-C04 | Combination classification and concurrency | All | IR | Not run | P0-02, P2-01 |
| ALG-C05 | RSA concurrent scenarios | All | VR | Executed research (C05-11); live pending P0-06 | P0-06, P4-03 |
| ALG-C06 | EN 1998-1 foundation capacity design actions | All | IR-P (import) / VR (generation) | Arithmetic illustration only; benchmarks pending (E02-T07) | P2-01, P4-03 |
| ALG-C07 | Permanent actions, fill, groundwater | All | IR | Arithmetic checked (E04-04) | P2-01 |
| ALG-C08 | Analysis routing / applicability gate | All | VR | Executed research (C01-01, beam only); 2-D pending | EC-1 (§12), P4-02 |
| ALG-C09 | Rigid full-contact pressure | All | IR | Arithmetic checked (T01, T02, T05) | P2-02 |
| ALG-C10 | Rigid compression-only contact | F01, F02, F04 | IR | Arithmetic checked (T03, E04-03) | P2-02 |
| ALG-C11 | Net/gross pressure and allowable bearing screen | All | IR-P | Arithmetic checked (E04-04) | P2-02 |
| ALG-C12 | EC7 ULS bearing resistance | All | PD (PD-2) | No tests | P2-02 |
| ALG-C13 | Sliding | All | IR-P | Arithmetic example (C06 §4) | P2-02 |
| ALG-C14 | EQU overturning and uplift | All | IR-P | Not run | P2-02 |
| ALG-C15 | Soil spring stiffness and settlement | All | IR-P (Recommended mode VR) | Arithmetic checked (E04-05, C06 §3) | P0-04, P2-02 |
| ALG-C16 | ETABS sandbox FEM (build, analyse, batch) | All | VR | Live pending P0-03/04/07 | P0-03/04/07, P4-01 |
| ALG-C17 | FEM result integration and slab-design extraction | All with FEM | VR | Live pending P0-05 | P0-05, P4-04 |
| ALG-C18 | Analytical section demand by free body | All | IR | Arithmetic checked (V02–V06, E08, C04) | P2-03 |
| ALG-C19 | Effective depth and provided steel | All | IR | Arithmetic checked (E06, C04) | P2-03 |
| ALG-C20 | Flexure, minimum/maximum steel | All | IR-P | Arithmetic checked (E06, C04) | P2-03 |
| ALG-C21 | One-way shear without links | Slabs/pads | IR-P | Arithmetic checked (E06, C04) | P2-03 |
| ALG-C22 | Punching — full interior perimeters † | F01, F04–F06 | IR-P | Arithmetic checked (E05, C04); oracle uses the same formula | P2-03 |
| ALG-C23 | Punching — clipped, edge, corner, biaxial, wall end, overlapping, step | F01–F06 | VR | No benchmark | P3-xx |
| ALG-C24 | Punching — loaded face | F01–F06 | PD (PD-1) | Arithmetic checked (C02-02); controlled BLOCKED | P2-03 |
| ALG-C25 | Punching reinforcement (links) | F01, F04–F06 | PD (PD-1) | No benchmark | P2-03 |
| ALG-C26 | Anchorage, laps, starters (incl. EN 1998-1 §5.6) | All | IR-P | Arithmetic checked (E06, C04) | P2-04 |
| ALG-C27 | Local bearing | All | IR-P | Arithmetic checked (C04) | P2-03 |
| ALG-C28 | Interface shear | All | IR-P | Not run | P2-04 |
| ALG-C29 | Crack control | All | IR-P | Steel stress checked (C04); wk not run | P2-04 |
| ALG-C30 | Cover, spacing, bar detailing † | All | IR-P (PD-3 advisory) | Not run | P2-04 |
| ALG-C31 | Beam shear with links and torsion | F05, F06, F03 | VR | No benchmark | P3-05/06 |
| ALG-C32 | N–M strain compatibility | F04–F06 | IR-P | Not run | P2-03 |
| ALG-C33 | Strut-and-tie D-regions | F05, F04, X01 | VR | No benchmark | P3-05 |
| ALG-C34 | Candidate search, pruning and objective | All | IR-P (FEM-finalist stage VR) | Executed research (C03-01, synthetic) | P5-01 |
| ALG-C35 | Grouping and layout overlap | All | IR-P | Arithmetic checked (E10, C03) | P5-02 |
| ALG-C36 | Quantities and bar bending schedule | All | IR | Not run | P2-04, P6-02 |
| ALG-C37 | Verdict, status and invalidation logic | All | IR | Not run | P1-02/03 |
| ALG-C38 | EN 1998-5 seismic geotechnical verification | All | PD (PD-4) | No tests | P4-03 |
| ALG-F01 | Isolated column footing | F01 | VR | C04 trial arithmetic checked; final NOT VERIFIED | P3-01 |
| ALG-F02 | Isolated rectangular wall footing | F02 | VR | V02 statics only | P3-02 |
| ALG-F03 | Continuous wall strip | F03 | VR | V03 / E08 statics only | P3-03 |
| ALG-F04 | Rectangular combined footing | F04 | VR | C04 trial arithmetic checked; final NOT VERIFIED | P3-04 |
| ALG-F05 | Strap footing | F05 | VR | V05 / C04 §6 statics only | P3-05 |
| ALG-F06 | Continuous column strip | F06 | VR | E08 statics only | P3-06 |
| ALG-X01 | Single-step thickness option | F01, F02 | PD (method) | V10 volume only | P3-01/02 |

† Profile values are pending controlled verification (FD-04 C02-01 BLOCKED).

Totals by primary readiness: **10 IR · 17 IR-P · 13 VR · 5 PD = 45.** C06 counts as IR-P (its import path) and C15 as IR-P (Simple and Manual modes); their secondary sub-features are VR. FD-03 section references for each entry are given in the entry itself.

---

## 4. Common algorithms A — conventions, profile, actions

### ALG-C01 Units, axes and sign conventions — IR

- **Sys.** All. **Spec** FD-03 §1 (notation), §2 ETD-02. **Code** none (project convention).
- **Method.**
  - Global axes are right-handed with +Z up. Local axes have their origin at the base plan centroid, with x along L.
  - The action on the foundation is the negative of the support reaction. N = −Fz > 0 in compression.
  - Use the first moments Qx and Qy in all contact work. Convert the ETABS moments M2/M3 through the verified rotation matrix: Rg = T·Rl, Mg = T·Ml.
- **Inputs.** ETABS present units, joint local axes.
- **Seq.** Read the units → convert → rotate → store canonical values with their source unit.
- **Accept.** Round-trip within TOL-T01.
- **Tests.** T06, T17, E02-T01, I03.
- **Supersedes.** FD-02 Rev 0.2 "kN/m for global" wording.
- **Open.** None.
- **Readiness.** IR.
- **MDP.** P0-02, P1-02.

### ALG-C02 Code profile and material properties — IR-P

- **Sys.** All. **Spec** FD-03 §3 (E01 §3–4).
- **Code.** FD-05 P01–P11, RC01. EN 1992-1-1 §3.1, §2.4.2.4.
- **Method.**
  - fcd = αcc·fck/γc and fyd = fyk/γs. S500 gives fyd = 434.7826 MPa.
  - fctm = 0.30·fck^(2/3) for fck ≤ 50 MPa, and fctk,0.05 = 0.7·fctm.
  - fctd = αct·fctk,0.05/γc; ν = 0.6(1 − fck/250).
  - Every value comes from the frozen profile record: ID, value, units, source type, verification state, SHA-256 and applicability predicate (FD-05 §9).
- **Applies.** fck ≤ 50 MPa. Other grades return BLOCKED until the profile is extended.
- **Seq.** Load ETH-EC-2015 → freeze → hash the profile into every result → invalidate dependants on change.
- **Accept.** FD-05 §3 fcd table within TOL-T01; unknown values stay null (never zero).
- **Tests.** C02-02, C02-07, T12.
- **Supersedes.** Constants scattered through ETD-06/07/10 and E01 §3.
- **Open.** Ethiopian edition, NA, AC:2010 and A1:2014 status (C02-01).
- **Readiness.** IR-P.
- **MDP.** P1-02.

### ALG-C03 Action import and transfer to base — IR

- **Sys.** All. **Spec** FD-03 §3 (E02 §2–4; C05 §1–2), SRS-03/18, ARC-13.
- **Code.** FD-05 AC01.
- **Method.**
  - F = ΣFi and M_O = Σ[Mi + (ri − O) × Fi], with O on the footing reference plane.
  - Keep the individual application points for walls and FEM.
  - Read in bulk with `DatabaseTables.GetTableForDisplayArray`; `Results.JointReact` is the documented fallback.
  - The source model is read-only: never initialise, unlock, analyse, save or close it. Restore the output selections in a `finally` block.
- **Inputs.** Joint/element IDs, coordinates, local axes, case, step type/number, six signed components, model identity/hash, analysis state.
- **Applies.** Analysed and locked source model; complete support selection.
- **Seq.** Snapshot settings → bulk read → restore settings → normalise (C01) → map supports to systems → transfer to O → completeness and equilibrium gate.
- **Accept.**
  - Extraction within TOL-T03 and transformation within TOL-T01.
  - Source hash unchanged.
  - Missing, duplicate or non-finite rows give BLOCKED.
- **Tests.** T17, T19, P0-02, C05-01, E02-T01/T05/T08, I01–I03.
- **Supersedes.** None.
- **Open.** ETABS 22.5/22.7 table keys and fields (P0-02).
- **Readiness.** IR.
- **MDP.** P0-01, P0-02, P2-01.

### ALG-C04 Combination classification and concurrency — IR

- **Sys.** All. **Spec** FD-03 §2 ETD-02, §3 (E02 §1); SRS-04.
- **Method.** Classify each selected combination and treat it as follows:

  | Combination type | Treatment |
  | --- | --- |
  | Linear static / linear add | One signed concurrent vector |
  | Nonlinear or time history | Same case and step at every support; no superposition |
  | RSA | ALG-C05 |
  | Envelope / ABS / range | Expand into admissible constituents, or BLOCKED |

  Independent maxima are never assembled into one vector. The plugin creates no ordinary combinations (SRS-04).
- **Accept.** Nested and negative factors are preserved; no duplicate category.
- **Tests.** T18, T23, E02-T04.
- **Readiness.** IR.
- **MDP.** P0-02, P2-01.

### ALG-C05 RSA concurrent scenarios — VR

- **Sys.** All. **Spec** FD-03 §3 (E02 §5–7; C05 §5); SRS-19; ARC-16.
- **Code.** EN 1998-1 §4.3.3.3.2, §4.3.3.5 (FD-05 EQ01, pending).
- **Governing method.**
  - Build the signed modal action matrix A, with supports in identical order.
  - Scale by Γn·Sa(Tn)/ωn² **only if** the extracted quantity is a reaction per unit generalised displacement. Never scale an already-scaled contribution (C05 §5).
  - C = A·ρ·Aᵀ; ρ = I for SRSS, or the ETABS-consistent CQC matrix.
  - For each linear functional c: σ = √(cᵀCc) and f* = ±Cc/σ when σ > 0. Add the signed gravity vector separately.
  - Generate the functionals from the actual geometry and mesh (C05 §5 table). **There is no fixed scenario count.**
  - Combine directions with the approved EC8 rule, keeping the eccentricity alternatives. Never combine directions twice.
- **Nonlinear checks** (contact, eccentric punching, sliding): gravity plus signed equivalent scenarios. Multistart is a search, not a bound. Without a proven bound or an engineer-approved concurrent basis, the result is NOT VERIFIED.
- **Alternative.** Sign permutation of independent component bounds is **screening only**, unless a check-specific bound is proven.
- **Accept.** Reconstruction within TOL-T11 of ETABS scalar RSA results; positive-semidefinite and rank checks.
- **Tests.** P0-06, C05-07, C05-08, C05-11 (executed, synthetic), E02-T02/T03/T06, I03, I04.
- **Supersedes.**
  - ETD-02 "reject unsigned RSA".
  - E02 §9 local tolerance.
  - ADV-01 Rev 0.1 "8 scenarios per direction" for rigid pads.
  - My earlier review's sign-permutation proposal.
- **Open.** Per-mode reaction availability in ETABS 22; missing-mass and rigid terms; nonlinear coverage (A06).
- **Readiness.** VR (extraction in P0-06; method in P4-03).

### ALG-C06 EN 1998-1 foundation capacity design actions — IR-P (import) / VR (internal generation)

- **Sys.** All. **Spec** FD-03 §2 ETD-12, §3 (E02 §8).
- **Code.** FD-05 EQ01, EQ02. EN 1998-1 §4.4.2.6 and §5.8, candidate CES 160:2015 (controlled verification pending, as for every profile item). **Not dependent on EN 1998-5.**
- **Method.**
  - EFd = EF,G + γRd·Ω·EF,E, applied to the seismic part only, subject to the EN 1998-1 caps, the elastic-response limit and exceptions.
  - For applicable isolated vertical elements, Ω is the design resistance over the seismic design demand at the base section, with concurrent axial force and actual reinforcement (E02 §8).
  - The common-foundation simplification Ω = 1, γRd = 1.4 (§4.4.2.6(8)) applies only where its conditions are verified. It is not a universal default.
- **V1 paths.**
  - **Imported** capacity combinations, with the engineer confirming provenance, combinations, reinforcement and profile. This path is IR-P.
  - **Internal generation** needs verified section capacities, system classification, ductility, direction and caps. It stays VR until the E02-T07 benchmarks pass.
- **Scope note.** Foundation structural detailing to EN 1998-1 §5.8 (anchorage, tie beams where applicable) is handled in ALG-C26 and C33. Geotechnical seismic verification is ALG-C38 (PD-4).
- **Tests.** T16, C05-08, E02-T07.
- **Supersedes.** ADV-01 Rev 0.2 C06 status "PD (PD-4)" — corrected per PM item 1.
- **Open.** Controlled CES 160 clauses (C02-01); element-type Ω derivations.
- **Readiness.** IR-P (import) / VR (generation). **MDP.** P2-01, P4-03.

### ALG-C07 Permanent actions, fill and groundwater — IR

- **Sys.** All. **Spec** FD-03 §2 ETD-02, §4 (E04 §3). **Code** FD-05 P06.
- **Method.**
  - Wc = γc·Vc, using the actual volume including any step.
  - Wb = Σγsoil·Vi, excluding the stem and the concrete; add surcharge on plan.
  - Water: **either** total weights plus explicit hydrostatic forces, **or** buoyant weights, never both.
  - Apply favourable/unfavourable factors per imported combination.
  - Do not add weights already present in the ETABS reactions.
- **Inputs.** Df, ground level, groundwater range, γsoil, γc, surcharge, per-combination factors.
- **Accept.** E04 fixture weights 112.5 kN and 162 kN; gross 230.5 kPa; within TOL-T01.
- **Tests.** T07, E04-04, I06.
- **Supersedes.** ETD-19 "include self-weight iteratively". Exact weight per candidate replaces it.
- **Readiness.** IR.

---

## 5. Common algorithms B — routing, contact, geotechnical, FEM

### ALG-C08 Analysis routing / applicability gate — VR

- **Sys.** All. **Spec** FD-03 §1 Rigidity, §4 (E03 §1–4; C01 §1, §6); SRS-07 Rev 0.4.
- **Code.** None in the Eurocodes. Hetényi and ACI 336.2R are supplementary.
- **Governing method.**
  1. **Analytical first for every system**, to size and rank.
  2. Analytical **final** eligibility only inside a **validated, system-specific** domain of geometry, stiffness, load and contact. Outside it, analytical preliminary sizing is followed by **mandatory ETABS FEM**.
  3. **F06 defaults to FEM** until validated.
  4. Partial contact needs a separately validated domain, or nonlinear FEM.
  5. Re-route after any change. The user may force FEM but may never override a failed gate.
- **Mandatory FEM is transitional, not permanent.** It applies wherever a domain has not been validated. As each EC-1/P4-02 domain is approved and signed (§12), cases inside it become analytical-final eligible, with FEM optional. Domains are versioned profile data: a new domain version re-routes only the affected cases.
- **Screening variables (recorded; acceptance only after calibration).**
  - Beam: λ = (ks·B/(4·η·Ec·I))^¼.
  - Plate: Dp = η·Ec·h³/[12(1 − νc²)], χx = L(ks/Dp)^¼, χy = B(ks/Dp)^¼.
  - Also footprint ratio c/L, aspect L/B, eccentricity 6e/L, contact state.
  - χ ≠ λL.
- **Accept.** Domain boundaries from the §12 calibration with holdouts, within TOL-T08 and with zero verdict changes. Pressure, moment, shear, punching and settlement are evaluated separately.
- **Tests.** C01-01 (executed, beam), C01-02 to C01-06, E03-T01 to T08, T20.
- **Supersedes.** SRS-07 Rev 0.2 "F03–F06 require FEM"; ADV-01 Rev 0.1 "λL ≤ 2 ⇒ rigid"; ADV-01 Rev 0.2 wording that implied FEM for every final result without an exit route.
- **Open.** OD-3 domains; OD-9 bearing basis.
- **Readiness.** VR. **MDP.** EC-1 (proposed, §12), P4-02.

### ALG-C09 Rigid full-contact pressure — IR

- **Sys.** All (contact screen, preliminary sizing, validated analytical route). **Spec** FD-03 §2 ETD-03, §4 (E04 §4).
- **Method.** A = L·B, Iy = B·L³/12, Ix = L·B³/12, with centroidal coordinates.

  ```
  q(x,y) = N/A + Qx·x/Iy + Qy·y/Ix
  ```

  Full contact requires N > 0 and 6|ex|/L + 6|ey|/B ≤ 1, with ex = Qx/N and ey = Qy/N.
- **Accept.**
  - Static SLS: all corners q ≥ 0 (SRS-06).
  - Residual within TOL-T04.
- **Tests.** T01, T02, T05, T06, E04-01, V07.
- **Supersedes.** E08 §3 form p = N/(LB) + Qx(x − L/2)/Iy, which has corner-based coordinates and undefined Qx.
- **Readiness.** IR.

### ALG-C10 Rigid compression-only contact — IR

- **Sys.** F01, F02, F04 (analytical); seismic and ULS categories. **Spec** FD-03 §2 ETD-03, §4 (E04 §5); SRS-06, SRS-21.
- **Uniaxial closed form.** For L/6 < |e| < L/2: t = 3(L/2 − |e|), qmax = 2N/(B·t), contact fraction = t/L. If |e| ≥ L/2 there is no solution; reject.
- **Biaxial (governing).**
  - q = max(0, a + b·x + c·y).
  - Clip the plan polygon to the active half-plane.
  - Use exact polygon moments to solve the three equilibrium equations by damped Newton in scaled coordinates, with condition checks.
  - Never clip linear pressure without re-solving.
- **Contact acceptance by category** (SRS-06 Rev 0.4; PM confirmation 1 Dec 2026):

  | Category | Rule |
  | --- | --- |
  | Static SLS | Full contact required; partial contact = FAIL |
  | Static ULS | **Conditionally permitted.** PASS for contact only when all conditions below are met |
  | Seismic | Partial contact only within engineer-confirmed limits (OD-2); EN 1998-5 aspects per C38 |

  Static ULS conditions:
  - (a) compression-only equilibrium converged within TOL-T04;
  - (b) bearing verified on the actual partial-contact pressure field. While PD-2 is pending, this requires an engineer-entered ULS design bearing resistance with provenance from the geotechnical report; otherwise ULS bearing is NOT VERIFIED;
  - (c) EQU stability (C14) and sliding (C13) verified;
  - (d) applicable geotechnical requirements supplied;
  - (e) all structural checks use the partial-contact pressure field.

  Missing evidence gives NOT VERIFIED for the affected check, not a policy BLOCK. **No universal minimum contact percentage** applies. An optional project-specific limit may be entered by the engineer and is recorded as an override.
- **Tests.** T03, T04, E04-02, E04-03, V01, V07, C06-03.
- **Supersedes.** ADV-01 Rev 0.2 OD-1 "require full contact unless engineer approves"; E04 §11 "0.1 % residual".
- **Open.** OD-2 (seismic limits); PD-2 (ULS bearing factors).
- **Readiness.** IR. **MDP.** P2-02.

### ALG-C11 Net/gross pressure and allowable bearing screen — IR-P

- **Sys.** All. **Spec** FD-03 §4 (E04 §3); SRS-05. **Code** FD-05 GT01 (screen only).
- **Method.**
  - Gross base reaction = p + u.
  - Net effective increment = p − σ′v0 at the founding level.
  - Compare the maximum net value with the engineer's net allowable on the selected SLS combinations. The same limit applies static and seismic if the report permits; there is no automatic increase.
- **Applies.** Only if the geotechnical report uses the same convention. Otherwise BLOCKED until a conversion is approved. Allowable pressure ≠ ULS resistance.
- **Accept.** max q_net ≤ q_allow,net. Fixture: 203.5 kPa (E04-04).
- **Tests.** T07, T08, E04-04, I06.
- **Open.** OD-8 (report convention per project).
- **Readiness.** IR-P.

### ALG-C12 EC7 ULS bearing resistance — PD (PD-2)

- **Spec** FD-03 §4 (E04 §7). **Code** FD-05 GT01; EN 1997-1 §6.5.2, Annex D.
- **Method when enabled.** Effective area B′ = B − 2|eB|, L′ = L − 2|eL|, A′ = B′·L′; check Vd ≤ Rd with the PD-2 partial factors. The effective area is **never** used as the structural pressure distribution.
- **Interim.** BLOCKED. ALG-C11 governs bearing.
- **Tests.** None yet; FD-04 must add them after PD-2.
- **Readiness.** PD.

### ALG-C13 Sliding — IR-P

- **Spec** FD-03 §2 ETD-04, §4 (C06 §4); SRS-21. **Code** FD-05 GT02.
- **Method.**
  - Hd = √(Hx² + Hy²).
  - Drained screen without passive resistance: Hd ≤ V′d·tan δd, with factors from the profile.
  - The friction capacity is a vector cap limited by local normal force; uplift reduces it.
  - Passive resistance only if justified.
  - **If interface strength is unknown:** report μreq = Hd/V′d and mark sliding NOT VERIFIED (C06 example: μreq = 0.1458).
  - Never infer friction from allowable bearing pressure.
- **Tests.** T15, C06-04, C06-05, C06-09.
- **Open.** PD-2 factors.
- **Readiness.** IR-P.

### ALG-C14 EQU overturning and uplift — IR-P

- **Spec** FD-03 §2 ETD-04. **Code** FD-05 AC01; EN 1990 §6.4.2.
- **Method.** Ed,dst ≤ Ed,stb on the EQU combinations from ALG-C04; buoyancy Vdst ≤ Gstb + Rd. No arbitrary factor of safety.
- **Tests.** T15, I05.
- **Readiness.** IR-P.


### ALG-C38 EN 1998-5 seismic geotechnical verification — PD (PD-4)

- **Sys.** All. **Spec** FD-03 §3–§4 (E02 §8, E04 §7). **Code** FD-05 EQ03; EN 1998-5 (catalogue lists CES 160-5:2023 "Part 5: Foundations, retaining structures and geotechnical aspects"; controlled text and edition basis unverified).
- **Scope.** Seismic bearing capacity, seismic sliding, the seismic soil-property basis, and any EN 1998-5-specific foundation geotechnical rules. Supplementary references (FEMA/NIST/Gazetas spring methods) stay scientific references under ALG-C15, not code clauses.
- **Interim.**
  - BLOCKED with PD-4.
  - Seismic combinations still run through C09–C11, C13 and C14 under their own clauses, and are labelled "EN 1998-5 verification not performed".
  - Seismic partial-contact limits stay engineer-confirmed (SRS-06, OD-2).
- **Tests.** None yet; FD-04 to add them after PD-4.
- **Readiness.** PD. **MDP.** P4-03.

### ALG-C15 Soil spring stiffness and settlement — IR-P (Recommended mode VR)

- **Sys.** All. **Spec** FD-03 §4 (E04 §6; C06 §2–3); SRS-20/21; ARC-15. **Code** FD-05 GT03, §7.
- **Modes.** The recommendation is automatic, with engineer override (SRS-20).

  | Mode | Method | Status |
  | --- | --- | --- |
  | Simple | Direct ks, or a corresponding pressure–settlement pair kz = q/s; uniform compression-only springs; estimated horizontal stiffness or numerical stabilisation | IR-P |
  | Recommended | Geometry-dependent settlement/elastic stiffness and verified rectangular (Gazetas) impedance | **VR** (A05; equations not yet verified) |
  | Manual | Engineer inputs with units, provenance and applicability | IR-P |

- **Rules.**
  - Nodal Ki = kz·Ai using tributary area; ΣAi equals the plan area.
  - Never assign both area and nodal springs.
  - Recompute size-dependent values when geometry changes; freeze them within each run.
  - Run 0.5/1/2 × sensitivity for every FEM design. These are modelling factors, not code factors.
  - Elastic settlement s = q·B·(1 − ν²)·Is/Es only for homogeneous soil with a justified Is.
  - Winkler displacement is not a settlement prediction.
  - Missing settlement evidence means NOT VERIFIED.
- **Accept.** C06-01 (Σ tributary area and stiffness exact); C06-02.
- **Tests.** C06-01 to C06-10, P0-04, E04-05, E08-07.
- **Open.** Rectangular impedance validation (A05), coupled friction.
- **Readiness.** IR-P / VR.

### ALG-C16 ETABS sandbox FEM (build, analyse, batch) — VR

- **Sys.** All. **Spec** FD-03 §2 ETD-14, §3 (C05 §1–4), §4 (C06 §4); SRS-22/23; ARC-12/14.
- **Method.**
  - Disposable, owned sandbox model(s), guarded by sandbox path, ownership token and model identity. The source is never touched.
  - Thick-shell pads and slabs; frame or shell straps with true offsets. Actual footprints as tractions with resultants preserved, never a single wall point load.
  - Compression-only vertical springs (ALG-C15); minimal numerical stabilisation, reported separately.
  - One nonlinear static case per concurrent scenario; no superposition.
  - Initial mesh min(h/2, footprint width/4, short plan dimension/12), halved twice (C01 §5, proposed).
  - Modes: Intelligent (default), Full and Selected. Selected cannot waive mandatory FEM.
- **Batch.** Disconnected systems in one model **only after** separate-vs-batch equivalence and failure isolation are validated (C05-03/04). Otherwise use separate sandboxes. Preserve the internal connectivity of F04, F05 and F06.
- **Accept.**
  - Per-system, per-component equilibrium within TOL-T05 (linear) or TOL-T06 (nonlinear), with no cancellation across systems.
  - Mesh within TOL-T07.
  - No tensile springs.
  - Nonconvergence gives BLOCKED; there is no silent linear substitute.
- **Tests.** T19–T21, T44, P0-03/04/07, C05-01 to C05-04, C05-09/10, C06-06/08/10, I07.
- **Supersedes.** ARC-04 Rev 0.2 "one coupled system per model". This is conditional on C05 acceptance.
- **Open.** ETABS 22.5/22.7 API support for springs, nonlinear cases and read-back (A04).
- **Readiness.** VR (Phase 0 feasibility).

### ALG-C17 FEM result integration and slab-design extraction — VR

- **Spec** FD-03 §2 ETD-14, §5 (E06 §2), §3 (C05 §3–4); SRS-24.
- **Method.**
  - Integrate shell resultants over physical design cuts in local axes, with strip widths **identical** to the analytical route.
  - Use the Wood–Armer or an equilibrium transformation for twisting moments.
  - Punching relief comes from the spring reactions inside each perimeter.
  - Never design from singular nodal peaks.
  - Compare local pressure over a defined physical area and also as a converged peak; never hide peaks by averaging (C01 §5).
  - Store native ETABS slab design separately from KSD demand. KSD independently checks all foundation-specific resistances.
  - If slab design is unavailable, KSD computes the reinforcement and blocks the native-comparison gate.
- **Accept.**
  - Like-for-like comparison: differences > TOL-T08 trigger investigation, never automatic acceptance.
  - A lower FEM demand never by itself reduces reinforcement.
- **Tests.** T20, T33, P0-05, C04-04/05, C05-05/06, P08.
- **Readiness.** VR.

---

## 6. Common algorithms C — reinforced concrete resistance and detailing

### ALG-C18 Analytical section demand by free body — IR

- **Sys.** All. **Spec** FD-03 §2 ETD-05/18, §5 (E06 §2), §7 (E08 §3).
- **Method.**
  - Net upward load w = q_gross − actual distributed downward loads. Never use the geotechnical net reference here.
  - Cantilever: V(x) = ∫ₓᶜ w dt and M(x) = ∫ₓᶜ w·(t − x) dt.
  - Multi-support: V(x) = ∫₀ˣ w − Σ footprint loads and M(x) = ∫₀ˣ w·(x − t) dt − Σ footprint moments + ΣCi.
  - **Final checks use actual footprint tractions; point loads are allowed only in seeds** (C04 §4).
- **Cuts.** Support faces, d from the face, both sides of every load and footprint edge, V = 0 points, steps and ends. Check both signs; positive M means bottom tension.
- **Accept.** Free ends satisfy V = M = 0 within TOL-T01, with an absolute floor.
- **Tests.** T11, T32, T36, V02–V06, E08-01/02/03, C04-01.
- **Supersedes.** The equal-load strip seeds (ETD-23, annex G) as the only F06 tests; E08 unequal-load hogging fixtures are required.
- **Readiness.** IR.

### ALG-C19 Effective depth and provided steel — IR

- **Spec** FD-03 §2 ETD-06, §5 (E06 §3).
- **Method.**
  - d1 = h − c − φ1/2 and d2 = h − c − φ1 − φ2/2 (layer order editable; mirrored for top steel).
  - Provided As = (π·φ²/4)·(1000/s), then finite bar counts within the edge cover.
  - Punching uses d = (dx + dy)/2 from the actual bar centroids.
- **Accept.** E06 fixture d = 432/416 mm; C04 fixture d = 530/510 mm; within TOL-T10.
- **Tests.** T11, E06-01/02, C04-01.
- **Readiness.** IR.

### ALG-C20 Flexure, minimum/maximum steel — IR-P

- **Spec** FD-03 §2 ETD-06, §5 (E06 §3). **Code** FD-05 RC03, RC13; EN 1992-1-1 §6.1, §9.2.1.1, §9.3, §9.8.2.
- **Governing method** (fck ≤ 50 MPa, singly reinforced): λ = 0.8, η = 1.0.

  ```
  x = [d − √(d² − 2M/(η·fcd·b))] / λ
  z = d − λx/2
  As = M / (fyd·z)
  ```

  This is valid only if steel yields, the root is real, and x/d is within the ductility limit.
- **Alternative.** ALG-C32 strain compatibility when there is compression steel or axial force, or when stress-block validity fails.
- **Minimum steel.** As,min = max(0.26·fctm/fyk, 0.0013)·bt·d; maximum steel from the profile.
- **Accept.** As,prov ≥ max(As,req, As,min). Fixtures: E06 As = 1192.06 mm²/m; C04 X 959.6 / min 798.3 mm²/m.
- **Tests.** T11, V09, E06-03, C04-01.
- **Open.** Footing-specific minimum (FD-05 RC13).
- **Readiness.** IR-P.

### ALG-C21 One-way shear without links — IR-P

- **Spec** FD-03 §2 ETD-07, §5 (E06 §4). **Code** FD-05 P07, P08, RC04; EN 1992-1-1 §6.2.2.
- **Method.**

  ```
  VRd,c = max[ CRd,c·k·(100·ρl·fck)^(1/3) , vmin ]·bw·d + k1·σcp·bw·d
  ```

  - CRd,c = 0.18/γc (P07) and k1 = 0.15 (P08).
  - k = min(1 + √(200/d), 2) with d in mm.
  - ρl = Asl/(bw·d) ≤ 0.02, using anchored steel only.
  - vmin = 0.035·k^1.5·√fck.
  - σcp = 0 unless justified.
- **Sections.** d from the face, both directions, both sides of any step. No near-support reduction without proven eligibility.
- **Pad rule.** On failure, increase D. Pads have no one-way links.
- **Accept.** VEd ≤ VRd,c. Fixtures: E06 U = 1.257 (FAIL); C04 X 234.1 kN/m (PASS).
- **Tests.** T12, V09, E06-01/02, C04-01.
- **Readiness.** IR-P.

### ALG-C22 Punching — full interior perimeters, concentric or uniaxial eccentric — IR-P

- **Sys.** F01; F04–F06 supports whose full perimeter family fits without clipping or overlap.
- **Spec** FD-03 §5 (E05 §2–4, §7); SRS-25/26. **Code** FD-05 P09, RC06; EN 1992-1-1 §6.4.2, §6.4.4(2), Eq. 6.50/6.51, Table 6.1.
- **Geometry.** For a loaded area cx × cy at offset a:
  - u(a) = 2(cx + cy) + 2πa
  - A(a) = cx·cy + 2(cx + cy)·a + πa²
- **Demand.**
  - Vred = NEd − ∫A (q_gross − w_down) dA.
  - For full-contact linear pressure and an untruncated symmetric interior area: ∫ = p(centroid)·A(a), exactly.
  - Otherwise integrate the actual field: clipped polygon, or FEM spring reactions.
- **Stress (Eq. 6.51).**

  ```
  vEd = Vred/(u·d) + kβ·|MEd|/(W·d)
  ```

  kβ comes from Table 6.1 (0.60 for a square) and W = ∮|e| dl. Use the **unreduced** MEd (OD-4).
- **Resistance.** vRd,c(a) = max[CRd,c·k·(100ρfck)^(1/3), vmin]·2d/a, with ρ = min(√(ρx·ρy), 0.02). Use the **punching** CRd,c and vmin from P09, not the one-way values (FD-05 P09).
- **Search (governing).**
  - Search 0 < a ≤ 2d. Partition at geometry, contact and thickness events.
  - Evaluate endpoints and both sides of discontinuities. Bracket and refine **all** plausible maxima.
  - Use no assumed unimodality and **no fixed evaluation cap** (SRS-25, C03 §5).
  - If convergence or coverage cannot be shown, the check is BLOCKED.
  - The dense grid is the test oracle only.
- **Accept.** max U ≤ 1 with the search within TOL-T09. Fixtures:

  | Fixture | Result |
  | --- | --- |
  | E05 concentric | U = 0.803369 at a = 0.5077 m |
  | C04 F01 | U = 0.746626 at a = 0.507744 m |
  | C04 F04 | U = 0.350104 per column |
  | V08 | U = 1.0843 (FAIL) |

- **Tests.** T09, P01–P03, V08, C03-04, C04-01.
- **Supersedes.**
  - ETD-08 "no universal β … code-valid method" (Eq. 6.51 now governs).
  - T09 "single demand point" interpretation.
  - ADV-01 Rev 0.1 "cap ~30–40 evaluations".
- **Open.** Footing-specific P09 values; reduced-moment convention (OD-4). The system punching verdict also requires C24 (PD-1).
- **Readiness.** IR-P.

### ALG-C23 Punching — clipped, edge, corner, biaxial, wall end, overlapping, step — VR

- **Sys.** F01 (eccentric position), F02 wall ends, F04–F06 interacting supports, X01.
- **Spec** FD-03 §5 (E05 §4), §7 (E08 §8); SRS-26.
- **Method.**
  - Build perimeters from physical free edges; free-edge segments are not resisting length.
  - Use §6.4.3 procedures only after their footing applicability is confirmed. A sum of uniaxial increments is a screening bound only.
  - For adjacent supports, check separate and common load paths; a merged contour is not automatically valid.
- **Interim.** Unsupported topology is BLOCKED. Interacting punching blocks acceptance (SRS-26).
- **Tests.** T10, T33, P04, P05, C04-02, E08-08, I08.
- **Open.** Controlled clause plus independent benchmark (A01/A02); overlapping F04 perimeters (likely to govern often — schedule early in P3-04).
- **Readiness.** VR.

### ALG-C24 Punching — loaded face — PD (PD-1)

- **Spec** FD-03 §1 Code, §5 (E05 §5); C02 §1. **Code** FD-05 P10, RC07; EN 1992-1-1 §6.4.5(3).
- **Method.** vEd,face = β·VEd/(u0·d), with no relief and **no 2d/a enhancement**; vRd,max = cface·ν·fcd.
- **Interim.** cface = 0.4, screening only (P10, SRS-27). C30/37 gives 3.5904 MPa (0.4) vs 4.488 MPa (0.5). The final face verdict is BLOCKED until PD-1 and C02-01.
- **Accept.** Screening U ≤ 1. Fixtures: 4.0 MPa ⇒ U = 1.1141 (screening FAIL, C02-02); C04 F01 face U = 0.6026.
- **Tests.** C02-02, C02-03, P02, T09.
- **Supersedes.** E01 §4.3 "0.5νfcd text-confirmed"; E05's local use of 0.4 (now uniform).
- **Readiness.** PD (screening implementable).

### ALG-C25 Punching reinforcement — PD (PD-1)

- **Spec** FD-03 §2 ETD-09, §5 (E05 §5). **Code** FD-05 P11, RC07; EN 1992-1-1 Eq. 6.52, §9.4.3.
- **Method when enabled.** vRd,cs = 0.75·vRd,c + 1.5·(d/sr)·Asw·fywd,ef·sinα/(u·d), with fywd,ef = min(250 + 0.25d, fywd). Add the kmax limit (P11 candidate 1.5), outer perimeter, spacing and anchorage.
- **Interim.** The feature is kept (SRS-01) and links remain in the library, but **acceptance is BLOCKED**. A thicker uniform candidate is always generated first.
- **Tests.** T13, P07.
- **Readiness.** PD.

### ALG-C26 Anchorage, laps, starters — IR-P

- **Spec** FD-03 §2 ETD-10, §5 (E06 §5). **Code** FD-05 RC12, RC13; EN 1992-1-1 §8.4, §8.7, §9.8.2.2.
- **Method.**
  - fbd = 2.25·η1·η2·fctd and lb,rqd = (φ/4)·(σsd/fbd).
  - lbd = α1…α5·lb,rqd ≥ lb,min, where lb,min = max(0.3·lb,rqd, 10φ, 100 mm) in tension (0.6 in compression).
  - Laps: l0 = α1α2α3α5α6·lb,rqd ≥ max(0.3·α6·lb,rqd, 15φ, 200 mm).
  - The bar force at the anchorage section comes from §9.8.2.2.
  - **Starter embedment is a lower bound on D in ALG-C34.**
- **Accept.** Available length ≥ required length. Fixtures: Ø16 lb,rqd = 682.0 mm; Ø20 852.5 mm vs 1140 mm available (C04).
- **Tests.** T14, E06-04, C04-06, I09.
- **Open.** Seismic anchorage per EN 1998-1 §5.6 (profile status as for CES 160; **not** dependent on PD-4); starter data are required inputs (C04 §3: NOT VERIFIED without them).
- **Readiness.** IR-P.

### ALG-C27 Local bearing — IR-P

- **Code.** FD-05 RC10; EN 1992-1-1 §6.7.
- **Method.** FRdu = Ac0·fcd·√(Ac1/Ac0) ≤ 3·Ac0·fcd, with an admissible Ac1 within the depth. Check splitting reinforcement where required.
- **Accept.** NEd ≤ FRdu. C04 fixture: 6120 kN > 2700 kN without enhancement.
- **Tests.** E06-07, C04-01, I09.
- **Readiness.** IR-P.

### ALG-C28 Interface shear — IR-P

- **Code.** FD-05 RC09; EN 1992-1-1 §6.2.5.
- **Method.** vRdi = c·fctd + μ·σn + ρ·fyd·(μ·sinα + cosα) ≤ 0.5·ν·fcd. The roughness class is an input; there are no default friction values.
- **Applies.** At a construction joint or where seismic transfer requires it.
- **Tests.** T14, I09.
- **Readiness.** IR-P.

### ALG-C29 Crack control — IR-P

- **Code.** FD-05 RC11; EN 1992-1-1 §7.3.
- **Governing method.**
  - wk = sr,max·(εsm − εcm), with sr,max = k3·c + k1·k2·k4·φ/ρp,eff.
  - Service steel stress comes from cracked-section equilibrium (C04 fixture: σs = 151.1 MPa at d = 530 mm).
  - Minimum crack steel: As,min·σs = kc·k·fct,eff·Act.
- **Alternative.** The simplified bar diameter/spacing tables (§7.3.3) where their conditions are met.
- **Inputs.** Exposure wmax (no universal 0.3 mm), SLS combination, load duration.
- **Tests.** T14, E06-08.
- **Readiness.** IR-P (crack width stays NOT VERIFIED without exposure data, per C04).

### ALG-C30 Cover, spacing and bar detailing — IR-P (PD-3 advisory)

- **Spec** FD-03 §2 ETD-11; FD-05 §8; SRS-05/10. **Code** FD-05 RC02, RC12.
- **Governing (approved defaults).**
  - Nominal cover 60 mm, editable.
  - Bars Ø12–32, uniform diameter per direction.
  - Spacing 100–250 mm in 50 mm steps.
  - Clear spacing ≥ max(φ, dg + 5 mm, 20 mm).
- **Advisory (PD-3).** cnom = cmin,dur + Δcdev per §4.4.1, including the cast-against-ground minimum. It is shown as a warning only and never changes the cover automatically.
- **Tests.** T28 (detailing output), T29, I09.
- **Readiness.** IR-P.

### ALG-C31 Beam shear with links and torsion — VR

- **Sys.** F05 strap; F06 and F03 beam behaviour. **Spec** FD-03 §2 ETD-22, §5 (E06 §4). **Code** FD-05 RC04, RC05.
- **Method.**
  - Shear: VRd,s = (Asw/s)·z·fywd·cotθ and VRd,max = αcw·bw·z·ν1·fcd/(cotθ + tanθ).
  - Torsion: TRd,s = 2·Ak·(Asw/s)·fywd·cotθ and ΣAsl = TEd·uk·cotθ/(2·Ak·fyd).
  - Interaction: TEd/TRd,max + VEd/VRd,max ≤ 1.
- **Tests.** T38, E06-06, 09-07.
- **Open.** Independent strap benchmark.
- **Readiness.** VR.

### ALG-C32 N–M strain compatibility — IR-P

- **Spec** FD-03 §2 ETD-22.
- **Method.** ε(y) = ε0 + κ·y, with the profile's concrete and steel laws; solve ΣF = N and ΣM = M by Newton. Biaxial cases use two curvatures.
- **Accept.** Agrees with ALG-C20 for pure bending within TOL-T02.
- **Tests.** T11, T38.
- **Readiness.** IR-P (uses profile material laws).

### ALG-C33 Strut-and-tie D-regions — VR

- **Sys.** F05 strap–pad junctions; deep F04 regions; X01 steps. **Code** FD-05 RC08; EN 1992-1-1 §6.5.
- **Method.** A standard-topology truss with strut and node limits and tie anchorage.
- **Interim.** NOT VERIFIED until the standard topologies are benchmarked.
- **Tests.** T38, 09-09.
- **Readiness.** VR.

---

## 7. Common algorithms D — optimisation, grouping, quantities, verdicts

### ALG-C34 Candidate search, pruning and objective — IR-P

- **Spec** FD-03 §1 Optimization, §6 (C03 §2–6, §8); SRS-08/25; ARC-17.
- **Objective (governing default).** Balanced J = Ms + r·Vc, where Ms is the installed steel mass (kg) including top bars, links and starters in scope, Vc is the concrete volume (m³), and r is the engineer-confirmed preference (kg/m³). J is a material index, not a price.

  | Mode | Ranking (ascending) |
  | --- | --- |
  | Balanced | J → Vc → Ms → formwork → stable ID |
  | Minimum concrete | Vc → Ms → formwork → ID |
  | Minimum steel | Ms → Vc → formwork → ID; **concrete cap required** |
  | Manual | Locks respected |

- **Search.**
  - Finite grid: L and B at 100 mm, D at 50 mm, minimum D 300 mm.
  - **Generate reinforcement options per direction, then pair them.** Recompute layer-dependent d and the punching ρ = √(ρx·ρy) for each pair. Independent X/Y minimisation is unsafe (C03 §5 fixture: −12.64 % in the punching term).
- **Safe pruning only.**
  - Proven bounds only. Example: concentric gross full contact, A ≥ N/(q_allow − γc·D − w). This bound is not valid unchanged for net pressure, variable fill, uplift or buoyancy.
  - 6|ex|/L + 6|ey|/B ≤ 1 only where full contact is required.
  - Branch-and-bound on J* with **proven** lower bounds.
  - Never assume D-monotonicity; there is no bisection.
- **Combinations.** Screen cheaply only with proven bounds; final verification covers **every** selected combination and seismic scenario.
- **FEM finalists.** Start with 1–3 per FEM-required system and continue when they fail or the ranking changes. Complete-mode optimality needs bounds valid for FEM.
- **Accept.**
  - Exhaustive-oracle agreement on small grids (C03-01, executed synthetic: J = 605.0).
  - Budget expiry is reported as "feasible, optimality not established".
- **Tests.** T25, C03-01 to C03-08, O01–O12.
- **Supersedes.**
  - ETD-15 / SRS-08 Rev 0.2 / E10 §2 "minimise steel within concrete cap" as the default.
  - E08 §9 "thickness bisection when monotone".
  - ADV-01 Rev 0.1 "choose steel per direction independently".
- **Open.** Calibration of r and the grouping metric (A08).
- **Readiness.** IR-P for the analytical stage; the FEM-finalist stage inherits VR from C16/C17.

### ALG-C35 Grouping and layout overlap — IR-P

- **Spec** FD-03 §6 (E10 §5; C03 §7); SRS-11/16.
- **Method.**
  - Default: post-design grouping by dimension similarity (200/200/100 mm editable). Pre-design axial grouping is a seed only.
  - A common candidate must lie in the intersection of the member feasible sets; verify every member with its own loads, soil and levels.
  - Merge metric: ΔJ = (ΣJcommon − ΣJindividual)/ΣJindividual against the **original** individual baseline. The 10 % limit is provisional. Report concrete, steel and formwork separately.
  - Overlap: transformed oriented polygons plus elevation after every merge. Suggest F04/F05/F06; never convert silently (SRS-16).
- **Accept.** C03 fixture +8.45 % (balanced, r = 100); E10 concrete-only +10.68 % / +1.29 %.
- **Tests.** T24, T27, T39, C03-05, O04/O05/O09, V11.
- **Open.** Metric calibration (A08).
- **Readiness.** IR-P.

### ALG-C36 Quantities and bar bending schedule — IR

- **Spec** FD-03 §2 ETD-11/16; SRS-10/12/13.
- **Method.** Exact concrete volume (including steps); formwork area; centreline cutting lengths with the profile bend allowances; counts within cover; mass = length × 0.00617·φ² kg/m.
- **Accept.** TOL-T10; counts exact.
- **Tests.** T28, T29, T45, I12.
- **Readiness.** IR.

### ALG-C37 Verdict, status and invalidation logic — IR

- **Spec** FD-03 §1 Release; FD-05 §9; FD-04 VVS-01; SRS-13/27.
- **Method.**
  - Engineering verdict per check: PASS only if the check is applicable and verified, inputs are adequate, the model is valid and U ≤ 1 unrounded.
  - FAIL if a limit is exceeded.
  - NOT VERIFIED if evidence is incomplete.
  - BLOCKED if a capability or profile entry is unavailable.
  - NOT APPLICABLE only with a documented reason.
  - The system verdict is the worst of its mandatory checks; screening results are flagged.
  - Profile, geometry, soil, action or override changes invalidate dependent checks, candidates, groups and exports.
- **Tests.** C02-03, T24, T30, T31, T44, O06.
- **Readiness.** IR.

---

## 8. Foundation-specific methodologies

Each entry gives the run order of the common algorithms plus the system's own rules. A system is releasable only when every listed algorithm is IR or validated, and its FD-04 G-gates pass.

### ALG-F01 Isolated column footing — VR

- **Spec** FD-03 §7 annex (03B), §8 (C04 §2–3); SRS-15; MDP P3-01.
- **Seq.**
  1. C03 → C07 → C34 seed.
  2. C08 routing.
  3. C09/C10 → C11, C13, C14.
  4. C18 (both cantilevers, both faces, footprint tractions).
  5. C20, C21, C22 + C24 screen.
  6. C26, C27, C28, C29 → C36 → C37.
- **Eccentric column position.** Edge or corner perimeters use C23 (VR).
- **Governing fixture.** C04 F01 integrated trial (3 × 3 m, h = 600 mm, Ø20/150) supersedes the separate E05/E06 fixtures as the integrated oracle:

  | Check | Result |
  | --- | --- |
  | One-way shear | VRd,c 234.1 / 229.9 kN/m |
  | Punching | U = 0.746626 |
  | Face | U = 0.6026 (0.4) |
  | Final design | NOT VERIFIED |

- **Tests.** T01–T15, T40, V01, V08, V09, C04-01/04/05/06.
- **Open.** C08 domain: FEM is mandatory for the final verdict **until** the F01 domain is validated (EC-1 Phases A–C, §12), then analytical-final inside the domain; PD-1; OD-9; starter and geotechnical inputs.
- **Readiness.** VR.

### ALG-F02 Isolated rectangular wall footing — VR

- **Spec** FD-03 §7 annex (03C); MDP P3-02.
- **Method.**
  - Wall mesh reactions are summed per C03, keeping the distribution. **End concentrations are never spread uniformly.**
  - Transverse design per metre as in F01.
  - Longitudinal bending is checked separately from the resultant and end reactions; transverse results never imply longitudinal steel.
  - Wall ends use C23.
- **Route.** C08. FEM is mandatory **until** the F02 domain is validated (EC-1 Phase D, §12); nonuniform or outside-domain actions go to FEM.
- **Fixture.** V02 (72.25 kNm/m). Add an unequal-wall-end fixture.
- **Tests.** T17, T37, V02, C01-03, I08.
- **Readiness.** VR.

### ALG-F03 Continuous wall strip — VR

- **Spec** FD-03 §7 annex (03D), E08 §6–7; SRS-07/26; MDP P3-03.
- **Route.** Analytical preliminary; final route per C08. FEM is required outside the validated domain and for longitudinal variation, openings, ends, piers or soil zones.
- **Method.**
  - Transverse: p = n/B, l = (B − c)/2, m = p·l²/2, v = p·max(l − d, 0).
  - Longitudinal effects from FEM cuts (C17).
  - The beam-on-Winkler solution EI·w'''' + ks·B·w = p is a baseline only.
- **Fixtures.** V03 (90 kN/m at d); E08 (48 kNm/m, 45 kN/m).
- **Tests.** T37, E08-03/05/06/07.
- **Readiness.** VR (FEM mandatory only until a validated domain exists; C08).

### ALG-F04 Rectangular combined footing — VR

- **Spec** FD-03 §7 annex (03E), E08 §3–4, §8 (C04 §4–5); SRS-26; MDP P3-04.
- **Seed.** xR = Σ(Pi·xi + Ci)/ΣPi with stated signs. Centre the plan on the governing SLS resultant; with a fixed boundary, L = 2(xR − x0).
- **Analytical baseline.**
  - C09/C10 plus C18 longitudinal (footprint tractions, extrema at V = 0, both sides of supports) and transverse.
  - **Top steel between columns is mandatory where hogging occurs.**
- **Final.** C08 route; C16/C17 where required.
- **Checks.** Individual punching via C22. Interacting or clipped perimeters via C23 **block acceptance until validated** (SRS-26).
- **Fixtures.**

  | Fixture | Key values |
  | --- | --- |
  | V04 | q = 133.928571 kPa; M(2.24) = −72 kNm |
  | C04 F04 | L = 7, B = 3, h = 0.6 m; Mmax = 597.931 kNm at x = 4.9483 m; punching U = 0.350104; NOT VERIFIED overall |

- **Tests.** T32, T33, V04, C04-01 to C04-06, E08-01/04/08.
- **Readiness.** VR (FEM mandatory only until a validated domain exists; C08).

### ALG-F05 Strap footing — VR

- **Spec** FD-03 §1 Strap, §7 annex (03F), E09, §8 (C04 §6); SRS-16/26; MDP P3-05.
- **Default model.** Non-bearing strap with a construction void (shown on drawings), subject to confirmation (OD-7). A bearing strap is a separate model.
- **Seed.** R2 = [ΣPi(xi − x1) − ΣCi]/(x2 − x1) and R1 = ΣP − R2. R ≤ 0 means the two-contact solution is invalid. Iterate the pad sizes and centroids.
- **Strap demand (governing).** Take signed free-body V and M from the actual footprints. **Evaluate every V = 0 point and discontinuity.** The C04 seed gives:

  | Location | Result |
  | --- | --- |
  | Within the exterior pad (x = 1.739130 m) | \|M\|max = 375.652 kNm |
  | Unsupported span | 360 kNm |
  | 480 kNm | Exterior column moment about the pad centroid — not a section moment |

- **Final.** C08 route; FEM with thick-shell pads, a frame or shell strap with true offsets, and springs under the pads only.
- **Checks.** Pads as F01; strap via C32, C31, C29 and deflection; junctions via C33.
- **Fixtures.** V05 / 09-01 (R1 = 920, R2 = 1080 kN); C04 §6.
- **Tests.** T34, T35, T38, V05, C04-03, 09-01 to 09-10.
- **Supersedes.** T34 seeds 600/900 and 500/1000 (pad resultants under the columns); E09 §6 strap sizing for 480 kNm.
- **Readiness.** VR (FEM mandatory only until a validated domain exists; C08).

### ALG-F06 Continuous column strip — VR

- **Spec** FD-03 §7 annex (03G), E08 §5, §7; SRS-07; MDP P3-06.
- **Route.** Analytical preliminary; **FEM by default** until a domain is validated (SRS-07).
- **Method.** C18 longitudinal with three or more aligned supports and footprint tractions; transverse cuts at faces; C22/C23 punching at each support.
- **Fixtures.**
  - E08 400/800/400 kN: M(4) = 400 kNm.
  - E08 600/400/600 kN: M(3) = M(5) = −300 kNm, M(4) = −200 kNm (hogging).
  - V06: 225 kNm at the supports. Being equal-load, it does not test hogging.
- **Tests.** T36, V06, E08-02/05/06/07.
- **Readiness.** VR (FEM mandatory only until a validated domain exists; C08).

### ALG-X01 Single-step thickness option — PD (method)

- **Sys.** F01, F02. **Spec** FD-03 §2 ETD-13, §5 (E07); SRS-09.
- **Screening.**
  - V = L·B·ho + lc·bc·(hc − ho).
  - The saving is measured against the **verified optimised uniform baseline**.
  - Investigate when D ≥ 600 mm and A ≥ 9 m²; recommend only if the saving is ≥ 10 % and all checks pass.
- **Blocked items.**
  - A shear section crossing the step (E07-04).
  - A punching perimeter crossing the step (E07-05).
  - The step D-region (C33).
- **V1 behaviour.** The quantity screen is shown; structural PASS is BLOCKED and the uniform design remains the recommendation.
- **Tests.** T26, V10, E07-01 to E07-10.
- **Readiness.** PD.

---

## 9. Contradiction resolution log

Superseded text remains in its source for traceability. Implement the governing rule only.

| # | Superseded provision | Governing rule | ALG |
| --- | --- | --- | --- |
| 1 | SRS-07 Rev 0.2, ETD-19/20/21: FEM mandatory for F03–F06 | SRS-07 Rev 0.4: route by validated domain; F06 FEM default | C08, F03–F06 |
| 2 | ADV-01 Rev 0.1 / external review: provisional "λL ≤ 2 ⇒ rigid route" for F01 | Rejected (C01 §1, §3): peak pressure up to 1.16 × rigid average; no domain until the 2-D calibration | C08 |
| 3 | E03/C01: χ vs λL used interchangeably in discussion | χ (plate) ≠ λL (beam); record both, accept neither alone | C08 |
| 4 | ETD-02: reject unsigned RSA | E02/C05 covariance reconstruction; sign permutations are screening only | C05 |
| 5 | ADV-01 Rev 0.1: "8 scenarios per direction" for rigid pads | Functionals generated from geometry and mesh; no fixed count (C05 §5) | C05 |
| 6 | ETD-08: "no universal β … code-valid method" | Eq. 6.51 with Table 6.1 kβ (FD-05 RC06) | C22 |
| 7 | E01 §4.3: vRd,max = 0.5νfcd "text-confirmed" | 0.4νfcd screening uniformly; final verdict pending PD-1 (FD-03 §1, SRS-27, C02) | C24 |
| 8 | One-way CRd,c and vmin reused for punching | Separate punching parameters (FD-05 P09) | C21, C22 |
| 9 | FD-04 Rev 0.2 VVS-02, FD-03A §3, E02 §9, E04 §11, E09 §8 local tolerances | FD-04 Rev 0.4 VVS-02 (TOL-T01…T11) only | All |
| 10 | FD-04 Rev 0.4 §1 "C02 governs numerical tolerances"; FD-03 §1 "until issued, C02 is the working register" | FD-04 VVS-02 is the sole authority (FD-05 §10, MDP §9, PM instruction). C02 §4 is its identical source text | All |
| 11 | Tolerance IDs T01–T11 collide with test IDs T01–T46 | Tolerance namespace TOL-T01…T11 (FD-04 §2, MDP P1-03) | All |
| 12 | ETD-15 / SRS-08 Rev 0.2 / E10 §2: minimise steel within concrete cap (default) | Balanced J = Ms + r·Vc default; minimum-steel mode keeps a mandatory cap (C03, ARC-17) | C34 |
| 13 | ADV-01 Rev 0.1 and earlier review: choose steel per direction independently | Generate per direction, then pair and recheck d and ρ (C03 §5, SRS-25) | C34 |
| 14 | ADV-01 Rev 0.1: cap punching search at ~30–40 evaluations | No hard cap; adaptive search; BLOCKED if not converged (SRS-25) | C22 |
| 15 | E08 §9: thickness bisection when monotone | No bisection; enumerate D (C03 §4, E10 O02) | C34 |
| 16 | ETD-19: include self-weight iteratively | Exact weight per candidate | C07 |
| 17 | FD-03F / T34 seeds 600/900 and 500/1000 | V05 eccentric pad seed (920/1080 kN) | F05 |
| 18 | E09 §6: strap sized for 480 kNm at the pad centroid | Maximum from V = 0 points and discontinuities: 375.652 kNm (C04 §6) | F05 |
| 19 | E05/E06 disconnected fixtures (d = 500 vs h = 500) | C04 integrated F01/F04 trials | F01, F04 |
| 20 | E08 §3: centroid offset (x − L/2), Qx undefined | Centroidal coordinates, Qx about the plan centroid (FD-03 §1) | C09 |
| 21 | E04 §4: garbled inertia sentence | Iy = BL³/12, Ix = LB³/12 (C02 §5) | C09 |
| 22 | Rev 0.2 review: compression-only needs gap links | Local-3 compression-only area springs, or nodal Ki; never both (E04, C06, SRS-21) | C15, C16 |
| 23 | ARC-04 Rev 0.2: one coupled system per sandbox | Batch allowed only after C05-03/04 acceptance; otherwise separate sandboxes | C16 |
| 24 | SRS-13 Rev 0.2 vs FD-04 VVS-01 status lists | Separate engineering-verdict and test-status enums | C37 |
| 25 | ADV-01 Rev 0.2: ALG-C06 entirely blocked by PD-4 | EN 1998-1 capacity design (C06) separated; only EN 1998-5 verification (C38) waits on PD-4 (PM item 1) | C06, C38 |
| 26 | ADV-01 Rev 0.2: C26 seismic anchorage tied to PD-4 | EN 1998-1 §5.6 anchorage is independent of EN 1998-5 | C26 |
| 27 | ADV-01 Rev 0.2 OD-1: "require full contact unless engineer approves" | SRS-06: static ULS partial contact conditionally permitted; no universal minimum percentage (PM item 3) | C10 |
| 28 | ADV-01 Rev 0.2: mandatory FEM for every final result, with no exit route | Mandatory FEM only until a domain is validated; domains are versioned (PM item 6) | C08, F01–F06 |
| 29 | MDP: 2-D rigidity calibration scheduled at P4-02 | Proposed early track EC-1 after P0-03/P0-04; subject to PM approval (§12) | C08 |
| 30 | ADV-01 Rev 0.2: C32 marked IR | IR-P — it uses profile material laws (consistency review §14) | C32 |
| 31 | Earlier reviews: CES texts treated as "not available" without reconciliation | §13 evidence table; statuses unchanged pending controlled copies | C02 |

---

## 10. Pending decisions and open engineering items

### 10.1 Product Owner decisions (preserved; not assumed approved)

| ID | Decision | Affected ALG | Interim behaviour | Needed by |
| --- | --- | --- | --- | --- |
| PD-1 | Punching resistance changes, face coefficient and links | C22 (system verdict), C24, C25 | 0.4νfcd screening; face final and link acceptance BLOCKED | Before P2-03 acceptance |
| PD-2 | EC7 Design Approach and partial factors | C12; final factors in C13 and in ULS bearing within C10 | C12 BLOCKED; C11 SLS screen; engineer-entered ULS bearing resistance accepted with provenance | Before P2-02 acceptance |
| PD-3 | Concrete cover method | C30 | 60 mm editable approved default; §4.4.1 advisory | Before P2-04 acceptance |
| PD-4 | **EN 1998-5 / CES 160-5 adoption and supplementary seismic standards** (narrowed in Rev 0.3) | C38 only | C38 BLOCKED; EN 1998-1 provisions (C06, C26) proceed on their own profile status | Before P4-03 acceptance |

### 10.2 Open engineering items (recommendations only)

| ID | Item | ALG | Recommendation (not approved) |
| --- | --- | --- | --- |
| OD-1 | ~~Static ULS partial-contact policy~~ | C10 | **Closed** by SRS-06 Rev 0.4 and PM confirmation. Optional project limit as an engineer override |
| OD-2 | Seismic minimum contact | C10, C38 | Engineer input per project; no default |
| OD-3 | F01/F02 (then F03–F06) analytical domains | C08 | Calibrate via EC-1 (§12) |
| OD-4 | Reduced vs unreduced MEd in Eq. 6.51 | C22 | Unreduced (conservative) until decided |
| OD-5 | Preference ratio r | C34 | Calibrate on representative projects (A08) |
| OD-6 | Grouping metric and cap | C35 | ΔJ against the original baseline, provisional 10 % |
| OD-7 | Strap non-bearing assumption | F05 | Keep the default; show the void on drawings |
| OD-8 | Geotechnical net-pressure convention | C11 | Per project; BLOCKED if undefined |
| **OD-9** | **Bearing-check basis for analytical F01/F02** | C08, C11 | Decide with the geotechnical engineer whether q_allow applies to average (rigid) contact pressure, as is conventional for allowable-pressure reports, or to local peak pressure. If peak, carry a calibrated pressure factor from EC-1 |

---

## 11. Proposed documentation correction register

Status of every item: **Proposed** — not applied. The controlled Rev 0.4 files are not modified; corrections are for the document owners to issue in the next controlled revision.

| CR | Document / location | Current text (summary) | Proposed correction | Rationale | Owner (proposed) |
| --- | --- | --- | --- | --- | --- |
| CR-01 | FD-04 Rev 0.4 §1 | "C02 governs numerical tolerances" | "FD-04 VVS-02 governs numerical tolerances; C02 §4 is the source record" | Conflicts with FD-05 §10, MDP §9 and the PM instruction | QA / FD-04 owner |
| CR-02 | FD-03 Rev 0.4 §1, first paragraph and "Tolerances" row | "FD-04 and FD-05 Rev 0.4 *will* govern… Until issued, C02 is the working register" | "FD-04 and FD-05 Rev 0.4 govern" | Both are issued | Engineering lead |
| CR-03 | FD-04 Rev 0.4 T34 and T09 | T34 uses the 600/900 and 500/1000 strap seeds; T09 reads as one demand point | T34 → "superseded by V05 and C04 §6; strap maximum from V = 0 points"; T09 → "governing-perimeter search per FD-03 §5 / ADV-01 C22, TOL-T09" | Legacy seeds do not test the strap mechanism; a single point is not acceptance | QA |
| CR-04 | FD-04 Rev 0.4 §4, V06 | Equal-load strip (zero hogging) | Add V06b: E08 P = 600/400/600 kN; M(3) = M(5) = −300 kNm, M(4) = −200 kNm | Top-steel demand untested | QA |
| CR-05 | FD-03 Rev 0.4 §2, ETD-08 and ETD-15 | ETD-08 "no universal β … code-valid method"; ETD-15 "prioritise steel within concrete cap" | Insert "Superseded by §1 / §5 Eq. 6.51" and "Superseded by §1 / §6 C03 balanced objective" | Implicit overrides are easy to miss | Engineering lead |
| CR-06 | FD-03 Rev 0.4 §7, strap annex (E09 §6 block) | Strap sized for 480 kNm at the pad centroid | Insert pointer: "Design moment from §8 (C04 §6): \|M\|max = 375.652 kNm at V = 0; 480 kNm is not a section moment" | Prevents unsafe or wrong reuse | Engineering lead |
| CR-07 | Docs repository | FD-01 Rev 0.4 exists as `-Rev04.docx` and `-Rev04-1.docx` (identical) | Withdraw `-Rev04-1.docx`, or mark it a duplicate | Single controlled copy | Document control |
| CR-08 | Docs repository name | `ksd-foundation-docs.` (trailing full stop) | Rename to `ksd-foundation-docs` | The trailing dot breaks links and some tooling | Repository owner |
| CR-09 | FD-04 Rev 0.4 §3/§5 | No test for EC7 ULS bearing | Add placeholder tests (effective-area fixture, partial-contact ULS case), status BLOCKED until PD-2 | Prevents an untested branch at activation | QA |

---

## 12. Analytical applicability validation strategy (F01/F02 first) and early calibration track EC-1

### 12.1 Why F01/F02 first

Isolated column and wall pads are expected to be most of the routine designs. Without a validated analytical domain, every one needs FEM to reach a final verdict. That dominates runtime and makes the <10 s analytical benchmark (C03-07) irrelevant for final results. One validated F01/F02 domain therefore has the largest effect on both speed and engineer time. F03–F06 follow later, using the same harness.

### 12.2 Proposal: move the calibration forward

This is a recommendation and needs PM approval.

- **Proposed track EC-1**, running parallel to P1/P2, in place of waiting for P4-02.
- **Start condition:** P0-03 (sandbox construction) and P0-04 (compression-only springs, nonlinear analysis, per-system equilibrium) PASS on at least one ETABS version.
- **P0-01 is not affected.** EC-1 reuses the Phase 0 adapter and does not modify it.
- **If P0-04 fails or is BLOCKED,** EC-1 does not start and C08 remains FEM-mandatory.

**Dependencies:**

| Needed | Source | Status |
| --- | --- | --- |
| Sandbox build and read-back | P0-03 / ALG-C16 | Live pending |
| Compression-only springs, nonlinear cases, equilibrium per system | P0-04 / ALG-C15, C16 | Live pending |
| Batch of independent pads (optional speed-up only) | P0-07 / C05-03/04 | Live pending; EC-1 can run with separate models |
| Shell-force cut integration (KSD-side, **not** native slab design) | ALG-C17 subset | Small harness; P0-05 not required |
| Independent analytical oracle | ALG-C09, C10, C18, C21, C22 in a separately authored script | Can be built now |
| Signed reference F01 design | C04-01 | Pending independent check |
| Decision on bearing basis | OD-9 | Needed before domain sign-off, not before runs |

### 12.3 Test matrix

Use stratified (Latin-hypercube) sampling over dimensionless groups, not full enumeration.

- **Sampled variables:** χx, χy (plate stiffness index), footprint ratio c/L, aspect L/B, eccentricity 6ex/L and 6ey/B, cracked-stiffness factor η ∈ {1, 0.5}.
- **Physical ranges (C01 §4):** L, B = 1.5–6 m; h = 0.30–1.00 m; ks = 10 000–120 000 kN/m³; columns 0.4–0.9 m; wall aspect 2, 4, 8; C25/30 and C30/37.
- **Holdouts:** each phase reserves holdout cases chosen independently of training. At least 25 % of holdouts sit near the proposed domain boundary, including adverse and asymmetric footprints.

| Phase | Content | Training | Holdout | Priority |
| --- | --- | --- | --- | --- |
| A | F01 concentric, square pads | 48 | 12 | 1 |
| B | F01 rectangular, aspect 1.5 / 2 / 3, both directions | 40 | 10 | 1 |
| C | F01 eccentric full contact: 6e/L = 0.5, 0.9; biaxial (0.4, 0.4), (0.6, 0.6); both signs | 40 | 10 | 2 |
| D | F02 wall pads: wall aspect 2 / 4 / 8, unequal wall-end actions, end effects | 40 | 10 | 1 |
| E | Partial contact (seismic / ULS): 6e/L = 1.2 and biaxial uplift | 30 | 10 | 3 |
| **Total** | | **198** | **52** | |

Each case runs with ≥ 3 mesh levels: initial min(h/2, footprint/4, short side/12), then halved twice.

### 12.4 Metrics and acceptance criteria

For each case and metric, R = analytical / converged FEM, compared like-for-like: same combination, reference plane, strip width and material.

| Metric | Extraction | Domain acceptance |
| --- | --- | --- |
| Face moment, both directions and faces | Integrated over the full width and the column band (C17) | R ≥ 0.95 on training (TOL-T08) and no verdict change; otherwise outside the domain or a calibrated multiplier |
| One-way shear at d | Integrated cut | As above |
| Punching Vred and vEd at the governing perimeter | Spring reactions inside the perimeter | As above, using the TOL-T09 search |
| Contact pressure | Mesh-converged peak **and** average over a defined physical area | Per OD-9: if the average basis, R(avg) ≥ 0.95; if the peak basis, a calibrated factor k_q(χ, c/L, e) is applied and validated |
| Contact area / state (Phases C, E) | Spring status | Same contact state; contact area within TOL-T08 |
| Settlement and rotation | Nodal displacements | Report only; not an analytical acceptance metric |
| Numerical quality | Every run | Equilibrium TOL-T06, mesh TOL-T07, convergence logged |

**Calibrated multipliers.** These are allowed only if derived on training cases and confirmed on holdouts. A domain is accepted only if all of the following hold:

- (i) zero holdout verdict changes;
- (ii) no holdout R below 0.95 after the multiplier;
- (iii) each boundary is defined in the sampled variables only, with no extrapolation;
- (iv) independent review and engineer sign-off.

The deliverable is a versioned domain record per system (variable ranges, multipliers, evidence hash) stored as profile data, which ALG-C08 reads.

### 12.5 Computational requirements (estimates, to be measured in P0)

| Item | Estimate |
| --- | --- |
| Model size | ≤ about 2 500 shells at the finest mesh (6 × 6 m pad); small for ETABS |
| Runs | ~250 cases × 3 meshes ≈ 750 nonlinear analyses; plus 0.5 / 2 × ks spot checks (~10 %) |
| Time per run (build + analyse + extract via API) | Assumed 30–90 s; **to be measured in P0-03/04** |
| Machine time | About 6–19 h sequential with separate models; materially less if P0-07 batch equivalence passes |
| Hardware / licence | One Windows test PC, one ETABS licence, unattended runs; evidence stored per FD-04 (hashes, logs, raw results) |
| People | Test operator (runs), engineer (OD-9, sign-off), independent reviewer (holdouts and oracle) |

### 12.6 Outcomes and routing

- **Domain approved:** F01/F02 cases inside it become analytical-final eligible, with FEM optional.
- **Outside the domain:** FEM remains mandatory.
- **Not approved:** routing is unchanged. Mandatory FEM continues and nothing is lost.
- **Extension:** results for F03/F04/F06 strips extend the same harness (E03-T03/T04 strip cases) in a later phase.

---

## 13. CES standard availability — reconciliation

| Evidence | What it shows | Level (FD-05 §2) |
| --- | --- | --- |
| IES 2026 Compulsory Standards Catalogue (public PDF, checked 1 Dec 2026) | Lists CES 141:2015, 142:2015, 149:2015, 158:2015, 159:2015, 160:2015, and also CES 160-5:2023 "Part 5: Foundations, retaining structures and geotechnical aspects" (plus CES 160-4:2026, also labelled Part 5 — likely a catalogue numbering error). No amendments listed. EN equivalence is inferred, not stated. | PUBLIC OBSERVED (identification only) |
| Public reproduction of ES EN 1992-1-1:2015 (eopcw.com; uncontrolled) | Endorsed by the Ethiopian Standards Agency in December 2015. §6.4.5(3) note gives a recommended vRd,max of 0.5 (ν lost in the extracted text) and refers to the National Annex. The foreword states that the NDPs will be published in a National Annex "in due course"; no finalised NA appears. | PUBLIC OBSERVED |
| E01 (project research) | "Catalogue identification of CES 149, 159 and 160 and an accessible ES EN 1992-1-1:2015 reproduction" | REPORTED |
| C02 (project research) | Same public reproduction, p. 102, 0.5νfcd; 0.4 attributed to European AC2:2010 by secondary guidance | REPORTED |
| "Claude Chat initial engineering report" (direct access to CES 141/142/149/158/159/160:2015) | **Not found** in `ksd-foundation-docs.` or `KSD-Foundation-Designer`; contents not verifiable by me | — |

**Reconciliation.** The reachable evidence supports **identification** of all six standards and **public access to one text** (CES 149 / ES EN 1992-1-1:2015). It does not support controlled access to all six texts. If the initial report had controlled copies, they should be added to `standards/` (licensed copies) or referenced by controlled document ID and SHA-256, as FD-05 §9 requires.

**No verification status is changed.** Every FD-05 item stays at its Rev 0.4 level, and C02-01 remains BLOCKED. Two observations to record against FD-05 for the profile owner:

- **(a) PD-1 context.** The public ES EN 1992-1-1:2015 shows recommended values pending a National Annex. This supports treating European recommended values as the working basis, but it does not settle 0.4 vs 0.5.
- **(b) PD-4 context.** The catalogue indicates an Ethiopian EN 1998-5 counterpart (CES 160-5:2023). Its edition basis and clauses need controlled review before PD-4 can be decided.

---

## 14. Readiness, verification and dependency review (all 45 entries)

### 14.1 Dependency map

| ALG | Depends on |
| --- | --- |
| C01 | — |
| C02 | FD-05 profile records |
| C03 | C01; P0-01/02 |
| C04 | C03 |
| C05 | C03, C04; P0-06 |
| C06 | C04, C05 (seismic scenarios), C02 (EN 1998-1 profile) |
| C07 | C01, C02 |
| C08 | C09, C10, C15, C16, C17; EC-1 domain records; OD-9 |
| C09 | C03, C07 |
| C10 | C09 |
| C11 | C09/C10, C07; OD-8 |
| C12 | C10; PD-2 |
| C13 | C03, C07, C10; PD-2 (final factors) |
| C14 | C04, C07 |
| C15 | C02; soil inputs (ARC-15) |
| C16 | C15, C03; P0-03/04/07 |
| C17 | C16; P0-05 (native design comparison only) |
| C18 | C09/C10 (analytical) or C17 (FEM) |
| C19 | C02, C30 |
| C20 | C18, C19, C02 |
| C21 | C18, C19, C02 |
| C22 | C10 or C17, C19, C02; final system punching verdict also C24 |
| C23 | C22; controlled clause and benchmark |
| C24 | C02; PD-1 |
| C25 | C22, C24; PD-1 |
| C26 | C19, C20; C06 for seismic anchorage |
| C27 | C02 |
| C28 | C02 |
| C29 | C18, C19, C02 |
| C30 | C02; PD-3 advisory |
| C31 | C18 or C17, C32 |
| C32 | C02 |
| C33 | C18 or C17 |
| C34 | C08–C33, C37; FEM-finalist stage C16/C17 |
| C35 | C34, C37 |
| C36 | C19, C30 |
| C37 | C02 |
| C38 | C10, C13, C15; PD-4 |
| F01 | C03–C07, C08, C09–C11, C13, C14, C18–C22, C24, C26–C30, C34, C36, C37 |
| F02 | As F01, plus C23 (wall ends) |
| F03 | C08, C16, C17, C18–C21, C26, C29, C31 |
| F04 | C08, C16, C17, C18–C22, C23, C32 |
| F05 | C08, C16, C17, C31, C32, C33, plus pads as F01 |
| F06 | C08, C16, C17, C18–C23 |
| X01 | C23, C33, C34 |

### 14.2 Inconsistencies found and corrected in Rev 0.3

| # | Entry | Rev 0.2 | Rev 0.3 | Reason |
| --- | --- | --- | --- | --- |
| 1 | C06 | PD (PD-4) | IR-P (import) / VR (generation) | EN 1998-1 independent of EN 1998-5 (PM item 1) |
| 2 | C26 | Seismic anchorage "pending PD-4" | EN 1998-1 §5.6; no PD-4 dependency | Same reason |
| 3 | C32 | IR | IR-P | Uses profile material laws (fcd, εcu), as do C20/C21 |
| 4 | C34 | IR-P without qualification | IR-P (analytical stage) / VR (FEM-finalist stage) | Depends on C16/C17 |
| 5 | C10 | IR, with acceptance tied to open OD-1 | IR; acceptance per SRS-06 conditions | OD-1 closed (PM item 3) |
| 6 | C22 | IR-P, no statement on the face check | IR-P; system punching verdict also requires C24 (PD-1) | Dependency made explicit |

Other checks confirmed consistent:

- No entry is IR while depending on a PD item for its own logic.
- Every VR entry names its validation test.
- Every PD entry names its decision.
- All six systems are VR because of C08.

---

## 15. Corrective research document fingerprints

| Document | SHA-256 (first 16) |
| --- | --- |
| C01 Rigidity Calibration | 58d7e16829956866 |
| C02 Code Verification | 4a158b374973d5c0 |
| C03 Optimization | 43311a6e6b6009a1 |
| C04 Worked Designs | 386b186d4c51bd5c |
| C05 Batch FEM RSA | 88430b988ec1ed80 |
| C06 Soil Spring Modeling | 8a1f328835230f0b |

**Verification note.** No plugin, ETABS or controlled-code test was executed for this revision. Every implementation test remains NOT RUN, and C02-01 remains BLOCKED. The public CES checks in §13 are observations only. This register is a review draft for PM and independent-engineer sign-off; it is not an approval. Changes are on branch `claude/setup`; nothing has been merged into `main`.
