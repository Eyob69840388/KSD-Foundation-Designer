# Engineering review — Batch 11A Windows / ETABS operator acceptance

**Reviewer:** Claude Chat (engineering advisor) · **Date:** 7 December 2026 · **For:** PM / independent QA (issue #8)
**Subject:** operator acceptance run of 4–7 December 2026 at commit `107ac7a` (`dev/batch-11a-integration`)
**Evidence:** the operator's results are copied unmodified from the test PC (`C:\KSD-11A`) into `evidence/batch-11a-windows/`, with `SHA256SUMS.txt`.

This review gives an engineering view only. It does not change code, it is not merged, and it does not approve release. **Engineering release remains NOT READY.**

---

## 1. Verdict (engineering view)

| Stream | Operator result | Engineering assessment |
| --- | --- | --- |
| Real ETABS API compile | PASS | Agree: PASS |
| Read-only extraction and source protection (1.4, 2.x, 4.4, 5.5) | PASS; all fixture hashes unchanged | Agree: PASS. Identity check, lock check and wrong-model abort all behaved as required |
| Reaction sign, units and transfer (3.1, 3.2) | PASS | **Independently confirmed** (§2). 3.3 still needs the engineer's written sign-off |
| Native plug-in (5.1–5.5) | PASS | Agree: PASS. The save prompt on close is ETABS behaviour (control run) |
| Windows UI and reports (4.x, 6.x, 7.x, 8.x) | Partial | Not acceptable for release until **E-1 to E-4** are closed (§3) |
| Controlled code verification | BLOCKED | Unchanged (C02-01) |

## 2. Independent check of item 3.1 and preparation for 3.3

The fixture definitions come from Batch 06 runbook §2. Signs follow ADV-01 ALG-C01/C03: the action on the footing is the negative of the reaction on the structure, and M_O = Σ[Mi + (ri − O) × Fi], with My = z·Fx − x·Fz.

| Fixture, ULS1 | Applied loads | Reaction on structure (expected) | ETABS GUI / API | Footing action at founding plane z = −0.6 m | KSD oracle |
| --- | --- | --- | --- | --- | --- |
| F01 (fixed base at the origin, load at z = 3 m) | Fz = −1.35·1000 − 1.5·500 = −2100 kN; Fx = 1.5·50 = +75 kN | FX = −75, FZ = +2100, MY = −(3·75) = −225 kNm | −75 / 2100 / −225 ✔ | Fx = +75, Fz = −2100, My = 225 + 0.6·75 = **270 kNm** | 75 / −2100 / 270 ✔ |
| F02 (wall; base joints at x = 0, 1.5, 3 m; top at z = 3 m) | Fz = 3 × (−1.35·300) = −1215 kN; Fx = 1.5·60 = +90 kN at x = 3, z = 3 | FX = −90, FZ = +1215; MY about the origin = −[(0 + 1.5 + 3)·405 + 3·90] = −2092.5 kNm | −90 / 1215 / −2092.5 ✔ | About the footing centroid (x = 1.5): the dead-load moments cancel, so My = (3 + 0.6)·90 = **324 kNm** | 90 / −1215 / 324 ✔ |

**Conclusion.** The reaction sign convention, units and transfer to the founding plane are consistent across the ETABS GUI, the ETABS API and the KSD import.

**Item 3.3** is an engineer sign-off, which I cannot give. The table above is offered as the worked basis for the responsible engineer to confirm by name and date.

## 3. Engineering findings requiring action before release

| ID | Source | Finding | Engineering consequence | Required action (proposed) | Priority |
| --- | --- | --- | --- | --- | --- |
| **E-1** | F-4 (8.7) | A negative allowable bearing pressure (−100 kPa) is accepted with no message. The engine's behaviour with it was not tested | With q_a < 0 a utilisation q/q_a becomes negative, which a "U ≤ 1" test reads as **PASS**: a silent false PASS on bearing | (a) UI rejects q_a ≤ 0. (b) **The engine independently BLOCKS** any check whose input is outside its physical domain, whatever the UI does. (c) An input-domain table for all geotechnical and material inputs: q_a > 0, ks > 0, γ > 0, μ > 0, fck within the profile range, cover > 0, and groundwater level within the plausible range. (d) A test that feeds q_a ≤ 0 straight to the engine and expects BLOCKED | **High (safety)** |
| **E-2** | O-1 (4.1 row 12) | Moving footing F-3 inside F-1's outline was not reported as an overlap; the manual Re-evaluate did not apply | Overlapping footings invalidate the isolated-footing assumptions (pressure bulbs, construction) and ALG-C35 / SRS-16 | Fix the overlap detection trigger after a geometry edit. The design must become INVALIDATED (C37) until re-evaluated. Add a regression test with exactly this case | **High** |
| **E-3** | O-3 | The report preview can show an older (sizing) result while the export uses the saved manual revision | The engineer may review one result and sign another | The preview and the export must be generated from the same revision ID and show it. Add a test that the preview revision hash equals the export revision hash | **High (report integrity)** |
| **E-4** | U-2 | The RSA-X tick reverts | If seismic selections do not persist, the combination set used for design can differ from what the engineer believes | Confirm whether the engine's selected combination set changes. Persist it, and print the exact set used in every report (already required by C04). Test the persistence | **Medium–High** (until shown to be display-only) |
| E-5 | F-3 | `GetObject` attaches only to API-started ETABS; GUI-started instances need `GetObjectProcess(pid)` | Engineers normally start ETABS from the GUI, so live extraction fails in normal use | Enumerate ETABS processes and attach by PID only after the identity check (declared disposable path and hash, locked, analysed), which 4.4 showed works as a safety barrier. Do not rely on "Active instance for API" until it is tested. Re-run 4.4 with a GUI-started instance | Medium |
| E-6 | — (note under F-1/O-2) | ETABS `GetVersion` returns versionNumber = 0 | The snapshot's provenance would not record the ETABS build reliably | Record the ETABS version from the program or DLL file version (22.7.0, ETABSv1.dll 2.10.0.0) in every snapshot | Medium (traceability) |
| E-7 | O-2 | The PDF text layer does not map ² and § | Copy, search and audit of units and clauses in the PDF are unreliable; the visual is fine | Embed fonts with a ToUnicode map, and add a text-extraction test | Low–Medium |
| E-8 | U-4 | Utilisations shown unformatted (e.g. 1.0380766269180934) | No engineering error; readability only | Display 3 decimals, compare unrounded (ADV-01 §2.4) | Low |

**Non-engineering defects** for the developer, listed for completeness:
- **F-1:** SQLite handles stay open after Dispose and after a failed open. This causes the 7 test failures (1.3) and can block Save As or deleting a project.
- **F-2:** ETABSv1.dll does not resolve at runtime.
- **U-1, U-3, U-5,** and the Import time shown without a UTC label.

## 4. Items confirmed correct against the register

These were checked against ADV-01 Rev 0.3 and Addendum A1:

- **Envelope and RSA:** ENV1 is refused as non-concurrent, and the RSA notice is shown (C04, C05; 2.3 L1, 8.6).
- **Wall ends (8.4):** wall-end margin 300 mm < 2d = 648 mm, so RC06 is BLOCKED (C23 VR).
- **Eccentric punching (8.3):** BLOCKED and not drawn (C23).
- **Unverified parameters:** every new coefficient stays PENDING, and the production preflight BLOCKS while naming P10/P12. This is consistent with C02-01 and DR-01 (4.2, 4.3).
- **Report record (6.2, 7.x):** the historical report content hash is unchanged after a new revision. The DOCX and the PDF carry identical RC04/RC06 values and the watermark on every page. The punching record (a* = 0.476 m, u = 4.99 m) is consistent with u = 2(cx + cy) + 2π·a* for a 0.5 × 0.5 m column.
- **Expected consequence, not a defect:** no feasible design (rows 7 and 11 not run, sizing BLOCKED) follows from the unverified profile.

## 5. Open items and recommendations

1. **3.3 and 8.8 (engineer).** §2 gives the worked basis for 3.3. For 8.8, a hand check of one RC04 and one GT01 calculation is still required, by the responsible engineer.
2. **Rows 7 and 11.** Provide a **TEST-ONLY profile in test builds only**, watermarked and refused by the production preflight, so that the recommendation path can be exercised on Windows. It must not be available in a production build.
3. **Re-run after fixes.** After E-1 to E-5 are fixed, re-run 1.3, 4.1 row 12, 4.4 (GUI-started instance), 8.7 and the preview/export check. All other items may keep their PASS evidence, provided the source-protection code is unchanged.
4. **Housekeeping on the test PC** (operator's note): the plug-in registration remains in ETABS, ETABSv1.dll copies sit in untracked bin folders, and `evidence/batch-06-live/` is untracked in the local clone. None of this affects the evidence.

**No owner decision is needed for these findings.** They are defects against already-approved requirements. The one engineer action is the 3.3 / 8.8 sign-off.
