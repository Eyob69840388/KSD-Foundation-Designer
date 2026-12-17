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
