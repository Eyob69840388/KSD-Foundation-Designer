# ADV-01 Rev 0.3 — Decision Addendum A1 and Controlled Decision Register

**KSD Foundation Designer · ENG-01 · Addendum A1 · 1 December 2026**

- **Base document:** ADV-01 Rev 0.3. It remains the **conditional working reference** and is not rewritten. Where this addendum conflicts with Rev 0.3, the addendum governs.
- **Authority:** Product Owner decisions, communicated by the Project Manager on 1 December 2026 (`prompts/ENG-01-PO-Approval.md`).
- **Branch:** `claude/setup`. Not merged into `main`. The controlled Rev 0.4 specifications are not modified.

**No claim.** This addendum does **not** state that controlled code verification, FEM calibration or engineering acceptance has been completed. None has.

---

## 1. Status vocabulary

Each decision is tracked in three independent columns.

| Column | Values |
| --- | --- |
| **Policy** | APPROVED (by the Product Owner) |
| **Technical verification** | PENDING, IN PROGRESS or VERIFIED (controlled evidence signed) |
| **Validation** | NOT STARTED, IN PROGRESS or COMPLETED (executed tests or calibration with signed review) |

An approved policy is applied **only through** its verification and validation gates. Approval does not convert any screening result into a final PASS.

---

## 2. Controlled decision register

| ID | Decision (approved wording, condensed) | Policy | Technical verification | Validation |
| --- | --- | --- | --- | --- |
| DR-01 (PD-1) | Maximum punching resistance at the loaded face: adopt **0.5νfcd** following controlled code verification. Keep **0.4νfcd as an optional conservative restriction**. Until verification, the provisional screening status stays. | APPROVED | PENDING: controlled CES 149 / ES EN 1992-1-1 text and NA status (C02-01, BLOCKED) | NOT STARTED |
| DR-02 (PD-2) | Support EC7 **DA1, DA2 and DA3**. The engineer must confirm the selected approach. No nationally approved DA is assumed. | APPROVED | PENDING: partial-factor sets from controlled CES 158 | NOT STARTED |
| DR-03 (PD-3) | Keep the **editable 60 mm** project default. **Enforce** the applicable casting-condition, durability, bond and minimum-cover requirements. | APPROVED | PENDING: controlled CES 149 §4.4 values and NA | NOT STARTED |
| DR-04 (PD-4) | **Investigate CES 160-5:2023** before adopting EN 1998-5 as a supplementary reference. Keep structural seismic capacity design (EN 1998-1) separate from seismic geotechnical verification. | APPROVED | PENDING: obtain and review CES 160-5:2023 (scope, edition basis, clauses) | NOT STARTED |
| DR-05 (OD-9) | Bearing pressure uses the **maximum representative soil pressure** by default. Average pressure is allowed only when justified by the geotechnical report or confirmed by the responsible engineer. Exclude unjustified mesh-dependent numerical peaks. Establish a physically meaningful pressure-evaluation method during calibration. **1.16 is not a universal correction factor.** | APPROVED | PENDING: pressure-evaluation method (EC-1B / EC-1D) | NOT STARTED |
| DR-06 (EC-1) | Early rigidity calibration is approved, **subject to P0-03 and P0-04 acceptance**. It runs progressively through EC-1A to EC-1F, with F01 and F02 first. The ~750-run matrix is **not** executed before pilot acceptance. | APPROVED (conditional) | PENDING: P0-03 and P0-04 acceptance | NOT STARTED |
| DR-07 (CR) | The correction process for CR-01 to CR-09 is approved, **subject to individual technical verification and traceability**. This is not blanket approval. | APPROVED (process only) | Each CR PENDING individually | — |

---

## 3. Implementation effect and mapping

### DR-01 — Punching face resistance

- **Algorithms:** C24 (governing), C22 (system punching verdict), C25 (links — not covered by DR-01; still blocked pending controlled verification of the kmax and link provisions).
- **Implementation:**
  - Profile parameter P10 `cface` takes a code value (0.5, active only when CONTROLLED VERIFIED) plus a project option "conservative restriction 0.4". The option is selectable, recorded and hashed into results.
  - Until P10 is verified, the check runs as **screening** and the final face verdict stays BLOCKED (C02-01).
  - When the restriction is selected, results show both utilisations, and the restricted one governs.
- **Requirements:** SRS-26, SRS-27. **FD-05:** P10, RC07.
- **Tests:** C02-01, C02-02 (4.488 / 3.5904 MPa), C02-03, P02, T09. *New test proposed:* the restriction toggle changes the governing utilisation and the trace.
- **Sessions:** P1-02 (profile option), P2-03 (check), FD-04 gate G1.
- **Readiness change:** C24 moves from PD to **IR-P** (screening implementable; final verdict blocked by C02-01). C25 stays PD, now for a verification reason rather than a pending decision.

### DR-02 — EC7 Design Approach

