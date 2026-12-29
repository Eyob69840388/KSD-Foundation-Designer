# EV-04C-R02: Windows diagnostics evidence

- **Run:** 2026-12-29, 18:30 to 18:53 EAT, on the owner's Windows PC (one Windows user signed in), ETABS 22.7.0. All rows ran on this PC.
- **Branch:** `research/ev-04c-r02`; head tested `9e8ecda`; code under test `12f2c68` (no difference in `src`, `tools` or `tests`).
- **Procedure:** `docs/dev/EV-04/WINDOWS-DIAGNOSTIC-PROMPT-EV-04C-R02.md`, with the PM log entries of 2026-12-21 15:20 and 17:05, and 2026-12-29 18:20 (free memory limit 2.5 GB).
- **Copies:** each diagnostic used its own fresh disposable copy in its own ETABS instance. There were 0 ETABS processes between diagnostics, "No" was chosen at every save prompt, and Run was never pressed.
- Machine name, volume serial and user profile are redacted. No `.EDB`, results files or CSI DLLs are included.

## Results

| Row | Status | Observed |
|---|---|---|
| P1 template copy | PASS | 21 files, 451,029 bytes, copied in 39.6 ms; .EDB hash as expected |
| P2 master fixture | PASS | Same hash at start and end |
| P3 build against the real ETABSv1.dll | PASS | 0 warnings, 0 errors |
| P4 regression | PASS | 574 passed, 0 failed, 0 skipped (Core 345, P0 101, Presentation 67, Persistence 31, Reporting 30) |
| D0a open, wait 30 s, close | DONE | Save prompt appeared with no dialog opened and no KSD attached |
| D0b Show Tables only, no KSD | DONE | Cases 0 of 3, combos 0 of 3. Save prompt appeared |
| D1 `probe` | DONE | No change from the probe. JointReact rc 1 in both observations |
| D2 ULS1 on | DONE | JointReact rc 1, then rc 0 with one ULS1 row. Show Tables combos 0 of 3, then 1 of 3 (ULS1) |
| D3 ULS1 on, then off | DONE | Flag read back off, but JointReact still rc 0 with one ULS1 row, and Show Tables still 1 of 3 (ULS1) |
| D4 Dead off, then on | DONE | JointReact rc 1, rc 1, then rc 0 with one Dead row. Show Tables cases 0 of 3, then 1 of 3 (Dead) |
| D5b .EDB copied alone, `probe` | DONE (KSD verdict BLOCKED) | Model opened unlocked. KSD stopped at the lock gate, exit 2, so there are no observations |
| D6 extraction from an isolated copy | **PASS** | All criteria met; see below |

## Per diagnostic

The .EDB hash was `AA11735F…DA60` before and after every row, and after close. Every diagnostic showed the same save prompt: title "ETABS", text "B06-F01-EV04 has changed. Save current changes?" (Yes / No / Cancel).

| Row | Copy | Open | KSD run | Exit | Free memory before / at close / after (GB) |
|---|---|---|---|---|---|
| D0a | 23.8 ms | 15.92 s | none | – | 3.72 / 3.15 / 3.38 |
| D0b | 23.6 ms | 16.83 s | none | – | 3.37 / 2.89 / 3.36 |
| D1 | 21.7 ms | 13.89 s | 0.34 s | 0 | 3.33 / 2.79 / 3.26 |
| D2 | 21.4 ms | 13.72 s | 0.33 s | 0 | 3.26 / 2.78 / 3.26 |
| D3 | 22.7 ms | 13.78 s | 0.33 s | 0 | 3.23 / 2.77 / 3.28 |
| D4 | 21.8 ms | 13.85 s | 0.31 s | 0 | 3.28 / 2.80 / 3.26 |
| D5b | 6 ms (1 file) | 13.77 s | 0.23 s | 2 | 3.25 / 2.78 / 3.23 |
| D6 | 24.6 ms | 14.35 s | 0.35 s | 0 | 3.23 / 2.74 / 3.21 |

**Timing method:**
- Opening time runs from the ETABS process start until the title bar names the model, polled every 100 ms. The short time between the double-click and the process start is not included.
- KSD time is `Measure-Command` around the extractor.

### Observations D1 to D4 (from the evidence JSON)

In every observation, run status was 4 for Dead, Live, Modal and ~LLRF. The initial flags were always cases on, combos off.

