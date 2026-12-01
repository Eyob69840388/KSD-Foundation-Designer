# ADV-01 Governing Engineering Algorithm Register

Dec 1, 2026 · @eyb

## Summary for the Project Manager

The register defines 43 governing algorithms: 36 common and 7 foundation-specific (F01–F06 plus the stepped option). Each has one governing method and, where legitimate, a named alternative with its applicability conditions.

**Readiness.** 10 algorithms are implementation-ready (IR). 16 can be coded now, with parameters marked provisional in FD-05 (IR-P). 12 need engineering validation before their results may return PASS (VR). 5 stay disabled until a Product Owner decision or a validated method exists (PD). The status codes are defined in the next section.

**Phase 0 is not blocked.** The feasibility work needs ALG-C01, C03, C04, the data-extraction part of C05, and the ETABS sandbox part of C16. All are IR or IR-P. Every open item below affects later modules only.

**Pending Product Owner decisions.** I have not treated any of these as approved:

- **PD-1 Punching resistance.** vRd,max = 0.4νfcd (E05) vs 0.5νfcd (E01), and any other proposed punching changes. Interim: 0.4 screening, approval blocked.
- **PD-2 EC7 Design Approach.** The EC7 ULS bearing check stays disabled. SLS net allowable screening (SRS-05) governs V1.
- **PD-3 Concrete cover.** The approved default of 60 mm, editable, stays. The proposed derivation by EN 1992-1-1 §4.4 is implemented as an advisory check only.
- **PD-4 Supplementary seismic standards** (EN 1998-5 adoption). Seismic geotechnical checks and internal capacity-action generation stay disabled. Imported capacity actions are allowed with engineer confirmation.

**Contradictions resolved.** The resolution log (section 9) settles 17 historical conflicts. The main ones:

- Mandatory FEM for F03–F06 (SRS-07) is kept for final verification. Analytical methods are used for sizing and as an independent baseline.
- Unsigned RSA is no longer simply rejected. E02 covariance reconstruction governs.
- Eq. 6.51 replaces the "no universal β / blocked" wording for eccentric punching.
- Every local tolerance is replaced by a reference to FD-04 Rev 0.4 tolerance classes.

**Source gaps – action needed.** FD-03, FD-04 and FD-05 Rev 0.4, C01–C06 and the CES standard texts were not supplied to me. The register is built from FD-01–04 Rev 0.2, FD-03A–G Rev 0.3 and E01–E11. Clause numbers use first-generation EN numbering, as all sources do. Rev 0.4 section numbers and FD-04 Rev 0.4 test IDs must be mapped when those files are provided. Each entry names the Rev 0.2 / E-memo source, so the mapping is mechanical. If C01–C06 contain decisions that differ from E01–E11, the entries marked † in the index need re-checking.

## Register conventions

Developers implement exactly the governing method in each entry. An alternative may be used only where its applicability conditions are met and the trace records which method ran.

### Source precedence

1. Product Owner decisions and approved requirements (FD-01 SRS, D01–D02).
2. FD-05 code profile values, once checked against the controlled CES text.
3. This register (ADV-01). It governs over FD-03 Rev 0.2, FD-03A–G Rev 0.3 and the E-memos where they conflict, until it is merged into FD-03 Rev 0.4.
4. E01–E11 as the technical basis and the source of fixtures.
5. FD-04 Rev 0.4 as the sole authority for numerical tolerances. No algorithm states its own tolerance.

### Status codes

| Code | Meaning | What the developer may do |
| --- | --- | --- |
| IR | Implementation-ready | Implement and test now; results may PASS once tests pass |
| IR-P | Ready, with provisional parameters | Implement now; read the flagged FD-05 parameters; results show PROVISIONAL until FD-05 is approved |
| VR | Validation required | Implement behind a feature flag; results return NOT VERIFIED until the named validation passes |
| PD | Pending decision or method | Do not implement the check logic; return BLOCKED with the decision ID. Data contracts may be built. |

### Tolerance classes

Algorithms cite these class IDs only. The values shown are the E11 proposals; FD-04 Rev 0.4 holds the governing values.

| Class | Use | E11 proposal |
| --- | --- | --- |
| TOL-ARITH | Exact arithmetic and unit fixtures | rel 1e−6, absolute floor per quantity |
| TOL-CODE | Independent code calculations | 0.1%; same verdict |
| TOL-LOAD | Load transfer | 0.1% live; 1e−6 synthetic |
| TOL-CONTACT | Rigid contact residual | scaled residual ≤ 1e−6 |
| TOL-FEM-EQ | FEM equilibrium | 1e−4 linear; 1e−3 nonlinear |
| TOL-MESH | Mesh convergence | ≤ 2% change over two refinements |
| TOL-AF | Analytical vs FEM | 5%; no missed failure |
| TOL-PUNCH | Punching search | ΔU ≤ 0.001; same verdict |
| TOL-GEOM | Geometry and export | ≤ 1 mm; exact counts |
| TOL-MODAL | Modal reconstruction vs ETABS | 0.5% (from E02; not yet in E11 – to add to FD-04) |

Two rules apply to every check: compare unrounded values, and never use a tolerance to turn a code FAIL into PASS.

### Entry format

Each entry lists, in this order: systems, governing specification, code clause, method and equations, inputs and units, applicability, sequence, acceptance, tests, superseded provisions, uncertainties and status.

All sources share the same base units: kN, m, kPa and kN/m³ for global quantities, and N, mm, MPa for section resistance. Clause numbers refer to first-generation EN 1992-1-1:2004, EN 1997-1:2004 and EN 1998-1:2004 as adopted in CES 149, 158 and 160 (2015), pending checks against the controlled text.

Test IDs come from FD-04 Rev 0.2 (Tnn), E11 (Vnn, Inn) and the memo fixtures (E02-Tnn, Pnn, E06-nn, E07-nn, E08-nn, 09-nn, Onn). They are to be remapped to FD-04 Rev 0.4 IDs.

## Register index

The index lists all 43 algorithms with their readiness. Ph0 marks those needed for Phase 0 feasibility. † marks entries to re-check against C01–C06.

