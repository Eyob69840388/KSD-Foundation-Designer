# R1 delta probe (developer copy)

This is a copy of `audit/r1/probe/Program.cs` at `a4e07aa`, used to re-run the auditor's comparisons after the corrections. It runs against the **unmodified** `audit/r1/oracle`. The auditor's files are not changed.

**Two differences from the auditor's probe.** (2) In A3, a BLOCKED RC09 has no utilisation after AUD-R1-020; this copy prints NaN (counted as a disagreement) instead of throwing. No expected value or tolerance is changed. (1) In D2, a BLOCKED RC09 record carries no `sigma_n` or `v_Rdi` trace values. The auditor's probe throws at that point after CI-2, so this copy reports the status and its reason instead. Check with `diff audit/r1/probe/Program.cs tools/r1-delta-probe/Program.cs`.

**Expected values changed in R1-T11** (approved methods; tolerances unchanged): A3-GT01S and A5-GT01S × 1.07 (P5), A3-GT02 with γ_G,inf = 1.0 (P7), A3-RC10 on A_eff with k = 2.5 (P3). D3-formula is now an observation, because the engine uses the tabulated f_ctm (P8). Row A3-RC09 still expects the full N, which the engine refuses without a declared G_k.

**Run from the repository root (SDK 8, pinned by `global.json`):**

```
dotnet build tools/r1-delta-probe
dotnet run --project tools/r1-delta-probe --no-build -- evidence/r1-corrections/probe-delta.md
```

The output is under `evidence/r1-corrections/`.