- **Algorithms:** C12 (ULS bearing), C13 (sliding factors), C10 (static ULS partial-contact bearing condition), C38 (later, seismic).
- **Implementation:**
  - DA1 (both combinations), DA2 and DA3 are implemented as profile factor sets (actions / materials / resistances).
  - The project setting has **no default**: the engineer must select and confirm the DA, recorded with name, date and reason. Without confirmation, C12 returns NOT VERIFIED.
  - Factor values are PROVISIONAL until CES 158 is verified.
  - An engineer-entered design bearing resistance from the geotechnical report stays an accepted alternative, with provenance.
- **Requirements:** SRS-05, SRS-06, SRS-26. **FD-05:** GT01–GT03.
- **Tests:** none exist in FD-04. CR-09 placeholders are to be activated as new tests: a DA1/DA2/DA3 effective-area fixture, a missing-confirmation case, and a partial-contact ULS case.
- **Sessions:** P1-02 (profile factor sets), P2-02.
- **Readiness change:** C12 moves from PD to **IR-P**.

### DR-03 — Concrete cover

- **Algorithms:** C30 (governing), with C19, C26 and C29 affected through d, bond and crack width.
- **Implementation:**
  - The 60 mm default stays editable.
  - The **required cover is computed and enforced**: cnom = cmin + Δcdev, with cmin = max(cmin,b, cmin,dur + Δcdur,γ − Δcdur,st − Δcdur,add, 10 mm). Casting-condition minimums for concrete cast against prepared ground or directly against soil come from the profile.
  - If the entered cover is less than the required cover, the cover check FAILS and the design cannot pass. This replaces Rev 0.3's "advisory only".
  - All values are PROVISIONAL until CES 149 §4.4 and the NA are verified.
- **Requirements:** SRS-05, SRS-10. **FD-05:** RC02, §8.
- **Tests:** T28, T29, I09. *New tests proposed:* entered cover below the required cover gives FAIL; the cast-against-soil case.
- **Sessions:** P1-02, P2-04.
- **Readiness:** C30 stays IR-P, now with "enforced".

### DR-04 — Seismic geotechnical standards

- **Algorithms:** C38 (governing); C06 and C26 confirmed separate (EN 1998-1).
- **Implementation:**
  - C38 stays BLOCKED until the CES 160-5:2023 investigation is complete. EN 1998-5 may become a *supplementary* reference only after that investigation and a further approval.
  - Seismic combinations keep running through C09–C11, C13 and C14, labelled "seismic geotechnical verification not performed".
- **Requirements:** SRS-06, SRS-19, SRS-27. **FD-05:** EQ03.
- **Tests:** none yet; define them after the investigation.
- **Sessions:** P4-03, plus a document-control task to obtain CES 160-5:2023.
- **Readiness:** C38 stays PD (verification).

### DR-05 — Bearing pressure basis

- **Algorithms:** C11 (governing check), C08 (domain acceptance metric), C17 (FEM pressure extraction), C09 and C10 (analytical pressure).
- **Implementation:**
  - **Default basis:** the maximum representative contact pressure. For rigid analytical solutions this is the maximum corner/edge pressure from C09/C10. For FEM it is the representative pressure defined by the EC-1 method.
  - **Average pressure** is a recorded override, requiring a citation of the geotechnical report or engineer confirmation.
  - Unjustified **mesh-dependent peaks are excluded** through the evaluation method, never through ad-hoc averaging.
  - **No universal factor** (1.16 or otherwise). Any analytical-to-representative pressure relationship must come from EC-1, as a function of the sampled variables within an approved domain.
- **Requirements:** SRS-05, SRS-07, SRS-24. **FD-05:** GT01.
- **Tests:** C01-02 to C01-05; EC-1 pressure metric (Rev 0.3 §12.4, now governed by DR-05). *New test proposed:* an average-pressure override without provenance is rejected.
- **Sessions:** EC-1B/EC-1D (method), P2-02 (check), P4-04.
- **Supersedes:** Rev 0.3 OD-9 options and §12.4 "per OD-9" wording.

### DR-06 — Early rigidity calibration EC-1

- **Algorithms:** C08 (domains), F01 and F02 first, then F03–F06; C16 and C17 as tooling.
- **Requirements:** SRS-07, SRS-22, SRS-24. **Tests:** C01-02 to C01-06, prerequisites P0-03/P0-04.
- **Sessions:** EC-1A to EC-1F (§4).
- **Supersedes:** Rev 0.3 §12.2–12.5. The full matrix is now subject to EC-1A to EC-1C outcomes; the 198 + 52 cases and ~750 runs are planning estimates only.

### DR-07 — Documentation correction process

- **Rule:** each of CR-01 to CR-09 is verified individually (technical check plus a trace to its source evidence) before it is issued by the document owner in the next controlled revision.
- **Current status:** all CRs PENDING. None applied. No Rev 0.4 file modified.

### Updated readiness counts

