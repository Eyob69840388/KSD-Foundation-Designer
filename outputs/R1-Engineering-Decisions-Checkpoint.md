# R1 Engineering Decision Register (F01/F02)

Prepared under Amendment A1 (R1/V0.1).
Basis: FD-01 to FD-05 Rev 0.4, the ADV-01 algorithm register, and Decision Addendum A1 (DR-01 to DR-07).

**Rev B:** owner approval of B1 to B12 recorded, development baseline `d70ca64`.
**Rev C (Batch 07):** B1 to B12 methods implemented; the new parameters were added to the profile as PENDING VERIFICATION (null).
**Rev D (Batch 08):** P41/P42 (strength reduction factor ν = P41·(1 − f_ck/P42), CES 149 §6.2.2(6)) added as PENDING VERIFICATION. They complete the RC07 face resistance (DR-01: P10·ν·f_cd) and the RC09 upper limit (0.5·ν·f_cd).

Status vocabulary:
- **OWNER APPROVED:** the policy is decided by the owner.
- **CONTROLLED VERIFICATION PENDING:** the clause, equation and parameter have not yet been checked against the controlled CES edition, so the dependent check stays BLOCKED or NOT VERIFIED.
- **VERIFIED:** both. No item is VERIFIED yet.

## A. Previously approved policies (retained)

| Item | Policy | Verification |
|---|---|---|
| PD-1 / DR-01 punching loaded face | 0.5νfcd after controlled verification; 0.4 is optional and conservative | PENDING (CES 149 §6.4.5). RC07 is implemented (Batch 08) and BLOCKED until P10, P41 and P42 resolve |
| PD-2 / DR-02 EC7 design approach | DA1/DA2/DA3, confirmed by the engineer per project; engineer q_Rd with provenance | PENDING (CES 158 factors); P12 null |
| PD-3 / DR-03 cover | Editable 60 mm default; c_nom = c_min + Δc_dev enforced | PENDING (CES 149 §4.4); superseded in detail by B10 |
| PD-4 / DR-04 seismic foundations | CES 160-5:2023 first | PENDING. Superstructure-to-foundation capacity actions are verified separately; resolving PD-4 alone does not complete seismic capacity design |
| DR-05 representative pressure | Maximum pressure by default | n/a |
| DR-06 / DR-07 | Calibration conditional; CR process | n/a |

## B. Owner-approved decisions B1 to B12: OWNER APPROVED, CONTROLLED VERIFICATION PENDING

| # | Approved policy (summary) | Code change needed | Batch |
|---|---|---|---|
| B1 | Static ULS partial contact permitted subject to: compression-only equilibrium, bearing, sliding, overturning and uplift checks, geotechnical permission, and the optional engineer minimum. No default fraction. **The check is not blocked only because no fraction was entered.** Missing geotechnical acceptance prevents a final PASS. SLS full contact is unchanged | Replace the current "ULS partial contact without OD-1 value = BLOCKED" with "NOT VERIFIED until geotechnical acceptance is recorded". Add an acceptance input with provenance | 07 |
| B2 | Seismic minimum contact: engineer-defined per project, with justification and range validation (0 < f ≤ 1). No default. Reconcile at PD-4 | Add the justification field and range validation; the absent value stays BLOCKED | 07 |
| B3 | Both net-pressure conventions supported; the engineer selects per geotechnical report (effective-stress recommended). Groundwater, overburden, foundation weight, backfill and surcharge counted without double counting; convention, equations and source shown in the report | Implemented (Batch 04). Add the source field and report display | 07 / 10 |
| B4 | CES 149/EC2 minimum reinforcement for pads and wall footings, with §9.2, §9.3 and §9.8 applicability verified before activation. Actual A_s, d and width; each direction and each layer; no universal 0.2 % | Applicability rules; register RC13 | 07 |
| B5 | A_s,max as a controlled profile parameter. 0.04A_c investigated; applicability recorded, not applied indiscriminately | New parameter via CR (clause, applicability, value, status) | 07 |
| B6 | §9.8.2.2 footing anchorage force for final design; full-yield screen retained. Bottom and required top bars, column/wall starters, laps and hooks. Unsupported configurations BLOCKED or NOT VERIFIED | Extend RC12-ANCHORAGE | 07 |
| B7 | Verified tabulated f_ctk,0.05; engineer override only with justification and provenance; no silent formula substitution | Replace the 0.7·f_ctm fallback with a tabulated profile parameter. The override needs a provenance field | 07 |
| B8 | Full §7.3 crack control: exposure and w_max, SLS combination, σ_s, A_c,eff, ρ_p,eff, s_r,max, ε_sm − ε_cm, load duration, w_k and U; NDPs verified first; explicit "not required" applicability rules | Complete RC11 | 07 |
| B9 | Code minimum clear spacing and maximum spacing; bar diameter, aggregate, actual distribution, layers, minimum bar diameter. The catalogue is an editable preference only | s_max and φ_min parameters; RC12-SPACING | 07 |
| B10 | 60 mm editable default. Required cover from bond, durability (exposure, structural class), Δc_dev, casting conditions and special minima. Cast-against-ground or prepared-ground minimum applied where the verified code requires it; it cannot be waived by a smaller project cover | Cover inputs for structural class and casting condition; cast-against-ground parameter | 07 |
| B11 | CCS-0.1 (18 IDs) approved as the **candidate basis**. Before activation: per-check foundation-type and design-situation applicability rules. Wall footings are not exempted wholesale from punching (distinguish transverse shear from local punching and wall-end effects); unsupported geometries are BLOCKED; documented justification for every NOT APPLICABLE; review whether further checks are needed. Bind to foundation type, revision and definition version | Applicability rule table; activation through CR; the binding already exists (`revision_scope`) | 07 |
| B12 | Register RC10 to RC13 through CR with: ID/version, clause, parameters, inputs, applicability, method, acceptance and benchmarks. Not activated until verified | CR entries; registry version increment | 07 |

## C. Code parameters: verification status

| Parameter | Source | Status |
|---|---|---|
| P01 to P09b, P15, P16, P17 (existing profile) | Uncontrolled public CES copies (PublicObserved) | **UNVERIFIED** (provisional) |
| P10/P11 (PD-1), P12 (PD-2), P13 (PD-3), P14 (PD-4) | Pending | **UNVERIFIED** (null) |
| P41/P42 (ν coefficient 0.6 and divisor 250 MPa, candidates) | CES 149:2015 §6.2.2(6) | **UNVERIFIED** (PendingVerification, null) |
| P18 to P27, P29 to P40 (f_ctk,0.05 table, A_s,max, k3, k4, w_max table, s_max, φ_min, clear-spacing k1/k2, casting minima, c and μ, §9.8.2.2 e/b and z_i/d, crack k1/k2/k_t, A_s,min coefficients) | CES 149:2015 | **UNVERIFIED.** In the profile as PendingVerification (null), so dependent checks are BLOCKED. Candidate values are informational. The table-valued parameters P18, P22 and P31/P32 need a tabulated-parameter CR (queued as CR-T1) |

**Missing controlled documents.** These are needed to verify any item above; none is available in this environment:
- CES 149:2015, controlled edition with the national annex (§3.1 Table 3.1; §4.4.1; §6.4.5; §7.3; §8.2; §8.4; §9.2 and §9.3; §9.8.2);
- CES 158 (EN 1997-1 adaptation, partial factors and design approaches);
- CES 160-5:2023 (seismic foundations).

## D. Genuinely unresolved owner decisions
None. B1 to B12 cover all R1 policy questions.

The remaining work is controlled verification, which needs the documents in §C, plus engineer inputs supplied per project.