| ID | Algorithm | Systems | Status | Phase |
| --- | --- | --- | --- | --- |
| ALG-C01 | Units, axes and sign conventions | All | IR | Ph0 |
| ALG-C02 | Code profile and material properties † | All | IR-P | 1 |
| ALG-C03 | Action import and transfer to base | All | IR | Ph0 |
| ALG-C04 | Combination classification and concurrency | All | IR | Ph0 |
| ALG-C05 | RSA concurrent scenarios † | All | VR | Ph0 (extraction) |
| ALG-C06 | Seismic capacity design actions | All | PD (PD-4) | 2 |
| ALG-C07 | Permanent actions, backfill and groundwater | All | IR | 1 |
| ALG-C08 | Analysis routing (rigidity gate) | All | VR | 1 |
| ALG-C09 | Rigid full-contact pressure | All | IR | 1 |
| ALG-C10 | Rigid compression-only contact | F01, F02, F04 | IR | 1 |
| ALG-C11 | Net pressure and allowable bearing screening | All | IR-P | 1 |
| ALG-C12 | EC7 ULS bearing resistance | All | PD (PD-2) | 2 |
| ALG-C13 | Sliding | All | IR-P | 1 |
| ALG-C14 | EQU overturning and uplift | All | IR-P | 1 |
| ALG-C15 | Subgrade modulus and settlement | All | IR-P | 1 |
| ALG-C16 | FEM plate on compression-only springs (ETABS) | All (F03–F06 mandatory) | VR | Ph0 (feasibility) |
| ALG-C17 | FEM result integration | All with FEM | VR | 1 |
| ALG-C18 | Analytical section demand by free body | All | IR | 1 |
| ALG-C19 | Effective depth and provided steel | All | IR | 1 |
| ALG-C20 | Flexure and minimum/maximum steel | All | IR-P | 1 |
| ALG-C21 | One-way shear without links | All | IR-P | 1 |
| ALG-C22 | Punching – interior, concentric or uniaxial eccentric † | F01, F04–F06 | IR-P | 1 |
| ALG-C23 | Punching – edge, corner, biaxial, wall end, overlapping | F01–F06 | VR | 2 |
| ALG-C24 | Punching – loaded face vRd,max † | F01–F06 | PD (PD-1) | 1 |
| ALG-C25 | Punching reinforcement | F01, F04–F06 | PD | 2 |
| ALG-C26 | Anchorage, laps and starter bars | All | IR-P | 1 |
| ALG-C27 | Local bearing under the column | All | IR-P | 1 |
| ALG-C28 | Interface shear at the joint | All | IR-P | 1 |
| ALG-C29 | Crack control | All | IR-P | 1 |
| ALG-C30 | Cover, spacing and bar detailing † | All | IR-P (PD-3 advisory) | 1 |
| ALG-C31 | Beam shear with links and torsion | F05, F06, F03 | VR | 2 |
| ALG-C32 | N–M strain compatibility | F05, F06, F04 | IR | 2 |
| ALG-C33 | Strut-and-tie D-regions | F05, F04, stepped | VR | 2 |
| ALG-C34 | Candidate search and objective | All | IR-P | 1 |
| ALG-C35 | Grouping and layout overlap | All | IR-P | 1 |
| ALG-C36 | Quantities and bar bending schedule | All | IR | 1 |
| ALG-F01 | Isolated column footing | F01 | IR-P | 1 |
| ALG-F02 | Isolated rectangular wall footing | F02 | VR | 1 |
| ALG-F03 | Continuous wall strip | F03 | VR | 2 |
| ALG-F04 | Rectangular combined footing | F04 | VR | 2 |
| ALG-F05 | Strap footing | F05 | VR | 2 |
| ALG-F06 | Continuous column strip | F06 | VR | 2 |
| ALG-X01 | Single-step thickness option | F01, F02 | PD | 3 |

Totals: 10 IR, 16 IR-P, 12 VR, 5 PD. Phase 1 corresponds to the F01/F02 release, Phase 2 to F03–F06, and Phase 3 to the stepped option.

## Common algorithms A – conventions, profile, actions

These seven algorithms feed every check. C01, C03 and C04 are needed for Phase 0.

### ALG-C01 Units, axes and sign conventions — IR, Ph0

- **Systems / spec:** All. ETD-02; E02 §3; E04 §2; FD-02 §2.
- **Clause:** none (project convention).
- **Method:** Global right-handed axes, +Z up. Local footing axes: origin at the plan centroid of the base, x along L, y along B, z up. The action on the foundation is the negative of the support reaction. N = −Fz > 0 for compression. First moments Qx = ∫x·q dA and Qy = ∫y·q dA are used in place of Mx/My in all contact work.
- **Units:** Internally kN, m, kPa, kN/m³. Section checks use N, mm, MPa. Convert only at the ETABS boundary, the section-check boundary and the report. Use typed quantities in code.
- **Sequence:** read the ETABS present units → convert → rotate with the verified T (Rg = T·Rl, Mg = T·Ml) → store canonical values.
- **Acceptance:** round-trip unit and rotation tests within TOL-ARITH.
- **Tests:** T06, T17, I03, E02-T01.
- **Supersedes:** the FD-02 §2 wording "kN/m for global" (read as kN and m).
- **Uncertainty:** none.

### ALG-C02 Code profile and material properties — IR-P †

- **Systems / spec:** All. FD-05; E01 §3–4.
- **Clause:** EN 1992-1-1 §3.1, 3.2, 2.4 (CES 149:2015).
- **Method:** fcd = αcc·fck/γc; fyd = fyk/γs; fctm = 0.30·fck^(2/3) for fck ≤ 50; fctk,0.05 = 0.7·fctm; fctd = αct·fctk,0.05/γc; ν = 0.6(1 − fck/250). Defaults: αcc = 0.85, αct = 0.85, γc = 1.50, γs = 1.15, S500, 25 kN/m³.
- **Applicability:** fck ≤ 50 MPa (the stress-block and fctm forms change above).
- **Sequence:** load a versioned profile (ETH-EC-2015) → tag each parameter with its source type (code, NA, project default) and status → hash the profile into every result.
- **Acceptance:** the E01 fcd table and S500 fyd = 434.78 MPa within TOL-ARITH.
- **Tests:** E01 material fixtures; T12.
- **Supersedes:** scattered constants in ETD-06/07/10. All coefficients are now profile keys.
- **Uncertainty:** the amendment status (AC:2010, A1:2014) of the Ethiopian edition; whether the edition is 2013 or 2015.

### ALG-C03 Action import and transfer to base — IR, Ph0

- **Systems / spec:** All. ETD-02, ETD-18; E02 §2–4; ARC-03.
- **Clause:** EN 1990 §6 (combinations are taken from the source model).
- **Method:** F = ΣFi; M\_O = Σ\[Mi + (ri − O) × Fi\], with O at the base reference plane. Keep the individual application points (needed for FEM and for walls). Read in bulk through DatabaseTables.GetTableForDisplayArray; Results.JointReact is the fallback.
- **Inputs:** joint and element IDs, coordinates, local axes, case, step type/number, six signed components, model hash, analysis state.
- **Applicability:** a single source model in a locked, analysed state. Selections must be complete.
- **Sequence:** snapshot settings → bulk read → restore settings in finally → normalise (C01) → map supports to systems → transfer to O → equilibrium gate.
- **Acceptance:** source hash unchanged; force and moment conservation within TOL-LOAD; missing, duplicate or non-finite rows give BLOCKED.
- **Tests:** T17, T19, I01, I02, I03, E02-T01, E02-T05, E02-T08, V01.
- **Supersedes:** none.
- **Uncertainty:** the ETABS 22 DatabaseTables keys and field names are to be confirmed in Phase 0.

### ALG-C04 Combination classification and concurrency — IR, Ph0

- **Systems / spec:** All. SRS-04; ETD-02; E02 §1.
- **Method:** Classify each selected combination as:
  - linear static / linear add → signed concurrent vector
  - nonlinear static or time history → same case and step at every support; no superposition
  - RSA (SRSS/CQC) → C05
  - envelope / ABS / range → expand into constituent admissible scenarios, or BLOCKED
