# KSD Foundation Designer: Trial 1 guide

**For:** the Product Owner. **Branch:** `dev/r1-trial-1`.

> **NOT FOR CONSTRUCTION.** This trial shows how the program works. Do not use its results for a real design.
> Do not use your real ETABS models. Use a disposable copy.

## 1. What TEST-ONLY means

- The code values that are not confirmed yet get trial values in the profile `ETH-EC-2015-TEST-ONLY`. The CES wording is not confirmed.
- Results show as NOT VERIFIED or PRELIMINARY, and reports carry the NOT FOR CONSTRUCTION stamp. This is correct.
- With the normal profile `ETH-EC-2015`, the checks that need such a value show BLOCKED. This is also correct.

## 2. Start

The program is in the folder `KSD-Trial-1` on this PC, next to the repository folder. You do not have to install anything. ETABS is not needed.

1. Open PowerShell in the folder `KSD-Trial-1`.
2. Run this line:

```powershell
$env:KSD_ALLOW_TEST_PROFILE="1"; .\App\KsdFoundationDesigner.exe
```

If you start the program with a double click, it works, but the TEST-ONLY profile is not available.

## 3. Work through one example

**Project setup**

1. Set **Code profile** to `ETH-EC-2015-TEST-ONLY`.
2. Enter the soil values. Example: allowable bearing pressure 250 kPa (Gross), q_Rd 400 kPa, tan δ 0.4.
3. Enter the founding depth, for example 1.5 m.

**Design settings → Advanced engineering inputs**

4. Set **Support reactions include the stem weight** to True or False. This entry is mandatory. The stem is the concrete of the column between the top of the slab and the ground. False means that KSD adds its weight.
5. Enter the cover, exposure class, aggregate size, crack width limit, f_ctk,0.05 (for C30/37: 2.0 MPa) with its justification and provenance, and the joint roughness. If one is missing, the check that needs it says so.

**1 Import (the snapshot)**

6. Click **Load snapshot file…** and choose `sample-snapshot.json`. KSD reads this file only. It does not read ETABS.
7. In the support table, select the supports. Click **Propose column footings (F01)**.
8. In the combination table, tick `SLS1` and `ULS1`. Set the **Situation**. Enter your name in **Confirmed by**.
9. Set **SLS type** of `SLS1` to QuasiPermanent if it is one. The crack width check uses quasi-permanent combinations only.
10. `RSA-X` cannot be used. Enter your name in **Acknowledged by (engineer)** to confirm that the design does not need it. Without this, the import is refused.
11. Enter the distance from the support joint to the founding plane, for example 1.5 m.
12. Click **Validate**, then **Import into project**.

**Foundations (where G_k is entered)**

13. Select **one** foundation.
14. In the panel **Permanent part of the support force G_k**, enter G_k in kN and its source. Example: 1000 and "load take-down rev A". The source is required. Click **Declare G_k**.
    - G_k is the characteristic permanent force in the column. Do not multiply it by γ_G. Do not include the footing weight, or the stem weight that KSD adds.
    - The table shows G_k, N_var and N_min for each combination. The warning "N_var < 0" means uplift from variable loads, or a G_k that is too large. Check the value.
    - KSD cannot compare G_k with the ETABS model. If you leave it blank, the checks of the joint (RC09, RC10) stay open.
    - After a new import, enter G_k again.
15. Optional: the panel **Allow thinner footing (outside analytical domain)**. It is off by default, so sizing prefers footings with overhang/h ≤ 2.0.
    - To turn it on for the selected foundation, enter the engineer's name and a reason. Then click **Allow thinner footing**. Both entries are required.
    - Sizing may then choose a thinner footing for it. The checks that use the soil pressure stay NOT VERIFIED with the note "FEM required".
    - The declaration is saved in the project and printed in the reports. A group uses a thinner footing only when every member that needs it has the declaration.
    - After a new import, declare it again.

**2 Design, 4 Review, 5 Report**

16. Click **Design all**. Open **4 Review** to see each check, its value U and "What to do".
17. Save the project. Then click **Export calculation reports (DOCX, PDF)…** on the Report page.

## 4. A snapshot from your own ETABS model (optional)

Do this only with a **disposable copy** of an analysed model. This step was **not tested** with ETABS in this trial. Follow `docs/dev/Batch-06/RUNBOOK-ETABS-Reactions.md`, sections 3 and 4. The tool is `KSD-Trial-1\Extract\Ksd.Etabs.Extract.exe`. It is made to read only.

## Limitation in this version

**Property and boundary lines are not checked in this version; footings are centred under their columns.** If a footing must stay inside a property line, check that yourself. Boundary lines come in R2, together with combined (F04) and strap (F05) footings.

## 5. Messages you will see

| Message | Meaning |
|---|---|
| NOT VERIFIED | The value was calculated, but something is still open. The text says what |
| FEM required | The footing is too slender for the simple method (overhang/h > 2.0). Automatic sizing chooses such a footing only when no other one is possible in your limits, or when you allowed a thinner footing (step 15). Allow a larger thickness, or turn step 15 off |
| BLOCKED | A necessary value or method is missing |
| FAIL | The calculated value is more than the limit |
| STALE | You changed an input. Design again |
| STALE or SUPERSEDED in a report | The inputs changed after the stored design. The values in the report belong to the old inputs. Design again, save, and export again |

Old project files open, but their designs show STALE, and the new entries are empty.

## 6. Feedback checklist

| # | Question | Yes / No | Comment |
|---|---|---|---|
| 1 | Did the program start? | | |
| 2 | Were the steps of the import clear? | | |
| 3 | Was it clear how to acknowledge the unused combinations? | | |
| 4 | Did you find where to enter G_k? Was the text clear? | | |
| 5 | Was the stem weight question clear? | | |
| 6 | Did the messages tell you what to do next? | | |
| 7 | Was the design fast enough? | | |
| 8 | Are the footing sizes near what you expect? If not, send the example | | |
| 9 | Is the report easy to read? What is missing? | | |
| 10 | Did you see an error window? Send its text or a picture | | |
