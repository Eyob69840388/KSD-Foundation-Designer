# Batch 11A-C1: Windows native rerun (paste into the local "Footing tester" session)

You are working on the user's Windows PC in `C:\KSD-11A-work\repo`. This is a corrective rerun only.

**Rules.**
- Do not start Batch 11B. Do not merge into main.
- Use disposable ETABS models only (the B06 fixtures and the copies in `C:\etabs for checking`). Never save, unlock, modify, analyse or close a real project model.
- Never commit .EDB files, CSI DLLs or secrets. Do not copy ETABSv1.dll anywhere.
- Keep the original evidence in `C:\KSD-11A\` unchanged. Write all new evidence to `C:\KSD-11A\C1\`.
- Record PASS, FAIL or NOT RUN, with the reason, for each row. Do not assume that an ETABS action succeeded without evidence.

## Steps
1. `git fetch origin dev/batch-11a-c1` and `git checkout dev/batch-11a-c1`. Record the commit.
2. Delete any untracked copies of `ETABSv1.dll` / `CSiAPIv1.dll` in the repo and tool output folders (they were copied during Batch 11A). List what you deleted.
3. Build against the real DLL: `dotnet build KSD.FoundationDesigner.sln -c Release -p:EtabsApiDll="<ETABS 22 folder>\ETABSv1.dll"`, and the same for `tools\Ksd.Etabs.Plugin`. Save the log to `C1\01-build.txt`. Expect 0 errors and the "compiling against" lines.
4. Run the full regression: `dotnet test KSD.FoundationDesigner.sln -c Release`. Save it to `C1\02-tests.txt`. Expect **488 tests** (Core 299, Persistence 31, P0 67, Presentation 62, Reporting 29), all passing. The 7 Windows file-lock failures (F-1) must now pass. Report any failure verbatim.
5. **F-2 (DLL discovery).**
   - Check that no ETABSv1.dll sits next to `Ksd.Etabs.Extract.exe` or `Ksd.P0.Smoke.exe`.
   - Copy the tool output folder to `C:\KSD-11A\C1\toolrun\` (outside the ETABS folder) and run the smoke tool from there against a GUI-opened disposable fixture.
   - PASS when it attaches and the adapter description shows the resolved DLL path inside the ETABS install. Also try once with `KSD_ETABS_API_DIR` set.
6. **F-3 (attach).**
   - (a) Start ETABS 22.7 normally from the Start menu and open a disposable locked fixture. Run the smoke/extract tool without `--etabs-pid`. Record the attach method (GetObject or GetObjectProcess) and confirm that the model identity, lock state and file hash are unchanged.
   - (b) In ETABS, try `Tools > Active instance for API` and repeat (a). Record whether GetObject now succeeds.
   - (c) Start a second ETABS on another disposable copy and run without a PID. Expect a refusal that lists both PIDs. Then run with `--etabs-pid <PID>` and expect it to attach to the chosen one.
   - Close only the ETABS windows you opened, without saving.
7. **F-4.** In the WPF app (Project setup), enter −100 and then 0 for the allowable bearing pressure, q_Rd and f_ck. Expect "must be greater than zero" with the value unchanged. Take a screenshot.
8. **O-1.** Reproduce the original overlap case. Expect an overlap warning, including for an undesigned footing ("not designed: checked at the minimum possible outline"). Also capture the exact message shown when the manual re-evaluation of F3 failed (Results/Sizing page ManualMessage).
9. **Rows 7 and 11.** Start the WPF app with `$env:KSD_ALLOW_TEST_PROFILE="1"` and set Code profile = `ETH-EC-2015-TEST-ONLY`.
   - Row 7: sizing gives PRELIMINARY OPTIMUM, never VERIFIED.
   - Row 11: grouping recommends a group.
   - Export reports and check the PRELIMINARY watermark and the TEST-ONLY banner.
   - Without the variable, the profile must not be offered.
10. **UI items.**
    - U-1: the mouse wheel scrolls Project setup over the grid.
    - U-2: the RSA-X tick is disabled and a Note explains it.
    - U-3: the Refresh button / F5 rebuilds the page.
    - U-4: γ and support sizes are formatted.
    - Import times are labelled UTC.
    - O-2: copy ² and § from an exported PDF into Notepad.
    - O-3: the Report preview ends with the "Export source / WARNING" line.
11. Rerun affected rows 1.4, 2.x, 3.1/3.2 and 5.x if the plug-in changed (it did not), using the new build.
12. Copy sanitized evidence (logs, screenshots, snapshot JSONs, hashes; **no .EDB, no DLLs, no user paths beyond C:\KSD-11A**) to `evidence/batch-11a-c1/windows/`. Commit to `dev/batch-11a-c1` with the trailer below and push. Do not merge.
13. Post a concise summary on GitHub issue #8: row results, commit and evidence path.

Commit trailer:
```
Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01LVvDBb3nC6pqM8Gnu87YZa
```
Stop after step 13 and report back for PM review.
