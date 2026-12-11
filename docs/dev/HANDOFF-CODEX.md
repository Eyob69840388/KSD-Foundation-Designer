# Handoff to Codex: current state (2026-12-11)

This document was written by the previous agent (a Claude cloud session) when the work was handed over. Read `AGENTS.md` (repository root) first for the standing rules.

## 1. Where the work is

- **Repository:** `Eyob69840388/KSD-Foundation-Designer`, at https://github.com/Eyob69840388/KSD-Foundation-Designer.
- **Active branch:** `research/ev-04c-r02`. It contains:
  - `12f2c68`: the investigation and diagnostic code. **This is the code under test.**
  - `923cf6d`: the PM authorization and amendments added to the procedure (documentation only).
  - the handoff commit that adds `AGENTS.md` and this file (documentation only).
- **Branch lineage:** `dev/ev-04c-i01-rc04-method-b` (evidence `ded1072`) → `dev/ev-04c-i02-windows-corrections` (`08ef07e`, `c6c59d9`, evidence `e6725ee`) → `research/ev-04c-r02`.
- **Governance:** GitHub issue **#8**. The latest PM comments, in order:
  - I02 partial acceptance and R02 authorization: https://github.com/Eyob69840388/KSD-Foundation-Designer/issues/8#issuecomment-7589576356
  - R02 investigation results: https://github.com/Eyob69840388/KSD-Foundation-Designer/issues/8#issuecomment-7589927994
  - The PM then authorized the R02 Windows diagnostics, with amendments. The authorization was relayed by the user in chat and is recorded in the procedure file.
- **Nothing is merged into `main`.** There is no production activation, and Batch 11B is not started.

## 2. The task now open: EV-04C-R02 Windows diagnostics (AUTHORIZED, NOT YET RUN)

This needs **Windows with ETABS 22.7.0 and the disposable models**. It cannot run in a Linux or cloud sandbox. Run it with Codex on the user's Windows PC, or have the user run the steps.

**Procedure (controlled file):** `docs/dev/EV-04/WINDOWS-DIAGNOSTIC-PROMPT-EV-04C-R02.md`. Its "PM amendments" section takes precedence over the rest of the file.

