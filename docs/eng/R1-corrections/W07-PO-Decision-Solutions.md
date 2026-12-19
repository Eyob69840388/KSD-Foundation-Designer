# W07: Prepared solutions for PO decisions (CI-5, CI-6, CI-7, CI-10)

- **Status:** implemented as defaults in R1-T10 (PO decisions P7 and P8, 2026-12-19): CI-6 option (a) on GT02, CI-5 acknowledgement, CI-7 quasi-permanent only, CI-10 mandatory declaration. The text below is the preparation record of 2026-12-17; where it says "opt-in" or "specification only", R1-T10 replaces it. Tests: `R1T10_DeclarationTests`, `R1T10_ProjectDeclarationTests`, `R1Audit_FavourablePermanentTests`.
- **Date:** 2026-12-17.
- **Branch:** `dev/r1-audit-corrections`.

CI-6 and CI-10 are implemented as **opt-in** inputs. Their default (null) reproduces the audited baseline exactly. CI-5 and CI-7 change default behaviour (summary status or check scope), so they are prepared as specifications with acceptance tests only.

## CI-6 / AUD-R1-005: favourable permanent actions on GT02 sliding resistance

**Implemented (opt-in):** `FoundationLoadInput.FavourablePermanentFactor` (γ_G,inf).

- When it is set, GT02 deducts dV′ = Σ W_k·(γ_G − γ_G,inf) from V′_d. This covers only the foundation-concrete and backfill weights that KSD adds.
- The structural reaction is unchanged, because the ETABS combination already factors it.
- Bearing, EQU/UPL and the structural checks are unchanged.
- Trace entries: `gamma_G,inf`, `dV'_fav`, `V'_d,fav`.
- Validation: 0 ≤ γ_G,inf ≤ γ_G of the combination.

**Acceptance (audit):** row 8.8 with γ_G,inf = 1.0 gives:

- dV′ = 0.35·278.208 = 97.3728 kN;
- V′_fav = 2378.208 kN;
- U = 75/(2378.208·0.4) = **0.0788409**.

The audit text prints 0.078838, a rounding slip of 3e-6 against its own formula. The test asserts the formula exactly and the printed value to within 5e-6.

**PO options:**

| Option | Description | Note |
|---|---|---|
| (a) | Always apply γ_G,inf = 1.0 on the GT02 resistance side. | Recommended. EN 1990 Table A1.2(B) and STR/GEO set B give γ_G,inf = 1.0. Needs a CombinationMapping field and a default rule. |
| (b) | Require at least one mapped ULS combination flagged "favourable permanent" per footing. | Otherwise GT02 is NOT VERIFIED. |
| (c) | Keep the current behaviour and state the rule in the report. | |

**Remaining wiring for (a) or (b):**

- add `FavourablePermanentFactor` to `CombinationMapping`;
- copy it in `ReactionImport.Map`;
- expose it in the UI;
- report the rule.

## CI-10 / AUD-R1-012: stem/pedestal weight

**Implemented (opt-in):** `FoundationLoadInput.StructuralActionIncludesStemWeight`.

| Value | Behaviour |
|---|---|
| null (default) | Unchanged R1 assumption: the structural action includes the stem weight. |
| false | KSD adds γc·A_stem·(D_f − h) with the permanent factor at the stem centroid. The added weight is also included in the punching column force, because it bears on the slab through the support. |
| true | Reported, not added. It also stays in the punching column force; it is not removed as a distributed weight would be. |

**Acceptance:** a 0.4 × 0.4 × 0.9 m stem gives 3.6 kN characteristic, matching the audit.

**PO decision:**

- Make the declaration mandatory whenever a stem exists: null gives an open item.
- Or keep the default. The effect is 0.2 % of N′ for row 8.8.

The pipeline wiring (`FootingPipeline` stem creation and the import template) remains to be done.

RC09 interface shear deliberately ignores the stem weight. Ignoring it is conservative, because extra compression only raises shear-friction resistance.

## CI-5 / AUD-R1-004: unmapped combinations (specification only)

**Current behaviour:** `ReactionImport.Map` records unmapped source combinations as `Excluded` findings, and `Complete` ignores them.

**Proposed:**

1. Add `FootingSourceDefinition.UnmappedAcknowledgement`: the list of combination names, the engineer and the date.
2. `Map` adds an `OpenItem` finding for each unmapped name that is not in the acknowledgement. `Complete` stays true, so the import works, but the design summary carries an open item that blocks sign-off (final status at most NOT VERIFIED).
3. The report lists the excluded combinations prominently, in the "Imported actions" section.

**Acceptance tests:**

- Three combinations with one mapped and no acknowledgement: two open items, and the summary is not PASS.
- Acknowledging both names: no open items.
- Acknowledging a name that does not exist in the snapshot: BLOCKED (stale acknowledgement).

**Why not implemented now:** it changes the summary status for existing imports, and the open-item severity model is a PO decision. The auditor recommends doing it before release.

## CI-7 / AUD-R1-011: crack-width combination type (specification only)

**Current behaviour:** RC11 runs on every SLS combination. This is conservative where SLS1 is a characteristic combination.

**Proposed:**

1. Add an enum `SlsCombinationType { NotDeclared, Characteristic, Frequent, QuasiPermanent }` on `FootingCombination` and `CombinationMapping`.
2. RC11 runs on quasi-permanent combinations (CES 149 §7.3.1(5), Table 7.1N for RC).
3. If no combination is declared quasi-permanent, PO choice:
   - (i) keep today's behaviour and run RC11 on all SLS combinations, flagged "conservative: QP not declared"; or
   - (ii) RC11 NOT VERIFIED.
4. GT01 SLS bearing and GT03 settlement keep their own combination rules.

**Acceptance:** row 8.8 with SLS1 tagged characteristic and an SLS-QP combination added means RC11 evaluates only the QP combination. With no tags, the result is identical to today: w_k 0.4017 mm, FAIL.

**Why not implemented now:** whether to relax a conservative check is a PO decision, and it needs import-side tagging.
