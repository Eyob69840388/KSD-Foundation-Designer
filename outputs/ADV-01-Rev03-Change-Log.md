# ADV-01 Rev 0.3 — Change log

**From Rev 0.2 to Rev 0.3 · 1 December 2026 · Responds to `prompts/ENG-01-PM-Review.md`**
Branch `claude/setup` only; nothing merged into `main`. The controlled Rev 0.4 specifications are not modified.

| PM item | Change | Register location |
| --- | --- | --- |
| 1 | Split seismic: **ALG-C06** is now EN 1998-1 foundation capacity design, IR-P via the import path and VR for internal generation, and is no longer blocked by PD-4. **New ALG-C38** covers EN 1998-5 geotechnical verification and is PD-4. PD-4 is narrowed to EN 1998-5 / CES 160-5 and supplementary seismic standards. C26 seismic anchorage (EN 1998-1 §5.6) is decoupled from PD-4. | C06, C38, C26, §10.1 |
| 2 | **CES reconciliation.** The public catalogue confirms identification of CES 141/142/149/158/159/160:2015, and also lists CES 160-5:2023 (Part 5). An uncontrolled ES EN 1992-1-1:2015 copy shows §6.4.5(3) recommended 0.5 and no finalised National Annex. The "initial engineering report" was not found in either repository. **No verification status changed**; C02-01 remains BLOCKED. | §13, §0 |
| 3 | **Static ULS partial contact** is conditionally permitted per SRS-06: verified equilibrium, bearing, stability (EQU and sliding) and geotechnical requirements. Missing evidence gives NOT VERIFIED, not a policy block. There is no universal minimum contact percentage; an optional project limit is allowed as an override. OD-1 is closed. | C10, §10.2 |
| 4 | **F01/F02-first validation strategy**: phases A–D, metrics, acceptance rules, holdouts, calibrated multipliers and versioned domain records. | §12.1, §12.3–12.4, §12.6 |
| 5 | **Proposed early calibration track EC-1**, starting after P0-03/P0-04 PASS: 198 training and 52 holdout cases, about 750 runs, an estimated 6–19 h machine time to be measured in P0, plus dependencies and acceptance criteria. This needs PM approval. | §12.2, §12.5 |
| 6 | Mandatory FEM is explicitly **transitional**: it applies until a validated domain exists, and domains are versioned. F01–F06 wording updated. | C08, F01–F06 |
| 7 | The nine defects are now a **proposed correction register, CR-01 to CR-09**, with location, current text, correction, rationale and proposed owner. Nothing applied. | §11 |
| 8 | PD-1 to PD-4 preserved; every recommendation labelled. New **OD-9** bearing-check basis (average vs peak pressure), raised from C01 evidence. | §10 |
| 9 | Full readiness, verification and dependency review. **Implementation readiness** and **engineering verification status** are now separate fields, and a dependency map was added. Six inconsistencies corrected (C06, C26, C32 → IR-P, C34 FEM stage, C10, C22 → C24 dependency). | §2.2, §3, §14 |

**Counts.**

| | Algorithms | IR | IR-P | VR | PD |
| --- | --- | --- | --- | --- | --- |
| Rev 0.2 | 44 | 11 | 15 | 13 | 5 |
| Rev 0.3 | 45 | 10 | 17 | 13 | 5 |

The resolution log grows from 24 to 31 entries (#25–#31).

**Phase 0.** No change affects P0-01. EC-1 starts only after P0-03 and P0-04 pass, and it reuses the Phase 0 adapter without modifying it.

**Files.**
- `outputs/ADV-01-Governing-Algorithm-Register-Rev03.md` and `.docx` (new)
- `outputs/ADV-01-Rev03-Change-Log.md` (this file)
- `prompts/ENG-01-PM-Review.md` (assignment)
- Rev 0.1 and Rev 0.2 are retained for traceability.
