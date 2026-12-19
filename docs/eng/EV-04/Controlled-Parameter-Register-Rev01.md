# KSD Foundation Designer | Controlled Parameter Register — Rev 01 (EV-04)

**2026-12-08.** Register of the `ETH-EC-2015` working profile seed. The seed lives in `src/Ksd.Domain/CodeProfiles.cs`, class `EthEc2015`.

| | Before | After |
|---|---|---|
| Seed version | 0.2.0-draft | **0.2.1-draft** |
| SHA-256 profile hash | 0191473f1bd6ad312f5ea648f3b83998fe7d50865fbc806ee3f5b63213a36e5d | **4e997d7d8e4e1d17ee5b20c12c76da25eb7e6cefb89f0e2d94f8253b451bd8ba** |

Stored revisions keep the hash they were computed with; there is no silent migration.

**Production activation: NO.** No parameter is ControlledVerified.

**Source type definitions:**
- **PublicObserved:** the value was observed in an uncontrolled CES copy (the hashes are in issue #3). The ProfileGate returns NOT VERIFIED for every check that uses it.
- **PendingDecision / PendingVerification:** the value is null and every check that uses it is BLOCKED.
- **TEST-ONLY:** values used only by the isolated `ETH-EC-2015-TEST-ONLY` profile (`KSD_ALLOW_TEST_PROFILE=1`; PRELIMINARY banner and watermark).

| ID | Parameter | Prod value | Source type | TEST-ONLY | EV-03-PR key | Evidence | EV-04 change |
|---|---|---|---|---|---|---|---|
| P01 | α_cc | 0.85 | PublicObserved | 0.85 | A01 | T/N | — |
| P02 | α_ct | 0.85 | PublicObserved | 0.85 | A02 | T/N | — |
| P03 | γc persistent/transient | 1.5 | PublicObserved | 1.5 | A03 | T/N | — (accidental 1.2 / SLS 1.0 keyed rows deferred) |
| P04 | γs persistent/transient | 1.15 | PublicObserved | 1.15 | A04 | T/N | — (keyed rows deferred) |
| P05 | f_yk S500 | 500 | ProjectDefault | 500 | A06 | E | — |
| P06 | concrete unit weight | 25 | PublicObserved | 25 | — (CES 142) | — | — |
| P07 | C_Rd,c one-way (÷γc) | 0.18 | PublicObserved | 0.18 | C01 | T/N | — |
| P08 | k1 one-way | 0.15 | PublicObserved | 0.15 | C02 | T/N | — |
| P09a | C_Rd,c punching | 0.18 | PublicObserved | 0.18 | D01 | T/N | — |
| P09b | k1 punching (general slab) | 0.10 | PublicObserved | 0.10 | D01 | T/N | — (not used in footing Eq. 6.50) |
| P10 | punching face coefficient | null | PendingDecision PD-1 | **0.5** (was 0.4) | D04 | T/N | candidates {0.4, 0.5} → {0.5}; 0.4 is diagnostic only |
| P11 | k_max (links) | null | PendingDecision PD-1 | 1.5 | — | not in CES 149 | — (links blocked) |
| P12 | EC7 design approach | null | PendingDecision PD-2 | 1 | I01 | T/N/E | — (no Ethiopian default) |
| P13 | casting condition (superseded by P29/P30) | null | PendingDecision PD-3 | 40 | G04 | T/N | — (mapped; P29/P30 govern) |
| P14 | EN 1998-5 adoption | null | PendingDecision PD-4 | 1 | J05 | S | — (CES 160-5 unavailable) |
| P15 | γRd (q ≤ 3) | 1.0 | PublicObserved | 1.0 | J01 | T | — (recorded; not used to generate actions) |
| P16 | γRd (q > 3) | 1.2 | PublicObserved | 1.2 | J01 | T | — |
| P17 | nominal cover preference | 60 | ProjectDefault | 60 | G05 | E | — (preference, never a minimum) |
| P18 | f_ctk,0.05 table | rows null | PendingVerification | engineer input (2.0 for C30/37 with provenance) | A07 | T | — (candidates 1.5/1.8/2.0 recorded here only) |
| P19 | A_s,max ratio | null | PendingVerification | 0.04 | B03 | T/N | — |
| P20 | k3 | null | PendingVerification | 3.4 | F04 | T/N | — |
| P21 | k4 | null | PendingVerification | 0.425 | F04 | T/N | — |
| P22 | w_max table | rows null | PendingVerification | engineer input | F01 | T/N | — (candidates 0.4 X0/XC1, 0.3 others recorded here only) |
| P23 | s_max × h | null | PendingVerification | 3.0 | F08 | T/N | — |
| P24 | s_max cap | null | PendingVerification | 400 | F08 | T/N | — |
| P25 | φ_min footing | null | PendingVerification | 8 | B04 | T/N | — |
| P26 | clear spacing k1 | null | PendingVerification | 1.0 | F07 | T/N | — |
| P27 | clear spacing k2 | null | PendingVerification | 5 | F07 | T/N | — |
| P29 | c_min cast on prepared ground | null | PendingVerification | 40 | G04 | T/N | — |
| P30 | c_min cast against soil | null | PendingVerification | 75 | G04 | T/N | — |
| P31 | interface c (roughness) | null; table rows null | PendingVerification | **0.40** rough (was 0.45) | H01 | T/E | TEST-ONLY value aligned to EV-03 (very smooth 0.025, smooth 0.20, rough 0.40, indented 0.50 recorded here) |
| P32 | interface μ (roughness) | null; table rows null | PendingVerification | 0.7 rough | H02 | T | — (0.50/0.60/0.70/0.90 recorded here) |
| P33 | e/b footing anchorage | null | PendingVerification | 0.15 | E06 | T | — |
| P34 | z_i/d footing anchorage | null | PendingVerification | 0.9 | E06 | T | — |
| P35 | k1 crack | null | PendingVerification | 0.8 | F03 | T | — |
| P36 | k2 crack | null | PendingVerification | 0.5 | F03 | T | — |
| P37 | k_t short-term | null | PendingVerification | 0.6 | F05 | T | — |
| P38 | k_t long-term | null | PendingVerification | 0.4 | F05 | T | — |
| P39 | A_s,min coefficient | null | PendingVerification | 0.26 | B01 | T/N | — |
| P40 | A_s,min floor | null | PendingVerification | 0.0013 | B02 | T/N | — |
| P41 | ν coefficient | null | PendingVerification | 0.6 | D05 | T/N | — |
| P42 | ν f_ck divisor | null | PendingVerification | 250 | D05 | T/N | — |

**EV-03-PR rows without a P ID** are formula constants or engineer inputs: A05, A08, B05, C03–C07, D02, D03, D06, E01–E05, F02, F06, G01–G03, H03–H05, I02–I10, J02–J04 and J06. Their mapping, code location and disposition are in the implementation matrix. The new engineer inputs introduced by EV-04 are:
- `GeotechnicalInput.UndrainedInterfaceGapExcluded` and `UndrainedInterfaceGapJustification` (I05);
- the derived `ShearSteelAnchorage` (C07), computed from the existing bond inputs.

**Activation requirements (all rows):**
1. Controlled-copy applicability and the National Annex / amendment status.
2. Implementation evidence (this batch for the changed rows).
3. Engineer and PM approval.

None of these is satisfied by EV-04.

## Addendum EV-04C-I01 (2026-12-08): RC04 Method B controlled candidate

**No parameter value, source type or seed version changed.** The profile hash is still 4e997d7d8e4e1d17ee5b20c12c76da25eb7e6cefb89f0e2d94f8253b451bd8ba.

New dependencies of RC04 under Method B:

| ID | Use in Method B | Production effect |
|---|---|---|
| P01, P03 | f_cd = α_cc f_ck/γ_c for the stress-block lever arm | PublicObserved: NOT VERIFIED gate, as before |
| P02, P03, P04, P05 | f_bd and f_yd (same as RC12 and Method A) | as before |
| P33, P34 | Indirect. Method B requires a computed RC12 §9.8.2.2 PASS for the same bars and combination. | PendingVerification → RC12 BLOCKED → Method B never applied. Production RC04 = Method A. |

New engineer inputs (`DetailingInput`), with no profile value:
- `ShearEligibility`: ActualStress (default) or FullYield.
- `BottomBarsPoorBond`: η1 = 0.7 for RC04 eligibility and RC12. The default is good bond.
- `EffectiveConcreteModulusGPa`: already used by RC11. Method B also uses it for the cracked elastic lever arm. Without it, E_cm = 22((f_ck+8)/10)^0.3 is used.

Methodology: `docs/eng/EV-04/EV-04C-I01-RC04-Method-B-Implementation.md`.

## Note — f_ctm basis for A_s,min (R1 audit CI-8 / AUD-R1-007, 2026-12-17)

- Engine basis (unchanged, verified): f_ctm = 0.30·f_ck^(2/3) (CES 149 Table 3.1 expression for ≤ C50/60);
  A_s,min = max(P39·f_ctm/f_yk, P40)·b_t·d with P39 = 0.26, P40 = 0.0013 (both still PendingVerification).
- The earlier EV-04 benchmark rows used tabulated f_ctm (e.g. 2.6 MPa for C25/30). They are retained only as
  diagnostic `B.As,min[table]` rows. The formula rows `B.As,min[formula]` are the regression basis
  (C25/30, b 3000, d 532: 2128.71 mm² formula vs 2157.79 mm² table, Δ 1.35 %).
- Using the tabulated f_ctm instead of the formula is a **PO decision**, not a numerical correction.
  **Decided 2026-12-19 (PO decision P8, R1-T10):** the engine now uses the tabulated f_ctm of EN 1992-1-1 Table 3.1 for the listed
  grades, and the formula for other f_ck. The table row is now the regression basis. CES wording NOT CONFIRMED. Regression: tests/Ksd.Core.Tests/R1Audit_MinimumReinforcementTests.cs.
