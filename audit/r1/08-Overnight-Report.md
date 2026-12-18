# KSD-FD R1: consolidated morning audit report (overnight 2026-12-17/18)

| | |
|---|---|
| To | PM (Software Development Leader); Product Owner Eyob Dejene |
| From | KSD-FD-AUDITOR (independent) |
| Audit branch | `audit/r1-independent-acceptance` |
| Audited baseline | 9e8ecda (code 12f2c68) |
| Corrective branch reviewed | `dev/r1-audit-corrections` up to **86e450d** (DR-01, DR-02, DR-03 in `09-Delta-Reviews.md`). No further commits by the 07:21 EAT final fetch. |
| Window | 2026-12-17 22:20 EAT to 2026-12-18 07:21 EAT (final) |
| **Disposition** | **NOT QUALIFIED** (unchanged), but much closer. No production authorization, no merge. |

## 1. Summary

### Corrections received

All corrective packages W01–W10 arrived overnight and were delta-audited against fixed commit IDs.

- **Both HIGH engineering defects are corrected and independently verified:**
  - **AUD-R1-001, punching scope (89ed5a1):** a column moment or shear at the column–slab interface now BLOCKS concentric RC06. My discriminating cases are 8/8 MET; 3 were NOT MET at baseline, including the imported route with a rotated plan.
  - **AUD-R1-002, RC09 joint (d6ebfbf):** the joint stress is solved from N and the biaxial moments, with c = 0 when the joint is partly in tension, BLOCKED when the resultant lies outside the joint, and starter steel not counted. My acceptance cases (written before the fix) are 7/7 MET; at baseline only 2/7 were MET.
- **Row 8.8 RC09:** the engine's utilisation moved from 0.10445 to 0.14997 because the joint is partly in tension (e = 0.107 m > c/6). I recomputed it independently and it matches exactly. My earlier criterion that row 8.8 should stay unchanged was wrong, and I have corrected it.
- **Also closed:**

| Finding | Subject | Commit |
|---|---|---|
| AUD-R1-006 | SDK pin | bb38044 |
| AUD-R1-010 | Evidence bytes | bb38044 |
| AUD-R1-007 | A_s,min evidence basis | edc7d9d |
| AUD-R1-014 | Method B guard | 4ff03b0 |
| AUD-R1-015 | Requirement ID index; 19/19 cited IDs present | 1c19ddf |

- **Prepared but inactive (correctly):**
  - the eccentric punching candidate (gate 4);
  - the applicability classifier (gate 5);
  - opt-in γ_G,inf and stem weight (W07).
- **Default behaviour is unchanged** apart from the intended W01/W02 corrections.

### Independent verification

- **Regression:**
  - 574/574 at 9e8ecda;
  - 579/579 at ed33a69;
  - 589/589 at 89ed5a1;
  - **628/628 at 86e450d** (SDK 8.0.428, Release).
- **SDK 11:** builds with 0 errors once the pin is in place; the negative control reproduces the original CS0023.
- **Engine against the independent oracle (overnight):**

| Area | Comparisons |
|---|---|
| Punching sweep | 40/40 |
| RC04 Method B | 872/872 |
| Sign conventions | 12/12 |
| EQU/UPL/GT02 | 15/15 |
| W07 opt-in γ_G,inf on GT02, plus a rejection control | 5/5 |
| Eccentric punching candidate, uniaxial and biaxial | **72/72** |

The sweep results are unchanged at 86e450d.

### Test integrity

The only change to an existing expected value (Batch07 RC09) is a legitimate correction of the defect basis. The old values are kept for a compressed-joint variant, and no tolerance changed.

## 2. Finding status at 86e450d

