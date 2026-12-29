# KSD-FD R1: consolidated audit findings register

- **Audit:** KSD-FD-R1 independent engineering and software audit (F01 isolated column footings, F02 isolated rectangular wall footings).
- **Audited baseline:** `origin/research/ev-04c-r02` at **9e8ecda6af4efd2b47de913f3b3aa84a79fa3a18** (2026-12-11).
- **Code under test:** 12f2c68144332db5ca084e92f94d5e14658a817f (EV-04C-R02). Commits 923cf6d and 9e8ecda change documents only.
- **Applies to every finding:** each one was observed at 9e8ecda; no developer commit after 9e8ecda exists (checked by `git fetch` on 2026-12-17).
- **Evidence:** `audit/r1/evidence/probe-results.md`, produced by `audit/r1/probe`, which runs the unmodified engine. The independent oracle is `audit/r1/oracle`.

**Kind of finding:**
- **V** (verified): reproduced by running the engine, or established by reading code against the cited reference.
- **H** (hypothesis): plausible but not established.
- **R** (recommendation).

## Summary

| ID | Sev. | Kind | Title | R1 blocking |
|---|---|---|---|---|
| AUD-R1-001 | **HIGH** | V | Concentric-punching scope gate uses base first moments only; a column moment cancelled at the base by H·h yields a false check-level PASS | **CLOSED at 89ed5a1** (DR-02) |
| AUD-R1-002 | **HIGH** | V | RC09 column–footing interface shear: full-area σ_n and cohesion with the resultant outside the joint; false PASS; no starter-bar tension check | **CLOSED at d6ebfbf** (DR-03); residual AUD-R1-020 |
| AUD-R1-003 | **HIGH** | V (from committed evidence) | Live ETABS session protection not established: the output-selection transaction changes in-memory state that it does not restore; the read path depends on GUI display selection | **Yes** (already release gate 9) |
| AUD-R1-004 | MEDIUM | V | Unmapped ETABS combinations are silently excluded and the import is still `Complete` | PO decision |
| AUD-R1-005 | MEDIUM | V (behaviour) / H (consequence) | GT02 sliding and other resistances use the combination's single permanent factor; no favourable-permanent (γ_G,inf) guard | PO / engineering decision |
| AUD-R1-006 | MEDIUM | V | Build not reproducible: no SDK pin; the test project fails to compile on .NET SDK 11 (CS0023) | **CLOSED at bb38044** (DR-01) |
| AUD-R1-007 | MEDIUM | V | EV-04 A_s,min benchmark is self-referential (tabulated f_ctm) and does not test the engine (formula f_ctm); 1.35 % difference | **CLOSED at edc7d9d** (DR-03) |
| AUD-R1-008 | MEDIUM | V | The output-selection authorization is self-attested: any .EDB path and hash can be registered, including a real model | Conditional (exclude from release package) |
| AUD-R1-009 | MEDIUM | V | The pending EV-04C-R02 Windows procedure is adequate for diagnosis, but not sufficient for native acceptance | No for running it; yes for native acceptance |
| AUD-R1-010 | LOW | V | Evidence files have no line-ending protection (no `.gitattributes`); Windows checkouts break the recorded SHA-256 | **CLOSED at bb38044** (DR-01) |
| AUD-R1-011 | LOW | V | Crack width (RC11) is checked for every SLS combination, not the quasi-permanent one (conservative) | PO decision |
| AUD-R1-012 | LOW | V | Stem or pedestal weight between the founding level and a support above the slab is omitted, while the backfill is stem-deducted | No |
| AUD-R1-013 | OBSERVATION | V | No footing can reach a final PASS at this baseline (candidate sets unapproved; RC03/RC10/GT03 permanently screening; seismic bearing mandatory without a "no seismic situation" declaration) | **Yes** (release gate) |
| AUD-R1-014 | OBSERVATION | V | RC04 Method A eligibility (l_bd(f_yd) + d) is a conservative interpretation of Figure 6.3; this is open PO gate 7 | **CLOSED at 4ff03b0** (DR-03); gate 7 parameters remain PO |
| AUD-R1-015 | OBSERVATION | — | FD01–FD05 Rev04 requirement documents are not in the repository or the audit environment (audit limitation) | **CLOSED at 1c19ddf** (DR-03) |

**Positive verification:** 48 quantities agree with the independent oracle. They cover reaction transfer, rotated import, rigid contact, row 8.8, concentric punching and F02. See `03-Verification-Evidence.md`.

---

## AUD-R1-001: concentric-punching scope gate ignores the column moment at the slab interface (HIGH, verified)

- **Affected requirement:** RC06 concentric punching. The scope is concentric loading only; eccentric punching is blocked pending release gate 4 (ADV-01 Rev03 + A1; EV-03 RC06).
- **Source:** `src/Ksd.Engineering/RcChecks.cs`, `ConcentricPunching.Evaluate`. The scope gate tests the base first moments `Qx`/`Qy` against TOL-T01. `FootingPipeline.cs` lines 173–176 call it.
- **Engineering reference:**
  - CES 149:2015 §6.4.3(3), Eq. 6.51: β = 1 + k·(M_Ed/V_Ed)·u₁/W₁. Here M_Ed is the moment transferred from the column to the slab.
  - §6.4.4(2): the reduced V_Ed,red inside the control perimeter.
- **Evidence:** probe D1 (`probe-results.md` §D1). Column action at the slab top (z = 0.6 m): H = 150 kN, M_top = −90 kN·m.
  - The base moment is −90 + 0.6·150 = 0, so the engine treats the case as concentric.
  - The moment transferred to the slab at the column face is 90 kN·m.

| N (kN) | Oracle U (Eq. 6.51, k = 0.6, minimum over a) | Engine U | Engine status |
|---|---|---|---|
| 2100 (M_top 45, H 75) | 0.8501 | 0.8227 | PASS |
| 2500 | **1.0346** | 0.9796 | **PASS** |
| 2550 | **1.0542** | 0.9993 | **PASS** |

- **Expected behaviour:**
  - The concentric scope gate tests the moment transferred at the column–slab interface (the column-top moment, in both directions) as well as the base first moments.
  - Any non-zero moment there (beyond TOL-T01) routes to the eccentric path, which is BLOCKED until gate 4.
- **Actual behaviour:** the check reports PASS (U < 1) where Eq. 6.51 gives U > 1. This is a check-level false PASS. Today it is masked at summary level only because the candidate check sets are unapproved (AUD-R1-013).
- **Recommended correction:**
  - Evaluate the scope gate on the support action transferred to the slab top: M at z = slab top, and H.
  - Block when |M| or |H|·(lever) is non-zero.
  - Record the interface moment in the trace.
  - Do not use the base resultant moment for this decision.
- **Required acceptance test:** an engine test with the D1 fixture.
  - N = 2550, H = 150 at z = 0.6, M_top = −90 must give RC06 BLOCKED (eccentric).
  - With M_top = 0 and H = 0 it must stay concentric with U equal to the oracle's 0.8227 at N = 2100.
  - Add a symmetric Mx variant.
- **R1 release-blocking:** **Yes.**

## AUD-R1-002: RC09 interface shear ignores the moment distribution at the joint (HIGH, verified)

- **Affected requirement:** RC09 column–footing interface shear transfer (restricted domain, EV-03 / EV-04).
- **Source:** `src/Ksd.Engineering/RestrictedDomain.cs`, interface-shear check:
  - σ_n = min(N/A_i, 0.6 f_cd);
  - v_Edi = H/A_i;
  - cohesion c·f_ctd over the full A_i;
  - A_s crossing taken as 0 unless declared.
- **Engineering reference:**
  - CES 149 §6.2.5(1), Eq. 6.25: v_Rdi = c f_ctd + μ σ_n + ρ f_yd(μ sin α + cos α) ≤ 0.5 ν f_cd.
  - σ_n is the minimum external normal stress across the interface. Where the interface is in tension, c f_ctd is taken as 0.
- **Evidence:** probe D2.
  - Inputs: N = 600 kN, M = 150 kN·m, H = 60 kN on a 0.4 × 0.4 m column; e = 0.25 m > c/2 = 0.20 m.
  - The resultant lies outside the interface: part of the joint is in tension, and no compression-only stress field exists without the starter bars.
  - Engine: **PASS, U = 0.122**, σ_n = 3.75 MPa (N/A_i), v_Rdi = 3.08 MPa.
- **Expected behaviour:**
  - Either BLOCKED when the column moment produces tension at the joint, or an evaluation over the compression zone only, with c = 0 where the joint is in tension.
  - The starter bars are then checked for the tension (anchorage into the footing and lap with the column bars).
- **Actual behaviour:** the check reports PASS on a full-area compression assumption that does not exist. No starter-bar (dowel) tension or anchorage check exists in R1.
- **Recommended correction:**
  - Compute the joint stress state from N and M (linear, compression only).
  - Block when e > c/6 (tension at the joint) unless the starters are declared and checked; alternatively, use the compressed area only and set c = 0 when any tension exists.
  - Add a starter-bar tension and anchorage check, or block it as an open item with a clear message.
