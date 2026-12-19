# Cover, spacing, steel limits, starters, top bars and laps (engine 045b7dd)

TEST-ONLY parameters. 600 random layouts, two in three with top bars, one in five with bottom bars declared in poor bond.

| Check (U) | Agree | Worst relative difference |
|---|---|---|
| (laps with good bond everywhere) | 600/600 | 0.0E+0 |
| RC02 cover | 1000/1000 | 0.0E+0 |
| RC12 laps (bottom, good bond) | 160/160 | 3.3E-16 |
| RC12 laps (top bars or poor bond) | 71/440 | 3.3E-16 |
| RC12 spacing | 2000/2000 | 0.0E+0 |
| RC12 starters | 427/427 | 2.2E-16 |
| RC12 top bars | 800/800 | 5.6E-16 |
| RC13 A_s,max | 1200/1200 | 6.7E-16 |
| RC13 A_s,min | 2000/2000 | 3.3E-16 |

Starter embedment longer than the depth available: 173, engine BLOCKED in 173.

Laps: the engine U is below the oracle in 369 layouts, by a factor of up to 1.429. In 47 the engine reports PASS where the oracle gives U > 1 (18 because of bottom bars declared in poor bond, 29 because of top bars only).

Disagreements (first 3 per check):

- D0 RC12 laps (top bars or poor bond): oracle 3.689543, engine 2.58268 (Fail: U = 2.582680261800963 > 1.0.) laps in footing bars
- D2 RC12 laps (top bars or poor bond): oracle 1.705364, engine 1.193755 (Fail: U = 1.1937548757448628 > 1.0.) laps in footing bars
- D4 RC12 laps (top bars or poor bond): oracle 2.411499, engine 1.688049 (Fail: U = 1.6880490450366996 > 1.0.) laps in footing bars
