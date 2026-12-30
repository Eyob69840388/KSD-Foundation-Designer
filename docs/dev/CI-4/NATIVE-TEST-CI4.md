# NATIVE-TEST-CI4: isolated-copy extraction on Windows with ETABS 22.7 (for KSD-FD-TESTER)

- **Scope:** the first live run of R1-CI4.
  - Option C: PO decision 2026-12-29 19:10, with the 19:20 addendum.
  - The parallel and sequential modes: the 19:30 entry, AUD-R1-033.
  - It covers the auditor's §7 criteria (`audit/r1/13-CI4-Frozen-References.md` at `7343bb6`).
  - It becomes part of NA-01 to NA-11; the PM assigns the numbers.
- **Who and where:** KSD-FD-TESTER, on the owner's PC only, once the PM schedules it. The PC rules of the PM log apply: 2026-12-21 17:05, and 2026-12-29 18:20 (free memory ≥ 2.5 GB before each step, except where this procedure records it on purpose).
- **Code under test:** `dev/r1-trial-1` at the CI-4 commit named in the DEV report (`docs/reports/issue-8/2026-12-29-dev-CI4.md`).
- **Before you start:** AGENTS.md now carries the exception for the copy instance (R1-T3f, PM log 2026-12-29 20:10, item 1). Run this procedure only when the PM schedules it (20:10 "Order", step 3).

## Rules for this run

- **Models:**
  - The **engineer model** is a fresh full copy (all 21 files) of the B06 fixture, opened by double-click.
  - It comes from a **separate template folder** that is never opened.
  - Never use a real project model.
- **ETABS prompts:** answer **No** to every save prompt, and never press Run (analysis).
- **ETABS instances:**
  - One engineer ETABS, opened by double-click. In the parallel mode, KSD starts the second instance itself.
  - There must be no other ETABS session.
  - Never end an ETABS process yourself, except closing the engineer's own ETABS in the sequential mode.
- **Memory:** record free physical memory (Task Manager > Performance > Memory > Available) before and after each step, and the lowest value while two instances run.
- **Never commit** `.EDB` files, result files or CSI DLLs.
- **Evidence:**
  - Put everything in `research/ev-04c-r02/CI4-native/` on a tester branch: the console outputs, `isolated-run-*.txt`, `isolated-reactions-*.json`, `live-*.txt`, the hash lists and the screenshots.
  - Hash lists: one line per file, with name, SHA-256, length and last-write time (UTC).

## P. Preparation