- **Required acceptance test:**
  - The D2 fixture gives BLOCKED (or FAIL) with a reason naming joint tension.
  - With M = 0 the current value is reproduced (row 8.8: v_Rdi = 4.488, U = 0.10445).
- **R1 release-blocking:** **Yes.**

## AUD-R1-003: live ETABS session protection not established (HIGH, verified from committed evidence)

- **Affected requirement:** the standing rule "never modify real models" and the protection requirements of FD-03 (as stated in P0/EV-04 documents); release gate 9.
- **Source:**
  - `src/Ksd.Infrastructure.Etabs/EtabsSourceReader.OutputSelection.cs`;
  - the transaction in `Ksd.Application`;
  - `tools/Ksd.Etabs.Extract`.
- **Engineering / software reference:** EV-04C-I02 evidence (`evidence/ev-04/windows-i02/README.md`) and EV-04C-R02 investigation §3.
- **Evidence:**
  - I02 R3 restored the API flags and "verified" them by read-back. R4 then showed that the Show Tables selection changed from 0/3 to 3/3 cases and from 0/3 to 2/3 combos.
  - ETABS then asked to save on close.
  - Later reads changed behaviour: the baseline read returned rc 1, and later reads returned rc 0 with 5 rows.
  - The auditor checked the committed snapshots: the blob SHA-256 values match the recorded values (c18ede30…, b5f33691…).
  - The raw values match row 3.3. The auditor re-derived the transfer (A1, 1e-9).
- **Expected behaviour:**
  - Reading reactions leaves the user's ETABS session and saved file in their prior state.
  - Alternatively, it operates only on an isolated copy (option C).
- **Actual behaviour:**
  - The in-memory state is changed and not restored.
  - The protection JSON states that "full in-memory model state" is NOT covered.
  - Without a transaction, the production read returns rc 1 when the GUI display selection is empty, so completeness depends on GUI state. Mapped combinations with no rows do block the import (verified in `ReactionImport.cs` lines 189–190).
- **Recommended correction:**
  - Implement option C: a tool-made copy of the whole saved model folder, opened in a separate instance, extracted from and discarded.
  - Add the behavioural restoration check (repeat the baseline read and compare rc and names) as R02 proposes.
  - Do not ship the transaction against user sessions.
- **Required acceptance test:** native, see `07-Native-ETABS-Acceptance.md` NA-01 to NA-06.
- **R1 release-blocking:** **Yes.**

## AUD-R1-004: unmapped combinations silently excluded (MEDIUM, verified)

- **Affected requirement:** reaction completeness for import (EV-01; Batch 06).
- **Source:** `src/Ksd.Integration/ReactionImport.cs`, lines 214–215 (`Excluded` findings only) and line 141 (`Complete` ignores `Excluded`).
- **Evidence:** probe D4. Three linear combinations exist and one is mapped. The result is `Complete = True`, `Blocked = False`, with two `Excluded` findings. Test `Batch06_ReactionImportTests.cs:110` confirms this as designed behaviour.
- **Expected behaviour:** the engineer explicitly confirms that every source combination not mapped is not a design combination for this footing. Alternatively, the report and the design summary state the excluded combinations prominently, and the footing cannot be signed off until they are acknowledged.
- **Actual behaviour:** an omitted governing combination produces no open item.
- **Recommended correction:** add a per-footing "unmapped combinations acknowledged" declaration, with names. Without it, keep an open item on the summary.
- **Required acceptance test:** importing with unmapped linear combinations gives `ImportComplete` false or an open item, until the acknowledgment is recorded.
- **R1 release-blocking:** PO decision. The auditor recommends it before release.

## AUD-R1-005: single permanent factor per combination, also for resistances (MEDIUM, verified behaviour; consequence is a hypothesis)

- **Affected requirement:** GT02 sliding, plus the vertical resistance terms in EQU/UPL (ES EN 1990 Annex A1, Table A1.2; CES 158 §6.5.3).
- **Source:** `src/Ksd.Engineering/LoadAccounting.cs` applies `PermanentFactor` to the foundation weight and the backfill. `Geotechnical.cs` sliding uses V′ from the same combination. No favourable or unfavourable split exists anywhere (grep for "favourable": none in `src`).
- **Evidence:**
  - Row 8.8 ULS (γ = 1.35): V′ = 2475.58 kN, giving U = 0.07574 (verified).
  - With γ_G,inf = 1.0 on the foundation weight and backfill: V′ = 2378.21 kN, giving U = 0.07885, which is 4.1 % higher.
  - The structural reaction itself is also factored by the ETABS combination.
- **Expected behaviour:** for sliding resistance, the stabilising permanent actions use γ_G,inf, or the program verifies that a favourable-permanent ULS combination is mapped for each footing.
- **Actual behaviour:** correctness depends wholly on the engineer mapping suitable combinations (for example 1.0G + 1.5Q_H). This is not checked or reported.
- **Recommended correction:** do one of these:
  - add the γ_G,inf variant for the resistance side of GT02;
  - require at least one mapped ULS combination flagged "favourable permanent" for GT02;
  - state the rule in the report.
- **Required acceptance test:** row 8.8 with a favourable flag gives U = 75/(2378.208·0.4) = 0.078838.
- **R1 release-blocking:** PO / engineering decision.

## AUD-R1-006: build not reproducible across SDKs (MEDIUM, verified)

