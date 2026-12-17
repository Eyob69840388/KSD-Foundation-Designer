# KSD-FD R1: remaining native ETABS acceptance requirements

**Status:**
- No native diagnostics were run in this audit, as instructed.
- The EV-04C-R02 diagnostics D0a–D6 are authorized by the PM but have not been run. The auditor assessed their adequacy in AUD-R1-009: they are adequate for diagnosis, but not sufficient for acceptance.

**Rules that apply to every row:**
- Disposable copies only.
- One ETABS instance at a time.
- Never press Run.
- Answer No to every save prompt.
- Hash before and after.
- Keep observations separate from hypotheses.

## Already evidenced (I01/I02, committed)

| Item | Result |
|---|---|
| Real-API build (ETABSv1.dll 22.7.0) | PASS |
| PID extraction, row 3.3 numerics | PASS (the auditor confirmed the transfer independently) |
| Gate refusals (variable unset; wrong hash) | PASS |
| Project rejection and recovery; production profile restrictions | PASS |
| Saved-file protection (SHA-256, lock state) | PASS |
| In-memory restoration | **FAIL** (R4) |

## Required before R1 release

| ID | Requirement | PASS criterion |
|---|---|---|
| NA-01 | R02 D0a–D5b as authorized | All DONE, with observations recorded. D1 and D3 each repeated on a second independent copy (n = 2). |
| NA-02 | R02 D6: option C feasibility | As in the PM amendment of 2026-12-10: SLS1 −50/1500/−150; ULS1 −75/2100/−225; the transfer gives 75/−2100/270; the hash and lock state are unchanged; run status 4. |
| NA-03 | Option C, **as implemented** (after CI-4) | The tool makes the copy, opens it in its own instance, extracts, closes unsaved and deletes the copy. The user's open session is not attached: its PID is never passed to `GetObjectProcess`. Its Show Tables selection and save-prompt state are unchanged, as shown by screenshots before and after. |
| NA-04 | Staleness | When the source .EDB is newer than its analysis results, or the user has unsaved edits, the tool discloses that the copy represents the **saved, analysed** model. Run status other than 4 gives BLOCKED. |
| NA-05 | Reaction completeness, multi-support | A disposable fixture with ≥ 4 supports, mixed restraints, and one support with rotated local axes. Rotated axes are refused (BLOCKED); all restrained supports are read; the row count equals supports × mapped combinations. |
| NA-06 | Combination types | Envelope, nonlinear (or multi-step) and response-spectrum combinations in the same fixture are each refused with the documented reason. Linear-additive combinations are imported. |
| NA-07 | Units | The same fixture read in kN-m and in N-mm present units gives identical imported actions within TOL-T02. Present units are not changed by KSD. |
| NA-08 | Single instance | With two ETABS processes running, attach without an operator-selected PID is refused. With a PID, the declared model identity (win32 file id) must match. |
| NA-09 | Release package audit | The release build contains no reachable `Set*SelectedForOutput`, `OpenFile`, `Save`, `RunAnalysis` or display setter. The architecture audit runs against the release artifacts. |
| NA-10 | Plug-in smoke | `tools/Ksd.Etabs.Plugin` loads in ETABS 22.7 on a disposable copy and reads without changing the hash. This is I02 R9, not yet run. |
| NA-11 | End-to-end | ETABS copy → import → F01 and F02 design → report. The imported actions equal the probe A1 values. The report lists any excluded combinations (AUD-R1-004). |

**Evidence:** sanitized evidence goes to `evidence/ev-04/` as in I02, with no .EDB files, results, CSI DLLs, machine names or volume serials. Commit the evidence JSON as `-text` (AUD-R1-010).
