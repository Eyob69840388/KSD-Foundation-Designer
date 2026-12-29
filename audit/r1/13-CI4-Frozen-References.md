# CI-4 preparation: frozen acceptance criteria (isolated-copy extraction, option C)

KSD-FD-AUDITOR, 2026-12-29. **NOT FOR CONSTRUCTION.** Written and committed **before** DEV delivers R1-CI4. Nothing here may be changed after DEV's push. A later correction goes in a dated addendum that gives its reason.

**Basis:**
- `pm/log` entries of 2026-12-29 19:10 (the PO decision, option C), 19:15 (steps 1–7) and the 19:20 addendum (plugin workflow);
- R02 evidence at `372ff6a`, reviewed in DR-13;
- the auditor's R02 criteria `12-DR12-Frozen-References.md` §3–§4 (`0ff8f22`).

**Code at freeze:** `dev/r1-trial-1` `c1430e2`. At that commit the production reader still holds a controlled Set path (`EtabsSourceReader.OutputSelection.cs`, `SetCaseSelectedForOutput` / `SetComboSelectedForOutput`). Its class comment also forbids `ApplicationStart` and `ApplicationExit`. CI-4 needs both, so the rules below separate the **live** instance from the **copy** instance.

**Terms:**
- **Live:** the engineer's running ETABS session and model files.
- **Copy:** the per-run folder `%TEMP%\KSD\<run-id>\` and the ETABS instance that KSD starts on it.
- **Run:** one Import.

---

## 1. Guarantee G: no change to the live session (the main criterion)

### G1. Allowlist on the live session

Every member called on the live `cSapModel`/`cOAPI` must be on this read-only allowlist. Anything else is a violation, even a read of results.

| Purpose (19:20) | Allowed members (or DEV's documented read-only equivalents) |
|---|---|
| Model path | `GetModelFilename` |
| Lock / analysed state | `GetModelIsLocked`; `Analyze.GetCaseStatus` (read) |
| Selection | `SelectObj.GetSelected` |
| Point names and coordinates | `PointObj.GetNameList` / `GetCoordCartesian` / `GetRestraint` / `GetLocalAxes` (read) |
| Units and version | `GetPresentUnits`; `GetVersion` / `GetProgramInfo` |

Explicitly **forbidden on the live session**:
- any member whose name begins with `Set`;
- `Results.*`, including `JointReact` and every `Results.Setup.*` member, Get or Set. After 19:20, no results come from the live session;
- `DeselectAll*`, `SelectObj.ClearSelection` / `All`, `PointObj.SetSelected`;
- `File.Save*`, `File.OpenFile`, `File.NewBlank`, `InitializeNewModel`;
- `Analyze.RunAnalysis`, `SetRunCaseFlag`, `SetModelIsLocked`, `SetPresentUnits`;
- `View.Refresh*`, `ApplicationExit`, `ApplicationStart`, `Hide` / `Unhide`.

### G2. How the auditor will verify G1

All four checks are required.

1. **Type separation.** The live session is reached only through an interface (or wrapper) that exposes the allowlisted reads and nothing else. The reader that can call Set is constructed only for the copy instance. The auditor inspects the types.
2. **DEV guard test.** A recording fake of the live API fails on any member outside the allowlist, on the happy path and on every failure path in §5. A denylist test alone is not accepted.
3. **Auditor mutation.** The auditor inserts one `Set…SelectedForOutput` call, then separately one `Results.JointReact` call, on the live path. DEV's guard test must fail for each.
4. **Static scan.** No call site in `src` reaches the live API reference outside the wrapper. The research tooling (`tools/`, the R02 diagnostic) is not referenced by any production assembly.

### G3. The copy instance is KSD's own, and is checked before any Set

- **Start and attach.** The copy instance is started by KSD (`ApplicationStart` or equivalent) and gets a new PID, different from the live PID. It is never reached with `GetObjectProcess` or `GetObject`, which could return the live instance.
- **Path check before any Set or Results call.** KSD reads the copy's `GetModelFilename`. Its canonical path must lie inside this run's folder. If not, the run is BLOCKED and makes 0 Set calls. Test: a fake that reports a path outside the folder.
- **Exit and kill.** `ApplicationExit(false)` is called on the copy instance only. A forced end is allowed only by the PID KSD started, never by process name. A test shows that another ETABS process (the live one) is never ended.

### G4. The existing controlled transaction is not reachable for the live session

- **DR-13 observation 3:** the "restore and read back" transaction left the display selection changed.
- **Requirement:** no production path, including the plugin, Import and any CLI exposed to users, can run `Set…SelectedForOutput` against an instance other than a verified copy (G3).
- **Acceptable fixes:**
  - remove the transaction from production;
  - or gate it on the G3 copy check, with a test.

---

## 2. Copy step (steps 1–2)

| ID | Criterion |
|---|---|
| C1 | Copied set = every file in the model's folder named `<base>.<any extension>`; case-insensitive base; not recursive. For the B06 fixture these are the 21 files of `P1-template-files.txt` (451 029 bytes), including `.ebk`, `.$et`, `.ico`, `.K_*`, `.Y*`, `.msh`, `.OUT`, `.LOG` |
| C2 | Before copying, record SHA-256, length and last-write time of **every** original file in C1, not only the `.EDB`. R02 hashed only the `.EDB`; CI-4 must do more |
| C3 | Each copied file's hash equals its original's. A difference or a copy error makes the run BLOCKED (partial copy) and goes to cleanup |
| C4 | Run folder `%TEMP%\KSD\<run-id>\`. The run-id is new for each run and not empty. An existing folder is never reused or emptied. KSD deletes only the folder it created; a test shows it never deletes `%TEMP%\KSD\` itself or any path outside it |
| C5 | A "results older than model" warning, if implemented, is **advisory only and never the gate**. In the valid, analysed B06 fixture the `.EDB` (12-08) is newer than `.OUT`, `.LOG`, `.K_*` and `.Y00–.Y05` (12-04), while `.Y` and `.Y_` are newer (12-10). A timestamp rule will warn on a correct model. Its wording must say "may", and the run must not BLOCK on it |
| C6 | A missing companion file (the D5b situation) gives BLOCKED through the gate in §3 ("not analysed: save and run the analysis"). Silent success and a reanalysis are both forbidden |

## 3. Gate on the copy (step 3)

| ID | Criterion |
|---|---|
| R1 | Copy `GetModelIsLocked` = true. Otherwise BLOCKED "not analysed" |
| R2 | Every case needed by the mapped combinations, expanded through nested combinations, has run status 4 (`GetCaseStatus`). Otherwise BLOCKED, naming the case and its status |
| R3 | The live model is locked (19:20). Otherwise BLOCKED "Save and re-run the analysis first" |
| R4 | Never `RunAnalysis`, `SetModelIsLocked(false)` or `SetRunCaseFlag` on either instance |

## 4. Consistency of the selected points (19:20)

**Coordinates.** Coordinates are compared in metres, whatever the present units of each instance. R02's copy read N_mm_C. The tolerance follows T3b: within 1 mm on each axis, with ≤ 0.001 m + 1e-9 as the pass test.

**Frozen cases** (live selection vs copy; B06 support "1" at (0, 0, 0) unless stated):

| Case | Live | Copy | Expected |
|---|---|---|---|
| K1 | "1" at (0, 0, 0) | same | proceeds |
| K2 | "1" at (0.001, 0, 0) | (0, 0, 0) | proceeds (1 mm) |
| K3 | "1" at (0.0011, 0, 0) | (0, 0, 0) | BLOCKED "save and re-run", naming point 1 and the difference |
| K4 | "1" at (0, 0, 0.5) | (0, 0, 0) | BLOCKED (Z counts) |
| K5 | "7" (not in copy) | — | BLOCKED, naming 7 |
| K6 | nothing selected | — | BLOCKED "select the support points" (0 copies made, or copy cleaned up) |
| K7 | "1" and "2" selected, "2" moved 10 mm | — | BLOCKED; one moved point blocks the run, so there is no partial import |
| K8 | live in kN_m_C, copy in N_mm_C, same point | — | proceeds; neither instance's present units changed (read before and after) |

## 5. Extraction, close and cleanup (steps 4–5): every failure path

**Happy path (B06).**
- Raw and transferred values exactly as `12-DR12-Frozen-References.md` §3: ULS1 (75, −2100, 270) and SLS1 (50, −1500, 180), within TOL-T02.
- Rows = selected restrained points × mapped combinations.
- ENV1 is refused as before.

**Failure injection points.** DEV's tests must cover at least:

| # | Injection point |
|---|---|
| F1 | copy throws midway (partial copy) |
| F2 | disk full / access denied when creating the folder |
| F3 | `ApplicationStart` fails |
| F4 | `OpenFile` fails |
| F5 | path check (G3) fails |
| F6 | not locked (R1) |
| F7 | run status ≠ 4 (R2) |
| F8 | consistency check fails (§4) |
| F9 | `Set…SelectedForOutput` on the copy returns non-zero |
| F10 | `JointReact` returns non-zero or 0 rows |
| F11 | snapshot write fails |
| F12 | `ApplicationExit` fails or does not return within a timeout |
| F13 | folder delete fails (file locked) |
| F14 | the original's hash or time changed by the end (source changed) |
| F15 | the user cancels |
| F16 | an unexpected exception at any step |

**Invariants.** Each must hold on every path above and on the happy path:

| ID | Invariant |
|---|---|
| I1 | If the copy instance was started, it is closed without saving: `ApplicationExit(false)` is called exactly once, or (F12) the process with KSD's own PID is ended. If it was never started, nothing is closed |
| I2 | The run folder is deleted, or (F13) its full path is reported to the engineer and in the log. It is never silently left |
| I3 | The original files are re-hashed at the end, also on failure. Hashes and times are unchanged. Otherwise (F14) BLOCKED "source changed", and the snapshot is not imported even if extraction succeeded |
| I4 | Any failure ends BLOCKED with a specific reason. The project is unchanged: no partial snapshot or footing is imported |
| I5 | The live session receives only allowlisted calls (G1), on every path |
| I6 | No ETABS process other than KSD's copy instance is ended or attached for writing |

Cleanup order is a DEV choice. The auditor will check I1–I6 by mutation: remove the `finally` cleanup and the tests must fail.

## 6. Memory and summary (steps 6–7)

| ID | Criterion |
|---|---|
| M1 | Free physical memory measured before starting the copy instance. Warn when it is strictly below 2.5 GB (2.49 warns; 2.50 does not). It is a warning, not a block (19:15 step 6), with the advice text |
| M2 | The import summary shows run-id, file count, folder size, copy / open / extraction / close times, and the original `.EDB` hash. The snapshot's source identity names the **original** model path, with the copy recorded as the method (NA-11 provenance) |

## 7. Native test procedure `docs/dev/CI-4/NATIVE-TEST-CI4.md`: the auditor will accept it if it includes

1. **Engineer model.** A fresh full copy of the B06 fixture opened by double-click, standing in for the live model, plus a separate template for KSD's copy source check. Hash all 21 files before and after.
2. **Before Import.** Show Tables counts on the engineer model are 0/3 cases and 0/3 combos (the D1 baseline).
3. **After Import:**
   - the same counts, 0/3 and 0/3;
   - then the R02 read-only `probe` on the engineer model must give the **D1 initial observation**: flags cases on, combos off; display selection rc 1; JointReact rc 1. This is the discriminating check, because D2 shows that one Set turns JointReact to rc 0;
   - the probe is run after the screenshots.
4. **Save prompt.** D0a shows that ETABS raises the save prompt on an untouched model, so the prompt is recorded but is **not** evidence either way. The procedure must not use it as a PASS criterion.
5. **During the run.** 2 ETABS processes (the copy has a new PID); after it, 1 (the engineer's), still responding. `%TEMP%\KSD\<run-id>` is absent afterwards.
6. **Results.** Imported actions equal row 3.3 (ULS1 75 / −2100 / 270) and SLS1 (50 / −1500 / 180).
7. **Negative runs:**
   - (a) engineer model = `.EDB` alone (D5b), giving BLOCKED R3;
   - (b) KSD's copy missing its `.Y*` files, giving BLOCKED R1/R2;
   - (c) a point moved in the engineer model without saving, giving BLOCKED per §4. Record whether `GetCoordCartesian` reads the unsaved position.
8. **Repetition.** Steps 2–6 on two independent engineer copies (n = 2; this also settles the n = 2 left open in NA-01).
9. **Licence and second instance.** Record whether ETABS starts a second instance while the engineer's is open (licence seat, any dialog), and free memory with both open (§AUD-R1-033).
10. **Model size.** At least one run on a model larger than 50 MB, if the owner has a disposable one, with times and folder size recorded, not judged.

## 8. Regression rules for DR-15 (CI-4)

- Five-project regression on cloud Linux equals DEV's count, with 0 failures.
- No tolerance changed, and no existing test weakened or deleted without a stated reason.
- The research diagnostic tooling is not ported into production assemblies (19:10, "stays research-only").

## 9. How deviations will be classed

| Deviation | Class |
|---|---|
| Any G1 / I5 violation reachable in production; any I3 failure (original changed without BLOCKED) | **HIGH**, blocking |
| I1 / I2 / I6 not met on any path; G3 path check missing | **MEDIUM**, blocking for NA |
| Missing failure-path test where the code is correct | LOW |
| Summary or wording gaps | Observation |
