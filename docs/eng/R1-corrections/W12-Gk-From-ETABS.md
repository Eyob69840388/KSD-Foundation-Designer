# W12: permanent column force G_k from ETABS (R1-N3, design note)

- **Status:** corrected in R1-T4 (AUD-R1-025, PO decision of 2026-12-19). **Manual G_k entry is implemented** (last section). The import from ETABS is still a design note: no code was written and ETABS was not used.
- **Why it is needed:** RC09 takes σ_n from the minimum normal force (AUD-R1-020). Without a declared G_k, every joint with a moment is BLOCKED (AUD-R1-024). The import supplies no G_k today, so this applies to every imported combination with a joint moment. RC10 also carries an open item for it (AUD-R1-022).
- **Engine inputs already in place:** `FoundationLoadInput.ColumnPermanentCharacteristicKN` and `ColumnPermanentProvenance`.

## What the code does today

| Step | Where | Relevant fact |
|---|---|---|
| Read reactions | `EtabsSourceReader.ReadReactions` (`Results.JointReact`) | Returns rows for whatever cases and combinations ETABS has selected for output. KSD does not change the selection. |
| Snapshot | `ReactionSnapshot.Rows` (`SourceReactionRow.LoadCase`) | The name can be a load case or a combination. The row does not say which. |
| Map | `ReactionImport.Map` | Uses only rows whose name is a mapped combination. Load-case rows are ignored without a finding. |
| Confirm | `CombinationMapping` | The engineer confirms the situation, γ_G, γ_Q and the uplift factor per combination. |
| Store | `CombinationRecord` (project JSON snapshot) | Has no field for G_k. |
| Rebuild the engine input | `Workspace` | Copies factors and forces from `CombinationRecord`. |

## Proposal

### 1. Engineer selects the permanent load cases

- The import window lists the load cases that have reaction rows, and the engineer ticks the permanent ones (self-weight, superimposed dead, permanent earth pressure and so on).
- KSD may show a suggestion from the ETABS load type or the name. It must never apply one, the same rule as `SituationProposal`.
- The selection needs a name in "Confirmed by", as combinations do. It is made once per import and applies to all footings in it.
- The engineer also confirms that the list is complete. The list must be complete and correct, because **an error in G_k has no safe direction** (see below).

**Why there is no safe direction (AUD-R1-025).** With γ_G > 1 and variable uplift, N_min = N − (γ_G − 1)·G_k, so a G_k that is too low **raises** N_min. With variable compression, N_min = min(1, γ_G)·G_k, so a G_k that is too high raises it.

| γ_G 1.35, N 600 kN | N_var | N_min |
|---|---|---|
| True G_k 1200 | −1020 | 180 |
| G_k entered as 600 (one case missed) | −210 | 390, not conservative |

### 2. Calculate G_k per footing

- G_k = −Σ F3 over the selected cases and the footing's supports (ETABS reactions act on the structure), in kN. This uses the same unit conversion and sign rule as the combinations.
- **F01:** one support. **F02:** the sum over all joints of the wall group.
- G_k is the same for all combinations of a footing. Only γ_G differs.
- G_k is the column force only. Foundation, backfill and surcharge weights stay out, as `ColumnLoadKN` requires.

### 3. Reject what cannot be used

G_k is left undeclared, with a finding that gives the reason, when:
- a selected case has no row for one of the supports, or more than one row (staged, multi-step or envelope output);
- a component is not finite, or the units or local axes fail the existing import checks;
- a selected case is nonlinear. Superposition is then not valid, and the combination is not a simple sum of cases.

There is no fallback to a partial sum. RC09 is then BLOCKED by the existing rule.

### 4. Check γ_G against the combination

N_var = N − γ_G·G_k is right only if **every** selected case enters the combination with the factor γ_G. The factor confirmed today is meant for the foundation weight, so it may differ.

| Actual factor on a permanent case | Effect |
|---|---|
| Lower than γ_G, both at least 1 | N_var is understated. |
| Below 1 and lower than γ_G | min(1, γ_G) is overstated. **Not conservative.** Example: N 1500, G_k 1000, entered 1.0, actual 0.9. N_min is 1000 instead of 900. |
| Higher than γ_G | N_var is overstated, so variable uplift can be hidden. **Not conservative.** |

The exact factor of each case is therefore required. No row of this table may be used as a reason to accept an unchecked factor.

