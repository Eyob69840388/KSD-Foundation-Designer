# Batch 06 Report: Live ETABS Integration (R1)

Branch `dev/batch-06-etabs-integration`, branched from `d70ca64`. Not merged.
Accepted P0 infrastructure is reused: adapter, protected session, fake adapter, runbook and audits. Nothing was rebuilt.

No ETABS model is modified. Fixtures are disposable and operator-built.
B1 to B12 are registered only as policies; no gate is changed in this batch.

## 1. Implemented

| Requirement | Implementation |
|---|---|
| Model identification and analysis status | P0-01 identity gate (same physical file) and lock gate, reused. The import also refuses unlocked snapshots |
| Units and coordinate systems | Values are read in the present units (never changed). `SourceUnits` converts force_length names to kN and m; unknown names are BLOCKED. Global coordinates; joints with rotated or unknown local axes are BLOCKED. Footing plan rotation is supported |
| Support identification and wall grouping | `ReadSupports`: restrained joints only. F01 takes exactly one support. F02 takes an explicit group: every joint at one elevation, inside the declared wall footprint, no duplicates |
| Combination selection and classification | `ReadCombinations` with type. Only linear-additive combinations are imported (envelope, SRSS, abs and range are BLOCKED). The design situation and the permanent, surcharge and uplift factors are **engineer-confirmed** (`CombinationMapping` requires a confirmer). `SituationProposal` is advisory only. Unmapped combinations are listed as Excluded |
| Six-component concurrent reactions | `Results.JointReact` for the combinations the **operator** selected for output. KSD never touches output setup (audited). A missing row ("not selected or not analysed") or a multi-step row means that combination is BLOCKED, never guessed |
| Transfer to the foundation reference | Action on the foundation = −reaction (convention to be confirmed live), transferred to the base centroid on the founding plane (M′ = M + r × F) and rotated to footing axes. F02 uses the group resultant |
| Snapshot, provenance and source protection | `ReactionExtraction` runs the reads inside the P0-01 protected session: file SHA-256, metadata re-read and process identity. A snapshot is produced **only on PASS**. Deterministic JSON (`ksd.etabs-reactions/1`) with origin `live`/`stub`/`simulated`, model identity, file hashes and SHA-256 |
| Mapping to FootingPipeline | `ReactionImport.Map`: clones the footing template per combination into `FootingCombination`. `Complete = false` when any mapped combination is blocked, which must prevent a final PASS |
| Windows tool | `tools/Ksd.Etabs.Extract` (net48 x64). Exit codes 0, 1, 2, 3, 64 |

Code locations:
- `src/Ksd.Abstractions/ReactionContracts.cs`;
- `src/Ksd.Application/ReactionExtraction.cs`;
- `src/Ksd.Integration/ReactionImport.cs`: new project, which keeps `Ksd.Engineering` pure as required by the accepted dependency test;
- the adapter `EtabsSourceReader` (7 new read-only members, tagged `[UNVERIFIED-API]`);
- `FakeSourceReader` (scripted reactions).

Accepted code changes, all additive:
- `SourceProtectionCheck.Run(path, duringSession)` overload;
- extended audits (sub-member allowlist, no Setup or DatabaseTables, new tool included in the denylist scan, Integration project in the no-CSI check);
- extended compile-shape stub.

## 2. Results by evidence class

| Class | What | Result |
|---|---|---|
| **Simulated** | Snapshot objects built in tests: units (kN/m, N/mm, kN/cm, kip/ft), negation and transfer (Fx 50, Fz −2700, My 100 + 0.6·50), plan rotation, F02 group resultant (Mx −100), and all import gates | Pass |
| **Stub-based** | Fake adapter → protected extraction → JSON round trip → import → `FootingPipeline` (C04 SLS gross 2095/9 kPa). Gates: unlocked, read failure, unknown support, file changed during read (FAIL) | Pass |
| **Compile-shape** | API branch of the adapter and the extraction tool compiled against the assumed-shape stub (not the CSI API) | 0 errors (`evidence/batch-06/07-…`) |
| **Live ETABS** | Disposable F01/F02 fixtures | **NOT RUN.** No Windows/ETABS available. The evaluator test reports NOT RUN until snapshots are placed in `evidence/batch-06-live/` |

## 3. Build and tests

| Suite | Passed | Failed |
|---|---|---|
| Build (Release, `--no-incremental`, BLOCKED-stub adapter) | 0 warnings, 0 errors | – |
| Ksd.Core.Tests | 231 | 0 |
| Ksd.Persistence.Tests | 31 | 0 |
| Ksd.P0.Tests | 59 | 0 |
| **Total** | **321** | **0** |

There are 15 new tests (11 core, 4 P0). Evidence is in `evidence/batch-06/`.

## 4. Live validation plan
`docs/dev/Batch-06/RUNBOOK-ETABS-Reactions.md` covers:
- two disposable fixtures with closed-form expected base actions;
- the operator selecting output;
- the extraction;
- negative tests L1 to L5;
- the files to return.

Live acceptance criteria are B06-A to B06-D. The run also covers the still-open P0-01 live checkpoint.

## 5. Blockers
- **Live ETABS run:** needs the Windows operator. It confirms the 7 new API members (allowlist rows 8 to 14), the `JointReact` step type for linear combinations, the reaction sign convention and the output-selection menu path.
- **Combination factors:** the design situation and the permanent, surcharge and uplift factors per combination are engineer inputs (not read from ETABS combination definitions in R1).
- **Controlled CES documents:** required for verifying B1 to B12 (see the register §C).
