# ADV-01 — Governing Engineering Algorithm Register

**KSD Foundation Designer · ENG-01 / audit finding A01 closure · Revision 0.2 · 1 December 2026**
Prepared for: Project Manager · Status: submitted for review (not approved) · Supersedes: ADV-01 Rev 0.1 (built from Rev 0.2/0.3 and E-series sources only)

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
| C01–C06 Rev 0.1 | see §11 | Corrective research |
| E01–E11 | — | Historical technical basis |
| Master Development Plan Rev 0.1 | — | Phases P0–P7, audit findings A01–A09 |

The Ethiopian CES standard texts were **not available**. Clause numbers are first-generation EN numbering, as used throughout FD-05. Controlled verification stays BLOCKED (FD-04 C02-01).

---

## 1. Summary for the Project Manager

1. **Scope.** The register fixes one governing calculation method for each of the **44 algorithms**: 37 common, 6 foundation systems (F01–F06) and the single-step option. Each entry names the governing FD-03 Rev 0.4 section, FD-05 parameters, FD-04 tests and Master Plan session. Legitimate alternatives are named with their applicability conditions.
2. **Readiness.**

   | Status | Count | Meaning |
   | --- | --- | --- |
   | IR | 11 | Can be implemented now |
   | IR-P | 15 | Can be implemented now; FD-05 parameters are provisional, so results show PROVISIONAL |
   | VR | 13 | Need engineering or live-ETABS validation before a result may PASS |
   | PD | 5 | Wait for a Product Owner decision or a validated method |

   **All six foundation systems are VR** because no analytical applicability domain has been validated yet (SRS-07, C01).
3. **Phase 0 is not delayed.** P0-01 to P0-07 need only ALG-C01, C03, C04, C05 (extraction), C15/C16 (springs, sandbox) and C17 (slab design extraction). None depends on a pending decision. Every open item below affects Phase 2 or later.
4. **Pending Product Owner decisions.** None is treated as approved.

   | ID | Decision | Interim rule |
   | --- | --- | --- |
   | PD-1 | Punching resistance changes, including the face coefficient | 0.4νfcd screening only (P10, SRS-27); final face verdict and link acceptance BLOCKED |
   | PD-2 | EC7 Design Approach | EC7 ULS bearing resistance BLOCKED; net-allowable SLS screening per SRS-05 |
   | PD-3 | Concrete cover method | Approved 60 mm editable project default; any EN 1992-1-1 §4.4.1 derivation is advisory only |
   | PD-4 | Supplementary seismic standards (EN 1998-5 adoption) | Imported capacity actions only; internal generation and EC8-5 checks BLOCKED |

5. **Contradictions resolved.** The resolution log (§9) settles 24 conflicts. Three of them reverse recommendations from my earlier reviews and ADV-01 Rev 0.1:
   - **Mandatory FEM for F03–F06 is withdrawn.** SRS-07 Rev 0.4 routes by validated domain, with F06 defaulting to FEM.
   - **The provisional F01 shortcut "λL ≤ 2 ⇒ rigid route" is rejected.** C01 shows the flexible peak contact pressure reaching up to 1.16 × the rigid average, so the rigid method is **not** conservative for bearing.
   - **"Select steel per direction independently" is rejected** (C03 §5). So is any fixed cap on punching evaluations (SRS-25).
6. **Defects found in the Rev 0.4 set.** These are listed in §10.3. The most important is **FD-04 §1, which still says "C02 governs numerical tolerances"**, while FD-05 §10 and Master Plan §9 make FD-04 the sole authority. This register follows the PM instruction: FD-04 VVS-02 is the sole authority, and its values are identical to C02 §4.

---

## 2. Register conventions

### 2.1 Authority and precedence

These follow Master Plan §1 and FD-03 §1.

1. Product Owner decisions and approved requirements (FD-01 Rev 0.4).
2. FD-05 Rev 0.4 for every code parameter. No coefficient may be hard-coded outside the profile.
3. FD-03 Rev 0.4 §1 (the governing rule table), then this register (ADV-01) to choose the governing block where FD-03 §2–§9 still carries conflicting historical text.
4. FD-04 Rev 0.4 VVS-02 as the sole numerical tolerance authority.
5. E01–E11 and C01–C06 as evidence only. They are never competing specifications.

If a contradiction remains, record it and BLOCK the affected verdict (FD-05 §2). Never pick the favourable value.

