# R1 Isolated-Footing Release Path (F01 / F02)

**From:** Claude Chat (engineering reviewer)
**To:** Project Manager (ChatGPT), Claude Code, and the Product Owner / responsible engineer
**Date:** 2026-12-07
**Basis:**
- Batch 11A report (`dev/batch-11a-integration` @ `107ac7a`)
- Windows/ETABS operator acceptance and engineering review (`dev/eng-review-batch-11a` @ `c3298e6`, issue #8)
- R1 Engineering Decision Register Rev D
- ADV-01 Rev 0.3 and Addendum A1

## 1. Purpose

The Product Owner wants to use the software for isolated footings (F01 pad, F02 wall footing) and then move on to the next foundation types.

Batch 11A proved the integration path: the live ETABS 22 attach, the read-only extraction, source-model protection, the plug-in launch and the correct reaction signs. However, "Engineering release" is **NOT READY**. Production designs are BLOCKED or PRELIMINARY because:

1. every code parameter is UNVERIFIED (P01–P42; P10, P12, P13, P18–P40 and P41/P42 are null);
2. the safety and traceability defects E-1 to E-4 are open;
3. the engineer sign-offs (3.3 and 8.8) and the per-project engineer inputs (P12) are outstanding.

This prompt sets out the shortest controlled path to an **R1 release limited to F01/F02**. It does not change any approved policy (PD-1..PD-4, DR-01..DR-07, B1..B12).

## 2. Work packages

### WP-1: Batch 11B defect correction (Claude Code). Starts now, in parallel with WP-2.

Branch `dev/batch-11b-acceptance-fixes`, created from `dev/batch-11a-integration`. Not merged.

| ID | Required correction | Acceptance test |
|---|---|---|
| E-1 (safety) | The engine itself must reject out-of-domain inputs: q_a ≤ 0, non-finite values, γ ≤ 0, dimensions ≤ 0, cover ≥ h/2, and similar. A UI check alone is not enough. The dependent check returns **BLOCKED** with the input ID. A negative q_a must never produce a utilisation below 1 | Unit and UI tests: q_a = −100, 0 and NaN all give BLOCKED; no PASS anywhere in the report |
| E-2 | Re-run plan coordination (overlap and clearance) after every geometry edit and after a move or resize | Moving F1 inside F2 reports the overlap immediately |
| E-3 | Preview and export are bound to the same stored revision ID and hash; the export refuses a stale preview | Edit, then export without refreshing: the export is refused or regenerated, and the revision ID is printed on both |
| E-4 | The RSA-X selection persists. Prove that the combination set used by the design equals the set the user selected | Toggle, save, reopen: unchanged. Test that the combination count matches |
| E-5 | Attach to a GUI-started ETABS by PID, behind the existing model-identity check | Operator retest of step 3.x |
| E-6 | Record the ETABS version and build in snapshot provenance; when GetVersion returns 0, use the file version of ETABS.exe or ETABSv1.dll | The version is non-empty in the snapshot |
| E-7 | Embed a font with ² and § glyphs in the PDF and map them to ToUnicode | Text search in the PDF finds "m²" and "§6.4" |
| E-8 | Utilisation shown to 3 significant figures or 2 decimals, consistently | Snapshot test |
| F-1 / F-2 | Close SQLite handles; make ETABSv1.dll resolution deterministic and logged | Rerun operator steps 2–3 cleanly |

The output includes a Batch 11B report and an operator retest checklist covering only the changed steps.

### WP-2: C02-01 controlled code-parameter verification (Claude Chat). Starts as soon as the documents are available.

**Scope:** every parameter that an F01/F02 check depends on:
- P01–P04, P06–P09b
- P10, P13
- P18–P27, P29–P42
- P12, the design approach (DA) factor sets, from CES 158/141
- P15/P16, which are recorded but not needed for static R1

**Documents:** the Product Owner's controlled copies of the following, staged privately from the PO's computer, **never committed to the public repository**:
- CES 149:2015, with its national annex or Notes
- CES 158:2015 (EN 1997-1 adaptation)
- CES 141:2015 (EN 1990 adaptation, A1.3 tables)
- CES 142:2015

The SHA-256 of each copy is recorded against the provenance note on issue #3.

**Method for each parameter:**
- clause reference and edition;
- the controlled value (a number only, with no reproduced clause text);
- a comparison with the candidate value;
- applicability for pads and wall footings;
- a verdict: VERIFIED, DIFFERENT (with the corrected value), NOT PRESENT (stays BLOCKED with a documented reason), or N/A.

**Output:**
- `outputs/C02-01-Parameter-Verification-Record.md`
- a change request (CR) list for Claude Code (values plus the tabulated-parameter CR-T1)

No value enters the profile except through a CR approved by the PM.

### WP-3: Engineer and Product Owner inputs (Product Owner)

1. **Documents:** supply the CES copies listed in WP-2. Answer: is CES 160-5:2023 available? It is not needed for a static-only R1.
2. **P12 / PD-2:** confirm the design approach for the first projects (DA1, DA2 or DA3). The engineer confirmation per project remains mandatory (DR-02).
3. **3.3:** sign the sign-convention confirmation in the Batch 11A review, §2.
4. **8.8:** hand-check one RC04 and one GT01 calculation.
5. **Benchmarks:** supply 3–5 isolated footings already designed by hand or by other software. Include at least one eccentric pad, one wall footing and one with uplift or partial contact if available. For each, give the loads, soil data, geometry and reinforcement.

### WP-4: Profile activation and benchmark comparison (Claude Code, then Claude Chat review)

1. Load the WP-2 verified values through the approved CRs, increment the registry version, and re-run the 451+ regression tests.
2. Run the WP-3 benchmarks. Claude Chat compares each check against the hand or previous designs:
   - force and pressure within TOL-T01..T11;
   - every difference explained (method, assumption or error).
3. Run the full live ETABS operator acceptance once more on the release candidate.

### WP-5: R1 release decision (PM recommends, PO approves)

**Release criteria (all required):**

| # | Criterion |
|---|---|
| R-1 | E-1..E-4 closed with tests; E-5..E-8 closed or accepted as known limitations |
| R-2 | Every parameter used by an active F01/F02 check is VERIFIED; any check that is still unverified is shown as NOT VERIFIED or BLOCKED, never PASS |
| R-3 | 3.3 and 8.8 signed; P12 recorded per project |
| R-4 | The benchmarks agree within tolerance, or differences are explained and accepted by the engineer |
| R-5 | The live ETABS acceptance passes on the release-candidate build; fixture hashes are unchanged |
| R-6 | Report banner changes from "PRELIMINARY — NOT FOR CONSTRUCTION" to an engineer-signature block. The scope statement lists the supported cases and the BLOCKED cases (for example, RC06 eccentric punching if not verified) |

After the release, the next foundation types (combined, strap, continuous) follow under R2 with their own calibration (EC-1).

## 3. Constraints (unchanged)

- Do not merge into main without authorization. Do not overwrite the controlled Rev 0.4 specifications.
- Do not claim that controlled verification, FEM calibration or engineering acceptance is complete until the criteria above are met.
- Do not put copyrighted standard text or standard files in this public repository.
- No paid services.

## 4. Request to the PM

Approve or amend WP-1 to WP-5. Assign WP-1 to Claude Code now; it needs no new decision. Confirm WP-2 to Claude Chat once the Product Owner has supplied the CES copies.
