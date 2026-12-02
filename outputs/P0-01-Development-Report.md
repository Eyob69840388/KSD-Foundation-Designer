# P0-01 development report: Environment and ownership

> **Superseded in part (1 December 2026):** PM review #4 found defects in the source-protection check as submitted at `9820064`. The corrections, the narrowed PASS claim and the new evidence are in `outputs/P0-01-Correction-Report.md` on branch `dev/p0-01-corrections`. This report is kept unchanged below for traceability; the original branch `dev/p0-01-environment-ownership` is preserved.


| | |
|---|---|
| Project | KSD Foundation Designer (ETABS V1) |
| Session | **P0-01**, Phase 0 technical feasibility (Master Development Plan Rev 0.1 §3) |
| Repository / branch | `Eyob69840388/KSD-Foundation-Designer`, branch `dev/p0-01-environment-ownership`, based on `claude/setup` @ `1ec59fa`. **Not merged**; awaiting approval. |
| Governing documents | Read from `Eyob69840388/ksd-foundation-docs.` (`main` @ `d798d4d`), which was left unchanged |
| Executed by | Claude Code (cloud Linux container), at the Project Manager's instruction |
| Baseline read | FD-01 to FD-05 Rev 0.4 and MDP Rev 0.1. SHA-256 of FD-01 to FD-05 matches the MDP §12 manifest. |
| Date | 1 December 2026 |
| Overall checkpoint status | **PARTIAL.** Environment-independent work is complete and tested. **All live ETABS items are BLOCKED** (no Windows PC or ETABS in this environment). |

## 1. Scope executed

P0-01 instruction (MDP §10):
1. Inventory the actual Windows toolchain and ETABS installations.
2. Identify compatible API references.
3. Build a minimal read-only adapter smoke test.
4. Prove source-model protection using a disposable analysed fixture.

No engineering calculations were implemented, and no model was touched.

This execution environment is a Linux (Ubuntu 24.04, x86_64) cloud container. It has **no Windows, no ETABS installation, no CSI API assemblies and no ETABS licence**. Following the instruction, I completed every environment-independent task and classified each live ETABS test as **BLOCKED**, with the next required action.

## 2. Deliverables (all new files; no existing document modified or removed)

| Path | Purpose |
|---|---|
| `KSD.FoundationDesigner.sln` | Solution |
| `src/Ksd.Abstractions` | Engineering-free contracts (netstandard2.0): `OperationResult<T>` (typed failure with diagnostic, scope, retryability, evidence and CSI return code; FD-02 §4), `ISourceReader`, `IFileFingerprinter`, `IProcessObserver`, `SourceIdentity`, `FileFingerprint`, `Verdict` |
| `src/Ksd.Application` | `SourceProtectionCheck` (P0-01 source-protection sequence) and `EvidenceJson` (deterministic, dependency-free evidence serialiser) |
| `src/Ksd.Infrastructure.Local` | SHA-256 fingerprinter (read-only, shared-access open) and process observer |
| `src/Ksd.Infrastructure.Fake` | Scriptable fake source reader and process observer (FD-04 T42 contract testing) |
| `src/Ksd.Infrastructure.Etabs` | Read-only ETABS adapter (net48 x64 default). Compiles against `ETABSv1.dll` only when `-p:EtabsApiDll=<path>` is supplied; otherwise compiles a stub that returns BLOCKED. |
| `tools/Ksd.P0.Smoke` | Live smoke console for the Windows test PC. Exit codes: 0 PASS, 1 FAIL, 2 BLOCKED, 64 usage. |
| `tests/Ksd.P0.Tests` | xUnit tests: protection-check scenarios, fingerprinting, forbidden-API static audit, core dependency audit |
| `scripts/P0-01-Inventory.ps1` | Read-only Windows inventory (toolchain, ETABS folders, API assemblies with version, bitness and SHA-256, .NET Framework release, ETABS processes, fixture hash) |
| `docs/dev/P0-01/RUNBOOK-Windows-Live.md` | Operator procedure and acceptance table for the live part |
| `evidence/P0-01/linux/` | Build and test logs from this session |
| `.gitignore`, `Directory.Build.props` | Exclude bin/obj, `.EDB` files and CSI binaries; shared build settings |

