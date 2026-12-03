# Batch 09 Runbook: Windows UI Verification

**Status:** NOT RUN. No Windows machine was available to the development agent. The WPF shell has only been compiled (on Linux, using the .NET Framework 4.8 reference assemblies). It has never been launched or rendered.

**Purpose:** confirm that the desktop shell runs on the ETABS test PC, and that every page shows the engine results the Linux UI-logic tests verify.

**Restrictions:**
- Use a disposable copy of an analysed model only. Never use a real or production model.
- Do not commit `.EDB` files, CSI binaries or secrets.
- The UI process never loads CSI assemblies. Live extraction runs the accepted Batch 06 tool `Ksd.Etabs.Extract.exe` as a separate, read-only process.

## 1. Prerequisites
- Windows 10/11 x64.
- .NET Framework 4.8.
- .NET 8 SDK (needed to build; it already includes the Windows Desktop targets).
- For step 5 only: ETABS on the test PC, prepared as described in `docs/dev/Batch-06/RUNBOOK-ETABS-Reactions.md`.

## 2. Build
```
git fetch origin dev/batch-09-ui && git checkout dev/batch-09-ui
dotnet build KSD.FoundationDesigner.sln -c Release
dotnet test tests/Ksd.Presentation.Tests -c Release     (expect 37 passed)
```
The executable is `src/Ksd.App.Wpf/bin/Release/net48/KsdFoundationDesigner.exe`.

## 3. Offline workflow (no ETABS needed)
The import step uses a snapshot file. Use the simulated fixture `docs/dev/Batch-09/sample-snapshot.json`, or the snapshot JSON from the Batch 06 live run if it exists.

| # | Action | Expected | Result |
|---|---|---|---|
| 1 | Start the exe | Window opens. The status bar shows "profile ETH-EC-2015 (controlled verification pending)" | |
| 2 | **Project setup:** enter name, f_ck, q_a = 250 (Gross), q_Rd = 400, tan δ = 0.4. Type "abc" in f_ck | The f_ck row shows "Number expected", and the value is not changed | |
| 3 | **Project setup:** review the code verification table | Pending parameters show "PENDING … (null): dependent checks BLOCKED". The summary is shown in red | |
| 4 | **Import:** load the snapshot file | Identity, units and protection text are filled in. The red R1 RSA restriction is visible. The RSA-X row cannot be included | |
| 5 | **Import:** select the supports and propose column footings. Include ULS1 and SLS1 and enter "Confirmed by". Enter 1.5 for the founding-plane distance. Click Validate, then Import | Before the inputs are complete, Validate lists every missing item. After Import, the Imported, Excluded (RSA-X) and Provenance lists are filled | |
| 6 | **Foundations:** filter, sort by Max N, tick "Missing input only", select all, bulk-apply locked h = 600, then clear the lock | Rows update. The missing-input text names GT03 settlement and the other missing items | |
| 7 | **Design:** click "Design all", then press Cancel during the run | The window stays responsive and the progress bar moves. After Cancel, the footings already sized keep their results | |
| 8 | **Design:** with the production profile | The status is BLOCKED or SEARCH INCOMPLETE. **No row may show VERIFIED FEASIBLE or "approved".** | |
| 9 | **Design:** select a row, enter 2600/2600/500 T16@150 and click Re-evaluate | The row shows source "manual (not optimized)" and an engine status | |
| 10 | **Project setup:** change f_ck, then go back to Design | Rows show "STALE - inputs changed", and the utilization columns are empty | |
| 11 | **Group:** click Recommend groups. Select a group, then try Split, Merge and Apply | The comparison and governing tables are filled. Applying a rejected group shows a message | |
| 12 | **Plan:** place two footings 2.5 m apart (Foundations bulk X) | The outline is red and an Overlap row appears. Clicking a footing selects it on the Foundations page | |
| 13 | **Review:** select a footing and a check, then a detail row | The checks show formal and computed status, unrounded U, a "What to do" text and the trace. Any calculated failure under BLOCKED is labelled "BLOCKED - CALCULATED FAIL" in red | |
| 14 | **Report:** preview | Shows "NOT A VERIFIED DESIGN - NOT FOR CONSTRUCTION" for any status other than VERIFIED FEASIBLE | |
| 15 | Save, close, reopen, and Save As over an existing file | Reopen shows identical statuses and utilizations, and the revision list is filled. Saving over an existing file is refused | |

## 4. Screenshots
Capture each page at 100 % scaling, `Win+Shift+S`, saved as `evidence/batch-09/windows/NN-<page>.png`. These screenshots are the only evidence that counts as "rendered".

## 5. Live extraction (optional, disposable model)
```
set KSD_EXTRACT_TOOL=<path>\Ksd.Etabs.Extract.exe
KsdFoundationDesigner.exe
```
On the **Import** page, click "Extract from ETABS (read-only)…" and select the disposable analysed copy. The tool writes protection evidence. The UI loads the snapshot only when the extraction verdict is PASS. Return the evidence directory as described in the Batch 06 runbook.

## 6. Return
Return the filled-in table, the screenshots, and any error dialogs (text). Mark each row PASS, FAIL or NOT RUN.
