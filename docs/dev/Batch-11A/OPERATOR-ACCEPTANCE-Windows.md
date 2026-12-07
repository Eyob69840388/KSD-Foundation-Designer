# Batch 11A: Coordinated Windows Operator Acceptance

**Who:** the Windows test operator, with an engineer for items 3 and 8. **Time:** about half a day, in one session.
**Status:** NOT RUN. Every item below is currently **NOT RUN**. Nothing in this procedure has been seen on Windows or in ETABS.

This procedure is the single acceptance session for R1. It does **not** repeat the earlier runbooks. Where a step says "per B06 §n" or "per B09 §n", carry out that section of:
- **B06:** `docs/dev/Batch-06/RUNBOOK-ETABS-Reactions.md` (live reaction extraction, which also closes the P0-01 live checkpoint: `docs/dev/P0-01/RUNBOOK-Windows-Live.md` §1 to §5);
- **B09:** `docs/dev/Batch-09/RUNBOOK-Windows-UI.md` (WPF UI workflow).

> **Safety rules (unchanged).**
> - Disposable fixtures only, in `D:\KSD-B06\`. Never point a KSD tool or the plug-in at a real project model.
> - KSD never starts, saves, analyses, unlocks or closes ETABS, and never changes units or the output selection. Only you do that, and only on the fixtures.
> - Record what you actually see. A step you cannot perform is **NOT RUN** with the reason; never PASS.

## 0. Preparation
- [ ] B06 §0 pre-flight checklist complete. ETABS version (Help > About): ________
- [ ] Branch `dev/batch-11a-integration` checked out; `dotnet --version` = 8.x.
- [ ] Microsoft Word installed (version: ________).
- [ ] `D:\KSD-11A\` created for evidence; return everything in it.

## 1. Real ETABS API build and attach
```powershell
cd <repo>
$api = "C:\Program Files\Computers and Structures\ETABS 22\ETABSv1.dll"   # use the path from the P0-01 inventory
dotnet build KSD.FoundationDesigner.sln -c Release -p:EtabsApiDll="$api" *> D:\KSD-11A\01-build.txt
dotnet build tools\Ksd.Etabs.Plugin -c Release -p:EtabsApiDll="$api" *>> D:\KSD-11A\01-build.txt
dotnet test KSD.FoundationDesigner.sln -c Release *> D:\KSD-11A\01-tests.txt
```
Then run the P0-01 attach smoke test (P0-01 runbook §3 to §5).

**Batch 11A-C1 additions.**
- `ETABSv1.dll` is never copied next to the tools. At start-up the tools find it in this order: `KSD_ETABS_API_DIR`, then the folder of each running `ETABS.exe`, then `C:\Program Files\Computers and Structures\ETABS 22*` (highest version first). Do not copy CSI DLLs anywhere.
- Attach: the API-registered instance first (`Tools > Active instance for API` in ETABS). Failing that, the tools attach to the only running ETABS by process ID. If several ETABS windows are running, they refuse and list them: pass `--etabs-pid <PID>`.
- The TEST-ONLY code profile (rows 7 and 11) is offered in the WPF shell only when started with `KSD_ALLOW_TEST_PROFILE=1`. Its reports are PRELIMINARY with a TEST-ONLY banner, and it never alters the production profile.
- The evidence directory is `C:\KSD-11A` (D: is a disc drive on the acceptance PC). Corrective evidence goes in `C:\KSD-11A\C1`.

| # | Expected | Result |
|---|---|---|
| 1.1 | Log shows `Ksd.Infrastructure.Etabs: compiling against <path>` and `Ksd.Etabs.Plugin: compiling cPlugin against <path>`; 0 errors | |
| 1.2 | Any compile error naming a CSI member (`PointObj`, `RespCombo`, `JointReact`, `cPluginContract`, `cPluginCallback`, `Finish`, `Info`, `Main`) is a **finding**: copy the full message, stop item 1 and item 5 | |
| 1.3 | All automated tests pass (record totals) | |
| 1.4 | P0-01 attach: version read, model locked, hash unchanged | |

## 2. Locked disposable model and read-only extraction
Per B06 §2 to §4 for `B06-F01.EDB` and `B06-F02.EDB` (create, analyse, lock, select output, extract).

| # | Expected | Result |
|---|---|---|
| 2.1 | Both extractions exit 0; snapshot and protection JSON written | |
| 2.2 | ETABS still open and locked; units and output selection unchanged; no save prompt; fixture hash unchanged after closing without saving | |
| 2.3 | B06 §5 negative tests L1 to L5 behave as stated | |

## 3. Reaction sign and force/moment transfer (engineer)
| # | Expected | Result |
|---|---|---|
| 3.1 | ETABS Base Reactions for ULS1 equal B06 §4 values (F01: FX −75, FZ +2100, MY −225; F02: FX −90, FZ +1215) | |
| 3.2 | Copy the snapshots to `evidence/batch-06-live/`; `dotnet test tests\Ksd.Core.Tests --filter Live_snapshots` passes (founding-plane actions per B06 §6 table) | |
| 3.3 | Engineer confirms the sign convention (reaction on structure → action on footing) in writing: name / date | |

## 4. WPF launch and interactions
Per B09 §2 and §3 rows 1 to 15, using the Batch 06 live snapshot from item 2 (or `docs/dev/Batch-09/sample-snapshot.json` if item 2 was not run; record which). Screenshots per B09 §4 into `D:\KSD-11A\windows\`.

| # | Expected | Result |
|---|---|---|
| 4.1 | B09 rows 1 to 15 as stated (attach the filled B09 table) | |
| 4.2 | Production profile sizing (B09 row 8) returns **BLOCKED** quickly, with a message beginning "Dependency preflight" naming P12 (GT01-ULS, GT02) and P10 (RC07); no row VERIFIED FEASIBLE | |
| 4.3 | Project setup shows the code tables P18, P22, P31, P32 with every row PENDING (no values) | |
| 4.4 | B09 §5 live extraction from the UI (KSD_EXTRACT_TOOL) loads the snapshot only on PASS | |

## 5. Native ETABS plug-in launch (NOT VERIFIED; first live attempt)
The plug-in `tools\Ksd.Etabs.Plugin\bin\Release\net48\KsdEtabsPlugin.dll` is a thin launcher. It reads only the model file name, starts `KsdFoundationDesigner.exe` as a separate process with `--etabs-model "<path>"`, and calls `Finish`. It reads no model data.

1. Tell the plug-in where the shell is: set the user environment variable `KSD_SHELL` to the full path of `src\Ksd.App.Wpf\bin\Release\net48\KsdFoundationDesigner.exe` (or write that path on the first line of `Ksd.Etabs.Plugin.shell.txt` beside the DLL). Restart ETABS after setting it.
2. Open the disposable `B06-F01.EDB` (locked). In ETABS use **Tools > Add/Show Plug-Ins…** (record the exact menu path you used). Add: plug-in name `KsdEtabsPlugin`, path to `KsdEtabsPlugin.dll`. Record exactly what the dialog asks for.
3. Run the plug-in from the Tools menu.

| # | Expected | Result |
|---|---|---|
| 5.1 | ETABS accepts the registration (record dialog fields and any message verbatim) | |
| 5.2 | Running it starts the KSD window; a message names the model path and says KSD does not read or change the model | |
| 5.3 | ETABS returns control at once (not frozen); model still locked; no save prompt; units unchanged | |
| 5.4 | Negative: clear `KSD_SHELL` and remove the .txt; run again → a warning "KSD shell not found…" and ETABS returns control | |
| 5.5 | Close ETABS without saving; fixture hash unchanged | |

## 6. Save, reopen and historical revision integrity
| # | Expected | Result |
|---|---|---|
| 6.1 | Save the project from item 4; close; reopen → identical statuses, utilizations and revision list (B09 row 15) | |
| 6.2 | Re-evaluate one footing with new dimensions; Save → a new revision; the earlier revision's report (export it before and after) is byte-identical in its content hash (PDF Keywords) | |
| 6.3 | Save As to a new name → copy opens with all revisions; Save As over an existing file is refused | |

## 7. DOCX in Microsoft Word compared with PDF
On the Report page use "Export calculation reports (DOCX, PDF)…" for the project, then open each pair.

| # | Expected | Result |
|---|---|---|
| 7.1 | Word opens every DOCX without a repair prompt | |
| 7.2 | Diagonal watermark "PRELIMINARY — NOT FOR CONSTRUCTION" on every page; header with project and revision; footer "Page X of Y" updates (press F9 if needed) | |
| 7.3 | Table headers repeat on page breaks (60-combination footing if present) | |
| 7.4 | Figures (plan, sections, pressure, perimeters) visible and legible; same figures as the PDF | |
| 7.5 | For two checks (RC04 and RC06) the equations, substituted values, units, U and governing combination are identical in DOCX and PDF | |
| 7.6 | Record page counts DOCX vs PDF (differences are expected; content must match) | |

## 8. Full F01/F02 workflow and negative tests (engineer)
Using the live snapshots (or the sample snapshot; record which), with the **TEST-ONLY** candidate profile for numerical review where your build offers it, otherwise the production profile.

| # | Expected | Result |
|---|---|---|
| 8.1 | F01 column footings: import → design → group → report; every report carries PRELIMINARY | |
| 8.2 | F02 wall footing: import (wall support grouping) → design → report | |
| 8.3 | F01 with moments: RC06 eccentric punching shown BLOCKED and not drawn | |
| 8.4 | F02 wall end margin below 2d, or localized loading declared: RC06 BLOCKED | |
| 8.5 | RC09 with a roughness category: production profile shows BLOCKED naming `P31[<category>]` and `P32[<category>]` | |
| 8.6 | RSA/envelope combination: cannot be imported (BLOCKED) | |
| 8.7 | Invalid input (text in f_ck, negative q_a): rejected with a message, value unchanged | |
| 8.8 | Engineer spot-checks one RC04 and one GT01 calculation in the report by hand: agreement (yes/no, notes) | |

## 9. Return
Return `D:\KSD-11A\` (logs, screenshots, B09 table, this sheet filled in) and the B06 evidence files. Mark every row **PASS**, **FAIL** or **NOT RUN** (with reason). Attach to the review issue; do not edit repository evidence yourself.

**Acceptance:** items 1 to 8 all PASS sets "Real API compile", "Windows visual" and "ETABS live" to PASS in the status matrix (`outputs/R1-Status-and-Task-Queue.md`). It does **not** make the engineering release READY: that also needs controlled CES verification of the pending code parameters.