### 2.2 Status codes

| Code | Meaning | Developer action |
| --- | --- | --- |
| IR | Implementation-ready | Implement and test; may return PASS once its tests pass |
| IR-P | Ready, provisional parameters | Implement; read the flagged FD-05 parameters; label results PROVISIONAL until FD-05 is CONTROLLED VERIFIED |
| VR | Validation required | Implement behind a capability flag; return NOT VERIFIED until the named validation passes |
| PD | Pending decision or method | Build data contracts only; return BLOCKED with the decision ID |

### 2.3 Tolerance identifiers

FD-04 VVS-02 tolerance IDs collide with the legacy test IDs T01–T46. This register therefore writes tolerances as **TOL-T01 … TOL-T11**, as FD-04 §2 requires. Values are quoted for convenience only; FD-04 governs.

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

These apply to every algorithm.

- Compare unrounded utilisation with 1.0; never round before the verdict (C02-03).
- Engineering verdicts are PASS, FAIL, NOT VERIFIED, BLOCKED and NOT APPLICABLE (FD-05 §9).
- Test statuses are PASS, FAIL, BLOCKED, NOT RUN and N/A (FD-04 VVS-01). Keep the two enums separate.
- Screening PASS ≠ final PASS. A tolerance never converts a code FAIL into PASS.
- Units: kN, m, kPa, kN/m³ globally; N, mm, MPa for section resistance. One conversion layer only (FD-05 §9).
- Notation: L along x, B along y. Qx and Qy are first moments about the **plan centroid**. Iy = BL³/12, Ix = LB³/12. Use h or D for total thickness, Df for embedment and d for effective depth (FD-03 §1).

### 2.5 Entry format

Each entry gives:

- **Sys.**: applicable systems
- **Spec**: FD-03 Rev 0.4 section and source block
- **Code**: FD-05 parameter/clause IDs and the EN clause
- **Method**: the governing method, plus alternatives with their conditions
- **Inputs**: required inputs and units
- **Applies**: applicability conditions
- **Seq**: calculation sequence
- **Accept**: acceptance criteria
- **Tests**: FD-04 test IDs
- **Supersedes**: superseded historical provisions
- **Open**: outstanding uncertainties
- **Status**: verification status
- **MDP**: Master Plan session

---

## 3. Register index

