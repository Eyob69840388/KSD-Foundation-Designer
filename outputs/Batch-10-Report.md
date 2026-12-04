# Batch 10 Report: Engineering Calculation Reports (R1)

The work is on branch `dev/batch-10-reports`, created from `8d9d9f1`. It is not merged.

No ETABS model was touched, and no code parameter was activated. The samples use either the TEST-ONLY candidate profile (it is labelled as such in every report) or the unchanged production seed profile.

## 1. Architecture
| Layer | Project | Role |
|---|---|---|
| Stored engine record | `Ksd.Presentation/RevisionRecord.cs` | At save time, an immutable `ksd.revision-record` snapshot is stored for each revision. It holds the geometry, bars, load transfer, contact solution, quantities and design summary, in addition to the existing check results and traces |
| Report content | `src/Ksd.Reporting` (netstandard2.0) | `ReportBuilder` reads **stored data only**: the revision, `check_result` and its details and traces, the input snapshot, the stored code-profile text and the revision record. It produces a renderer-neutral `ReportDocument` (sections, banners, tables, calculation blocks, vector `Scene` figures), which serializes to JSON (`ksd.report/1`). No recalculation; this is enforced by the architecture audit |
| Rendering | `src/Ksd.Reporting.Documents` (netstandard2.0) | `PdfReport` (MigraDoc/PDFsharp, vector figures), `DocxReport` (Open XML SDK, PNG figures rasterized by Skia from the same scenes), `SceneRenderer` (PDF, PNG and SVG), `ReportExporter` and `ProjectReportSet` |
| UI | WPF shell | "Save As…" in the toolbar. On the Report page, "Export calculation reports (DOCX, PDF)…", which exports from the saved project only |

The content model is shared, so F03 to F06 and future Excel or exchange exports can reuse it without changes to the renderers.

## 2. Report types and contents
| Report | Contents |
|---|---|
| Individual footing | The 15 required sections. Every stored check is shown as a calculation: clause, method, acceptance and applicability (from the registry); every trace step (symbol, equation, numerical substitution from stored values, value, unit, source); demand against resistance; unrounded and rounded U; governing combination and location; formal and computed status; reason and action; unresolved and provisional parameters; and every evaluated combination and location. Checks that are not applicable or not evaluated are listed with their reason |
| Group | Group definition and material increase; individual and grouped quantities; governing member, combination and location for every check, with each member's own revision U alongside; member compliance; an appendix pointing to each member's individual report and revision; layout |
| Project summary | Latest revision of each foundation, status, maximum U and governing check, currency (current or superseded), layout, stored grouping |
| Quantity schedule | Footing marks (identical designs grouped), concrete and straight-bar steel per mark, totals, steel by bar diameter |

**Figures** are generated from the stored geometry and traces:
- plan with dimensions, support and bars;
- sections X-X and Y-Y with layer order, cover and d;
- soil pressure over the compression-contact polygon from the engine coefficients;
- RC04 critical sections and the RC06 governing perimeter;
- anchorage geometry;
- group and project layout.

A check that was not computed is never drawn. It appears as a red note instead (for example, eccentric RC06 on F4).

**Safeguards:**
- **Watermark:** PRELIMINARY — NOT FOR CONSTRUCTION, unless the design is verified *and* the revision is approved. A verified design that is not approved carries "VERIFIED — REVISION NOT APPROVED".
- **Banners:** BLOCKED, NOT VERIFIED, CALCULATED FAILURE (including failures under a formal BLOCKED status), UNSUPPORTED CONDITION, UNVERIFIED PARAMETERS, TEST-ONLY PROFILE, INCOMPLETE IMPORT, SEARCH INCOMPLETE, OPTIMALITY NOT ESTABLISHED, manual design, and legacy revision without a record.
- **Identification:** the profile hash, snapshot id and SHA-256, engine version, calculation revision, registry version and content hash (in the PDF and DOCX metadata).

