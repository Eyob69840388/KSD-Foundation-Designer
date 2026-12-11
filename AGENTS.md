# Agent instructions: KSD Foundation Designer

These are the standing rules for any coding agent (Codex, Claude or others) working in this repository. The current task state is in `docs/dev/HANDOFF-CODEX.md`; read it first.

## What this is

KSD Foundation Designer is a .NET solution (`KSD.FoundationDesigner.sln`) for designing RC pad footings to Ethiopian CES / Eurocode practice. It has:
- a WPF app;
- a read-only ETABS 22 integration (attach to a running ETABS, read supports, combinations and joint reactions);
- an ETABS plug-in launcher;
- calculation reports (DOCX/PDF).

The project is governed by a PM through GitHub issue **#8**. Every task is authorized there, reported there, and ends with "stop for PM review/decision".

## Hard rules (never break)

**Real models**
- Never save, unlock, modify, analyse or close the user's real ETABS project models.
- Use disposable copies only. Answer **No** to every ETABS save prompt.
- Never press Run (analysis) unless explicitly authorized.

**What must never be committed**
- Never commit `.EDB` or ETABS results files, CSI DLLs (`ETABSv1.dll` and others), secrets, or copyrighted CES PDFs.
- Do not redistribute proprietary CSI DLLs.

**Scope**
- No merge into `main`, no production activation of unresolved parameters, no Batch 11B, and no R1 scope expansion unless the PM authorizes it on issue #8.
- Do not weaken tests, tolerances or engineering gates. Do not bypass audits.
- If code text is unavailable or a requirement is ambiguous, record the blocker instead of guessing.

**Reporting**
- Distinguish **PASS / FAIL / BLOCKED / NOT RUN**.
- Keep observations separate from hypotheses, and do not state causes the evidence doesn't show.
- Do not put AI model identifiers in commits, code or docs.
- Commit only when the task says so. Work on the branch the task names (never `main`), and push with `git push -u origin <branch>`.

## Build and test

**Linux / CI** (no ETABS; compile-shape stub):
```
dotnet build KSD.FoundationDesigner.sln
dotnet test KSD.FoundationDesigner.sln
```

**Real-API build** (Windows with ETABS 22):
```
-p:EtabsApiDll="C:\Program Files\Computers and Structures\ETABS 22\ETABSv1.dll"
```

**Stub API build:** build `tests/EtabsApiCompileShapeStub`, then pass its `ETABSv1.dll` as `EtabsApiDll`.

**Current baseline** on `research/ev-04c-r02`: **574 passed, 0 failed, 0 skipped**.

| Project | Passed |
|---|---|
| Core | 345 |
| Persistence | 31 |
| P0 | 101 |
| Presentation | 67 |
| Reporting | 30 |

The count must never go down without PM approval.

## ETABS API discipline

- Every CSI member is listed in `docs/dev/P0-01/ETABS-API-Allowlist.md` and tagged `[UNVERIFIED-API]` in code until it is verified live.
- Static audits enforce this: `ArchitectureAuditTests`, `EtabsApiAllowlistAuditTests`, `OutputSelectionAuditTests` and `EV04C_R02_DiagnosticTests`.
- Adding a CSI member means updating the allowlist doc and the audits deliberately, and saying so in the report.
- `src/Ksd.Infrastructure.Etabs/EtabsSourceReader.cs` (the default read path) must never touch `Results.Setup` or `DatabaseTables`. The only gated site is `EtabsSourceReader.OutputSelection.cs`. It is TEST-ONLY, requires `KSD_ALLOW_OUTPUT_SELECTION_TRANSACTION=1`, and only works on a registered disposable `.EDB` path and SHA-256.
- Forbidden everywhere: `Save`, `SetModelIsLocked`, `RunAnalysis`, `Unlock`, `DeleteResults`, `SetRunCaseFlag`, `SetPresentUnits`, `OpenFile`, `ApplicationStart`/`Exit`, `DeselectAllCasesAndCombosForOutput`, display-selection setters, `SetTableForEditing*` and `ApplyEditedTables`.

## Reporting to issue #8

```
gh api repos/Eyob69840388/ksd-foundation-designer/issues/8/comments -F body=@<file>
```

A report includes:
- the branch and the commit tested;
- the evidence commit;
- test totals;
- a row table with PASS / FAIL / BLOCKED / NOT RUN;
- hashes;
- the evidence path;
- what was **not** done.

Then stop.