| ID | Algorithm | Sys. | FD-03 Rev 0.4 | Status | MDP |
| --- | --- | --- | --- | --- | --- |
| ALG-C01 | Units, axes, sign conventions | All | §1 notation; §2 ETD-02 | IR | P0-02, P1-02 |
| ALG-C02 | Code profile and material properties † | All | §3 (E01) | IR-P | P1-02 |
| ALG-C03 | Action import and transfer to base | All | §3 (E02 §2–4; C05 §1–2) | IR | P0-01/02, P2-01 |
| ALG-C04 | Combination classification and concurrency | All | §2 ETD-02; §3 (E02 §1) | IR | P0-02, P2-01 |
| ALG-C05 | RSA concurrent scenarios | All | §3 (E02 §5–7; C05 §5) | VR | P0-06, P4-03 |
| ALG-C06 | Seismic capacity actions | All | §2 ETD-12; §3 (E02 §8) | PD (PD-4) | P4-03 |
| ALG-C07 | Permanent actions, fill, groundwater | All | §2 ETD-02; §4 (E04 §3) | IR | P2-01 |
| ALG-C08 | Analysis routing / applicability gate | All | §1 Rigidity; §4 (E03, C01) | VR | P4-02 |
| ALG-C09 | Rigid full-contact pressure | All | §2 ETD-03; §4 (E04 §4) | IR | P2-02 |
| ALG-C10 | Rigid compression-only contact | F01, F02, F04 | §2 ETD-03; §4 (E04 §5) | IR | P2-02 |
| ALG-C11 | Net/gross pressure and allowable bearing screen | All | §4 (E04 §3) | IR-P | P2-02 |
| ALG-C12 | EC7 ULS bearing resistance | All | §4 (E04 §7) | PD (PD-2) | P2-02 |
| ALG-C13 | Sliding | All | §2 ETD-04; §4 (C06 §4) | IR-P | P2-02 |
| ALG-C14 | EQU overturning and uplift | All | §2 ETD-04 | IR-P | P2-02 |
| ALG-C15 | Soil spring stiffness (Simple/Recommended/Manual) and settlement | All | §4 (E04 §6; C06 §2–3) | IR-P (Recommended: VR) | P0-04, P2-02 |
| ALG-C16 | ETABS sandbox FEM (build, analyse, batch) | All | §2 ETD-14; §3 (C05); §4 (C06 §4) | VR | P0-03/04/07, P4-01 |
| ALG-C17 | FEM result integration and slab-design extraction | All with FEM | §2 ETD-14; §5 (E06 §2); §3 (C05 §3–4) | VR | P0-05, P4-04 |
| ALG-C18 | Analytical section demand by free body | All | §2 ETD-05/18; §5 (E06 §2); §7 (E08 §3) | IR | P2-03 |
| ALG-C19 | Effective depth and provided steel | All | §2 ETD-06; §5 (E06 §3) | IR | P2-03 |
| ALG-C20 | Flexure, minimum/maximum steel | All | §2 ETD-06; §5 (E06 §3) | IR-P | P2-03 |
| ALG-C21 | One-way shear without links | Slabs/pads | §2 ETD-07; §5 (E06 §4) | IR-P | P2-03 |
| ALG-C22 | Punching — full interior perimeters, concentric/uniaxial eccentric † | F01, F04–F06 | §5 (E05 §2–4, §7) | IR-P | P2-03 |
| ALG-C23 | Punching — clipped, edge, corner, biaxial, wall end, overlapping, step | F01–F06 | §5 (E05 §4); §7 (E08 §8) | VR | P3-xx |
| ALG-C24 | Punching — loaded face | F01–F06 | §1 Code; §5 (E05 §5; C02 §1) | PD (PD-1) | P2-03 |
| ALG-C25 | Punching reinforcement (links) | F01, F04–F06 | §2 ETD-09; §5 (E05 §5) | PD (PD-1) | P2-03 |
| ALG-C26 | Anchorage, laps, starters | All | §2 ETD-10; §5 (E06 §5) | IR-P | P2-04 |
| ALG-C27 | Local bearing | All | §5 (E06 §5) | IR-P | P2-03 |
| ALG-C28 | Interface shear | All | §2 ETD-10; §5 (E06 §5) | IR-P | P2-04 |
| ALG-C29 | Crack control | All | §2 ETD-11; §5 (E06 §5) | IR-P | P2-04 |
| ALG-C30 | Cover, spacing, bar detailing † | All | §2 ETD-11; FD-05 §8 | IR-P (PD-3 advisory) | P2-04 |
| ALG-C31 | Beam shear with links and torsion | F05, F06, F03 | §2 ETD-22; §5 (E06 §4) | VR | P3-05/06 |
| ALG-C32 | N–M strain compatibility | F04–F06 | §2 ETD-22 | IR | P2-03 |
| ALG-C33 | Strut-and-tie D-regions | F05, F04, X01 | §2 ETD-22; §7 (E09 §6) | VR | P3-05 |
| ALG-C34 | Candidate search, pruning and objective | All | §1 Optimization; §6 (C03) | IR-P | P5-01 |
| ALG-C35 | Grouping and layout overlap | All | §6 (E10 §5; C03 §7) | IR-P | P5-02 |
| ALG-C36 | Quantities and bar bending schedule | All | §2 ETD-11/16 | IR | P2-04, P6-02 |
| ALG-C37 | Verdict, status and invalidation logic | All | §1 Release; FD-05 §9 | IR | P1-02/03 |
| ALG-F01 | Isolated column footing | F01 | §7 annex A/B; §8 (C04 §2–3) | VR | P3-01 |
| ALG-F02 | Isolated rectangular wall footing | F02 | §7 annex C | VR | P3-02 |
| ALG-F03 | Continuous wall strip | F03 | §7 annex D; E08 §6–7 | VR | P3-03 |
| ALG-F04 | Rectangular combined footing | F04 | §7 annex E; E08 §3–4; §8 (C04 §4–5) | VR | P3-04 |
| ALG-F05 | Strap footing | F05 | §7 annex F; E09; §8 (C04 §6) | VR | P3-05 |
| ALG-F06 | Continuous column strip | F06 | §7 annex G; E08 §5, §7 | VR | P3-06 |
| ALG-X01 | Single-step thickness option | F01, F02 | §2 ETD-13; §5 (E07) | PD (method) | P3-01/02 |

