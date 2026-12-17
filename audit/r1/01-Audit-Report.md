# KSD-FD-R1 independent engineering and software audit report

| | |
|---|---|
| Product | KSD Foundation Designer, Release R1: F01 isolated column footings and F02 isolated rectangular wall footings |
| Auditor role | KSD-FD-AUDITOR (independent engineering and software auditor), reporting to the Software Development Leader / PM |
| Product Owner | Eyob Dejene |
| Audit date | 2026-12-17 |
| Audited baseline | `origin/research/ev-04c-r02` at **9e8ecda6af4efd2b47de913f3b3aa84a79fa3a18**. Code under test: 12f2c68144332db5ca084e92f94d5e14658a817f. 923cf6d and 9e8ecda are documentation only. |
| Approval status of the baseline | Not approved, not merged. It is the latest developer state; it was audited as is and not assumed accepted. |
| Audit branch | `audit/r1-independent-acceptance`. It adds audit files only, with no source, test or tolerance changes. |
| **Disposition** | **NOT QUALIFIED**. No production authorization is given or implied. |

## 1. Scope and method

**Areas covered:**
- A: engineering correctness;
- B: software correctness;
- C: ETABS integration and protection;
- D: test quality;
- E: release readiness.

The scope is R1 only.

**Method:**
1. Context recovery:
   - ADV-01 Rev03 + A1, the MDP + A1, EV-01…EV-04C, the Controlled-Parameter-Register Rev01 and R1-Status Rev I;
   - issue #8, all 21 comments, the latest of 2026-12-10 (PM partial acceptance of I02; R02 results);
   - the source and tests;
   - the committed native evidence.
2. Baseline determination and toolchain reproduction: 574/574 tests on SDK 8.0.428; compile failure on SDK 11 (AUD-R1-006).
3. Code review against CES 149:2015, CES 158:2015, CES 160:2015 and ES EN 1990. The auditor checked the clauses against the auditor's local copies of the standards; none are committed.
4. An **independent oracle** with no KSD references (`audit/r1/oracle`), plus a probe that drives the unmodified engine (`audit/r1/probe`). 65 comparisons and observations are in `evidence/probe-results.md`.
5. A review of the I01/I02/R02 ETABS evidence and of the pending R02 Windows procedure. No native runs were made, as instructed.

**Not done:**
- no ETABS GUI or native interaction;
- no model access;
- no expenditure;
- no merge;
- no R2/R3 work.

**FD01–FD05 Rev04 were not available** (AUD-R1-015). Requirements are traced to the controlling documents that were available.

## 2. Principal results

### 2.1 Verified correct (independent)

48 engine quantities agree with the independent oracle:
- at 1e-9 relative for closed-form quantities;
- at 4e-7 (q_max) and 2e-5 (area) for the grid-oracle biaxial contact;
- at 2e-12 (U) for the brute-force punching optimum.

Quantities covered:
- reaction sign and moment transfer (row 3.3: M_y 270; F02: 324), including a rotated, elevated-support import;
- rigid contact, full and partial, uni- and biaxial;
- EV-02B load accounting (N′ 1778.208 / 2475.5808);
- GT01-SLS 0.950315, GT01-ULS 0.741582, GT02 0.075740;
- RC04 X+ U 1.0202541 (Method A → v_min);
- RC03 m_Ed and M_Rd;
- §9.8.2.2 (U 1.0617);
- RC11 w_k 0.4017 mm;
- RC10 2720 kN;
- RC09 at zero moment (U 0.10445);
- concentric punching RC06 (U 0.82268) and RC07;
- F02 bearing, face moment and one-way shear.

The engine preserves and reports computed failures. Row 8.8 gives `Blocked` with underlying RC04, RC11 and RC12 failures.

### 2.2 Defects

**HIGH:**
- **AUD-R1-001:** the concentric-punching scope is decided from the base first moments. A column moment balanced at the base by H·h is treated as concentric, and the Eq. 6.51 β is omitted. Probe D1 reproduces a **check-level false PASS**: engine U 0.9993 (PASS) where Eq. 6.51 gives 1.0542.
- **AUD-R1-002:** RC09 interface shear assumes full-area compression and full cohesion even when the column resultant lies outside the joint (probe D2: PASS, U 0.12, with e = 0.25 m > c/2). CES 149 §6.2.5(1) sets c = 0 under tension. No starter-bar tension check exists.
- **AUD-R1-003:** the live ETABS session is not protected. In I02 R4 the in-memory state (display selection, modified flag) changed and was not restored, and the API read-back is not a valid oracle (R02 F1).

