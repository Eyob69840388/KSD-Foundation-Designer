# R1 gate 4 impact study (analysis only)

Counts the punching verdicts for the auditor's 40-case sweep plus rows 3.3 and 8.8 under different scope rules. It changes no production behaviour and is not in the product solution. Write-up: `docs/eng/R1-corrections/W11-Gate4-Impact-Study.md`.

```
dotnet run --project tools/r1-gate4-impact -- evidence/r1-corrections/w11/gate4-impact.md
```

The case generator and fixture values are copied from the auditor's `Wp1Punching.cs` (branch `audit/r1-independent-acceptance`). The auditor's oracle is referenced unmodified.
