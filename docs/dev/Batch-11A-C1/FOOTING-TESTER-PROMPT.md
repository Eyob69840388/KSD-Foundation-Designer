# Prompt for the local "Footing tester" session (Windows PC, C:\KSD-11A-work\repo)

Batch 11A-C1, Windows native acceptance (PM-authorized). Work in `C:\KSD-11A-work\repo`.

**Rules (non-negotiable).**
- Use disposable ETABS models only: the B06 fixtures, or copies in `C:\etabs for checking`. Never modify, unlock, analyse, save or close a real project model. Close only the ETABS windows you opened, without saving.
- Never commit .EDB files, CSI DLLs or secrets. Do not copy ETABSv1.dll anywhere.
- Keep `C:\KSD-11A\` (original evidence) unchanged. Write new evidence to `C:\KSD-11A\C1\`.
- Do not merge into main, start Batch 11B, activate unresolved CES parameters or expand scope.
- Do not weaken tests or bypass engineering gates.
- Ask the user only when a manual ETABS/Windows action is essential (opening ETABS, choosing "Active instance for API", WPF clicks). Give one short instruction at a time and wait for evidence. Never assume an action succeeded.
- Minimize AI usage: reuse `docs/dev/Batch-11A/OPERATOR-ACCEPTANCE-Windows.md` and the existing evidence.

**Steps.**
1. `git fetch origin dev/batch-11a-c1`, then `git checkout dev/batch-11a-c1` and `git pull`. Record the commit (it must be the latest on the branch, not f69265e).
2. Follow `docs/dev/Batch-11A-C1/WINDOWS-RERUN-HANDOFF.md` steps 2–13, together with the PM items below. Record PASS, FAIL or NOT RUN, with the reason, for each item.

**PM items.**
1. **Real API build and regression.** Build the solution and `tools\Ksd.Etabs.Plugin` with `-p:EtabsApiDll=<ETABS 22.7 folder>\ETABSv1.dll`; the log must show the "compiling against" lines and 0 errors. Run `dotnet test KSD.FoundationDesigner.sln -c Release`. Expect **488 tests, all passing**: the 473 original tests plus 15 added for these PM items (Core 299, Persistence 31, P0 67, Presentation 62, Reporting 29). Report any failure verbatim.
2. **DLL discovery.** Copy the extract/smoke tool output to `C:\KSD-11A\C1\toolrun\`, with no ETABSv1.dll there, and run from that folder. PASS when the adapter description shows the DLL resolved from the ETABS install. Repeat once with `KSD_ETABS_API_DIR` set.
3. **Attach.** ETABS 22.7 must be opened normally on a disposable locked fixture.
   - (a) Run without a PID. Record the attach method.
   - (b) Use Tools > Active instance for API and repeat; record whether GetObject succeeds.
   - (c) With two ETABS instances running, a run without a PID must be refused with a PID list.
   - (d) With `--etabs-pid <PID>`, the tool must attach to that one even when "Active instance for API" points at the other (explicit PID takes precedence). The attach line must say "identity verified (window title names the model)", and the snapshot's model path and hash must match the chosen fixture.
   - Confirm that the lock, units and file hash are unchanged and that there is no save prompt.
4. **Engine rejection.** Covered by the new tests `B11AC1_EngineInputTests` (Core) and `Item4_...` (Presentation). Confirm they pass on Windows. Also enter −100 and 0 in the WPF app: the message appears and the value is unchanged.
5. **Overlap after changes.** The `Item5_...` test must pass. In the WPF app, move or resize footings, open the Plan page, and confirm that an overlap appears and disappears without stale entries. Capture the F3 manual re-evaluate message (the original O-1 sub-issue).
6. **TEST-ONLY rows 7 and 11.** Start the WPF app with `$env:KSD_ALLOW_TEST_PROFILE="1"`, select `ETH-EC-2015-TEST-ONLY`, and use the B06 snapshots or `docs/dev/Batch-09/sample-snapshot.json`.
   - Row 7: sizing gives PRELIMINARY OPTIMUM.
   - Row 11: grouping recommends a group.
   - Exported reports carry the PRELIMINARY watermark and the TEST-ONLY banner.
   - Without the variable, the profile is not offered.
7. **Preview/export consistency.** The `B11AC1_PreviewExportConsistencyTests` test must pass. In the WPF app, save, then compare the preview line "Export source: saved revision X (matches this preview)" with the exported PDF's revision, dimensions and two utilizations (RC04, GT01). They must be equal. Then re-evaluate without saving: the preview warns, and an export after saving shows the new revision.
8. **Original snapshots.** Find the original `B06-reactions-*.json` and `B06-protection-*.json` files (search `C:\KSD-11A`, `D:\KSD-B06`, `C:\KSD-B06` and the old repo evidence folders).
   - Record each SHA-256 and the ULS1/SLS1 reactions per support.
   - Compare them with §1.1 of `docs/dev/Batch-11A-C1/ENGINEER-VERIFICATION-3.3-and-8.8.md`. In that section, record "confirmed from <file> SHA-256 <hash>", or list each discrepancy. Include the F02 MY value.
   - Copy sanitized JSONs to `evidence/batch-11a-c1/windows/`.
   - Leave the engineer sign-off boxes empty.
9. **Defects.** Fix any remaining defect within C1 scope with a regression test, rerun the affected tests, then rerun the full suite.

**Finish.**
- Commit sanitized evidence and any fixes to `dev/batch-11a-c1` (no .EDB, no DLLs), using this trailer:
  ```
  Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
  Claude-Session: https://claude.ai/code/session_01LVvDBb3nC6pqM8Gnu87YZa
  ```
  Push. Do not merge.
- Post a concise summary on GitHub issue #8.
- Return a short report:
  - results by PM item 1–9;
  - Windows build and test totals;
  - remaining defects and blockers;
  - engineer verification requirements;
  - branch, commit and evidence paths;
  - estimated AI usage.
- Then stop for PM review.
