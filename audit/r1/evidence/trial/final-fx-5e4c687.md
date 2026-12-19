# RC03 flexure and RC11 crack width with moments (engine 5e4c687)

TEST-ONLY parameters. 600 random footings in full contact (81 draws in partial contact left out), 2400 sections; 0 sections with zero or hogging moment left out. Half the footings use long-term crack data (k_t 0.4, E_c,eff 11 GPa).

| Quantity | Agree | Worst relative difference |
|---|---|---|
| RC03 m_Ed | 2400/2400 | 1.8E-15 |
| RC03 M_Rd | 2396/2396 | 6.7E-16 |
| RC03 U | 2396/2396 | 1.1E-15 |
| RC11 sigma_s | 2400/2400 | 2.4E-15 |
| RC11 U | 2400/2400 | 2.4E-15 |
| RC11 w_k | 2400/2400 | 2.4E-15 |

Steel that does not yield (expected BLOCKED): 4, engine BLOCKED in 4. Minimum steel governs RC03 in 1315 sections. M_Ed > M_Rd in 579. w_k above 0.3 mm in 1199; the engine reports FAIL in 1199 of them.
