# P0-01 live runbook: Windows test PC

**Session:** P0-01, Environment and ownership (Master Development Plan Rev 0.1 §3)
**Who:** Windows test operator
**Precondition:** ETABS 22.5 and/or 22.7 are installed and licensed, and the .NET 8 SDK is installed (`dotnet --list-sdks`).
**Status at issue:** NOT RUN. All live steps below are BLOCKED until a Windows PC with ETABS is available.

> **Safety rules (FD-01 SRS-18, FD-02 §5).** Use only a **disposable** fixture model in a dedicated folder. Never point any tool at a real project. The KSD tools never start, save, analyse, unlock or close ETABS. The operator starts ETABS and opens the fixture manually.

## 1. Prepare the disposable fixture (manual, once per ETABS version)

1. Create the folders `D:\KSD-P0\fixture\` and `D:\KSD-P0\evidence\`. Any local drive works; record the paths you use.
2. In ETABS, build a minimal model: one storey, four columns, a slab, fixed supports, and Dead and Live load cases.
3. Save it as `D:\KSD-P0\fixture\P0-01-fixture-v22x.EDB`, where `x` is the ETABS minor version.
4. Run the analysis, so the model is **locked** with results.
5. Close ETABS. Copy the whole fixture folder to `D:\KSD-P0\fixture-master\`, a pristine backup that is never opened.

## 2. Inventory (read-only)

Run the inventory script with the fixture closed or open; either is fine:

```powershell
cd <repo>\
powershell -ExecutionPolicy Bypass -File scripts\P0-01-Inventory.ps1 `
    -FixturePath D:\KSD-P0\fixture\P0-01-fixture-v22x.EDB -OutDir D:\KSD-P0\evidence
```

Record the exit code (`$LASTEXITCODE`) and keep both the JSON and the transcript files.

The inventory records:
- `dotnet --info`, `--list-sdks` and `--list-runtimes`;
- the .NET Framework release key;
- the ETABS folders found;
- `ETABSv1.dll` / `CSiAPIv1.dll` versions, PE bitness and SHA-256;
- running ETABS processes;
- the fixture SHA-256.

## 3. Build against the installed API

```powershell
$api = "<ETABSv1.dll path reported by the inventory>"
dotnet --info
dotnet build KSD.FoundationDesigner.sln -c Release -p:EtabsApiDll="$api"
dotnet test  tests\Ksd.P0.Tests -c Release --logger "trx;LogFileName=P0-01-tests.trx"
```

Record every command's exit code. The build log must show `compiling against <path>` for `Ksd.Infrastructure.Etabs`.

**Runtime and bitness spike (FD-02 §1).** Repeat the adapter and smoke-tool build with `-p:TargetFramework=net8.0-windows`. Record whether it compiles and runs. Do **not** choose the production runtime in P0-01; report both results.

**API name confirmation.** Open the installed *CSI API ETABS v1* help file. For every member marked `[UNVERIFIED-API]` in `src/Ksd.Infrastructure.Etabs/EtabsSourceReader.cs`, record whether it exists and has the same signature:
- `Helper.GetObject`
- `cOAPI.SapModel`
- `cSapModel.GetVersion`
- `GetModelFilename`
- `GetModelIsLocked`
- `GetPresentUnits`

## 4. Live read-only attach and source-protection test

1. Start ETABS **manually**, open `P0-01-fixture-v22x.EDB`, and leave it open and idle.
2. Note the ETABS window title and the present units.
3. Run the smoke tool:

   ```powershell
   tools\Ksd.P0.Smoke\bin\Release\net48\Ksd.P0.Smoke.exe `
       --fixture D:\KSD-P0\fixture\P0-01-fixture-v22x.EDB --out D:\KSD-P0\evidence
   echo $LASTEXITCODE   # 0 PASS, 1 FAIL, 2 BLOCKED
   ```

4. Confirm in ETABS that:
   - the model is still open and still locked;
   - the units are unchanged;
   - there is no "save changes?" state;
   - ETABS was not restarted (same process ID in the evidence file).
5. Close ETABS **without saving**. Run `Get-FileHash -Algorithm SHA256` on the fixture and compare it with the inventory and smoke evidence.
6. **Negative test:** open a *different* disposable model (a copy named `P0-01-wrong.EDB`) and run the smoke tool with `--fixture` still pointing at the original. The expected result is **BLOCKED**, exit code 2, with "is not the declared fixture".
7. **Negative test:** run the smoke tool with ETABS not running. Expected result: **BLOCKED**, attach failure, exit code 2.

If `Helper.GetObject` cannot attach although ETABS is running, record the exact exception. CSI documents a registration utility (`RegisterETABS.exe`) for API access. Running it is a machine-configuration change: it is **outside** P0-01's read-only scope and requires the Product Owner's approval first.

## 5. Acceptance (P0-01 checkpoint)

| ID | Criterion | Evidence |
|---|---|---|
| P0-01-A | Toolchain inventory complete for each installed ETABS version | Inventory JSON and transcript |
| P0-01-B | Solution builds against the installed `ETABSv1.dll` (net48 x64); net8.0-windows result recorded | Build logs and exit codes |
| P0-01-C | Every `[UNVERIFIED-API]` member confirmed or corrected | Table in the report |
| P0-01-D | Read-only attach and identify succeed (smoke exit code 0) | Smoke JSON |
| P0-01-E | Fixture SHA-256 identical before, during and after; protected state identical; ETABS process set unchanged | Smoke JSON and `Get-FileHash` |
| P0-01-F | Wrong-model and no-ETABS negative tests return BLOCKED | Smoke JSON ×2 |
| P0-01-G | Unit and architecture tests pass on Windows | TRX file |

Commit the evidence under `evidence/P0-01/windows-<ETABS version>/`. Never commit `.EDB` files, CSI binaries or proprietary model content.
