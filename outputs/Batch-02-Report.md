# Batch 02 report: D5 rigid contact solver, D7 SQLite persistence, D2 code-profile infrastructure

| | |
|---|---|
| Branch | `dev/batch-02-d5-d7-d2`, created from the accepted Batch 01 baseline `8f2b4e1`. **Not merged.** |
| Preserved | All earlier branches, commits and evidence folders, unchanged. |
| Gates | P0-01 live Windows/ETABS acceptance remains **BLOCKED**. P0-02 has not been started. No ETABS operation was performed and no model was touched. |
| Environment | Ubuntu 24.04 x86_64, .NET SDK 8.0.134, Microsoft.Data.Sqlite 8.0.11 (free NuGet package). Developer-run evidence. |

## 1. Status

| Workstream | Status | Implementation |
|---|---|---|
| **D5:** rigid rectangular contact | **Complete** (mathematical solution only; not engineering acceptance) | `src/Ksd.Engineering/RigidContact.cs` |
| **D7:** SQLite persistence | **Complete** (P1-01/P1-02 core schema) | `src/Ksd.Persistence/` (new project) |
| **D2:** code-profile infrastructure | **Complete**; disputed values not activated | `src/Ksd.Domain/CodeProfiles.cs` |

### D5 (FD-03 §4, E04 §4–5, ETD-03)
- **Inputs:** typed `L`, `B`, `N` (downward > 0) and the first moments `Qx = ∫x q dA`, `Qy = ∫y q dA` about the plan centroid. `FromResultantAtBaseCentroid` maps a D4 resultant transferred to the base centroid (N = −Fz, Qx = M_y, Qy = −M_x).
- **Full contact:** linear formula when the minimum corner pressure is ≥ 0.
- **Partial contact:** the plane q = A + Bx·x + By·y is clipped to its positive half-plane (Sutherland–Hodgman), and (A, Bx, By) are solved by **safeguarded Newton** iteration with backtracking line search. The integrals are **exact** polygon moments (Green's theorem), and the Jacobian is the active-polygon moment matrix.
  - Internal target: scaled residual 1e-12.
  - Acceptance: an independent final **TOL-T04** check with force residual {∫q − N} and moment residuals {∫xq − Qx, ∫yq − Qy}, scales N and N·max(L, B).
  - A tensile-vertex check on the contact polygon is also run.
  - **Negative pressures are never clipped without re-solving equilibrium.**
- **Outputs:** status, plane coefficients, contact polygon, area, contact fraction, pmax and its location, pmin (linear value for full contact, 0 for partial), linear minimum corner pressure, resultant location, the TOL-T04 result and the iteration count.
- **Statuses:** `FullContact`, `PartialContact`, `NoCompression` (N ≤ 0, uplift), `ResultantNotAdmissible` (resultant on or outside the base), `NonConvergence`, `InvalidInput`.
- `IsEngineeringAcceptance` is always **false**: bearing resistance, permissible contact percentage and rigid-method applicability remain separate checks.

### D7 (FD-02 §3; P1-01/P1-02)
- **Migrations:** versioned (`schema_migrations` with SHA-256 checksum). Each migration runs in one transaction; a failing migration rolls back fully. A checksum mismatch with an applied migration, or a database newer than the build, is rejected.
- **Tables:** `project`; `source_snapshot` (content-addressed by SHA-256, deduplicated, change detection via `HasChanged`, corruption check on read); `code_profile` (canonical text and hash); `design_revision` (Draft → Approved, parent link for descendants); `check_result` (status, unrounded utilization, basis, reason, clause).
- **Database-level triggers:**
  - snapshots, profiles and results cannot be updated or deleted;
  - revisions are never deleted, and approved revisions are immutable;
  - a Draft revision permits only the approval transition;
  - results can be added only to Draft revisions;
  - a revision's parent and snapshot must belong to the same project.
- `AddResults` is all-or-nothing in one transaction.
- `Trace(resultId)` returns the snapshot ID and SHA-256, the profile hash, ID and version, and the engine version.
- No ETABS or UI dependency (tested).

### D2 (FD-05 §2, §9, §10)
- **Immutable profile:** `CodeProfile` holds an ID, version, jurisdiction and parameters, plus a deterministic canonical text and SHA-256 hash.
- **Parameter records:** each `ParameterRecord` has an ID, name, value (null when unknown, never zero-substituted), unit, standard, clause, `SourceType` (the FD-05 §2 categories plus PendingDecision), provenance, pending-decision ID, candidate values (informational only), an engineer-confirmation requirement and record, and applicability.
- **Resolution classes:**
  - **Resolved:** controlled verified, or a confirmed project default or override.
  - **Provisional:** observed, reported, baseline or provisional values, or anything unconfirmed where confirmation is required.
  - **Unresolved:** pending decision or missing value.
- **Engineer confirmation:** `Confirm()` returns a **new** version with a new hash, leaving the original unchanged. A pending decision cannot be confirmed into a value. An override requires a confirmation record.
- **`ProfileGate`** prevents a final PASS (and a final FAIL verdict) when required parameters are unresolved: → **BLOCKED**; provisional → **NOT VERIFIED**. The computed status is retained as screening, and BLOCKED, NOT VERIFIED or NOT APPLICABLE results are never upgraded.
- **Seed `ETH-EC-2015`:**
  - Values observed in the uncontrolled CES copies are `PublicObserved`: αcc, αct, γc, γs, C_Rd,c, k1 (shear 0.15, punching 0.1), concrete weight 25 kN/m³, γRd 1.0/1.2.
  - **No parameter is ControlledVerified**, because C02-01 is blocked.
  - **Pending decisions preserved with null values:** P10 punching-face coefficient (PD-1; candidates 0.4/0.5), P11 k_max (PD-1), P12 EC7 design approach (PD-2), P13 cover casting condition (PD-3), P14 EN 1998-5 adoption (PD-4).
  - Consequence: no final PASS is possible with this profile yet. That is the intended FD-05 behaviour, not a defect.

## 2. Key benchmark results (D5, all within TOL-T01 in kPa unless stated)

| Benchmark (source) | Inputs | Result |
|---|---|---|
| V01 / T03 (FD-04) | 3 × 3 m, N 1800 kN, Qx 1200 kN·m | Partial contact; pmax **480 kPa**; area **7.5 m²** (83.33 %); contact from x = −1.0 m; e = 0.666667 m |
| T02 (FD-04) | Qx 900 kN·m | Full contact at the boundary; pmax **400**, pmin **0** |
| T01 (FD-04) | concentric | **200 kPa** uniform |
| V07 / T05 (FD-03 §9) | Qx = Qy = 450 kN·m | Full contact; corners **0 / 200 / 200 / 400** |
| V07 extension | Qx = Qy = 600 kN·m (inputs FD-03 §9; reference values from the advisor's independent oracle, not a controlled document) | Partial contact; linear min −66.6667; pmax **470.211243 kPa**; area **8.683389 m²** |
| E04-03 (FD-03 §4) | N 900 kN, Qx = Qy = 675 kN·m | Triangle recovered: pmax **600 kPa**, area **4.5 m²**, coefficients (0, 200, 200) |
| T04 (FD-04) | Qx 2700 kN·m | `ResultantNotAdmissible` |

Additional tests:
- **Independent analytical fixtures:** 200 random uniaxial closed-form cases (t = 3(L/2 − e), pmax = 2N/(Bt)) in both directions, and 200 random full-contact cases.
- **Independent quadrature** (1600² grid) of a biaxial partial solution.
- **Mirror and swap symmetry**, and **90° plan-rotation invariance**.
- **Boundary transition:** full contact on 6ex/L + 6ey/B = 1, partial contact just beyond, pmax continuous.
- **400 random admissible resultants** up to 99.5 % of the half-dimensions: all converge with TOL-T04 met.
- **Invalid inputs:** N ≤ 0, L/B ≤ 0, NaN, null.

## 3. Build and tests (`evidence/batch-02/`)

| Command | Exit code | Result |
|---|---|---|
| `dotnet restore KSD.FoundationDesigner.sln` | 0 | restored |
| `dotnet build KSD.FoundationDesigner.sln -c Release --no-restore --no-incremental` | 0 | **0 warnings, 0 errors** (12 projects) |
| `dotnet test tests/Ksd.Core.Tests -c Release --no-build` | 0 | **122 passed** (Batch 01: 92; D5: 17; D2: 13) |
| `dotnet test tests/Ksd.Persistence.Tests -c Release --no-build` | 0 | **14 passed** (D7) |
| `dotnet test tests/Ksd.P0.Tests -c Release --no-build` | 0 | **55 passed** |

**Total: 191 passed, 0 failed.**

## 4. Defects and deviations found during the batch

1. **D5 precision (own finding, fixed before commit):** the Newton internal target of 1e-9 left the E04-03 area at 4.5000000017 m². It was tightened to 1e-12 (TOL-T04 acceptance unchanged).
2. **D5 degenerate polygon (own finding, fixed):** when the zero-pressure line passes exactly through corners, round-off produced near-duplicate polygon vertices. The reported polygon now removes consecutive vertices within 1e-9·max(L, B); the integrals use the unreduced polygon.
3. **Deviation (provenance):** the V07-extension reference values (470.211243 kPa, 8.683389 m²) are not in a controlled document. FD-03 §9 gives only the inputs and requires a nonlinear solution. The values come from the advisor's independent oracle.
4. **Deviation (scope):** contact area and contact fraction are compared to 6 decimals in tests, because TOL-T01 defines floors only for kN, kN·m, kPa and mm, not m²; no area tolerance was invented.
5. No regression was found in Batch 01 or P0-01 code.

## 5. Pending decisions and blockers

- **PD-1:** punching face coefficient (0.4 vs 0.5) and k_max. **PD-2:** EC7 design approach. **PD-3:** cover casting condition. **PD-4:** EN 1998-5 adoption. All are stored as unresolved parameters, and the gate blocks dependent final results.
- **C02-01:** controlled CES verification is still blocked, so all code values remain provisional and no final engineering PASS is possible yet.
- **Static ULS and seismic partial-contact acceptance policy** (FD-01 SRS-06): D5 reports the contact fraction, but no permissible limit is applied (decision pending).
- **Rigid-method applicability** (C01 calibration) is not part of D5: the analytical-final domain is still empty, so FEM routing remains mandatory.
- **P0-01 live acceptance:** BLOCKED.

## 6. Recommended next assignment

Pure and fixture-backed, with no gated assumptions:
1. **Analytical sizing and contact integration:** weight, backfill and gross/net accounting (FD-03 ETD-02), feeding D5. Net-reference handling only where the geotechnical report basis is supplied.
2. **RC resistance core:** one-way shear (EC2 §6.2.2) and concentric footing punching search (Eq. 6.47–6.50) as screening checks through `ProfileGate`, against the E05/C04/V08 oracles. Face crushing stays blocked by PD-1.
3. **Persistence integration:** store D5 and RC results with snapshot and profile traceability.

## 7. Corrections after PM review (Batch 02 @ `09b6042`)

| # | Review item | Correction | Regression tests |
|---|---|---|---|
| 1 | D5: guard non-finite intermediates | `Solve` wraps the computation: unit-guard exceptions (`ArithmeticException`, `ArgumentOutOfRangeException`) become **InvalidInput**. Geometry (A, Ix, Iy), coefficients, the linear minimum and the equilibrium scales must be finite and positive, otherwise InvalidInput. Non-finite Newton residuals or moments are treated as rejected steps. A non-finite final recomputation gives **NonConvergence**. | `Review06_D5_Guards.Extreme_finite_inputs_*` (6 cases: overflow and underflow of N/A, plan area, B·L³, partial-contact integrals) |
| 2 | D5: validity before success | Mathematical validity is returned only when the contact area > 0, 0 < fraction ≤ 1 (round-off allowance 1e-12; reported value capped at 1), and pmax is finite and ≥ 0. Otherwise NonConvergence. | `Every_valid_result_has_positive_area_fraction_in_0_1_and_finite_nonnegative_pmax` (500 random cases, 6 orders of magnitude) |
| 3 | D5: wording | The production check is described as a **final equilibrium recomputation** on the final polygon (same exact polygon-integral routine), not an independent integrator. The independent quadrature benchmark test is retained unchanged. | existing `Partial_contact_equilibrium_checked_by_independent_quadrature` |
| 5 | D7: no public raw SQL | `ExecuteRaw` and `AddRawResults` are **removed** from `KsdStore`. Tampering tests use their own separate SQLite connection inside the test project. | `Raw_sql_is_not_part_of_the_production_api` |
| 6 | D7: A → B → A | Migration 2 adds `input_state` (a mutable pointer to the current, immutable, deduplicated snapshot) and an append-only `input_state_history`. `HasChanged` compares against the **current** state, and `GetCurrentSnapshotId` and `GetInputHistory` are added. | `A_B_A_sequence_tracks_the_current_input_and_keeps_deduplication` |
| 7 | D7: `INSERT OR REPLACE` | REPLACE deletes conflicting rows **without** firing DELETE triggers by default. Migration 2 adds BEFORE INSERT guards on snapshots, profiles, revisions, results and input history that abort any colliding insert on any connection, plus a unique (revision, check) key. `PRAGMA recursive_triggers = ON` is set on store connections as defence in depth. | `Insert_or_replace_cannot_bypass_immutability` (5 REPLACE attempts, all refused, data unchanged) |
| 8 | D2/D7: gate on persistence | New `CheckDefinition` (check ID, clause, **required parameter IDs**). `ProfileGate.Apply(definition, result, profile)` is the only public gate, and the caller-list overload is private. `KsdStore.AddResults(revision, profile, (definition, result)…)` verifies the profile hash against the revision, gates every result, and stores the **gated** status plus the computed status and the required, unresolved and provisional parameter lists. A result whose check ID differs from its definition is rejected. | `Persisted_results_pass_through_the_profile_gate_using_definition_requirements`, `Result_must_match_its_definition_and_revision_profile`, `Review06_D2_CheckDefinitions` (3) |
| 9 | D7: approval ≠ compliance | `KsdStore.ApprovalMeaning` documents that approval records approval of the revision record only. New `GetComplianceSummary(revision)` derives compliance solely from the gated statuses; `AllChecksPass` requires ≥ 1 result, all PASS or documented NOT APPLICABLE. Approval changes no stored status. | `Approval_does_not_imply_engineering_compliance`, `Compliance_requires_at_least_one_result` |

Schema: version **2** via a new migration; migration 1 is unchanged (checksum preserved), and an upgrade from v1 is tested (`Version_1_database_upgrades_to_version_2`).

### Evidence (`evidence/batch-02-corrections/`; `evidence/batch-02/` unchanged)

| Command | Exit code | Result |
|---|---|---|
| `dotnet restore KSD.FoundationDesigner.sln` | 0 | restored |
| `dotnet build KSD.FoundationDesigner.sln -c Release --no-restore --no-incremental` | 0 | **0 warnings, 0 errors** |
| `dotnet test tests/Ksd.Core.Tests -c Release --no-build` | 0 | **133 passed** (122 + 11 new) |
| `dotnet test tests/Ksd.Persistence.Tests -c Release --no-build` | 0 | **22 passed** (rewritten to the gated API; 14 → 22) |
| `dotnet test tests/Ksd.P0.Tests -c Release --no-build` | 0 | **55 passed** |

**Total: 210 passed, 0 failed** (developer-run).

Files changed: `src/Ksd.Engineering/RigidContact.cs`, `src/Ksd.Domain/CodeProfiles.cs`, `src/Ksd.Persistence/KsdStore.cs`, `tests/Ksd.Core.Tests/D2_CodeProfileTests.cs` (definition-based gate), `tests/Ksd.Core.Tests/Review06_RegressionTests.cs` (new), `tests/Ksd.Persistence.Tests/D7_PersistenceTests.cs`, `evidence/batch-02-corrections/*`, and this report.

Gates are unchanged: P0-01 live acceptance is BLOCKED; P0-02 and the next engineering batch have not been started; nothing is merged.

## 8. Final integration hardening (PM review of `479fa66`)

| # | Correction | Regression tests |
|---|---|---|
| 1 | **Authoritative check definitions.** `CheckDefinition`, `MandatoryCheckSet` and `CheckDefinitionRegistry` have **no public constructors**; production code can only use `CheckDefinitionRegistry.Controlled` (version `CDR-0.1 (FD-05 Rev 0.4)`). It contains only the mappings stated in FD-05 §3/§5: `RC04-ONE-WAY-SHEAR` {P03, P07, P08}, `RC06-PUNCHING-FOOTING` {P03, P09a, P09b} and `RC07-PUNCHING-FACE` {P01, P03, P10}. **No mapping was invented** for unimplemented checks. `ProfileGate.Apply(registry, result, profile)` gates an **unknown check ID to BLOCKED** (computed status retained as screening). `KsdStore.AddResults(revision, profile, results)` now takes results only and resolves definitions from the store's registry (controlled by default). Custom registries for tests are constructible only through `InternalsVisibleTo` for the two test assemblies. | `Hardening02_CheckDefinitionRegistryTests` (5); `Unknown_check_is_stored_blocked_and_wrong_profile_is_rejected`; `Controlled_registry_defines_no_mandatory_set_yet_so_compliance_is_not_verified` |
| 2 | **Compliance completeness.** `GetComplianceSummary(revision, mandatorySetId)` returns a `Verdict`. PASS (and `AllChecksPass`) requires all of: a **defined mandatory set**; **every mandatory check present**; every row with **gate evidence** (computed status and registry version; migration 3 adds `definition_registry_version`, null for legacy rows); every check **known** to the current registry with **unchanged required parameters**; and every gated status PASS or NOT APPLICABLE. Any FAIL gives FAIL, any BLOCKED gives BLOCKED, and otherwise incompleteness gives **NOT VERIFIED**. Reasons and the missing, unknown, changed and no-evidence lists are reported. Stored statuses are never modified (legacy PASS rows are preserved, not upgraded). The controlled registry defines **no mandatory set yet**, so production compliance is **NOT VERIFIED**. | `All_passing_results_are_not_compliance_without_a_defined_mandatory_set`, `Missing_mandatory_check_prevents_compliance`, `Legacy_result_without_gate_evidence_prevents_compliance_and_is_not_upgraded`, `Unknown_check_or_changed_requirements_prevent_compliance` |

Schema: version **3** via a new migration (migrations 1–2 unchanged; upgrade path tested).

### Evidence (`evidence/batch-02-hardening/`; earlier evidence unchanged)

| Command | Exit code | Result |
|---|---|---|
| `dotnet restore` / `dotnet build -c Release --no-restore --no-incremental` | 0 / 0 | **0 warnings, 0 errors** |
| `dotnet test tests/Ksd.Core.Tests` | 0 | **138 passed** |
| `dotnet test tests/Ksd.Persistence.Tests` | 0 | **27 passed** |
| `dotnet test tests/Ksd.P0.Tests` | 0 | **55 passed** |

**Total: 220 passed, 0 failed** (developer-run).

Files changed: `src/Ksd.Domain/CodeProfiles.cs`, `src/Ksd.Domain/Ksd.Domain.csproj` (test-only InternalsVisibleTo), `src/Ksd.Persistence/KsdStore.cs`, `tests/Ksd.Core.Tests/Hardening02_RegressionTests.cs` (new), `tests/Ksd.Core.Tests/Review06_RegressionTests.cs`, `tests/Ksd.Persistence.Tests/D7_PersistenceTests.cs`, `evidence/batch-02-hardening/*`, and this report.

**New open item:** the per-system mandatory check sets (F01–F06) must be defined from controlled documents (FD-01 SRS-26 / FD-04) before any compliance verdict can be PASS. D5 and the other accepted corrections are not reopened, and nothing is merged.