† Profile values are pending controlled verification (FD-04 C02-01 BLOCKED).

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
- **Status.** IR.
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
- **Status.** IR-P.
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
- **Status.** IR.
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
- **Status.** IR.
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
- **Status.** VR (extraction in P0-06; method in P4-03).

### ALG-C06 Seismic capacity actions — PD (PD-4)

- **Sys.** All. **Spec** FD-03 §2 ETD-12, §3 (E02 §8).
- **Code.** FD-05 EQ01/EQ02/EQ03; EN 1998-1 §4.4.2.6, §5.8; EN 1998-5 (adoption pending).
- **Method when enabled.** EFd = EF,G + γRd·Ω·EF,E, applied to the seismic part only, with the applicable caps and exceptions. Ω = 1 and γRd = 1.4 is **not** a universal default.
- **V1 interim.** Imported capacity combinations only, with the engineer confirming provenance. Internal generation returns BLOCKED (PD-4).
- **Tests.** T16, C05-08, E02-T07.
- **Status.** PD.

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
- **Status.** IR.

---

## 5. Common algorithms B — routing, contact, geotechnical, FEM

### ALG-C08 Analysis routing / applicability gate — VR

- **Sys.** All. **Spec** FD-03 §1 Rigidity, §4 (E03 §1–4; C01 §1, §6); SRS-07 Rev 0.4.
- **Code.** None in the Eurocodes. Hetényi and ACI 336.2R are supplementary only.
- **Governing method.**
  1. **Analytical first for every system**, to size and rank.
  2. Analytical **final** eligibility only inside a **validated, system-specific** domain of geometry, stiffness, load and contact. Outside it, analytical preliminary sizing is followed by **mandatory ETABS FEM**.
  3. **F06 defaults to FEM** until its domain is validated.
  4. Partial contact needs a separately validated domain, or nonlinear FEM.
  5. Re-route after any change to geometry, material, soil or action. The user may force FEM but may never override a failed gate.
- **Screening variables (recorded, not acceptance criteria).**
  - Beam: λ = (ks·B/(4·η·Ec·I))^¼ with I = B·h³/12.
  - Plate: Dp = η·Ec·h³/[12(1 − νc²)], χx = L(ks/Dp)^¼, χy = B(ks/Dp)^¼.
  - χ must **not** be equated with λL (C01 §1).
  - Strip pre-screen λs < 1.75 with ≤ 20 % adjacent span/load irregularity (E03) is a screening input only.
- **Accept.** Validated domain from the C01 2-D calibration with holdouts, all within TOL-T08 and with no missed failure. Pressure, moment, shear, punching and settlement errors are evaluated separately (MDP P4-02).
- **Tests.** C01-01 (executed, beam only), C01-02 to C01-06, E03-T01 to T08, T20.
- **Supersedes.**
  - SRS-07 Rev 0.2 "F03–F06 require FEM".
  - FD-03 Rev 0.2 "no numerical cutoff" wording.
  - **ADV-01 Rev 0.1 provisional domain "λL ≤ 2, concentric ⇒ rigid"** — rejected. C01 §3 shows qmax/qavg up to 1.16 in concentric full contact, so a lower face moment is not evidence of conservative bearing.
- **Open.** The 2-D calibration (A03): plate domains for F01 and F02, wall ends, eccentric and uplift cases.
- **Status.** VR.
- **Practical consequence.** Until P4-02 closes, every system result that would be final requires FEM. This is the largest runtime driver; the C01 calibration should be scheduled early in Phase 4.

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
- **Status.** IR.

### ALG-C10 Rigid compression-only contact — IR

- **Sys.** F01, F02, F04 (analytical); seismic categories. **Spec** FD-03 §2 ETD-03, §4 (E04 §5); SRS-21.
- **Uniaxial closed form.** For L/6 < |e| < L/2: t = 3(L/2 − |e|), qmax = 2N/(B·t), contact fraction = t/L. If |e| ≥ L/2 there is no solution; reject.
- **Biaxial (governing).**
  - q = max(0, a + b·x + c·y).
  - Clip the plan polygon to the half-plane where a + b·x + c·y > 0.
  - Use exact polygon moments to solve ∫q = N, ∫x·q = Qx, ∫y·q = Qy by damped Newton. The Jacobian is ∫[1,x,y]ᵀ[1,x,y] dA over the active polygon, in scaled coordinates, with condition checks.
  - Never clip linear pressure without re-solving.
