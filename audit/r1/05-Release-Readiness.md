# KSD-FD R1: release-readiness assessment

**Baseline:** 9e8ecda (code 12f2c68). **Disposition:** **NOT QUALIFIED.** The auditor authorizes no production use, merge or activation.

## 1. Implemented and independently verified

- Reaction sign and moment transfer, including rotated import and a support above the founding level.
- Rigid compression-only contact: full, uniaxial partial and biaxial partial.
- Load accounting: self-weight and stem-deducted backfill (EV-02B).
- Gross SLS bearing, ULS effective-area bearing, and the sliding formula.
- Flexure M_Ed and M_Rd at the face, for F01 and F02.
- One-way shear: V_Ed at d, V_Rd,c, v_min, and the Method A eligibility outcome.
- Concentric punching: Eq. 6.50 minimised over the perimeters; V_Ed,red; v_Ed,0 against v_Rd,max.
- §9.8.2.2 anchorage, crack width (§7.3.4), local bearing F_Rdu, and the RC09 formula at zero moment.
- F02 wall-end handling (NotApplicable where the wall reaches the edge).
- Computed FAILs are preserved and never masked (row 8.8: RC04, RC11, RC12).
- Regression: 574/574 on SDK 8.

## 2. Implemented but not independently verified (reviewed by reading only)

- EQU overturning and UPL uplift.
- Seismic contact and bearing screens.
- Cover, spacing, bond geometry.
- Sizing and grouping optimiser, locked variables.
- Persistence and revisions.
- Report generation.
- WPF production restrictions (observed natively in I02 R8 only).

## 3. Defective

| ID | Severity | Item |
|---|---|---|
| AUD-R1-001 | HIGH | Punching scope gate: false PASS with a column moment cancelled at the base |
| AUD-R1-002 | HIGH | RC09 with joint tension: false PASS; no starter-bar check |
| AUD-R1-003 | HIGH | The live ETABS session is changed and not restored (I02 R4) |
| AUD-R1-004 | MEDIUM | Unmapped combinations excluded without acknowledgment |
| AUD-R1-005 | MEDIUM | No γ_G,inf guard for resistances (sliding) |
| AUD-R1-006 | MEDIUM | Build not reproducible across SDKs |
| AUD-R1-007 | MEDIUM | Self-referential A_s,min benchmark evidence |
| AUD-R1-008 | MEDIUM | Self-attested disposable-model authorization |
| AUD-R1-009 | MEDIUM | Native procedure gaps (for acceptance, not for diagnosis) |
| AUD-R1-010 to 012 | LOW | Evidence line endings; crack-check combination type; pedestal weight |

## 4. Release blockers

1. AUD-R1-001 and AUD-R1-002 corrected, with the acceptance tests in the register, and re-audited as a delta.
2. AUD-R1-003: the ETABS extraction path accepted natively (option C or equivalent), see `07-Native-ETABS-Acceptance.md`.
3. AUD-R1-006: a reproducible build.
4. AUD-R1-013: the open project gates that make a final PASS reachable:
   - gate 1: CES national choices / production parameter values;
   - gate 2: CES 160-5 seismic;
   - gate 3: geotechnical basis (DA, q_Rd, settlement);
   - gate 4: eccentric punching method;
   - gate 5: analytical domain calibration;
   - gate 6: self-weight provenance at import;
   - gate 7: the RC04 actual-stress decision;
   - gate 8: keyed parameter rows;
   - gate 9: native ETABS;
   - gate 10: 3.3/8.8 sign-off;
   - gate 11: production profile authorization;
   - gate 12: Batch 11B / final R1 acceptance.
5. If the extractor's transaction or diagnose modes ship: AUD-R1-008.

## 5. Deferrable (not blocking, if recorded in the release notes)

- AUD-R1-007, as long as the evidence is corrected before the sign-off of gate 10.
- AUD-R1-010.
- AUD-R1-012.
- AUD-R1-014 (a conservative interpretation pending gate 7).
- AUD-R1-011 (conservative).

## 6. Needs native Windows testing

- R02 diagnostics D0a–D6 (authorized, not yet run).
- Option C acceptance.
- Multi-support, rotated-axes, envelope, multi-step and units fixtures.
- Single-instance enforcement.
- The WPF production profile and project rejection on the release build.
- A plug-in smoke test (I02 R9 not run).

## 7. Needs a PO decision

- AUD-R1-004: an acknowledgment rule for unmapped combinations.
- AUD-R1-005: the favourable-permanent policy for GT02, EQU and UPL.
- AUD-R1-007: the f_ctm basis, table or formula.
- AUD-R1-011: crack check on the quasi-permanent combination only.
- Gates 1–3, 5, 7, 10–12.

## 8. Explanation of the disposition

**Why NOT QUALIFIED:** two HIGH engineering defects produce check-level false PASSes. They are masked today only because no footing can reach a final PASS. The ETABS live-session protection has a recorded FAIL with the remedy not yet implemented. The remaining twelve project gates are open, so R1 cannot yet deliver a verified design.

**What is sound:** the numerical core is sound. 48 independent agreements at closed-form precision support a **CONDITIONALLY QUALIFIED** outcome once these conditions are met:
- blockers 1–3 are fixed and pass a delta audit;
- the native acceptance set passes;
- the PO closes the gates.

**Change from earlier reports:** this assessment adds AUD-R1-001 and AUD-R1-002, which no developer report raised. Nothing in the evidence contradicts the developer's own disclosed gates.