- **Applicability:** combinations come from the source model; the plugin creates none (SRS-04). Category memberships (SLS, ULS, seismic, EQU) may overlap.
- **Acceptance:** independent maxima are never assembled into one vector; nested and negative factors are preserved.
- **Tests:** T18, T23, E02-T04.
- **Supersedes:** none.
- **Uncertainty:** none.

### ALG-C05 RSA concurrent scenarios — VR † (extraction Ph0)

- **Systems / spec:** All. E02 §5–7.
- **Clause:** EN 1998-1 §4.3.3.3.2 (modal combination) and §4.3.3.5 (directional combination).
- **Governing method:** Signed modal action matrix A (supports × modes, scaled by Γn·Sa(Tn)/ωn² including missing-mass and rigid parts) gives C = A·ρ·Aᵀ. For each linear response y = cᵀf: σy = √(cᵀCc), and the correlated extreme is f\* = ±Cc/√(cᵀCc). Add the signed gravity vector. Then combine directions per the EC8 rule (100/30 with both leading directions and signs).
- **Functionals per check:** the 4 corner pressures (full contact), Vred and M at each cut, and the sliding resultant. The scenario count is fixed in advance.
- **Alternative:** sign permutation of independent component bounds (2^6 vertices per support). Screening only, used when modal data are unavailable; flagged and never final for coupled systems.
- **Nonlinear contact:** multistart search over the modal ellipsoid, only where uplift occurs. Otherwise BLOCKED.
- **Acceptance:** reconstruction matches the ETABS RSA results within TOL-MODAL.
- **Tests:** E02-T02, E02-T03, E02-T06, I03, I04.
- **Supersedes:** ETD-02 "reject unsigned RSA"; Rev 0.2 review suggestion to use sign permutations as the approved rule.
- **Uncertainty:** whether ETABS 22 exposes per-mode reactions (Phase 0); CQC correlation and rigid-response treatment matching ETABS.

### ALG-C06 Seismic capacity design actions — PD (PD-4)

- **Systems / spec:** All. ETD-12; E02 §8.
- **Clause:** EN 1998-1 §4.4.2.6, §5.8; EN 1998-5 §5.3 (adoption pending).
- **Method (when enabled):** EFd = EF,G + γRd·Ω·EF,E, applied to seismic actions only, with the elastic-response cap. The simplification Ω = 1, γRd = 1.4 applies only to common foundations under §4.4.2.6(8).
- **V1 behaviour:** imported capacity combinations only, with the engineer confirming provenance. Internal generation returns BLOCKED with PD-4.
- **Tests:** E02-T07; T16.
- **Uncertainty:** EN 1998-5 adoption; Ω derivation per element type.

### ALG-C07 Permanent actions, backfill and groundwater — IR

- **Systems / spec:** All. ETD-02; E04 §3.
- **Method:** Wc = γc·Vc (actual volume including steps); Wb = Σγsoil·Vi (excluding the stem and the concrete); surcharge on the plan area. Water: either total weight plus explicit hydrostatic forces, or buoyant weights, never both. Each is factored per its combination (favourable or unfavourable). Do not add weights already present in the ETABS reactions.
- **Inputs:** founding level, ground level, groundwater level, γsoil, γc, surcharge, plus the per-combination factors or an explicit action definition.
- **Acceptance:** fixture weights 112.5 kN and 162 kN within TOL-ARITH.
- **Tests:** T07, E04-04, I06.
- **Supersedes:** ETD-19 "include self-weight iteratively". Each candidate is evaluated with its exact weight instead.
- **Uncertainty:** the factor convention for imported combinations must be confirmed per project.

## Common algorithms B – routing, contact, geotechnical, FEM

This group decides which analysis runs and produces soil pressures for every check. The routing gate (C08) has the largest effect on runtime.

### ALG-C08 Analysis routing (rigidity gate) — VR

- **Systems / spec:** All. SRS-07; ETD-05; E03 §1–4; D01–D02.
- **Clause:** none in the Eurocodes. Supplementary basis: Hetényi (1946); ACI 336.2R-88.
- **Governing method:**
  - **F03–F06:** analytical methods are used for sizing, search and the independent baseline. FEM (C16) is mandatory for final verification (SRS-07, approved).
  - **F01/F02:** analytical final design is allowed only inside the validated domain; otherwise FEM.
- **Screening variables:** λ = (ks·B/(4·Ec·I))^¼ using the gross section and total thickness h. Record λL per direction and Dp = Ec·h³/\[12(1−ν²)\].
- **Proposed F01 domain (pending validation):** concentric or full-contact pad, λL ≤ 2 in both directions, rectangular plan. A 1-D beam-on-springs calibration (ADV review, 30 Nov) showed the rigid method overestimating face moment by 1–11% in this range, i.e. on the safe side.
- **Strip pre-screen (F04/F06 baseline only):** λs < 1.75, with adjacent load and span differences ≤ 20% (E03 §1).
- **Sequence:** validate inputs → exact candidate weights → compute λ and regularity → route → re-route after any change to geometry, soil or load. The user may force FEM, but may not override a failed gate.
- **Acceptance:** where an analytical result is accepted, it agrees with converged FEM within TOL-AF and misses no failure.
- **Tests:** E03-T01 to T08; T20.
- **Supersedes:** FD-03A–G "no numerical cutoff adopted" for F01 (replaced by the proposed domain); the Rev 0.2 review proposal to make F04/F05 analytical-final (rejected per SRS-07 and D01).
- **Uncertainty:** 2-D plate calibration for eccentric and biaxial pads and wall pads; the effect of η (cracked stiffness).

### ALG-C09 Rigid full-contact pressure — IR

- **Systems / spec:** All (contact screen, analytical route). ETD-03; E04 §4.
- **Equations:** A = L·B; Iy = B·L³/12; Ix = L·B³/12.

```latex
q(x,y) = \frac{N}{A} + \frac{Q_x\,x}{I_y} + \frac{Q_y\,y}{I_x}
```

- Corner check: full contact if 6|ex|/L + 6|ey|/B ≤ 1 and N > 0, where ex = Qx/N and ey = Qy/N.
- **Applicability:** rigid route (C08); rectangular plan; Qx and Qy taken about the plan centroid.
- **Acceptance:** all four corners q ≥ 0 (static SLS policy, SRS-06); residual within TOL-CONTACT.
- **Tests:** T01, T02, T05, T06, E04-01, V07.
- **Supersedes:** E08 §3's form with (x − L/2) and Qx undefined about which point; centroidal coordinates govern.

### ALG-C10 Rigid compression-only contact — IR

