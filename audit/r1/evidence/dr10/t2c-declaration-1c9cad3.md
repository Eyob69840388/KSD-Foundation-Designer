# DR-10, T2c: declaration in the workspace, the file and the reports

- Off: `ThinnerFooting` absent from the file: True.
- Refused without name or reason: 6/6, nothing stored: True. Accepted with both: True.
- Stale after the declaration (F-1, F-2, F-3): True, False, False.

| Footing | Switch off | F-1 on | Off again |
|---|---|---|---|
| F-1 | 2800x2800x600 T14@100/T14@100, overhang/h 2.000, final PASS False, compliant badge False | 2800x2800x550 T14@100/T16@100, overhang/h 2.182, final PASS False, compliant badge False | 2800x2800x600 T14@100/T14@100, overhang/h 2.000, final PASS False, compliant badge False |
| F-2 | 2700x2700x600 T14@100/T14@100, overhang/h 1.917, final PASS False, compliant badge False | 2700x2700x600 T14@100/T14@100, overhang/h 1.917, final PASS False, compliant badge False | 2700x2700x600 T14@100/T14@100, overhang/h 1.917, final PASS False, compliant badge False |
| F-3 | 2500x2500x550 T16@150/T14@100, overhang/h 1.909, final PASS False, compliant badge False | 2500x2500x550 T16@150/T14@100, overhang/h 1.909, final PASS False, compliant badge False | 2500x2500x550 T16@150/T14@100, overhang/h 1.909, final PASS False, compliant badge False |

- Checks with the FEM note on F-1: GT01-BEARING-SLS NotVerified, GT01-BEARING-ULS NotVerified, GT01-BEARING-SEISMIC NotVerified, RC03-FLEXURE NotVerified, RC04-ONE-WAY-SHEAR NotVerified, RC06-PUNCHING-FOOTING NotVerified, RC12-ANCHORAGE NotVerified, RC11-CRACK-WIDTH NotVerified.
- Reloaded file identical: True; stale after reload: False. Input hash returns to its first value when turned off: True.
- Declaration kept in a version 1 / version 2 file: 0 / 0 (expected 0). Declaration without a reason in an edited file: off.
- Reports, switch on:
  - footing-F-1-1280eaf14703.docx: declaration title True, engineer True, reason True, FEM required True, NOT FOR CONSTRUCTION True
  - footing-F-2-06914c7c42a7.docx: declaration title False, engineer False, reason False, FEM required True, NOT FOR CONSTRUCTION True
  - footing-F-3-19efcee013ef.docx: declaration title False, engineer False, reason False, FEM required True, NOT FOR CONSTRUCTION True
  - project-summary.docx: declaration title True, engineer True, reason True, FEM required True, NOT FOR CONSTRUCTION True
  - quantity-schedule.docx: declaration title False, engineer False, reason False, FEM required False, NOT FOR CONSTRUCTION True
- Reports after turning it off and saving, revision not designed again:
  - footing-F-1-1280eaf14703.docx: declaration title True, engineer True, reason True, FEM required True, NOT FOR CONSTRUCTION True
  - footing-F-2-06914c7c42a7.docx: declaration title False, engineer False, reason False, FEM required True, NOT FOR CONSTRUCTION True
  - footing-F-3-19efcee013ef.docx: declaration title False, engineer False, reason False, FEM required True, NOT FOR CONSTRUCTION True
  - project-summary.docx: declaration title False, engineer False, reason False, FEM required False, NOT FOR CONSTRUCTION True
  - quantity-schedule.docx: declaration title False, engineer False, reason False, FEM required False, NOT FOR CONSTRUCTION True

## Any input changed and saved without a new design (allowable soil pressure 250 to 100 kPa)

- window: STALE - inputs changed, STALE - inputs changed, STALE - inputs changed; project summary: 'current' 3 times in the schedule, SUPERSEDED 0 times, STALE 0 times.
