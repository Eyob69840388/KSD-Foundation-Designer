# Batch 11A Report: Integration Hardening and Live Validation Preparation

The work is on branch `dev/batch-11a-integration`, created from `0c5f0ba` (Batch 10). It is not merged into main. **R1 is not released.**

No ETABS model was touched. No code parameter or table row was activated. The eccentric, edge and localized punching restrictions are unchanged.

## 1. Evidence status
| Stream | Status |
|---|---|
| Automated regression | **PASS**: 451 tests, 0 failed; Release build (19 projects) 0 warnings, 0 errors |
| Real ETABS API compile | **BLOCKED**: no CSI `ETABSv1.dll` here. The plug-in, adapter and extraction tool compile against the compile-shape stub only |
| Windows visual | **NOT RUN** |
| ETABS live | **NOT RUN** |
| Controlled CES verification | **BLOCKED** (controlled documents not supplied) |
| Engineering release | **NOT READY** |

## 2. Changed components
| Priority | Change |
|---|---|
| 1. Integration | Merged `dev/eng-02-od4-code-evidence` (ENG-01 closure, ENG-02 OD-4 benchmark; recommendation: keep unreduced M_Ed, restriction unchanged) with `--no-ff`. Every remote branch (batch-01 to batch-10, p0-01, eng-02, `claude/setup`) is now an ancestor of the integration branch. No history was rewritten; all evidence folders are unchanged |
| 2. Sizing preflight (RR-2) | `FootingSizer.Search` probes one candidate per member. If a check whose blocking is geometry-invariant (GT01-ULS, GT02, RC10, RC02, RC12, and RC07-face for F01) is BLOCKED by unresolved parameters, the result is **Blocked** at once, listing `SizingResult.BlockingDependencies` (check ← exact parameter IDs with descriptions and PD numbers). Production F01 now returns in milliseconds: GT01-ULS and GT02 ← P12 [PD-2]; RC07 ← P10 and others. The gate is not bypassed: it is the same `ProfileGate.Apply` result, only found earlier |
| 4. CR-T1 | New `ParameterTable` and `ParameterTableRow` types (key, value, source type, provenance, clause; per-table version). The rules reject a pending row with a value, a verified row without value or evidence, override rows and duplicate keys. Key matching is exact after normalising case and whitespace, with no nearest-row fallback. `CheckResult.ParameterKeys` records the row a check used; `ProfileGate` resolves the requirement from that row (missing key, missing row or pending row → unresolved, named `P31[rough]`). The seed is now `0.2.0-draft`, with tables P18 (9 strength classes), P22 (11 exposure classes), P31 and P32 (4 roughness categories), **every row pending with no value and no candidate**. RC09 selects c and μ by the declared roughness. Profiles without tables keep an identical canonical text and hash. Project setup lists each table row with its own status |
| 3. Plug-in launcher | `tools/Ksd.Etabs.Plugin` (net48 x64, `KsdEtabsPlugin.dll`): `cPlugin : cPluginContract`. `Main` reads only `GetModelFilename`, starts `KsdFoundationDesigner.exe --etabs-model "<path>"` as a separate process, and always calls `Finish` (in `finally`). The only KSD code it loads is the dependency-free `PluginLaunch.cs`, linked as source. The shell treats a model path as information only (it never opens it as a project) and tells the user that extraction runs on a disposable copy. Compile-shape stub extended with the assumed plug-in contract. **NOT VERIFIED**: the contract shape, class naming and registration are from CSI documentation as recalled, never loaded by ETABS |
| 5. Report audit | New independent audit (raw stored JSON compared with report blocks): steps verbatim and complete, values bit-exact, display = 4 s.f. of the stored value, governing case, location, U and statuses from the stored rows, every location listed, demand and resistance quoted from the trace, substitutions only from earlier stored steps named in the equation, result trace = governing detail trace. 1 defect found and fixed (§4) |
| 6. Pruning | Randomized brute-force oracle over F01/F02, plan modes Independent, Square and EqualProjection, objectives MinConcrete, MinSteel and Balanced, with thickness, bar and length locks |
| 7. Punching | Regression tests: eccentric F01 (RC06 BLOCKED for every candidate; sizing never returns an optimum), F02 wall-end margin between 0 and 2d, and declared localized loading, all BLOCKED |
| 8. Operator procedure | `docs/dev/Batch-11A/OPERATOR-ACCEPTANCE-Windows.md`: one session covering all eight items, with recording sheets. It refers to the Batch 06 and 09 runbooks instead of repeating them |

## 3. Tests and independent benchmarks
| Suite | Batch 10 | Batch 11A |
|---|---|---|
| Ksd.Core.Tests | 274 | 289 (+6 preflight/oracle, +6 CR-T1, +3 punching) |
| Ksd.Persistence.Tests | 31 | 31 |
| Ksd.P0.Tests | 61 | 63 (+2 plug-in audits) |
| Ksd.Presentation.Tests | 39 | 42 (+2 launch contract, +1 table display) |
| Ksd.Reporting.Tests | 22 | 26 (+4 trace audit) |
| **Total** | **427** | **451, 0 failed** |

**Pruning oracle:**
- Run 1: 36 cases, 24 feasible. Brute force took 54,144 evaluations against 5,412 for the search, with 0 counterexamples.
- Run 2 (wide, with locks): 18 cases, 14 feasible. 65,900 evaluations against 3,509, with 0 counterexamples.
- In 3 cases optimality was **not established**, because a cheaper candidate was BLOCKED. The search reports this honestly.
- **Limitation:** the oracle shares the evaluator and the domain generators with the search. It is independent of the pruning logic only.

**Preflight soundness:** 40 random candidates for each of 3 models (more than 80 checked). Every listed dependency check was BLOCKED on every candidate, and no candidate was feasible.

## 4. Defects found and fixed
| # | Defect | Fix |
|---|---|---|
| D1 | Report substitution omitted a symbol followed by ", " (for example `v_Rdi,0` in `min(v_Rdi,0, 0.5·ν·f_cd)`). This was an omission only; no wrong value was shown | `Mentions` treats a comma as part of the symbol only when a subscript follows it |
| D2 | Intermittent Reporting test failure: parallel test classes shared one SQLite connection, which is not thread-safe | Reporting tests are serialized. The application uses the store from the UI thread only |
| D3 | Plug-in naming: the first draft gave the plug-in the shell's assembly name and assumed the wrong shell executable name | Plug-in is now `KsdEtabsPlugin`; it launches `KsdFoundationDesigner.exe` |

## 5. Unresolved risks
- Real CSI API compile and every live behaviour: plug-in contract and registration, `JointReact`, reaction sign, locking. All are unproven until the operator session.
- All code values are pending controlled CES verification. Production designs stay BLOCKED or PRELIMINARY.
- RR-1: most real column footings carry moments, so they cannot reach VERIFIED in R1.
- RR-3: an independent reviewer for pruning is still open.
- Word rendering has not been seen.

## 6. Operator actions
Run `docs/dev/Batch-11A/OPERATOR-ACCEPTANCE-Windows.md` items 1 to 8 on the Windows test PC with ETABS 22, and return `D:\KSD-11A\` together with the Batch 06 evidence. Supply the controlled CES documents for C02-01.

## 7. Evidence
`evidence/batch-11a/`:
- `01` to `03`: environment, restore and build logs;
- `04` to `08`: test logs, with a `.trx` file for each suite;
- `09-plugin-and-api-compile.txt`: stub-mode compiles, and the search for a real API DLL (none found).
