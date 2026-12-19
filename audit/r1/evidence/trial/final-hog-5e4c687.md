# RC03 and RC11 in partial contact, with hogging (engine 5e4c687)

TEST-ONLY parameters. 600 random footings, one-axis eccentricity 0.10 to 0.42 of the length; partial contact in 475 (ULS) and 392 (SLS). One footing in three has no top steel. 0 sections with almost zero moment left out.

| Quantity | Agree | Worst relative difference |
|---|---|---|
| RC03 m_Ed, hogging | 468/468 | 1.9E-10 |
| RC03 m_Ed, sagging | 1932/1932 | 5.4E-11 |
| RC03 U, hogging | 312/312 | 4.4E-16 |
| RC03 U, sagging | 1932/1932 | 1.1E-12 |
| RC11 m_Ed, hogging | 390/390 | 3.9E-10 |
| RC11 m_Ed, sagging | 2010/2010 | 1.6E-11 |
| RC11 U, hogging | 257/257 | 3.9E-10 |
| RC11 U, sagging | 2010/2010 | 1.6E-11 |
| RC11 w_k, hogging | 203/203 | 1.1E-11 |
| RC11 w_k, hogging, wide spacing | 54/54 | 3.9E-10 |
| RC11 w_k, sagging | 1763/1763 | 1.3E-11 |
| RC11 w_k, sagging, wide spacing | 247/247 | 1.6E-11 |

Hogging sections: 468 ULS, 390 SLS. Hogging without top steel reported NOT VERIFIED with the missing top reinforcement: RC03 156/156, RC11 133/133. Wide spacing branch used in 301. Steel that does not yield: 0, engine BLOCKED in 0.
