# DR-09, T2: production punching against the auditor's brute force

| Set | Convention | Agree within 1e-4 | Out of scope | Auditor PASS / FAIL | Engine PASS / FAIL | Verdict differs | Engine lower by > 1e-4 | Worst rel. diff |
|---|---|---|---|---|---|---|---|---|
| 40 sweep | Centroid, larger k | 40/40 | 0 | 36 / 4 | 36 / 4 | 0 | 0 | 1.9E-8 |
| 160 moment | Centroid, larger k | 160/160 | 0 | 119 / 41 | 119 / 41 | 0 | 0 | 9.9E-7 |
| 600 narrow | Centroid, larger k | 600/600 | 0 | 346 / 254 | 346 / 254 | 0 | 0 | 4.2E-7 |
| Rows 3.3, 8.8 | Centroid, larger k | 1/1 | 0 | 1 / 0 | 1 / 0 | 0 | 0 | 9.2E-9 |
| 300 random H and M | Centroid, larger k | 300/300 | 0 | 205 / 95 | 205 / 95 | 0 | 0 | 1.0E-6 |
| 300 narrow with moment | Centroid, larger k | 300/300 | 0 | 127 / 173 | 127 / 173 | 0 | 0 | 9.9E-7 |

Production RC06 differs from the evaluated method in 0 cases. 

RC07 β on the column face: 1401/1401 agree within 1e-5, worst 3.6E-9.

Largest differences:

- 
