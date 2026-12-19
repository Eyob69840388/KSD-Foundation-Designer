# Bearing, sliding, overturning and uplift (engine 5e4c687)

TEST-ONLY parameters. 600 random footings, 400 with the water table above the base, half with surcharge, three in seven with the stem weight added by KSD, one in four with column tension in the EQU combination. Left out for no compression-only equilibrium: 0 SLS, 0 ULS.

| Check (U) | Agree | Worst relative difference |
|---|---|---|
| EQU overturning | 2400/2400 | 6.3E-16 |
| GT01 SLS | 600/600 | 1.4E-12 |
| GT01 ULS | 600/600 | 4.4E-16 |
| GT02 drained | 400/400 | 5.3E-16 |
| GT02 undrained | 200/200 | 6.9E-14 |
| UPL uplift | 600/600 | 4.1E-16 |

Engine status: EQU overturning Fail 318; EQU overturning NotVerified 2082; GT01 SLS Fail 368; GT01 SLS NotVerified 232; GT01 ULS Fail 37; GT01 ULS NotVerified 430; GT01 ULS Pass 133; GT02 drained Pass 400; GT02 undrained Fail 40; GT02 undrained Pass 160; UPL uplift Fail 81; UPL uplift NotVerified 519.

Favourable factors in EQU: 288 footings had a permanent factor of 1.35 or a factored surcharge on the stabilising side (93 by surcharge only). Engine note or warning in 0; PASS in 0. Against permanent 0.9 and surcharge 0, overturning U is up to 1.86 times higher, and U crosses 1.0 in 5.

Gate 5: 446 of 600 outside overhang/h 2.0.

- inside, other check, Blocked: 214
- inside, other check, Fail: 144
- inside, other check, NotVerified: 899
- inside, other check, Pass: 1361
- inside, pressure check, Blocked: 10
- inside, pressure check, Fail: 282
- inside, pressure check, NotApplicable: 154
- inside, pressure check, NotVerified: 1015
- inside, pressure check, Pass: 1927
- outside, other check, Blocked: 761
- outside, other check, Fail: 630
- outside, other check, NotVerified: 2468
- outside, other check, Pass: 3723
- outside, pressure check, Blocked: 21
- outside, pressure check, Fail: 3966
- outside, pressure check, NotApplicable: 446
- outside, pressure check, NotVerified, note: 5379
