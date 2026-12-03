# Batch 06 live runbook: ETABS reaction extraction (Windows test PC)

**Who:** the Windows test operator. **Time needed:** about 60 to 90 minutes, done once.
**Status:** NOT RUN. Running it covers the still-open P0-01 live checkpoint as well; follow P0-01 runbook §1 to §5 first, then this document.

> **Safety rules (unchanged from P0-01).**
> - Use **disposable** fixtures only, in `D:\KSD-B06\`. Never point a KSD tool at a real project model.
> - KSD never starts, saves, analyses, unlocks or closes ETABS. It never changes units or the output selection.
> - All of those actions are yours, and you perform them only on the disposable fixtures.

## 0. Pre-flight checklist (5 minutes)
- [ ] ETABS is licensed and opens normally. Record the version (Help > About).
- [ ] The repository is at the review branch, and `dotnet --version` reports an 8.x SDK.
- [ ] `D:\KSD-B06\` exists and holds **only** disposable files; no real project model is on that path.
- [ ] Auto-save is off in ETABS.
- [ ] The developer is reachable on the review issue for questions. Send the full text of any message you do not understand; do not work around it.

## 1. Build (once)
```powershell
cd <repo>
$api = "<ETABSv1.dll path from the P0-01 inventory>"
dotnet build KSD.FoundationDesigner.sln -c Release -p:EtabsApiDll="$api"
dotnet test tests\Ksd.P0.Tests -c Release
```
- The build log must show `Ksd.Infrastructure.Etabs: compiling against <path>`.
- A compile error on `PointObj`, `RespCombo` or `Results.JointReact` is a finding: the assumed API shape is wrong. Record the full message and stop.

## 2. Create the two disposable fixtures (manual, in ETABS)

Use units **kN, m, C** for both. Set the **Dead** load pattern's self-weight multiplier to **0**, so that reactions equal the applied loads exactly. No diaphragms, no other loads.

### F01 fixture: `D:\KSD-B06\fixture\B06-F01.EDB`
1. New model from a blank grid. Draw **one column** from (0, 0, 0) to (0, 0, 3), any concrete section.
2. Base joint (0, 0, 0): assign a **fixed** restraint (all six). Top joint: free.
3. Load patterns: `Dead` (self-weight multiplier 0) and `Live`.
4. Top joint (0, 0, 3) loads:
   - Dead: Fz = −1000 kN;
   - Live: Fz = −500 kN and Fx = +50 kN.
5. Combinations, all of type **Linear Add**:
   - `ULS1` = 1.35 Dead + 1.5 Live;
   - `SLS1` = 1.0 Dead + 1.0 Live;
   - `ENV1` of type **Envelope** (ULS1, SLS1). ENV1 is the negative control and must be rejected.

### F02 fixture: `D:\KSD-B06\fixture\B06-F02.EDB`
1. Draw **one wall** (shell) in the XZ plane, from x = 0 to 3 m and z = 0 to 3 m, at y = 0.
2. Mesh the wall so that base joints exist exactly at x = 0, 1.5 and 3 m (z = 0). The top joints must also be at x = 0, 1.5 and 3 m.
3. Assign **fixed** restraints to all base joints, and record their names.
4. Loads:
   - Dead: Fz = −300 kN at each top joint (x = 0, 1.5, 3);
   - Live: Fx = +60 kN at the top joint x = 3.
5. Combinations `ULS1`, `SLS1` and `ENV1` exactly as for F01.

For each fixture:
1. Turn off auto-save.
2. Save, then **Run Analysis** (the model becomes locked).
3. Close ETABS.
4. Copy the fixture folder to `D:\KSD-B06\fixture-master\`.

## 3. Select the combinations for output (manual; KSD never does this)
1. Start one ETABS instance and open `B06-F01.EDB`.
2. Open the output case/combination selection dialog, for example from **Display > Show Tables** via the load-case/combination selection button. *Confirm the exact menu path in your ETABS version and record it.*
3. Select **ULS1, SLS1 and ENV1**. Close the dialog **without changing anything else**.
4. Do not save.

## 4. Extract (live)
```powershell
mkdir D:\KSD-B06\evidence
tools\Ksd.Etabs.Extract\bin\Release\net48\Ksd.Etabs.Extract.exe `
    --fixture D:\KSD-B06\fixture\B06-F01.EDB --out D:\KSD-B06\evidence
echo $LASTEXITCODE   # 0 PASS (snapshot written), 1 FAIL, 2 BLOCKED, 3 evidence not written, 64 usage
```
1. In ETABS, confirm that:
   - the model is still open and locked;
   - the units are unchanged;
   - there is no save prompt;
   - the output selection is unchanged.
2. Open the **Base Reactions** table for ULS1 and record FX, FZ and MY. Expected (reactions on the structure): FX = −75, FZ = +2100, MY = −225 kN·m.
3. Close ETABS **without saving**, then run `Get-FileHash` on the fixture.
4. Repeat §3 and §4 for `B06-F02.EDB`. Expected for ULS1: FX = −90, FZ = +1215.

## 5. Negative tests (expected outcome)
| # | Set-up | Expected |
|---|---|---|
| L1 | ENV1 selected (normal run) | Snapshot written. Import reports ENV1 BLOCKED ("does not give concurrent reactions", followed by the R1 notice that response-spectrum (RSA) and other non-concurrent results are unsupported) |
| L2 | Deselect SLS1 in §3, then extract | Snapshot written. Import reports SLS1 BLOCKED ("not selected for output") |
| L3 | `--supports 999` (no such joint) | Exit 2, "not restrained joints" |
| L4 | Unlocked copy of the fixture | Exit 2, "not locked" |
| L5 | Present units changed to N, mm, C before extracting (fixture only) | Snapshot written in N/mm; KSD import gives identical kN values |

## 6. Return to the developer
Copy these files into `evidence/batch-06-live/` in the repository, or attach them to the review issue:
- every `B06-reactions-*.json` and `B06-protection-*.json`;
- the build log;
- `Get-FileHash` output;
- the Base Reactions values (§4);
- the confirmed menu path (§3);
- the outcome of each negative test.

On the developer side, `Live_snapshots_match_fixture_equilibrium_when_present` maps each live snapshot through the import into the pipeline. It checks the closed-form base actions at the founding plane (z = −0.6 m):

| Fixture | ULS1 Fx | ULS1 Fz | ULS1 My |
|---|---|---|---|
| F01 | 75 kN | −2100 kN | 270 kN·m |
| F02 | 90 kN | −1215 kN | 324 kN·m |

These checks confirm the reaction sign convention, units and transfer.

## 7. Acceptance (Batch 06 live checkpoint)
| ID | Criterion |
|---|---|
| B06-A | Build against the installed API. The new members are confirmed in `docs/dev/P0-01/ETABS-API-Allowlist.md` (rows 8 to 14) |
| B06-B | Both extractions exit 0. Fixture hash, metadata and process identity are unchanged. The output selection is unchanged (operator) |
| B06-C | The live evaluator passes for F01 and F02, and the Base Reactions table agrees with the snapshot |
| B06-D | L1 to L5 behave as stated |
