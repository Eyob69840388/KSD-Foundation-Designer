# W08: RC04 Method B, remaining gates (investigation)

- **Status (2026-12-19, PO decision P6, R1-T9):** Method B is enabled in the TEST-ONLY profile only. The production profile keeps P33 and P34 unresolved until the CES 149 §9.8.2.2(3) wording is confirmed. Proof: `R1T9_MethodBProfileTests`.
- **Status before that:** investigation and a regression guard. Nothing activated.
- **Date:** 2026-12-17.
- **Branch:** `dev/r1-audit-corrections`.
- **References:**
  - AUD-R1-014 (an observation, not a defect; gate 7);
  - EV-04C-I01 §6;
  - the Controlled Parameter Register, rows P33 and P34.

## Where Method B stands

- **Implemented and verified:** Method B (actual steel stress at the section and the face; B1 and B2; no stress cap; RC12 is a precondition). It is verified on 15 fixtures against `evidence/ev-04c-i01/rc04_method_b_regression.py` to a relative tolerance of 1e-9.
- **Production:** P33 (e/b = 0.15) and P34 (z_i/d = 0.9) are PendingVerification, so RC12 is BLOCKED and Method B is never applied. RC04 runs on Method A, which is conservative (AUD-R1-014).
- **New regression guard (this package):** `EV04C_MethodBTests.R1Audit_W08_pending_P33_P34_make_RC12_blocked_and_method_B_never_applies`.
  - It runs fixture F01-S550 with P33 and P34 returned to the production status.
  - Result: RC12 is BLOCKED in every direction.
  - RC04 gives U = 1.03664, the Method A value; Method B would give 0.89380.
  - No `sigma_A` actual-stress trace appears.

## Remaining gates and what closes each

| # | Gate | Nature | Closing evidence | Feasible without the PO? |
|---|---|---|---|---|
| G7-1 | P33 e = 0.15b, P34 z_i = 0.9d | Parameter verification (gate 1/8) | EV-03 §9.8.2.2 (the PM read the clause) records both as values the clause **permits** ("may be used"), not national choices. The PM must confirm the clause wording and change the source type to PublicObserved with provenance. | No. Recommendation only. |
| G7-2 | Method selection for production (A or B with fallback) | PO decision (gate 7) | Engine default is B with fallback, which is inert while G7-1 is open. A conservative alternative pins `FullYield`. | No |
| G7-3 | Seismic combinations | Engineering basis | Method A is used for seismic. Method B needs an approved seismic anchorage basis (cyclic bond, CES 160-5). Tied to gate 2. | No |
| G7-4 | In-plane tension N_t model | Engineering refinement | The current model (distributed friction, always tension) is conservative. A refined model is optional. | Not needed for release |
| G7-5 | UI method selector | Scope decision | Not exposed. The default applies. | No |
| G7-6 | Independent second benchmark | Verification | The Method B oracle was written in the same programme as the engine. The R1 auditor's oracle covers only Method A (A3-RC04). An auditor-owned Method B benchmark would close this. | Auditor action |

## Sensitivity

Of the 15 regression fixtures, 4 change their governing RC04 result under Method B: S550, LOCK, LRG and F02-WID. The largest reduction is S550, from 1.0366 to 0.8938, which changes a FAIL to a PASS.

Closing G7-1 alone would therefore change production verdicts. **Closing it requires PO sign-off, followed by a re-run of the delta probe.**

## Recommendation for the morning

1. The PM confirms the CES 149 §9.8.2.2(3) wording for e and z_i. If they are "may be used" values, record them as PublicObserved with provenance (register update, gate 1).
2. The PO decides on G7-2. The engineering view is that B with fallback is acceptable once G7-1 is closed, because RC12 already guards it.
3. Ask the auditor to add a Method B row (S550) to the oracle for an independent check (G7-6).
