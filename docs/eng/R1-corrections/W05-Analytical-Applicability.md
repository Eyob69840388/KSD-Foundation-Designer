# W05: Analytical method applicability (candidate criteria, gate 5)

- **Status:** AC-1 is **active** since R1-T8 (PO decision P5, 2026-12-19): `AnalyticalDomain` in the same file. The text below describes the study behind it. The FEM calibration and holdout set were not done.
  - overhang/h ≤ 2.0 (2.0 is inside): analytical method, peak contact pressure × 1.07 in the GT01 allowable-pressure checks. It is applied once and never to structural forces.
  - Above 2.0: the checks that use the linear pressure are NOT VERIFIED with "FEM required". A computed FAIL stays FAIL, and a check blocked by an unresolved parameter stays BLOCKED.
  - K_r (AC-2) is not evaluated. AC-3, E_c basis: the study used the gross (uncracked) E_c = 30 GPa, ν = 0.2. The report prints this.
  - The study covers concentric loads on square footings only. Eccentric loads and partial contact use the same limit without a calibration.
- **Date:** 2026-12-17.
- **Branch:** `dev/r1-audit-corrections`.
- **Implementation:** `src/Ksd.Engineering/AnalyticalApplicabilityCandidate.cs`. The classifier takes the limits from the caller.
- **Tests:** `tests/Ksd.Core.Tests/R1Audit_AnalyticalApplicabilityTests.cs`.
- **Diagnostic evidence:** `evidence/r1-corrections/w05/winkler_plate_study.py` and its `_output.txt`.

## Problem

KSD uses the rigid-footing contact model: linear pressure, with an exact partial-contact solution (EV-03). CES 158 §6.8 permits linear pressure for stiff foundations. Neither code gives a universal rigidity threshold (EV-03). The audit (A30, gate 5) requires an approved applicability domain, calibrated against a reference and checked on a holdout set.

## Candidate criteria (PO decisions)

| Id | Criterion | Candidate value | Basis |
|---|---|---|---|
| AC-1 | (projection beyond the support face)/h ≤ λ | λ = 2.0 | Common rigid-footing guidance. In the diagnostic study the peak pressure deviation is ≤ 6.3 % at λ ≤ 2.0 and ≤ 2.0 % at λ ≤ 1.5; the face moment is always conservative. |
| AC-2 | Relative stiffness K_r = (E_c/E_s)(h/L_max)³/12 ≥ K_min | K_min = 0.5, when E_s is declared | ACI 336.2R form. In the study, K_r ≥ 0.2 kept the peak pressure deviation ≤ 3.2 % and K_r ≥ 0.5 kept it ≤ 1.2 %. |
| AC-3 | E_c basis (gross or cracked) for AC-2 | gross; to be decided | A cracked section lowers K_r. A conservative choice uses the cracked or long-term E. |
| AC-4 | Outcome outside the domain | BLOCKED (structural checks) or NOT VERIFIED (missing E_s) | No silent PASS outside the domain. |

The classifier never returns "within" while any limit is unapproved or E_s is missing. An exceeded approved limit is always reported as "outside".

## Diagnostic study

The study is independent and reproducible, but it is **not** the calibration.

**Model:**

- Kirchhoff plate on bilateral Winkler springs, with free edges.
- Square footing, column 0.4 m, concentric N = 2000 kN.
- E_c = 30 GPa (gross), ν = 0.2.
- Discrete energy method on a 41 × 41 node grid.
- Parameter ranges:
  - L = 2–5 m;
  - h = 0.4–1.0 m;
  - k = 20, 50 and 100 MN/m³.

**Self-checks (in the output file):**

1. The 1-D discretisation agrees with the Hetényi closed form (free-free beam, central load) to within 1.3e-3 at n = 41. The error falls as O(h²).
2. In the rigid limit (E × 10⁶) the pressure is uniform to within 2e-4.
3. Mesh refinement from n = 31 to 51 changes the reported ratios by ≤ 0.2 %.

**Findings (concentric loading only):**

- **Column-face moment:** the flexible/rigid ratio is ≤ 0.9998 in every case. The rigid method is therefore conservative for flexure. The flexible pressure concentrates under the column, so the punching relief inside the perimeter and the one-way shear beyond d are also conservative under the rigid model (qualitative; not quantified here).
- **Peak contact pressure:** the rigid method under-estimates the peak by up to 6.3 % at λ ≤ 2, and by up to 170 % at λ = 5.75. In very flexible cases the corner pressure goes negative, meaning lift-off with bilateral springs. This matters for bearing checks that use the peak pressure rather than the effective-area average.

**Not covered (needed for gate 5):**

- eccentric and biaxial loading;
- partial contact;
- non-Winkler (continuum) soil;
- cracked stiffness;
- rectangular plans;
- a PO-approved FEM reference with TOL-T08 scale and floor;
- a holdout set.

## Activation path (not done)

Activation needs all of the following:

1. PO decisions AC-1 to AC-4.
2. A gate-5 calibration against an approved reference, plus a holdout set.
3. Wiring the classifier into the pipeline as a domain gate (BLOCKED or NOT VERIFIED outside the domain), with a regression test on the row 3.3 and row 8.8 fixtures. For the row 8.8 geometry, λ = 2.17 exceeds the candidate λ = 2.0, so that fixture would be flagged.

## Sizing and the limit (AUD-R1-030 and R1-T2c, 2026-12-21)

The sections above describe the state before activation. Gate 5 is active since R1-T8.

- **Preference (AUD-R1-030):** automatic sizing searches footings with overhang/h ≤ 2.0 first. It goes outside only when nothing inside is feasible.
- **Switch (R1-T2c):** the engineer can allow one footing to be outside the limit. The declaration needs a name and a reason; without both it has no effect.
  - **Off (default):** the search is the same as at `c3e9cdd`.
  - **On:** the preference is not applied to that footing. Sizing gives the lightest feasible footing, as before AUD-R1-030.
  - **Checks:** the switch does not reach the checks. Outside the limit, the pressure-dependent checks stay NOT VERIFIED (FEM required) with the switch on or off. A calculated FAIL stays FAIL.
  - **Groups:** a common footing in the first search must be inside the limit for every member without the declaration.
- **Project file:** schema `ksd.project/3`. Version 1 and 2 files open with the switch off, and their designs do not become STALE. Older builds refuse version 3 files, so they cannot drop the declaration.
- **Import:** a new import of the reactions does not carry the declaration over. The import list says so.
- **Reports:** the declaration is printed below the foundation schedule and in the geometry section of the footing report, only when it is on.
