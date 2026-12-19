# Cover, spacing, steel limits, starters, top bars and laps (engine 7615bc7)

TEST-ONLY parameters. 600 random layouts, two in three with top bars, one in five with bottom bars declared in poor bond.

| Check (U) | Agree | Worst relative difference |
|---|---|---|
| (laps with good bond everywhere) | 231/600 | 0.0E+0 |
| RC02 cover | 1000/1000 | 0.0E+0 |
| RC12 laps (bottom, good bond) | 160/160 | 3.3E-16 |
| RC12 laps (top bars or poor bond) | 440/440 | 6.7E-16 |
| RC12 spacing | 2000/2000 | 0.0E+0 |
| RC12 starters | 427/427 | 2.2E-16 |
| RC12 top bars | 800/800 | 5.6E-16 |
| RC13 A_s,max | 1200/1200 | 6.7E-16 |
| RC13 A_s,min | 2000/2000 | 3.3E-16 |

Starter embedment longer than the depth available: 173, engine BLOCKED in 173.

Laps: the engine U is below the oracle in 0 layouts, by a factor of up to 1.000. In 0 the engine reports PASS where the oracle gives U > 1 (0 because of bottom bars declared in poor bond, 0 because of top bars only).