| Step | Action | Record |
|---|---|---|
| P0 | **ETABS settings backup (PM log 2026-12-30 19:20, ruling 3), before any ETABS session.** With ETABS closed, copy `ETABS.ini` and the plug-in list (the files the T-009 tester backed up; record their paths) to the evidence folder outside the repository. **At the end** of the session, with ETABS closed, compare both with the backup and restore any that changed | Paths, SHA-256 before and after; "restored" or "unchanged" for each. Never commit `ETABS.ini` |
| P1 | Build against the real API: `dotnet build tools/Ksd.Etabs.Extract -c Release -p:EtabsApiDll="C:\Program Files\Computers and Structures\ETABS 22\ETABSv1.dll"`, then the same for `tools/Ksd.Etabs.Plugin` and `src/Ksd.App.Wpf` | 0 errors; warnings listed |
| P2 | Run the tests: `dotnet test KSD.FoundationDesigner.sln -c Release` | Totals per project. They must equal the DEV report (§8: the same count, 0 failures) |
| P3 | Template: keep the B06 fixture folder (21 files, as in R02 `P1-template-files.txt`) in `C:\KSD-CI4\template\`. Never open it | Hash list T0 |
| P4 | For each run below, make a **fresh** full copy of the template in `C:\KSD-CI4\engineer-<run>\`. This is the engineer model of that run | Hash list H0 of that copy (it must equal T0) |
| P5 | Register the plug-in (Tools > Add/Show Plug-Ins) and set `KSD_EXTRACT_TOOL` to the built `Ksd.Etabs.Extract.exe`, as in the Batch 11A acceptance | Plug-in name and path |

## N. Parallel mode (the default)

Run it twice: runs A and B, each on its own engineer copy (§7.8, n = 2).

| Step | Action | PASS criterion |
|---|---|---|
| N0 | Open the engineer model by double-click. Wait 30 s. Open Show Tables, read the Analysis Results load-case and combination counts, then Cancel. Do **not** close ETABS. Record the ETABS PID (Task Manager > Details) and the free memory | Counts recorded; expected 0/3 cases and 0/3 combos (the D1 baseline, §7.2). Screenshot |
| N1 | Select point 1 only. Run the KSD plug-in | The KSD shell starts. A `%TEMP%\KSD\live-*.txt` file exists; attach it. It lists the model path, `locked true`, the units, 4 cases at status 4, one point `1` with coordinates, and no `error` line |
| N2 | In KSD: Import > Live extraction. With free memory ≥ 2.5 GB there is no mode question | Exit 0. While it runs, Task Manager shows **2** ETABS processes; afterwards **1** (§7.5). Record the lowest free memory during the run and the licence behaviour: any licence dialog or message, or none (§7.9). The copy PID in `isolated-run-*.txt` differs from the live PID. The import summary shows "Reactions read from a disposable copy", "Mode: parallel (parallel (default))", the original .EDB SHA-256, the timings, the folder size and the memory |
| N3 | Check the per-run folder | `%TEMP%\KSD\<run-id>\` does not exist after N2 (§7.5) |
| N4 | **The live display selection is unchanged.** Back in the engineer ETABS: Show Tables, read the counts, Cancel | Exactly as in N0, 0/3 and 0/3 (§7.3). Screenshot |
| N5 | **R02 probe on the engineer model, after the screenshots.** Run the R02 read-only `probe` (as in R02 D1) against the engineer ETABS. Use the **R02 extractor build**, not the CI-4 tool (AUD-R1-036): `Ksd.Etabs.Extract.exe` built from branch `research/ev-04c-r02` (commit `372ff6a`) with the real ETABS API, whose SHA-256 must equal `4290E3EADEBBC056EA568CA78A6DB511519968E6AE8DEC06AD85DBB85A7F5A08` (R02 README, "Hashes"). Check the hash with `Get-FileHash` first and record its path. Command as in the R02 prompt: `Ksd.Etabs.Extract --fixture <engineer .EDB> --out <evidence>\N5 --etabs-pid <live PID> --registered-sha256 <H0 hash of the .EDB> --diagnose "probe"`. The CI-4 tool refuses `--diagnose` (exit 64), and its `--fixture` mode is TEST-ONLY (T3g) | The D1 initial observation (§7.3): the output-selection flags show the cases on and the combinations off; the display-selection read gives rc 1; JointReact gives rc 1 |
| N6 | **Results match row 3.3.** Copy the snapshot `isolated-reactions-*.json` into the evidence folder and run `B6_EndToEndTests.Live_snapshots_match_fixture_equilibrium_when_present`, as in R02 D6 | SLS1 raw: F1 −50 kN, F3 +1500 kN, M2 −150 kNm. ULS1 raw: F1 −75 kN, F3 +2100 kN, M2 −225 kNm. At the founding centroid (§7.6): ULS1 Fx 75 kN, Fz −2100 kN, My 270 kNm; SLS1 Fx 50 kN, Fz −1500 kN, My 180 kNm (±0.01). ENV1 is refused as before |
| N7 | **Save prompt, recorded only.** Close the engineer ETABS with the window's close button | Record the prompt text, or that there was none. **This is not a PASS criterion** (§7.4: D0a shows the prompt on an untouched model). Answer **No** |
| N8 | Hash the engineer folder again. **Control (once per model, R1-T3h):** on a separate disposable copy, open the model in ETABS by double-click, wait, close it with **No** to saving, without the plug-in or KSD, and hash its folder before and after | **Amended (PM log 2026-12-30 00:10):** the SHA-256 content hash of every original file equals H0. A changed timestamp, and a file that ETABS itself adds (for example the `.ebk` backup written on opening), are acceptable **only** if the no-plugin control run shows the same change on the same file names. Any content change, or a timestamp change that the control does not show, is a FAIL. Record both lists. KSD's own SOURCE CHANGED check during the import is unaffected: it runs before ETABS closes |

## S. Sequential mode (the fallback)

One run, on its own engineer copy.

| Step | Action | PASS criterion |
|---|---|---|
| S0 | As N0 and N1: open the engineer model, read the counts, select point 1, run the plug-in | As N0 and N1 |
| S1 | Get KSD to offer the sequential mode, in one of two ways. (a) Free memory below 2.5 GB: KSD asks "…KSD recommends the sequential mode…"; answer **Yes**. (b) Or let the second instance fail (for example, no free licence seat): KSD asks "Import in the sequential mode instead?"; answer **Yes**. Record which way, and the question text | The question appears. Record the free memory and the licence state |
| S2 | KSD shows "Sequential mode: save your model in ETABS and close ETABS now…". Close the engineer ETABS yourself and answer **No** to saving | KSD does **not** close ETABS. It waits, then reads the copy in **one** ETABS instance. Exit 0. The summary shows "Mode: sequential (…chosen by the engineer)" |
| S3 | As N3, N6 and N8 | As N3, N6 and N8 |
| S4 | Reopen the engineer model by double-click; Show Tables, read the counts, Cancel | 0/3 and 0/3 |
| S5 | Time-out: start a sequential import and do **not** close ETABS | After 10 minutes: BLOCKED "…KSD never closes it". ETABS is still open. Nothing was copied (no `%TEMP%\KSD\<run-id>\`) |

## B. Negative runs (§7.7)

Each run uses a fresh engineer copy.

| Run | Set-up | Expected |
|---|---|---|
| B1 (a) | Engineer model = the `.EDB` alone, copied without its companion files. Open it, select point 1, run the plug-in, import | BLOCKED before anything is copied: "The live model is not locked … Save the model and re-run the analysis in ETABS first" (R3). Engineer folder hashes unchanged |
| B2 (b) | KSD's copy without its `.Y*` files. The cloud tests cover this with fakes. Natively, it needs the engineer's `.Y*` files renamed while their ETABS is open. Try it only if Windows allows the rename; otherwise mark it NOT RUN and say why | BLOCKED "The copy opened unlocked: not analysed …" (R1/R2). The copy closed without saving; the run folder is gone. Rename the files back; hashes equal H0 |
| B3 (c) | **Disposable engineer copy only.** In the engineer ETABS, **unlock the model first** (ETABS does not move a joint of a locked model; R1-T3i, PM log 2026-12-30 00:30). **Unlocking deletes the analysis result files from the disk at once, even without saving**: never do this on a model you want to keep. Then move point 1 by 10 mm (Edit > Move) **without saving**. Run the plug-in, import | **Expected: BLOCKED by R3** "The live model is not locked … Save the model and re-run the analysis in ETABS first". **Record the message**, and whether `live-*.txt` shows `locked false` and the **unsaved** coordinate. Close with **No** to saving. Then compare every engineer file with H0 and **record whether the unlock changed any file on disk** (name, old and new hash). A changed file is recorded, not a KSD failure, unless KSD wrote it |
| B4 | Select nothing; run the plug-in, import | BLOCKED "…select the support points…" |
| B5 | **Two restrained joints (R1-T3h, PM log 2026-12-30 00:10).** Point 2 of the B06 fixture is not a restrained joint, so B06 cannot be used. Select two joints that are both supports in a disposable model that has them. If no such model is available, mark B5 "covered by row L" (row L selects several real supports) and record that | PASS, with rows for both points. The summary lists 2 points. With the B06 fixture, points 1 and 2 give BLOCKED because point 2 is not a support: that is the expected result for that set-up, not a B5 PASS |

## T. R1-T3j re-test (PM log 2026-12-30 19:20)

Disposable copies only, after P0. Build at the T3j commit or later.

| Run | Set-up | Expected |
|---|---|---|
| T1 | **Save → import (ruling 2).** Fresh engineer copy (analysed, locked). Open it, select point 1, then **File > Save** with no other change. Run the plug-in, import | Record the `modelPath` in `live-*.txt` (expected `…\B06-F01-EV04.$et`). PASS, with the log line "The live session reports the temporary file B06-F01-EV04.$et (after File > Save); KSD uses the saved model …\B06-F01-EV04.EDB …". The values as in N6. The `.$et` is not opened: the copy instance shows the `.EDB` copy. If ETABS reports the model unlocked after the save, the expected result is BLOCKED by R3; record it |
| T2 | **Save → import, second run.** Repeat T1 on another fresh copy | As T1 |
| T3 | **Nonlinear refusal (ruling 1).** The T-009 9B set-up: a nonlinear static case `NLSTAT` (P-Delta, final state only) in combination `NLS1`, and `NLMULTI` (several states) in `NLM1`. Import | `NLS1` and `NLM1`: "Not importable: nonlinear results are outside R1", the Include box disabled, the reason as its tooltip. `isolated-run-*.txt` lists "Load case types: not linear (outside R1): NLMULTI (…), NLSTAT (…)". Record the type names ETABS gives. ULS1 and SLS1 still import with the N6 values |
| T4 | **New API members (UNVERIFIED).** From T1 to T3 | `LoadCases.GetTypeOAPI` and `RespCombo.GetCaseList` worked: no "type rc=…" or "could not be read" in the log; record the reported type names of every case |

## L. Larger model (§7.10, if available)

Use one model larger than 50 MB, as a disposable copy only. Run N0 to N3 and N8, in the parallel mode. Record the file count, the folder size, the copy, open, extraction and close times, and the lowest free memory.

## Results to return

| Step | PASS / FAIL / BLOCKED / NOT RUN | Evidence file | Note |
|---|---|---|---|
| P0 to P5; N0 to N8 (runs A and B); S0 to S5; B1 to B5; T1 to T4; L | | | |

Also return:
- licence behaviour and the lowest free memory for both modes (§7.9);
- the save-prompt record (N7), as information only;
- every time and size from the summaries.
