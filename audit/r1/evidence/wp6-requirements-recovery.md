# WP6: requirements recovery (FD01–FD05 Rev04)

## Search

- **Where:** the auditor's machine, searched by file name only (Desktop, Downloads, Documents), for `*FD0[1-5]*`, `*FD-0*`, `*Rev04*`, `*KSD-FD*`, `*Requirements*`, `*SRS*` and `*ADV-01*`.
- **Found:** only `KSD-FD-MDP-Rev01-Amendment-A1.docx`, which was already used. The other hits belong to unrelated projects (other KSD product lines and seismic or SSR deliverables) and were not opened.
- **Result:** **FD01–FD05 Rev04 are not recoverable in this environment.** AUD-R1-015 stands.

## Recovered requirement-ID index (from citations in code and docs at 9e8ecda)

The repository cites FD requirement IDs 185 times:

| Document | Citations |
|---|---|
| FD-01 | 18 |
| FD-02 | 19 |
| FD-03 | 57 |
| FD-04 | 35 |
| FD-05 | 56 |

The index below lists each recovered ID, its first citation, and the audit evidence that covers it. The meaning of each ID is inferred from the citing comment only; it is **not** the requirement text.

| ID | First citation (9e8ecda) | Inferred subject | Audit coverage |
|---|---|---|---|
| FD-01 SRS-03, FD-03 ETD-02/ETD-18 | `src/Ksd.Engineering/LoadTransfer.cs:182` | Load-transfer mathematics | Probe A1 (10/10), WP3-A (12/12) |
| FD-01 SRS-06 | `src/Ksd.Engineering/Geotechnical.cs:235` | Static SLS full contact | Reviewed (A5) |
| FD-01 SRS-12 | `src/Ksd.Domain/Calculations.cs:10` | Traceable intermediate values | Traces present in all probed records |
| FD-01 SRS-13 | `src/Ksd.Domain/Checks.cs:9` | Check status vocabulary | Reviewed |
| FD-01 SRS-15 | `src/Ksd.Domain/Completeness.cs:8` | R1 systems F01/F02 | Scope of this audit |
| FD-01 SRS-18 | `src/Ksd.Abstractions/Ports.cs:9` | Read-only source port | AUD-R1-003, -008 |
| FD-01 SRS-26/27, FD-04 C02-03 | `src/Ksd.Domain/Checks.cs:44` | Unrounded U = demand/resistance | Every probe row (U compared unrounded) |
| FD-02 ARC-03, ARC-11 | `src/Ksd.Abstractions/SourceContracts.cs:17`, `OperationResult.cs:6` | Source identity; typed results | I02 evidence review |
| FD-03 ETD-03/ETD-04 | `src/Ksd.Domain/CodeProfiles.cs:418`; `src/Ksd.Engineering/Geotechnical.cs:126` | GT01 bearing screen; geotechnical screening | Probe A3 / A5 |
| FD-03 ETD-05, E06 | `src/Ksd.Engineering/Detailing.cs:504` | Section actions from the ground pressure | Probe A3-RC03/RC04/RC12, A5 |
| FD-03 ETD-06 | `src/Ksd.Engineering/Detailing.cs:13` | Finite bar arrangement | Probe (bar counts), WP1 |
| FD-03 ETD-07 | `src/Ksd.Engineering/Detailing.cs:710` | Column compression for RC10 | Probe A3-RC10 |
| FD-03 ETD-08, E05 | `src/Ksd.Engineering/RcChecks.cs:391` | Concentric punching | Probe A4, WP1 (40/40); **AUD-R1-001** |
| FD-04 VVS-01/02, T-series | `src/Ksd.Abstractions/SourceContracts.cs:6`; `src/Ksd.Domain/Tolerances.cs:10` | Verdict vocabulary; tolerances | Reviewed |
| FD-05 GT01–GT03, AC01, RC02–RC13 | `src/Ksd.Domain/CodeProfiles.cs` check definitions | Check catalogue | Compliance matrix rows A4–A30 |

**Also cited, without an FD prefix:** ADV-01 algorithm IDs ALG-C10…C14, C20, C26, C27, C29, C30, C32, C34–C37. They are traced through ADV-01 Rev03, which is in the repository.

## Recommendation

- **Commit the FD requirement IDs:** add `docs/req/FD-ID-index.md` containing ID, title and revision (no copyrighted or confidential text needed). Then compliance can be traced to FD rather than inferred from code comments.
- **Close the citation gaps:** some IDs are cited in code but have no test that names them, for example SRS-06 and ETD-04.