## 3. Batch 09 PM findings
| Finding | Status |
|---|---|
| Save and Save As with immutable revisions | Done (SQLite `VACUUM INTO`). The original stays unchanged, an existing file is refused, and work continues in the copy |
| Historical reproducibility | Done. Reports read the stored record. Reopening compares the recalculation with the stored record exactly and lists any differences without replacing anything |
| Native ETABS plug-in launch | Allocated to Batch 11, with the expected mechanism recorded in queue Rev F. **Not verified** |
| Production-profile sizing (RR-2) | Allocated to Batch 11: a dependency preflight with an early Blocked result naming the parameters. No gate bypass |

## 4. Libraries (free, commercially permissible)
| Library | Version | Licence | Runtime |
|---|---|---|---|
| DocumentFormat.OpenXml | 3.1.0 | MIT | netstandard2.0, works on net48 x64 |
| PDFsharp-MigraDoc | 6.1.1 | MIT | netstandard2.0. Fonts come from the system through `IFontResolver` (Arial on Windows, DejaVu on Linux); no font is bundled |
| SkiaSharp (+ NativeAssets.Linux.NoDependencies) | 2.88.8 | MIT | Windows native assets for x64 come with the package; the Linux asset is used for CI |

## 5. Build and tests
| Suite | Passed | Failed |
|---|---|---|
| Build (Release, `--no-incremental`, 18 projects including the WPF shell) | 0 warnings, 0 errors | – |
| Ksd.Core.Tests | 274 | 0 |
| Ksd.Persistence.Tests | 31 | 0 |
| Ksd.P0.Tests (+1 reporting architecture audit) | 61 | 0 |
| Ksd.Presentation.Tests (+2 Save As and historical) | 39 | 0 |
| Ksd.Reporting.Tests (new) | 22 | 0 |
| **Total** | **427** | **0** |

The new tests cover:
- individual and group generation;
- exact report = stored = engine U;
- governing member and combination;
- clauses, equations, substitution and units;
- figure geometry against L/B, support, bar count, x_cr and a*;
- pressure figures from the stored contact solution;
- layout coordinates;
- underlying failures (production profile);
- watermarks and the TEST-ONLY banner;
- record approval of an unverified design;
- unsupported eccentric punching not drawn;
- DOCX and PDF validity (A4, header, watermark, PAGE/NUMPAGES fields, repeated headers, images);
- 60-combination long tables;
- historical integrity after redesign;
- a missing record;
- Save As;
- JSON round trip;
- the project export set.

Evidence is in `evidence/batch-10/`.

## 6. Rendering verification
| Check | Status |
|---|---|
| Generated-file verification (automated) | PDFs open in PDFsharp, with the expected pages and metadata. DOCX files open with the Open XML SDK and contain the expected parts |
| PDF text and pages (poppler) | Every page of the 7 samples carries the PRELIMINARY label (`09-rendering-checks.md`) |
| DOCX in LibreOffice | All 7 convert. Page counts differ from the PDFs because the layout engines differ |
| Agent visual inspection | Rasterized pages viewed by the AI agent; defects fixed (see the evidence note). **This is not inspection by a person** |
| Microsoft Word / Windows rendering | **NOT RUN.** The VML watermark and fields are standard Word constructs but have not been seen in Word |

## 7. Samples
`outputs/samples/batch-10/` contains, for each report, the `.pdf`, `.docx` and `.json` files, plus the SVG figures in `figures/`:

| Sample | What it shows |
|---|---|
| F1 | Group member |
| F4 | Moments: eccentric punching BLOCKED and not drawn |
| F5 | 60 combinations: long tables |
| P1 | Production profile: BLOCKED with calculated failures underneath |
| Group G01 | Group report |
| Project summary | Project-level summary |
| Quantity schedule | Quantities by mark |

## 8. Remaining blockers
- **Microsoft Word, Windows UI and live ETABS checks:** NOT RUN (RR-5 plus Word).
- **Controlled CES verification of P01 to P42:** without it, no production report can be anything other than PRELIMINARY.
- **Batch 11:** RR-1 (eccentric punching), RR-2 (production sizing preflight), the ETABS plug-in launcher, and CR-T1.
