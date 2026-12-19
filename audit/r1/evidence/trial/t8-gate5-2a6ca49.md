# Bearing, sliding, overturning and uplift (engine under DR-09)

TEST-ONLY parameters. 600 random footings, 400 with the water table above the base, half with surcharge, one in four with column tension in the EQU combination. Left out for no compression-only equilibrium: 0 SLS, 0 ULS.

| Check (U) | Agree | Worst relative difference |
|---|---|---|
| EQU overturning | 2400/2400 | 6.3E-16 |
| GT01 SLS | 600/600 | 1.7E-12 |
| GT01 ULS | 600/600 | 4.5E-16 |
| GT02 drained | 400/400 | 5.5E-16 |
| GT02 undrained | 200/200 | 6.9E-14 |
| UPL uplift | 600/600 | 4.1E-16 |

Engine status: EQU overturning Fail 320; EQU overturning NotVerified 2080; GT01 SLS Fail 368; GT01 SLS NotVerified 232; GT01 ULS Fail 36; GT01 ULS NotVerified 430; GT01 ULS Pass 134; GT02 drained Pass 400; GT02 undrained Fail 40; GT02 undrained Pass 160; UPL uplift Fail 83; UPL uplift NotVerified 517.

Favourable factors in EQU: 288 footings had a permanent factor of 1.35 or a factored surcharge on the stabilising side (93 by surcharge only). Engine note or warning in 0; PASS in 0. Against permanent 0.9 and surcharge 0, overturning U is up to 1.86 times higher, and U crosses 1.0 in 5.

Gate 5: 446 of 600 outside overhang/h 2.0.

- inside, other check, Blocked: 214
- inside, other check, Fail: 145
- inside, other check, NotVerified: 898
- inside, other check, Pass: 1361
- inside, pressure check, Blocked: 10
- inside, pressure check, Fail: 279
- inside, pressure check, NotApplicable: 154
- inside, pressure check, NotVerified: 1015
- inside, pressure check, Pass: 1930
- outside, other check, Blocked: 762
- outside, other check, Fail: 633
- outside, other check, NotVerified: 2465
- outside, other check, Pass: 3722
- outside, pressure check, Blocked: 22
- outside, pressure check, Fail: 3959
- outside, pressure check, NotApplicable: 446
- outside, pressure check, NotVerified, note: 5385
