# KSD-FD R1: consolidated morning audit report (overnight 2026-12-17/18)

| | |
|---|---|
| To | PM (Software Development Leader); Product Owner Eyob Dejene |
| From | KSD-FD-AUDITOR (independent) |
| Window | 2026-12-17 22:20 EAT to 2026-12-18 07:00 EAT |
| Audit branch | `audit/r1-independent-acceptance` (latest commit: see the push at the end of the window) |
| Audited baselines | 9e8ecda (code 12f2c68); delta at `dev/r1-audit-corrections` @ ed33a69 (code bb38044) |
| **Disposition** | **NOT QUALIFIED** (unchanged). No production authorization. |

## 1. Summary

1. **Corrective commits:** one corrective commit was received and delta-audited: W03 (CI-3, CI-9), at bb38044 / ed33a69.
   - It closes **AUD-R1-006** (build reproducibility) and **AUD-R1-010** (evidence line endings).
   - Proof: SDK 11 builds with 0 errors, the negative control reproduces the original CS0023, 579/579 tests pass, and the Windows checkout hash equals the recorded value.
2. **No corrective commit yet for the two HIGH engineering defects** (AUD-R1-001 punching scope gate; AUD-R1-002 RC09). The developer checkpoint lists them as W01 and W02, both TODO. The audit probes D1, D2 and WP2 are ready as acceptance tests.
3. **Priority verification done independently.** The engine agrees with the independent oracle in **943 additional comparisons**:

| WP | Scope | Comparisons |
|---|---|---|
| WP1 | Concentric punching sweep: rectangular columns, edge boundary ±1 mm, ρ cap, v_min | 40/40 |
| WP4 | RC04 Method B, including 132 cases where Method B eligibility raises V_Rd,c | 872/872 |
| WP3 | M_x/M_y sign conventions against offset loads | 12/12 |
| WP8 | EQU about four edges with biaxial moments, UPL, biaxial GT02 | 15/15 |
| WP2-A | RC09 formula | 4/4 |

4. **New findings:** AUD-R1-016 to -019, plus an extension of AUD-R1-002.
   - **RC09 is a Final-basis check** that ignores the column moment, and it takes σ_n from the factored combination instead of the minimum normal force. HIGH, confirmed.
   - **RC06 BLOCKS** for most compact footings, because the 2d perimeter reaches the edge (22/40 samples).
   - **No rigid-base applicability gate** exists (17/40 samples with a/h > 2). CES 158 §6.8(2)/(3) separates stiff from flexible foundations.
   - **s_max ignores the 2h/250 limit** in areas of concentrated load (CES 149 §9.3.1.1(3)).
5. **Code parameters:** every TEST-ONLY value equals the CES recommended value. The CES 149 copy supports **P10 = 0.5** (v_Rd,max = 0.5 ν f_cd) and gives **no national design approach** (PD-2). A_s,min is a beam rule.
6. **Requirements:** FD01–FD05 Rev04 are not recoverable in this environment. An ID index (185 citations) was recovered from the repository and traced to audit evidence.
7. **Regression:** 574/574 at 9e8ecda and 579/579 at ed33a69 (SDK 8.0.428, Release).

## 2. Finding status (as of the end of the window)

| ID | Sev. | Status |
|---|---|---|
| AUD-R1-001 | HIGH | OPEN: W01 pending |
| AUD-R1-002 | HIGH | OPEN, extended: W02 pending |
| AUD-R1-003 | HIGH | OPEN: native (R02 D0a–D6, NA-01…NA-11) |
| AUD-R1-004, -005 | MEDIUM | OPEN: PO decisions (W07) |
| AUD-R1-006 | MEDIUM | **CLOSED** (bb38044) |
| AUD-R1-007 | MEDIUM | OPEN (W06) |
| AUD-R1-008, -009 | MEDIUM | OPEN |
| AUD-R1-010 | LOW | **CLOSED** (bb38044) |
| AUD-R1-011, -012 | LOW | OPEN: PO decisions |
| AUD-R1-013 | OBS | OPEN (gates) |
| AUD-R1-014, -015 | OBS | Unchanged (W08, W09) |
| AUD-R1-016, -017 | MEDIUM | NEW |
| AUD-R1-018 | LOW | NEW |
| AUD-R1-019 | OBS | NEW |

## 3. Acceptance criteria for the pending corrections (unchanged; not weakened)

**W01 / CI-1:**
- Probe D1 (N = 2100, 2500 and 2550; H at the slab top; M_top cancelling at the base) gives RC06 **BLOCKED**.
- Probe A4 stays at U = 0.8226791529 (± 1e-9).
- New engine tests cover M_x, M_y and H-only variants.
- Regression at least 579 with no test weakened.

**W02 / CI-2:**
- Probe D2 and WP2-B (e > c/6) give BLOCKED or FAIL with a joint-tension reason.
- At e ≤ c/6 the current values are reproduced (row 8.8: v_Rdi 4.488, U 0.10445).
- A starter-bar open item exists when the joint has tension.
- The minimum-N basis is addressed, or its basis is recorded as a PO decision.

## 4. Gates and outstanding items

- **Release gates:** the 12 project gates are unchanged.
- **Native work:** the R02 diagnostics and NA-01…NA-11 remain for the Windows operator. None were run tonight, as instructed.
- **PO decisions:**
  - AUD-R1-004, -005, -011, -016, -017, -018;
  - P10 adoption;
  - the design approach (PD-2);
  - footing applicability of A_s,min.

## 5. Evidence

- **Overnight evidence:**
  - `audit/r1/evidence/wp1-punching-sweep.md`
  - `audit/r1/evidence/wp2-interface-shear.md`
  - `audit/r1/evidence/wp3-domain-and-signs.md`
  - `audit/r1/evidence/wp4-rc04-method-b.md`
  - `audit/r1/evidence/wp5-parameter-verification.md`
  - `audit/r1/evidence/wp6-requirements-recovery.md`
  - `audit/r1/evidence/wp8-equilibrium.md`
- **Delta reviews:** `audit/r1/09-Delta-Reviews.md`.
- **Checkpoint:** `audit/r1/CHECKPOINT.md`.
- **Reproduce:** `dotnet run --project audit/r1/probe -- <out.md> wp1|wp2|wp3|wp4|wp8`.

## 6. Not done

- No source or test edits by the auditor.
- No native ETABS, no screen interaction, no merge, no production authorization, no paid API.
- Nothing was posted to issue #8: `gh` is unavailable, and posting is the PM's channel.