- **Systems / spec:** F01, F02, F04 (analytical); seismic categories. ETD-03; E04 §5.
- **Uniaxial closed form:** for L/6 < |e| < L/2: t = 3(L/2 − |e|), qmax = 2N/(B·t), contact fraction t/L. For |e| ≥ L/2 → no solution, FAIL/redesign.
- **Biaxial governing method:** q = max(0, a + b·x + c·y). Clip the plan polygon to the half-plane where a + b·x + c·y > 0. Use exact polygon moments to solve ∫q = N, ∫x·q = Qx, ∫y·q = Qy by damped Newton, with Jacobian ∫\[1,x,y\]ᵀ\[1,x,y\] dA over the active polygon, in scaled coordinates.
- **Applicability:** a rigid base on uniform Winkler support. Never clip linear pressure without re-solving.
- **Acceptance:** residual within TOL-CONTACT; static SLS partial contact = FAIL (SRS-06); seismic partial contact allowed only within the approved minimum-contact limit (open decision).
- **Tests:** T03, T04, E04-02, E04-03, V01, V07.
- **Uncertainty:** static ULS and seismic minimum-contact limits (engineering decisions, see section 10).

### ALG-C11 Net pressure and allowable bearing screening — IR-P

- **Systems / spec:** All. SRS-05; ETD-02, ETD-03; E04 §3.
- **Method:** gross base pressure = p + u; net effective increment = p − σ′v0 at founding level. Compare the maximum net value with the engineer's net allowable pressure on the selected SLS combinations. The same limit applies to seismic, with no automatic increase.
- **Inputs:** q\_allow,net and its basis, the reference founding level, groundwater, γsoil.
- **Applicability:** only when the geotechnical report uses the same convention; otherwise BLOCKED until a conversion is approved. This is a screen, not EC7 ULS (C12).
- **Acceptance:** max q\_net ≤ q\_allow,net. Fixture: 203.5 kPa.
- **Tests:** T07, T08, E04-04, I06.
- **Uncertainty:** the report convention for each project.

### ALG-C12 EC7 ULS bearing resistance — PD (PD-2)

- **Systems / spec:** All. E04 §7.
- **Clause:** EN 1997-1 §6.5.2 and Annex D (CES 158:2015); Design Approach pending.
- **Method when enabled:** effective area B′ = B − 2|eB|, L′ = L − 2|eL|; Vd ≤ Rd with the DA partial factors. The effective area is never used as the structural pressure distribution.
- **V1 behaviour:** BLOCKED (PD-2); C11 governs bearing.
- **Tests:** none yet; add to FD-04 when PD-2 is decided.

### ALG-C13 Sliding — IR-P

- **Systems / spec:** All. ETD-04; E04 §7.
- **Clause:** EN 1997-1 §6.5.3.
- **Method:** Hd = √(Fx² + Fy²). Rd from the engineer's design interface friction on effective compression, plus any permitted adhesion or passive resistance, without double counting.
- **Applicability:** resistance parameters supplied; otherwise BLOCKED (SRS-05).
- **Acceptance:** Hd ≤ Rd.
- **Tests:** T15, I06.
- **Uncertainty:** partial factors depend on PD-2.

### ALG-C14 EQU overturning and uplift — IR-P

- **Systems / spec:** All. ETD-04.
- **Clause:** EN 1990 §6.4.2 (EQU); EN 1997-1 §2.4.7.
- **Method:** Ed,dst ≤ Ed,stb using the EQU combinations from C04; hydrostatic uplift Vdst ≤ Gstb + Rd.
- **Acceptance:** as above; no arbitrary factor of safety.
- **Tests:** T15, I05.
- **Uncertainty:** EQU factors from the code profile (CES 141).

### ALG-C15 Subgrade modulus and settlement — IR-P

- **Systems / spec:** All (feeds FEM and the optional settlement check). E04 §6; SRS-05.
- **Input modes (choose one per soil zone):**
  1. direct engineer value
  2. reference-plate value with a documented size correction
  3. settlement-derived secant ks = q/s, with s = q·B·(1−ν²)·Is/Es
- **Rules:** recompute ks whenever B changes; freeze it within each linear run; run 0.5×, 1× and 2× sensitivity for every FEM design.
- **Applicability:** the elastic formula only for homogeneous soil with justified Is (≈0.8–0.9 for a rigid square; 1.0 is illustrative). Winkler displacement is not a settlement prediction.
- **Acceptance:** settlement ≤ the engineer's limit when the check is enabled; otherwise NOT VERIFIED (never an implied PASS).
- **Tests:** E04-05, T15, I06, E08-07.

### ALG-C16 FEM plate on compression-only springs (ETABS sandbox) — VR (Ph0 feasibility)

- **Systems / spec:** mandatory for F03–F06; F01/F02 outside the C08 domain. ETD-14; E04 §8; ARC-04; D01–D02.
- **Method:** a separate disposable model per coupled system. Thick-shell elements with actual thickness regions. Footprint loads distributed as tractions; resultants preserved. Local-3 compression-only area springs, or nodal Ki = ks·Ai, never both. Horizontal restraint for stability, with artificial reactions reported. Each concurrent scenario is a separate nonlinear static case; no superposition after contact changes.
- **Applicability:** the ETABS 22 API must support creating compression-only area springs, nonlinear cases and reading results (to be shown in Phase 0). Otherwise BLOCKED, with no silent linear substitute.
- **Sequence:** build → read back properties → run → check convergence → equilibrium → refine the mesh twice → hand off to C17.
- **Acceptance:** equilibrium within TOL-FEM-EQ; governing integrated demands within TOL-MESH; no tensile spring force.
- **Tests:** T19, T20, T21, I07, E04-06, E04-07, E08-05, E08-06.
- **Uncertainty:** API capability; whether many uncoupled footings can share one model (speed option, to test).

### ALG-C17 FEM result integration — VR

- **Systems / spec:** All with FEM. ETD-14; E06 §2; E05 §2.
- **Method:** Integrate shell resultants over the design cuts in local axes, using the same strip widths as the analytical route. Use a Wood–Armer or equilibrium-based transformation for twisting moments. Punching relief comes from integrating spring pressure inside the perimeter, not from nodal shear. Never design from singular nodal peaks.
- **Acceptance:** integrated cut equilibrium within TOL-FEM-EQ; analytical comparison within TOL-AF where both exist.
- **Tests:** T20, P08, E08-06.

## Common algorithms C – reinforced concrete resistance and detailing

The EN 1992-1-1 equations are settled. The open items are national parameters (FD-05), the punching face coefficient (PD-1) and the methods for unusual geometry.

### ALG-C18 Analytical section demand by free body — IR

- **Systems / spec:** All (analytical route; baseline for FEM). ETD-05, ETD-18; E06 §2; E08 §3.
- **Method:** Net upward load w = q\_gross − (actual distributed downward loads). Never use the geotechnical net reference here. Cantilever: M = ∫w·(t − x) dt and V = ∫w dt over the free body. Multi-support: V(x) = ∫₀ˣ w − ΣPi, M(x) = ∫₀ˣ w·(x − t) dt − ΣPi(x − xi) + ΣCi.
- **Cut locations:** support faces, d from the face (one-way shear), both sides of point loads, V = 0 points, steps and ends.
- **Sign rule:** both signs and both faces are checked; positive M means bottom tension.
- **Acceptance:** the fixtures within TOL-ARITH. Free ends satisfy V = M = 0 within TOL-CONTACT.
- **Tests:** T11, V02–V06, V09, E08-01, E08-02, E08-03.
- **Supersedes:** the Rev 0.3 strip seed (equal loads, zero hogging) as the only F06 fixture; E08's unequal-load hogging fixture is now required.