| | IR | IR-P | VR | PD | Total |
| --- | --- | --- | --- | --- | --- |
| Rev 0.3 | 10 | 17 | 13 | 5 | 45 |
| Rev 0.3 + A1 | 10 | 19 | 13 | 3 | 45 |

The changes are C12 and C24 moving from PD to IR-P. C25, C38 and X01 remain PD for verification or method reasons, not pending Product Owner decisions.

---

## 4. Updated development schedule (staged EC-1)

There are no calendar dates, per MDP §11: the schedule is set after Phase 0 measurements. EC-1 runs parallel to P1/P2 and does not interfere with P0-01.

| Stage | Entry condition | Content | Exit / acceptance gate |
| --- | --- | --- | --- |
| P0-01 to P0-07 | — | Unchanged (MDP §3) | Gate P0 |
| **EC-1A Pilot** | P0-03 **and** P0-04 accepted on at least one ETABS version | 12–20 representative cases: F01 concentric square and rectangular, F01 mild eccentricity, F02 short and long walls; 3 mesh levels each | Runs complete with evidence (hashes, logs, raw results) |
| **EC-1B Verify** | EC-1A complete | Equilibrium (TOL-T06), mesh convergence (TOL-T07), extraction repeatability, cut-integration vs independent oracle, **draft DR-05 pressure-evaluation method** | All pilot cases meet numerical gates, or failures are explained; method draft reviewed |
| **EC-1C Measure** | EC-1B accepted | Measured build, analyse and extract time per run; separate vs batch (if P0-07 passed); resource use | Decision on the matrix size and runtime plan |
| **EC-1D Full matrix** | EC-1C decision by PM | Refined stratified matrix (planning estimate 198 training cases, revised by EC-1C); F01 then F02; pressure method finalised | Training results with domain proposals |
| **EC-1E Holdout** | EC-1D complete | Independent holdout cases (planning estimate 52), at least 25 % near the boundaries; independent reviewer | Zero verdict changes; no ratio below 0.95 after any calibrated multiplier |
| **EC-1F Review** | EC-1E passed | Engineering review and sign-off of the F01/F02 domain records (versioned profile data) | Approved domains enable analytical-final in C08 |
| P1-01 to P2-04 | Per MDP | Implementation proceeds; IR-P items labelled PROVISIONAL | Gates P1/P2 |
| P3-01 / P3-02 (F01/F02) | Per MDP | Module implementation | Final verdicts need FEM **unless** EC-1F approved a domain |
| P3-03 to P3-06, P4 | Per MDP | F03–F06 and batch FEM; later EC-1 extension to strips | Gate P4 |

If P0-03 or P0-04 fails or is blocked, EC-1 does not start and C08 stays FEM-mandatory. No other schedule item changes.

---

## 5. Remaining unresolved decisions and validation requirements

### Open engineering decisions (not approved; recommendations stand as in Rev 0.3)

| ID | Item | Owner (proposed) | Needed by |
| --- | --- | --- | --- |
| OD-2 | Seismic minimum contact limits | Engineer, per project | Seismic partial-contact acceptance |
| OD-3 | F01/F02 (then F03–F06) analytical domains | EC-1F reviewers | P3-01/P3-02 analytical-final |
| OD-4 | Reduced vs unreduced MEd in Eq. 6.51 | Engineering lead | P2-03 |
| OD-5 | Balanced-objective ratio r | Optimisation lead (A08) | P5-02 |
| OD-6 | Grouping metric and cap | Optimisation lead (A08) | P5-02 |
| OD-7 | Strap non-bearing assumption | Engineer | P3-05 |
| OD-8 | Geotechnical net-pressure convention | Engineer, per project | P2-02 |

### Technical verification and validation still required

| Item | Evidence needed | Blocks |
| --- | --- | --- |
| C02-01 | Controlled CES 141/142/149/158/159/160 texts and NA status, signed | All IR-P finals; DR-01 0.5 activation; DR-02 and DR-03 values |
| CES 160-5:2023 | Investigation (DR-04) | C38 |
| P0-01 to P0-07 | Live capability matrix (A04) | C03, C05, C15, C16, C17; EC-1 start |
| EC-1A to EC-1F | Staged calibration and DR-05 method | C08 domains; F01/F02 analytical-final |
| C04-01 to C04-06 | Independent complete F01/F04 designs (A07) | F01/F04 acceptance |
| C23 benchmarks | Clipped, edge and overlapping punching | F02 wall ends; F04–F06 acceptance |
| C05-07/08 | Modal extraction; nonlinear seismic coverage (A06) | C05 final |
| A05 | Rectangular impedance verification | C15 Recommended mode |
| Links | kmax and link provisions, controlled | C25 |
| X01 | Validated variable-depth method | Stepped acceptance |
| CR-01 to CR-09 | Individual verification (DR-07) | Next controlled FD revision |

Each item stays tracked in its development session. Nothing above is completed.