**MEDIUM:**
- unmapped combinations are excluded silently (004);
- no favourable-permanent guard for resistances (005);
- toolchain reproducibility (006);
- self-referential A_s,min evidence (007);
- self-attested disposable authorization (008);
- gaps in native acceptance coverage (009).

**LOW and OBSERVATION:** items 010–015.

### 2.3 Latent nature of the false PASS

At this baseline **no footing can reach a final PASS** (AUD-R1-013):
- the candidate check sets are unapproved;
- RC03, RC10 and GT03 are always Screening;
- seismic bearing is mandatory.

AUD-R1-001 and AUD-R1-002 are therefore not yet visible to users as a final verdict. They become live the moment the gates are closed, which is why they block release.

### 2.4 ETABS evidence review

- **Saved-file protection:** the I02 evidence is consistent and complete for saved-file protection, identity, gate refusals and numerical extraction.
- **Committed snapshots:** they hash to their recorded values. The working-tree CRLF variance is AUD-R1-010.
- **Option C:** the R02 analysis (F1, F2, H1–H3, options A/B/C) is sound, and option C is the correct target.
- **Pending procedure:** it is adequate as a diagnostic. `07-Native-ETABS-Acceptance.md` lists what is still required for acceptance: n = 2 on the key controls, option C as implemented, staleness, multi-support completeness, combination types, units, single instance, release-package audit, plug-in smoke and end-to-end.

### 2.5 Test quality

**Strengths:**
- broad coverage: 574 tests, 281 Core facts or theories across 21 files;
- precise assertions at the stated table precision;
- strong refusal and blocking coverage.

**Weaknesses:**
- expected values are mostly developer-generated (C04 tables, EV benchmarks), not independent;
- no tests exist for the two HIGH scenarios;
- one benchmark claims engine agreement it never exercised (007).

Passing the suite is not evidence of compliance. The audit oracle is offered as an independent CI benchmark (CI-12).

## 3. Disposition

**NOT QUALIFIED** for R1 release at 9e8ecda.

**Reasons:**
- two HIGH engineering defects (false PASS paths);
- an unresolved HIGH protection failure in the ETABS integration;
- a non-reproducible build;
- twelve open project release gates, under which R1 cannot produce a verified design.

**Conditions for CONDITIONALLY QUALIFIED:**
- CI-1 to CI-4 are implemented and pass a delta audit;
- NA-01 to NA-11 pass on Windows;
- the PO decides on AUD-R1-004, 005, 007 and 011;
- release gates 1–12 are closed.

**Outstanding gates:**
1. CES national choices;
2. CES 160-5;
3. geotechnical basis;
4. eccentric punching method;
5. analytical domain calibration;
6. self-weight provenance at import;
7. the RC04 actual-stress decision;
8. keyed parameter rows;
9. native ETABS;
10. 3.3/8.8 sign-off;
11. production profile authorization;
12. Batch 11B / final R1 acceptance.

## 4. Deliverables

| No. | Deliverable | File |
|---|---|---|
| 1 | This report | `audit/r1/01-Audit-Report.md` |
| 2 | Findings register | `audit/r1/02-Findings-Register.md` |
| 3 | Verification and benchmark evidence | `audit/r1/03-Verification-Evidence.md`, `audit/r1/evidence/probe-results.md`, `audit/r1/oracle/`, `audit/r1/probe/` |
| 4 | Compliance matrix | `audit/r1/04-Compliance-Matrix.md` |
| 5 | Release readiness | `audit/r1/05-Release-Readiness.md` |
| 6 | Corrective instructions | `audit/r1/06-Corrective-Instructions.md` |
| 7 | Native ETABS acceptance | `audit/r1/07-Native-ETABS-Acceptance.md` |

**Delta review:** no developer commits after 9e8ecda existed at the time of the audit. Any later commit requires a separate delta review against this register.