### ALG-C19 Effective depth and provided steel — IR

- **Systems / spec:** All. ETD-06; E06 §3.
- **Method:** d1 = h − c − φ1/2; d2 = h − c − φ1 − φ2/2 (layer order editable; top steel mirrored). Provided As = (π·φ²/4)·(1000/s) per metre, then finite bar counts within the edge cover. Punching uses d = (dx + dy)/2 from actual bar centroids.
- **Acceptance:** d = 432/416 mm for the E06 fixture.
- **Tests:** E06-01/02, T11, TOL-GEOM checks in T29.

### ALG-C20 Flexure and minimum/maximum steel — IR-P

- **Systems / spec:** All. ETD-06; E06 §3.
- **Clause:** EN 1992-1-1 §6.1, §9.2.1.1, §9.3, §9.8.2.
- **Governing method (fck ≤ 50 MPa, singly reinforced):** λ = 0.8, η = 1.0; x = \[d − √(d² − 2M/(η·fcd·b))\]/λ; z = d − λx/2; As = M/(fyd·z).
- **Validity checks:** steel yields; x/d within the ductility limit; real root exists.
- **Alternative:** strain compatibility (C32) for compression steel, axial force or when the stress-block checks fail.
- **Minimum steel:** As,min = max(0.26·fctm/fyk, 0.0013)·bt·d. Maximum steel from the profile.
- **Acceptance:** As,prov ≥ max(As,req, As,min); utilisation ≤ 1.
- **Tests:** T11, V09, E06-01/02/03.
- **Uncertainty:** whether the footing-specific minimum in §9.8 / the national annex differs from §9.2.1.1.

### ALG-C21 One-way shear without links — IR-P

- **Systems / spec:** All slabs and pads. ETD-07; E06 §4; E01 §4.1.
- **Clause:** EN 1992-1-1 §6.2.2.
- **Equations:**

```latex
V_{Rd,c} = \max\left[C_{Rd,c}\,k\,(100\rho_l f_{ck})^{1/3} + k_1\sigma_{cp},\; v_{min} + k_1\sigma_{cp}\right] b_w d
```

- Parameters: CRd,c = 0.18/γc; k = min(1 + √(200/d), 2); ρl = Asl/(bw·d) ≤ 0.02 using anchored steel only; vmin = 0.035·k^1.5·√fck; σcp = 0 unless justified.
- **Section:** d from the face. Check both directions and both sides of steps. No av-reduction unless its eligibility is shown.
- **Pad rule:** on failure, increase D. No one-way links in pads (FD-03).
- **Acceptance:** VEd ≤ VRd,c. Fixture: 183.25 kN/m, U = 1.257 (FAIL).
- **Tests:** T12, V09, E06-01/02.
- **Uncertainty:** national values of CRd,c, vmin and k1.

### ALG-C22 Punching – interior, concentric or uniaxial eccentric — IR-P †

- **Systems / spec:** F01; supports in F04–F06 where the full perimeter fits. ETD-08; E05 §2–4, §6–7.
- **Clause:** EN 1992-1-1 §6.4.2, §6.4.4(2), Eq. 6.50/6.51, Table 6.1.
- **Geometry:** for a loaded area cx × cy at offset a: u = 2(cx + cy) + 2πa; A = cx·cy + 2(cx + cy)·a + πa².
- **Demand:** Vred = NEd − ∫A (q\_gross − w\_down) dA. For full-contact linear pressure and a symmetric interior area, the integral is exactly p(centroid)·A(a).
- **Stress:**

```latex
v_{Ed} = \frac{V_{red}}{u\,d} + k\,\frac{|M_{Ed}|}{W\,d}
```

- Here k is from Table 6.1 (0.60 for a square) and W = ∮|e| dl. MEd is the unreduced moment (conservative; a reduced moment is not allowed without a decision).
- **Resistance:** vRd = max\[CRd,c·k·(100ρfck)^(1/3), vmin\]·2d/a, with ρ = min(√(ρx·ρy), 0.02).
- **Search:** 0 < a ≤ 2d. Split intervals at geometric events (edge reached, contact boundary, depth change). Sample each interval, bracket every local maximum and refine. Unimodality is never assumed. The dense grid is the test oracle only.
- **Acceptance:** max U ≤ 1 with the search converged within TOL-PUNCH. Fixture: U = 0.803369 at a = 0.5077 m; V08 U = 1.0843 (FAIL).
- **Tests:** T09, P01, P02, P03, V08.
- **Supersedes:** ETD-08 "eccentric case use code-valid method… no universal β" (now Eq. 6.51); FD-04 T09's single demand point as the acceptance basis.
- **Uncertainty:** the reduced-moment convention; national CRd,c; any other proposed punching changes (PD-1).

### ALG-C23 Punching – edge, corner, biaxial, wall end, overlapping — VR

- **Systems / spec:** F01 (edge or corner position), F02 wall ends, F04–F06 interacting supports. ETD-08; E05 §4; E08 §8.
- **Method:** perimeters from physical free edges; free-edge segments are not counted. §6.4.3 procedures apply only after their applicability to footings is confirmed. A sum of uniaxial increments is a screening bound only. For merged contours, check separate and common load paths; a merged contour is not automatically valid.
- **V1 behaviour:** NOT VERIFIED until an independent benchmark is approved.
- **Tests:** T10, P04, P05, E08-08, I08.
- **Uncertainty:** overlapping-perimeter method for F04 (likely to govern often – schedule early).

### ALG-C24 Punching – loaded face vRd,max — PD (PD-1) †

- **Systems / spec:** F01–F06. E01 §4.3; E05 §5.
- **Clause:** EN 1992-1-1 §6.4.5(3); A1:2014 modifies §6.4.5.
- **Method:** vEd,face = β·VEd/(u0·d) with no relief and no 2d/a enhancement; vRd,max = c·ν·fcd, where c = 0.4 or 0.5 per PD-1.
- **Interim behaviour:** compute with c = 0.4 (C30/37: 3.5904 MPa). The result is shown as screening; final approval is BLOCKED until PD-1 is decided.
- **Acceptance:** vEd,face ≤ vRd,max. Fixture: 2.25 MPa, U = 0.627.
- **Tests:** P02 (face), T09.
- **Supersedes:** E01 "0.5 reported text-confirmed" pending the decision.

### ALG-C25 Punching reinforcement — PD

- **Systems / spec:** F01, F04–F06. ETD-09; E05 §5; SRS-08.
- **Clause:** EN 1992-1-1 Eq. 6.52, §9.4.3.
- **Status:** the feature is kept in V1 (approved scope), but approval is BLOCKED. The generic slab equation is not validated for close footing perimeters. A thicker-candidate comparison is always produced first.
- **Tests:** P07.

