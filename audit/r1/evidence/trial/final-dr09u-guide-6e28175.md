# Walk-through of the trial guide without the window (DR-09)

Sample snapshot of the trial package, three supports.

## ETH-EC-2015-TEST-ONLY, G_k declared (1000 kN)

- Import without the acknowledgement: 1 message(s), refused: True. With it: 0 message(s), imported: F-1, F-2, F-3.
- Sizing of 3 footings: 2.4 s. Saved, reopened, 34 files exported (5 DOCX, 5 PDF, smallest PDF 75 KB). NOT FOR CONSTRUCTION in 5/5 DOCX. DOCX claiming CES confirmation: 0.

| Footing | Design | Verdict | FAIL | BLOCKED | NOT VERIFIED | PASS | Overhang/h |
|---|---|---|---|---|---|---|---|
| F-1 | 2800 × 2800 × 550, T14@100 / T16@100 | NotVerified final False |  |  | AC01-EQU AC01-UPL GT01-BEARING GT01-BEARING GT01-BEARING GT02-SLIDING GT03-SETTLEMENT RC02-COVER RC03-FLEXURE RC04-ONE RC06-PUNCHING RC07-PUNCHING RC09-INTERFACE RC10-LOCAL RC11-CRACK RC12-ANCHORAGE RC12-SPACING RC13-REINF |  | 2.18 |
| F-2 | 2700 × 2700 × 500, T16@100 / T16@100 | NotVerified final False |  |  | AC01-EQU AC01-UPL GT01-BEARING GT01-BEARING GT01-BEARING GT02-SLIDING GT03-SETTLEMENT RC02-COVER RC03-FLEXURE RC04-ONE RC06-PUNCHING RC07-PUNCHING RC09-INTERFACE RC10-LOCAL RC11-CRACK RC12-ANCHORAGE RC12-SPACING RC13-REINF |  | 2.30 |
| F-3 | 2500 × 2500 × 450, T16@100 / T16@100 | NotVerified final False |  |  | AC01-EQU AC01-UPL GT01-BEARING GT01-BEARING GT01-BEARING GT02-SLIDING GT03-SETTLEMENT RC02-COVER RC03-FLEXURE RC04-ONE RC06-PUNCHING RC07-PUNCHING RC09-INTERFACE RC10-LOCAL RC11-CRACK RC12-ANCHORAGE RC12-SPACING RC13-REINF |  | 2.33 |

## ETH-EC-2015-TEST-ONLY, G_k not declared

- Import without the acknowledgement: 1 message(s), refused: True. With it: 0 message(s), imported: F-1, F-2, F-3.
- Sizing of 3 footings: 0.6 s. Saved, reopened, 34 files exported (5 DOCX, 5 PDF, smallest PDF 75 KB). NOT FOR CONSTRUCTION in 5/5 DOCX. DOCX claiming CES confirmation: 0.

| Footing | Design | Verdict | FAIL | BLOCKED | NOT VERIFIED | PASS | Overhang/h |
|---|---|---|---|---|---|---|---|
| F-1 | 2800 × 2800 × 550, T14@100 / T16@100 | NotVerified final False |  |  | AC01-EQU AC01-UPL GT01-BEARING GT01-BEARING GT01-BEARING GT02-SLIDING GT03-SETTLEMENT RC02-COVER RC03-FLEXURE RC04-ONE RC06-PUNCHING RC07-PUNCHING RC09-INTERFACE RC10-LOCAL RC11-CRACK RC12-ANCHORAGE RC12-SPACING RC13-REINF |  | 2.18 |
| F-2 | 2700 × 2700 × 500, T16@100 / T16@100 | NotVerified final False |  |  | AC01-EQU AC01-UPL GT01-BEARING GT01-BEARING GT01-BEARING GT02-SLIDING GT03-SETTLEMENT RC02-COVER RC03-FLEXURE RC04-ONE RC06-PUNCHING RC07-PUNCHING RC09-INTERFACE RC10-LOCAL RC11-CRACK RC12-ANCHORAGE RC12-SPACING RC13-REINF |  | 2.30 |
| F-3 | 2500 × 2500 × 450, T16@100 / T16@100 | NotVerified final False |  |  | AC01-EQU AC01-UPL GT01-BEARING GT01-BEARING GT01-BEARING GT02-SLIDING GT03-SETTLEMENT RC02-COVER RC03-FLEXURE RC04-ONE RC06-PUNCHING RC07-PUNCHING RC09-INTERFACE RC10-LOCAL RC11-CRACK RC12-ANCHORAGE RC12-SPACING RC13-REINF |  | 2.33 |

## ETH-EC-2015, G_k declared (1000 kN)

- Import without the acknowledgement: 1 message(s), refused: True. With it: 0 message(s), imported: F-1, F-2, F-3.
- Sizing of 3 footings: 0.0 s. Saved, reopened, 7 files exported (2 DOCX, 2 PDF, smallest PDF 70 KB). NOT FOR CONSTRUCTION in 2/2 DOCX. DOCX claiming CES confirmation: 0.

| Footing | Design | Verdict | FAIL | BLOCKED | NOT VERIFIED | PASS | Overhang/h |
|---|---|---|---|---|---|---|---|
| F-1 | 0 × 0 × 0, T16@150 / T16@150 |  final  | - | - | - | - |  |
| F-2 | 0 × 0 × 0, T16@150 / T16@150 |  final  | - | - | - | - |  |
| F-3 | 0 × 0 × 0, T16@150 / T16@150 |  final  | - | - | - | - |  |