**Order:**
1. P1: template copy of `C:\KSD-11A\EV04\etabs-disposable\` to `C:\KSD-11A\R02\template\`.
2. P2: master fixture hash, `C:\KSD-B06\fixture-master\B06-F01.EDB`, expected 67DAA44F…E59D.
3. P3: real-API build.
4. P4: regression, expecting 574 passed.
5. Diagnostics: D0a, D0b, D1, D2, D3, D4, D5b, D6.

**PM amendments (summary):**
1. D0a is a genuine no-interaction control: no dialogs and no screenshots.
2. D6 extracts SLS1 and ULS1 from a fresh full-folder copy without reanalysis. Expected raw values:
   - SLS1: F1 −50 kN, F3 +1500 kN, M2 −150 kNm.
   - ULS1: F1 −75 kN, F3 +2100 kN, M2 −225 kNm, which transfers to row 3.3 as Fx 75, Fz −2100, My 270.
3. Record the folder size, copy time, ETABS opening time and extraction time.
4. Every diagnostic starts from its own fresh copy in its own new ETABS instance, with 0 ETABS processes in between. Keep observations separate from hypotheses.

**Restrictions:**
- Disposable models only.
- No real-model changes, reanalysis, source-code corrections, production activation, merge or Batch 11B.

**Deliverables:**
- Sanitized evidence in `evidence/ev-04/r02-diagnostics/`, committed and pushed to `research/ev-04c-r02`.
- A report on issue #8. Then STOP for PM review.

**Risk of a duplicate run.** The same task was also queued in the local "Footing tester" Claude session (`session_01LVvDBcrcHJBnhoJXrFqwD8`), which was offline. Before you start, confirm with the user that it has not run, or check `git log origin/research/ev-04c-r02` for an evidence commit. Only one ETABS instance may be open at a time.

## 3. Background you need

### The problem (EV-04C-I02, evidence `e6725ee`, `evidence/ev-04/windows-i02/README.md`)

**F-EV04-2.** `Results.JointReact` returned rc 1 on an analysed disposable model. I02 added a TEST-ONLY controlled transaction:
- capture the Results.Setup output flags;
- select only the required combinations;
- read the reactions;
- restore the flags in `finally`;
- read the flags back.

**Outcome:**
- **R3 PASS (numerical):** ULS1 matches row 3.3.
- **R4 FAIL:** the read-back passed, but afterwards:
  - the ETABS Show Tables selection had changed from 0/3 cases and 0/3 combos to 3/3 and 2/3;
  - later reads succeeded where the first had failed;
  - ETABS asked to save on close (answered No).

  The .EDB hash never changed.

**F-EV04-1** (project-open state after rejecting a TEST-ONLY project) was fixed with validate-then-commit, and the PM has closed it.

### R02 investigation

The report is `docs/eng/EV-04/EV-04C-R02-Output-Selection-Investigation.md`.

**Findings and hypotheses:**
- **F1 (evidence):** the `Results.Setup.Get*SelectedForOutput` values did not describe the state JointReact used. The read-back is therefore not a valid restoration oracle.
- **F2 (evidence):** JointReact's rows always matched the Show Tables selection.
- **H1 (hypothesis):** reads follow the display selection, and Set(true) adds to it but Set(false) does not remove it.
- **H2 and H3:** alternatives; the evidence contradicts H3.
- **Enumeration:** the API lists 4 cases (including the hidden `~LLRF`), while the GUI shows 3.
- **Modified state:** the cause is not isolated. KSD cannot clear the flag, because Save is forbidden.

**Options:**
- A: complete restoration. Not achievable by construction.
- B: authorized session-only changes. TEST-ONLY on disposable copies only.
- **C: isolated disposable copy. This is the recommendation for real models.** It depends on D5b and D6 showing that results survive copying.

The R02 diagnostics test all of this.

### Code added in R02 (`12f2c68`)

| File | Change |
|---|---|
| `src/Ksd.Abstractions/OutputSelectionContracts.cs` | new `IOutputDisplayProbe` (read-only) |
| `src/Ksd.Application/OutputSelectionDiagnostic.cs` | new; step parser and observation runner. It restores nothing and produces no snapshot. |
| `src/Ksd.Application/OutputSelectionTransaction.cs` | wording corrections: injected failure, no causal claim, read-back scope |
| `src/Ksd.Application/ReactionExtraction.cs` | `ControlledOutputRequest.DiagnosticSteps` and `Diagnostic` |
| `src/Ksd.Infrastructure.Etabs/EtabsSourceReader.OutputSelection.cs` | the gated site; adds `DatabaseTables.GetLoadCasesSelectedForDisplay` and `GetLoadCombinationsSelectedForDisplay` ([UNVERIFIED-API]; assumed signatures, so the P3 build is the first check) |
| `src/Ksd.Infrastructure.Fake/FakeSourceReader.cs` | fake display probe |
| `tests/EtabsApiCompileShapeStub/AssumedShapes.cs` | `cDatabaseTables` added |
| `tools/Ksd.Etabs.Extract/Program.cs` | `--diagnose "probe;set:case|combo:NAME=on|off"` |
| `tests/Ksd.P0.Tests/EV04C_R02_DiagnosticTests.cs` | 15 new tests (the I02 tests were updated for the new wording) |

`--diagnose` uses the same gate as the transaction: `KSD_ALLOW_OUTPUT_SELECTION_TRANSACTION=1` plus `--registered-sha256` of the copy.

Register: `outputs/R1-Status-and-Task-Queue.md` (EV-04C rows). Allowlist: `docs/dev/P0-01/ETABS-API-Allowlist.md` (EV-04C-R02 addendum).

## 4. Secondary item: user wants to test the ETABS plug-in

- **Source:** `tools/Ksd.Etabs.Plugin/cPlugin.cs`. It is unchanged since Batch 11A. The procedure is in `docs/dev/Batch-11A/OPERATOR-ACCEPTANCE-Windows.md` §5.
- **What it is:** a thin launcher. It reads only the model file name, starts `KsdFoundationDesigner.exe --etabs-model "<path>"`, and calls `Finish`. **It has never been verified live.**
- **Build:**
  ```
  dotnet build tools\Ksd.Etabs.Plugin -c Release -p:EtabsApiDll="$api"
  dotnet build src\Ksd.App.Wpf -c Release -p:EtabsApiDll="$api"
  ```
- **Configure:** set `KSD_SHELL` to the path of the exe, or write that path on the first line of `Ksd.Etabs.Plugin.shell.txt` beside the DLL.
- **Load:** in ETABS, Tools > Add/Show Plug-Ins… with `KsdEtabsPlugin`, on a **disposable** model only.
- **Timing:** do this outside the R02 diagnostics window, because only one ETABS instance may be open at a time.

## 5. Known quirks

- A Stop hook in the cloud environment repeatedly claimed that `research/ev-04c-r02` had "no remote branch". This was false: it is pushed, so verify with `git ls-remote`.
- `gh` may be unavailable on the Windows PC. If so, prepare the comment as a file and ask the user to post it, or post it from a machine that has gh.