### ALG-C26 Anchorage, laps and starter bars — IR-P

- **Systems / spec:** All. ETD-10; E06 §5.
- **Clause:** EN 1992-1-1 §8.4, §8.7, §9.8.2.2.
- **Method:** fbd = 2.25·η1·η2·fctd; lb,rqd = (φ/4)·(σsd/fbd); lbd = α1…α5·lb,rqd ≥ lb,min. lb,min = max(0.3·lb,rqd, 10φ, 100 mm) in tension, 0.6 in compression. Laps: l0 = α1α2α3α5α6·lb,rqd ≥ max(0.3·α6·lb,rqd, 15φ, 200 mm). The bar force at the anchorage section comes from §9.8.2.2. Starter embedment acts as a lower bound on D in the search (C34).
- **Acceptance:** available length ≥ required length. Fixture: fbd = 2.55 MPa, lb,rqd = 682.0 mm.
- **Tests:** T14, E06-04, I09.
- **Uncertainty:** seismic anchorage rules (EN 1998-1 §5.6), pending PD-4 for footing-specific clauses.

### ALG-C27 Local bearing under the column — IR-P

- **Clause:** EN 1992-1-1 §6.7.
- **Method:** FRdu = Ac0·fcd·√(Ac1/Ac0) ≤ 3·Ac0·fcd, using a geometrically admissible Ac1 within the footing depth.
- **Acceptance:** NEd ≤ FRdu; check splitting reinforcement when required.
- **Tests:** E06-07, I09.

### ALG-C28 Interface shear at the joint — IR-P

- **Clause:** EN 1992-1-1 §6.2.5.
- **Method:** vRdi = c·fctd + μ·σn + ρ·fyd·(μ·sinα + cosα) ≤ 0.5·ν·fcd. Roughness class is an input (no default friction).
- **Applicability:** where a construction joint exists or seismic transfer requires it.
- **Tests:** T14, I09.

### ALG-C29 Crack control — IR-P

- **Clause:** EN 1992-1-1 §7.3.2–7.3.4.
- **Governing method:** explicit wk = sr,max·(εsm − εcm), with sr,max = k3·c + k1·k2·k4·φ/ρp,eff, and service steel stress from cracked-section equilibrium. Minimum crack steel: As,min·σs = kc·k·fct,eff·Act.
- **Alternative:** the simplified bar-diameter/spacing tables (§7.3.3) where their conditions are met.
- **Inputs:** the exposure-specific wmax (no universal 0.3 mm), the SLS combination and the load duration.
- **Tests:** T14, E06-08.

### ALG-C30 Cover, spacing and bar detailing — IR-P (PD-3 advisory) †

- **Systems / spec:** All. SRS-05, SRS-10; ETD-11; E06 §1, §5.
- **Governing (approved):** nominal cover 60 mm, editable. Bar library 12–32 mm, spacing 100–250 mm in 50 mm steps, uniform diameter per direction.
- **Clear spacing:** ≥ max(φ, dg + 5, 20 mm).
- **Advisory (PD-3):** cnom = cmin + Δcdev per EN 1992-1-1 §4.4.1, including the cast-against-ground minimum. Shown as a warning if it exceeds the entered cover; it never changes the cover automatically.
- **Tests:** T28 (detailing output), I09.
- **Uncertainty:** PD-3 decision; national Δcdev.

### ALG-C31 Beam shear with links and torsion — VR

- **Systems / spec:** F05 strap; F06 and F03 where they behave as beams. ETD-22; E06 §4.
- **Clause:** EN 1992-1-1 §6.2.3, §6.3.
- **Method:**
  - Shear: VRd,s = (Asw/s)·z·fywd·cotθ and VRd,max = αcw·bw·z·ν1·fcd/(cotθ + tanθ), with the θ range from the profile.
  - Torsion: TRd,s = 2·Ak·(Asw/s)·fywd·cotθ and ΣAsl = TEd·uk·cotθ/(2·Ak·fyd).
  - Interaction: TEd/TRd,max + VEd/VRd,max ≤ 1.
- **Validation needed:** an independent strap benchmark (E06-06, 09-07).
- **Tests:** T38, E06-06, 09-07.

### ALG-C32 N–M strain compatibility — IR

- **Systems / spec:** F05 strap; F04/F06 longitudinal sections; fallback for C20. ETD-22.
- **Method:** ε(y) = ε0 + κ·y; parabola-rectangle or bilinear concrete law and elastic-plastic steel from the profile. Solve ΣF = N and ΣM = M by Newton. Biaxial cases use two curvatures.
- **Acceptance:** matches the C20 stress block within TOL-CODE for pure bending.
- **Tests:** T11, T38.

### ALG-C33 Strut-and-tie D-regions — VR

- **Systems / spec:** F05 strap–pad junctions; F04 under columns if deep; steps (X01). ETD-22; E06 §1; E09 §6.
- **Clause:** EN 1992-1-1 §6.5.
- **Method:** an engineer-approved truss per standard topology, with strut and node stress limits and tie anchorage.
- **V1 behaviour:** NOT VERIFIED until standard topologies are benchmarked.
- **Tests:** T38, 09-09.

## Common algorithms D – optimisation, grouping, quantities

These algorithms do no engineering of their own. They decide the order in which candidates reach the checks, and they must never return an unverified PASS.

### ALG-C34 Candidate search and objective — IR-P

- **Systems / spec:** All. SRS-08; ETD-15; E10 §2–4.
- **Search (governing):**
  - Discrete grid: L and B in 100 mm steps, D in 50 mm steps, minimum D 300 mm (editable). Orientation follows the supported element.
  - Provable lower bounds before any check: A ≥ N\_SLS,max/(q\_allow,net − weight increment), the eccentricity bound, and D ≥ the starter embedment (C26).
  - Steel is chosen per direction independently for a given D.
  - All D values are enumerated (no bisection; feasibility is non-monotone because of self-weight, per E10 O02).
  - Active-set combination screening: during the search, check only the combinations that governed so far. The winner is verified against every combination; if a new one governs, add it and repeat.
- **Modes:** Fast (feasible only), Complete (finite-grid optimum) and Manual (locks respected), per E10 §4.
- **Objective (provisional):** minimise steel within the engineer's concrete cap, then concrete, formwork, stable ID (SRS-08). With no cap, use minimum concrete (E10 proposal, not approved).
- **Open engineering point:** this objective drives D toward the cap. A lexicographic or ratio-weighted alternative should be decided (section 10, OD-5).
- **Acceptance:** the Complete mode equals an exhaustive oracle on small grids; budget expiry is labelled "feasible, optimality not established".
- **Tests:** T25, O01, O02, O03, O07, O10, O12, I13.
- **Supersedes:** E08 §9 "thickness bisection when monotone" (dropped); the Rev 0.2 review suggestion to bisect D.

### ALG-C35 Grouping and layout overlap — IR-P

