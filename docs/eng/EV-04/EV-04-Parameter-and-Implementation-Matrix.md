# KSD Foundation Designer | EV-04 Parameter and Implementation Matrix

**Rev 01 — 2026-12-08.** Branch: `dev/ev-04-engineering-correction`. Base: `docs/ev-controlled-rev00` @ 3818913 (the four unchanged EV documents on top of `dev/batch-11a-c1` @ 7ac00cc, Rev H).

## Controlling documents

| Document | Blob | SHA-256 |
|---|---|---|
| EV-02-Rev00.md | 5a347e7 | see report §1 |
| EV-03-Rev00.md | f84a334 | see report §1 |
| EV-03-PR-Rev00.md | cde3a77 | see report §1 |
| EV-04-Rev00.md | f04bca6 | see report §1 |

Full hashes are in the correction report §1.

## Method

This audit was completed before any calculation was changed (EV-04 §2). Each EV-03-PR row is mapped to the actual parameter ID in `src/Ksd.Domain/CodeProfiles.cs` (EthEc2015 seed). Each row is either assigned a disposition or explicitly deferred.

**Dispositions:**
- **OK**: already correct.
- **PARAM**: parameter update.
- **ALG**: algorithm correction.
- **APPL**: missing applicability check added.
- **EXT**: external verification required.
- **DEF**: deferred or blocked. The gate is preserved and the exact blocker is named.

**Evidence status:** T, N, E and S as defined in EV-03-PR. Every row is a candidate only: production activation = NO.

**Seed values:**
- "Prod" is the production seed value. It is null when the row is pending.
- "TEST-ONLY" is the value the isolated `ETH-EC-2015-TEST-ONLY` profile uses (`KSD_ALLOW_TEST_PROFILE=1` only).

**Tests:** the Test column names a test in `tests/` or a key in `evidence/ev-04/ev04_benchmarks_output.txt` (independent, no engine call). The result is the 2026-12-08 Linux Release run.

## A. Parameter mapping (EV-03-PR rows)