| Row | Observation | Results.Setup flags | Display selection read (API) | JointReact |
|---|---|---|---|---|
| D1 | initial | cases on, combos off | cases rc 1, combos rc 1 | rc 1 |
| D1 | after probe | unchanged | cases rc 1, combos rc 1 | rc 1 |
| D2 | initial | cases on, combos off | cases rc 1, combos rc 1 | rc 1 |
| D2 | ULS1 on | ULS1 on | cases rc 1, combos rc 1 | rc 0, ULS1:1 |
| D3 | initial | cases on, combos off | cases rc 1, combos rc 1 | rc 1 |
| D3 | ULS1 on | ULS1 on | cases rc 1, combos rc 1 | rc 0, ULS1:1 |
| D3 | ULS1 off | same as initial | cases rc 1; no combos failure reported (list not printed) | rc 0, ULS1:1 |
| D4 | initial | cases on, combos off | cases rc 1, combos rc 1 | rc 1 |
| D4 | Dead off | Dead off | cases rc 1, combos rc 1 | rc 1 |
| D4 | Dead on | same as initial | no cases failure reported (list not printed); combos rc 1 | rc 0, Dead:1 |

Within each observation, the tool reads the display selection before it calls JointReact.

### D5b

- ETABS showed an open padlock, and the results commands in the Display menu were greyed out.
- Show Tables had no Analysis Results group and no load case or combo buttons, before and after the probe. No counts exist to record.
- KSD message: "Fixture is not locked (not analysed); the P0-01 gate requires a locked, analysed fixture. Lock state was recorded, not changed."

### D6

| Criterion | Result |
|---|---|
| Verdict PASS and snapshot written | Yes. Snapshot SHA-256 `67b9138433fff6cb1212167ed7406ea40956d7e4c4701f518e192de860a8f71f` |
| SLS1 raw | F1 −50 kN, F3 +1500 kN, M2 −150 kNm |
| ULS1 raw | F1 −75 kN, F3 +2100 kN, M2 −225 kNm |
| ULS1 at the founding centroid (row 3.3) | Matches Fx 75 kN, Fz −2100 kN, My 270 kNm within ±0.01 (`D6/row33-comparison.txt`) |
| Copy hash and lock state | Unchanged (locked = true in both reads) |
| Case run status | 4 for all four cases (`D6-run-status-probe/`) |

- Baseline JointReact in the untouched copy was rc 1.
- After the extraction, KSD reported its captured flags restored and read back. Show Tables then read cases 3 of 3 and combos 2 of 3 (SLS1, ULS1).
- The later probe read display cases [Dead, Live, Modal] and combos [ULS1, SLS1], and JointReact rc 0 with rows for Dead, Live, Modal, SLS1 and ULS1, although the combo flags were off.
- Timings: folder 451,029 bytes in 21 files; copy 24.6 ms; ETABS open 14.35 s; extraction 0.35 s.

## Hypotheses (not proven by these runs)

- **Hypothesis:** calling a `Set…SelectedForOutput(true)` adds the item to the display selection, and setting it to false does not remove it.
- **Hypothesis:** JointReact follows the display selection rather than the Results.Setup flags.
- **Hypothesis:** the results state needs the companion files next to the .EDB, which is why D5b opened unlocked.

## Deviations and unexpected items

- **Extra step in D6:** the `--select-combos` evidence does not record case run status, which the PASS criteria need. A read-only `probe` was run on the same copy after the extraction and the step 6 screenshots.
- **D0a and D0b** were opened with Explorer's default open action from background control. D1 to D6 used a double-click.
- **D3:** the load case dialog was still showing when the combo list was due, so Show Tables was opened a second time. It was cancelled with Escape and OK was not pressed.
- **D0a** has no screenshots, because the procedure forbids interaction.
- **Template source:** `.Y`, `.Y$$`, `.Y_` and `.Y_1` are dated 2026-12-10 20:06:19, after the I02 run (2026-12-08). The .EDB hash is as expected.

## Not done

- No reanalysis, no unlock, no save, no use of a real project model.
- No code, test or tolerance edits. No merge, no production activation, no Batch 11B.

## Hashes (SHA-256)

- Master `B06-F01.EDB`, start and end: `67DAA44F934441B3529016BAA45F1BACDE2014B25B19747E81AAC8A82CB4E59D`
- Template and every copy: `AA11735FC242B01EA42AF6559DA146A67E2D6A005D62F28973E78EE011D2DA60`
- Extractor: `4290E3EADEBBC056EA568CA78A6DB511519968E6AE8DEC06AD85DBB85A7F5A08`