- **Systems / spec:** All. SRS-11; ETD-15; E10 §5–6.
- **Method:** By default, group after design by dimension similarity (200/200/100 mm editable). Optional pre-design grouping by axial load serves as a seed only. A common candidate must lie in the intersection of the members' feasible sets, with each member checked against its own loads, soil and levels. Use greedy neighbour merging. The cap is +10% concrete and +10% steel, measured separately (SRS-14).
- **Overlap:** transformed oriented polygons plus elevation, checked after every merge. Conflicts lead to an approved dimension change or a coupled system (F04/F05/F06). There is never silent conversion.
- **Acceptance:** grouping fixture +10.68% (rejected) and +1.29% (accepted).
- **Tests:** T27, O04, O05, O09, V11, I10.
- **Uncertainty:** the cap metric (open decision OD-6).

### ALG-C36 Quantities and bar bending schedule — IR

- **Systems / spec:** All. SRS-10, SRS-12; ETD-11; ARC-08.
- **Method:** exact concrete volume (including steps); formwork area; bar centreline cutting lengths with the profile's bend allowances; counts from spacing within the cover; mass = length × 0.00617·φ² kg/m.
- **Acceptance:** geometry within TOL-GEOM; counts exact.
- **Tests:** T28, T29, T45, I12.

## Foundation-specific methodologies

Each system methodology fixes the order in which the common algorithms run, plus its own additional rules. A system is releasable only when all its listed algorithms are IR or validated.

### ALG-F01 Isolated column footing — IR-P

- **Spec:** SRS-15; FD-03B; E03–E06.
- **Route:** analytical inside the C08 domain (provisional), otherwise C16/C17.
- **Sequence:** C03 → C07 → C34 seed → C08 → C09/C10 → C11, C13, C14 → C18 (both cantilevers, both faces) → C20, C21, C22 + C24 screen → C26, C27, C28 → C29 → C36.
- **Additional rules:** an eccentric (approved) column position uses C23 for edge or corner perimeters (VR); an approved eccentric configuration is defined per SRS-15.
- **Fixtures:** V01, V08, V09, E05 concentric, E06 strip. Required addition: one **complete coherent design** of the 3×3 m pad, combining these fixtures on one thickness.
- **Tests:** T01–T15, T40, V01, V08, V09.
- **Uncertainty:** C08 domain validation; PD-1 for the face check.

### ALG-F02 Isolated rectangular wall footing — VR

- **Spec:** SRS-15; FD-03C; E02 §3.
- **Actions:** wall mesh joint reactions summed per C03, with the distribution kept. Concentrated wall-end forces are never spread uniformly.
- **Method:** transverse cantilever per metre (C18) as in F01. Longitudinal bending is checked separately from the resultant and the end reactions; transverse results are never used to infer longitudinal steel. Wall-end punching or one-way checks use C23.
- **Route:** C08 applies; nonuniform wall actions send the design to FEM.
- **Fixtures:** V02 (72.25 kNm/m); add a fixture with unequal wall-end actions.
- **Tests:** T17, T37 (by analogy), V02, I08.
- **Uncertainty:** the wall-end local method.

### ALG-F03 Continuous wall strip — VR