Options:
- **4a (approved, not implemented):** read the combination's case factors with `RespCombo.GetCaseList` and require each selected case to have the factor γ_G. Nested combinations are expanded or rejected. The PO approved the member as `[UNVERIFIED-API]`, read-only. Before use it needs the allowlist entry and a live verification on a disposable model. R1-T4 changes this plan only.
- **4b (interim):** the engineer confirms the factor in the import window. The report and the Foundations page state that it was not checked against the model, and show G_k, N_var and N_min with a warning when N_var < 0. The manual entry works this way.

### 5. Provenance

The text stored with G_k should be generated, not typed. It should give:
- the selected case names and the support names;
- the snapshot SHA-256 and the model file SHA-256;
- who confirmed the selection and when;
- whether γ_G was checked (4a) or confirmed (4b).

A manual G_k stays possible for manual projects. The engineer must then state the source, as the engine already requires.

## Storage changes

| Item | Change |
|---|---|
| `CombinationRecord` | Two optional fields: G_k and its provenance |
| `ImportProvenance` | The confirmed case list, who confirmed it and when |
| `SourceReactionRow` or the snapshot | Mark whether a row is a load case or a combination. Names can be equal, and today they cannot be told apart. |
| Old projects | Load with G_k empty, so RC09 is BLOCKED for joints with a moment. No value may be invented. |
| Stale detection | G_k must be part of the input hash, so that a changed G_k marks the design as out of date. |

The project is stored as JSON inside a snapshot, so a database migration is probably not needed. That must be confirmed with a test that opens a project saved before the change.

## Interface and report changes

- **Import window:** a "Permanent load cases" list with a tick, rows found and status, plus "Confirmed by". Show G_k per footing before the import is applied.
- **Foundations page:** G_k and its source per support (implemented in R1-T4).
- **RC09 message:** it already asks for the permanent part. It should point to the new list.
- **Report:** print G_k, N_min and the provenance in the combination table, and list footings with no G_k.

## Dependencies

| Dependency | Why | State |
|---|---|---|
| R02 extraction policy (D1–D6) | Load-case rows appear only if the cases are selected for output. What controls that in ETABS is still a hypothesis (H1–H3). | Native diagnostics NOT RUN in this session |
| CI-4 (option C: isolated copy) | Selecting the extra cases must happen on a disposable copy, never in the user's session. | Waits for R02 D6 |
| API allowlist | `RespCombo.GetCaseList` (4a) | Approved as `[UNVERIFIED-API]`, read-only. Not added to the allowlist yet. |
| API allowlist | A reader for the case type, to detect nonlinear cases | Not listed. Needs a PM decision. |
| Sign convention | −F3 as compression is still marked unverified in the import | Needs the live base-reaction check |
| AUD-R1-022, AUD-R1-024 | They define how G_k is used | Implemented in R1-N1 and R1-N2, not yet audited |

**What could be done before CI-4:** manual entry of G_k with its source, plus the storage and report fields. It needs no ETABS work, and it would let engineers clear the RC09 block from their own load take-down.

## Suggested tests

1. Sum over cases, sign and units; F02 with several joints.
2. Missing row, duplicate row and non-finite row: G_k stays undeclared, with a finding.
3. A case and a combination with the same name.
4. One permanent case with a factor different from γ_G: rejected under 4a.
5. No confirmation: G_k is not applied.
6. A project saved before the change opens with G_k empty. (Done in R1-T4 for manual entry.)
7. End to end with the fake reader: the RC09 block clears only when G_k is confirmed.

## Questions for the PM and PO

1. Answered: 4a is approved as a plan, and the manual entry follows 4b until then.
2. Answered: manual entry is approved and implemented.
3. Are prestress, settlement and permanent earth pressure counted as permanent cases here, or handled separately?
4. RC09 keeps the full combination moment together with N_min. Should the permanent cases' own moments be imported too, so that a concurrent minimum state can be considered later?

## Manual entry (R1-T4, implemented)

- **Where:** Foundations page, one value per support, with a required source. An empty source means that G_k is not declared.
- **Storage:** `FoundationRecord.ColumnPermanentKN` and `ColumnPermanentSource`. The project schema is now `ksd.project/2`. Version 1 files open with both empty; the value is never 0 by default. Older builds refuse version 2 files, so they cannot drop G_k silently. No SQLite migration was needed, because the project is a JSON snapshot.
- **Stale detection:** G_k and its source are part of the input hash.
- **New import of the same footing:** the declared G_k is not carried over, and the import result says so.
- **Display:** G_k, N_var and N_min per combination on the page and in the report. N_var < 0 gives a warning.
- **Limit:** KSD cannot check G_k or γ_G against the model. The finding is always shown.
