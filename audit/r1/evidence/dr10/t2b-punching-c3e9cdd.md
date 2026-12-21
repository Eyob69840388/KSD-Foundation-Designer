# DR-10, T2b: edge-column rule only for asymmetric cuts

Own brute force. The footing edges crossed by the 2d outline are found by walking the outline. TEST-ONLY parameters.

| Set | Production agrees within 1e-4 | Out of scope | Rule on all cuts (before): PASS / FAIL | Ruling (own test): PASS / FAIL | Production: PASS / FAIL | Cases where the own test applies the rule | Worst rel. diff |
|---|---|---|---|---|---|---|---|
| 160 moment | 160/160 | 0 | 119 / 41 | 136 / 24 | 136 / 24 | 0 | 1.5E-8 |
| 40 sweep, concentric | 40/40 | 0 | 36 / 4 | 36 / 4 | 36 / 4 | 0 | 1.9E-8 |
| 600 narrow, concentric | 600/600 | 0 | 346 / 254 | 346 / 254 | 346 / 254 | 0 | 4.2E-7 |
| Rows 3.3, 8.8 | 1/1 | 0 | 1 / 0 | 1 / 0 | 1 / 0 | 0 | 9.2E-9 |
| 300 random H and M | 300/300 | 0 | 200 / 100 | 231 / 69 | 231 / 69 | 0 | 2.8E-8 |
| 300 narrow with moment | 300/300 | 0 | 128 / 172 | 168 / 132 | 168 / 132 | 0 | 1.3E-5 |

## Every case whose FAIL came only from the rule

In brackets: M_x, M_y in kNm. 'No soil relief': the soil moment inside the perimeter is not deducted. 'With offset': the open shapes also carry the moment from the distance between the column and the centroid of the perimeter (sensitivity, not required by the decision).

