# R1 Engineering Decision Checkpoint (F01/F02)

Branch `dev/batch-05-r1-essential-engineering`. Prepared under Amendment A1 (R1/V0.1).
Basis: FD-01 to FD-05 Rev 0.4, ADV-01 Rev 0.2 algorithm register, and Decision Addendum A1 (DR-01 to DR-07).
This list contains only items that need **owner approval**. Nothing here has been adopted in code. Each affected check stays BLOCKED or NOT VERIFIED until the owner approves it.

## A. Already approved, needing controlled verification only (no new owner choice)

| Item | Approved policy | What remains |
|---|---|---|
| PD-1 punching face (DR-01) | 0.5νfcd after controlled verification | CES 149 §6.4.5 controlled check; RC07 stays BLOCKED |
| PD-2 EC7 approach (DR-02) | DA1/DA2/DA3 supported; engineer confirms per project; engineer q_Rd with provenance accepted | CES 158 factor verification; P12 stays null |
| PD-3 cover (DR-03) | 60 mm editable default; c_nom = c_min + Δc_dev enforced | CES 149 §4.4 verification. **Implemented in Batch 05.** RC02 is still gated BLOCKED by P13, so a computed FAIL appears as BLOCKED (computed status FAIL is retained) |
| PD-4 EN 1998-5 (DR-04) | Investigate CES 160-5:2023 first | C38 stays BLOCKED |
| OD-9 representative pressure (DR-05) | Maximum pressure by default | None for R1 |

## B. Decisions requiring owner approval

| # | Decision | Governing reference | Options | Recommendation |
|---|---|---|---|---|
| B1 | **OD-1** Static ULS partial-contact minimum | FD-03 ETD-04; ALG-C12 | (a) full contact required; (b) engineer-entered minimum fraction per project; (c) fixed project limit | **(b)**, with no default. It is already supported as an input; KSD returns BLOCKED when the value is absent |
| B2 | **OD-2** Seismic minimum contact | ALG-C11; EN 1998-5 practice | (a) engineer-entered fraction; (b) fixed limit (e.g. 0.75); (c) defer to PD-4 | **(a)** for R1, reviewed when PD-4 closes |
| B3 | **OD-8** Report net-pressure convention, plus groundwater convention | ALG-C10; E04 | (a) effective-stress increment p′ − σ′v0; (b) total-stress increment; (c) engineer selects per project | **(c)**, with (a) as the documented recommendation. Both are implemented; the result is BLOCKED until a convention is selected |
| B4 | **RC13 footing minimum reinforcement** | CES 149 §9.2.1.1(1), §9.3, §9.8.2 | (a) adopt the §9.2.1.1(1) beam/slab baseline for pads; (b) slab rule with b_t = width; (c) project rule | **(a)** after controlled verification. It is implemented as the provisional baseline |
| B5 | **Maximum reinforcement A_s,max** | CES 149 §9.2.1.1(3) (NDP) | (a) add profile parameter 0.04A_c after verification; (b) not checked for footings | **(a)**, as a new profile parameter (CR process, DR-07) |
| B6 | **Anchorage bar force** | CES 149 §9.8.2.2; ALG-C26 | (a) full f_yd at the face (current, conservative); (b) §9.8.2.2 inclined-crack force F_s = R·z_e/z_i | **(b)** for final design, **(a)** retained as a screen |
| B7 | **f_ctk,0.05 source** | CES 149 Table 3.1 | (a) 0.7·f_ctm formula; (b) tabulated value; (c) engineer input | **(b)** as tabulated in the verified profile; (c) as override (already an input) |
| B8 | **Crack control** | CES 149 §7.3; ALG-C29 | Exposure-class w_max table; k3/k4 NDPs; load duration (k_t, E_c,eff) | Add w_max per exposure, k3 and k4 as profile parameters after verification; load duration as an engineer input. Until then RC11 stays NOT VERIFIED |
| B9 | **Detailing NDPs** | CES 149 §8.2(2), §9.3.1.1(3) | k1/k2 clear spacing (ALG-C30 default); s_max; φ_min | Verify k1 = 1 and k2 = 5 mm; add s_max as a profile parameter. Until then RC12-SPACING stays NOT VERIFIED |
| B10 | **Cover inputs (DR-03)** | CES 149 §4.4.1.2/§4.4.1.3(4) | c_min,dur table per exposure class/structural class; Δc_dev; cast-against-ground minimum (k1/k2 NDP: 40/75 mm) | Engineer inputs for c_min,dur and Δc_dev. **Owner decision needed** on whether the cast-against-ground minimum applies to F01/F02 (it is not applied now; recorded as an open item) |
| B11 | **F01/F02 mandatory check sets** | SRS-26; FD-05 §5 | Approve the proposed candidate list CCS-0.1 (18 check IDs, below), or amend it | Approve after review. For F02, decide whether punching (RC06/RC07) applies to wall footings |
| B12 | **Controlled definitions RC10/RC11/RC12/RC13** | FD-05 §5 (status "Pending") | Register them with their parameter lists via the CR process | Register after B4 to B9. Until then they are gated BLOCKED as "no controlled definition" |

### Proposed candidate set CCS-0.1 (not approved, not activated)
GT01-BEARING-SLS, GT01-BEARING-ULS, GT01-BEARING-SEISMIC, GT02-SLIDING, GT03-SETTLEMENT, AC01-EQU-OVERTURNING, AC01-UPL-UPLIFT, RC02-COVER, RC03-FLEXURE, RC04-ONE-WAY-SHEAR, RC06-PUNCHING-FOOTING, RC07-PUNCHING-FACE, RC09-INTERFACE-SHEAR, RC10-LOCAL-BEARING, RC11-CRACK-WIDTH, RC12-ANCHORAGE, RC12-SPACING, RC13-REINF-LIMITS.