| EV key | Rule (EV-03-PR) | Existing ID | Source clause | Code location | Prod (old → new) | TEST-ONLY (old → new) | Status | Disp. | Test / evidence | Result |
|---|---|---|---|---|---|---|---|---|---|---|
| A01 | α_cc 0.85 | P01 | CES 149 §3.1.6(1) | CodeProfiles seed | 0.85 PublicObserved (unchanged) | same | T/N | OK | bench A.fcd | PASS |
| A02 | α_ct 0.85 | P02 | §3.1.6(2) | seed | 0.85 PublicObserved | same | T/N | OK | bench A.fctd | PASS |
| A03 | γc 1.5 / 1.2 / 1.0 | P03 (persistent only) | Table 2.1N | seed; all RC checks | 1.5 | same | T/N | DEF (accidental/SLS keyed rows) | bench A.fcd accidental | n/a |
| A04 | γs 1.15 / 1 / 1 | P04 (persistent only) | Table 2.1N | seed | 1.15 | same | T/N | DEF (keyed rows) | bench A.fyd | PASS |
| A05 | Es 200000 MPa | none (engine constant in RC11) | §3.2.7 | Detailing.Crack | 200000 constant | same | T | OK | existing B12 crack tests | PASS |
| A06 | fyk 500 | P05 | project | seed | 500 ProjectDefault | same | E | OK | n/a | n/a |
| A07 | fctm/fctk,0.05 C20/25–C30/37 | P18 table (fctk only); fctm hard-coded in RC13 | Table 3.1 | seed tables; Detailing.BondOf | rows null (pending) | rows null; engineer fctk input with provenance | T | DEF (activation) | bench A/B | n/a |
| A08 | λ 0.8, η 1, εcu3 0.0035 (fck ≤ 50) | none (Flexure constants) | §3.1.7 | Flexure.cs | constants | same | T | OK | existing RC03 tests | PASS |
| B01 | As,min 0.26 | P39 | §9.2.1.1 | seed; RC13 | null; candidate 0.26 | 0.26 | T/N | OK (pending) | bench B.As,min | PASS |
| B02 | As,min floor 0.0013 | P40 | §9.2.1.1 | seed; RC13 | null; candidate 0.0013 | 0.0013 | T/N | OK (pending) | bench B.As,min | PASS |
| B03 | As,max 0.04 Ac | P19 | §9.2.1.1(3) | seed; RC13 | null; candidate 0.04 | 0.04 | T/N | OK (pending) | existing RC13 tests | PASS |
| B04 | φmin 8 | P25 | §9.8.2.1 | seed; RC12-SPACING | null; candidate 8 | 8 | T/N | OK (pending) | existing | PASS |
| B05 | catalogue Ø12–32, 100–250 step 50 | none (sizing preferences) | owner | Detailing.ProjectBarDiameters; SizingPreferences | preference | same | E | OK (preference, not a code minimum) | n/a | n/a |
| C01 | C_Rd,c 0.18/γc | P07 | §6.2.2 | seed; RC04 | 0.18 PublicObserved | same | T/N | OK | bench C.*; EV04 shear tests | PASS |
| C02 | k1 0.15 | P08 | §6.2.2 | seed; RC04 (σcp = 0) | 0.15 | same | T/N | OK (σcp = 0, no in-plane compression) | trace k1 | PASS |
| C03 | k cap 2, ref 200 | none (formula) | Eq. 6.2 | RcChecks.OneWayShear | formula | same | T | OK | bench C.k | PASS |
| C04 | ρl cap 0.02 | none (formula) | §6.2.2 | OneWayShear | formula | same | T | OK | EV04 Asl12000 | PASS |
| C05 | vmin 0.035 | none (formula) | Eq. 6.3N | OneWayShear | formula | same | T/N | OK | EV04 Asl1000 | PASS |
| C06 | σcp < 0.2 fcd | none | §6.2.2 | OneWayShear | σcp = 0 (column compression not used as slab axial force) | same | T | OK | trace | PASS |
| C07 | eligible steel extends l_bd + d | none → ShearSteelAnchorage | §6.2.2 Fig. 6.3 | OneWayShear.Evaluate; Detailing.ShearAnchorage; FootingPipeline | not checked (all As counted) | **checked**; unknown → screening | T | **ALG** | EV04 Shear_steel_not_extending…; Row 8.8 test | PASS |
| D01 | punching C_Rd,c 0.18/γc; k1 0.10 general slab only | P09a, P09b | §6.4.4(1) | seed; RC06 (k1 not used in Eq. 6.50) | 0.18 / 0.10 PublicObserved | same | T/N | OK | existing RC06 | PASS |
| D02 | ρl cap 0.02; averaging c + 3d | none | §6.4.4 | ConcentricPunching (uniform bars) | formula | same | T | OK (uniform layout) | existing | PASS |
| D03 | 2d/a; search 0 < a ≤ 2d | none | §6.4.4(2) | ConcentricPunching grid 4000 + golden refinement | formula | same | T | OK | bench D.max U; EV04 punching test | PASS |
| D04 | face coefficient 0.5 | P10 | §6.4.5(3) | seed; RC07 | null PendingDecision PD-1 (unchanged) | **0.4 → 0.5** (candidates {0.4, 0.5} → {0.5}) | T/N | **PARAM** | D2 test; EV04 face 4.488; EV04_TestOnlyCandidateTests | PASS |
| D05 | ν = 0.6(1 − fck/250) | P41, P42 | §6.2.2(6) | seed; RC07, RC09 | null; candidates 0.6 / 250 | 0.6 / 250 | T/N | OK (pending) | bench D.nu | PASS |
| D06 | Table 6.1 k 0.45/0.60/0.70/0.80 | none | Table 6.1 | n/a (eccentric punching BLOCKED) | — | — | T; blocked methodology | **DEF** (EV-04 §1 gate) | existing B11A_PunchingRestrictionTests | PASS (BLOCKED) |
| E01 | bond 2.25; η1 1/0.7 | engine constants; P02, P03 | §8.4.2 | Detailing.BondOf/BondTrace | constants | same | T | OK | bench E.fbd | PASS |
| E02 | η2 (φ > 32); C60/75 cap | none | §8.4.2 | BondTrace assumes η2 = 1; catalogue ≤ 32 | φ ≤ 32 only | same | T | APPL (φ > 32 → l_bd unavailable in ShearAnchorage) | code review | n/a |
| E03 | α1…α5 = 1 | none | §8.4.4 | Detailing.Lbd | α = 1 | same | T/E | OK | trace | PASS |
| E04 | l_b,min branches | none | §8.4.4 | Detailing.Lbd (tension) | max(0.3 l_b, 10φ, 100) | same | T | OK (compression branch not used in R1) | bench C.l_bd | PASS |
| E05 | α6, lap minima | none | §8.7.3 | Detailing.Anchorage (laps) | exact sqrt rule; null ρ1 → 1.5 | same | T | OK | bench E.alpha6 | PASS |
| E06 | zi 0.9d, e 0.15b, x = h/2 | P34, P33 | §9.8.2.2 | Detailing.FootingAnchorage | null; candidates 0.9 / 0.15 | 0.9 / 0.15 | T | OK (pending) | existing B6 tests | PASS |
| F01 | wmax 0.4 / 0.3 by exposure | P22 table | Table 7.1N | seed tables; RC11 | rows null; engineer wmax with provenance | engineer input | T/N | DEF (row activation) | existing | n/a |
| F02 | kc, k, fct,eff, Act, σs | none | §7.3.2 | not implemented as a separate minimum | — | — | T/E | DEF (crack minimum area as separate check not in R1) | — | n/a |
| F03 | k1 0.8; k2 0.5 / 1 | P35, P36 | §7.3.4 | RC11 | null; candidates | 0.8 / 0.5 | T | OK (pending) | existing | PASS |
| F04 | k3 3.4; k4 0.425 | P20, P21 | §7.3.4 | RC11 | null; candidates | 3.4 / 0.425 | T/N | OK (pending) | existing | PASS |
| F05 | kt 0.6/0.4; 0.6σs/Es floor | P37, P38 | §7.3.4 | RC11; duration required | null; candidates | 0.6 / 0.4 | T | OK (missing duration → NOT VERIFIED) | existing | PASS |
| F06 | 5(c+φ/2); 1.3(h−x) | none | §7.3.4 | Detailing.Crack (wide branch) | implemented | same | T | OK | existing | PASS |
| F07 | clear max(φ, dg+5, 20) | P26, P27 | §8.2 | RC12-SPACING | null; candidates 1 / 5 | 1 / 5 | T/N | OK (pending) | bench F.clear | PASS |
| F08 | s_max 3h/400 | P23, P24 | §9.3.1.1 | RC12-SPACING | null; candidates 3 / 400 | 3 / 400 | T/N | OK (principal rule; concentrated 2h/250 and secondary 3.5h/450 not separately keyed) | existing | PASS (DEF for keyed rows) |
| G01 | Table 4.4N (42 cells) | none (engineer c_min,dur input) | Table 4.4N | DetailingInput.MinCoverDurabilityMm | engineer input | same | T/N | DEF (table not encoded; engineer input with exposure/class required) | bench G.* | n/a |
| G02 | S4 start; Table 4.3N | none | §4.4.1.2 | StructuralClass input | engineer input | same | T/N/E | OK (required input) | existing B10 | PASS |
| G03 | Δc_dev 10 | none (engineer input) | §4.4.1.3 | CoverDeviationMm | engineer input | same | T/N | OK | existing | PASS |
| G04 | casting 40 / 75 | P29, P30 (P13 superseded) | §4.4.1.3(4) | Detailing.Cover | null; candidates 40 / 75 | 40 / 75 | T/N | OK (required = max(c_min + Δc_dev, casting)) | EV04 cover theory | PASS |
| G05 | preferred 60 | P17 | owner | Detailing.Cover trace | 60 ProjectDefault (preference, not a minimum) | same | E | OK | EV04 cover theory (60 fails against soil) | PASS |
| H01 | c 0.025/0.20/0.40/0.50 | P31 scalar + P31 table | §6.2.5 | RC09 | null / rows null | **0.45 → 0.40** (scalar test value; rough) | T/E | **PARAM** (TEST-ONLY) / DEF (keyed rows) | EV04_TestOnlyCandidateTests | PASS |
| H02 | μ 0.5/0.6/0.7/0.9 | P32 scalar + table | §6.2.5 | RC09 | null | 0.7 (rough) | T | OK (TEST-ONLY) / DEF (keyed rows) | — | n/a |
| H03 | σn < 0.6fcd; tension removes c; dynamic c × 0.5 | none | §6.2.5 | RestrictedDomain.InterfaceShear (compression joints only; tension BLOCKED) | R1 compression only | same | T | OK (tension/dynamic outside R1 → BLOCKED) | existing B07 tests | PASS |
| H04 | cap 0.5νfcd; α 45–90° | P41, P42 | §6.2.5 | RC09 | pending | 0.6 / 250 | T | OK | bench H | PASS |
| H05 | local bearing 3Ac0fcd; R1 screen Ac0·fcd | none | §6.7 | Detailing.LocalBearing (screening with open items) | Ac0·fcd screen | same | T/E | OK (no enhanced credit) | bench H.local | PASS |
| I01 | DA1/2/3; no default | P12 | CES 158 §2.4.7.3.4 | seed; GT01-ULS, GT02, AC01 gate | null PendingDecision PD-2 | 1 (test) | T/N/E | DEF (engineer supplies design q_Rd / tan δd; no factor applied by KSD) | existing | n/a |
| I02 | γRv / γRh by R1–R3 | none | Table A.5 | not applied (design values supplied) | — | — | T/N | DEF (characteristic + γR route not implemented; no double factoring possible) | — | n/a |
| I03 | SLS allowable vs GEO resistance separate | none | §6.5.2 | GeotechnicalInput (AllowablePressureKPa vs UlsDesignBearingResistanceKPa) | separate | same | E | OK | existing B4 | PASS |
| I04 | drained δd or δk/γRh | none | §6.5.3 | GT02 (design tan δd input) | design value only | same | T/E | OK (design route) / DEF (δk/γRh route) | bench I.sliding | n/a |
| I05 | undrained Ac·cu,d; cap 0.4Vd | none → UndrainedInterfaceGapExcluded + justification | §6.5.3(11–13) | Geotechnical.Sliding | A′·c (effective area), no cap | **A_c (actual contact) with min(·, 0.4V_d) unless justified exclusion** | T/E | **ALG** | EV04 Undrained_sliding… | PASS |
| I06 | passive 0 default | none | §6.5.3 | GT02 (declared with justification and provenance only) | implemented | same | E | OK | existing | PASS |
| I07 | e > dimension/3 precautions | none → trace warning | §6.5.4 | Geotechnical.BearingUls | not flagged | **warning trace, not a failure** | T | **APPL** | EV04 Contact_fixtures… | PASS |
| I08 | SLS full contact; ULS/seismic partial conditional | none | owner / §6.8 | GT01 B1/B2 rules | implemented | same | E | OK | existing | PASS |
| I09 | settlement external or justified | P12 hint wrong; GT03 | §6.6, §2.4.8 | RestrictedDomain GT03 (declared settlement with provenance) | implemented | same | T/E | OK / EXT | existing | PASS |
| I10 | groundwater, unit weights, self-weight flags | none | EV-02 | LoadAccounting | implemented | same | E | OK (total-stress convention; equivalence shown) / APPL gap (see B6) | EV04 EV02_T04 | PASS |
| J01 | γRd 1 / 1.2 | P15, P16 | CES 160 §4.4.2.6(4) | seed (not used: no capacity action generation) | 1.0 / 1.2 PublicObserved | same | T | OK (recorded only) | bench J | PASS |
| J02 | common foundation Ω 1, γRd 1.4 | none | §4.4.2.6(8) | — | — | — | T; future | DEF (future module) | — | n/a |
| J03 | low-dissipative q ≤ 1.5; elastic q = 1 | none | §4.4.2.6, §5.8.1 | SeismicActionBasis declaration + provenance | declaration only | same | T | OK (engineer-supplied actions; no scaling) | existing | PASS |
| J04 | tie beams / connecting slab | none | §5.8.2 | — | — | — | T/N; future | DEF (future module; no universal 0.2% footing rule) | — | n/a |
| J05 | EN 1998-5 seismic geotechnics | P14 | EN 1998-5:2004 (supplementary) | seed; GT01-SEISMIC | null PendingDecision PD-4 | 1 (test) | S/E | EXT / DEF (CES 160-5 unavailable) | existing | n/a |
| J06 | tie k 0.3/0.4/0.6 | none | EN 1998-5 §5.4.1.2 | — | — | — | S; future | DEF | — | n/a |

