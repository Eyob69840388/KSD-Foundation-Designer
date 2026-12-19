# KSD-FD R1: requirements compliance matrix

**Scope and baseline:**
- **Baseline:** 9e8ecda (code 12f2c68).
- **Traced against:** ADV-01 Rev03 + Amendment A1, EV-01 to EV-04C, Controlled-Parameter-Register Rev01 and R1-Status-and-Task-Queue Rev I. FD01–FD05 Rev04 were unavailable (AUD-R1-015).

**Status key:**

| Code | Meaning |
|---|---|
| **IV** | Implemented and independently verified (by the oracle or by hand) |
| **IR** | Implemented and reviewed (code against the reference); not independently computed |
| **DEF** | Defective (see finding) |
| **UNV** | Unverified |
| **NAT** | Needs native Windows/ETABS testing |
| **PO** | Needs a PO or engineering decision |
| **BLK** | Deliberately BLOCKED or NotVerified pending a gate (correct behaviour) |

## A. Engineering

| # | Requirement | Reference | Status | Evidence / finding |
|---|---|---|---|---|
| A1 | Reaction sign (reaction on structure → action on footing) and moment transfer M′ = M + r × F | EV-01 row 3.3 | **IV** | Probe A1, 10/10; I02 R3 live |
| A2 | Rotated plan, support above the founding level, N-mm to kN-m | EV-01; Batch 06 | **IV** (units **NAT**, verified once in I02) | Probe A1-IMP; I02 `presentUnits N_mm_C` |
| A3 | Combination handling: linear-additive only; envelope, multi-step and RSA refused | Batch 06 | IR; DEF (unmapped) | `ReactionImport.cs:183–191`; AUD-R1-004 |
| A4 | Rigid compression-only contact, full and partial, biaxial | CES 158 §6.5; ALG-C10 | **IV** | Probe A2 |
| A5 | Static SLS requires full contact; e > B/3 warning | EV-03 §10; CES 158 §6.5.4 | IR | `Geotechnical.cs:299, 353` |
| A6 | Gross or net allowable bearing (SLS screen) | EV-02 | **IV** | Probe A3-GT01S, A5-GT01S |
| A7 | ULS bearing with effective area A′ = L′B′ and q_Rd | CES 158 §6.5.2, Annex D (DA basis is gate 3) | **IV** (formula); **PO** (q_Rd basis) | Probe A3-GT01U |
| A8 | Sliding: V′ tan δ_d; undrained cap 0.4 V; passive needs justification | CES 158 §6.5.3 | **IV** (formula); DEF/PO (γ_G,inf) | Probe A3-GT02; AUD-R1-005 |
| A9 | Overturning (EQU) and uplift (UPL) | ES EN 1990 A1; CES 158 §2.4.7 | **IV** (formula); PO (favourable factors) | Register addendum 12; AUD-R1-005 |
| A10 | Settlement | CES 158 §6.6 | BLK (GT03 screening) / PO | Gate 3 |
| A11 | Seismic bearing and contact | CES 160 §5.4.1.1, Annex F | BLK / PO | Gate 2; AUD-R1-013 |
| A12 | Flexure at the support face, M_Rd, A_s,req | CES 149 §6.1, §9.8.2.1 | **IV** (values); permanently Screening | Probe A3-RC03, A5-RC03; AUD-R1-013 |
| A13 | One-way shear at d, V_Rd,c, v_min, ρ ≤ 0.02 | CES 149 §6.2.2 | **IV** | Probe A3-RC04, A5-RC04 |
| A14 | RC04 Method A eligibility (l_bd + d) | CES 149 Fig. 6.3 | **IV**; **PO** (gate 7) | AUD-R1-014 |
| A15 | RC04 Method B (shifted envelope, conditional on the RC12 PASS) | EV-04C-I01; §6.2.2(5), §9.2.1.3 | IR | Trace observed in probe A3-RC04-MB |
| A16 | Concentric punching, Eq. 6.50, V_Ed,red, control perimeters ≤ 2d | CES 149 §6.4.2–§6.4.4 | **IV** | Probe A4 (U 0.82268) |
| A17 | Eccentric punching (Eq. 6.51) | CES 149 §6.4.3(3) | **DEF** (scope gate) / BLK (method, gate 4) | AUD-R1-001 |
| A18 | Loaded-face punching (v_Ed,0 ≤ v_Rd,max) | CES 149 §6.4.5(3) | **IV** | Probe A4-RC07 |
| A19 | F02 punching (no wall-end concentration declared) | B11 | IR (NotVerified until declared) | Probe A5-P |
| A20 | §9.8.2.2 bar anchorage (F_s = R z_e/z_i) | CES 149 §9.8.2.2 | **IV** | Probe A3-RC12 |
| A21 | Anchorage and bond (f_bd, l_bd) | CES 149 §8.4 | **IV**; laps **DEF** | Register addendum 13; AUD-R1-028 |
| A22 | Cover (c_min, Δc_dev) | CES 149 §4.4.1 | **IV** | Register addendum 13 |
| A23 | Spacing (bar clear spacing and maximum spacing) | CES 149 §8.2, §9.3 | **IV** (3h / 400 mm rule) | Register addendum 13; AUD-R1-018 |
| A24 | A_s,min / A_s,max | CES 149 §9.2.1.1 | **IV** (formula f_ctm); PO (basis) | Probe D3; AUD-R1-007 |
| A25 | Crack control (§7.3.4 direct calculation) | CES 149 §7.3 | **IV** (values); PO (combination) | Probe A3-RC11; AUD-R1-011 |
| A26 | Local bearing under the column (RC10) | CES 149 §6.7 | **IV** (F_Rdu); permanently Screening | Probe A3-RC10 |
| A27 | Column–footing interface shear (RC09) | CES 149 §6.2.5 | **DEF** | AUD-R1-002 |
| A28 | Starter-bar tension and anchorage into the footing | CES 149 §8.4, §8.7 | **Not implemented** | AUD-R1-002 |
| A29 | Self-weight and backfill accounting (EV-02B) | EV-02 §3 | **IV**; LOW gap (pedestal) | Probe A3-N′, A5-N′; AUD-R1-012 |
| A30 | Analytical method applicability domain (rigid footing, projection limits) | ADV-01; gate 5 | BLK / PO | Gate 5 (domain calibration) |

