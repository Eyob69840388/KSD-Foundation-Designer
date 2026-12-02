# P0-01 correction report: response to PM review #4

| | |
|---|---|
| Assignment | [Issue #4](https://github.com/Eyob69840388/KSD-Foundation-Designer/issues/4): P0-01 corrective review (source protection and deferred live acceptance) |
| Executed by | Claude Code (lead developer), cloud Linux container |
| Corrections branch | `dev/p0-01-corrections`, created from the frozen P0-01 commit `9820064`. Not merged. |
| Original submission | `dev/p0-01-environment-ownership` @ `9820064`, **preserved unchanged** |
| Date | 2 December 2026 |
| Overall status | **Corrections implemented and tested on the independent platform: 49 of 49 tests PASS.** Real-API and Windows tests remain **BLOCKED** (no Windows or ETABS here). P0-02 has **not** been started. |

## 1. Findings and corrections

| PM finding | Correction | Regression tests | Status |
|---|---|---|---|
| **F1.** An unlocked fixture only logged a warning and could PASS; lock was not distinguished from result availability. | The lock gate now **blocks**: unlocked → BLOCKED, and unknown lock state → BLOCKED. There is no second read after the gate fails. A new report field, `ResultsAvailability`, always records "NOT VERIFIED in P0-01: lock ≠ readable results (P0-02 check)". | `F1_unlocked_fixture_is_blocked_not_passed`, `F1_unknown_lock_state_is_blocked`, plus the assertion in the baseline PASS test | Fixed; tested |
| **F2.** Early returns skipped the post-hash and process observations; `Finish` snapshotted the log before `finally`. | The check is restructured into phases A (pre-conditions), B (API session, `Detach` always in `finally`, exceptions contained) and C (post-observation, **always** run). The **first blocking reason is kept** as `PrimaryReason`; later findings go to `SecondaryFindings`. Missing evidence is listed by name in `MissingEvidence` and prevents PASS. Precedence is **FAIL > BLOCKED > PASS**: a demonstrated file change after an early block escalates to FAIL and keeps the earlier reason. The log is snapshotted after detach and post-observation. A `Detach` exception is recorded and prevents PASS. The smoke tool writes evidence even after an unhandled exception (exit code 3 if evidence cannot be written). | `F2_attach_failure_still_records_post_evidence_and_detaches`, `F2_identify_failure_preserves_primary_reason_and_captures_post_evidence`, `F2_log_snapshot_includes_detach_and_post_observation`, `F2_unexpected_exception_is_contained_blocked_and_detached`, `F2_detach_exception_is_recorded_and_prevents_pass`, `F2_demonstrated_change_after_an_early_block_escalates_to_fail_and_keeps_primary` | Fixed; tested |
| **F3.** An attach failure could retain partial COM references. | `AttachToRunningInstance` releases all acquired references (`ReleaseAll`) on **every** failure path (null app, null `SapModel`, exception), and releases the helper in `finally`. `Detach` = `ReleaseAll`: `Marshal.FinalReleaseComObject` on our runtime-callable wrappers only. No `ApplicationExit` or other lifetime call. Marked `[UNVERIFIED-RUNTIME]`: whether releasing leaves ETABS open must be confirmed live (runbook §4 step 4). | `Every_attach_failure_path_releases_partial_references` (static); compile-shape build of the guarded branch | Fixed; statically tested; runtime **BLOCKED** |
| **F4.** `SamePath` only normalized slashes and case. | A new port `IFileIdentityResolver` and implementation `FileIdentityResolver`. **Windows:** the final path (`GetFinalPathNameByHandleW`, resolving junctions, symbolic links, subst/mapped aliases and 8.3 names) plus **volume serial and 64-bit file index** (`GetFileInformationByHandle`, which also covers hard links). Identity is decided by the file ID when available. **Portable** (tests only): full path, and **refuses** any path containing a symbolic link (an alias cannot be proven). The declared path must be absolute (drive-qualified or UNC). An unsaved or unresolvable model path → BLOCKED. **Multiple ETABS instances → BLOCKED before any attach** (ambiguous `GetObject` target); zero instances → BLOCKED before attach. | `F4_relative_fixture_path_is_blocked_before_attach`, `F4_wrong_model_is_blocked_without_second_read`, `F4_unsaved_or_unresolvable_model_path_is_blocked`, `F4_alias_to_same_physical_file_is_accepted_via_file_id`, `F4_same_looking_path_but_different_file_id_is_blocked`, `F4_symbolic_link_fixture_is_refused_on_portable_resolver`, `F4_multiple_etabs_instances_are_blocked_without_attach`, `F4_no_running_instance_is_blocked_without_attach`, `Portable_resolver_canonicalises_dot_segments`, `File_id_comparison_takes_precedence_over_path`, `Absolute_path_rule` (×5) | Fixed; Windows file-ID path **BLOCKED** (needs a Windows run) |
| **F5.** The hash and selected metadata cannot prove the whole in-memory state is unchanged. | **Claims narrowed.** The constant `ClaimScope` is embedded in every PASS summary and evidence file, and the runbook (§0) states what PASS does **not** cover. The metadata comparison is renamed "selected metadata" and `VersionNumber` was added. A **positive API allowlist** is enforced by a static test: only the six CSI members may be used, each tagged `[UNVERIFIED-API]`, documented in `docs/dev/P0-01/ETABS-API-Allowlist.md` with columns for live confirmation. **Proposed** (not implemented, needs PM acceptance for P0-02): a read-only model fingerprint covering object inventories, a definition-table digest and a display-state check. Multi-instance negative test added (unit test plus live N3). | `Adapter_uses_only_allowlisted_csi_members`, `Every_csi_call_line_is_tagged_unverified_until_live_confirmation`, `Selected_metadata_change_fails` (×3, including `VersionNumber`) | Fixed (scope); fingerprint **proposed** |
| **F6.** PID alone is insufficient identity; unrelated operator changes. | Process identity is now **PID + start time (UTC) + executable path** (`IdentityKey`). Incomplete identity → BLOCKED before attach. The attached instance missing afterwards, or a **reused PID with a different start time** → **FAIL** (KSD must never terminate or restart ETABS). An unrelated ETABS instance appearing during the check → **BLOCKED** (uncontrolled environment; attribution impossible; rerun). On Windows the path is read with `QueryFullProcessImageNameW` (limited-query rights) instead of `MainModule`, so a non-elevated tool can identify ETABS. | `F6_restart_with_reused_pid_fails`, `F6_attached_instance_disappearing_fails`, `F6_unrelated_new_instance_makes_result_blocked_not_pass`, `F6_incomplete_process_identity_is_blocked_without_attach`, `F6_identity_key_distinguishes_pid_reuse`, `System_process_observer_returns_complete_identity_for_a_live_process` | Fixed; tested |

## 2. Additional defects found in my own review

| # | Defect | Correction |
|---|---|---|
| R1 | The process path was read via `MainModule`, which fails across elevation levels and would make every run BLOCKED. | `QueryFullProcessImageNameW` (see F6); real-observer regression test |
| R2 | The inventory script aborted the hash entry if ETABS held a file exclusively, and could mis-count single results (`.Count` on a scalar). | `Safe-Hash` records `ERROR: …` instead; `@(...)` array wrapping; a new `singleEtabsInstance` verdict |
| R3 | The smoke tool lost all evidence on an unhandled exception and returned an ambiguous code if the evidence directory was unwritable. | Evidence is always written; exit code 3 when it cannot be |
| R4 | The ETABS-specific branch (`#if KSD_ETABS_API`) was never compiled anywhere, so a syntax error would surface only on the test PC. | `tests/EtabsApiCompileShapeStub`, a clearly labelled stub with only the six **assumed** shapes, used solely for a compile check. It is not in the solution, not deployable, and its output is git-ignored. **It proves internal consistency only, not CSI conformance.** |
| R5 | The runbook didn't cover auto-save, same user/elevation, single instance, absolute path, alias, unlocked fixture or restart. | Runbook Rev B: §0 claim scope, §1 auto-save off, §4 negative tests N1–N6, exit code 3 |
| R6 | The original report described the old PASS criteria. | A "superseded in part" banner was added on this branch only; the original report text is unchanged, and the original branch is untouched |

The `git clean -x` I first used for the clean-build evidence was rejected by the session's safety classifier; it would have deleted new untracked files. A `--no-incremental` rebuild was used instead.

## 3. Evidence (independent platform: Ubuntu 24.04 x86_64, .NET SDK 8.0.134)

Raw logs are in `evidence/P0-01/linux-corrections/`. The original `evidence/P0-01/linux/` is unchanged.

| # | Command (repository root) | Exit code | Result | SHA-256 (first 16) |
|---|---|---|---|---|
| 1 | `dotnet --version` | 0 | 8.0.134 | `995480dd699f7e89` |
| 2 | `dotnet restore KSD.FoundationDesigner.sln` | 0 | restored | `fb19c18321fb93bf` |
| 3 | `dotnet build KSD.FoundationDesigner.sln -c Release --no-restore --no-incremental` | 0 | **0 warnings, 0 errors**; adapter built as BLOCKED stub | `0f2681aa988aae29` |
| 4 | `dotnet test tests/Ksd.P0.Tests -c Release --no-build` (TRX and console) | 0 | **49 total, 49 passed, 0 failed** | `876be0c6a9f55fb7` (TRX `6393427c16b57ea3`) |
| 5 | `dotnet build tests/EtabsApiCompileShapeStub -c Release`, then `dotnet build tools/Ksd.P0.Smoke -c Release --no-incremental -p:EtabsApiDll=<stub>` | 0, 0 | guarded branch compiles, 0 warnings, 0 errors; output discarded | `9a17423331189756` |
| 6 | PowerShell parse of `scripts/P0-01-Inventory.ps1` | n/a | **NOT RUN** (no PowerShell in the container); first Windows run must report parse errors | n/a |

## 4. Verdicts after correction

| ID | Item | Verdict |
|---|---|---|
| P0-01-L1 to L5 (original) | Build, contract, fingerprint, audit and dependency tests | **PASS** (re-run inside the 49) |
| P0-01-L6 (new) | F1–F6 regressions, allowlist and COM-release static audits | **PASS** |
| P0-01-L7 (new) | Compile-shape check of the guarded ETABS branch | **PASS** (internal consistency only) |
| P0-01-A to F | Windows inventory, real-API build, allowlist confirmation, live attach, live protection, negative tests N1–N6 | **BLOCKED** (no Windows or ETABS) |
| P0-01-G | Tests on Windows | **NOT RUN** |
| Inventory script parse | PowerShell syntax | **NOT RUN** |

No real API test, Windows test or ETABS behaviour is claimed.

## 5. Dependency matrix: work while live tests are deferred

Rules: nothing below implements a gated assumption, meaning any ETABS API member, table name, sign convention or capability that P0-01 to P0-07 must establish. P0-02 is **not** started.

| Work package | Depends on | Can proceed now? | Conditions / exclusions |
|---|---|---|---|
| **D1.** Domain primitives: typed units (kN, m, kPa; N, mm, MPa), conversion layer, unrounded utilization, verdict model (FD-02 §3; FD-04 C02-03/04) | FD-01/02/04 only | **Yes** | Pure core; tests against FD-04 T01/C02-03 (U = 0.999999 PASS, 1.000001 FAIL) |
| **D2.** Code-profile record and immutable profile hash (FD-05 §9; P1-02), values loaded as data with status flags | FD-05 | **Yes**, for the mechanism | No disputed value activated: PD-1 (0.4/0.5), EC7 DA, cover and EN 1998-5 remain "pending decision" data. ADV-01 Rev 0.3 + A1 is a conditional reference only. |
| **D3.** Tolerance registry TOL-T01 to T11 with absolute floors (FD-04 §2) | FD-04 | **Yes** | FD-04 treated as sole authority (as proposed) |
| **D4.** Signed load-transfer math `F = ΣFi; M = Σ(Mi + ri × Fi)` on **in-memory** action records (P2-01 pure part) | FD-02 §5, FD-03 §3.3 | **Yes** | Fixture E02-T01 (Fz = −1500, My = 2720). **No** mapping from ETABS tables or reaction sign convention until P0-02. |
| **D5.** Rigid full and compression-only biaxial contact solver (ALG contact; FD-03 §4) | FD-03, FD-04 T04 | **Yes** | Fixtures V01, V07, E04-03 and the new exact reference (Qx = Qy = 600 → pmax = 470.211243 kPa, A = 8.683389 m², from the earlier advisor oracle). Not routed as final design. |
| **D6.** RSA covariance math (C = AρAᵀ, functional extremes) on synthetic modal matrices | FD-02 §8 | **Yes**, pure math | Fixture C05-11. **No** modal extraction, scaling or ETABS field assumptions (P0-06). |
| **D7.** Persistence schema and migrations (SQLite), snapshot and revision immutability (P1-01/02) | FD-02 §3 | **Yes** | No ETABS identifiers beyond those already recorded |
| **D8.** Traceability matrix SRS/ARC/ETD → code/tests (P1-03, A09) | FD-01–04 | **Yes** | Namespaces TOL- vs T-legacy kept distinct |
| **D9.** Report model and JSON/CSV exchange schema v1 (ARC-07/08) | FD-02 §13 | **Partly** | Schema and round-trip tests only; no engineering content |
| **D10.** RC resistance functions marked implementation-ready in ADV-01 Rev 0.3 (one-way shear, concentric punching search, flexure) | ADV-01 conditional, FD-05, CES | **Only with PM assignment** | Engineering scope: needs a PM issue and Claude Chat review; profile values stay flagged until PD decisions |
| **D11.** Live P0-01 completion (A–G, N1–N6) | Windows PC, licensed ETABS 22.5/22.7 | **No: BLOCKED** | Operator per runbook Rev B |
| **D12.** P0-02 to P0-07 (signed actions, sandbox, springs, slab design, modal, batch) | P0-01 checkpoint acceptance | **No** | Gate P0 |
| **D13.** Production runtime and bitness decision | P0-01-B live result | **No** | FD-02 §1 |
| **D14.** Read-only model fingerprint (F5 proposal) | PM acceptance, allowlist extension, live confirmation | **No** (proposal only) | — |

**Recommendation:** the PM assigns **D1, D3 and D4** first (pure, fully specified and fixture-backed), then D5 and D7. D2 can follow once the PM confirms how pending-decision values are represented.

## 6. Open items

1. Live execution on Windows remains the critical path for the P0 gate (operator and licence).
2. A ReFS volume would need the 128-bit `FILE_ID_INFO` in place of the 64-bit index (NTFS assumed; recorded in code).
3. Releasing COM references without closing ETABS is unverified at runtime (F3).
4. The process name `ETABS` and the six API members are unverified (allowlist document).
5. No PowerShell available here to syntax-check the inventory script.
