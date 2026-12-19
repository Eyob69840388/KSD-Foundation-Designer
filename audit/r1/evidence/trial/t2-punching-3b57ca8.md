# DR-09, T2: production punching against the auditor's brute force

| Set | Convention | Agree within 1e-4 | Out of scope | Auditor PASS / FAIL | Engine PASS / FAIL | Verdict differs | Engine lower by > 1e-4 | Worst rel. diff |
|---|---|---|---|---|---|---|---|---|
| 40 sweep | Centroid, k(c1/2c2) | 40/40 | 0 | 36 / 4 | 36 / 4 | 0 | 0 | 1.9E-8 |
| 160 moment | Centroid, k(c1/2c2) | 150/160 | 0 | 121 / 39 | 119 / 41 | 2 | 4 | 1.5E-2 |
| 160 moment | Centroid, k(c2/2c1) | 152/160 | 0 | 121 / 39 | 119 / 41 | 2 | 0 | 1.5E-2 |
| 160 moment | Centroid, k(c2/c1) | 160/160 | 0 | 119 / 41 | 119 / 41 | 0 | 0 | 9.9E-7 |
| 600 narrow | Centroid, k(c1/2c2) | 600/600 | 0 | 346 / 254 | 346 / 254 | 0 | 0 | 4.2E-7 |
| Rows 3.3, 8.8 | Centroid, k(c1/2c2) | 1/1 | 0 | 1 / 0 | 1 / 0 | 0 | 0 | 9.2E-9 |
| Rows 3.3, 8.8 | Centroid, k(c2/2c1) | 1/1 | 0 | 1 / 0 | 1 / 0 | 0 | 0 | 9.2E-9 |
| Rows 3.3, 8.8 | Centroid, k(c2/c1) | 1/1 | 0 | 1 / 0 | 1 / 0 | 0 | 0 | 9.2E-9 |
| 300 random H and M | Centroid, k(c1/2c2) | 276/300 | 0 | 206 / 94 | 205 / 95 | 1 | 10 | 1.9E-2 |
| 300 random H and M | Centroid, k(c2/2c1) | 281/300 | 0 | 206 / 94 | 205 / 95 | 1 | 0 | 1.8E-2 |
| 300 random H and M | Centroid, k(c2/c1) | 300/300 | 0 | 205 / 95 | 205 / 95 | 0 | 0 | 1.0E-6 |
| 300 narrow with moment | Centroid, k(c1/2c2) | 179/300 | 0 | 127 / 173 | 127 / 173 | 0 | 25 | 2.0E-2 |
| 300 narrow with moment | Centroid, k(c2/2c1) | 188/300 | 0 | 128 / 172 | 127 / 173 | 1 | 0 | 1.1E-2 |
| 300 narrow with moment | Centroid, k(c2/c1) | 300/300 | 0 | 127 / 173 | 127 / 173 | 0 | 0 | 9.9E-7 |

RC07 β on the column face: 1401/1401 agree within 1e-5, worst 3.6E-9.

Largest differences:

