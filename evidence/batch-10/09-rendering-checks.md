# Batch 10 rendering verification (generated-file checks; Linux)
Tools: pdfinfo/pdftotext (poppler), LibreOffice headless (DOCX -> PDF). Microsoft Word was NOT used.

| Report | PDF pages | pages with "NOT FOR CONSTRUCTION" text (header label; the diagonal watermark is drawn on every page in the same pass) | DOCX opened by LibreOffice -> pages |
|---|---|---|---|
| B10-footing-F1-group-member | 19 | 19 | 17 |
| B10-footing-F4-eccentric | 19 | 19 | 18 |
| B10-footing-F5-60-combinations | 44 | 44 | 41 |
| B10-footing-P1-production-profile | 19 | 19 | 16 |
| B10-group-G01 | 5 | 5 | 4 |
| B10-project-summary | 2 | 2 | 2 |
| B10-quantity-schedule | 1 | 1 | 1 |

Agent visual inspection (rasterized at 100 dpi, viewed by the AI agent, not by a person): PDF pages 1–12 of the F1 report, page 1 of the P1, group, summary and schedule reports; LibreOffice renders of the F1, P1 and group DOCX files. Observed: A4 layout, header/footer and page numbers, diagonal watermark, banners, repeated table headers, figures consistent with the stated geometry. Defects found and fixed before the final run: long unrounded values overflowing narrow cells, multi-revision report revision overflowing the footer, layout labels over supports, missing TEST-ONLY banner.