- **Source:** no `global.json` in the repository. `tests/Ksd.Core.Tests/Batch08_SizingGroupingTests.cs:434` (`ms.Reverse()` binds to the C# 14 span in-place `Reverse`, which returns `void`).
- **Evidence:**
  - With .NET SDK 11.0.100 (machine default): error CS0023, so `Ksd.Core.Tests` does not build.
  - With SDK 8.0.428 pinned outside the repository: 0 errors, and 574/574 tests pass.
- **Expected behaviour:** the solution builds and tests identically on the release toolchain.
- **Recommended correction:** add `global.json` (SDK 8.0.x, `rollForward: latestFeature`) and `LangVersion` per project. Replace `ms.Reverse()` with `Enumerable.Reverse(ms)`. This is a test change for the developer, not the auditor.
- **Required acceptance test:** a clean clone builds and passes 574 tests with the pinned SDK on a machine where SDK 11 is the default.
- **R1 release-blocking:** **Yes** (trivial effort).

## AUD-R1-007: A_s,min benchmark evidence does not test the engine (MEDIUM, verified)

- **Source:**
  - `evidence/ev-04/ev04_benchmarks.py` uses tabulated f_ctm (C25/30: 2.6 MPa) and compares against its own hard-coded targets.
  - The engine (`Detailing.ReinforcementLimits`) uses f_ctm = 0.30 f_ck^(2/3) (2.565 MPa for C25/30).
- **Reference:** CES 149 Table 3.1 (f_ctm formula; the tabulated values are rounded) and §9.2.1.1 Eq. 9.1N.
- **Evidence:** probe D3 (3 m width, d = 532 mm, C25/30). The engine gives 2128.71 mm², the formula oracle gives 2128.71 (agrees), and the table basis gives 2157.79 (1.35 % higher).
- **Expected behaviour:** the benchmark evidence states the f_ctm basis and is checked against engine output.
- **Actual behaviour:** the evidence claims agreement that it never tested. The engine is consistent with the formula, which is acceptable.
- **Recommended correction:**
  - Regenerate the B.As,min benchmark with the formula basis, run it against the engine, or both.
  - Record the f_ctm basis in the parameter register.
  - The PO decides table versus formula as a national-choice item.
- **Required acceptance test:** the engine-driven benchmark reproduces 2128.71 mm² (formula) or the PO-selected basis.
- **R1 release-blocking:** No.

## AUD-R1-008: output-selection authorization is self-attested (MEDIUM, verified)

- **Source:** `src/Ksd.Abstractions/OutputSelectionContracts.cs`, `OutputSelectionAuthorization.Create` and `Matches`.
- **Evidence:** the gate checks that the environment variable equals "1", that the path is an absolute .EDB path, and that the hash matches the saved file. Nothing distinguishes a disposable copy from a real project model: the operator's registration is the only control.
- **Expected behaviour:** for any non-test use, the tool itself creates the disposable copy, so the registered path can never be the user's model. Otherwise, the feature is absent from release builds.
- **Recommended correction:**
  - Exclude `Ksd.Etabs.Extract` transaction and diagnose modes from the release package (build flag), and keep the architecture audit.
  - In option C, derive the registration from a copy the tool made.
- **Required acceptance test:**
  - A release package audit shows that no `SetCaseSelectedForOutput`/`SetComboSelectedForOutput` call site is reachable.
  - Registering the source path of the user's open model is refused under option C.
- **R1 release-blocking:** Conditional. Yes if the extractor modes ship with R1.

## AUD-R1-009: adequacy of the pending EV-04C-R02 Windows diagnostic procedure (MEDIUM, verified by review)

- **Source:** `docs/dev/EV-04/WINDOWS-DIAGNOSTIC-PROMPT-EV-04C-R02.md`, including the PM amendments of 2026-12-10.
- **Assessment:** the procedure is sound for its stated purpose, discriminating H1–H3:
  - independent fresh copies;
  - a genuine no-interaction control (D0a);
  - a GUI-only control (D0b);
  - a KSD read-only control (D1);
  - single-variable steps (D2–D4);
  - a results-portability check (D5b);
  - an option C feasibility check (D6);
  - observation and hypothesis kept separate.
- **Gaps:**
  1. One run per diagnostic (n = 1). D1 and D3 should run twice on independent copies, because H1 rests on one session.
  2. D6 proves feasibility with an operator-made copy. It is not acceptance of an implemented option C: copy creation, attach by PID, discard and refusal of the original are not yet implemented.
  3. No staleness control: option C represents the saved model, so the source .EDB must be unchanged since the last analysis, and no unsaved edits may exist. No check or disclosure is specified.
  4. Reaction completeness is exercised on one support and two linear combinations only. Not covered: multiple supports, rotated local axes (must be refused), envelope combinations, multi-step or nonlinear output (must be refused), and unit systems other than N-mm.
  5. Single-instance enforcement: with two ETABS processes, what happens is not tested in R02 (it is in earlier P0 rows).
- **Recommended correction:** run the R02 procedure as authorized. Add items 1–5 to the native acceptance set (`07-Native-ETABS-Acceptance.md`) instead of extending tonight's procedure.
- **R1 release-blocking:** No for running R02. Yes for native acceptance completeness.

## AUD-R1-010: evidence line-ending integrity (LOW, verified)

- **Evidence:**
  - `row8/B06-reactions-20261208T180740Z.json`: the committed blob hash c18ede30… equals the recorded snapshot hash.
  - The Windows working-tree copy (core.autocrlf = true) hashes to d4224b17….
- **Recommended correction:** add `.gitattributes` with `evidence/** -text` (or `binary` for JSON evidence).
- **R1 release-blocking:** No.

## AUD-R1-011: crack width checked for every SLS combination (LOW, verified)

- **Source:** `Detailing.Crack`, which runs for each SLS combination (`FootingPipeline.cs:197`).
- **Reference:** CES 149 §7.3.1(5) and Table 7.1N. w_max applies to the quasi-permanent combination for reinforced concrete.
- **Evidence:**
  - Row 8.8 RC11 X+ under SLS1: w_k = 0.4017 mm > 0.3 mm, so FAIL (the oracle agrees to 1e-9).
  - If SLS1 is a characteristic combination, the check is conservative.
- **Recommended correction:** tag each SLS combination as characteristic, frequent or quasi-permanent, and apply RC11 to the quasi-permanent combinations only (PO decision).
- **R1 release-blocking:** PO decision (conservative as is).

## AUD-R1-012: stem or pedestal self-weight omitted (LOW, verified)

- **Source:** `LoadAccounting.cs`. The backfill is deducted over the stem footprint, but the stem or pedestal concrete between the slab top and a support above it is not added. The code assumes the structural action includes it.
- **Evidence:** for a 0.4 × 0.4 m stem, 0.9 m high, the omitted weight is 3.6 kN characteristic, which is 0.2 % of N′ for row 8.8.
- **Recommended correction:** add it when the support is above the slab top, or require a declaration that the ETABS model includes the pedestal.
- **R1 release-blocking:** No.

## AUD-R1-013: no footing can reach a final PASS (OBSERVATION, verified)

- **Source:**
  - `CandidateCheckSets` F01/F02 have `approved: false`.
  - RC03 (`Flexure`), RC10 and GT03 always return the Screening basis.
  - GT01-BEARING-SEISMIC is mandatory, and no declaration exists for "no seismic design situation".
- **Evidence:**
  - Row 8.8 summary verdict: `Blocked`.
  - I02 R8 production review: "BLOCKED - CALCULATED FAIL", with no PASS among 17 rows.
- **Meaning:** false PASS is presently latent, not live. R1 cannot yet deliver a verified design. Approving the candidate sets would activate AUD-R1-001 and AUD-R1-002 as live false PASSes.
- **R1 release-blocking:** **Yes.** It is the sum of open gates 1–8 and 10–12.

## AUD-R1-014: RC04 Method A eligibility interpretation (OBSERVATION)

- **Evidence:** row 8.8 X+: l_bd + d = 1214 mm > l_avail = 708 mm, so A_sl = 0 and the v_min branch applies; U = 1.0203 (verified to 1e-9).
- **Assessment:** CES 149 Figure 6.3 requires the bars to extend at least l_bd + d beyond the section. Using l_bd at f_yd is conservative; Method B (actual stress) depends on the RC12 PASS.
- **Status:** open PO decision, gate 7. No defect.

## AUD-R1-015: requirement baseline documents unavailable (OBSERVATION, audit limitation)

- **Evidence:** FD01–FD05 Rev04 are referenced but are not in the repository or the audit environment.
- **Effect:** the compliance matrix is traced to ADV-01 Rev03 + A1, EV-01…EV-04C, the Controlled-Parameter-Register Rev01 and the R1 status register.
- **Recommended correction:** commit the FD requirement IDs (text not needed if confidential) so that compliance can be traced.

---

# Addendum: overnight 2026-12-17/18

All new findings were observed at baseline 9e8ecda (code 12f2c68). They are unchanged at ed33a69, because no engine source changed.

## Status changes

| ID | New status | Evidence |
|---|---|---|
| AUD-R1-006 | **CLOSED** at bb38044 (`dev/r1-audit-corrections`) | `09-Delta-Reviews.md` DR-01: SDK 11 builds with 0 errors; the negative control reproduces CS0023; 579/579 pass |
| AUD-R1-010 | **CLOSED** at bb38044 | DR-01: `-text` on evidence; the Windows checkout hash equals the recorded c18ede30… |
| AUD-R1-002 | **Severity confirmed HIGH, scope extended** | See the WP2 extension below |

### AUD-R1-002 extension (verified, WP2)

**Final basis.** RC09 is evaluated on the **Final** basis (`RestrictedDomain.cs:177`, "final basis; gate applies parameter (row) status"), not as Screening. Once the P31/P32 rows and the candidate sets are activated, its PASS becomes a final PASS.

**Moment does not enter.** The engine U is constant at 0.1216 for M = 0…200 kN·m (N 600, H 60, c 0.4).

The auditor's reference model is an interpretation of §6.2.5(1), with c·f_ctd = 0 under tension:

| e | Reference U | Ratio to engine U |
|---|---|---|
| c/4 | 0.1429 | ×1.18 |
| 0.375c | 0.2228 | ×1.83 |
| ≥ c/2 | no compression-only equilibrium | engine still PASS |

**Normal-force basis (hypothesis about the governing companion action).** σ_n is taken from the same factored combination (γ_G 1.35). CES 149 §6.2.5(1) uses the minimum normal force acting with the shear. With γ_G,inf = 1.0 on the same permanent column load, U is 21.3 % higher (0.2534 against 0.2089).

**Evidence:** `evidence/wp2-interface-shear.md`.

## New findings

| ID | Sev. | Kind | Title | R1 blocking |
|---|---|---|---|---|
| AUD-R1-016 | MEDIUM | V | RC06 is BLOCKED whenever a 2d perimeter reaches a free edge, so punching cannot be verified for most compact footings | Yes for a verified design (gate 4/5 family); PO decision |
| AUD-R1-017 | MEDIUM | V | No rigid-base applicability gate: the linear contact pressure is applied to any geometry without a warning | Yes (gate 5) |
| AUD-R1-018 | LOW | V | s_max = min(3h, 400) everywhere; CES 149 §9.3.1.1(3) gives 2h ≤ 250 mm in areas of concentrated load or maximum moment | PO decision |
| AUD-R1-019 | OBSERVATION | V | Parameter evidence: P10 = 0.5 is supported by the CES 149 Note; A_s,min (P39/P40) is a beam rule applied to footings | Input to gate 1 |

### AUD-R1-016: RC06 edge block covers most compact footings (MEDIUM, verified)

- **Source:** `src/Ksd.Engineering/RcChecks.cs`, `ConcentricPunching.ScopeBlock`. The check is BLOCKED if c/2 + 2d > L/2 (or B/2).
- **Reference:** CES 149 §6.4.4(2) checks control perimeters within 2d of the column face. Perimeters outside the footing do not exist, and the code gives no explicit edge rule for footings.
- **Evidence:** WP1 sweep. 22 of 40 practical geometries are BLOCKED; examples are 2.6 × 2.78 × 0.7 m with a 0.5 m column, and 3.4 × 3.4 × 0.9 m. All 18 evaluated geometries agree with the oracle to 1e-11. The geometries that can be evaluated are almost exactly those with a/h > 2 (WP3-B), where the rigid-base model is least reliable (AUD-R1-017).
- **Expected behaviour (recommendation):** evaluate a ∈ (0, min(2d, clearance to the edge)], with the relief over the truncated area. Alternatively, record PO-approved reasoning that the edge-reaching case is governed by one-way shear, and treat it as NotApplicable with that justification.
- **Actual behaviour:** BLOCKED (correct fail-safe), so no verified design is possible for these footings.
- **Required acceptance test:** EDGE-IN and EDGE-OUT from WP1 (L = 2.498 against 2.494 m): the documented behaviour on each side of the boundary.
- **R1 blocking:** yes, for any claim that R1 verifies punching of practical compact footings. PO decision.

### AUD-R1-017: no analytical-domain (rigidity) gate (MEDIUM, verified)

- **Source:**
  - no rigidity, projection-ratio or stiffness criterion exists anywhere in `src/Ksd.Engineering` (search for rigid, projection, slender, applicab, domain);
  - EV-04 Correction Report item 5 states "no rigidity threshold was added".
- **Evidence:** WP3-B. 17 of 40 sample geometries have a cantilever projection a/h > 2 (up to 4.19). They are designed with the rigid linear pressure without any warning or open item.
- **Reference:** CES 158 §6.8(2): a linear bearing-pressure distribution may be assumed for a **stiff** foundation. §6.8(3): for a **flexible** foundation the pressure is derived from a beam or raft on a deforming continuum or springs. KSD has no criterion for which case applies (gate 5 is open).
- **Recommendation:** add a PO-defined domain criterion (for example a/h, or a relative stiffness K_r). Outside it, use NotVerified with an open item.
- **R1 blocking:** yes (gate 5).

### AUD-R1-018: maximum bar spacing in the concentrated-load area (LOW, verified)

- **Source:** `Detailing.Spacing` (`Detailing.cs:328`): s_max = min(P23·h, P24) with 3.0 and 400.
- **Reference:** CES 149 §9.3.1.1(3). The principal reinforcement limit becomes 2h ≤ 250 mm "in areas with concentrated loads or areas of maximum moment".
- **Mitigation:** generated layouts are capped at 250 mm (`ProjectSpacingMaxMm`). Declared layouts up to 300–400 mm would pass RC12-SPACING.
- **Recommendation:** the PO decides whether §9.3.1.1(3) applies to footings under a column. If it does, add the 2h/250 limit for the bars crossing the column zone.

### AUD-R1-019: parameter evidence (OBSERVATION)

- All TEST-ONLY values equal the CES recommended values (`evidence/wp5-parameter-verification.md`).
- The CES 149:2015 copy recommends v_Rd,max = 0.5 ν f_cd, which supports P10 = 0.5 (PD-1).
- A_s,min (Eq. 9.1N) is given for beams; applying it to footings is a project assumption.
- CES 158 gives no national design-approach selection (PD-2).

## Positive overnight verification

These results are independent and agree with the engine:

| WP | Scope | Comparisons |
|---|---|---|
| WP1 | Punching sweep | 40/40 |
| WP2-A | RC09 formula | 4/4 |
| WP3-A | Sign conventions | 12/12 |
| WP4 | RC04 Method B, including 132 cases where eligibility changes V_Rd,c | 872/872 |
| WP8 | EQU, UPL, biaxial GT02 | 15/15 |
| Regression | Baseline suite | 574/574 at 9e8ecda; 579/579 at ed33a69 |

## Addendum 2: delta review DR-03 (`dev/r1-audit-corrections` @ 86e450d)

### Status changes

| ID | Status | Commit | Basis |
|---|---|---|---|
| AUD-R1-002 | **CLOSED** (joint tension and moment) | d6ebfbf | WP9-W02 7/7; row 8.8 independently recomputed (U 0.1499725764); D2 BLOCKED |
| AUD-R1-007 | **CLOSED** (evidence basis) | edc7d9d | Formula-basis benchmarks; table vs formula remains a PO choice |
| AUD-R1-014 | **CLOSED** (observation answered) | 4ff03b0 | Guard test: P33/P34 pending → RC12 BLOCKED → Method A only |
| AUD-R1-015 | **CLOSED** (ID traceability) | 1c19ddf | 19/19 cited IDs present |
| AUD-R1-004, -005, -011, -012 | **OPEN** (PO decision) | 88d01ed | Solutions prepared, opt-in, default unchanged |
| AUD-R1-016, -017 | **OPEN** | — | Gate 4 candidate verified 72/72 but inactive; gate 5 limits pending PO |

### AUD-R1-020: RC09 normal-stress basis is the combination's N, not the minimum concurrent N (MEDIUM, verified quantitatively; partly hypothesis)

- **Source:** `RestrictedDomain.InterfaceShear` @ 86e450d. σ_n = N/A_i (or N/A_comp), where N is the column force of the same ULS combination.
- **Reference:** CES 149 §6.2.5(1): σ_n is "the stress per unit area caused by the minimum external normal force across the interface that can act simultaneously with the shear force".
- **Evidence:**
  - WP2: for the same permanent column load, γ_G = 1.0 instead of 1.35 raises U by 21.3 %.
  - After W02, when the joint is partly in tension, U = H/(μN), so U is directly proportional to 1/N.
- **Hypothesis:** whether a mapped combination set always includes a favourable-permanent (γ_G,inf) variant that carries the same H. This depends on the ETABS combinations selected and is not enforced (W07's γ_G,inf applies only to the GT02 resistance side).
- **Recommendation (PO):** either require a γ_G,inf = 1.0 companion combination for RC09, or evaluate RC09 with N_min = N − (γ_G − γ_G,inf)·G_k, and record the decision.
- **R1 blocking:** yes, for RC09 to become a Final PASS (gate 1/2 family). It is not a false-PASS path while the P31/P32 rows are TEST-ONLY.

### AUD-R1-021: punching interface-H treatment differs between the W01 gate and the W04 candidate (OBSERVATION)

- **W01:** any interface H beyond TOL-T01 BLOCKS (H·t/2).
- **W04 EP-6:** the candidate includes H only through the caller's moment.
- This must be reconciled before the candidate is activated.

## Addendum 3: delta review DR-04 (`dev/r1-audit-corrections` @ ae04c7d)

| ID | Sev. | Kind | Title | R1 blocking |
|---|---|---|---|---|
| AUD-R1-022 | MEDIUM | V | RC10 local bearing ignores the joint moment, so the overstress of a partly compressed joint is not reported | Yes, before RC09 or RC10 can be a Final PASS |
| AUD-R1-023 | OBSERVATION | V | Commit trailers name an AI model, which AGENTS.md forbids | No |

### AUD-R1-022: RC10 does not use the joint stress state that RC09 now uses (MEDIUM, verified)

- **Source:** `Detailing.LocalBearing` (`src/Ksd.Engineering/Detailing.cs:700`). F_Rdu = A_c0·f_cd over the full column footprint. The interface moment is not an input, and neither the trace nor the open items mention it.
- **Reference:** CES 149 §6.7. The resistance applies to a load uniformly distributed over A_c0, and is reduced where the load is not uniform. Upper limit 3·f_cd·A_c0. (Wording taken from EN 1992-1-1 §6.7; the CES 149 copy was not opened in DR-04 and should be checked.)
- **Pre-existing:** the behaviour predates W02. W02 makes it visible, because RC09 now computes A_comp and RC10 does not use it.
- **Evidence** (`evidence/delta/dr04-joint-ae04c7d.md`, part B; column 0.4 × 0.4 m, C30/37, f_cd = 17 MPa):

| Case | e/c | RC10 U (engine) | U on A_comp | U on A_eff = c_y(c_x − 2e) | RC09 |
|---|---|---|---|---|---|
| Row 8.8 (N 2100, M_int 225) | 0.268 | 0.772 | 1.109 | 1.663 | PASS, 0.150 |
| N 2100, M 300 | 0.357 | 0.772 | 1.801 | 2.702 | PASS, 0.244 |
| N 2600, M 390 | 0.375 | 0.956 | 2.549 | **3.824** | PASS, 0.279 |

- **Meaning:**
  - RC10 describes its result as conservative because it takes no √(A_c1/A_c0) enhancement. With a joint moment it is not conservative on that same basis.
  - Row 8.8 may still be adequate on the footing side with the §6.7 enhancement (up to 3·f_cd). That has not been evaluated.
  - The last case exceeds even 3·f_cd on A_eff, so concrete compression alone cannot carry it. It needs the starter bars, which R1 does not verify. RC09 still reports PASS and RC10 reports U < 1.
- **Why not HIGH:** RC10 is always Screening (NotVerified), so it cannot give a PASS. The RC09 parameters P31/P32 are TEST-ONLY.
- **Recommended correction:** evaluate RC10 on the loaded area that is effective under N and the interface moments. Until then, report an open item naming the moment. RC09 should not give a Final PASS for a partly compressed joint unless the joint compression and starter bars are verified.
- **Required acceptance test:** RC10 U rises with M at constant N. N 2600 / M 390 gives FAIL or BLOCKED. M = 0 keeps the present value (0.772 for N 2100).
- **Link to ED-1:** the PO should decide ED-1 together with this finding.

### AUD-R1-023: model names in commit trailers (OBSERVATION, verified)

AGENTS.md says "Do not put AI model identifiers in commits, code or docs". All 12 developer commits in `a4e07aa..ae04c7d` and all 12 audit commits in `a4e07aa..2884380` have a trailer that names a model. Recommendation: omit it from now on, or have the PM change the rule. Do not rewrite the history, because the reviews refer to these hashes.

## Addendum 4: delta review DR-05 (`dev/r1-audit-corrections` @ e54f422)

| ID | Status | Commit | Basis |
|---|---|---|---|
| AUD-R1-020 | **CLOSED** for a declared permanent split; the undeclared path continues as AUD-R1-024 | d3ee968 | Auditor oracle 300/300 |
| AUD-R1-021 | **OPEN** (PO choice of option 1, 2a or 2b) | e54f422 | Option values reproduced |
| AUD-R1-016 | **OPEN** (gate 4) | e54f422 | Study figures reproduced; edge-cut perimeters not covered |
| AUD-R1-022 | **OPEN** | — | `Detailing.cs` unchanged |

| ID | Sev. | Kind | Title | R1 blocking |
|---|---|---|---|---|
| AUD-R1-024 | MEDIUM | V | RC09 gives PASS from cohesion when the permanent split is not declared, although the joint may be open under the minimum normal force | Yes, before RC09 can be a Final PASS |

### AUD-R1-024: undeclared split keeps cohesion found with the full factored N (MEDIUM, verified)

- **Source:** `RestrictedDomain.InterfaceShear` @ d3ee968. With no declared G_k, σ_n = 0, but whether the joint is closed (and c·f_ctd counts) is still decided with the combination's N. The developer lists this as interpretation 2 for confirmation.
- **Reference:** CES 149 §6.2.5(1): c·f_ctd is taken as 0 where σ_n is tensile. The same clause takes σ_n from the minimum concurrent normal force.
- **Evidence** (`evidence/delta/dr05-minimum-n-e54f422.md`, part B; column 0.4 × 0.4 m, C30/37, γ_G 1.35):

| N, H, M | Not declared | G_k = 0.6 N/γ_G | G_k = 0.4 N/γ_G | G_k = 0.2 N/γ_G |
|---|---|---|---|---|
| 1000, 20, 60 | **PASS** 0.272 | PASS 0.064 | BLOCKED | BLOCKED |
| 1000, 60, 40 | **PASS** 0.816 | PASS 0.193 | PASS 0.289 | BLOCKED |

  All 45 actions tested PASS when the split is not declared. 27 of them are BLOCKED for at least one of the three declared splits.
- **Meaning:** leaving out an input can turn BLOCKED into PASS. This is the path every imported combination takes today.
- **Limits of the evidence:** the declared cases keep the full moment while N is reduced, as the engine does. That is conservative where part of the moment comes from the same variable load. The P31/P32 values are TEST-ONLY.
- **Recommended correction:** without a declared split, do not count c·f_ctd when the joint carries a moment: return BLOCKED with the existing request for G_k. The PO should also decide whether cohesion alone may give a PASS with M = 0, since that still assumes N_min > 0.
- **Required acceptance test:** N 1000, H 20, M 60 without G_k is not PASS. For any action, the undeclared result is never PASS where a declared split of the same N is BLOCKED.

## Addendum 5: status check, 2026-12-18 (no delta review)

**DR-06 was requested for `e54f422..<new head>` but NOT RUN: there is no new commit.** `dev/r1-audit-corrections` is still at e54f422 on the remote, no other developer branch has moved, and the W12 G_k design note does not exist on any branch.

| Item | Status | Basis |
|---|---|---|
| AUD-R1-022 (RC10 ignores the joint moment) | **OPEN** | No corrective commit |
| AUD-R1-024 (undeclared permanent split) | **OPEN** | No corrective commit |
| CES 149 wording of §6.2.5(1), §6.4.2(4)–(5), §6.4.4(2), §6.7, §9.8.2.2(3) | **NOT CONFIRMED** | The CES repository is still empty. The opinions in `10-Standards-Opinions.md` and the §6.7 reference in AUD-R1-022 rest on EN 1992-1-1. |

## Addendum 6: delta review DR-06 (`dev/r1-audit-corrections` @ 1b7ef75)

| ID | Status | Commit | Basis |
|---|---|---|---|
| AUD-R1-022 | **CLOSED** as a code defect. The area basis is PROVISIONAL until the PO confirms it; CES §6.7 NOT CONFIRMED. | 8cda4f5 | Auditor oracle 400/400 |
| AUD-R1-024 | **PARTLY CLOSED**: closed for joints with a moment. **OPEN** for zero moment (cohesion-only PASS). | 5c152ad | Auditor oracle 400/400; zero-moment table in DR-06 |
| AUD-R1-023 | Observation; no new occurrence in N1 to N3 | — | Commit messages read |

| ID | Sev. | Kind | Title | R1 blocking |
|---|---|---|---|---|
| AUD-R1-025 | MEDIUM | V | W12 G_k design note calls two kinds of G_k error conservative when they are not | Yes, before G_k import or entry is implemented |

### AUD-R1-025: wrong safe direction for G_k errors (MEDIUM, verified; design document only)

- **Source:** `docs/eng/R1-corrections/W12-Gk-From-ETABS.md` @ 1b7ef75, sections 1 and 4.
- **Statement 1:** "A missed permanent case gives a lower G_k, which is conservative for RC09." **Wrong when the variable load is uplift.** For N < γ_G·G_k with γ_G > 1, N_min = N − (γ_G − 1)·G_k, so a lower G_k raises N_min. Example (γ_G 1.35, H 60): N 600, true G_k 1200 gives N_min 180 and U 0.301. Entering G_k 600 gives N_min 390 and U 0.173. A missed permanent case that itself acts upward raises G_k, which is also not conservative.
- **Statement 2:** an actual factor lower than γ_G is "Conservative". **Wrong when the actual factor is below 1.** Example: N 1500, G_k 1000, confirmed γ_G 1.0, actual 0.9. The engine uses N_min 1000; the correct value is 900.
- **Why it matters:** under interim option 4b the engineer would rely on these statements, because nothing checks the factor against the model.
- **Recommended correction:** state that an error in G_k has no safe direction in general. Require a complete and confirmed case list, and the exact factor for each case. Prefer option 4a. Under 4b, show G_k, N_var and N_min, and give a warning when N_var < 0.
- **Required acceptance test:** the two examples above give a finding or the correct N_min.

## Addendum 7: delta reviews DR-07 and DR-08 (`dev/r1-audit-corrections` @ 045b7dd)

| ID | Status | Commit | Basis |
|---|---|---|---|
| AUD-R1-016 | **OPEN** (gate 4). Candidate v2 numerically verified, inactive. Production BLOCK unchanged. | 90a7658 | Auditor search 4404/4404 |
| AUD-R1-021 | **OPEN** (PO to approve EP-6). Implemented only in the inactive candidate, as recommended. | 90a7658 | Same |
| AUD-R1-023 | Observation; no new occurrence in e54f422..045b7dd | — | Seven commit messages read |

| ID | Sev. | Kind | Title | R1 blocking |
|---|---|---|---|---|
| AUD-R1-026 | LOW | V | Gate 4 candidate v2 does not evaluate the one-edge and corner perimeters of Figure 6.15 | Before activation of the candidate only |

### AUD-R1-026: one-edge and corner perimeters missing in candidate v2 (LOW, verified; inactive code)

- **Source:** `EccentricPunchingCandidateV2.cs` @ 90a7658. It evaluates the offset line cut at the edge, and straight lines across the full width. W13 describes these as the Figure 6.15 shapes.
- **Reference:** EN 1992-1-1 §6.4.2(4), Figure 6.15. The figure shows a perimeter that runs to **one** edge with the other sides closed, and one that runs to the **two edges of a corner**. EN text only, CES wording NOT CONFIRMED.
- **Evidence** (concentric load): the missing shapes give a higher U in **5 of 600** narrow footings, by up to **7.9 %**, and in 0 of the 40-case sweep. No verdict changes in these sets.
- **Limit of the evidence:** concentric only. With moment, these perimeters are not symmetric, and the standard's rules for edge columns (§6.4.3(4)–(5)) may apply. That was not evaluated.
- **Recommended correction:** add both shapes, or state in W13 that they are left out, with a justification approved by the PM.

## Addendum 8: backlog check, RC04 Method B and RC12 with moments (045b7dd)

WP4 covered Method B for concentric load (with H) on the X+ section only. `probe-mb` adds moments about both axes and all four sections: 600 footings in full contact, 2384 sections, no horizontal force. Evidence: `evidence/method-b-moments-045b7dd.md`.

- **Method A:** 2384/2384 agree.
- **Method B:** 2379/2384 agree. The other 5 are caused by AUD-R1-027 and are on the safe side. With that effect modelled, 2384/2384 agree.
- **Effect of accepting P33/P34 (G7-1 and G7-2):** Method B lowers the governing RC04 result in 41 of 600 footings and changes a computed FAIL to PASS in 6. These are random test footings, not project data.
- This closes the auditor part of gate G7-6. The PO decisions G7-1 and G7-2 stay open.

| ID | Sev. | Kind | Title | R1 blocking |
|---|---|---|---|---|
| AUD-R1-027 | LOW | V | RC12 §9.8.2.2 counts the bars twice and can lose one, so its A_s is too small | No (safe side) |

### AUD-R1-027: RC12 bottom-bar anchorage uses fewer bars than the layout has (LOW, verified)

- **Source:** `FootingPipeline.cs` passes the `actual` layout, whose spacing is W/n, to `Detailing.FootingAnchorage`. That calls `Arrange` (`Detailing.cs:473`), which counts bars again from W/n. One bar is lost when W/n is smaller than 2c + φ. A comment in the pipeline says RC12 uses "the same n bars per layer", which is then not true.
- **Example:** width 3.72 m, Ø12@100, cover 60. The layout has 36 bars. RC12 uses 35 (A_s 3958 instead of 4072 mm²) and still prints "actual bars across the width".
- **Effect:** RC12 U is too high in 445 of 2384 sections, by up to 10 %. In 22 sections RC12 reports FAIL where the actual bars give PASS. Never on the unsafe side. In 5 sections Method B is therefore not used although its conditions are met.
- **Other checks:** RC13 and RC12 spacing use the declared layout, and RC03, RC04 and RC06 use A_s per metre. They do not recount.
- **Pre-existing:** not caused by N1 to N6.
- **Recommended correction:** pass the declared layout, or the bar count itself, to `FootingAnchorage`.
- **Required acceptance test:** the example gives A_s 4072 mm² in the RC12 trace. No RC12 result changes where W/n ≥ 2c + φ.

## Addendum 9: backlog check, RC03 flexure and RC11 crack width (045b7dd)

Matrix items A12 and A25 rested on a few fixtures. `probe-fx` checks 600 random footings with moments, 2400 sections. Evidence: `evidence/rc03-rc11-moments-045b7dd.md`.

- **RC03:** m_Ed 2400/2400; M_Rd and U 2396/2396. The other 4 sections have steel that does not yield, and the engine correctly returns BLOCKED.
- **RC11:** σ_s, w_k and U 2400/2400, with short-term and long-term data. All 1199 sections with w_k > 0.3 mm give FAIL.
- **Oracle note:** my first run left out two rules, minimum steel in U (EN 1992-1-1 §9.2.1.1(1)) and the steel yield condition. I added both after reading the engine, with my own arithmetic. They are standard rules, but they were not predicted independently.
- **Not exercised:** hogging (top steel), partial contact, and the wide bar spacing branch of §7.3.4(3), which needs a spacing above 5(c + φ/2), at least 330 mm here.
- EN text only, CES wording NOT CONFIRMED. No new finding.

## Addendum 10: RC03 and RC11 in partial contact, with hogging (045b7dd)

Closes the three "not exercised" items of addendum 9. `probe-hog`: 600 random footings with one-axis eccentricity, 475 in partial contact at ULS and 392 at SLS. Evidence: `evidence/rc03-rc11-partial-contact-045b7dd.md`.

- **RC03 and RC11 agree in every section**, sagging and hogging, including 301 uses of the wide bar spacing branch of §7.3.4(3).
- **Hogging without top steel** is never passed: RC03 156/156 and RC11 133/133 return NOT VERIFIED and name the missing top reinforcement.
- **Basis:** branch choice follows the equivalent spacing W/n, as in the engine, not the declared spacing.
- **Still not exercised:** partial contact with eccentricity about both axes.
- EN text only, CES wording NOT CONFIRMED. No new finding.

## Addendum 11: section forces in two-axis partial contact (045b7dd)

Closes the item left open in addendum 10. `probe-bi` solves the no-tension pressure plane with its own polygon integration for 600 random footings, eccentric about both axes; 581 in partial contact at ULS, smallest contact 34 % of the area. Evidence: `evidence/two-axis-partial-contact-045b7dd.md`.

- **Moments at the column face:** RC03 2400/2400, RC11 2400/2400, including 540 hogging faces.
- **One-way shear V_Ed at d:** RC04 2364/2364. In the other 36 sections the shear section lies outside the footing, and the engine returns NOT VERIFIED.
- **Scope:** section forces only. Resistances were checked in addenda 8 to 10.
- No new finding.

## Addendum 12: bearing, sliding, overturning and uplift (045b7dd)

Matrix item A9 (overturning, uplift) had only been read, and A6 to A8 rested on one or two fixtures. `probe-gt`: 600 random footings with groundwater (400), surcharge, column tension and horizontal force. Evidence: `evidence/geotechnical-045b7dd.md`.

- **Formulas agree in every case:** GT01 SLS 600/600 (gross, and net by both groundwater conventions), GT01 ULS 600/600, GT02 drained 400/400 (with and without γ_G,inf), GT02 undrained 200/200, EQU overturning 2400/2400 edges, UPL uplift 600/600. A9 moves from IR to **IV (formula)**.
- **Oracle correction:** my first run disagreed in the groundwater cases because I had the saturated backfill height wrong (h_w instead of h_w − h). I corrected it from the geometry, not from the engine value.

**AUD-R1-005 stays open for EQU and UPL.** The N-series did not address this part; the opt-in γ_G,inf (CI-6) acts on GT02 only.

- **Behaviour:** overturning and uplift take the stabilising weight and surcharge with whatever factors the combination declares. The engine accepts a permanent factor of 1.35 or a factored surcharge there, with no note or warning (0 of 288 footings).
- **Size:** against permanent 0.9 and surcharge 0, overturning U is up to 1.86 times higher, and crosses 1.0 in 5 of 288.
- **Mitigation today:** both checks are Screening, so none of the 288 shows PASS.
- **Required before these checks may PASS:** a guard or a visible warning when an EQU combination has γ_G > 1.0 on stabilising weight, or a surcharge factor above 0 on the stabilising side. The values 0.9 and 0 are the EN 1990 recommended ones; CES wording NOT CONFIRMED.

## Addendum 13: cover, spacing, steel limits, starters, top bars and laps (045b7dd)

Matrix items A22 and A23 had only been read. `probe-dt`: 600 random layouts. Evidence: `evidence/detailing-045b7dd.md`.

- **Agree in every case:** RC02 cover 1000/1000, RC12 spacing 2000/2000, RC13 A_s,min 2000/2000 and A_s,max 1200/1200, top bar anchorage 800/800, starters 427/427 (173/173 too long for the depth are BLOCKED), laps in bottom bars with good bond 160/160.
- **Disagree:** laps in top bars or in poor bond, see AUD-R1-028. The spacing agreement is with the 3h / 400 mm rule; AUD-R1-018 is unchanged.

| ID | Sev. | Kind | Title | R1 blocking |
|---|---|---|---|---|
| AUD-R1-028 | MEDIUM | V | Lap length always uses good bond, also for top bars and for bottom bars declared in poor bond (false PASS) | **Yes**, if laps may be declared |

### AUD-R1-028: lap length ignores poor bond (MEDIUM, verified)

- **Affected requirement:** EN 1992-1-1 §8.7.3 and §8.4.2(2): l_0 is built on l_b,rqd, which uses η1 = 0.7 in poor bond. The project basis EV-03 §6 gives the same η1 and no exception for laps. EN text only, CES wording NOT CONFIRMED.
- **Source:** `Detailing.cs:597` uses `b.FbdGood` for every lap. The diameter is the largest of all layers, top bars included, and `BottomBarsPoorBond` is not read. In the same method, top bar anchorage correctly uses η1 = 0.7 for h > 250 mm.
- **Evidence:** the engine value equals "good bond everywhere" in 600/600 layouts. l_0 is too short in 369, by a factor of up to 1.43 (1/0.7).
- **Consequence:** in 47 of 600 layouts RC12 reports PASS where U > 1: 18 with bottom bars declared in poor bond, 29 from top bars only. This is at check level with TEST-ONLY parameters, and only when laps are declared present.
- **Pre-existing:** not caused by N1 to N6.
- **Recommended correction:** compute l_0 per layer with the bond condition of that layer (bottom: `BottomBarsPoorBond`; top: poor for h > 250 mm) and report the governing layer. Until then, return NOT VERIFIED for laps when top bars are present or poor bond is declared.
- **Existing test affected:** `B6_top_bars_starters_and_laps` expects 1205.6 mm (Ø20 bottom, good bond). With its Ø16 top bars in poor bond, l_0 = √2·(16/4)·434.78/1.785 = 1377.9 mm governs. That expected value will have to change, with a stated reason.
- **Required acceptance test:** the layout of that test gives l_0 = 1377.9 mm for the top bars and 1205.6 mm for the bottom bars; with `BottomBarsPoorBond` the bottom value is 1722.3 mm.

## Addendum 14: automatic sizing (045b7dd)

Matrix item B5 rested on the developer's own tests. `probe-sz` compares `FootingSizer` with an exhaustive search on 240 random cases: 120 concentric columns and 120 walls with a moment, all three objectives, up to 7776 candidates per case. Quantities and ranking are my own; each candidate is checked by the engine, so this tests the search, not the checks. Evidence: `evidence/sizing-045b7dd.md`.

- **Same optimum in 167/167** cases with a feasible candidate. In the other 73 both searches find none.
- **All optima are PRELIMINARY**, as expected while checks remain NOT VERIFIED.
- **Test design:** the first version had 1 feasible case in 12. I changed soil pressure, bar sizes and wall moments to get enough feasible cases. No engine result was used to set an expected value.
- **Effect of open findings:** RC12 governs the optimum in 28 cases. Where AUD-R1-027 drops a bar there, the chosen footing can be heavier than needed (safe side, not quantified).
- **Observation from reading the code, not tested:** the search stops at the cheapest preliminary candidate. A dearer candidate that is fully verified would not be looked for. This has no effect now, because RC03 is always screening; it matters if checks become final.
- **Not exercised:** square and equal-projection modes, locks, grouping, eccentric columns (RC06 BLOCKED), evaluation budget.
- No new finding.

## Addendum 15: sizing with plan modes and locks (045b7dd)

Follows addendum 14, with six restrictions of 40 cases each: none, square, equal projection, locked bars, locked thickness, locked L and B. Run `probe-sz` with a third argument. Evidence: `evidence/sizing-locks-045b7dd.md`.

- **Same optimum in 103/103** cases with a feasible candidate; none in both searches in the other 137.
- **Rejected input is justified:** sizing returns InvalidPreferences in 35 cases, and these are exactly the 35 with no plan that satisfies the restriction.
- **Thin coverage:** only 4 locked-bar cases and 10 locked L and B cases have a feasible candidate.
- **Still not exercised:** grouping, evaluation budget, several locks at once. No new finding.

## Addendum 16: trial 1 (DR-09)

| ID | Sev. | Kind | Title | R1 blocking |
|---|---|---|---|---|
| AUD-R1-029 | LOW | V | Punching, one-edge shape with moments about both axes: k for the parallel moment uses the ordinary c1/c2 ratio instead of c1/(2c2) | **CLOSED at 10c1af4** (DR-09) |
| AUD-R1-030 | OBSERVATION | V | Automatic sizing can propose a footing outside overhang/h ≤ 2.0, for which FEM is required, although a thicker one inside may exist | PO decision |

### AUD-R1-029: k for the parallel moment at an edge (LOW, verified)

- **Reference:** EN 1992-1-1 §6.4.3(4): k from Table 6.1 with c1/c2 replaced by c1/(2c2). EN text only, CES wording NOT CONFIRMED. c1 is read as the side perpendicular to the edge (Fig. 6.20a).
- **Evidence (3b57ca8):** with that ratio the engine's U is low by up to 2 % in 39 of 760 moment cases, and high in others. Example S32 (M_x 11.5, M_y −38.2): 0.3473 against 0.3420.
- **Recommended correction:** use the larger k of the two ratios for that term.
- **Required acceptance test:** S32 gives at least 0.3473; no case falls below its present value; rows 3.3/8.8 and concentric cases unchanged.

### AUD-R1-030: sizing does not prefer the analytical domain (OBSERVATION, verified)

- **Evidence (2a6ca49):** the sizing benchmark returns 2800 × 2800 × 500 mm for a 500 mm column. Its overhang/h is 2.3, so the result needs FEM.
- **Cause:** outside the limit the checks are NOT VERIFIED, which sizing treats like every other preliminary result. Decision P5 does not say otherwise, so this is not a defect against the decision.
- **Recommendation for the owner:** let sizing require overhang/h ≤ 2.0 by default, with a switch to allow thinner footings. Until then, set the minimum thickness to at least half of the longest overhang.

### Status after DR-09 (6e28175)

| ID | Status | Commit | Basis |
|---|---|---|---|
| AUD-R1-004 | **CLOSED** | 5e4c687 | Acknowledgement required, 400/400 imports |
| AUD-R1-005 | **CLOSED for GT02**; OPEN for EQU and UPL | 5e4c687 | 600/600; EQU and UPL not part of decision P7 |
| AUD-R1-011 | **CLOSED** | 5e4c687 | Quasi-permanent only, 300/300 |
| AUD-R1-012 | **CLOSED** | 5e4c687 | Declaration mandatory, 10200/10200 |
| AUD-R1-016 | **CLOSED** (method on EN text; CES wording NOT CONFIRMED) | 3b57ca8 | Production RC06 1401/1401 |
| AUD-R1-017 | **CLOSED** | 2a6ca49 | Gate 5 active |
| AUD-R1-021 | **CLOSED** (decision P1) | 3b57ca8 | Same evidence as 016 |
| AUD-R1-024 | **CLOSED** | fdbf186 | 0 PASS without a declared G_k |
| AUD-R1-025 | **CLOSED** | 096f1ac | Note corrected; both examples tested |
| AUD-R1-026 | **CLOSED** | 3b57ca8 | All shapes of Fig. 6.15 evaluated |
| AUD-R1-027 | **CLOSED** | 7615bc7 | 2384/2384 |
| AUD-R1-028 | **CLOSED** | fab4c59 | 600/600 |
| AUD-R1-023 | Observation; no new occurrence | 6e28175 | Fourteen commit messages read |
| AUD-R1-003 (HIGH), -008, -009 | **OPEN** | — | Native ETABS tests not run |
| AUD-R1-013, -018, -019, -030 | **OPEN** | — | Owner decisions and release gates |

## Addendum 17: DR-10 (6e28175..1c9cad3)

| ID | Sev. | Kind | Title | R1 blocking |
|---|---|---|---|---|
| AUD-R1-031 | MEDIUM | V | The project summary report marks a stored design "current" after its inputs changed | Yes for issued reports; not caused by this delta |

### AUD-R1-031: outdated design shown as "current" (MEDIUM, verified)

- **Evidence (1c9cad3, `probe-dr10u`):** three footings were designed at 250 kPa and saved. The allowable soil pressure was changed to 100 kPa and saved without a new design. The window shows STALE for all three. The exported project summary shows "current" for all three, with the old U (for example 0.994) and no warning.
- **Cause:** `ReportBuilder.Current` compares only the revision ID. A stale design gets no new revision when it is saved, so its ID still matches. The other text of that column, "SUPERSEDED: inputs or design changed after this revision", shows that input changes were meant to be covered.
- **Age:** since Batch 10 (0c5f0ba). Not introduced by this delta. The auditor did not find it earlier.
- **Limit of the effect:** every report is stamped not verified and not for construction, so no false final PASS results today.
- **Recommended correction:** compare the stored input hash as well (as `ProjectWorkspace.IsStale` does), and show SUPERSEDED with a warning colour and a banner.
- **Required acceptance test:** change one input, save, export: the summary shows SUPERSEDED for the footings concerned and "current" for the others. After a new design it shows "current" again.
- **Until then:** design again before exporting.

### Status after DR-10

| ID | Status | Commit | Basis |
|---|---|---|---|
| AUD-R1-030 | **CLOSED** | 8cca823, abd4716 | Exhaustive search, switch off 121/121, on 121/121, groups 120/120 |
| AUD-R1-029 | **CLOSED** (unchanged); the rule now applies to asymmetric cuts only, by PM ruling | d602dbd | Punching 1401/1401; the 17 former FAILs verified one by one |
| AUD-R1-031 | **OPEN** | — | New |
| AUD-R1-003 (HIGH), -005 (EQU, UPL), -008, -009, -013, -018, -019 | **OPEN** | — | Unchanged |

## Addendum 18: DR-11 (1c9cad3..ce7ecbb)

No new finding.

### Status after DR-11

| ID | Status | Commit | Basis |
|---|---|---|---|
| AUD-R1-031 | **CLOSED** | feeee8f | Acceptance test passed: own probe, 11 situations saved, reopened and exported to DOCX, PDF and JSON; profile change; older revision unchanged. Mutation fails the probe. 840/0/0 |
| AUD-R1-003 (HIGH), -005, -008, -009, -013, -018, -019 | **OPEN** | — | Unchanged |

## Addendum 19: DR-12 (ce7ecbb..87c2bd1)

| ID | Sev. | Kind | Title | R1 blocking |
|---|---|---|---|---|
| AUD-R1-032 | LOW | V | Re-import carry-over compares the footing's plan position, not the support's, and then reports a support move that did not happen | No |

### AUD-R1-032: carry-over keyed to the plan position (LOW, verified)

- **Evidence (87c2bd1, probe case B8):** F-1 was imported at support 1 (10, 20) and declared (G_k and switch). The user then moved F-1 on the plan by +0.3 m. A re-import with support 1 unchanged carries nothing. The import says "support 1 moved by ΔX −300 mm, ΔY 0 mm, ΔZ 0 mm (more than 1 mm)".
- **Cause:** `CarryOver.Mismatch` compares `FoundationRecord.X/Y` (the footing's plan position, editable) with the new import's support position. The support position is not stored separately (DEV's report, reading 3).
- **Effect:** the safe direction, since nothing is used without confirmation anyway. But the engineer loses the carry for no reason, and the message states a fact that is false.
- **Recommended correction:** store the imported support coordinates with the record and compare those. Until then, word the message as "the footing position differs from the support position by …", not "support moved".

### Status after DR-12

| ID | Status | Commit | Basis |
|---|---|---|---|
| AUD-R1-018 | **CLOSED** | 6fe307a | Frozen oracle 38/38 records; generated layouts unchanged; mutation fails 6 of DEV's tests. Values TEST-ONLY; PO to confirm 2h/250 and that F02 keeps 3h/400 |
| AUD-R1-032 | **OPEN** | — | New (LOW) |
| AUD-R1-003 (HIGH), -005, -008, -009, -013, -019 | **OPEN** | — | Unchanged |

## Addendum 20: DR-14 (87c2bd1..27d22a8, T3d) and DR-13 (R02 evidence, 372ff6a)

| ID | Sev. | Kind | Title | R1 blocking |
|---|---|---|---|---|
| AUD-R1-033 | MEDIUM | R (risk, unverified) | Option C needs a second ETABS instance running next to the engineer's. R02 never ran two at once: licence seat, memory and attach behaviour unverified | Not for the CI-4 build; yes for native acceptance of CI-4 |

### AUD-R1-033: second concurrent ETABS instance unverified (MEDIUM)

- **Evidence (372ff6a):** every R02 row ran with exactly one ETABS process. There were 0 between rows, and the copies were opened from Explorer and attached by PID. One instance on the 451 KB fixture used about 0.5 GB, with 3.2 GB free on an 8 GB PC.
- **Risk:** under option C the engineer's ETABS stays open while KSD starts another instance. If the licence refuses a second instance, or shows a dialog, or memory runs short, Import cannot work as specified.
- **Closure:** the CI-4 native procedure (`13-CI4-Frozen-References.md` §7 items 5 and 9) shows two instances running, records licence behaviour and free memory, and gives a clean BLOCKED reason when the second instance cannot start (failure F3).

### AUD-R1-023: recurrence (observation)

- 372ff6a is authored "Claude <noreply@anthropic.com>" with a matching Co-Authored-By trailer.
- The R02 procedure requested the trailer, and the PM kept the commit unchanged to preserve the verified bundle hash.
- Accepted as is. Future evidence bundles should be committed under the role identity.

### Status after DR-13 / DR-14

| ID | Status | Commit | Basis |
|---|---|---|---|
| AUD-R1-032 | **CLOSED** | 27d22a8 | Stored support coordinates compared. Frozen case B8 now carried with no false "support moved"; B3/B4b/B6 still blocked with true messages. Mutation fails 2 of DEV's 7 T3d tests. 874/0/0 Linux |
| AUD-R1-033 | **OPEN** | — | New (MEDIUM) |
| AUD-R1-003 (HIGH) | **OPEN** | — | R02 D6 PASS (NA-02 part, research path). NA-01 needs n = 2; NA-03 to NA-11 wait for CI-4 |
| AUD-R1-005, -008, -009, -013, -019 | **OPEN** | — | Unchanged |

## Addendum 21: DR-15 (CI-4, c1430e2..aba1466) and DR-16 (T3e, 58d0fe9..a56a70d)

| ID | Sev. | Kind | Title | R1 blocking |
|---|---|---|---|---|
| AUD-R1-034 | HIGH | V (verified on fakes) | An ETABS instance that is, or cannot be shown not to be, the engineer's live session still receives `OpenFile` and, in cleanup, `ApplicationExit(false)` | Yes, for CI-4 use on a real engineer session. Not for the native CI-4 test on disposable engineer copies |
| AUD-R1-035 | LOW | T (test gap) | C3 same-length corruption and the G3 sibling-prefix case are untested (mutants M13, M07 survive) | No |
| AUD-R1-036 | LOW | D (procedure) | `NATIVE-TEST-CI4.md`: N5 does not name the R02 extractor build; B3's expected message is probably R3 "not locked" | No; fix before the native run |

### AUD-R1-034: possible live instance opened into and exited (HIGH)

- **Evidence:** auditor probe `evidence/dr15/AuditorCI4Probe.cs` at aba1466, over DEV's fakes.
  - P1 (the started instance has the live PID): BLOCKED, then `CloseWithoutSaving` → `ApplicationExit(false)`.
  - P2 (PID unknown): `OpenFile` and the full read, then exit; verdict PASS.
  - P3 (PID unknown, the instance shows the original model): BLOCKED, then exit.
- **Rule broken:** frozen G1 (no `OpenFile` / `ApplicationExit` on the live session), G3 and I6; PM 20:10 item 1 (these members only on the instance KSD itself started).
- **Effect, if the unverified `CreateObjectProgID` + `ApplicationStart` ever reaches the live instance or the new PID cannot be named:** the engineer's open model is replaced, or their ETABS is closed without saving.
- **Correction:**
  - Require a positively new PID (exactly one new ETABS process, not the live PID) before `OpenFile`.
  - Otherwise BLOCK, releasing the references without exiting.
  - Exit only an identified own instance.
  - Add tests P1–P3.

### AUD-R1-035: test gaps (LOW)

- Add a same-length copy corruption (C3).
- Add a sibling run folder whose name extends the current one (G3).
- The code is correct today.

### AUD-R1-036: native procedure corrections (LOW)

- **N5:** name the R02 extractor build (research/ev-04c-r02, SHA-256 4290E3EA…5A08). The CI-4 tool refuses `--diagnose`.
- **B3:** accept R3 "not locked" or the point mismatch, and record which appears. Record whether unlocking changed any engineer file.

### Status after DR-15 / DR-16

| ID | Status | Commit | Basis |
|---|---|---|---|
| AUD-R1-005 | **CLOSED** | a56a70d | 288-footing probe re-run with the PO rule: EQU 2400/2400, UPL 600/600. Overturning up to 1.86× and 5 crossings, as predicted. GT01/GT02 unchanged. Mutation kills 3 of 4 (the 4th equivalent). TEST-ONLY values; the seismic/accidental scope waits for the PO (PM 20:10 item 3) |
| AUD-R1-034 | **OPEN** | — | New (HIGH) |
| AUD-R1-035, -036 | **OPEN** | — | New (LOW) |
| AUD-R1-033 | **OPEN** | — | Parallel and sequential modes implemented and tested on fakes (licence refusal, start time-out). Native evidence still required |
| AUD-R1-003 (HIGH), -008, -009, -013, -019 | **OPEN** | — | Unchanged |

## Addendum 22 (2026-12-29): DR-17 (T3f 40918a6) and DR-18 (T3g 435d054)

| ID | Status | Closed at | Evidence |
|---|---|---|---|
| AUD-R1-034 | **CLOSED** | 435d054 | `09-Delta-Reviews.md` DR-18. Positive identification is required before `OpenFile`; an unidentified instance is released without exit. Auditor probe 5/5; mutants N1–N12 and M23′ killed; M08′ equivalent. |
| AUD-R1-035 | **CLOSED** | 435d054 | Same-length C3 and sibling-folder G3 tests; M13 and M07 now killed |
| AUD-R1-036 | **CLOSED** | 435d054 | N5 names the R02 extractor (SHA-256 matches the R02 evidence); B3 expects R3 |

- **DR-17 (T3f):** no new finding. The seismic cap and the unknown-situation rule are verified by probe-dr17 (EQU 2400/2400, UPL 600/600); 7/7 mutants killed.
- **Open:** AUD-R1-003 (HIGH), 008, 009, 013, 019, 033.
- **CI-4:** accepted on cloud evidence and fit for the native test. Real-API acceptance is NOT RUN.

## Addendum 23 (2026-12-30): DR-19, native CI-4 evidence (8f0dfba, code 435d054)

| ID | Status | Evidence |
|---|---|---|
| AUD-R1-003 (HIGH) | **CLOSED** | `09-Delta-Reviews.md` DR-19. Live-session protection established natively on the isolated-copy path (display selection unchanged, D1 state n = 2, originals unchanged in content, positive identification) |
| AUD-R1-008 | **CLOSED** | The authorization is unreachable in shipped code; the R02 build is not in the trial package |
| AUD-R1-009 | **OPEN, MEDIUM → LOW** | Only gap 4 remains: rotated axes, RSA/nonlinear, kN-m natively (NA-05/06/07). Blocks production, not the trial |
| AUD-R1-033 | **CLOSED** | Five two-instance runs, no licence window, memory recorded, sequential fallback works |

- **Observations:** O-5 (one unredacted profile folder name), O-6 (B5 advice), O-7 (TRIAL-GUIDE licence line and the `--fixture` gate opened by the ETABS launch line), O-8 (AUD-R1-023 class: commit identity).
- **Open:** AUD-R1-009 (LOW), 013, 019.

## Addendum 24 (2026-12-30): DR-20, T3h (8f0dfba..3dff331)

| ID | Severity | Class | Statement | Status |
|---|---|---|---|---|
| AUD-R1-037 | LOW | T (test gap) | No test covers the no-import summary of an identified instance whose exit and forced end both fail (mutant H8, `CopyInstanceIdentified` never set, survives). Code correct | **OPEN** (new) |

- **T3h accepted:** 1046/1046; 8 of 9 mutants killed; the N6 fix is verified on the native snapshots.
- **Open:** AUD-R1-009 (LOW), 013, 019, 037 (LOW).