## B. Work-package requirements (EV-04 §3)

| Pkg | Requirement | Existing check / code | Disp. | Test | Result |
|---|---|---|---|---|---|
| A | Rows mapped or deferred; keyed rows; reject missing/duplicate/inconsistent/pending; hash/version preserved | Table A; ParameterTable (CR-T1) and Params.TryGet; seed 0.2.0-draft → **0.2.1-draft** (hash 0191473f… → 4e997d7d…) | PARAM (version bump, no silent migration) | Batch11A_TableParameterTests; D2 tests | PASS |
| B1 | Actual soil volume: support footprint deducted | FootingPipeline.WithSupportStem (new); LoadAccounting already supported A − A_stem but the production path never passed it | **ALG** | EV02_T02, Row 8.8 | PASS |
| B2 | Sizing pre-screen uses the same corrected volume | Sizing.GeotechFailure | **ALG** (consistency; found by the pruning oracle) | B11A_PruningOracleTests | PASS |
| B3 | Historical reproduction | accounting without a stem | OK | EV02_T01 | PASS |
| B4 | Clipping, union, F02 wall | WithSupportStem clip; explicit stem kept; one support per footing in R1 (union is trivial) | ALG / DEF (multi-object union: not R1) | EV02_T03 | PASS |
| B5 | Groundwater total/effective equivalence | LoadAccounting total-stress convention | OK | EV02_T04 (3 water levels) | PASS |
| B6 | Self-weight flags and provenance | flags exist and the null status is rejected; **Workspace/Import set all flags = false without a per-import provenance record** | APPL gap → **DEF** (UI/import declaration needed) | EV02_T06_T08 (engine) | PASS (engine) / OPEN (import) |
| B7 | No negative soil volume | LoadAccounting.Validate stem-inside-plan (new) | **APPL** | EV02_T07 | PASS |
| B8 | Factors applied once per combination | AddVertical | OK | EV02_T06_T08 | PASS |
| B9 | New revision reflects correction; old revisions immutable | Persistence immutability (existing); seed version bump | OK | existing D7/B4/B5 persistence tests | PASS |
| C | Materials, minimum steel, flexure, shear, punching | see Table A | OK + ALG (C07) + PARAM (D04) | EV04 + existing | PASS |
| C | Eccentric/truncated punching | ConcentricPunching.ScopeBlock | DEF (gate preserved) | B11A_PunchingRestrictionTests | PASS (BLOCKED) |
| D | Anchorage, laps, crack, cover, interface, local bearing | Detailing.* / RestrictedDomain | OK (existing); H01 TEST-ONLY value | EV04 cover, anchorage; existing B6–B12 | PASS |
| E | DA provenance, SLS/GEO separate, effective vs contact area, undrained cap, EQU/UPL, settlement, eccentricity | Geotechnical.* | ALG (I05), APPL (I07), DEF (I01/I02) | EV04 E tests; existing B4/B7 | PASS |
| F | Seismic provenance; no automatic capacity actions; Part 5 gate | SeismicActionBasis + RestrictedDomain | OK / DEF | existing | PASS |
| G | Unrounded U, governing case, traces, computed FAIL, banner/watermark, Release build | existing reporting; new trace symbols l_bd, l_avail, A_sl,eligible, A_c, R_cap, large_eccentricity | OK | Reporting suite 29/29; graphics test generalised to either section direction | PASS |
