# Batch 11A-C1: Corrective work, cloud part (status: awaiting Windows native rerun, then PM review)

Branch `dev/batch-11a-c1`, from 107ac7a. Not merged. Scope as authorized: no internal FEM, SAFE or mat foundations; R1 requirements unchanged; no tests weakened; no gates bypassed.

## Finding status
| Item | Root cause | Correction | Verified here (Linux) | Windows native |
|---|---|---|---|---|
| F-1 file locking | `ProjectRepository` opened SQLite with the default connection pooling, so `Dispose` left the file open. A failed open also leaked the handle. The Persistence tests already used `Pooling=False`, which is why they passed on Windows. | `Pooling=False` for project files; `KsdStore` clears the pool on dispose and disposes on a failed construction/migration. Test SHA helpers open with `FileShare.ReadWrite`. | 3 new lock tests fail before the fix and pass after (Linux `/proc/self/fd` detection) | Rerun the 7 failing tests: PENDING |
| F-2 DLL discovery | The tools needed ETABSv1.dll next to the exe. | `EtabsApiResolver` (`AssemblyResolve`) searches `KSD_ETABS_API_DIR`, then running ETABS.exe folders, then `ETABS 22*` installs. Main installs it before any CSI type is JIT-compiled. Private=false is kept; no CSI DLL is copied or redistributed. | Ordering unit tests; audit that Main installs the resolver first | Run from outside the ETABS folder: PENDING |
| F-3 attach to a GUI-started ETABS | `GetObject` only sees the API-registered instance. | Fallback `cHelper.GetObjectProcess(progId, pid)` (allowlist row 15) for an operator-given `--etabs-pid` or the only running ETABS. Several instances are refused with a PID list. The identity, lock, read-only and hash protections are unchanged. | Instance-choice tests; stub compile | Single, multiple and "Active instance for API" checks: PENDING |
| F-4 negative q_a | The engine blocked it, but the UI accepted it silently and listed it as "not entered". | Field rules (q_a, q_Rd, tan δ, f_ck > 0): rejected with a message and the value unchanged. MissingInputs reports "invalid", not "missing". | 7 tests | UI check: PENDING |
| O-1 missed overlap | `Coordinate()` skipped footings without a design. | Undesigned footings are checked at their minimum possible outline (support + projections + locks), and the message says "not designed". | 3 tests | UI check + capture the F3 manual re-evaluate message: PENDING |
| Item 6 TEST-ONLY profile | — | `ETH-EC-2015-TEST-ONLY`, offered only with `KSD_ALLOW_TEST_PROFILE=1`. Unresolved parameters take candidate values marked PublicObserved/"TEST ONLY", so they stay provisional: never VERIFIED, reports PRELIMINARY + TEST-ONLY banner. The production seed hash is unchanged. The duplicate unvalidated "Code profile" field was removed. | 6 tests (catalogue control, seed unchanged, stale on switch, row 7 PreliminaryOptimum, row 11 group, report banner/watermark) | Rows 7 and 11 in UI: PENDING |
| O-2 PDF ² / § | Figures and the watermark used PDFsharp's Automatic encoding, which writes WinAnsi runs as simple TrueType fonts without ToUnicode. | Unicode (Identity-H) for every PDF font: global default + explicit options. | New test: every font has ToUnicode (it failed 14/18 before) | Copy-paste check: PENDING |
| O-3 preview vs export | The preview shows the in-memory design; the export reads the latest saved revision. | The preview reloads and ends with the export source; a WARNING appears when the saved revision differs or there are unsaved changes. | 1 test | PENDING |
| U-1 mouse wheel | DataGrid swallows the wheel. | The wheel is forwarded to the parent when the grid is at its scroll limit. | compiles (WPF) | PENDING |
| U-2 RSA-X tick reverts | Intended R1 gate (envelopes are not concurrent) with a silent revert. | Gate kept; check box disabled for non-concurrent rows, with an explanatory Note and property change raised. | 1 test | PENDING |
| U-3 refresh | Pages are built only on navigation. | Refresh button + F5 rebuild the current page. Automatic rebuild on every change was **deferred** (it loses selection/focus; needs native UX testing). | compiles | PENDING |
| U-4 floats | γ factors and support sizes had no format. | Format `0.###`. Utilizations stay unrounded ("R") by requirement. | compiles | PENDING |
| Import time | Stored UTC (correct), but unlabelled. | Columns "Captured (UTC)" / "Imported (UTC)". | compiles | PENDING |
| U-5 re-export of an older revision | No UI for it. | **Deferred**: needs a revision picker. The library already supports it (`ReportBuilder.Footing(revisionId)`), and the operator used it. | — | — |

## Builds and regression (Linux, .NET 8)
- Solution build: 0 warnings, 0 errors, including the WPF shell (net48 targeting pack).
- Compile-shape **stub** builds of the adapter, the extract tool, the smoke tool and the plug-in: 0/0. This is not a real-API claim.
- Tests: **473/473 pass** (Core 289, Persistence 31, P0 66, Presentation 59, Reporting 28) = the 451 baseline + 22 new. Evidence: `evidence/batch-11a-c1/linux-regression.txt`, `stub-compile.txt`.

