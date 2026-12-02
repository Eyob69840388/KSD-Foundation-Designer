# P0-01 live runbook: Windows test PC (Rev B, after PM review #4)

**Session:** P0-01, Environment and ownership (Master Development Plan Rev 0.1 §3)
**Who:** Windows test operator
**Precondition:** ETABS 22.5 and/or 22.7 are installed and licensed, and the .NET 8 SDK is installed (`dotnet --list-sdks`).
**Status:** NOT RUN. All live steps are BLOCKED until a Windows PC with ETABS is available. Do not start P0-02 before the P0-01 checkpoint is accepted.

> **Safety rules (FD-01 SRS-18, FD-02 §5).**
> - Use only a **disposable** fixture in a dedicated folder. Never point any tool at a real project.
> - The KSD tools never start, save, analyse, unlock or close ETABS. The operator starts ETABS and opens the fixture manually.
> - Releasing the tool's API references must not close ETABS. This is checked in step 4.

## 0. What a PASS means (and does not mean)

A smoke PASS means:
1. the fixture **file** is byte-identical (SHA-256 and length);
2. the **selected metadata** (model path, lock state, present units, program version and version number) is identical across two reads;
3. the single attached ETABS process kept its identity (PID, start time and executable path).

A PASS does **not** prove:
- that the full in-memory model is unchanged;
- that analysis results are readable (that is a P0-02 check);
- anything about API members other than the six exercised.

## 1. Prepare the disposable fixture (manual, once per ETABS version)

1. Create `D:\KSD-P0\fixture\` and `D:\KSD-P0\evidence\`. Use a local NTFS drive, not a network share, subst drive or OneDrive folder. Record the paths you use.
2. In ETABS, build a minimal model: one storey, four columns, a slab, fixed supports, and Dead and Live load cases.
3. **Turn off ETABS auto-save/backup** for this session, or set its interval longer than the test. Record the setting; an auto-save during the run would change the file and produce a (correct) FAIL.
4. Save the model as `D:\KSD-P0\fixture\P0-01-fixture-v22x.EDB`.
5. Run the analysis, so the model is **locked**. The gate requires a locked fixture; an unlocked one returns BLOCKED.
6. Close ETABS. Copy the folder to `D:\KSD-P0\fixture-master\`, a pristine backup that is never opened.

## 2. Inventory (read-only)

```powershell
cd <repo>\
powershell -ExecutionPolicy Bypass -File scripts\P0-01-Inventory.ps1 `
    -FixturePath D:\KSD-P0\fixture\P0-01-fixture-v22x.EDB -OutDir D:\KSD-P0\evidence
```

Record the exit code (`$LASTEXITCODE`) and keep the JSON and transcript files. The script's PowerShell syntax has not been executed yet: it was written in a Linux environment without PowerShell. Report any parse error as a P0-01 defect.

## 3. Build against the installed API

```powershell
$api = "<ETABSv1.dll path reported by the inventory>"
dotnet build KSD.FoundationDesigner.sln -c Release -p:EtabsApiDll="$api"
dotnet test  tests\Ksd.P0.Tests -c Release --logger "trx;LogFileName=P0-01-tests.trx"
```

- The build log must show `compiling against <path>` for `Ksd.Infrastructure.Etabs`.
- **Runtime spike (FD-02 §1):** repeat with `-p:TargetFramework=net8.0-windows` for the adapter and smoke tool, and record the result. Do not choose the production runtime in P0-01.
- **API allowlist confirmation (P0-01-C):** complete `docs/dev/P0-01/ETABS-API-Allowlist.md` against the installed *CSI API ETABS v1* help: name, signature, read-only semantics and return-code convention for each of the six members. The process name `ETABS` used by the observer is also an assumption; confirm it.
- **Never** use `tests/EtabsApiCompileShapeStub` on the test PC. It is a compile-check stub, not the CSI API.

## 4. Live read-only attach and source-protection test

Run the smoke tool as the **same Windows user** that runs ETABS, at the same elevation level (both non-elevated is recommended).

1. Start **one** ETABS instance manually, open `P0-01-fixture-v22x.EDB`, and leave it idle.
2. Note the ETABS PID (Task Manager > Details), the window title and the present units.
3. Run the smoke tool:

   ```powershell
   tools\Ksd.P0.Smoke\bin\Release\net48\Ksd.P0.Smoke.exe `
       --fixture D:\KSD-P0\fixture\P0-01-fixture-v22x.EDB --out D:\KSD-P0\evidence
   echo $LASTEXITCODE   # 0 PASS, 1 FAIL, 2 BLOCKED, 3 evidence not written, 64 usage
   ```

4. In ETABS, confirm and record:
   - the model is still open and still locked;
   - the units are unchanged;
   - there is no "save changes?" prompt;
   - the **same PID** is running (the evidence JSON `identityKey` before and after must match).
5. Close ETABS **without saving**. `Get-FileHash -Algorithm SHA256` the fixture and compare it with the inventory and smoke evidence.

### Negative tests (all expected BLOCKED, exit code 2, unless stated)

| # | Set-up | Expected primary reason |
|---|---|---|
| N1 | A different disposable model (`P0-01-wrong.EDB`) is open; `--fixture` points at the original | "is not the declared fixture" |
| N2 | ETABS is not running | "No running ETABS instance" (no attach attempted) |
| N3 | Two ETABS instances are running (fixture in one) | "ETABS instances are running; the API attach target is ambiguous" (no attach attempted) |
| N4 | Fixture open but **not analysed** (unlocked copy `P0-01-unlocked.EDB` passed as `--fixture`) | "not locked" |
| N5 | `--fixture` given as a relative path | "must be an absolute" |
| N6 | Fixture opened through an alias (e.g. `subst Z: D:\KSD-P0\fixture`, open `Z:\P0-01-fixture-v22x.EDB`, pass the `D:\…` path) | Expected **PASS**: same file ID. Record the canonical path and file index from both identities. |

If `Helper.GetObject` cannot attach although ETABS is running, record the exact exception. CSI documents a registration utility for API access. Running it is a machine-configuration change outside P0-01's read-only scope and requires the Product Owner's approval first.

## 5. Acceptance (P0-01 checkpoint)

| ID | Criterion | Evidence |
|---|---|---|
| P0-01-A | Toolchain inventory complete for each installed ETABS version; script runs without parse errors | Inventory JSON and transcript |
| P0-01-B | Builds against the installed `ETABSv1.dll` (net48 x64); net8.0-windows result recorded | Build logs and exit codes |
| P0-01-C | Every allowlisted member and the process name confirmed or corrected in `ETABS-API-Allowlist.md` | Completed allowlist |
| P0-01-D | Read-only attach and identify succeed on a locked fixture (smoke exit code 0) | Smoke JSON |
| P0-01-E | File SHA-256, selected metadata and process identity unchanged; ETABS still open after the reference release | Smoke JSON, `Get-FileHash`, operator notes |
| P0-01-F | N1–N5 return BLOCKED with the stated reasons; N6 behaves as recorded | Smoke JSON ×6 |
| P0-01-G | Unit and architecture tests pass on Windows | TRX file |

Commit the evidence under `evidence/P0-01/windows-<ETABS version>/`. Never commit `.EDB` files, CSI binaries or proprietary model content.