| ID | Sev. | Status |
|---|---|---|
| AUD-R1-001 | HIGH | **CLOSED** (89ed5a1) |
| AUD-R1-002 | HIGH | **CLOSED** (d6ebfbf); residual → AUD-R1-020 |
| AUD-R1-003 | HIGH | OPEN: live ETABS protection, native only (NA-01…NA-11, R02 D0a–D6) |
| AUD-R1-004, -005 | MEDIUM | OPEN: PO decision (solutions prepared, opt-in; γ_G,inf arithmetic verified 5/5) |
| AUD-R1-006 | MEDIUM | **CLOSED** (bb38044) |
| AUD-R1-007 | MEDIUM | **CLOSED** (edc7d9d); table vs formula f_ctm remains a PO choice |
| AUD-R1-008, -009 | MEDIUM | OPEN: authorization and native procedure |
| AUD-R1-010 | LOW | **CLOSED** (bb38044) |
| AUD-R1-011, -012 | LOW | OPEN: PO decision (opt-in prepared) |
| AUD-R1-013 | OBS | OPEN (gates) |
| AUD-R1-014, -015 | OBS | **CLOSED** |
| AUD-R1-016 | MEDIUM | OPEN: RC06 unavailable for edge-reaching perimeters, and now also for any interface moment or H until gate 4 is approved. The candidate is verified 72/72. |
| AUD-R1-017 | MEDIUM | OPEN: gate 5 limits (AC-1/AC-2) needed. The developer's plate study supports a/h ≤ 2. |
| AUD-R1-018 | LOW | OPEN: s_max of 2h/250 under the column (PO) |
| AUD-R1-019 | OBS | Parameter evidence (P10 = 0.5 supported) |
| **AUD-R1-020** | MEDIUM | **NEW:** RC09 σ_n uses the combination N, not the minimum concurrent N (§6.2.5(1)). With the joint partly in tension, U ∝ 1/N, and γ_G 1.0 instead of 1.35 gives +21 %. |
| **AUD-R1-021** | OBS | **NEW:** the H treatment differs between the W01 gate and the W04 candidate (EP-6); reconcile before activation |

## 3. Why still NOT QUALIFIED

1. **Native ETABS:** AUD-R1-003, -008 and -009, NA-01…NA-11 and the R02 diagnostics have not been run. They were not permitted tonight.
2. **PO decisions are required before any Final PASS:**
   - TEST-ONLY parameters (gate 1);
   - eccentric punching EP-1…EP-6 (gate 4);
   - applicability limits (gate 5);
   - Method B P33/P34 (gate 7);
   - γ_G,inf and combination policy (AUD-R1-004/-005/-020);
   - crack combination, stem weight, s_max, f_ctm basis.
3. **Practical availability:** with W01, concentric RC06 BLOCKS for almost every real imported footing, because real reactions carry moments. R1 cannot deliver a verified punching result until gate 4 is decided.

## 4. Recommended next actions

| Owner | Action |
|---|---|
| PM | Put the W07 decision sheet and EP-1…EP-6 and AC-1…AC-4 to the PO; add AUD-R1-020 to the RC09 decision |
| Developer | Reconcile the H treatment between W01 and W04 (AUD-R1-021) |
| Developer | State the RC09 minimum-N rule (AUD-R1-020) |
| Windows operator | Run NA-01…NA-11 on a disposable model |
| Auditor | Re-run probes `main`, `wp1`–`wp4`, `wp8`, `wp9` and `probe-w04` on every further commit, and verify activation of any candidate against the same oracle |

## 5. Evidence

- **Overnight work packages:** `audit/r1/evidence/wp1…wp8-*.md`.
- **Delta reviews:** `audit/r1/09-Delta-Reviews.md`, with evidence in `audit/r1/evidence/delta/dr0{2,3}-*`.
- **Registers:** `02-Findings-Register.md` (addenda 1 and 2) and `CHECKPOINT.md`.
- **Reproduce:**
  - `dotnet run --project audit/r1/probe -- <out.md> [wp1|wp2|wp3|wp4|wp8|wp9]`
  - `dotnet run --project audit/r1/probe-w04 -- <out.md>` (needs a commit ≥ 941aad9)

## 6. Not done

- No source or test edits in the developer's code.
- No native ETABS, no screen interaction, no merge, no production authorization, no paid API.
- Nothing was posted to issue #8 (`gh` is unavailable; posting is the PM's channel).
- The developer's own W10 report and delta probe were read as data only, not relied on.
