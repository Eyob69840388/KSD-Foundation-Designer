# Handover: KSD-FD-DEV (development role), after R1-T3j

For the next KSD-FD-DEV session. Written 2026-12-30, after T3j.

## 1. Read first, every session

1. `AGENTS.md`. It overrides everything else.
2. The PM log. Newest entry first; act only on what it instructs.
   - The plain `git fetch origin pm/log` may not update the tracking ref. Use:
     ```
     git fetch origin '+refs/heads/pm/log:refs/remotes/origin/pm/log' '+refs/heads/dev/r1-trial-1:refs/remotes/origin/dev/r1-trial-1'
     git show origin/pm/log:docs/pm/PM-LOG.md
     ```
3. The auditor's findings: `git show origin/audit/r1-independent-acceptance:audit/r1/02-Findings-Register.md`. Delta reviews are in `09-Delta-Reviews.md`, frozen CI-4 criteria in `13-CI4-Frozen-References.md`.

## 2. Roles and rules

**Roles:**
- PM: KSD-FD-PM.
- Product Owner: Eyob Dejene.
- Others: KSD-FD-AUDITOR and KSD-FD-TESTER.

**Commits:**
- Author `KSD-FD-DEV <ksd-fd-dev@noreply.invalid>`, from the repo-local git config.
- No AI names, no AI co-author trailers, no model identifiers.
- Message prefix `R1-T3x …`. The report goes in a second commit, "R1-T3x issue #8 report text (documents only)".

**Branch:** work only on `dev/r1-trial-1`. Push with `git push -u origin dev/r1-trial-1`, retrying with backoff.

**Never:**
- touch `audit/**`, `research/ev-04c-r02`, `pm/log`, `main` or the `evidence/*` branches (fast-forward onto them only when the PM says so);
- merge, rewrite history, or start Batch 11B;
- run or attach to ETABS from the cloud, or use the owner's PC unless the PM log says so;
- weaken tests or change tolerances;
- commit `.EDB` files, result files, CSI DLLs, secrets, CES PDFs or `ETABS.ini`.

**CSI members:** each one goes in `docs/dev/P0-01/ETABS-API-Allowlist.md`, is tagged `// [UNVERIFIED-API]` in code, and appears in the audit allowlists:
- `ArchitectureAuditTests`;
- the allowed list in `CI4_IsolatedCopyTests.The_copy_instance_uses_only_allowlisted_csi_members_each_tagged`.

**AGENTS.md exception (PM 20:10, T3g):**
- `OpenFile`, `ApplicationStart` and `ApplicationExit(false)` are allowed only in `src/Ksd.Infrastructure.Etabs/EtabsIsolatedCopySession.cs`, only on a **positively identified** KSD-started instance. Pinned by `T3f_AgentsExceptionTests`.
- An unidentified instance is released, never exited.

**Report:** each task ends with a report in `docs/reports/issue-8/<date>-dev-<task>.md`, whose text also goes into the final message. It contains:
- the code commit and the frozen range for the auditor (DR-nn);
- totals per test project against the previous totals;
- rows marked PASS/FAIL/BLOCKED/NOT RUN;
- every changed expected value, with its reason;
- what was not done.

Then STOP.

## 3. Build and test (cloud Linux)

```
dotnet build KSD.FoundationDesigner.sln            # use --no-incremental to see all warnings (4 old CS8602 in two test files)
dotnet test KSD.FoundationDesigner.sln --no-build   # about 8 to 10 minutes; Core is the slow one
```

**Stub-API check** of the code compiled only with `KSD_ETABS_API`. The stub is `tests/EtabsApiCompileShapeStub`, and must be extended when a CSI member is added:
```
dotnet build tests/EtabsApiCompileShapeStub -c Release
dotnet build tools/Ksd.Etabs.Extract -p:EtabsApiDll=$PWD/tests/EtabsApiCompileShapeStub/bin/Release/net48/ETABSv1.dll
dotnet build tools/Ksd.Etabs.Plugin  -p:EtabsApiDll=$PWD/tests/EtabsApiCompileShapeStub/bin/Release/net48/ETABSv1.dll
```

**After a stub build:** run `dotnet build KSD.FoundationDesigner.sln` again before testing, so that the normal (non-API) build is back in `bin`.