### Source-protection design

The check runs in this order:
1. Observe the ETABS processes.
2. SHA-256 the fixture.
3. **Attach** to the operator-started instance; never start one.
4. Identify the model: version, model path, lock (analysis) state, present units.
5. **Identity gate:** if the attached model is not the declared fixture, abort as BLOCKED with no further API calls.
6. Identify a second time.
7. Detach, releasing references only.
8. SHA-256 the fixture again.
9. Observe the processes again.

PASS requires all three:
- an identical file hash and length;
- identical protected state (path, lock, units, version);
- an identical ETABS process set.

The static audit test fails the build if code that talks to ETABS contains any mutating CSI call (`ApplicationStart/Exit`, `File.Save/OpenFile/NewBlank`, `InitializeNewModel`, `SetModelIsLocked`, `RunAnalysis`, `SetPresentUnits`, output-selection setters, and others).

## 3. Commands executed and results (Linux container)

See §7 for the exact commands, exit codes and test counts. Raw logs are in `evidence/P0-01/linux/`.

## 4. Test verdicts

| ID | Test | Verdict | Evidence / reason |
|---|---|---|---|
| P0-01-L1 | Solution restores and builds on Linux (core, application, local, fake, tests; ETABS adapter and smoke tool as stubs without `ETABSv1.dll`) | **PASS** | `03-build.txt`: 0 warnings, 0 errors, exit 0 |
| P0-01-L2 | Source-protection check contract tests with fake adapter: unchanged → PASS; file modified → FAIL; lock change → FAIL; units change → FAIL; wrong model → BLOCKED without second read; unsaved model → BLOCKED; attach failure → BLOCKED; API failure → BLOCKED with return code; process set change → FAIL; missing fixture → BLOCKED before attach | **PASS** (10/10) | `04-test.txt`, `P0-01-tests.trx` |
| P0-01-L3 | SHA-256 known vector; hashing a file held open for write by another handle; typed failure for a missing file | **PASS** (3/3) | `04-test.txt` |
| P0-01-L4 | Forbidden-API static audit (with planted-violation self-test) | **PASS** (2/2) | `04-test.txt` |
| P0-01-L5 | FD-04 T42 core dependency audit: no CSI or UI references in Abstractions and Application | **PASS** (4/4, including `OperationResult` contract) | `04-test.txt` |
| P0-01-A | Windows toolchain and ETABS inventory | **BLOCKED** | No Windows/ETABS. Next action: operator runs `scripts/P0-01-Inventory.ps1` (runbook §2). |
| P0-01-B | Build against installed `ETABSv1.dll` (net48 x64), plus the net8.0-windows result | **BLOCKED** | CSI assembly unavailable. Next action: runbook §3. |
| P0-01-C | Confirm every `[UNVERIFIED-API]` member against the installed CSI API documentation | **BLOCKED** | Next action: runbook §3, API name confirmation |
| P0-01-D | Live read-only attach and identify | **BLOCKED** | Next action: runbook §4 |
| P0-01-E | Fixture hash unchanged, protected state unchanged, process set unchanged (live) | **BLOCKED** | Next action: runbook §4 |
| P0-01-F | Live negative tests: wrong model and ETABS not running | **BLOCKED** | Next action: runbook §4, steps 6–7 |
| P0-01-G | Unit and architecture tests on Windows | **NOT RUN** | Next action: runbook §3 |

A passing Linux test proves the logic and the contracts. It does **not** prove ETABS behaviour. No live result is inferred from static inspection (MDP §10).

## 5. Findings, risks and open items

1. **ETABS API names are unverified (MDP: "do not invent API signatures").** The adapter uses only six CSI members, all isolated in `EtabsSourceReader.cs` and tagged `[UNVERIFIED-API]`:
   - `Helper.GetObject`
   - `cOAPI.SapModel`
   - `cSapModel.GetVersion`
   - `GetModelFilename`
   - `GetModelIsLocked`
   - `GetPresentUnits`

   They follow the publicly documented ETABS v1 OAPI naming, but this session could not compile them or run them. **Required action:** confirm or correct them in P0-01-C on the test PC before P0-02 starts.
