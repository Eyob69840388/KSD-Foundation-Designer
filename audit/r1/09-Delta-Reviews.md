# KSD-FD R1: delta reviews of corrective commits

Each delta review is tied to an exact commit. A later commit on the same branch needs its own review.

## DR-01: `dev/r1-audit-corrections` @ ed33a69 (code commit bb38044, W03: CI-3 and CI-9)

| | |
|---|---|
| Reviewed | 2026-12-17, about 19:35Z (22:35 EAT) |
| Commits | bb38044 "R1-W03 (CI-3, CI-9): pin SDK/language version and protect evidence bytes"; ed33a69 (developer checkpoint file only) |
| Parent | a4e07aa (the audit commit). The audit files are unchanged (`git diff a4e07aa ed33a69 -- audit` is empty). |
| Engine source | No change to `src/` or `tools/` except the plug-in `LangVersion` line in its .csproj |
| Frozen? | **No.** The developer checkpoint lists W01, W02 and W04–W10 as TODO. This review covers ed33a69 only. |

### Changes

1. **`global.json`:** SDK 8.0.100 with `rollForward: latestFeature` and `allowPrerelease: false`. This selects the highest installed 8.0.x SDK (8.0.428 here) and never a new major version.
2. **`Directory.Build.props` and `Ksd.Etabs.Plugin.csproj`:** `LangVersion` is pinned at 12.0 instead of `latest`.
3. **`Batch08_SizingGroupingTests.cs:434`:** `ms.Reverse()` becomes `Enumerable.Reverse(ms)`.
   - This is a **test edit**. It is semantically identical: under C# ≤ 13, `ms.Reverse()` on an array binds to `Enumerable.Reverse`.
   - Not weakened: the assertion is unchanged.
4. **`.gitattributes`:** `evidence/** -text`, `audit/**/evidence/** -text` and `*.json.sha256 -text`.
5. **New test file `R1Audit_BuildAndEvidenceIntegrityTests` (5 tests):**
   - the SDK pin;
   - no floating `LangVersion`;
   - the `.gitattributes` rule;
   - byte-exact SHA-256 of the two I02 snapshots.

### Verification (independent)

| Check | Result |
|---|---|
| Full regression at ed33a69, SDK 8.0.428, Release | **579 passed**, 0 failed, 0 skipped (P0 106 = 101 + 5; Core 345, Persistence 31, Presentation 67, Reporting 30) |
| SDK 11.0.100 with `global.json` removed (scratch copy, `git archive`) | `Ksd.Core.Tests` builds with **0 errors** |
| Negative control: same copy with the pin and the Reverse fix reverted | **CS0023 reproduced** at `Batch08_SizingGroupingTests.cs(434,54)`, so the original failure is real and the correction removes it |
| Windows checkout with `core.autocrlf=true` at ed33a69 | `git check-attr text` gives `unset`; the row8 snapshot hashes to c18ede30… (the recorded value) |
| Audit probe at ed33a69 | Identical to baseline: 48 agree, 4 disagree (D1 ×3, D3 ×1), 13 observations. The engine is unchanged. |

### Disposition

| Item | Status |
|---|---|
| **AUD-R1-006 (CI-3)** | **CLOSED** at bb38044 |
| **AUD-R1-010 (CI-9)** | **CLOSED** at bb38044 |

**Residual observations:**
- The integrity test pins two specific evidence files. New evidence needs the same protection, which `.gitattributes` provides.
- A clone checked out before `.gitattributes` existed keeps CRLF copies until it is re-checked-out. This is operator guidance, not a defect.

**Still open (no corrective commit yet):** AUD-R1-001, -002, -003, -004, -005, -007, -008, -009, -011, -012, plus the overnight findings AUD-R1-016 to -019.

## DR-02: `dev/r1-audit-corrections` @ 89ed5a1 (W01: CI-1, AUD-R1-001)

| | |
|---|---|
| Reviewed | 2026-12-17, about 19:45Z |
| Commit | 89ed5a1e4991c66058348eb5d973f89ef5fa0a41 "R1-W01 (CI-1, AUD-R1-001): punching scope decided at the column-slab interface". Parent: ed33a69. |
| Audit files | Unchanged (`git diff a4e07aa 89ed5a1 -- audit` is empty) |
| Source changed | `LoadAccounting.cs` exposes the imported `StructuralAction`. `RcChecks.cs`: `ConcentricPunching.InterfaceAction` (r × F to the column centroid at the slab top), new scope-gate rules (interface M_x/M_y beyond TOL-T01 → BLOCKED; interface H beyond TOL-T01 → BLOCKED), and trace entries M_x,int, M_y,int, H_int. |
| Tests | +10 (`R1Audit_PunchingScopeTests`). No existing test changed. |

### Code review

- **Transfer:** `LoadTransfer.TransferTo` uses the same r × F that was independently verified in probe A1 and WP3.
- **Interface point:** (X0, Y0, h), i.e. the slab top in the footing frame (founding plane z = 0). This is consistent with the import frame (`FoundingLevelZ`).
- **H at the interface:** blocked, even with zero interface moment. This is conservative: H·t/2 acts about the slab mid-depth.
- **Ordering:** the existing gates (base first moments, centroid, edge, stem) are unchanged.

### Verification (independent)

