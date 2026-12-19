# Bearing, sliding, overturning and uplift (engine 045b7dd)

TEST-ONLY parameters. 600 random footings, 400 with the water table above the base, half with surcharge, one in four with column tension in the EQU combination. Left out for no compression-only equilibrium: 0 SLS, 0 ULS.

| Check (U) | Agree | Worst relative difference |
|---|---|---|
| EQU overturning | 2400/2400 | 6.3E-16 |
| GT01 SLS | 600/600 | 1.4E-12 |
| GT01 ULS | 600/600 | 4.5E-16 |
| GT02 drained | 400/400 | 5.5E-16 |
| GT02 undrained | 200/200 | 6.9E-14 |
| UPL uplift | 600/600 | 4.1E-16 |

Engine status: EQU overturning Fail 320; EQU overturning NotVerified 2080; GT01 SLS Fail 339; GT01 SLS NotVerified 261; GT01 ULS Fail 36; GT01 ULS NotVerified 19; GT01 ULS Pass 545; GT02 drained Pass 400; GT02 undrained Fail 40; GT02 undrained Pass 160; UPL uplift Fail 83; UPL uplift NotVerified 517.

Favourable factors in EQU: 288 footings had a permanent factor of 1.35 or a factored surcharge on the stabilising side (93 by surcharge only). Engine note or warning in 0; PASS in 0. Against permanent 0.9 and surcharge 0, overturning U is up to 1.86 times higher, and U crosses 1.0 in 5.