- **Applies.** Rigid base on uniform Winkler support; FEM only outside the C08 domain.
- **Accept.**
  - Residual within TOL-T04; no tensile contact.
  - Static SLS partial contact = FAIL.
  - Static ULS partial contact allowed only under the approved stability/bearing policy; otherwise BLOCKED.
  - Seismic partial contact allowed only within the engineer-confirmed minimum contact.
- **Tests.** T03, T04, E04-02, E04-03 (manufactured biaxial: N = 900 kN, X = Y = 675 kNm), V01, V07, C06-03.
- **Supersedes.** E04 §11 "0.1 % contact residual".
- **Open.** OD-1 (static ULS policy), OD-2 (seismic minimum contact).
- **Status.** IR (the algorithm); the acceptance limits are open decisions.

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
- **Status.** IR-P.

### ALG-C12 EC7 ULS bearing resistance — PD (PD-2)

- **Spec** FD-03 §4 (E04 §7). **Code** FD-05 GT01; EN 1997-1 §6.5.2, Annex D.
- **Method when enabled.** Effective area B′ = B − 2|eB|, L′ = L − 2|eL|, A′ = B′·L′; check Vd ≤ Rd with the PD-2 partial factors. The effective area is **never** used as the structural pressure distribution.
- **Interim.** BLOCKED. ALG-C11 governs bearing.
- **Tests.** None yet; FD-04 must add them after PD-2.
- **Status.** PD.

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
- **Status.** IR-P.

### ALG-C14 EQU overturning and uplift — IR-P

- **Spec** FD-03 §2 ETD-04. **Code** FD-05 AC01; EN 1990 §6.4.2.
- **Method.** Ed,dst ≤ Ed,stb on the EQU combinations from ALG-C04; buoyancy Vdst ≤ Gstb + Rd. No arbitrary factor of safety.
- **Tests.** T15, I05.
- **Status.** IR-P.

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
- **Status.** IR-P / VR.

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
- **Status.** VR (Phase 0 feasibility).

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
- **Status.** VR.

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
- **Status.** IR.

### ALG-C19 Effective depth and provided steel — IR

- **Spec** FD-03 §2 ETD-06, §5 (E06 §3).
- **Method.**
  - d1 = h − c − φ1/2 and d2 = h − c − φ1 − φ2/2 (layer order editable; mirrored for top steel).
  - Provided As = (π·φ²/4)·(1000/s), then finite bar counts within the edge cover.
  - Punching uses d = (dx + dy)/2 from the actual bar centroids.
- **Accept.** E06 fixture d = 432/416 mm; C04 fixture d = 530/510 mm; within TOL-T10.
- **Tests.** T11, E06-01/02, C04-01.
- **Status.** IR.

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
- **Status.** IR-P.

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
- **Status.** IR-P.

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
- **Open.** Footing-specific P09 values; reduced-moment convention (OD-4).
- **Status.** IR-P.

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
- **Status.** VR.

### ALG-C24 Punching — loaded face — PD (PD-1)

- **Spec** FD-03 §1 Code, §5 (E05 §5); C02 §1. **Code** FD-05 P10, RC07; EN 1992-1-1 §6.4.5(3).
- **Method.** vEd,face = β·VEd/(u0·d), with no relief and **no 2d/a enhancement**; vRd,max = cface·ν·fcd.
- **Interim.** cface = 0.4, screening only (P10, SRS-27). C30/37 gives 3.5904 MPa (0.4) vs 4.488 MPa (0.5). The final face verdict is BLOCKED until PD-1 and C02-01.
- **Accept.** Screening U ≤ 1. Fixtures: 4.0 MPa ⇒ U = 1.1141 (screening FAIL, C02-02); C04 F01 face U = 0.6026.
- **Tests.** C02-02, C02-03, P02, T09.
- **Supersedes.** E01 §4.3 "0.5νfcd text-confirmed"; E05's local use of 0.4 (now uniform).
- **Status.** PD (screening implementable).

### ALG-C25 Punching reinforcement — PD (PD-1)

