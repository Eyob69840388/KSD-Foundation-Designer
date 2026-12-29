# DR-16: bearing, sliding, overturning and uplift with the T3e stabilising factors (engine a56a70d)

TEST-ONLY parameters. 600 random footings, 400 with the water table above the base, half with surcharge, one in four with column tension in the EQU combination. Left out for no compression-only equilibrium: 0 SLS, 0 ULS.

| Check (U) | Agree | Worst relative difference |
|---|---|---|
| EQU overturning | 2400/2400 | 4.4E-16 |
| GT01 SLS | 0/600 | 0.0E+0 |
| GT01 ULS | 600/600 | 4.5E-16 |
| GT02 drained | 236/400 | 4.6E-16 |
| GT02 undrained | 196/200 | 6.9E-14 |
| UPL uplift | 600/600 | 4.0E-16 |

Engine status: EQU overturning Fail 351; EQU overturning NotVerified 2049; GT01 SLS Fail 368; GT01 SLS NotVerified 232; GT01 ULS Fail 36; GT01 ULS NotVerified 564; GT02 drained NotVerified 400; GT02 undrained Fail 40; GT02 undrained NotVerified 160; UPL uplift Fail 95; UPL uplift NotVerified 505.

Favourable factors in EQU: 288 footings had a permanent factor of 1.35 or a factored surcharge on the stabilising side (93 by surcharge only). Engine trace naming "favourable" in 0; PASS in 0. With the T3e factors, overturning U (engine = oracle above) is up to 1.86 times the 045b7dd value, and U crosses 1.0 in 5. Uplift U rises in 331 footings (max 1.86 times), crossing 1.0 in 12. Footings whose overturning trace shows gamma_G,stb = 0.9 and gamma_Q,stb = 0: 600 of 600.

Disagreements (first 12):

- G0 GT01 SLS: oracle 1.123293, engine 1.206684 (Fail: U = 1.2066838448360522 > 1.0.)
- G1 GT01 SLS: oracle 1.448382, engine 1.554483 (Fail: U = 1.5544832296574298 > 1.0.)
- G2 GT01 SLS: oracle 0.693053, engine 0.740441 (NotVerified: Screening only: U = 0.7404409173105895 ≤ 1.0 is not a final PASS; open: FEM required: overhang/h = 4.863 > 2.0, outside the domain of the rigid-footing method (gate 5, P5), stem weight declaration: do the support reactions include the concrete between the slab top and ground level? (CI-10).)
- G3 GT01 SLS: oracle 1.096159, engine 1.17289 (Fail: U = 1.1728900991399902 > 1.0.)
- G3 GT02 drained: oracle 0.098523, engine 0.104167 (NotVerified: Screening only: U = 0.10416715628466912 ≤ 1.0 is not a final PASS; open: stem weight declaration: do the support reactions include the concrete between the slab top and ground level? (CI-10).)
- G4 GT01 SLS: oracle 0.611509, engine 0.661251 (NotVerified: Screening only: U = 0.661250605384542 ≤ 1.0 is not a final PASS; open: FEM required: overhang/h = 2.075 > 2.0, outside the domain of the rigid-footing method (gate 5, P5), stem weight declaration: do the support reactions include the concrete between the slab top and ground level? (CI-10).)
- G5 GT01 SLS: oracle 1.802799, engine 1.935189 (Fail: U = 1.9351893774684308 > 1.0.)
- G6 GT01 SLS: oracle 0.853822, engine 0.91359 (NotVerified: Screening only: U = 0.9135897507310319 ≤ 1.0 is not a final PASS; open: FEM required: overhang/h = 4.73 > 2.0, outside the domain of the rigid-footing method (gate 5, P5), stem weight declaration: do the support reactions include the concrete between the slab top and ground level? (CI-10).)
- G7 GT01 SLS: oracle 1.47951, engine 1.57967 (Fail: U = 1.5796698893462935 > 1.0.)
- G8 GT01 SLS: oracle 1.261822, engine 1.355334 (Fail: U = 1.3553344304119734 > 1.0.)
- G9 GT01 SLS: oracle 1.069115, engine 1.151569 (Fail: U = 1.151568669059207 > 1.0.)
- G9 GT02 drained: oracle 0.045023, engine 0.047304 (NotVerified: Screening only: U = 0.047304241547889016 ≤ 1.0 is not a final PASS; open: stem weight declaration: do the support reactions include the concrete between the slab top and ground level? (CI-10).)