- 160 moment, Centroid, k(c1/2c2), S32 (Mx 11.5, My -38.2): auditor 0.34731 (one edge, u1*), engine 0.34195 (OneEdge, u1*)
- 160 moment, Centroid, k(c1/2c2), S26 (Mx 73.3, My -244.3): auditor 0.46514 (one edge, u1*), engine 0.47192 (OneEdge, u1*)
- 160 moment, Centroid, k(c1/2c2), S33 (Mx 71.6, My -238.6): auditor 0.99348 (one edge, u1*), engine 1.00720 (OneEdge, u1*)
- 160 moment, Centroid, k(c1/2c2), S32 (Mx 26.7, My 26.7): auditor 0.34347 (one edge, u1*), engine 0.33971 (OneEdge, u1*)
- 160 moment, Centroid, k(c2/2c1), S26 (Mx 73.3, My -244.3): auditor 0.46514 (one edge, u1*), engine 0.47192 (OneEdge, u1*)
- 160 moment, Centroid, k(c2/2c1), S33 (Mx 71.6, My -238.6): auditor 0.99348 (one edge, u1*), engine 1.00720 (OneEdge, u1*)
- 160 moment, Centroid, k(c2/2c1), S26 (Mx 171, My 171): auditor 0.46549 (one edge, u1*), engine 0.47025 (OneEdge, u1*)
- 160 moment, Centroid, k(c2/2c1), S33 (Mx 167, My 167): auditor 0.99180 (one edge, u1*), engine 1.00140 (OneEdge, u1*)
- 300 random H and M, Centroid, k(c1/2c2), S32 (Mx 24.2, My -37.4): auditor 0.35303 (one edge, u1*), engine 0.34618 (OneEdge, u1*)
- 300 random H and M, Centroid, k(c1/2c2), S33 (Mx 266.8, My -262.5): auditor 1.01581 (one edge, u1*), engine 1.03402 (OneEdge, u1*)
- 300 random H and M, Centroid, k(c1/2c2), S32 (Mx -13.3, My -39.3): auditor 0.35492 (one edge, u1*), engine 0.34906 (OneEdge, u1*)
- 300 random H and M, Centroid, k(c1/2c2), S33 (Mx 63, My -218.8): auditor 0.98540 (one edge, u1*), engine 1.00092 (OneEdge, u1*)
- 300 random H and M, Centroid, k(c2/2c1), S33 (Mx 266.8, My -262.5): auditor 1.01581 (one edge, u1*), engine 1.03402 (OneEdge, u1*)
- 300 random H and M, Centroid, k(c2/2c1), S33 (Mx 63, My -218.8): auditor 0.98540 (one edge, u1*), engine 1.00092 (OneEdge, u1*)
- 300 random H and M, Centroid, k(c2/2c1), S33 (Mx 53.7, My 143.2): auditor 0.97669 (one edge, u1*), engine 0.99041 (OneEdge, u1*)
- 300 random H and M, Centroid, k(c2/2c1), S26 (Mx 171.6, My -213.8): auditor 0.47677 (one edge, u1*), engine 0.48316 (OneEdge, u1*)
- 300 narrow with moment, Centroid, k(c1/2c2), N184 (Mx 6.8, My 83.4): auditor 1.27895 (one edge, u1*), engine 1.30451 (OneEdge, u1*)
- 300 narrow with moment, Centroid, k(c1/2c2), N43 (Mx -15.4, My 59.7): auditor 0.82707 (one edge, u1*), engine 0.84269 (OneEdge, u1*)
- 300 narrow with moment, Centroid, k(c1/2c2), N17 (Mx 91, My -95.7): auditor 1.57038 (one edge, u1*), engine 1.59979 (OneEdge, u1*)
- 300 narrow with moment, Centroid, k(c1/2c2), N126 (Mx 40.5, My -70.7): auditor 1.02402 (one edge, u1*), engine 1.04178 (OneEdge, u1*)
- 300 narrow with moment, Centroid, k(c2/2c1), N233 (Mx -53.6, My 268.9): auditor 1.61130 (one edge, u1*), engine 1.62834 (OneEdge, u1*)
- 300 narrow with moment, Centroid, k(c2/2c1), N280 (Mx 4.5, My -140.1): auditor 2.78350 (one edge, u1*), engine 2.81178 (OneEdge, u1*)
- 300 narrow with moment, Centroid, k(c2/2c1), N161 (Mx 1.5, My -112.3): auditor 2.47212 (one edge, u1*), engine 2.49712 (OneEdge, u1*)
- 300 narrow with moment, Centroid, k(c2/2c1), N33 (Mx 15.4, My -45.4): auditor 0.77738 (one edge, u1*), engine 0.78461 (OneEdge, u1*)