2. **Runtime and bitness are not chosen** (FD-02 §1). The default is net48 x64. The runbook requires recording the net8.0-windows result as well. The decision belongs after the live spike.
3. **API registration.** If attach fails on the test PC, CSI's API registration utility may be needed. That is a machine-configuration change outside P0-01's read-only scope, so it needs Product Owner approval first.
4. **Lock state as the analysis indicator.** `GetModelIsLocked` is used as the "analysed" proxy. P0-02 must confirm that results are actually available, for example by reading a result table without changing output selections.
5. **Repository hygiene (unchanged, for the PM's information).** `main` contains superseded revisions and a duplicate `KSD-FD-01-Rev04-1.docx`. P0-01 did not modify or remove them. The repository is public, and making it private is recommended.
6. **Repository used.** Pushes to `ksd-foundation-docs.` were refused because the Claude GitHub App is not installed there. At the Product Owner's direction, the P0-01 work is therefore on a branch of the exchange repository `KSD-Foundation-Designer`. A copy of this report is also in `outputs/` so the Project Manager can read it directly. The governing documents were not duplicated.
7. **Smoke tool not executed on Linux.** `Ksd.P0.Smoke.exe` targets .NET Framework 4.8 on x64 and needs Windows. It was built (stub mode) but not run here: NOT RUN.

## 6. Next session recommendation

Run the live part of P0-01 on the Windows test PC using `docs/dev/P0-01/RUNBOOK-Windows-Live.md`. Commit its evidence under `evidence/P0-01/windows-<version>/`, then request the P0-01 checkpoint review. Start **P0-02 (signed actions)** only after P0-01-B/C/D/E pass for at least one ETABS version (MDP Gate P0).

## 7. Linux execution record

Environment: Ubuntu 24.04.5 LTS, x86_64 cloud container. The .NET SDK 8.0.134 was installed with `apt-get install dotnet-sdk-8.0` (Ubuntu package). Raw logs are in `evidence/P0-01/linux/`.

| # | Command (repository root) | Exit code | Result |
|---|---|---|---|
| 1 | `dotnet --info` | 0 | SDK 8.0.134, RID ubuntu.24.04-x64 (`01-dotnet-info.txt`) |
| 2 | `dotnet restore KSD.FoundationDesigner.sln` | 0 | All 7 projects restored from nuget.org. The first attempt failed (exit 1) on an invalid SemVer `0.0.1-p0.01`, corrected to `0.0.1-p0-01` (`02-restore.txt`). |
| 3 | `dotnet build KSD.FoundationDesigner.sln -c Release --no-restore` | 0 | Build succeeded, 0 warnings, 0 errors. The ETABS adapter reports "compiling BLOCKED stub (no ETABS API)". net48 reference assemblies came from the `Microsoft.NETFramework.ReferenceAssemblies` package (`03-build.txt`). An earlier attempt failed (exit 1) because the tests used an internal helper; fixed with `InternalsVisibleTo`. |
| 4 | `dotnet test tests/Ksd.P0.Tests -c Release --no-build` (TRX and console loggers) | 0 | 21 total, 21 passed, 0 failed (`04-test.txt`, `P0-01-tests.trx`) |

Produced binaries (not committed):
- `Ksd.Abstractions`, `Ksd.Application`, `Ksd.Infrastructure.Local` and `Ksd.Infrastructure.Fake` (netstandard2.0);
- `Ksd.Infrastructure.Etabs` (net48, BLOCKED stub);
- `Ksd.P0.Smoke.exe` (net48 x64, stub);
- `Ksd.P0.Tests` (net8.0).

## 8. Repository state

- New branch `dev/p0-01-environment-ownership` in `KSD-Foundation-Designer`, created from `claude/setup` @ `1ec59fa`. Existing files and commit history are preserved, and nothing was merged.
- `ksd-foundation-docs.` was not modified. A local branch of the same name exists only in the cloud session and was not pushed.
- Report copies: `docs/dev/P0-01/P0-01-Development-Report.md` (primary) and `outputs/P0-01-Development-Report.md` (for the Project Manager).