## 4. State at handover

**Branch tip:** `dev/r1-trial-1`:
- `ceb559f`: T3j code;
- then the T3j report and this handover.

**Tests:** 1086, 0 failed (Core 605, Persistence 31, P0 281, Presentation 122, Reporting 47).

**Delivered by this role:**

| Task | Code | Frozen range | Status (PM log) |
|---|---|---|---|
| CI-4 (option C, isolated copy, parallel/sequential) | `aba1466` | `c1430e2..aba1466` | accepted after T3g (DR-18) |
| T3e (EQU/UPL stabilising factors 0.9/0) | `a56a70d` | `58d0fe9..a56a70d` | accepted, AUD-R1-005 closed |
| T3f (AGENTS.md exception; seismic cap 1.0) | `40918a6` | `e33a17a..40918a6` | accepted (DR-17) |
| T3g (AUD-R1-034 positive identification; 035; 036; `--fixture` TEST-ONLY) | `435d054` | `0a143ae..435d054` | accepted (DR-18) |
| T3h (N6 ENV1; multi-row label; no-import summary; N8/B5) | `3dff331` | `8f0dfba..3dff331` | accepted (DR-20) |
| T3i (disabled Include box; B3; not-a-support message; TRIAL-GUIDE; AUD-R1-037; O-5) | `9ed58fd` | `6ca90c4..9ed58fd` | DR-21 pending or done; check the PM log |
| T3j (nonlinear refused; `.$et` → `.EDB`) | `ceb559f` | `28181a1..ceb559f` | DR-23 pending; native rows T1–T4 pending |

**Open audit items** (PM log 05:20 and later):
- 009 (LOW, native T-009 done; see DR-22);
- 013 (release gate);
- 019 (parameter evidence).

**Path to the R1 release (PM 05:20):**
1. Auditor Gate 1 (P01–P46 against CES).
2. PO approval of the check sets and profile values.
3. Batch 11B, DEV plus AUDITOR. Not before the PM says so.

## 5. Points for the PM that are still open

- `LoadCases.GetTypeOAPI` (T3j) is a new CSI member with an assumed 3-argument shape. Confirm it, and verify it natively (row T4).
- Ruling 2: whether ETABS opens the copied `.EDB` cleanly when the copied `.$et` lies beside it. Native rows T1/T2 will show it.
- Isolated-copy snapshots written before T3j are refused on import ("analysis type not determined"). The engineer imports again.
- The trial package `KSD-Trial-1` on the owner's PC was rebuilt from `0594c20`. It does not contain T3j.

## 6. Where things are

- **Isolated-copy extraction:** `src/Ksd.Application/IsolatedCopyExtraction.cs`.
- **CSI session:** `src/Ksd.Infrastructure.Etabs/EtabsIsolatedCopySession.cs`.
- **Contracts:** `src/Ksd.Abstractions/IsolatedCopyContracts.cs` and `ReactionContracts.cs`.
- **Import mapping and R1 refusals:** `src/Ksd.Integration/ReactionImport.cs`.
- **Import page logic:** `src/Ksd.Presentation/Import.cs`. WPF grid: `src/Ksd.App.Wpf/Views.cs`. Extract-tool launch: `src/Ksd.App.Wpf/App.cs` (`ExtractToolSource`).
- **Geotechnical EQU/UPL** (T3e/T3f): `src/Ksd.Engineering/Geotechnical.cs`.
- **Extract tool:** `tools/Ksd.Etabs.Extract/Program.cs`. Plug-in: `tools/Ksd.Etabs.Plugin/cPlugin.cs`.
- **Tests:**
  - `tests/Ksd.P0.Tests`: CI-4 fakes in `CI4_IsolatedCopyTests.cs`, frozen criteria in `CI4_FrozenCriteriaTests.cs`, and `T3f`/`T3g`/`T3i`/`T3j` files;
  - `tests/Ksd.Core.Tests`: `R1T3e`/`R1T3f`/`R1T3h`/`R1T3j`;
  - `tests/Ksd.Presentation.Tests`: `T3h`/`T3j`.
- **Native procedure:** `docs/dev/CI-4/NATIVE-TEST-CI4.md`. Trial guide: `docs/dev/Trial-1/TRIAL-GUIDE.md`.
