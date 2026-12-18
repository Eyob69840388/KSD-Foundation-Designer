# W11: RC09 minimum normal force (AUD-R1-020)

- **Status:** implemented and active. The PM directed the conservative rule.
- **Code:** `RestrictedDomain.InterfaceShear`; inputs on `FoundationLoadInput`.
- **Tests:** `tests/Ksd.Core.Tests/R1Audit_MinimumNormalForceTests.cs`.

## Rule

CES 149 §6.2.5(1) takes σ_n from the minimum external normal force that can act at the same time as the shear. RC09 used the combination's factored N.

| Case | N used for σ_n |
|---|---|
| Permanent part G_k known, with its source | N_min = min(1, γ_G)·G_k + min(0, N − γ_G·G_k) |
| Not known, or given without a source | σ_n = 0. The `N_min` trace entry records why. |

- **Variable load:** variable compression is ignored. Variable tension (uplift) is kept, because it acts with the shear.
- **γ_G below 1.0:** the combination's own permanent force is the minimum. For γ_G ≥ 1.0 the permanent term is 1.0·G_k, as directed.
- **N_min ≤ 0:** BLOCKED.

G_k is the characteristic permanent column force at the joint, without foundation, backfill or surcharge weight. The inputs are `ColumnPermanentCharacteristicKN` and `ColumnPermanentProvenance`. Only RC09 uses them.

## Interpretations for the PM and auditor to confirm

1. **Known split:** N_min also replaces N in the joint-stress solution, with the combination's moments unreduced. A joint that is closed under N can therefore open (c = 0) or be BLOCKED under N_min.
2. **Unknown split:** only the σ_n term is set to 0, as directed. The joint state, and so whether c·f_ctd counts, is still found with the combination's N.
3. **Unknown split and an open joint:** c = 0 and σ_n = 0 leave no resistance. The result is BLOCKED with a request for the permanent part. This also applies when H = 0.

## Effect

| Case | Before | After |
|---|---|---|
| Auditor WP2-C: N 1000 = 1.35·G_k, H 150, M 0 | v_Rdi 4.488, U 0.2089 | v_Rdi 3.7003, U 0.2534 (+21.3 %) |
| The same case, split unknown | U 0.2089, PASS | U 2.0399, FAIL |
| Row 8.8 (split not stated) | U 0.14997, PASS | BLOCKED |

A sweep over N, H, moments, γ_G and G_k/N compares the new result with the previous basis. U is never lower, and no case that was BLOCKED becomes evaluated.

**Current consequence:** the ETABS import supplies only the factored column force, and neither the import nor the user interface sets G_k. Every imported combination therefore uses σ_n = 0 for now. RC09 will often be FAIL or BLOCKED where it passed before, and automatic sizing can be affected. Supplying G_k needs import, storage and interface work that was not part of this task.

## Existing tests and probe

- **No expected value or tolerance changed.** The joint-mechanics cases in `R1Audit_InterfaceShearTests` and the Batch 07 hand calculation now state N as permanent in a γ_G = 1.0 combination, so N_min = N. Only their inputs changed.
- **Delta probe:** 46 / 6 / 13 (was 47 / 5 / 13), in `evidence/r1-corrections/probe-after-AUD-020.md`. Row A3-RC09 (v_Rdi) is the new disagreement, 4.488 against 0. A3-RC09-U already disagreed (ED-1) and is now BLOCKED.
- **Probe tool:** the developer copy prints NaN for a BLOCKED RC09 instead of throwing. The auditor's own probe reads the same utilisation without a null check, so it needs a similar change.
