# r1-gate4-v2

Analysis-only benchmarks for the inactive gate 4 candidate v2 (`EccentricPunchingCandidateV2`). Not part of the solution. ETABS is not used.

```
dotnet run --project tools/r1-gate4-v2 -- <output file>
```

- Sets: the auditor's 40-case sweep, its 160 moment cases, its 600 narrow footings, and rows 3.3 and 8.8.
- The case generators and the reference search follow the auditor's probes on `audit/r1-independent-acceptance`. The auditor's files are not modified.
- Results: `evidence/r1-corrections/n4/gate4-v2.md`. Explanation: `docs/eng/R1-corrections/W13-Gate4-Candidate-v2.md`.
