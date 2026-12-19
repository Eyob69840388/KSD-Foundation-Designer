# T9, T10 and storage (engine 5e4c687)

TEST-ONLY parameters unless stated.

## Stem weight (CI-10)

- 300 random columns. Added by KSD against the same weight put into the support reaction by hand: 10200/10200 records agree (U and status). RC09 leaves the added weight out: 300/300.
- Not declared: U equals the "included" result in 10800/10800 records; 6912 records carry the open item; 2271 records still PASS, in: RC02-COVER, RC09-INTERFACE-SHEAR, RC12-SPACING, RC13-REINF-LIMITS.

## Crack width on quasi-permanent combinations (CI-7)

- 300/300 random sets of four SLS combinations: RC11 uses exactly the quasi-permanent ones and GT01-SLS uses all four. No quasi-permanent combination: 86 sets, 0 with RC11 PASS.

## Unmapped combinations (CI-5)

- 400/400 random imports: open items are exactly the combinations neither mapped nor acknowledged, and the import is complete only without them. An acknowledgement that names an unknown combination blocks the import. Footings with such an open item that show any summary PASS: 0.

## Method B by profile (T9)

- 200 footings. Production profile: Method B used in 0, bottom-bar anchorage or footing PASS in 0; P33 value none (Unresolved), P34 value none (Unresolved). TEST-ONLY profile: Method B used in 200, final PASS in 0.
- Profiles offered without the test switch: ETH-EC-2015.

## Save, close and reopen (T4, T10)

- 40/40 foundations reload with the identical G_k (bit by bit, null and 0 kept apart), source text and SLS type. 40/40 designs are identical after reload; stale after reload: 0. Stem declaration: False (stored False).
- Version 1 file: G_k declared in 0 of 40 foundations (expected 0).
