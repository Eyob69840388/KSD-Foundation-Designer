# KSD Foundation Designer: Trial 1 guide

**For:** the Product Owner. **Branch:** `dev/r1-trial-1`. **Build:** code `435d054`, rebuilt 2026-12-29.

> **NOT FOR CONSTRUCTION.** This trial shows how the program works. Do not use its results for a real design.
> Do not use your real ETABS models. Use a disposable copy.

## 1. What TEST-ONLY means

- The code values that are not confirmed yet get trial values in the profile `ETH-EC-2015-TEST-ONLY`. The CES wording is not confirmed.
- Results show as NOT VERIFIED or PRELIMINARY, and reports carry the NOT FOR CONSTRUCTION stamp. This is correct.
- With the normal profile `ETH-EC-2015`, the checks that need such a value show BLOCKED. This is also correct.

## 2. Start

The program is in the folder `KSD-Trial-1` on this PC, next to the repository folder. You do not have to install anything. ETABS is needed only for section 4.

1. Open PowerShell in the folder `KSD-Trial-1`.
2. Run this line:

```powershell
$env:KSD_ALLOW_TEST_PROFILE="1"; .\App\KsdFoundationDesigner.exe
```

If you start the program with a double click, it works, but the TEST-ONLY profile is not available.

**Files from the older trial program:** this version can open them, but their designs show STALE. Design again. The older program cannot open files that this version saved. Keep a copy of an old project file before you open it here.

**Check the files (optional):** `SHA256SUMS.txt` in the folder lists the SHA-256 value of every file.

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
    - After a new import, see step 16.
15. Optional: the panel **Allow thinner footing (outside analytical domain)**. It is off by default, so sizing prefers footings with overhang/h ≤ 2.0.
    - To turn it on for the selected foundation, enter the engineer's name and a reason. Then click **Allow thinner footing**. Both entries are required.
    - Sizing may then choose a thinner footing for it. The checks that use the soil pressure stay NOT VERIFIED with the note "FEM required".
    - The declaration is saved in the project and printed in the reports. A group uses a thinner footing only when every member that needs it has the declaration.
    - After a new import, see step 16.
16. After a **new import** of a column footing whose support did not move, KSD keeps G_k and the thinner-footing declaration as "carried; confirm".
    - KSD does not use them until you enter your name and click **Confirm carried**. **Discard carried** removes them.
    - If the support or the founding level changed, nothing is carried. The import list gives the reason.

**2 Design, 4 Review, 5 Report**

17. Click **Design all**. Open **4 Review** to see each check, its value U and "What to do".
18. Save the project. Then click **Export calculation reports (DOCX, PDF)…** on the Report page.

## 4. Import from ETABS (optional)

> Use only a **disposable copy** of a model: copy the `.EDB` file **and all files with the same name beside it** to a new folder. Do not open your real project for this trial.

The plug-in only reads your open model. KSD copies the saved files, opens that copy in a second ETABS, reads the reactions, closes the copy without saving and deletes it.

**Tested on this PC on 2026-12-29** with ETABS 22.7: a small test model and a copy of a real-size model (125 MB, 60 combinations). The import took 15 to 22 seconds. The test used the same code, but not this package folder. The PM has not accepted the test yet.

**Once: add the plug-in to ETABS**

1. In ETABS, open **Tools > Add/Show Plug-Ins**.
2. Click **Browse** and choose `KSD-Trial-1\Plugin\KsdEtabsPlugin.dll`.
3. Click **Add**. The status must be OK. Click **OK**.

**Each time**

1. Close ETABS. Open PowerShell in the folder `KSD-Trial-1` and run this line. It starts ETABS with the setting that the import needs. The setting is not stored on the PC.

```powershell
$env:KSD_EXTRACT_TOOL="$PWD\Extract\Ksd.Etabs.Extract.exe"; Start-Process "C:\Program Files\Computers and Structures\ETABS 22\ETABS.exe"
```

   Do **not** add `KSD_ALLOW_TEST_PROFILE` to this line. It is for the program of section 2 only. The KSD started from ETABS therefore has no TEST-ONLY profile: use it to import and save the project, then open the saved project in the program started as in section 2 to design it.

2. Open the disposable copy. It must be **analysed, saved and locked**, and **every load case must be finished**. You can import right after **File > Save**: ETABS then reports a temporary `.$et` file, and KSD reads the saved `.EDB` beside it. If the `.EDB` is missing or older, KSD asks you to save the model as `.EDB` and run the analysis.
3. Select the support joints only. A joint that is not a support stops the import.
4. Click **Tools > myKsdEtabsPlugin**. KSD starts.
5. In KSD, open **1 Import** and click **Extract from ETABS (read-only)…**.
6. If less than 2.5 GB of memory is free, KSD asks which mode to use:
   - **Yes = sequential.** KSD asks you to save and close ETABS. It waits up to 10 minutes and never closes ETABS itself. Open your model again afterwards.
   - **No = parallel.** A second ETABS opens beside yours for some seconds. Do not touch it.
   - **If a licence window or licence message appears** for the second ETABS: cancel it and do not change any licence. KSD then reports that the second ETABS could not start and offers the sequential mode: choose **Yes = sequential**.
7. Save the project (**File > Save**). Close this KSD, start the program as in section 2, open the saved project and continue with step 7 of section 3.

**Good to know**

- **Do not unlock a model that you want to keep.** ETABS deletes the result files at once, also when you do not save.
- ETABS asks "Save current changes?" when you close, even when nothing changed. For a disposable copy, answer **No**.
- A combination with two result rows per support (Max and Min, usual with wind and earthquake) shows "Not importable: 2 rows per support (R1 allows one)". Its Include box is disabled; point at the box to see why.
- R1 imports results of **linear** analyses only. A combination that contains a nonlinear case (nonlinear static, P-Delta as a nonlinear case, staged construction, nonlinear time history) shows "Not importable: nonlinear results are outside R1", also when it has only its final state.
- If an import is BLOCKED, the red text starts with "No reactions imported:" and the reason.

## Limitation in this version

**Property and boundary lines are not checked in this version; footings are centred under their columns.** If a footing must stay inside a property line, check that yourself. Boundary lines come in R2, together with combined (F04) and strap (F05) footings.

## 5. Messages you will see

| Message | Meaning |
|---|---|
| NOT VERIFIED | The value was calculated, but something is still open. The text says what |
| FEM required | The footing is too slender for the simple method (overhang/h > 2.0). Automatic sizing chooses such a footing only when no other one is possible in your limits, or when you allowed a thinner footing (step 15). Allow a larger thickness, or turn step 15 off |
| BLOCKED | A necessary value or method is missing |
| carried; confirm | G_k or a declaration came from the earlier import. Confirm it or discard it (step 16) |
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
| 11 | Did the import from ETABS work with your disposable copy? Which mode did you use? | | |