## Engineer verification
`docs/dev/Batch-11A-C1/ENGINEER-VERIFICATION-3.3-and-8.8.md` contains values, equations, substitutions, units, expected results and tolerances. The developer recomputation agrees with the engine. **Approval pending.** RC04 shows a calculated FAIL (U = 1.0217) for the checked 3000 × 3000 × 600 design. P07/P08 are TEST-ONLY candidates.

## Remaining blockers
1. Windows native rerun (`WINDOWS-RERUN-HANDOFF.md`): real-API build, 473-test Windows regression, F-2/F-3 live attach, UI rows.
2. Engineer sign-off for 3.3 and 8.8.
3. CES verification of unresolved production parameters (unchanged; outside C1).
4. Deferred: U-5 UI, automatic page refresh (U-3).

## Addendum: PM native-acceptance requirements (code-level part, cloud)
| PM item | Result here | Evidence |
|---|---|---|
| 3 PID precedence + source identity | With an explicit PID, GetObject is skipped (precedence). After an attach by PID, the selected process's window title must name the model reported by the API, otherwise the attach is refused ("Source identity mismatch") and nothing is read. Undecidable cases fall back to the existing fixture path/hash checks. | P0 test `Pid_attach_identity_...`; live check on Windows PENDING |
| 4 Engine-level rejection | The engine already BLOCKS q_a, q_Rd and tan δ ≤ 0 or non-finite. New tests cover −100, −0.001, 0, NaN and +∞ for all three, plus a workspace path that bypasses the UI (GT01 BLOCKED, never an optimum). | `B11AC1_EngineInputTests` (10), `Item4_...` (2) |
| 5 Overlap after changes | The plan recomputes coordination on every workspace change, so there is no cached coordination that could go stale. The test moves, moves back, resizes, resizes back and rotates: issues appear and clear without a manual refresh. | `Item5_...` |
| 7 Preview/export consistency | Proven at content level: the saved revision id, the dimensions and every check's formal/computed status and unrounded U are equal in the preview and the report. When the preview is ahead, the export provably stays on the saved revision (same content hash) and the difference is real. | `B11AC1_PreviewExportConsistencyTests` |

Linux regression after the addendum: **488/488** (Core 299, Persistence 31, P0 67, Presentation 62, Reporting 29), 0 warnings, and stub builds 0/0. The native items (1, 2, 3 live, 6, 7 UI, 8) are handed to the local session: `FOOTING-TESTER-PROMPT.md`.

## Windows native acceptance (f11cd59) and cloud review
Evidence: `evidence/batch-11a-c1/windows/README.md`. Environment: Windows 11, ETABS Ultimate 22.7.0, real ETABSv1.dll. Disposable fixture B06-F01 only; its hash was unchanged throughout. The user's own ETABS instances were never attached, clicked or closed.

| PM item | Result |
|---|---|
| 1 Real-API build + regression | **PASS**: 488/488 baseline, 491/491 after the PM9 fixes. Cloud rerun of f11cd59: 491/491; 0 warnings after cleanup. |
| 2 DLL discovery outside ETABS | **PASS**: no DLL in the tool folder; resolved from the ETABS 22 install, with and without `KSD_ETABS_API_DIR`. |
| 3 Attach | **PARTIAL**. PASS: refusal without a PID when 3 instances run; `--etabs-pid` attaches with "identity verified" and an unchanged hash, lock and units. NOT RUN: single instance without a PID, and "Active instance for API", because the user's own models were open. PID precedence holds by construction (an explicit PID skips GetObject). |
| 4 Engine rejection | **PASS**: engine tests + UI. |
| 5 Overlap after changes | **PASS**: move/resize appear and clear, no stale entries. F3 message captured. |
| 6 TEST-ONLY rows 7/11 | **PASS**: PRELIMINARY optimum, group accepted, watermark + banner, not offered without the variable. |
| 7 Preview/export | **PASS**: revision, dimensions and U are equal in the preview and the PDF, before and after a new save. |
| 8 Original snapshots | **DONE**: reactions committed unchanged; protection files redacted; SHA-256 recorded. Values match the engineer package §1.1. Sign-off pending. |
| 9 Defects | **3 fixed on Windows**: D1 SourceProtectionCheck honours `--etabs-pid` with several instances; D2 attach method recorded in the evidence; D3 U-2 Note always shown. Reviewed in the cloud: the protections are intact. |

**Open finding F-C1-1.** ETABS asked to save B06-F01 at close after an API-read-only session. The tester answered No and the .EDB hash is unchanged. The Batch 11A control run, which only opened and closed the fixture in ETABS, gave the same prompt, which points to ETABS behaviour rather than KSD. PM review.

**Minor observations (deferred):**
- the profile status block needs F5 to refresh;
- grouping history is not written by "Recommend";
- a Sel tick needs two clicks;
- the Validation column truncates messages;
- the identity reports `versionNumber: 0` (known E-6).
