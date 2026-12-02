# Batch 01 report: D1 units and verdicts, D3 tolerance registry, D4 load transfer, plus P0-01 QA

| | |
|---|---|
| Branch | `dev/batch-01-d1-d3-d4`, created from `dev/p0-01-corrections` @ `88a6557`. Original submission `023a817`; corrections after PM review #5 in the following commit (§7). **Not merged.** |
| Preserved | `dev/p0-01-environment-ownership` @ `9820064` and `dev/p0-01-corrections` @ `88a6557`, both untouched. P0-01 evidence (`evidence/P0-01/**`) untouched. |
| Gates | P0-01 live Windows/ETABS acceptance remains **BLOCKED**. P0-02 has **not** been started. No ETABS, CSI, Windows or live-model gate was changed. |
| Environment | Ubuntu 24.04 x86_64, .NET SDK 8.0.134. No paid services used. |

## 1. Completion status

| Item | Status | Implementation |
|---|---|---|
| **D1:** typed units, validated conversions, unrounded utilization, verdicts | **Complete** | `src/Ksd.Domain/Units.cs`, `src/Ksd.Domain/Checks.cs` |
| **D3:** versioned tolerance registry TOL-T01 to TOL-T11 | **Complete** | `src/Ksd.Domain/Tolerances.cs` |
| **D4:** pure load transfer, F = ΣFi, M = Σ(Mi + ri × Fi) | **Complete** | `src/Ksd.Engineering/LoadTransfer.cs` |
| **QA 1:** file-identity fallback with a file ID on one side only | **Defect confirmed and fixed** | `src/Ksd.Abstractions/SourceContracts.cs`, `src/Ksd.Application/SourceProtectionCheck.cs` |
| **QA 2:** observation errors escaping without an evidence record | **Defect confirmed and fixed** | `src/Ksd.Application/SourceProtectionCheck.cs` |