- **Spec** FD-03 §2 ETD-09, §5 (E05 §5). **Code** FD-05 P11, RC07; EN 1992-1-1 Eq. 6.52, §9.4.3.
- **Method when enabled.** vRd,cs = 0.75·vRd,c + 1.5·(d/sr)·Asw·fywd,ef·sinα/(u·d), with fywd,ef = min(250 + 0.25d, fywd). Add the kmax limit (P11 candidate 1.5), outer perimeter, spacing and anchorage.
- **Interim.** The feature is kept (SRS-01) and links remain in the library, but **acceptance is BLOCKED**. A thicker uniform candidate is always generated first.
- **Tests.** T13, P07.
- **Status.** PD.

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
- **Open.** Seismic anchorage (PD-4); starter data are required inputs (C04 §3: NOT VERIFIED without them).
- **Status.** IR-P.

### ALG-C27 Local bearing — IR-P

- **Code.** FD-05 RC10; EN 1992-1-1 §6.7.
- **Method.** FRdu = Ac0·fcd·√(Ac1/Ac0) ≤ 3·Ac0·fcd, with an admissible Ac1 within the depth. Check splitting reinforcement where required.
- **Accept.** NEd ≤ FRdu. C04 fixture: 6120 kN > 2700 kN without enhancement.
- **Tests.** E06-07, C04-01, I09.
- **Status.** IR-P.

### ALG-C28 Interface shear — IR-P

- **Code.** FD-05 RC09; EN 1992-1-1 §6.2.5.
- **Method.** vRdi = c·fctd + μ·σn + ρ·fyd·(μ·sinα + cosα) ≤ 0.5·ν·fcd. The roughness class is an input; there are no default friction values.
- **Applies.** At a construction joint or where seismic transfer requires it.
- **Tests.** T14, I09.
- **Status.** IR-P.

### ALG-C29 Crack control — IR-P

- **Code.** FD-05 RC11; EN 1992-1-1 §7.3.
- **Governing method.**
  - wk = sr,max·(εsm − εcm), with sr,max = k3·c + k1·k2·k4·φ/ρp,eff.
  - Service steel stress comes from cracked-section equilibrium (C04 fixture: σs = 151.1 MPa at d = 530 mm).
  - Minimum crack steel: As,min·σs = kc·k·fct,eff·Act.
- **Alternative.** The simplified bar diameter/spacing tables (§7.3.3) where their conditions are met.
- **Inputs.** Exposure wmax (no universal 0.3 mm), SLS combination, load duration.
- **Tests.** T14, E06-08.
- **Status.** IR-P (crack width stays NOT VERIFIED without exposure data, per C04).

### ALG-C30 Cover, spacing and bar detailing — IR-P (PD-3 advisory)

- **Spec** FD-03 §2 ETD-11; FD-05 §8; SRS-05/10. **Code** FD-05 RC02, RC12.
- **Governing (approved defaults).**
  - Nominal cover 60 mm, editable.
  - Bars Ø12–32, uniform diameter per direction.
  - Spacing 100–250 mm in 50 mm steps.
  - Clear spacing ≥ max(φ, dg + 5 mm, 20 mm).
- **Advisory (PD-3).** cnom = cmin,dur + Δcdev per §4.4.1, including the cast-against-ground minimum. It is shown as a warning only and never changes the cover automatically.
- **Tests.** T28 (detailing output), T29, I09.
- **Status.** IR-P.

### ALG-C31 Beam shear with links and torsion — VR

- **Sys.** F05 strap; F06 and F03 beam behaviour. **Spec** FD-03 §2 ETD-22, §5 (E06 §4). **Code** FD-05 RC04, RC05.
- **Method.**
  - Shear: VRd,s = (Asw/s)·z·fywd·cotθ and VRd,max = αcw·bw·z·ν1·fcd/(cotθ + tanθ).
  - Torsion: TRd,s = 2·Ak·(Asw/s)·fywd·cotθ and ΣAsl = TEd·uk·cotθ/(2·Ak·fyd).
  - Interaction: TEd/TRd,max + VEd/VRd,max ≤ 1.
- **Tests.** T38, E06-06, 09-07.
- **Open.** Independent strap benchmark.
- **Status.** VR.

### ALG-C32 N–M strain compatibility — IR

- **Spec** FD-03 §2 ETD-22.
- **Method.** ε(y) = ε0 + κ·y, with the profile's concrete and steel laws; solve ΣF = N and ΣM = M by Newton. Biaxial cases use two curvatures.
- **Accept.** Agrees with ALG-C20 for pure bending within TOL-T02.
- **Tests.** T11, T38.
- **Status.** IR.

### ALG-C33 Strut-and-tie D-regions — VR