## B. Software

| # | Requirement | Status | Evidence / finding |
|---|---|---|---|
| B1 | Units, signs and tolerance registry (TOL-T01…T11) | IR | `ToleranceRegistry`; the TOL-T01 floor is effectively exact (consistent with its use as a zero test) |
| B2 | Boundaries and error handling (non-finite, invalid geometry → BLOCKED) | IR; tests present | Core tests; `FootingModuleModel.Validate` |
| B3 | Blocking unsupported conditions (rotated local axes, non-linear combinations, multi-step, eccentric punching) | IR; one **DEF** | AUD-R1-001 (eccentric scope leak) |
| B4 | False PASS prevention (profile gate, approved candidate sets, Screening basis) | IR; latent DEF | AUD-R1-001/002 become live false PASSes when candidate sets are approved; AUD-R1-013 |
| B5 | Optimization, grouping and locked variables | **IV** for sizing (independent plans, no locks); IR for grouping and locks | Register addendum 14 |
| B6 | Persistence and revision integrity | IR (31 tests) | Not independently exercised |
| B7 | Report traceability (trace entries, clauses, governing record) | IR | Trace present in all probed records; the governing record is the worst status, then the maximum U |
| B8 | Build reproducibility | **DEF** | AUD-R1-006 |
| B9 | Evidence integrity | IV (blobs); LOW | AUD-R1-010 |

## C. ETABS integration and protection

| # | Requirement | Status | Evidence / finding |
|---|---|---|---|
| C1 | Model identity and process attachment (operator-selected PID; win32 file id; single instance) | IV (I02 evidence), **NAT** (multi-instance) | I02 row8 protection JSON |
| C2 | Saved-file protection (SHA-256, length and lock state unchanged) | IV (I02) | Hashes unchanged throughout I02 |
| C3 | In-memory protection | **DEF / NAT** | AUD-R1-003 (I02 R4 FAIL) |
| C4 | Reaction completeness | IR; DEF (unmapped) | AUD-R1-004; mapped-but-missing combinations block correctly |
| C5 | API authorization gates (environment variable, registered path and hash, refusals) | IV (I02 R6); MEDIUM | AUD-R1-008 |
| C6 | Direct read-only extraction | **NAT**. Depends on the GUI display selection (rc 1 when it is empty). | R02 F1/F2; AUD-R1-003 |
| C7 | Disposable-copy extraction (option C) | **NAT** (D6 pending); not implemented | AUD-R1-009 |
| C8 | Output-selection discrepancy diagnosis | **NAT** (R02 D0a–D5b pending) | AUD-R1-009 |

## D. Tests

| # | Requirement | Status | Note |
|---|---|---|---|
| D1 | Coverage of the F01/F02 checks | Good breadth (574 tests) | No test for moment transfer at the slab top in punching, or for joint tension in RC09 |
| D2 | Independence of expected values | Partial | Most expected values come from the developer's own C04 tables and EV benchmarks, from the same author team. The EV-04 A_s,min benchmark is self-referential (AUD-R1-007). The audit oracle is offered for CI. |
| D3 | Tolerances | Acceptable | Asserts use the stated table precision (`Assert.Equal(x, y, 1..9)`); no excessive tolerances found |
| D4 | Boundary and failure cases | Good for blocking and refusal paths | Positive: computed FAILs are preserved and asserted |