| Case | Edges crossed by the 2d outline | U before (own) | U now (own) | U production | Status | No soil relief | With offset |
|---|---|---|---|---|---|---|---|
| S09 (0, 92) | -x +x | 1.0329 (one edge, u1*) | 0.6834 (closed) | 0.6834 | Pass | 0.6897 | 0.7332 |
| S09 (64, 64) | -x +x | 1.0638 (one edge, u1*) | 0.7117 (closed) | 0.7117 | Pass | 0.7190 | 0.7573 |
| S09 (28, -92) | -x +x | 1.0501 (one edge, u1*) | 0.7060 (closed) | 0.7060 | Pass | 0.7134 | 0.7526 |
| S16 (0, 283) | -x +x -y +y | 1.0265 (corner shape, u1*) | 0.4822 (closed) | 0.4822 | Pass | 0.4848 | 0.4931 |
| S16 (283, 0) | -x +x -y +y | 1.0358 (corner shape, u1*) | 0.4640 (closed) | 0.4640 | Pass | 0.4654 | 0.4850 |
| S16 (198, 198) | -x +x -y +y | 1.0538 (corner shape, u1*) | 0.4968 (closed) | 0.4968 | Pass | 0.4994 | 0.5069 |
| S16 (85, -283) | -x +x -y +y | 1.0449 (corner shape, u1*) | 0.4972 (closed) | 0.4972 | Pass | 0.5001 | 0.5052 |
| S33 (167, 167) | -y +y | 1.0014 (one edge, u1*) | 0.6986 (closed) | 0.6986 | NotVerified | 0.7012 | 0.7077 |
| S33 (72, -239) | -y +y | 1.0072 (one edge, u1*) | 0.6902 (closed) | 0.6902 | NotVerified | 0.6924 | 0.6990 |
| EDGE-OUT (0, 125) | -x +x -y +y | 1.3109 (corner shape, u1*) | 0.6088 (closed) | 0.6088 | Pass | 0.6123 | 0.6522 |
| EDGE-OUT (125, 0) | -x +x -y +y | 1.3109 (corner shape, u1*) | 0.6088 (closed) | 0.6088 | Pass | 0.6123 | 0.6522 |
| EDGE-OUT (87, 87) | -x +x -y +y | 1.3413 (corner shape, u1*) | 0.6400 (closed) | 0.6400 | Pass | 0.6447 | 0.6769 |
| EDGE-OUT (37, -125) | -x +x -y +y | 1.3337 (corner shape, u1*) | 0.6322 (closed) | 0.6322 | Pass | 0.6366 | 0.6707 |
| VMIN (0, 283) | -x +x -y +y | 1.2779 (corner shape, u1*) | 0.5920 (closed) | 0.5920 | Pass | 0.5950 | 0.6293 |
| VMIN (283, 0) | -x +x -y +y | 1.2779 (corner shape, u1*) | 0.5920 (closed) | 0.5920 | Pass | 0.5950 | 0.6293 |
| VMIN (198, 198) | -x +x -y +y | 1.3071 (corner shape, u1*) | 0.6230 (closed) | 0.6230 | Pass | 0.6270 | 0.6531 |
| VMIN (85, -283) | -x +x -y +y | 1.2998 (corner shape, u1*) | 0.6153 (closed) | 0.6153 | Pass | 0.6190 | 0.6471 |
| 300 random H and M: S09 (0, -24) | -x +x | 1.0116 (one edge, u1*) | 0.6257 (closed) | 0.6257 | Pass | 0.6275 | 0.6818 |
| 300 random H and M: EDGE-OUT (-83, -54) | -x +x -y +y | 1.3212 (corner shape, u1*) | 0.6248 (closed) | 0.6248 | Pass | 0.6284 | 0.6589 |
| 300 random H and M: VMIN (0, 37) | -x +x -y +y | 1.2132 (corner shape, u1*) | 0.5258 (closed) | 0.5258 | Pass | 0.5262 | 0.5774 |
| 300 random H and M: S09 (-50, -24) | -x +x | 1.0703 (one edge, u1*) | 0.6992 (closed) | 0.6992 | Pass | 0.7025 | 0.7163 |
| 300 random H and M: S16 (-89, -43) | -x +x -y +y | 1.0705 (corner shape, u1*) | 0.4793 (closed) | 0.4793 | Pass | 0.4815 | 0.4869 |
| 300 random H and M: S33 (211, -58) | -y +y | 1.0172 (one edge, u1*) | 0.7325 (closed) | 0.7325 | NotVerified | 0.7357 | 0.7325 |
| 300 random H and M: EDGE-OUT (-28, -58) | -x +x -y +y | 1.2283 (corner shape, u1*) | 0.5879 (closed) | 0.5879 | Pass | 0.5879 | 0.6152 |
| 300 random H and M: VMIN (-317, 195) | -x +x -y +y | 1.3901 (corner shape, u1*) | 0.6835 (closed) | 0.6835 | Pass | 0.6892 | 0.6937 |
| 300 random H and M: S09 (-70, 71) | -x +x | 1.0827 (one edge, u1*) | 0.7380 (closed) | 0.7380 | Pass | 0.7456 | 0.7667 |
| 300 random H and M: S16 (0, 36) | -x +x -y +y | 1.0238 (corner shape, u1*) | 0.4508 (closed) | 0.4508 | Pass | 0.4522 | 0.4652 |
| 300 random H and M: S33 (-107, 195) | -y +y | 1.0191 (one edge, u1*) | 0.7170 (closed) | 0.7170 | NotVerified | 0.7196 | 0.7170 |
| 300 random H and M: EDGE-OUT (0, 50) | -x +x -y +y | 1.2169 (corner shape, u1*) | 0.5651 (closed) | 0.5651 | Pass | 0.5651 | 0.6004 |
| 300 random H and M: VMIN (-86, -182) | -x +x -y +y | 1.3298 (corner shape, u1*) | 0.6176 (closed) | 0.6176 | Pass | 0.6214 | 0.6436 |
| 300 random H and M: S09 (0, -60) | -x +x | 1.0387 (one edge, u1*) | 0.6772 (closed) | 0.6772 | Pass | 0.6831 | 0.7214 |
| 300 random H and M: S16 (-290, 86) | -x +x -y +y | 1.1025 (corner shape, u1*) | 0.5082 (closed) | 0.5082 | Pass | 0.5106 | 0.5152 |
| 300 random H and M: EDGE-OUT (-59, -69) | -x +x -y +y | 1.3980 (corner shape, u1*) | 0.6546 (closed) | 0.6546 | Pass | 0.6599 | 0.6798 |
| 300 random H and M: VMIN (0, 10) | -x +x -y +y | 1.2462 (corner shape, u1*) | 0.5384 (closed) | 0.5384 | Pass | 0.5393 | 0.5842 |
| 300 random H and M: S09 (80, -22) | -x +x | 1.0764 (one edge, u1*) | 0.7098 (closed) | 0.7098 | Pass | 0.7164 | 0.7498 |
| 300 random H and M: S16 (259, -103) | -x +x -y +y | 1.0901 (corner shape, u1*) | 0.5179 (closed) | 0.5179 | Pass | 0.5209 | 0.5179 |
| 300 random H and M: EDGE-OUT (133, 47) | -x +x -y +y | 1.3235 (corner shape, u1*) | 0.6659 (closed) | 0.6659 | Pass | 0.6690 | 0.6731 |
| 300 random H and M: VMIN (226, -99) | -x +x -y +y | 1.2800 (corner shape, u1*) | 0.6366 (closed) | 0.6366 | Pass | 0.6384 | 0.6366 |
| 300 random H and M: S09 (-60, -70) | -x +x | 1.0524 (one edge, u1*) | 0.7243 (closed) | 0.7243 | Pass | 0.7289 | 0.7516 |
| 300 random H and M: S16 (0, -155) | -x +x -y +y | 1.0131 (corner shape, u1*) | 0.4580 (closed) | 0.4580 | Pass | 0.4598 | 0.4745 |
| 300 random H and M: EDGE-OUT (0, -67) | -x +x -y +y | 1.3040 (corner shape, u1*) | 0.5875 (closed) | 0.5875 | Pass | 0.5901 | 0.6323 |
| 300 random H and M: VMIN (-121, -84) | -x +x -y +y | 1.2312 (corner shape, u1*) | 0.5862 (closed) | 0.5862 | Pass | 0.5867 | 0.6047 |
| 300 random H and M: S09 (0, -58) | -x +x | 1.0050 (one edge, u1*) | 0.6573 (closed) | 0.6573 | Pass | 0.6579 | 0.6945 |
| 300 random H and M: S16 (305, -225) | -x +x -y +y | 1.0793 (corner shape, u1*) | 0.5333 (closed) | 0.5333 | Pass | 0.5355 | 0.5333 |
| 300 random H and M: EDGE-OUT (12, -103) | -x +x -y +y | 1.2681 (corner shape, u1*) | 0.6046 (closed) | 0.6046 | Pass | 0.6062 | 0.6362 |
| 300 random H and M: VMIN (0, -198) | -x +x -y +y | 1.3233 (corner shape, u1*) | 0.6044 (closed) | 0.6044 | Pass | 0.6078 | 0.6325 |
| 300 random H and M: S09 (-62, -76) | -x +x | 1.0897 (one edge, u1*) | 0.7513 (closed) | 0.7513 | Pass | 0.7608 | 0.7848 |
| 300 random H and M: S16 (315, -56) | -x +x -y +y | 1.0434 (corner shape, u1*) | 0.4850 (closed) | 0.4850 | Pass | 0.4863 | 0.4851 |
| 300 narrow with moment: N0 (-28, -28) | -x +x -y +y | 1.0791 (corner shape, u1*) | 0.5031 (closed) | 0.5031 | Pass | 0.5074 | 0.5583 |
| 300 narrow with moment: N4 (103, -33) | -x +x -y +y | 1.3859 (corner shape, u1*) | 0.6369 (closed) | 0.6369 | Pass | 0.6406 | 0.6658 |
| 300 narrow with moment: N8 (82, 93) | -y +y | 1.1457 (one edge, u1*) | 0.7667 (closed) | 0.7667 | Pass | 0.7772 | 0.8412 |
| 300 narrow with moment: N11 (52, -101) | -x +x -y +y | 1.3137 (corner shape, u1*) | 0.6275 (closed) | 0.6275 | Pass | 0.6331 | 0.6677 |
| 300 narrow with moment: N17 (-15, 17) | -y +y | 1.5030 (one edge, u1*) | 0.8954 (closed) | 0.8954 | NotVerified | 0.8975 | 1.0537 |
| 300 narrow with moment: N20 (-47, -2) | -y +y | 1.3525 (one edge, u1*) | 0.7971 (closed) | 0.7971 | NotVerified | 0.8011 | 0.8861 |
| 300 narrow with moment: N27 (-31, 33) | -y +y | 1.3853 (one edge, u1*) | 0.8511 (edge) | 0.8511 | NotVerified | 0.8931 | 1.0222 |
| 300 narrow with moment: N42 (-1, 58) | -x +x -y +y | 1.0266 (corner shape, u1*) | 0.4828 (closed) | 0.4828 | Pass | 0.4866 | 0.5653 |
| 300 narrow with moment: N54 (-173, 75) | -y +y | 1.4016 (one edge, u1*) | 0.9247 (closed) | 0.9247 | Pass | 0.9330 | 0.9731 |
| 300 narrow with moment: N56 (-80, -244) | -y +y | 1.1749 (one edge, u1*) | 0.7983 (edge) | 0.7983 | NotVerified | 0.8354 | 0.9466 |
| 300 narrow with moment: N59 (182, -47) | -y +y | 1.1948 (one edge, u1*) | 0.8125 (edge) | 0.8125 | NotVerified | 0.8935 | 0.9365 |
| 300 narrow with moment: N66 (172, 150) | -x +x -y +y | 1.8252 (corner shape, u1*) | 0.8846 (closed) | 0.8846 | Pass | 0.8954 | 0.9519 |
| 300 narrow with moment: N73 (-6, -29) | -y +y | 1.0394 (one edge, u1*) | 0.9104 (edge) | 0.9104 | NotVerified | 0.9174 | 0.9104 |
| 300 narrow with moment: N84 (-156, -159) | -y +y | 1.3974 (one edge, u1*) | 0.8817 (closed) | 0.8817 | NotVerified | 0.9143 | 0.9855 |
| 300 narrow with moment: N102 (82, -95) | -x +x -y +y | 1.1882 (corner shape, u1*) | 0.5643 (closed) | 0.5643 | Pass | 1.4552 | 0.5785 |
| 300 narrow with moment: N116 (-26, -41) | -y +y | 1.0450 (one edge, u1*) | 0.6428 (closed) | 0.6428 | Pass | 0.6467 | 0.7155 |
| 300 narrow with moment: N118 (68, -64) | -x +x -y +y | 1.7006 (corner shape, u1*) | 0.8361 (closed) | 0.8361 | Pass | 0.8446 | 0.8790 |
| 300 narrow with moment: N126 (-17, -48) | -y +y | 1.0161 (one edge, u1*) | 0.6237 (closed) | 0.6237 | Pass | 0.6274 | 0.7065 |
| 300 narrow with moment: N138 (165, -158) | -x +x -y +y | 1.3861 (corner shape, u1*) | 0.6786 (closed) | 0.6786 | Pass | 1.5739 | 0.6851 |
| 300 narrow with moment: N146 (45, 64) | -x +x -y +y | 1.3321 (corner shape, u1*) | 0.6040 (closed) | 0.6040 | Pass | 0.6068 | 0.6525 |
| 300 narrow with moment: N154 (50, 104) | -x +x -y +y | 1.4252 (corner shape, u1*) | 0.6834 (closed) | 0.6834 | Pass | 0.6933 | 0.7430 |
| 300 narrow with moment: N156 (75, 80) | -y +y | 1.5304 (one edge, u1*) | 0.9745 (edge) | 0.9745 | NotVerified | 1.0152 | 1.1320 |
| 300 narrow with moment: N158 (152, 273) | -y +y | 1.6203 (one edge, u1*) | 0.9761 (closed) | 0.9761 | NotVerified | 0.9816 | 1.1618 |
| 300 narrow with moment: N168 (-215, 163) | -y +y | 1.2593 (one edge, u1*) | 0.7865 (closed) | 0.7865 | Pass | 0.8230 | 0.8960 |
| 300 narrow with moment: N172 (-120, -7) | -y +y | 1.3885 (one edge, u1*) | 0.8671 (closed) | 0.8671 | Pass | 0.8701 | 0.9509 |
| 300 narrow with moment: N184 (21, -83) | -y +y | 1.3096 (one edge, u1*) | 0.8277 (closed) | 0.8277 | NotVerified | 0.8348 | 0.9186 |
| 300 narrow with moment: N193 (30, -45) | -y +y | 1.1086 (one edge, u1*) | 0.8688 (edge) | 0.8688 | NotVerified | 0.9062 | 0.9172 |
| 300 narrow with moment: N195 (-29, 51) | -x +x -y +y | 1.1148 (corner shape, u1*) | 0.5062 (closed) | 0.5062 | Pass | 0.5077 | 0.6002 |
| 300 narrow with moment: N201 (-69, -47) | -x +x -y +y | 1.2929 (corner shape, u1*) | 0.5944 (closed) | 0.5944 | Pass | 0.5978 | 0.6427 |
| 300 narrow with moment: N230 (-101, -171) | -x +x -y +y | 1.5029 (corner shape, u1*) | 0.7007 (closed) | 0.7007 | Pass | 0.7043 | 0.7242 |
| 300 narrow with moment: N241 (-46, -29) | -y +y | 1.0080 (one edge, u1*) | 0.6295 (closed) | 0.6295 | Pass | 0.6370 | 0.6861 |
| 300 narrow with moment: N243 (40, 25) | -y +y | 1.1605 (one edge, u1*) | 0.6678 (closed) | 0.6678 | Pass | 0.6697 | 0.7411 |
| 300 narrow with moment: N258 (-121, -83) | -y +y | 1.0951 (one edge, u1*) | 0.7845 (edge) | 0.7845 | NotVerified | 0.8741 | 0.8879 |
| 300 narrow with moment: N260 (25, 105) | -y +y | 1.5174 (one edge, u1*) | 0.9082 (closed) | 0.9082 | NotVerified | 0.9139 | 1.0480 |
| 300 narrow with moment: N266 (-68, -12) | -x +x -y +y | 1.3188 (corner shape, u1*) | 0.6091 (closed) | 0.6091 | Pass | 0.6144 | 0.6779 |
| 300 narrow with moment: N270 (-100, -96) | -x +x -y +y | 1.1900 (corner shape, u1*) | 0.5697 (closed) | 0.5697 | Pass | 0.5944 | 0.6293 |
| 300 narrow with moment: N274 (90, 85) | -y +y | 1.2759 (one edge, u1*) | 0.7569 (closed) | 0.7569 | Pass | 0.7597 | 0.7786 |
| 300 narrow with moment: N277 (-101, 120) | -x +x -y +y | 1.7122 (corner shape, u1*) | 0.8375 (closed) | 0.8375 | Pass | 0.8433 | 0.8636 |
| 300 narrow with moment: N288 (34, 215) | -y +y | 1.5347 (one edge, u1*) | 0.9184 (closed) | 0.9184 | NotVerified | 0.9201 | 1.0677 |
| 300 narrow with moment: N290 (63, 64) | -y +y | 1.2485 (one edge, u1*) | 0.7997 (edge) | 0.7997 | NotVerified | 0.8803 | 0.9563 |

Offset sensitivity in the concentric sets: 13 of 640 cases would go from U <= 1 to U > 1.

## The engine's asymmetry test, 20000 random column positions, 8 shapes each

Edges cut 0/1/2/3/4: 1884/4399/6130/5185/2402. Same answer 148551/160000; own test applies the rule in 28822. Engine misses 0. Engine applies it more often in 11449, of which 11449 are off-centre columns with both opposite edges cut at different distances (safe side).

Off-centre column (100 mm): RC06 BLOCKED in 40/40.