- **Sys.** F05 strap–pad junctions; deep F04 regions; X01 steps. **Code** FD-05 RC08; EN 1992-1-1 §6.5.
- **Method.** A standard-topology truss with strut and node limits and tie anchorage.
- **Interim.** NOT VERIFIED until the standard topologies are benchmarked.
- **Tests.** T38, 09-09.
- **Status.** VR.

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
- **Status.** IR-P.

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
- **Status.** IR-P.

### ALG-C36 Quantities and bar bending schedule — IR

- **Spec** FD-03 §2 ETD-11/16; SRS-10/12/13.
- **Method.** Exact concrete volume (including steps); formwork area; centreline cutting lengths with the profile bend allowances; counts within cover; mass = length × 0.00617·φ² kg/m.
- **Accept.** TOL-T10; counts exact.
- **Tests.** T28, T29, T45, I12.
- **Status.** IR.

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
- **Status.** IR.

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
- **Open.** C08 domain (FEM mandatory for final until P4-02); PD-1; starter and geotechnical inputs.
- **Status.** VR.

### ALG-F02 Isolated rectangular wall footing — VR

- **Spec** FD-03 §7 annex (03C); MDP P3-02.
- **Method.**
  - Wall mesh reactions are summed per C03, keeping the distribution. **End concentrations are never spread uniformly.**
  - Transverse design per metre as in F01.
  - Longitudinal bending is checked separately from the resultant and end reactions; transverse results never imply longitudinal steel.
  - Wall ends use C23.
- **Route.** C08 (C01-03 wall domain pending); nonuniform actions go to FEM.
- **Fixture.** V02 (72.25 kNm/m). Add an unequal-wall-end fixture.
- **Tests.** T17, T37, V02, C01-03, I08.
- **Status.** VR.

### ALG-F03 Continuous wall strip — VR