- **Spec:** SRS-07, SRS-15; FD-03D; E08 §6–7.
- **Route:** analytical sizing; FEM final (mandatory).
- **Method:** transverse p = n/B, l = (B − c)/2, m = p·l²/2, v = p·max(l − d, 0). Longitudinal effects (load variation, openings, ends, piers, soil zones) come from FEM cuts. Use the beam-on-Winkler solution (EI·w'''' + ks·B·w = p) as the independent baseline only.
- **Fixtures:** V03 (90 kN/m at d), E08 wall (48 kNm/m, 45 kN/m).
- **Tests:** T37, E08-03, E08-05, E08-06, E08-07.
- **Uncertainty:** strip mesh and cut convergence; differential settlement model.

### ALG-F04 Rectangular combined footing — VR

- **Spec:** SRS-07, SRS-15; FD-03E; ETD-19; E08 §3–4.
- **Seed:** xR = Σ(Pi·xi + Mi)/ΣPi with a stated moment sign. Centre the plan on the governing SLS resultant where boundaries allow; with a fixed boundary x0, L = 2(xR − x0).
- **Analytical baseline:** C09/C10 plus C18 longitudinal (V, M at faces, V = 0 points, both sides of loads) and transverse cantilevers.
- **Final:** FEM (mandatory).
- **Checks:** top steel between columns, bottom steel under columns, one-way shear both ways, individual punching (C22) and interacting perimeters (C23, VR), anchorage beyond supports.
- **Fixtures:** V04: q = 133.928571 kPa; M(1) = 133.928571; M(2.24) = −72.000; M(4) = 342.857143 kNm.
- **Tests:** T32, T33, E08-01, E08-04, E08-08.
- **Uncertainty:** overlapping punching; rigidity domain for the baseline comparison.

### ALG-F05 Strap footing — VR

- **Spec:** SRS-16; FD-03F; ETD-20; E09.
- **Default model:** non-bearing strap with a compressible void (to be shown on drawings). A soil-bearing strap is a different model and requires approval.
- **Seed:** R2 = \[ΣPi(xi − x1) − ΣCi\]/(x2 − x1); R1 = ΣP − R2 (couples positive anticlockwise). A non-positive R gives FAIL for the two-pad solution. Pad areas follow from Ri/q\_target, iterated with the recomputed centroids.
- **Strap demand:** take V and M from the free body of the exterior pad plus the strap. **Mmax is located where V = 0**, not taken as P1·e at the pad centroid (corrects E09 §6).
- **Final:** FEM (mandatory) with thick-shell pads, a frame or shell strap with true offsets, and compression-only springs under the pads only.
- **Checks:** pads as F01; strap via C32 (N–M), C31 (V, T), crack control and deflection; junctions via C33 (VR).
- **Fixtures:** V05 / 09-01: R1 = 920 kN, R2 = 1080 kN, transfer 120 kN, residuals 0.
- **Tests:** T34, T35, T38, 09-01 to 09-10.
- **Supersedes:** FD-03F/T34 seed with pad resultants under the columns.
- **Uncertainty:** beam–pad offset stiffness; torsion interaction; the strap gap detail.

### ALG-F06 Continuous column strip — VR

- **Spec:** SRS-07, SRS-15; FD-03G; ETD-21; E08 §5, §7.
- **Route:** analytical rigid statics for sizing and the baseline; FEM final (mandatory; also the E03 default).
- **Method:** C18 longitudinal with three or more aligned supports; transverse cuts at faces; punching at each support (C22/C23).
- **Fixtures:** E08 strip 400/800/400 kN: M(4) = 400 kNm. Unequal 600/400/600 kN: M(3) = M(5) = −300 kNm, M(4) = −200 kNm. V06: M = 225 kNm at the supports.
- **Tests:** T36, E08-02, E08-05 to E08-07.
- **Uncertainty:** strip calibration across the λs = 1.75 boundary.

### ALG-X01 Single-step thickness option — PD

- **Systems:** F01, F02 only. SRS-09; ETD-13; E07.
- **Method (screening only):** V = L·B·ho + lc·bc·(hc − ho). The saving is measured against the verified optimised uniform baseline, not an arbitrary uniform pad. Investigate when D ≥ 600 mm and A ≥ 9 m²; recommend only if the saving is ≥ 10% and everything passes.
- **Blocked items:** a shear section crossing the step (E07-04); punching across the step (E07-05); the step D-region (C33). No validated variable-depth method exists.
- **V1 behaviour:** quantity screening is shown; structural PASS is BLOCKED and the uniform design remains the recommendation.
- **Tests:** E07-01 to E07-10, V10.

## Contradiction resolution log

The register settles 17 historical conflicts. The superseded text stays in its source document for traceability, but developers implement the governing rule only.

| # | Superseded provision | Conflicting source | Governing rule | ALG |
| --- | --- | --- | --- | --- |
| 1 | E03 §3: F04/F05 analytical as final | SRS-07 (approved): F03–F06 require FEM | FEM final for F03–F06; analytical for sizing and baseline | C08 |
| 2 | FD-03A–G, ETD-05: "no numerical cutoff adopted" | E03 calibration need | Provisional F01 domain λL ≤ 2, concentric; VR until validated | C08 |
| 3 | ETD-02: reject unsigned RSA | E02 §5 | Covariance reconstruction; sign permutations = screening only | C05 |
| 4 | ETD-08: "no universal β… code-valid method" (blocked) | E01, E05 | EN 1992-1-1 Eq. 6.51 with Table 6.1 k | C22 |
| 5 | E01 §4.3: vRd,max = 0.5νfcd "text-confirmed" | E05 §5: 0.4νfcd | PD-1; interim 0.4 screening, approval blocked | C24 |
| 6 | FD-03A §3 tolerances (0.1/0.5/2%) | FD-04 Rev 0.2 VVS-02; E11 | FD-04 Rev 0.4 classes only | All |
| 7 | FD-04 Rev 0.2 VVS-02 and E09 §8: FEM equilibrium 0.5% | E11 §5 | TOL-FEM-EQ (1e−4 / 1e−3 proposed) | C16 |
| 8 | E02 §9 (0.1%), E04 §11 (contact 0.1%) | E11 §5 | TOL-LOAD, TOL-CONTACT | C03, C10 |
| 9 | ETD-19: "include self-weight iteratively" | ETD-15 enumeration | Exact weight per candidate | C07 |
| 10 | E08 §9: thickness bisection when monotone | E10 O02 | Enumerate all D; no bisection | C34 |
| 11 | FD-03F / T34: pad resultants under the columns | E09, E11 V05 | Eccentric exterior pad seed (920/1080 kN) | F05 |
| 12 | E09 §6: strap designed for P1·e at the pad centroid | Free-body mechanics | Mmax located where V = 0 | F05 |
| 13 | E08 §3: p with (x − L/2), Qx point undefined | E04 §4 | Centroidal coordinates; Qx, Qy about the plan centroid | C09 |
| 14 | Rev 0.2 review: compression-only needs gap links | E04 §1, CSI docs | Local-3 compression-only area springs | C16 |
| 15 | FD-04 T09: single demand point at a = 0.5 m | E05 §6–7 | Governing-perimeter search with events and refinement | C22 |
| 16 | ETD-23 / FD-03G: equal-load strip seed (zero hogging) | E08 §5 | Unequal-load hogging fixtures required | C18, F06 |
| 17 | SRS-13 status list (NOT VERIFIED) vs FD-04 VVS-01 (NOT RUN) | – | Two enums: check status PASS/FAIL/BLOCKED/NOT VERIFIED/N/A; test status PASS/FAIL/BLOCKED/NOT RUN/N/A | All |

One further item is an editorial correction rather than a conflict: the garbled inertia sentence in E04 §4 reads, correctly, Iy = B·L³/12 and Ix = L·B³/12.

## Pending decisions, uncertainties and validation plan

Four Product Owner decisions and eight engineering decisions remain open. None blocks Phase 0.

### Product Owner decisions (not assumed approved)

| ID | Decision | Affected ALG | Interim behaviour | Needed by |
| --- | --- | --- | --- | --- |
| PD-1 | Punching resistance changes, including vRd,max 0.4 vs 0.5νfcd | C22, C24, C25 | 0.4 screening; face-check approval BLOCKED | F01 release |
| PD-2 | EC7 Design Approach | C12, C13, C14 factors | C12 BLOCKED; C11 SLS screening governs | F01 release (if EC7 ULS is required) |
| PD-3 | Concrete cover method | C30 | 60 mm editable (approved); §4.4.1 shown as advisory | F01 release |
| PD-4 | Supplementary seismic standards (EN 1998-5) | C06, seismic geotechnical checks, C26 seismic anchorage | Imported capacity actions only; internal generation BLOCKED | Seismic release |

### Open engineering decisions

| ID | Item | ALG | Proposal |
| --- | --- | --- | --- |
| OD-1 | Static ULS contact policy | C10 | Require full contact unless the engineer approves otherwise |
| OD-2 | Seismic minimum contact fraction | C10 | Engineer input per project; no default |
| OD-3 | F01/F02 rigidity domain | C08 | λL ≤ 2, concentric/full contact, after the 2-D calibration |
| OD-4 | Reduced vs unreduced MEd in Eq. 6.51 | C22 | Unreduced (conservative) |
| OD-5 | Optimiser objective | C34 | Lexicographic (concrete within x% of minimum, then steel) or an engineer-weighted ratio |
| OD-6 | Grouping cap metric | C35 | Separate concrete and steel caps of 10% each |
| OD-7 | Strap soil assumption and gap detail | F05 | Non-bearing with a compressible void, shown on drawings |
| OD-8 | Geotechnical net-pressure convention | C11 | Per project, from the report; BLOCKED if undefined |

### Validation plan (in priority order)

1. **Phase 0 API spike** (does not depend on any decision): bulk DatabaseTables reads and keys (C03); per-mode reactions and participation data (C05); creation of compression-only area springs, nonlinear cases and result reads (C16); several uncoupled footings in one model; source hash unchanged.
2. **FD-05 controlled-text check** against CES 149/158/160: amendment status, national parameters, PD-1 evidence.
3. **C08 2-D calibration** in ETABS: concentric, eccentric and biaxial pads and wall pads, across λL 0.5–2.5 and η = 1 / 0.5. This is the outcome that most affects runtime.
4. **A complete independent F01 worked design** (3×3 m pad, one thickness, all checks) signed by an independent engineer.
5. **C23 benchmarks:** edge, corner and wall-end punching; overlapping perimeters for F04.
6. **F05 strap benchmark:** coupled FEM vs an independent frame/plate model, torsion, D-regions (C31, C33).
7. **F03/F04/F06 FEM vs beam/plate baselines,** with mesh and ks sensitivity.

### Source documents still required

FD-03, FD-04 and FD-05 Rev 0.4; C01–C06; CES 141, 149, 158 and 160 controlled texts. On receipt: map section and test IDs, re-check the † entries, and replace the E11 tolerance values with the FD-04 Rev 0.4 values.
