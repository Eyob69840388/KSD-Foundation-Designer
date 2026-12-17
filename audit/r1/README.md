# KSD-FD R1 independent audit

- **Baseline:** 9e8ecda; code 12f2c68.
- **Disposition:** **NOT QUALIFIED**.
- **Contents:** independent audit files only. No application source, tests or tolerances were changed. No standards text, models or confidential data are included.

## Files

| File | Purpose |
|---|---|
| `01-Audit-Report.md` | Report and disposition |
| `02-Findings-Register.md` | AUD-R1-001 … 015 |
| `03-Verification-Evidence.md` | Baseline, toolchain, oracle, probe results summary |
| `04-Compliance-Matrix.md` | Requirements compliance |
| `05-Release-Readiness.md` | Readiness assessment |
| `06-Corrective-Instructions.md` | Prioritized corrections CI-1 … CI-12 |
| `07-Native-ETABS-Acceptance.md` | Remaining native acceptance NA-01 … NA-11 |
| `oracle/` | Independent oracle (net8.0, no KSD references) |
| `probe/` | Drives the unmodified engine and compares it with the oracle |
| `evidence/probe-results.md` | Output of the probe |

## Reproduce

Run from the repository root, with .NET SDK 8. Pin it with a `global.json` outside the repository, or with `DOTNET_ROLL_FORWARD`; see AUD-R1-006.

```
dotnet build audit/r1/probe
dotnet run --project audit/r1/probe --no-build -- audit/r1/evidence/probe-results.md
```

The probe is not part of `KSD.FoundationDesigner.sln` and does not affect the product build or tests.