### D1 design
- **Quantity types:** `Force` (kN, N), `Length` (m, mm), `Moment` (kN·m, N·mm), `Stress` (kPa = kN/m², MPa = N/mm²), `Area` (m², mm²) and `LineLoad` (kN/m = N/mm).
- **Precision:** a value is stored in the unit it was created with and read back unchanged in that unit. A conversion is one multiply or divide by an exactly representable power of ten, done only on request; the result is **correctly rounded, not exact in general** (corrected after review #5). There is no display rounding. Round-trip error is ≤ 2 ulp, tested on 100,000 random values.
- **Validation:** NaN and ±∞ are rejected; overflow in conversions or arithmetic throws `OverflowException` (added after review #5). Mixed-unit arithmetic and derived operations are covered (stress × area, force × length, moment ÷ length, force ÷ area). Equality works across units; the hash is constant so that the equality/hash contract always holds.
- **Utilization:** `Utilization.Of(demand, resistance)`, compared **exactly** with U ≤ 1.0 in binary64. No rounding, and no registry tolerance is ever applied. A non-positive or non-finite resistance, or a negative demand, gives no utilization and can never PASS.
- **Status vocabularies:**
  - Engineering check status `CheckStatus`: PASS, FAIL, BLOCKED, NOT VERIFIED, NOT APPLICABLE.
  - Test-execution status `TestStatus`: PASS, FAIL, BLOCKED, NOT RUN, NOT APPLICABLE.

  These are distinct types, and a test asserts the separation.
- **Check precedence:** BLOCKED > NOT VERIFIED (missing inputs or no utilization) > FAIL (U > 1, including screening) > NOT VERIFIED (screening with U ≤ 1) > PASS. NOT APPLICABLE requires a documented reason.

### D3 design
- **Values:** transcribed exactly from FD-04 Rev 0.4 §2 and stored with the `TOL-` prefix (legacy IDs such as `T01` are rejected).
- **Kinds:** Relative, ScaledResidual, RelativeChange, InvestigationTrigger, AbsoluteUtilization, AbsoluteLengthMm.
- **Floors:**
  - Only TOL-T01 has a specified floor: 1e-6 in kN, kN·m, kPa or mm, with the unit **declared at every call site** (interpretation from E11 §5, conditionally accepted; see §7).
  - TOL-T02/T03/T04–T08/T11 require a **fixture-declared floor**. Without one the outcome is `Undecidable`, never `Within`. **No thresholds were invented.**
  - TOL-T09 and TOL-T10 need no floor.
- **Scaled residuals:** every component is checked separately; force ÷ Σ|applied forces|, moment ÷ (force scale × characteristic length); no combined norm, no cancellation.
- **TOL-T07** needs three values (two successive refinements). **TOL-T08** returns only InvestigationRequired or NoInvestigationRequired, never pass. **TOL-T09** additionally requires the same verdict on both sides of U = 1.
- `IsEngineeringAcceptanceLimit` is false for every entry: these tolerances are kept separate from engineering acceptance.

### D4 design
- **Types:** `Vec3`, `Point3` (m), `ForceVector` (kN), `MomentVector` (kN·m), `PointAction` (six signed components plus point and source ID), `Rotation3` (orthonormal, right-handed, validated to 1e-12) and `Frame` (origin plus rotation; p' = R(p − o), v' = Rv).
- **Operations:**
  - `Resultant`: F = ΣFi; M_O = Σ[Mi + (ri − O) × Fi].
  - `TransferTo` (reference change).
  - `Residual` and `ForceScale` (feeding TOL-T04/T05/T06).
  - `VerticalResultantLocation` (x = Ox + M_Oy/n, y = Oy − M_Ox/n).
- `Negated()` exists but is never applied implicitly. **No ETABS reaction sign, table field or API behaviour is assumed.**

## 2. QA findings (P0-01 code)

| # | Finding | Confirmed? | Correction | Regression tests |
|---|---|---|---|---|
| Q1 | `FileIdentity.SameFileAs` fell back to a path comparison when only one identity had a file ID, which silently weakened the check | **Yes** | Fails closed: if exactly one side has a file ID, `SameFileAs` returns false. The check blocks with "Identity methods differ" and makes no further API calls. | `QA_identity_with_file_id_on_one_side_only_fails_closed`, `QA_mixed_identity_methods_block_the_check` |
| Q2 | Exceptions from the fingerprinter, file-identity resolver or process observer (other than the caught IO types) could escape `Run()`. The smoke tool would then write an empty report and the evidence collected so far was lost. | **Yes** | All observation-port calls are wrapped (`Observe`, `ObserveProcesses`). Failures are logged, named in `MissingEvidence` and prevent PASS. A failure before the session blocks without attaching. Process-identity evaluation runs only when both observations exist. | `QA_fingerprinter_exception_after_session_is_recorded_not_escaped`, `QA_process_observer_exception_after_session_is_recorded_not_escaped`, `QA_process_observer_exception_before_session_blocks_without_attach`, `QA_resolver_exception_is_recorded_and_blocks` |

## 3. Files changed (relative to `88a6557`)

| Change | File |
|---|---|
| Added | `src/Ksd.Domain/Ksd.Domain.csproj`, `src/Ksd.Domain/Units.cs`, `src/Ksd.Domain/Checks.cs`, `src/Ksd.Domain/Tolerances.cs` |
| Added | `src/Ksd.Engineering/Ksd.Engineering.csproj`, `src/Ksd.Engineering/LoadTransfer.cs` |
| Added | `tests/Ksd.Core.Tests/Ksd.Core.Tests.csproj`, `D1_UnitsAndChecksTests.cs`, `D3_ToleranceRegistryTests.cs`, `D4_LoadTransferTests.cs`, `CoreDependencyTests.cs` |
| Modified | `src/Ksd.Abstractions/SourceContracts.cs` (Q1), `src/Ksd.Application/SourceProtectionCheck.cs` (Q1, Q2), `tests/Ksd.P0.Tests/SourceProtectionCheckTests.cs` (6 QA tests), `KSD.FoundationDesigner.sln` (3 projects added) |
| Added | `evidence/batch-01/*` (logs and TRX), `outputs/Batch-01-Report.md` |

## 4. Test commands and results (raw logs in `evidence/batch-01/`)

| # | Command | Exit code | Result |
|---|---|---|---|
| 1 | `dotnet --version` | 0 | 8.0.134 |
| 2 | `dotnet restore KSD.FoundationDesigner.sln` | 0 | restored |
| 3 | `dotnet build KSD.FoundationDesigner.sln -c Release --no-restore --no-incremental` | 0 | **0 warnings, 0 errors** (10 projects) |
| 4 | `dotnet test tests/Ksd.Core.Tests -c Release --no-build` | 0 | **48 passed, 0 failed** (D1 23, D3 12, D4 11, dependency 2; theory cases counted individually) |
| 5 | `dotnet test tests/Ksd.P0.Tests -c Release --no-build` | 0 | **55 passed, 0 failed** (49 previous + 6 QA) |
| 6 | Compile-shape check of the guarded ETABS branch (stub; not the CSI API) | 0, 0 | compiles; internal consistency only |

**Total: 103 passed, 0 failed.**

Key fixture results:
- **E02-T01:** F = (20, 0, −1500) kN; M = (0, 2720, 0) kN·m (35 + 2685); x = 1.813333 m. All within TOL-T01.
- **C02-03:** U = 0.999999 → PASS; U = 1.000001 → FAIL (shown in full precision, "1.000001"). Exactly 1.0 → PASS; the next representable value above 1.0 → FAIL.
- **FD-05 §4:** demand 4 MPa against the 0.4 screen gives FAIL with U = 1.114082…; against 0.5 it gives NOT VERIFIED (screening only) with U = 0.891266…

Invariance tests (seeded random, hundreds of cases):
- reference change via `TransferTo` equals the direct resultant;
- the negated resultant closes equilibrium within TOL-T04;
- rigid translation leaves moments unchanged;
- frame rotation commutes with the resultant (round trip included);
- a 90° plan rotation gives the correct signs.

## 5. Open items and limitations

1. **TOL-T01 floor unit:** conditionally accepted by the PM (review #5 item 3). It is now enforced with explicit unit metadata and the provenance recorded in the registry; formal confirmation is still pending.
2. **TOL-T08 base:** |FEM| is used as the nominated reference for this provisional diagnostic only (review #5 item 4). It is marked provisional, and the scale and floor are reported with every result.
3. Fixture-specific floors for TOL-T02–T08/T11 must be declared per fixture when those tests are written. None exists yet, by design.
4. **Unchanged blockers:**
   - P0-01 live acceptance (Windows, ETABS, CSI API);
   - controlled CES verification (C02-01);
   - PD decisions (punching face 0.4/0.5, EC7 design approach, cover, EN 1998-5).

## 6. Recommended next batch

Independent of ETABS, fixture-backed, no gated assumptions:
- **D5:** rigid full-contact and compression-only biaxial contact solver (FD-03 §4). Oracles: V01, V07, E04-03, plus the exact reference Qx = Qy = 600 → pmax = 470.211243 kPa, A = 8.683389 m². Residuals via TOL-T04.
- **D7:** persistence schema (SQLite), immutable snapshots and revisions (P1-01/02).
- **D2:** code-profile record mechanism with pending-decision values stored as flagged data (no disputed value activated).

## 7. Corrections after PM review (issue #5, review of `023a817`)

The PM verdict was **CHANGES REQUIRED**. The PM checked the unit-conversion exponent direction and found it **not a defect**; it was left unchanged.

| Item | Review request | Correction | Regression tests (`tests/Ksd.Core.Tests/Review05_RegressionTests.cs`) |
|---|---|---|---|
| R1 | Explicit unit fixtures, derived operations, documented equality/hash limitation; don't claim exact powers of ten | Fixtures: 1 kN = 1000 N; 1 kN·m = 10⁶ N·mm; 1 MPa = 1000 kPa; 1 m = 1000 mm; 1 m² = 10⁶ mm²; 1 kN/m = 1 N/mm, in both directions. Derived operations tested in both unit systems. The precision and hash/equality documentation is corrected: conversion is "correctly rounded, not exact"; equality is bit-exact after conversion, so engineering comparisons must use the registry. | `Review05_R1_UnitFixtures` (3) |
| R2 | Utilization overflow from finite inputs; non-finite results in unit types | `Utilization.Of` returns null for a non-finite quotient, so the check is **NOT VERIFIED** (never PASS, never FAIL with U = ∞). Unit conversions and every arithmetic or derived operation throw `OverflowException` on overflow to ±∞. | `Review05_R2_Overflow` (2) |
| R3 | TOL-T01 floor: canonical units, explicit unit metadata, no silent kN/N mixing | Confirmed against source: FD-04 §2 says "dimensional floor 10⁻⁶" (no unit), and E11 §5 / FD-03 §9.5 say "floors 1e−6 kN, kNm, kPa or mm as appropriate". New `FloorUnit` enum (kN, kN·m, kPa, mm). A T01 comparison **without unit metadata is Undecidable**. Typed overloads for Force, Moment, Stress and Length convert to the floor's unit first. Provenance is recorded in `ToleranceEntry.FloorProvenance` as "conditionally accepted". | `Review05_R3_T01FloorUnits` (4) |
| R3b / R5 | `ResolveFloor` must not let a caller loosen the specified T01 floor | A declared floor **above** 1e-6 gives Undecidable ("not permitted"); a tighter one is allowed and reported. | in R3 tests |
| R4 | TOL-T08: provisional; expose scale and floor; FEM = 0, invalid floors, near-zero FEM | Entry marked `Provisional`. Every result carries `Scale` (|FEM|), `FloorUsed` and `Limit`. FEM = 0 with no positive floor gives Undecidable. Negative, NaN or ∞ floors give Undecidable. For a near-zero FEM value the floor governs. | `Review05_R4_T08` (5) |
| R5 | Validate floors and scales in `CheckAnalyticalVsFem`, `CheckMeshConvergence`, `CheckResidual`; overflow of force scale × length | Every declared floor must be finite and ≥ 0, otherwise Undecidable. `CheckResidual` rejects null collections, invalid scales or floors, and overflow of the moment scale (Undecidable, never Within). Zero scale with a zero floor gives Undecidable. A relative difference that overflows gives Undecidable. | `Review05_R5_FloorAndScaleValidity` (12) |
| R6 | D4: reject non-finite resultants from sum or cross-product overflow; zero and near-zero vertical force; horizontal-force lever arms | `Resultant` and `TransferTo` accumulate in doubles and throw `OverflowException` ("Non-finite resultant…") on overflow. `VerticalResultantLocation` returns null for Fz ≥ 0 **or** a non-finite location (near-zero Fz); no threshold invented. Lever-arm fixtures: Fx at z = +0.5 → My = +5; Fy at z = −0.4 → Mx = +4; reversed force reverses the sign; combined vertical load shifts the location (x = 0.01 m). Signs preserved; no ETABS assumption. | `Review05_R6_LoadTransfer` (6) |

Existing TOL-T01 call sites in D3/D4 tests now pass explicit units. Resultant locations are compared in millimetres.

### Corrected evidence (`evidence/batch-01-corrections/`; the original `evidence/batch-01/` is unchanged)

| # | Command | Exit code | Result |
|---|---|---|---|
| 1 | `dotnet --version` | 0 | 8.0.134 |
| 2 | `dotnet restore KSD.FoundationDesigner.sln` | 0 | restored |
| 3 | `dotnet build KSD.FoundationDesigner.sln -c Release --no-restore --no-incremental` | 0 | **0 warnings, 0 errors** |
| 4 | `dotnet test tests/Ksd.Core.Tests -c Release --no-build` | 0 | **80 passed, 0 failed** (48 previous + 32 review #5 regressions) |
| 5 | `dotnet test tests/Ksd.P0.Tests -c Release --no-build` | 0 | **55 passed, 0 failed** |

**Total: 135 passed, 0 failed.** This is developer-run evidence, not independent execution.

**Files changed in the correction commit:**
- `src/Ksd.Domain/Units.cs`, `src/Ksd.Domain/Checks.cs`, `src/Ksd.Domain/Tolerances.cs`, `src/Ksd.Engineering/LoadTransfer.cs`;
- `tests/Ksd.Core.Tests/D3_ToleranceRegistryTests.cs`, `tests/Ksd.Core.Tests/D4_LoadTransferTests.cs` (explicit units);
- `tests/Ksd.Core.Tests/Review05_RegressionTests.cs` (new);
- `evidence/batch-01-corrections/*`;
- this report.

**Gates unchanged:** P0-01 live Windows/ETABS acceptance remains BLOCKED; P0-02, D5, D7 and D2 have not been started; nothing is merged. `9820064`, `88a6557` and `023a817` are preserved.

## 8. Final numerical hardening (PM review of `6c60324`)

| # | Correction | Regression tests (`tests/Ksd.Core.Tests/Hardening01_RegressionTests.cs`) |
|---|---|---|
| H1 | `CheckMeshConvergence`: a non-finite relative change from finite inputs (difference overflow, or division by a tiny previous value) gives **Undecidable**. The zero-previous-value floor path decides explicitly (Exceeds or Within). | `H1_*` (3) |
| H2 | `CheckResidual`: empty force or moment collections give **Undecidable**. The new `requireCompleteVector` option demands exactly 3 force + 3 moment components for six-component equilibrium; the D4 equilibrium test uses it. | `H2_*` (6, theory cases included) |
| H3 | `LoadTransfer.ForceScale`: non-finite accumulation throws `OverflowException` (within or across actions); a null input is rejected. | `H3_*` (3) |

Two existing tests that passed an empty moment collection now pass `{ 0.0 }`, with the same intent. A test-authoring error (E02-T01 force scale is 1540, not 1530) was found and corrected during this step.

**Evidence** (`evidence/batch-01-hardening/`; earlier evidence folders unchanged):
- restore, build and tests all exit 0;
- build `--no-incremental`: **0 warnings, 0 errors**;
- core tests **92 of 92** (80 + 12 new); P0-01 tests **55 of 55**;
- **total 147 passed, 0 failed** (developer-run).

Files changed: `src/Ksd.Domain/Tolerances.cs`, `src/Ksd.Engineering/LoadTransfer.cs`, `tests/Ksd.Core.Tests/D3_ToleranceRegistryTests.cs`, `tests/Ksd.Core.Tests/D4_LoadTransferTests.cs`, `tests/Ksd.Core.Tests/Hardening01_RegressionTests.cs` (new), `evidence/batch-01-hardening/*`, and this report.

Gates are unchanged: P0-01 live acceptance is BLOCKED; P0-02, D5, D7 and D2 have not been started; nothing is merged.