- **Spec** FD-03 §7 annex (03D), E08 §6–7; SRS-07/26; MDP P3-03.
- **Route.** Analytical preliminary; final route per C08. FEM is required outside the validated domain and for longitudinal variation, openings, ends, piers or soil zones.
- **Method.**
  - Transverse: p = n/B, l = (B − c)/2, m = p·l²/2, v = p·max(l − d, 0).
  - Longitudinal effects from FEM cuts (C17).
  - The beam-on-Winkler solution EI·w'''' + ks·B·w = p is a baseline only.
- **Fixtures.** V03 (90 kN/m at d); E08 (48 kNm/m, 45 kN/m).
- **Tests.** T37, E08-03/05/06/07.
- **Status.** VR.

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
- **Status.** VR.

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
- **Status.** VR.

### ALG-F06 Continuous column strip — VR

- **Spec** FD-03 §7 annex (03G), E08 §5, §7; SRS-07; MDP P3-06.
- **Route.** Analytical preliminary; **FEM by default** until a domain is validated (SRS-07).
- **Method.** C18 longitudinal with three or more aligned supports and footprint tractions; transverse cuts at faces; C22/C23 punching at each support.
- **Fixtures.**
  - E08 400/800/400 kN: M(4) = 400 kNm.
  - E08 600/400/600 kN: M(3) = M(5) = −300 kNm, M(4) = −200 kNm (hogging).
  - V06: 225 kNm at the supports. Being equal-load, it does not test hogging.
- **Tests.** T36, V06, E08-02/05/06/07.
- **Status.** VR.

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
- **Status.** PD.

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

---

## 10. Pending decisions, uncertainties and recommendations

### 10.1 Product Owner decisions (not assumed approved)

| ID | Decision | Affected ALG | Interim behaviour | Needed by |
| --- | --- | --- | --- | --- |
| PD-1 | Punching resistance changes, face coefficient and links | C22, C24, C25 | 0.4 screening; face final and links BLOCKED | Before P2-03 acceptance |
| PD-2 | EC7 Design Approach and partial factors | C12; factors in C13, C14 | C12 BLOCKED; C11 SLS screen | Before P2-02 acceptance |
| PD-3 | Concrete cover method | C30 | 60 mm editable; §4.4.1 advisory | Before P2-04 acceptance |
| PD-4 | Supplementary seismic standards (EN 1998-5 adoption) | C06; EC8-5 checks; C26 seismic anchorage | Imported capacity actions only | Before P4-03 acceptance |

### 10.2 Open engineering decisions

| ID | Item | ALG | Recommendation |
| --- | --- | --- | --- |
| OD-1 | Static ULS partial-contact policy | C10 | Require full contact unless the engineer approves a stability/bearing basis |
| OD-2 | Seismic minimum contact fraction | C10 | Engineer input per project; no default |
| OD-3 | F01/F02 analytical domains | C08 | Close via C01-02 to C01-05 (A03) before trusting analytical finals |
| OD-4 | Reduced vs unreduced MEd in Eq. 6.51 | C22 | Unreduced (conservative) until decided |
| OD-5 | Preference ratio r and default value | C34 | Calibrate on representative projects (A08) |
| OD-6 | Grouping metric and cap | C35 | ΔJ against the original baseline, provisional 10 % |
| OD-7 | Strap non-bearing assumption and void detail | F05 | Keep as the default; show on drawings |
| OD-8 | Geotechnical net-pressure convention | C11 | Per project; BLOCKED if undefined |

### 10.3 Defects found in the Rev 0.4 document set

1. **FD-04 §1** says "C02 governs numerical tolerances", which contradicts FD-05 §10 and MDP §9. Amend it to "FD-04 VVS-02 governs; C02 is the source record".
2. **FD-03 §1** still says "FD-04 and FD-05 Rev 0.4 *will* govern… until issued, C02 is the working register". Update it now that both are issued.
3. **FD-04 T34** still carries the 600/900 and 500/1000 strap seeds; mark them superseded by V05/C04. **T09** still reads as a single demand point; reference ALG-C22 search acceptance.
4. **FD-04 V06** uses equal loads (zero hogging). Add the E08 600/400/600 fixture as V06b.
5. **FD-03 §2** retains ETD-08 ("no universal β") and ETD-15 ("prioritise steel"). These are overridden by §1 only implicitly; add explicit "superseded by" markers.
6. **FD-03 §7** strap annex retains the E09 480 kNm sizing text; add a C04 §6 pointer.
7. **FD-01 Rev 0.4** exists as two identical files (`-Rev04.docx`, `-Rev04-1.docx`). Keep one.
8. **The docs repository name ends with a full stop** (`ksd-foundation-docs.`), which breaks most links. Rename it to `ksd-foundation-docs`.
9. **EC7 ULS bearing has no FD-04 test.** Add placeholders now, to be activated after PD-2.

### 10.4 Validation priority (does not delay Phase 0)

1. **P0-01 to P0-07** live capability matrix (A04). Feeds C03, C05, C15, C16 and C17.
2. **C02-01** controlled Ethiopian texts (A02). Unblocks PD-1 evidence and every IR-P item.
3. **C01-02 to C01-05** 2-D rigidity calibration (A03). The largest runtime lever: until it closes, every final result needs FEM.
4. **C04-01 to C04-06** independent F01/F04 complete designs (A07).
5. **C23 benchmarks** for clipped and overlapping punching, needed early in P3-04 because F04 often triggers them.
6. **C05-07/08** modal extraction and nonlinear seismic coverage (A06).
7. **A05** rectangular impedance for the Recommended soil mode.

### 10.5 What the development team can start now

| Phase | Work |
| --- | --- |
| P0-01 to P0-07 | Unaffected by any open item |
| P1 | C01, C02 (profile engine with provenance and nulls), C37, typed units, tolerance namespace |
| P2 | C03, C04, C07, C09, C10, C18, C19, C32, C36 (IR); the IR-P items with PROVISIONAL labels |
| Not yet | C06, C12, C24 final verdict, C25 and X01 acceptance; VR items beyond their data contracts and flags |

---

## 11. Corrective research document fingerprints

| Document | SHA-256 (first 16) |
| --- | --- |
| C01 Rigidity Calibration | 58d7e16829956866 |
| C02 Code Verification | 4a158b374973d5c0 |
| C03 Optimization | 43311a6e6b6009a1 |
| C04 Worked Designs | 386b186d4c51bd5c |
| C05 Batch FEM RSA | 88430b988ec1ed80 |
| C06 Soil Spring Modeling | 8a1f328835230f0b |

**Verification note.** I spot-checked the numerical fixtures quoted here against E/C-series arithmetic during the reviews of 30 November and today. No plugin, ETABS or controlled-code test was executed. Every implementation test remains NOT RUN, and every controlled-code item remains BLOCKED. This register is a review draft for PM and independent-engineer sign-off; it is not an approval.