| Check | Result |
|---|---|
| Full regression at 89ed5a1 | **589 passed**, 0 failed, 0 skipped (Core 355, P0 106, Persistence 31, Presentation 67, Reporting 30) |
| Audit probe (unmodified oracle) | D1 (N 2100/2500/2550): RC06 **BLOCKED** (the probe's numeric D1 rows show NaN by design); A4 U = 0.8226791529, unchanged; all other rows identical |
| WP9-W01 discriminating cases (auditor-defined) | **8/8 MET** at 89ed5a1. At baseline 9e8ecda, 3/8 NOT MET: M_x/H_y cancelled at the base; H-only at the founding plane; the imported route with a 30° rotation and a support 0.6 m above the founding level. |
| TOL-T01 boundary | M = 1e-7 kN·m is evaluated; M = 1e-3 kN·m is BLOCKED (floor 1e-6 kN·m) |
| Non-regression sweeps | WP1 40/40; WP2 and WP3 unchanged; WP4 872/872; WP8 15/15 |

Evidence: `evidence/delta/dr02-*`.

### Disposition

**AUD-R1-001: CLOSED at 89ed5a1.** The false PASS path is removed by routing to BLOCKED.

**Residual observations (not defects of W01):**
1. **Availability (links to AUD-R1-016 and gate 4).** Real ETABS reactions almost always carry a non-zero column moment or shear, so concentric RC06 now BLOCKS for practically every imported footing. RC06 can deliver a verified result only after the eccentric method (gate 4) is approved.
2. **Support below the slab top.** Moving an action applied at the founding plane to the slab top assumes that the action belongs to the column at the slab top. This is conservative here, because any H blocks.

## DR-03: `dev/r1-audit-corrections` @ 86e450d (W02, W04–W10)

| | |
|---|---|
| Reviewed | 2026-12-17, 20:21–20:40Z |
| Range | 89ed5a1..86e450d |
| Audit files | `git diff a4e07aa 86e450d -- audit` is empty |

### Commits reviewed

| Commit | Package | Subject |
|---|---|---|
| d6ebfbf | W02 | RC09 joint stress |
| edc7d9d | W06 | A_s,min benchmarks |
| 941aad9 | W04 | Eccentric punching candidate (inactive) |
| 2bf7836 | W05 | Applicability candidate (inactive) and plate study |
| 88d01ed | W07 | Opt-in γ_G,inf and stem weight |
| 4ff03b0 | W08 | Method B production-status guard |
| 1c19ddf | W09 | FD-01…05 Rev04 identifier index |
| 86e450d | W10 | Developer morning report and delta probe |

### Regression

**628 passed**, 0 failed, 0 skipped (Core 393, P0 107, Persistence 31, Presentation 67, Reporting 30).

### Changes to existing tests

1. **`Batch07_EngineeringCompletionTests.cs` (W02): expected values changed.** This is a **legitimate correction**:
   - The fixture action (H 150 at the founding plane, M_y 300) gives 210 kN·m at the joint, so e = 0.105 > c/6. The old full-area values encoded the AUD-R1-002 defect.
   - The new values agree with my independent reference (c = 0; A_comp = 3(c/2 − e)·c; σ_n = N/A_comp).
   - The original full-area values are kept and re-asserted for a compressed-joint variant (M_y 240, e = 0.075 ≤ c/6).
   - No tolerance changed.
2. **`EV04C_MethodBTests.cs` (W08):** additive.
3. **`R1Audit_BuildAndEvidenceIntegrityTests.cs` (W09):** additive.

### W02: RC09 (CI-2, AUD-R1-002)

**Method:**
- Joint stress is taken from N and the biaxial interface moments, via the verified compression-only solver on the c_x × c_y joint.
- Compressed throughout: unchanged.
- Partly in tension: c = 0, with A_comp, σ_n = N/A_comp ≤ 0.6 f_cd and v_Edi = H/A_comp.
- Resultant on or outside the joint: **BLOCKED**, with a starter-bar open item.
- Declared starter steel is no longer counted (ρ = 0). This is conservative, because anchorage is not verified.

**Auditor acceptance probe WP9-W02 (J0–J6, defined before the fix):** **7/7 MET** at 86e450d. At baseline, 2/7 were MET.
- J2–J6 have U equal to the reference H/(μN), or are BLOCKED (J4, e = c·0.625).
- D2 (e = 0.25 m > c/2) is now **BLOCKED**.

**Row 8.8 (A3-RC09-U):**
- The engine's U changed from 0.10445 to 0.1499725764.
- Independent calculation:
  - M_y,int = 270 − 0.6·75 = 225 kN·m;
  - e = 0.10714 m > c/6;
  - A_comp = 0.111429 m²;
  - σ_n capped at 10.2 MPa;
  - v_Rdi = 4.488 MPa;
  - v_Edi = 0.67308 MPa;
  - **U = 0.1499725764, an exact match.**
- The auditor's earlier criterion wrongly cited row 8.8 as a compressed joint. The probe oracle row is corrected (probe `Program.cs`, A3 block, annotated DR-03), and the old basis is kept as the observation A3-RC09-old.

**Expected oracle disagreements:** WP2-F2 and F4 disagree with the old WP2 oracle rows, which count ρ·f_yd·μ. This follows from the deliberate, conservative exclusion of starter steel. It is not a defect.

**Disposition: AUD-R1-002 CLOSED at d6ebfbf** for the joint-tension and moment defect. Residual: see AUD-R1-020 (minimum normal force basis), which is not addressed.

### W04: eccentric punching candidate (gate 4)

**Inactive:** no `src` file references it.

**Independent comparison:** `probe-w04`, an auditor oracle with an independent Table 6.1 interpolation and a 200 000-point search. Inputs: the WP1 evaluable cases × 4 moment sets (M_y, M_x, biaxial, mixed sign) at the slab top, with full contact.
- **72/72 agree** (relative difference ≤ 1e-11; a* agrees).
- M = 0 control: the candidate equals the engine RC06 and the oracle exactly.

**Method decisions remain PO items (EP-1…EP-6).** Observation: EP-6 includes H only through the caller's moment, whereas the W01 gate BLOCKS on any interface H (H·t/2). The two must be reconciled before activation.

### W05: applicability candidate (gate 5)

**Inactive.** AC-1 (projection/h) and AC-2 (K_r) have caller-supplied limits.

The developer's Winkler-plate study (diagnostic, not independently re-run) reports M_face/M_rigid ≥ 0.984 for overhang/h ≤ 2.0 and ≥ 0.938 at ≤ 3.0. This is consistent with AUD-R1-017's a/h > 2 concern.

Gate 5 and AUD-R1-017 stay OPEN (PO limits needed).

### W06: A_s,min (CI-8, AUD-R1-007)

- Formula-basis benchmark rows were added. They reproduce the audit D3 value, 2128.71 mm².
- The tabulated rows are kept and labelled as not the engine basis.
- The new tests compare against the engine.

**AUD-R1-007 CLOSED at edc7d9d** (evidence consistency). The table-versus-formula choice remains a PO national-choice item. The D3-table row stays a by-design disagreement.

### W07: PO solutions (CI-5/6/7/10)

- **γ_G,inf (GT02 resistance side) and stem weight:** both are **opt-in properties, null by default**. All default-path probes are identical (WP8 15/15, A3 rows unchanged except RC09).
- **Code check of the opt-in formula:** dV = Σ W_k(γ_G − γ_G,inf) over the KSD-added foundation and backfill weights. This matches §2.4.7 practice. Validation rejects γ_G,inf > γ_G.
- **Status:** AUD-R1-004, -005, -011 and -012 stay **OPEN, pending PO decision**. Solutions are prepared but not active.

### W08: Method B guard (gate 7, AUD-R1-014)

- New test: with P33/P34 at production status (PendingVerification), RC12 is BLOCKED and Method B never applies.
- RC04 S550 gives U 1.0366403521773264, the Method A result.
- This is consistent with WP4 (872/872). **AUD-R1-014 CLOSED (observation answered)**. Gate 7 still needs PO parameter activation.

### W09: requirement index (CI-11, AUD-R1-015)

- Identifiers and truncated first lines are taken from the owner's specification repository (not CES text). SHA-256 values are recorded.
- Independent cross-check: all **19/19** SRS/ARC/ETD/VVS identifiers cited in `src` exist in the index.
- **AUD-R1-015 CLOSED** for traceability. Full requirement-by-requirement verification is outside this window.

### W10

The developer's own report and delta probe were read as data only. My conclusions come from the independent runs above.

### Evidence

`evidence/delta/dr03-*`:

| Run | Result |
|---|---|
| main | 48 / 4 (D1 ×3, NaN by design; D3-table by design) / 14 |
| WP1 | 40/40 |
| WP3 | 12/12 |
| WP4 | 872/872 |
| WP8 | 15/15 |
| WP9 | W01 8/8; W02 7/7 |
| W04 | 72/72 |

### DR-03 supplement (2026-12-17 21:25Z): W07 opt-in γ_G,inf, numerical check at 86e450d

Independent statics were run for GT02 with H = (60, 80) kN, N 1500 kN, γ_G 1.35, tan δ 0.4, W_c 135 kN and W_b 143.208 kN.

| γ_G,inf | Result |
|---|---|
| null (default) | PASS: engine equals oracle exactly (0.1332920448), so the default is unchanged |
| 1.35 | PASS |
| 1.0 | PASS (0.1405909770) |
| 0.9 | PASS |
| 0 | PASS |
| 1.5 (> γ_G) | **BLOCKED** with a validation reason |

Opt-in arithmetic: **5/5 PASS**. Evidence: `evidence/delta/dr03-w04-candidate-vs-oracle-86e450d.md`, W07 section.

## DR-04: `dev/r1-audit-corrections` @ ae04c7d (handoff), and a deeper check of W02

| | |
|---|---|
| Reviewed | 2026-12-18 |
| Range | 86e450d..ae04c7d: one commit, one file (`docs/dev/HANDOFF-CLAUDE.md`, +98 lines) |
| Code and evidence | `git diff 86e450d ae04c7d -- src tools tests scripts evidence audit` is empty |

### Reruns at ae04c7d (Windows, SDK 8.0.428, ETABS stub build)

- Regression: **628 passed**, 0 failed, 0 skipped.
- All auditor probes rerun. The totals equal DR-03, and `main`, `wp2`, `wp9` and `w04` are identical to the DR-03 evidence files apart from the generation time.
- The disagreements are the known ones: main 4 (D1 ×3 BLOCKED, D3-table) and wp2 2 (F2 and F4, starter steel no longer counted).

### W02 on rectangular, biaxially loaded joints

**Gap in DR-03.** The WP9-W02 joints J0–J6 are all square, and the biaxial reference there ignores A_comp and the stress cap. An axis swap or a wrong biaxial A_comp could have passed.

**New oracle** (`probe-dr04`): exact polygon clipping with Newton iteration. It shares no code with the engine or with `audit/r1/oracle`.

**Result: 120/120 agree** (A_comp, U and BLOCKED status; worst relative difference 2.7e-11).
- 18 joints are fully compressed, 81 partly compressed, and 21 have the resultant outside (all BLOCKED).
- Actions were applied at both the slab top and the founding plane.
- Control: an axis-swapped oracle is told apart from the engine in 70 of the 99 evaluated cases.

**AUD-R1-002 stays CLOSED.** The evidence gap is closed.

### ED-1 (RC09 row 8.8)

U = 0.1499725764 is confirmed for the stated action (M_y,int = 225 kN·m). The PASS should not be read as a verified joint: see AUD-R1-022.

### Handoff document

All 13 commit hashes in it resolve. Two statements are out of date:
1. It gives the audit branch head as `a4e07aa`. The head was already `2884380`.
2. It lists the delta re-audit as awaited. DR-01 to DR-03 had covered everything up to `86e450d`.

### Evidence

`evidence/delta/dr04-joint-ae04c7d.md`, `evidence/delta/dr04-reruns-ae04c7d.txt`.

## DR-05: `dev/r1-audit-corrections` @ e54f422 (W11a RC09 minimum normal force, W11b gate 4 study)

| | |
|---|---|
| Reviewed | 2026-12-18 |
| Range | ae04c7d..e54f422: d3ee968 (W11a), e54f422 (W11b) |
| Engine source changed | `LoadAccounting.cs` (two optional inputs), `RestrictedDomain.cs` (RC09 only) |
| Audit files | Unchanged by the developer |

### Regression

**641 passed**, 0 failed, 0 skipped (Core 406, P0 107, Persistence 31, Presentation 67, Reporting 30). That is 628 + 13 new tests.

### Changes to existing tests

`Batch07_EngineeringCompletionTests.cs` and `R1Audit_InterfaceShearTests.cs`: **inputs changed, expected values and tolerances unchanged.** The fixtures now state N as wholly permanent in a γ_G = 1.0 combination, so N_min = N. This is legitimate: they test joint mechanics, and the N_min rule has its own tests.

### W11a: RC09 with the minimum normal force (AUD-R1-020)

**Declared split: verified.** The auditor's oracle (`probe-dr05`) agrees in **300/300** joints, worst relative difference 1.2e-11. They cover rectangular joints, biaxial moments, γ_G 0.9/1.0/1.35, variable uplift, and G_k given without a source (treated as unknown). 62 of them are expected BLOCKED. Control: the old full-N basis differs from the engine in 254 of 300.

**Joint mechanics unchanged.** With N declared permanent, the DR-04 probe still gives 120/120 and WP9-W02 gives 7/7.

**Undeclared split: not conservative in all cases.** See AUD-R1-024.

**Probes on the old basis.** Without a declared split, main A3-RC09 and A3-RC09-U, WP2, WP9-W02 J0/J1 and DR-04 disagree. This is the intended change of basis, not a defect. The main probe needed a null check, because row 8.8 RC09 is now BLOCKED.

**Row 8.8 and ED-1.** RC09 is now BLOCKED because the split is not declared. If N were wholly permanent, U would be 0.2516 (engine and oracle agree). The ED-1 values 0.10445 and 0.14997 no longer apply.

**Availability.** The ETABS import and the user interface do not supply G_k, as the developer states. Every imported combination therefore takes the undeclared path.

### W11b: gate 4 study (analysis only)

Nothing in `src` changed. All checked figures were reproduced by the auditor's own brute force (60 000 points), **including the 80 biaxial cases that the study did not compare**:
- 18 and 40 concentric verdicts; 72 and 160 with moment; the same PASS/FAIL split;
- 22 and 88 newly evaluated cases, none governed at the inside limit; highest U 0.6029 and 0.7190;
- all 15 values in the AUD-R1-021 options table.

The study's main limit stands: perimeters cut by an edge are not checked. The numbers support a decision on AUD-R1-016 but do not make it.

### Not checked

Effect on automatic sizing, native ETABS, and the CES clause texts (not opened in DR-05). The document says the PM directed the rule; that was not verified against issue #8.

### Evidence

`evidence/delta/dr05-minimum-n-e54f422.md`, `dr05-probe-main-e54f422.md`, `dr05-reruns-e54f422.txt`.

## DR-06: `dev/r1-audit-corrections` @ 1b7ef75 (R1-N1 RC09 undeclared split, R1-N2 RC10 joint moment, R1-N3 G_k design note)

| | |
|---|---|
| Reviewed | 2026-12-18 |
| Range | e54f422..1b7ef75: 5c152ad (N1), 8cda4f5 (N2), 1b7ef75 (N3) |
| Engine source changed | `RestrictedDomain.cs`, `Detailing.cs` (RC10 only), `CodeProfiles.cs` (RC10 description text) |
| Existing tests | **None changed.** Two new test files. No audit file touched by the developer. |
| Commit messages | No AI model name |

### Regression

**708 passed**, 0 failed, 0 skipped (Core 473, P0 107, Persistence 31, Presentation 67, Reporting 30). That is 641 + 67.

### N1 (AUD-R1-024): verified for joints with a moment

- Auditor oracle, 400 joints (rectangular, biaxial, γ_G 0.9/1.0/1.35, variable uplift, G_k without a source): **400/400**, worst relative difference 7.7e-10. 145 are expected BLOCKED.
- Undeclared with a moment: 120 cases, none PASS. All 36 such actions of DR-05 part B are now BLOCKED. Declared results are unchanged.
- **Zero moment: still open.** 12 of 12 undeclared actions PASS on cohesion alone. Each is BLOCKED when the declared split is G_k = 3N, because variable uplift then makes N_min negative. At γ_G 1.35 this starts at G_k > N/0.35 = 2.86 N. It is unusual, but the missing input is exactly what would reveal it. The developer raised this as a question to the PM.

### N2 (AUD-R1-022): verified

- Auditor oracle, same 400 joints: **400/400**, worst relative difference 5.9e-16; 25 expected BLOCKED, 64 FAIL. Control: the former basis differs from the engine in 320.
- The DR-04 part B table is reproduced on both bases. The engine reports the higher (A_eff). N 2600 / M 390 is now FAIL (3.82). M = 0 keeps 0.772.
- **The developer's three readings are sound:** evaluating N_min as well, the two-axis product for A_eff, and evaluating rather than blocking when G_k is not declared. The last is acceptable only because RC10 can never give PASS.
- The basis stays PROVISIONAL until the PO confirms it. EN text only, CES §6.7 wording NOT CONFIRMED.

### N3 (W12 design note): sound in structure, two statements wrong

The design is right to require engineer confirmation, to reject partial sums, to reject nonlinear cases, and to check γ_G per case (option 4a). Two statements about the safe direction of errors are incorrect. See AUD-R1-025.

### Minor (no finding)

In `RestrictedDomain.cs` the long RC09 summary comment now sits above `JointStress`, so `InterfaceShear` has none. Its sentence that the undeclared joint state is "still the one found with N" is out of date.

### Not checked

Native ETABS; CES wording; the other auditor probes at this head (rerun in DR-07).

### Evidence

`evidence/delta/dr06-joint-1b7ef75.md`, `dr06-reruns-1b7ef75.txt`, `ref-n1-n2-n4-e54f422.md`; `probe-dr06`, `probe-ref`.

## DR-07: `dev/r1-audit-corrections` @ 90a7658 (R1-N4, gate 4 candidate v2, inactive)

| | |
|---|---|
| Reviewed | 2026-12-18 |
| Range | 1b7ef75..90a7658 |
| Engine source changed | One new file, `EccentricPunchingCandidateV2.cs`. Nothing else under `src`. |
| Existing tests | None changed. One new test file. |
| Commit messages | No AI model name |

### Regression

**727 passed**, 0 failed, 0 skipped (Core 492, P0 107, Persistence 31, Presentation 67, Reporting 30). That is 708 + 19.

### Inactive: confirmed

- No file under `src` other than its own names the class. It has no check ID and returns no CheckResult.
- Production RC06 is unchanged: `RcChecks.cs` is identical, WP1 gives 40/40 and W04 gives 72/72 as before.

### Numbers: confirmed

The auditor's oracle (`probe-dr07`, own geometry, D2 and D3 as documented in W13) agrees in **4404 of 4404** evaluations, worst relative difference 7.3e-8. The governing type never differs.

| Set | D3 | PASS / FAIL | Inside / edge / corner governs |
|---|---|---|---|
| 40-case sweep | either | 36 / 4 | 40 / 0 / 0 |
| 160 with moment | deducted | 136 / 24 | 160 / 0 / 0 |
| 160 with moment | kept | 112 / 48 | 136 / 0 / 24 (no upper limit in 24) |
| 600 narrow, both shapes | either | 346 / 254 | 119 / 481 / 0 |
| 600 narrow, offset line only | either | 348 / 252 | 130 / 470 / 0 |
| Rows 3.3 and 8.8 | either | PASS | inside |
| 300 random actions with H and two-axis moments (new) | deducted | 235 / 65 | 282 / 0 / 18 (no upper limit in 18) |
| Same | kept | 207 / 93 | 251 / 0 / 49 (no upper limit in 46) |

### Correction to the auditor's own figure

The developer is right: `probe-std` used 400 arc points, which is too coarse. With exact arc limits a cut perimeter governs in **470** of the 600 narrow footings, not 471. No conclusion changes.

### Earlier auditor probes

Rerun at 90a7658. Every disagreement is explained by an intended change of basis (AUD-R1-020, -022, -024); see the reruns file. WP1 40/40, WP3 12/12, WP4 872/872, WP8 15/15, W04 72/72, WP9-W01 8/8.

### Method points for the PO and PM

1. **Not all Figure 6.15 shapes are covered (AUD-R1-026, LOW).** See the register.
2. **The deduction does not remove every unlimited result.** It removes all 24 in the 160-case set, where H = 0. With H and M of opposite sign, 18 of the 300 random actions still have no upper limit. They are reported as FAIL, which is safe, but W13 should say so.
3. **Order of D2 and D3.** The candidate picks the larger moment first and then deducts. In 282 bounded cases it is never below equilibrium at mid-depth. Deducting from both moments and keeping the larger result is higher in 11 cases: by at most 0.5 % in 4, and without upper limit in 7. The candidate's order is acceptable.
4. **D3 is equilibrium, not clause text.** It still needs the PO's decision. EN text only, CES wording NOT CONFIRMED.

### Evidence

`evidence/delta/dr07-candidate-v2-90a7658.md`, `dr07-reruns-90a7658.txt`; `probe-dr07`.

## DR-08: `dev/r1-audit-corrections` @ 045b7dd (R1-N5 evidence, R1-N6 report)

| | |
|---|---|
| Reviewed | 2026-12-18 |
| Range | 90a7658..045b7dd: 399fcb6 (N5), 921ba90 and 045b7dd (N6) |
| Code and tests | `git diff 90a7658 045b7dd -- src tests tools` is empty, so the DR-07 runs also apply to this head |

- **727 tests: confirmed** by the auditor's own run at 90a7658.
- **Delta probe 45 / 7:** the auditor's copy gives the same 45 / 7. The only new disagreement is A3-RC10, which expects the former 2720 kN. It is the intended change of AUD-R1-022.
- **Evidence files:** the three SHA-256 values in the report match the committed files.
- **Report content:** consistent with DR-06 and DR-07. It states that production behaviour changed only in N1 and N2, which the diff confirms.
- **Commit messages:** no AI model name in any of the seven commits e54f422..045b7dd.
- **Not mentioned in the report:** the zero-moment case is listed as a PO question, but not as an open part of AUD-R1-024. The W12 statements in AUD-R1-025 were found after the report was written.

### Addition to DR-06: wall footings (F02)

The DR-06 oracle cases were all column footings, but N1 and N2 also apply to walls. `probe-f02` repeats the check on 300 wall joints (five wall sizes, two-axis moments, H in both directions, with and without a declared G_k) at 045b7dd.

- **RC09 300/300, RC10 300/300.** None of the 90 undeclared joints with a moment gives PASS.
- The open part of AUD-R1-024 applies to walls too: all 60 undeclared joints without a moment PASS on cohesion alone.

Evidence: `evidence/delta/dr06-walls-045b7dd.md`.

## DR-09: `dev/r1-trial-1` (R1-T1 to R1-T10); closed at 6e28175

Basis: `docs/eng/R1-corrections/PO-Decisions-2026-12-19.md` at bcdebaf. Reference values for T4 to T8 were frozen before the engine commits (`probe-trial-ref`, `evidence/trial/reference.md`).

### T2: production punching (3b57ca8)

- **RC06: 1401/1401 agree** with the auditor's brute force (40 sweep, 160 moment, 600 narrow, rows 3.3/8.8, 300 random actions with H and two-axis moments, 300 narrow with moments); worst relative difference 1E-6. All Fig. 6.15 shapes are included.
- **RC07 β: 1401/1401 agree.**
- **Correction to the auditor's first version:** it left out the linear part of the soil pressure in the relief of one-edge and corner shapes. That part does not cancel there, and the engine was right to include it. The agreement above is after this correction.
- **AUD-R1-029: CLOSED at 10c1af4** (R1-T2a, larger k for the parallel moment in §6.4.3(4)). Rerun: 1401/1401 agree, and production RC06 returns the evaluated value in every case. Evidence: `evidence/trial/t2a-punching-10c1af4.md`.
- **Question for the owner:** §6.4.3(4)–(5) is applied to centred columns near an edge. This follows the decision and is on the safe side, but it makes U jump (up to 2.23 times) when a small moment appears, and 17 of the 160 moment cases FAIL only because of it.

Evidence: `evidence/trial/t2-punching-3b57ca8.md`; `probe-dr09`.

### T3: RC09 without a declared G_k (fdbf186)

- 60 column joints without a moment and without G_k (none, or a blank source): none PASS. 25 that passed before are now NOT VERIFIED; the other 35 have U > 1 and stay FAIL.
- 240 undeclared joints with a moment: none PASS. Declared joints are unchanged: 739/740 agree. The other case is an almost fully open joint with U about 137 in both calculations (relative difference 3E-5).
- One expected value changed (PASS to NOT VERIFIED), with the reason stated in the test. Decision P2 is implemented exactly. **AUD-R1-024 can close** once the wall run and the regression at the frozen head confirm it.

Evidence: `evidence/trial/t3-rc09-fdbf186.md` (its RC10 rows compare with T5, which was not built yet).
- **Walls (6849395):** RC09 300/300 agree; none of the 150 undeclared wall joints PASS. **AUD-R1-024 is closed.**

### T4: manual G_k (096f1ac), code review

- Entry per support on the Foundations page. A missing or blank source is refused, and a value without a source is never used, also when it comes from an edited file.
- Schema `ksd.project/2`. Version 1 files open with G_k not declared (null, not 0). Version 3 is refused.
- G_k and its source are in the input hash, so the design becomes stale. A new import does not carry G_k over, and says so.
- N_var, N_min and the N_var < 0 warning appear on the page and in the report. Both AUD-R1-025 acceptance examples are tests, with the auditor's frozen values (180/390, 1000/900).
- W12 no longer claims a safe direction. `RespCombo.GetCaseList` is in the plan only; it is not in the code.
- **AUD-R1-025 is closed.** The auditor's own storage check follows at the frozen head.

### T5: RC10 with the §6.7 enhancement (6849395)

- **Columns 800/800, walls 300/300 agree** with the auditor's calculation (worst relative difference 5E-16), on four footing sizes, so that the 3.0 cap, depth and plan limits all govern in turn. The N_min state governs in 52 column cases.
- **Row 8.8: U = 0.6652** (1.6629 before), equal to the reference frozen before this commit.
- Status stays NOT VERIFIED, never PASS, when U ≤ 1. Undeclared G_k with a moment is an open item.
- The transverse tension reinforcement of §6.7(4) is listed as an open item. This is correct: the enhancement needs it.
- Changed expected values (C04: 6120 to 12240 kN; row 8.8 and the moment rows divided by 2.5) follow from decision P3, with the reason stated.

Evidence: `evidence/trial/t5-rc10-6849395.md`, `t3-t5-walls-6849395.md`.
- **Sizing at 6849395** (punching and bearing now depend on moments, plan and depth): 120 random cases, including 60 columns with moments and a declared G_k. Same optimum as the exhaustive search in 84/84 feasible cases; none in both in the other 36. Evidence: `sizing-moment-columns-6849395.md` (its header still says "concentric"; the columns have moments).

### T6: laps per layer (fab4c59)

- **600/600 layouts agree** (440 with top bars or poor bond, 160 with neither). False PASS: 0 (47 before).
- Acceptance values 1377.9 / 1205.6 / 1722.3 mm are in the test, with the reason for the changed expected value. **AUD-R1-028 is closed.**

### T7: declared bar count in RC12 (7615bc7)

- **RC12 2384/2384 sections agree** with the actual bars, and Method B 2384/2384 (2379 before). The example gives 36 bars, 4072 mm². **AUD-R1-027 is closed.**

### T8: gate 5 (2a6ca49)

- **Peak factor 1.07:** GT01 allowable pressure 600/600 agree with the factor applied once. GT01-ULS uses the effective area, has no peak pressure and is unchanged (600/600). Structural checks use the unfactored pressure.
- **Limit:** 600 random footings, 446 of them above overhang/h 2.0. Above the limit no pressure-based check gives PASS: all 5385 with U ≤ 1 are NOT VERIFIED with "FEM required", and a computed FAIL stays FAIL. At or below the limit no record has the note. 2.0 exactly is inside. K_r is left out and the E_c basis is printed.
- **Effect on the reference footing (3 × 3 × 0.6 m, row 8.8):** GT01-SLS is now 1.0168 (0.9503 before), so it FAILS, and overhang/h = 2.17 is outside the limit. Both follow directly from decision P5.
- Changed expected values (plans 2700 to 2800 mm, 1.07 factors, two PASS to NOT VERIFIED) follow from the decision, with reasons stated.
- **AUD-R1-030 (observation):** automatic sizing does not prefer footings inside the limit.

Evidence: `evidence/trial/t8-gate5-2a6ca49.md`; `probe-dr09g`.

### T9: Method B by profile (c401cfb)

- 200 footings: the production profile uses Method B in 0, and P33 and P34 have no value there. The TEST-ONLY profile uses it in 200, with 0 final PASS. No engine code changed.

### T10: defaults (5e4c687)

- **CI-6, sliding:** γ_G,inf = min(1.0, γ_G) on the weights that KSD adds. GT02 600/600 agree, three in seven with the stem weight added by KSD.
- **CI-5:** 400/400 random imports. Open items are exactly the combinations that are neither mapped nor acknowledged. No summary check shows PASS with such an item.
- **CI-7:** 300/300 sets. RC11 uses only the quasi-permanent combinations; without one it never passes.
- **CI-10:** a stem weight added by KSD gives the same U and status as the same weight put into the reaction by hand, 10200/10200 records. RC09 leaves it out on purpose (safe side), 300/300. Not declared: same U, and an open item on each check that uses the weight.
- **f_ctm:** table values for the listed grades. RC03, RC11 and RC13 agree with the auditor's table in all cases.
- **Storage:** G_k reloads bit by bit (40/40), with null and 0 kept apart, with source and SLS type. 40/40 designs are identical after reload. Version 1 files open with G_k not declared.

### Frozen head 6e28175

- `src` and `tests` are unchanged since 5e4c687. T11 to T13 change tools, documents and evidence only. The changed expected values in the tools follow from the decisions; tolerances are unchanged.
- **Regression in the auditor's clone (SDK 8.0.428): 790 passed, 0 failed, 0 skipped** (727 before). The WPF application builds with 0 warnings. Every changed expected value has a stated reason that follows from a decision.
- **Rerun of the auditor's probes:** RC03, RC11, RC04 A and B, RC06, RC07, RC09, RC10, RC12, RC13, GT01, GT02, EQU and UPL agree in all cases but one. That case is a column under RC09 with U = 137 (FAIL on both sides, 3e-5 apart).
- **Sizing:** same optimum as the exhaustive search in 66/66 feasible cases; none in both in the other 54.
- **Trial package:** all SHA-256 values match; no CSI file. The steps of the guide were run on the view models: import refused without the acknowledgement, then import, G_k, sizing, save, reopen and export. NOT FOR CONSTRUCTION is in every exported DOCX; no report claims CES confirmation.
- The three example footings of the guide have overhang/h of 2.18 to 2.33, so each shows "FEM required" (AUD-R1-030).
- No AI model name in the eleven engine commits or the three closing commits.

**The code implements the decisions of 2026-12-19, no more and no less.**

### Not run

- Native ETABS tests (NA-01 to NA-11) and R02 diagnostics D0a to D6. Two ETABS processes of another origin were running all evening, and the procedure allows only one. The preparation P1 to P4 passed: hashes match, real-API build, 574/574 tests.
- Design, save and export in the WPF window itself.

### Verdict for the owner's TEST-ONLY trial: YES WITH CONDITIONS

1. TEST-ONLY profile, not for construction, no real project.
2. Use the sample snapshot. Leave out section 4 of the guide (own ETABS model) until the native tests pass (AUD-R1-003).
3. The engineer enters G_k and the stem declaration correctly; KSD cannot check them.
4. A footing with "FEM required" is outside the method. Use a thicker one, or FEM.

Questions for the owner: the scope of §6.4.3(4)–(5) for centred columns on small footings, and AUD-R1-030.

## DR-10: `dev/r1-trial-1` 6e28175..1c9cad3 (AUD-R1-030, T2b, T2c)

Basis: `docs/pm/PM-LOG.md` on `pm/log` at 97db06a (entries of 2026-12-21, 15:10 and 15:30). Engine commits: 8cca823 (sizing preference), d602dbd (T2b), abd4716 (T2c). The other three commits change no file in `src` or `tests`. The punching code at 1c9cad3 is the code at d602dbd.

### T2b: §6.4.3(4)–(5) only for asymmetric cuts

- **Method:** own brute force. The footing edges cut by the 2d perimeter are found by walking its outline. The rule applies to a shape only if its edges are cut and at least one of them has an uncut opposite edge.
- **Result:** 1401/1401 cases agree within 1e-4 (worst 1.3e-5). The 160 moment cases go from 119 PASS / 41 FAIL to 136 / 24. The concentric sets and rows 3.3 and 8.8 are unchanged.
- **Each of the 17 former FAILs is confirmed.** Every column is centred: 12 are cut on all four sides, 5 on two opposite sides. A closed perimeter governs in all of them, with U from 0.464 to 0.712 (engine and auditor the same).

| Case (M_x, M_y in kNm) | Edges cut | U before | U now |
|---|---|---|---|
| S09 (0, 92) | ±x | 1.0329 | 0.6834 |
| S09 (64, 64) | ±x | 1.0638 | 0.7117 |
| S09 (28, −92) | ±x | 1.0501 | 0.7060 |
| S16 (0, 283) | all | 1.0265 | 0.4822 |
| S16 (283, 0) | all | 1.0358 | 0.4640 |
| S16 (198, 198) | all | 1.0538 | 0.4968 |
| S16 (85, −283) | all | 1.0449 | 0.4972 |
| S33 (167, 167) | ±y | 1.0014 | 0.6986 |
| S33 (72, −239) | ±y | 1.0072 | 0.6902 |
| EDGE-OUT (0, 125) | all | 1.3109 | 0.6088 |
| EDGE-OUT (125, 0) | all | 1.3109 | 0.6088 |
| EDGE-OUT (87, 87) | all | 1.3413 | 0.6400 |
| EDGE-OUT (37, −125) | all | 1.3337 | 0.6322 |
| VMIN (0, 283) | all | 1.2779 | 0.5920 |
| VMIN (283, 0) | all | 1.2779 | 0.5920 |
| VMIN (198, 198) | all | 1.3071 | 0.6230 |
| VMIN (85, −283) | all | 1.2998 | 0.6153 |

- **Status:** 15 show PASS. The two S33 cases show NOT VERIFIED (U ≤ 1, with another item open). The developer's "17 change to PASS" counts U ≤ 1.
- **Two harder assumptions, 17/17 still below 1:** without relief from the soil moment inside the perimeter, at most 0.719; with the offset between the column and the centroid of an open perimeter added as a moment, at most 0.757.
- **Asymmetry test of the engine:** 160000 shape questions on 20000 random column positions. It never misses a case that the ruling covers. It also applies the rule to off-centre columns with both opposite edges cut at different distances (safe side).
- **Asymmetric columns:** RC06 is BLOCKED for an off-centre column, 40/40, so no such case can have a lower U.
- **Observation (no finding):** the offset moment of open perimeters is not part of the decision. If it were added, 13 of the 640 concentric cases and some narrow footings would exceed 1. This belongs to the wording check of §6.4 (gate step 6 of the PM plan). Basis: EN text only, CES wording NOT CONFIRMED.

### AUD-R1-030: sizing preference (8cca823), with the switch off

- 240 random cases (120 columns, 120 walls; modes and locks included) against an exhaustive search ranked with the auditor's own overhang rule: same optimum 121/121, none in both 119/119.
- 16 of the 121 optima are outside overhang/h 2.0. In each one the exhaustive search finds nothing feasible inside. All carry the "FEM required" message.
- The three trial footings now have overhang/h 2.000, 1.917 and 1.909 (2.18 to 2.33 before).
- The split of the evaluation budget (half for the inside search while it has found nothing) was checked by reading only.

### T2c: switch for thinner footings (abd4716)

- **On:** same optimum as the exhaustive search without the preference, 121/121. 64 optima are outside the limit; none has a final PASS, and no pressure-dependent record lacks the FEM note.
- **Groups, not exercised before:** 120/120 groups of two agree, 68 of them with different switches. A common footing is outside the limit for a member only with that member's declaration, or when nothing inside is feasible.
- **Declaration:** refused without a name or a reason (6/6). Only that footing becomes STALE. Turning it off restores the first input hash and the first design.
- **File:** schema 3 reloads identically. Version 1 and 2 files open with the switch off. A declaration without a reason has no effect.
- **Report:** printed with engineer and reason in the footing report and the project summary, only for the declared footing.
- Changed expected value: the schema number in one test. Correct.

### New finding, older than this delta

**AUD-R1-031 (MEDIUM):** the project summary calls a design "current" after its inputs have changed. See the register. It was found with the switch, but it applies to every input and dates from Batch 10 (0c5f0ba).

### Regression and package

- **832 passed, 0 failed, 0 skipped** (Core 568, P0 107, Persistence 31, Presentation 88, Reporting 38). WPF builds with 0 warnings. All 15 file hashes of the trial package match.
- No AI model name in the six commits or their changes.

### Verdict

**AUD-R1-030, T2b and T2c implement the PM log. The delta adds no new HIGH or MEDIUM defect. AUD-R1-030 is closed.** The trial verdict of DR-09 stays YES WITH CONDITIONS, with one more condition: design again before exporting reports, whenever an input has changed (AUD-R1-031).

Not run: native ETABS tests; the declaration panel in the WPF window (developer's window log read only).

Evidence: `evidence/dr10/`; probes `probe-dr10`, `probe-dr10s`, `probe-dr10u`.

## DR-11: `dev/r1-trial-1` 1c9cad3..ce7ecbb (T2d, AUD-R1-031)

Basis: `docs/pm/PM-LOG.md` on `pm/log` at ebbd3b1 (entry of 2026-12-21 16:00). Code commit: feeee8f. ce7ecbb changes documents and evidence only.

### What changed

- `ReportBuilder.Show` gives each stored design its report status with the same rule as the application (`ProjectWorkspace.IsStale`): the stored input hash against the hash of the saved inputs. The hash function is now one static method shared by the application and the reports.
- Project summary, quantity schedule, footing report (latest revision only) and group report show STALE, a warning banner naming the footings, and the PRELIMINARY watermark. A stored calculated failure stays visible in the label.
- An older revision of a footing is a historical record and is not changed.
- A grouping result now stores its members, input hash and profile hash. Older records fall back to member staleness and the material limit.
- The export button passes the application's profile hash. The preview warns before an export of a stale design.

### Auditor's acceptance test (own oracle)

- **Method:** `evidence/dr11/AuditorStaleProbe.cs`, run in a local copy of the test project. Four footings. In each situation the expected stale set is written by hand and cross-checked against the application. Every situation is saved, closed, reopened in a new workspace and exported. The files are read with readers independent of the developer's test: DOCX table cells, PDF by `pdftotext -layout`, JSON parsed rows.
- **Result:** 11/11 situations pass in all three formats: load change, pressure 250→100, pressure back (only the load change stays stale), redesign, move/rotate/note only (not stale), sizing preference, detailing cover, column size, footing removed (its report says it is no longer in the project). Another profile hash makes every row stale. The older revision report is unchanged after a redesign.
- **The test finds the defect:** with the stale detection switched off, all 7 stale situations and the profile case fail (15 to 42 checks each). The 4 non-stale situations still pass.
- This is the register's acceptance test: change one input, save, export; SUPERSEDED for the footings concerned and "current" for the others; "current" again after a new design.

### Regression and commits

- **840 passed, 0 failed, 0 skipped** (Core 568, P0 107, Persistence 31, Presentation 88, Reporting 46). The developer's 8 new tests read the exported files back. No existing expected value changed.
- Two commits, author KSD-FD-DEV. No AI model name in the commits or their changes.
- **Not run:** the WPF window and its export button (Linux clone); native ETABS tests.

### Observation (no finding)

- The content hash of the latest footing report now changes when the inputs change, because its status changes. The class comment says so. A report of an older revision still regenerates identically.

### Verdict

**T2d implements the PM log. AUD-R1-031 is CLOSED. The delta adds no new finding.** The trial verdict stays YES WITH CONDITIONS. The condition "design again before exporting" is no longer needed: the reports now mark stale designs themselves.

Evidence: `evidence/dr11/`.

### Status after DR-11

| ID | Status | Commit | Basis |
|---|---|---|---|
| AUD-R1-031 | **CLOSED** | feeee8f | Own probe 11/11 situations × DOCX/PDF/JSON, reopen included; mutation detected |
| AUD-R1-003 (HIGH), -005 (EQU, UPL), -008, -009, -013, -018, -019 | **OPEN** | — | Unchanged |

## DR-12: `dev/r1-trial-1` ce7ecbb..87c2bd1 (T3a, T3b; T3c not delivered)

Basis: `pm/log` at d9b2139 (entries of 2026-12-21 16:00, 17:00, 17:05, 17:10); the auditor's frozen references `12-DR12-Frozen-References.md` (`0ff8f22`, committed before DEV's push). Code commits: 6fe307a (T3a), d11b376 (T3b). 87c2bd1 adds DEV's report text only.

### Where each test ran

| Run | Where | Result |
|---|---|---|
| Five test projects at 6fe307a | Cloud Linux (auditor) | 854 / 0 / 0 (Core 582, P0 107, Persistence 31, Presentation 88, Reporting 46) |
| Five test projects at 87c2bd1 | Cloud Linux (auditor) | **866 / 0 / 0** (Core 582, P0 107, Persistence 31, Presentation 100, Reporting 46); equals DEV's count |
| WPF window, Release build, trial package (hashes, start) | Owner's PC | **NOT RUN.** T3c is not delivered, and the PM log of 17:10 bars auditor PC use until KSD-FD-TESTER has finished |
| Native ETABS | — | NOT RUN (not in scope) |

### Changed expected values

One: `Seed_tables_exist_versioned…` seed version 0.2.1-draft → 0.2.2-draft, because P43/P44 were added. Correct. No tolerance changed and no test weakened.

### T3a (6fe307a): AUD-R1-018

- **Rule implemented:** one extra RC12-SPACING record per F01 bottom layer, "column zone" (column face + d each side), s ≤ min(P43·h, P44). P43 = 2.0 and P44 = 250 mm are PendingVerification candidates, so the seed profile BLOCKS as before. Top bars and F02 keep min(3h, 400), documented as a PO question.
- **Frozen oracle:** 19/19 cases × 2 layers = 38/38 records agree with the frozen reference in s_max,col, U (within 1e-9) and verdict. The 11 cases that passed at ce7ecbb and fail under the reference now fail. The general records keep min(3h, 400) in every case.
- **Prediction 1 (sizing unchanged) holds:** sizing goes through the same pipeline, generated spacings are ≤ 250 mm, no sizing expected value changed, and DEV's test checks three sized footings.
- **Mutation:** with the zone records removed, 6 of DEV's 14 T3a tests fail.
- **Frozen criterion 4** asked for a FAIL test at s = 251 or 260 mm with h ≥ 300. DEV's tests FAIL at 300 and 400 mm (h = 600) and at 220 mm (h = 100, 2h governs). The tight boundary (250 PASS, 251 FAIL) is verified by the auditor's oracle. See the addendum to `12-DR12-Frozen-References.md`.
- **Side effect, correct and documented by DEV:** the seed version changes the profile hash, so every design saved before this build opens as STALE and must be designed again. The trial guide must say so (T3c).

### T3b (d11b376): re-import carry-over

- **Rule implemented:** carried only to an F01 with the same reference and single support name, plan X, Y and founding level each within 1 mm. Carried values sit in a separate `Carried` field shown as "carried; confirm" and are **not used until the engineer confirms**. RC09 and RC10 get an open item until then. F02 never carries.
- **Frozen cases:** B1, B2, B2b, B3, B4a (1 mm carries), B4b (10 mm does not), B5, B6, B7b and B9 as the reference. The B9 message now names no undeclared G_k (O-2 resolved).
- **B7a (wall unchanged):** not carried, with the reason given (the wall supports' positions are not stored). The safe direction, accepted as a documented deviation.
- **B8 (footing moved on the plan by the user, support unchanged):** not carried, and the import says "support 1 moved by ΔX −300 mm". The support did not move. See **AUD-R1-032 (LOW)**.
- **Not used before confirmation (C1):** before confirmation, F-1 has no G_k and no switch. RC09 and RC10 are NOT VERIFIED with the "G_k carried; confirm" open item, and there is no final PASS. Save and reopen keep the carried values exactly. Confirm without a name is refused. After confirmation the values are exact (the source is annotated with the carry and confirmation), and RC09/RC10 equal a footing with the same G_k declared by hand.
- **Mutation:** with every support treated as unchanged, 5 of DEV's 12 T3b tests fail.
- **Still open from the freeze (observations):** O-1 (after a rename, the old footing stays with its declarations and the import does not mention it); O-3 (a re-import resets the footing record, including the user's plan position, locks and notes).

### New finding

**AUD-R1-032 (LOW):** carry-over compares the footing's plan position, not the support's. See the register.

### Commits

Three commits, author KSD-FD-DEV. No AI model name in the messages or the changes.

### Verdict

**T3a and T3b implement the instruction. AUD-R1-018 is CLOSED** (values TEST-ONLY, PO to confirm 2h/250 and the F02 scope). The delta adds one LOW finding (AUD-R1-032) and no HIGH or MEDIUM. **T3c and the read-only trial-package check are NOT RUN**: T3c is not delivered, and the PC is reserved for KSD-FD-TESTER (PM log, 17:10). They will be reviewed as an addendum to DR-12 after TESTER releases the PC. The trial verdict stays YES WITH CONDITIONS.

Evidence: `evidence/dr12/`.

### Status after DR-12

| ID | Status | Commit | Basis |
|---|---|---|---|
| AUD-R1-018 | **CLOSED** | 6fe307a | Frozen oracle 38/38; sizing unchanged; mutation detected; PO to confirm the values and F02 scope |
| AUD-R1-032 | **OPEN** (LOW) | — | New |
| AUD-R1-003 (HIGH), -005, -008, -009, -013, -019 | **OPEN** | — | Unchanged |

## DR-14: `dev/r1-trial-1` 87c2bd1..27d22a8 (T3d, AUD-R1-032); c1430e2 adds DEV's report text only

Basis: `pm/log` entries of 2026-12-22 09:00 (T3d instruction), 2026-12-29 19:05 (T3d accepted for audit; a changed founding level keeps blocking the carry, confirmed for R1). Frozen reference: `12-DR12-Frozen-References.md` §2 (T3b cases, probe `AuditorT3bCarryProbeAfter.cs`, unchanged since DR-12).

### Where each test ran

| Run | Where | Result |
|---|---|---|
| Five test projects at 27d22a8 | Cloud Linux (auditor) | **874 / 0 / 0** (Core 582, P0 107, Persistence 31, Presentation 108, Reporting 46); equals DEV's count |
| Frozen T3b probe at 27d22a8 | Cloud Linux (auditor) | `evidence/dr14/t3b-probe-results-27d22a8.txt` |
| Mutation (compare plan position again) | Cloud Linux (auditor) | `evidence/dr14/mutation-plan-position-27d22a8.txt` |
| WPF window, PC trial package | — | NOT RUN (no PC use, PM 19:10) |
| Native ETABS | — | NOT RUN (not in scope) |

### What changed

- `FoundationRecord.ImportedSupports` (name, X, Y, Z as imported, m) is written by the import and kept apart from the editable plan position.
- `CarryOver.Mismatch` compares the stored support coordinates of the previous import with the new import. "Support moved" is reported only when the support moved. A changed founding level with the support unchanged still blocks the carry (PM 19:05) and now says so in its own words.
- Schema `ksd.project/4`. A version 3 file opens with `ImportedSupports` unknown (null), so its footings get no carry at the next import (the safe direction); coordinates written into a version 3 file are not trusted. Older builds refuse version 4.
- `InputHash` excludes `ImportedSupports` (position data, like X/Y), so existing designs do not go STALE.

### Changed expected values

| Test | Change | Auditor's view |
|---|---|---|
| R1T2c, R1T4 schema asserts | `ksd.project/3` → `/4`; the "newer schema refused" probe moves from 4 to 5 | Correct; the refusal is still tested |
| R1T3b `A_moved_support_carries_nothing` | New case ΔZ = 100 mm; the founding-level case now expects "did not move, but the founding level changed by −100 mm" | Correct, matches PM 19:05; the case still blocks |
| R1T3b `Mismatch` unit case | Rewritten on stored coordinates (1 mm on each of X, Y, Z still carries) | Same coverage, not weakened |

No tolerance changed.

### Oracle (frozen T3b cases, unchanged probe)

- **B8** (footing moved on plan by the user, support unchanged): now **carried, confirm**, with no "support moved" message. This was the AUD-R1-032 failure at 87c2bd1.
- B3 (500 mm), B4b (10 mm), B6 (swap) still carry nothing and report the true support move. B4a (1 mm) still carries. B5 (rename) unchanged.
- C1 still holds: carried values not used before confirmation; save/reopen identical; RC09/RC10 after confirmation identical to a hand declaration.

### Mutation

`Mismatch` changed back to compare the footing's plan position (X, Y) with the stored support. **2 of DEV's 7 T3d tests fail**: B8, and "a support moved to where the user had put the footing". The second is a good test: the plan comparison would wrongly carry there.

### Findings

- **AUD-R1-032 CLOSED** (27d22a8).
- No new finding.
- Commit messages: no AI names (AUD-R1-023).

### Verdict

T3d accepted.

---

## DR-13: R02 Windows diagnostics evidence, `research/ev-04c-r02` 9e8ecda..372ff6a

Basis:
- `pm/log` 2026-12-29 18:20 (free-memory limit 2.5 GB, replacing 8 GB), 19:05, 19:10 and 19:15 with its 19:20 addendum;
- the auditor's frozen criteria `12-DR12-Frozen-References.md` §3–§4 (`0ff8f22`, committed before the run).

The auditor judged the committed evidence only. Nothing was re-run and the PC was not used.

### Where each test ran

| Run | Where | Result |
|---|---|---|
| P1–P4, D0a–D6 | Owner's PC (KSD-FD-TESTER, local session), 2026-12-29 18:30–18:53 EAT | Evidence at 372ff6a (46 files, all under `evidence/ev-04/r02-diagnostics/`) |
| Evidence review, D6 oracle recomputation | Cloud Linux (auditor) | `evidence/dr13/d6-oracle-check.txt` |
| P4 cross-check | Cloud Linux (auditor), at DR-12 | 574 / 0 / 0, `evidence/dr12/r02-regression-9e8ecda-linux.txt` |

### Commit hygiene

| Check | Result |
|---|---|
| Only files under `evidence/ev-04/r02-diagnostics/` | Yes |
| `.EDB`, results files, CSI DLLs | None |
| User profile paths, owner's name or e-mail | None found (machine name and volume serial redacted) |
| CES text | None |
| AUD-R1-023 | Author "Claude <noreply@anthropic.com>" and a Co-Authored-By trailer of the same name. The R02 procedure asked for such a trailer, and the PM kept it unchanged so the bundle hash still verifies. Recorded as a recurrence; not escalated |

### Preconditions (§3)

| # | Result | Evidence |
|---|---|---|
| P0-1 | PASS | Head 9e8ecda, no evidence commit (operator log 18:30:59) |
| P0-2 | PASS | 0 ETABS processes (all users) at start and before each row |
| P0-3 | PASS | Owner confirmed no real project open |
| P0-4 | **Not recorded** | The log does not state that `C:\KSD-11A\R02` was absent at start. No effect on the results: each copy was made fresh and hashed. Gap noted |
| P0-5 | PASS under the amended limit | 3.18 GB free, against ≥ 2.5 GB (PM 18:20, which supersedes the frozen 8 GB) |
| P1 | PASS | `.EDB` `aa11735f…da60`; 21 files, 451 029 bytes |
| P2 | PASS | `67daa44f…e59d` at start and end |
| P3 | PASS | Real-API build, 0 warnings, 0 errors |
| P4 | PASS | 574 / 0 / 0, per project as frozen |

### Per diagnostic (§3 "DONE")

Present in the operator log for **every** row:
- copy hash before and after = P1;
- PID;
- the same save prompt (title "ETABS", "… has changed. Save current changes?", Yes/No/Cancel), answered No;
- copy time;
- 0 processes after;
- folder deleted;
- free memory before, at close and after.

| Row | Status | Specific checks |
|---|---|---|
| D0a | DONE | 30 s wait, no dialogs, no screenshots; prompt appeared |
| D0b | DONE | Show Tables and Select Combos opened once, cancelled; 0/3 and 0/3; no KSD |
| D1 | DONE | setCalls = 0; run status 4 for all cases; JointReact rc 1 in both observations |
| D2 | DONE | setCalls = 1; JointReact rc 1 → rc 0 (ULS1: 1 row) |
| D3 | DONE | setCalls = 2; after "off" the flags read back off, but JointReact still rc 0 with ULS1 |
| D4 | DONE | setCalls = 2; Dead off, then on → JointReact rc 0 with Dead |
| D5b | DONE, one item missing | `.EDB` alone, 1 file, 171 224 bytes. Run status and rc are **not recorded**, because KSD stops at the lock gate before any observation. The substitute evidence (open padlock, results commands greyed, no Analysis Results group, KSD read locked = false) is sufficient for the conclusion "opens unanalysed" |
| D6 | **PASS** | See below |

D3 and D4: the display lists come from Show Tables screenshots and the operator log. The API display-selection read itself returned rc 1 in D1–D4, so it was unavailable.

### D6 against the frozen oracle

| Criterion | Result |
|---|---|
| Verdict PASS, snapshot written | Yes (snapshot SHA-256 `67b91384…8a71f`) |
| Raw values within 1e-6 relative | SLS1 max deviation 3.1e-16, ULS1 4.4e-16 (N, N·mm) |
| ULS1 transfer (75, −2100, 270) | Auditor recomputed 75.000000 / −2100.000000 / 270.000000; SLS1 50 / −1500 / 180 |
| Copy hash before = after = P1 | Yes |
| Lock state | true in both reads |
| Run status 4 | Yes, for all four cases. Recorded by an extra read-only probe **after** the extraction. This is a declared deviation; it is accepted because Run was not pressed and the reactions were read |
| No Run; save prompt answered No | Yes |

### NA rows

- **NA-02:** the D6 oracle part is met for the research extractor. It must be repeated on the CI-4 production path (`13-CI4-Frozen-References.md` §7).
- **NA-01 stays OPEN:** D1 and D3 were run once (n = 1), and the frozen criterion asks for n = 2. `13-CI4…` §7 item 8 makes the CI-4 native procedure supply the repeat.

### Observations (from the evidence) and hypotheses (not proven), kept apart

Observations:
1. ETABS raises the same save prompt on a copy that was opened, left 30 s and closed with no dialog and no KSD (D0a). So the I02 R4 save prompt is not proof of a KSD change. The PM's reading is supported.
2. After Set(ULS1 on) then Set(ULS1 off), JointReact still returns ULS1, and Show Tables still shows ULS1 1 of 3 (D3). After Set(Dead off) then Set(Dead on), Dead appears in the display (D4). This holds for this fixture, at n = 1.
3. In D6, KSD's production transaction "restored and read back" the Results.Setup flags. A later probe on the same copy still read display combos [ULS1, SLS1] and JointReact rows for SLS1 and ULS1, with the combo flags off. **The existing restore therefore does not return the session to its earlier observable state.** The tool's own message says so ("display selection … not verified").
4. A copy of the `.EDB` alone opens unanalysed (D5b).
5. A complete 21-file copy gives the exact row 3.3 reactions without reanalysis, and the original stays unchanged (D6).

Hypotheses (as the README states them, unproven): "Set(true) adds to the display selection and Set(false) does not remove it"; "JointReact follows the display selection". **Option C does not depend on either.**

### Is option C (19:15 steps 1–7, 19:20 addendum) supported by R02?

**Yes, with conditions. No blocker.**

Supported by the evidence:
- a full-set copy extracts exact results with no reanalysis and with the original unchanged (obs. 5);
- the `.EDB` alone is not enough (obs. 4);
- touching the live session's selection leaves a trace that the current restore does not undo (obs. 2–3). This is why step 2 of 19:10 (no Set on the live session) is needed;
- on the tiny model: copy about 25 ms, open about 14 s, extraction 0.35 s; one instance cost about 0.5 GB.

Not covered by R02. These are conditions for CI-4, set as frozen criteria in `13-CI4-Frozen-References.md`, and are not blockers for building:

| Condition | Frozen in |
|---|---|
| R02 never started or exited an ETABS instance through the API. Copies were opened from Explorer and attached by PID. Whether `ApplicationStart` / `OpenFile` / `ApplicationExit(false)` close the copy without a prompt or leftover process is unverified | §1 G3, §5 I1 |
| R02 never had two ETABS instances at once (0 processes between rows). Licence-seat behaviour, memory with two instances and attach ambiguity are unverified | AUD-R1-033; §7 item 9 |
| Only the `.EDB` was hashed; the 20 companion files were listed, not hashed | §2 C2 |
| The read-only live calls (selection, coordinates) were not exercised on a live model | §7 items 2–3 |
| The fixture is 451 KB, so the timings and memory do not represent production models | §7 item 10 |
| A timestamp staleness rule would warn on the valid B06 fixture (`.EDB` 12-08 newer than `.OUT` / `.K_*` 12-04) | §2 C5 |

### Findings

- **AUD-R1-033 (MEDIUM, new, not blocking the CI-4 build; blocking native acceptance of CI-4):** option C needs a second ETABS instance at the same time as the engineer's. Nothing in R02 shows that the owner's licence and an 8 GB PC allow it.
- AUD-R1-023: recurrence noted.
- AUD-R1-003 (HIGH) remains OPEN. NA-01 to NA-11 are not complete.

### Verdict

R02 evidence accepted: D0a–D4 DONE, D5b DONE (one item substituted), D6 **PASS**. It supports the PO's option C decision; no blocking finding for the CI-4 build.

## DR-15: `dev/r1-trial-1` c1430e2..aba1466 (R1-CI4, option C, isolated-copy extraction); 58d0fe9 adds DEV's report text only

**Basis:**
- `pm/log` entries of 2026-12-29: 19:10 (PO decision, option C), 19:15 (steps 1–7) with the 19:20 addendum, 19:30 (parallel and sequential modes, AUD-R1-033), 20:10 (AGENTS.md exception);
- the auditor's frozen criteria `13-CI4-Frozen-References.md` (`7343bb6`), committed while DEV's head was `c1430e2`.

The PC was not used and ETABS was not run. Every CSI call in this delta is `[UNVERIFIED-API]` and has been compiled only against the stub.

### Where each test ran

| Run | Where | Result |
|---|---|---|
| Five test projects at aba1466 | Cloud Linux (auditor) | **1000 / 0 / 0** (Core 582, P0 226, Persistence 31, Presentation 114, Reporting 47) |
| Auditor mutation set (23 mutants) | Cloud Linux | `evidence/dr15/ci4-mutation-results-*.txt` |
| Auditor probe (5 tests, partial class over DEV's fakes) | Cloud Linux | `evidence/dr15/AuditorCI4Probe.cs`, `ci4-probe-*.txt` |
| Static scan (src, tools) | Cloud Linux | Below |
| Real-API build, plug-in loaded in ETABS, native CI-4 procedure | — | **NOT RUN** (KSD-FD-TESTER, after the PM's order) |

### Frozen criteria

| ID | Result | Evidence |
|---|---|---|
| G1 allowlist | **Met for the live session through the plug-in** | `ILiveModelReads` has exactly 6 reads (`GetModelFilename`, `GetModelIsLocked`, `GetPresentUnits`, `Analyze.GetCaseStatus`, `SelectObj.GetSelected`, `PointObj.GetCoordCartesian`). `cPlugin` touches the live `SapModel` only through these reads, plus `GetModelFilename` in `Main` |
| G2.1 type separation | Met | `IsolatedCopyExtraction` receives a `LiveSelection` (data), never the live interface; DEV's reflection test pins this |
| G2.2 guard test | Met | Recording proxy over every live read, on the happy path and on 9 injected read failures × 2 modes |
| G2.3 mutation | Met | M01 (a Set inside the wrapper), M02 (a `Results.Setup` Get in `Main`), M03 (`ClearSelection` in `Main`), M04 (a Set member on the interface) and M05 (a Set site back in the attached reader) are each killed by DEV's tests. M02/M03 survived my first, filtered run only because the filter left out `EtabsPluginLauncherAuditTests`; the full P0 suite kills them |
| G2.4 static scan | Met, with one observation | Set*/OpenFile/ApplicationStart/ApplicationExit exist only in `EtabsIsolatedCopySession.cs`. `.Kill` exists only in `IsolatedCopyFiles.cs`, by PID. The plug-in has no stored model reference besides the wrapper's. No production project references research or probe tooling. Observation O-1 below |
| G3 own instance, path check, own-PID end | **Not met: AUD-R1-034 (HIGH)** | The path check exists and is mutation-tested (M06 killed). The own-PID end refuses the live PID (M08 killed). But see AUD-R1-034: an instance that is, or may be, the live one is still given `OpenFile` and `ApplicationExit(false)` |
| G4 Set path unreachable for an attached session | Met | `EtabsSourceReader.GrantOutputSelection` always refuses. `Ksd.Etabs.Extract` refuses `--select-*` / `--diagnose` (exit 64). M05 killed |
| C1 file set | Met | `<name>.*` in the top folder, case-insensitive, exact base name (`B06-F01-EV04-old.EDB` and `Other.EDB` excluded in the tests) |
| C2 hash every original | Met | SHA-256, length and time of every file, before the copy |
| C3 copy = original | Met; test gap | The whole check is mutation-tested (M13b killed). Disabling only the hash half survives (M13), because the test corrupts by appending bytes, so a same-length corruption is untested. AUD-R1-035 |
| C4 run folder | Met | New, non-empty, validated run-id; an existing folder is refused; `DeleteFolder` deletes only a direct child of `%TEMP%\KSD` (tested against the root, `..`, a nested folder and the parent) |
| C5 timestamp warning advisory | Met | Compares the `.EDB` with the **newest** `.Y*` file, so it does not fire on B06 (`.Y` 12-10 > `.EDB` 12-08). Wording "may"; never the gate |
| C6 missing companion | Met | The copy opens unlocked, giving BLOCKED R1 (M17 killed) |
| R1 / R2 copy gate | Met (M17, M18 killed) | R2 is stricter than frozen: **every** case in the model must be finished, not only those the combinations need (observation O-2) |
| R3 live locked | Met (M19 killed) | — |
| R4 no RunAnalysis / unlock | Met | Static scan: no `RunAnalysis`, `SetModelIsLocked` or `SetRunCaseFlag` anywhere |
| K1–K8 | Met | DEV's K1–K8 tests match the frozen cases. Tolerance mutants at 0.5 mm (M14) and 2 mm (M15) and the Z-ignored mutant (M21) are each killed. K8 re-reads the copy's units and lock |
| §5 happy path | Met | Probe P4: raw rows for point 1 only. SLS1 (−50, 1500, −150) and ULS1 (−75, 2100, −225); the case Dead is not imported. ENV1 is kept in the raw snapshot typed Envelope and refused by `ReactionImport` (unchanged rule). Provenance = the original path |
| F1–F16, I1–I6 | Met on the fake paths, except AUD-R1-034 | Removing the close (M09), the delete (M10), the re-verification (M11) or the timestamp in it (M12), letting a forced end still import (M20), or leaving a late start open (M23) is each killed. M07 (path prefix without separator) survives: AUD-R1-035 |
| M1 memory | Met (M16 killed at exactly 2.5 GB) | Warning only; KSD recommends sequential in a dialog (19:30) |
| M2 summary / provenance | Met | Run-id, mode and choice, file count, bytes, four timings, memory before/after, original `.EDB` hash. Snapshot identity = the original path, with the note "read from a disposable copy" |
| §7 native procedure | Met, two corrections | n = 2, the D1 baseline on the engineer model, save prompt not a criterion, two processes then one, licence and memory, > 50 MB model: all present. Corrections in AUD-R1-036 |
| 19:20 boundary disclosure | Met | `ReportBuilder.BoundaryLimitation` and TRIAL-GUIDE.md |

### AUD-R1-034 (HIGH): an instance that may be the engineer's own ETABS is still opened into and exited

Auditor probe on DEV's fakes, `evidence/dr15/ci4-probe-results-aba1466.txt`:

| Probe | Set-up | Observed | Required (frozen G1, G3, I6) |
|---|---|---|---|
| P1 | The started instance reports the **live PID** | BLOCKED correctly before `OpenFile`, but the cleanup then calls `CloseWithoutSaving`, which is `ApplicationExit(false)` | No `ApplicationExit` on the live session. That call closes the engineer's ETABS **without saving**, so unsaved work is lost |
| P2 | The started instance's PID could **not** be identified (`ProcessId` null) | `OpenFile`, the reads, then `ApplicationExit(false)`; verdict PASS | No `OpenFile` into an instance not shown to be new. If it were the live one, `OpenFile` replaces the engineer's open model |
| P3 | PID unknown, and the instance reports the **original** model (the signature of having reached the live session) | BLOCKED by G3, then `ApplicationExit(false)` | No exit of an unidentified instance |

**Cause.**
- `EtabsIsolatedCopySession.Start` takes the PID as "the one ETABS process that appeared"; otherwise the PID is null.
- `IsolatedCopyExtraction` checks the PID against the live PID only when both are known. The `finally` closes any session.
- `CreateObjectProgID` + `ApplicationStart` are expected to create a new instance, but this is `[UNVERIFIED-API]`. DEV's own live-PID check shows that the case was anticipated; its cleanup then does the harmful thing.

**Severity.** HIGH under frozen §9: a G1 violation (`ApplicationExit` and `OpenFile` on the live session) is reachable in production whenever the launcher reaches the live instance or cannot name the new PID. It does not block the native CI-4 test, whose engineer models are disposable copies; that test is where the real behaviour will be seen.

**Required correction:**
- Before `OpenFile`, require a positively new instance: exactly one new ETABS PID, different from the live PID, started after the run began.
- Otherwise end BLOCKED **without** `OpenFile` and **without** `ApplicationExit`: release the COM references only, and tell the engineer which PID to check.
- In the cleanup, call `ApplicationExit(false)` only for such a positively identified instance.
- Add tests P1–P3, which fail at aba1466.

### AUD-R1-035 (LOW): two test gaps in the cleanup and copy checks

- **M13:** the copy-hash half of C3 can be removed without any test failing. Add a same-length corruption.
- **M07:** the G3 prefix check without its trailing separator survives. Add a sibling folder whose name extends the run folder's (`<run>` vs `<run>0`). The code is correct today.

### AUD-R1-036 (LOW): two corrections to `NATIVE-TEST-CI4.md`

1. **N5.** The "R02 probe" must be run with the R02 extractor build (`research/ev-04c-r02`, extractor SHA-256 `4290E3EA…5A08`). At aba1466 the CI-4 tool refuses `--diagnose` with exit 64. The step should name the build and its path.
2. **B3.** Moving a point in an analysed (locked) model makes ETABS unlock it first. The likely result is then BLOCKED by R3 ("not locked"), not the point-mismatch message. The step should accept either and record which one appears. It should also record whether ETABS changed any file on disk when it unlocked (the H0 comparison).

### Observations (not findings)

- **O-1.** The Batch 06 `--fixture` mode stays in the shipped `Ksd.Etabs.Extract`. It attaches to a running ETABS (`GetObject`/`GetObjectProcess`) and calls `Results.JointReact`, with no Set. The UI no longer uses it. Recommendation: gate it as TEST-ONLY (environment variable), so that it cannot be pointed at an engineer's session.
- **O-2.** R2/R3 require every case in the model to be finished. A model with an optional case never run (for example a pushover case) is blocked. This is the safe direction; the PM may narrow it to the needed cases later.
- **O-3.** In parallel mode the engineer's ETABS stays open on the original files. Whether it rewrites any companion file during a run (`.ebk`, `.$et`, `.LOG`) is unknown. If it does, the I3 re-verification will report "SOURCE CHANGED" with no fault in KSD. The native runs N and B will show it.
- **O-4.** The PM ruling of 20:10 item 1 (the AGENTS.md exception and a static test that these members are unreachable from the live-session code) is not in this range. It is DEV's next step.

### Verdict

**CI-4 is not yet accepted.** The design follows the frozen criteria closely, and 20 of 23 auditor mutants are killed (M07 and M13 survive; M22 did not compile). But AUD-R1-034 (HIGH) must be fixed and re-reviewed before CI-4 is used on a real engineer's session. The native CI-4 test may proceed on disposable engineer copies, with the AUD-R1-036 corrections.

---

## DR-16: `dev/r1-trial-1` 58d0fe9..a56a70d (R1-T3e, AUD-R1-005 EQU/UPL); e33a17a adds DEV's report text only

**Basis:** `pm/log` 2026-12-29 19:35 (PO decision (c)) and 20:10 (item 2 confirmed; item 3, seismic/accidental, pending). Oracle: the auditor's 288-footing EQU/UPL probe (`probe-gt`, 045b7dd, register addendum 12), unchanged except for the new rule (`probe-dr16`).

### Where each test ran

| Run | Where | Result |
|---|---|---|
| Five test projects at a56a70d | Cloud Linux (auditor) | **1006 / 0 / 0** (Core 588, P0 226, Persistence 31, Presentation 114, Reporting 47); equals the PM's count |
| `probe-dr16` at a56a70d and at 58d0fe9; `probe-gt` at 58d0fe9 | Cloud Linux | `evidence/dr16/` |
| Mutation of the stabilising rule | Cloud Linux | `evidence/dr16/t3e-mutation-results-a56a70d.txt` |

### What changed

- EQU overturning and UPL uplift apply KSD's own factors to the stabilising actions that KSD adds:
  - foundation, backfill and stem weight × min(γ_G of the combination, P45 = 0.9);
  - surcharge × min(γ_Q, P46 = 0).
- The structural action and the water uplift keep the combination's factors. The destabilising side is unchanged.
- P45 and P46 are PendingVerification with candidates 0.9 and 0. The seed profile therefore BLOCKS EQU/UPL, and the TEST-ONLY profile uses the candidates. Seed version 0.2.3-draft.
- The trace shows γ_G,stb and γ_Q,stb and each term's factor. The report shows E_dst / E_stb and V_dst / G_stb+R_d.

### Oracle (same seed, the same 600 footings and 288 high-factor cases as at 045b7dd)

| Check | a56a70d vs new rule | 58d0fe9 vs new rule | 58d0fe9 vs old rule |
|---|---|---|---|
| EQU overturning | **2400/2400** (4.4e-16) | 836/2400 | 2400/2400 |
| UPL uplift | **600/600** (4.0e-16) | 269/600 | 600/600 |
| GT01 SLS, GT01 ULS, GT02 | identical to 58d0fe9 | — | — |

- **Overturning U** rises up to **1.86 times** and crosses 1.0 in **5** footings, as predicted in addendum 12.
- **Uplift U** rises in 331 footings (up to 1.86 times) and crosses 1.0 in 12.
- **Trace.** γ_G,stb = 0.9 and γ_Q,stb = 0 are shown in 600/600 footings. EQU/UPL have no PASS in the TEST-ONLY profile (NotVerified at best).
- **GT01 SLS and GT02 drained.** My 045b7dd-era oracle now disagrees on these (0/600 and 236/400). It does so identically before and after T3e, so this is outside the delta. The likely cause is the later stem-weight declaration (CI-10), which my old oracle lacks. To be re-baselined in a later review; not a finding.

### Changed expected values

Seven Batch04 assertions, each with a reason:
- self-weight × 0.9 in E_stb and G_stb+R_d (was × 1.0);
- the anchored-uplift U is 200 / (0.9·112.5 + 100);
- one new case: a combination factor of 0.8 is kept (min rule);
- the seed version moves 0.2.2 → 0.2.3-draft.

All are correct. No test weakened and no tolerance changed.

### Mutation

| Mutant | Result |
|---|---|
| T1: permanent keeps the combination factor | Fails 3 of DEV's 6 T3e tests |
| T2: surcharge keeps its factor | Fails 2 |
| T3: always 0.9, raising a lower factor | Fails 1 |
| T4: destabilising side also reduced | Survives, but it is equivalent: KSD's added weights and surcharge always act downward inside the base, so they are never on the destabilising side |

### Findings and observations

- **AUD-R1-005 CLOSED** (a56a70d). Values TEST-ONLY until the CES wording is confirmed.
- **Observation:** the rule is applied to every combination that reaches EQU/UPL, **seismic included**. The PM recommendation of 20:10 item 3 (fundamental combinations only; seismic/accidental keep their factors, capped at 1.0) waits for the PO. DEV is to change it after the PO answers; re-check then.
- No new finding.

### Verdict

T3e accepted.

*Not reviewed in DR-15/16: DEV's later T3f (`40918a6`, report `0a143ae`, the AGENTS.md exception and the seismic EQU/UPL rule). It is outside the ranges of the PM's 20:10 order.*

## DR-17: `dev/r1-trial-1` e33a17a..40918a6 (R1-T3f: AGENTS.md exception for the copy instance; seismic/accidental EQU/UPL rule); 0a143ae adds DEV's report text only

PM log 2026-12-29 20:10 item 1, 20:15 (PO decision), 20:30 and 20:50. Cloud Linux only, no PC use. **NOT FOR CONSTRUCTION.**

| Item | Where | Result |
|---|---|---|
| Five test projects at 40918a6 | Cloud Linux (auditor) | **1021 / 0 / 0 (Core 599, P0 230, Persistence 31, Presentation 114, Reporting 47); equals DEV's 1021** |
| AGENTS.md exception text | Reading | PASS. It is limited to the instance KSD started, after G3, with one code site; the general prohibition stays. T3g adds the "positively identified" rule (20:50). |
| `T3f_AgentsExceptionTests` | Reading, plus auditor static scan | PASS. Its regex finds the three calls only in `EtabsIsolatedCopySession.cs`, `ApplicationExit` only with `false`, and none in the plug-in, the live interface, the attached reader or the orchestrator. The plug-in project references no KSD assembly. A path check sits before `OpenFile`, and G3 before any Set or Results call. |
| Seismic rule: probe-dr17 (300 of 600 EQU combinations declared seismic; same seed as DR-16) | Cloud Linux | **EQU 2400/2400, UPL 600/600.** The trace carries the situation code and the oracle factors in 600 of 600 (0.9 / 0 fundamental; min(γ, 1.0) seismic). GT01 SLS (0/600) and GT02 drained (236/400) disagree exactly as at 58d0fe9 and a56a70d (pre-existing, CI-10 stem weight; not a T3f effect). |
| T3f mutation (7 mutants: seismic as fundamental, cap 1.1, unknown situation dropped from EQU or UPL, seismic surcharge 0, trace code lost, seismic blocked without P45/P46) | Cloud Linux | **7 of 7 killed** by DEV's tests |

**Unknown situation:** checked as fundamental (0.9 / 0), and the trace shows code 9. This is the safe direction, as instructed.

**Accidental combinations:** there is no class in R1. They map as EQU and take 0.9 / 0 (PM 20:30: stricter; the 1.0-cap class goes to the R2 backlog). No finding.

**Verdict:** T3f accepted. **No new finding.**

## DR-18: `dev/r1-trial-1` 0a143ae..435d054 (R1-T3g: AUD-R1-034, -035, -036, `--fixture` gate); dacf49c adds DEV's report text only

PM log 2026-12-29 20:50. Re-review of CI-4 against the frozen criteria (7343bb6) and the DR-15 findings. Cloud Linux only, no PC use. **NOT FOR CONSTRUCTION.**

| Item | Where | Result |
|---|---|---|
| Five test projects at 435d054 | Cloud Linux (auditor) | **1040 / 0 / 0** (Core 599, P0 248, Persistence 31, Presentation 115, Reporting 47); equals DEV's 1040 |
| Auditor probe from DR-15 (P1–P5, renamed so it runs next to DEV's copy) | Cloud Linux | **5 / 5 PASS** (P1–P3 failed at aba1466) |
| DEV's adoption of P1–P3 (`T3g_Aud034Tests`) | Reading | Same scenarios. The assertions are stricter than mine: BLOCKED with the PM's message, `Calls == ["release"]`, no forced end, no snapshot, folder deleted, originals untouched |
| CI-4 mutation (35 mutants: the DR-15 set re-targeted, plus 12 new on identification, release and the gate) | Cloud Linux | **34 killed, 1 equivalent** (details below) |
| Static scan (src, tools) | Cloud Linux | PASS (details below) |
| `NATIVE-TEST-CI4.md` N5 and B3 | Reading | PASS. N5 names the R02 extractor (`research/ev-04c-r02` 372ff6a); its SHA-256 equals the one in the R02 evidence. B3 expects R3 "not locked"; a point-mismatch block is also accepted, and the operator records which one appeared |
| Real ETABS API, plug-in, native test | — | **NOT RUN** (KSD-FD-TESTER, after this review) |

**Static scan details:**
- `OpenFile`, `ApplicationStart` and `ApplicationExit` appear only in `EtabsIsolatedCopySession.cs`, and there is no `ApplicationExit` on a start failure.
- `Kill` appears only in `EndProcess(pid)`, which refuses a process that is not ETABS. All `GetProcessesByName` uses are listings.
- The plug-in has no Set or Results call.

**AUD-R1-034 (HIGH): CLOSED.**
- **Before `OpenFile`,** the orchestrator lists the ETABS PIDs, starts the instance, and requires all of the following:
  - the PID is known;
  - the live PID is known;
  - they differ;
  - the PID did not exist before the start;
  - it is the only new ETABS PID.
- **Otherwise:** BLOCKED with "Copy instance could not be identified; nothing was opened; close any extra ETABS yourself". `ReleaseWithoutExit` is called and nothing is opened.
- **Exit and forced end:** `CloseCopy` (`ApplicationExit(false)`, then the forced end by PID) runs only when `identified` is true.
- **Start failures and late starts:** a start failure releases without exit, and so does a late start after the time-out.
- **Mutation:** every relaxation of an identification condition is killed (N1, N3–N8), as are exiting an unidentified session (N2), skipping the release (N9), exiting a late start (M23′) and opening before identification (N12).
- **Equivalent mutant M08′:** dropping `livePid.HasValue` from the forced-end guard survives, but it is equivalent. `CloseCopy` is reached only when `identified` is true, which already requires a known live PID different from the copy PID, and `ProcessId` is get-only. The guard is defence in depth.

**AUD-R1-035 (LOW): CLOSED.** There are new tests for a same-length one-byte corruption (C3) and for a sibling folder `run-x2` (G3). M13 (the hash half of C3) and M07 (prefix without separator), which survived in DR-15, are now killed.

**AUD-R1-036 (LOW): CLOSED.** N5 and B3 are corrected as above.

**`--fixture` gate (DR-15 observation O-1): DONE.**
- The tool refuses `--fixture` with exit 64 unless `KSD_ALLOW_TEST_PROFILE=1`, which is the same switch as the app's TEST-ONLY profile (a test pins them equal). The check happens before anything attaches.
- Mutants N10 (gate always open) and N11 (tool skips the gate) are killed.

**Residual notes (not findings):**
- The identification relies on process listings that are [UNVERIFIED-API] on real Windows/ETABS (COM out-of-process start, `ApplicationStart` behaviour). The native test must show the positive-identification log line in both modes.
- If identification fails, a KSD-started instance may be left running, and the engineer is told to close it; this is the PM's accepted trade-off.
- Two DR-15 observations remain for the native run: O-2 (R2 requires every case to be finished) and O-3 (companion files and "SOURCE CHANGED" in parallel mode).

**Verdict:** **CI-4 accepted on cloud evidence, and fit for the native CI-4 test**, on disposable engineer copies, per `NATIVE-TEST-CI4.md` at 435d054. This is not production authorization. Real-API acceptance depends on the native run.

## DR-19: native CI-4 evidence, `evidence/r1-ci4-native` @ 8f0dfba (code 435d054), with the PM rulings of 2026-12-30 00:10

Review of committed evidence only: no PC use, no ETABS. The tests themselves ran on the owner's Windows PC (KSD-FD-TESTER, 2026-12-29 23:00–23:55 EAT). **NOT FOR CONSTRUCTION.**

The auditor's own checks are reproducible with `evidence/dr19/dr19-check.py` (output `dr19-check-8f0dfba.txt`). They re-derive every hash comparison, every reaction value, every PID and every window title from the raw files, not from the README.

| §7 criterion (13-CI4-Frozen-References.md) | Evidence | Auditor verdict |
|---|---|---|
| 1. Fresh full copies; hash all files before and after | P3/P4; H0/H1 in every run | **PASS.** Opened with the Windows default open action from a script, not a physical double-click; this is the same shell verb, a recorded deviation, accepted |
| 2. Before import: 0/3 cases, 0/3 combos | `screens/B-N0…`; A in the log (the screenshot belongs to the abandoned attempt and is excluded) | **PASS** |
| 3. After import: the same counts; R02 probe gives the D1 state | `screens/A-N4…`, `B-N4…` (seen: 0 of 3, 0 of 3); `A/N5`, `B/N5` | **PASS, n = 2.** R02 build SHA-256 `4290…5A08` in both console files; the README's "5F08" is a typo. Cases on, combos off, display read rc 1, JointReact rc 1 |
| 4. Save prompt recorded, not used as a criterion | N7 | **PASS** |
| 5. 2 ETABS processes during the run, 1 after; run folder gone | samples (max 2; 1 in sequential), N3, JSON `tempFolderDeleted` | **PASS** |
| 6. Values ULS1 75/−2100/270, SLS1 50/−1500/180 | Reactions JSON for A, B, S | **PASS.** All three runs are **bit-identical** to the EV-04 I02 row 8 extraction of the same fixture (max diff 0.0 N and N·mm) |
| 7a. `.EDB` alone gives BLOCKED R3 | B1 | **PASS** |
| 7b. Copy without `.Y*` gives BLOCKED R1/R2 | B2 | **PASS.** "The copy opened unlocked"; copy closed without saving; files restored and equal to H0 |
| 7c. Point moved without saving | B3 | **PASS** with the R3 message. `GetCoordCartesian` **does** read the unsaved position (X = 10 mm). The move needs an unlock first, and ETABS deletes 15 result files on unlock, before KSD runs (the hash file is taken 71 s before the import) |
| 8. n = 2 | A and B | **PASS** |
| 9. Licence and memory with two instances | 5 two-instance runs (A, B, B2, B5, L) | **PASS.** No licence window in any sampled title. Peak about 1.1 GB for two instances; lowest free 1.67 GB |
| 10. Model > 50 MB | Row L: 131.6 MB, 23 files, 5 supports, 61 cases | **Recorded:** 21.75 s in total, 535 rows. Owner's data is not committed (name scan clean) |

**PM rulings of 00:10:**
- **N6: agreed.** The repository test predates CI-5 and stops at the unacknowledged ENV1; it compared no number. The tester's separate check and the auditor's independent comparison above both match. Values: PASS. The test fix is T3h item 2.
- **N8: agreed, with the amended criterion.**
  - Content (SHA-256 and length) of every original is unchanged in every run (A, B, B2, B4, B5, S, L, and control C0).
  - The only time-stamp changes are on `.Y`, `.Y$$`, `.Y_` and `.Y_1`, which C0 (no plug-in, no KSD) also changes.
  - One addition for the procedure amendment: a **new `.ebk`** appears in B1 and L. ETABS writes it on open, before the plug-in runs, with content identical to the `.EDB` (B1: created 60 s before the import; L: same SHA-256 as the `.EDB`). The amended wording covers time stamps only; it should name the `.ebk` too.
- **B5: agreed** (fixture defect: point 2 is the free column top at Z = 3000; row L covers multiple supports). Separately, the B5 message advises "re-run the analysis", which does not help when a free joint is selected. This is not in the T3h list (observation O-6).

**NA status (07-Native-ETABS-Acceptance.md):**

| Item | Status |
|---|---|
| NA-01 | D1 state repeated n = 2 (N5). D3 is superseded: the output-selection transaction is not in the product |
| NA-02 | Done (DR-13) |
| NA-03 | **PASS** |
| NA-04 | **PASS** (B1, B2, B3; boundary disclosure DR-15) |
| NA-05 | Multiple supports PASS (L); a rotated-axes refusal on Windows is **NOT RUN** |
| NA-06 | Envelope and the multi-row linear-additive case are refused natively; RSA and nonlinear **NOT RUN** natively |
| NA-07 | Units other than N-mm **NOT RUN** |
| NA-08 | Superseded by positive identification: the attach path is not used; `--fixture` is TEST-ONLY |
| NA-09 | Package: no CSI DLL; the extractor is the CI-4 build (SHA-256 `db57…`, not the R02 `4290…`); static audit on source (DR-18). A binary audit of the package is **NOT RUN** |
| NA-10 | **PASS** |
| NA-11 | Import to footing proposal shown; design and report from a native import, and import from the package folder, **NOT RUN** |

**Finding status:**

| Finding | Status | Reason |
|---|---|---|
| **AUD-R1-003 (HIGH)** | **CLOSED** at 435d054 and 8f0dfba | Live-session protection is established natively for the isolated-copy path: no Set on the live session; display selection unchanged (0/3 and 0/3; 56/56 and 60/60 in L); D1 state after the import (n = 2); originals unchanged in content; positive identification in every run. The research output-selection transaction is unreachable in shipped code (`GrantOutputSelection` returns null). |
| **AUD-R1-008 (MEDIUM)** | **CLOSED** | The self-attested authorization has no effect in shipped code (`GrantOutputSelection` always refuses; `--diagnose` gives exit 64; `--fixture` is TEST-ONLY). The R02 build that honours it is research-only and not in the trial package. |
| **AUD-R1-009** | **OPEN**, downgraded **MEDIUM → LOW** | Gaps 1 (n = 2), 2 (implemented option C), 3 (staleness) and 5 (two processes) are closed natively. Gap 4 remains: rotated-axes refusal, RSA/nonlinear refusal and kN-m units on Windows (NA-05/06/07). It blocks production, not the trial. |
| **AUD-R1-033 (MEDIUM)** | **CLOSED** | Five two-instance runs with no licence window; memory recorded (lowest 1.67 GB); positive identification in both modes; sequential fallback works (S, and S5 never closes ETABS). Residual: one PC and one licence; TRIAL-GUIDE should say what to do if a licence prompt appears (O-7). |

**Observations (no severity; for the PM):**
- **O-5:** the README says the user profile was redacted, but one Windows profile folder name remains in `trial-1/T3c-ui-start.txt` line 13. It is not the owner's name; the PM decides whether to redact.
- **O-6:** the B5 advice "re-run the analysis" is wrong for a free joint; "select support joints only" would help. Not in T3h.
- **O-7:** TRIAL-GUIDE has no line on a licence prompt for the second instance (answer: use sequential). Also, its ETABS launch line sets `KSD_ALLOW_TEST_PROFILE=1` for ETABS, which also opens the `--fixture` gate for the extractor it starts. That mode is read-only (no Set reachable), but the variable is needed only by the app.
- **O-8 (AUD-R1-023 class):** commit 8f0dfba is authored as an AI assistant identity with an AI co-author trailer, not a KSD role. It contains no model identifier.
- **Tester findings 3, 4 and 7** are already in T3h (items 3, 4) or are ETABS behaviour (7). Finding 5 (unlock deletes the result files) is ETABS behaviour, now warned in TRIAL-GUIDE.

**Verdict:** the native CI-4 evidence supports CI-4 for the trial on Windows. PASS on all §7 criteria, with the 00:10 rulings. AUD-R1-003, 008 and 033 are CLOSED; AUD-R1-009 stays OPEN (LOW). This is not production authorization.

## DR-20: `dev/r1-trial-1` 8f0dfba..3dff331 (R1-T3h); 6ca90c4 adds DEV's report text only

PM log 2026-12-30 00:10 (T3h instruction) and 00:30. Cloud Linux only, no PC use. **NOT FOR CONSTRUCTION.**

| Item | Where | Result |
|---|---|---|
| Five test projects at 3dff331 | Cloud Linux (auditor) | **1046 / 0 / 0** (Core 600, P0 252, Persistence 31, Presentation 116, Reporting 47); equals DEV's 1046 |
| Item 2, N6 test acknowledges ENV1 | Cloud Linux, the three native snapshots fed to the test | **PASS.** The test passes at 3dff331. At 8f0dfba it fails with the tester's ENV1 message. With one value moved by 1 kN it fails at 3dff331, so it compares numbers (`evidence/dr20/n6-native-snapshot-check.txt`) |
| Item 3, multi-row label | Reading, plus mutation | **PASS.** "Not importable: n rows per support (R1 allows one)", with the worst support counting; the import gate is unchanged (Core test: Max/Min blocked, no actions). Mutants H1 and H2 are killed. The tick box is still enabled (PM 00:30: next batch, low priority) |
| Item 4, no-import summary | Reading, plus mutation | **PASS.** A non-PASS run starts "No reactions imported: <reason>" and keeps the run details. The copy line distinguishes "no instance started", "could not be identified: released without closing", and "closed without saving". A PASS is unchanged. Both the tool's log and stdout (which the app shows) use `Summary()`. Mutants H3–H7 and H9 are killed |
| Item 5, N8 and B5 in `NATIVE-TEST-CI4.md` | Reading | **PASS.** N8 states the PM's amended criterion and names the `.ebk` (the DR-19 addition), with a no-plugin control per model. B5 uses two restrained joints, or is "covered by row L" |
| CI-4 guarantees (G1–G4, I1–I5, AUD-R1-034 identification) | Diff reading | **Unchanged.** The orchestrator change only sets two record flags. No new CSI call; `T3f_AgentsExceptionTests` and the DR-18 probe tests still pass in the regression |

**AUD-R1-037 (LOW), new: test gap.**
- Mutant H8 survives: `CopyInstanceIdentified` is never set.
- Its only effect would be on the summary of an identified instance whose `ApplicationExit` and forced end both fail. The summary would then say "could not be identified: released without closing" instead of "Copy closed without saving: NO".
- The code is correct today. Add a summary test for that path.

**Verdict:** T3h accepted. One LOW test gap.
