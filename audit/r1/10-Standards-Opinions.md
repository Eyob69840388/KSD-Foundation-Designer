# Standards opinions: G7-1, AUD-R1-016 and AUD-R1-021

| | |
|---|---|
| From | KSD-FD-AUDITOR |
| Date | 2026-12-18 |
| Engine compared | `dev/r1-audit-corrections` @ e54f422 |
| Audit branch at start | 29adeb5 (the assignment expected 2884380; DR-04 and DR-05 were added since) |
| Numbers | `evidence/standards-opinions.md`, produced by `probe-std`. TEST-ONLY parameter values. |

## Source limitation: CES 149 could not be opened

The CES repository named in the assignment is empty (no commits on any branch, checked 2026-12-18), and no copy is on the audit PC. The clauses below were read in **EN 1992-1-1:2004 with corrigenda to 2010**, the text CES 149:2015 is based on, including Figures 9.13 and 6.15.

- For P33/P34, my WP5 check of 2026-12-17 recorded both values as matching CES 149 §9.8.2.2(3). That was a value check, made on a copy I no longer have.
- **Before any of these opinions is used to activate something, someone must confirm the CES 149 wording of the cited clauses.** Confidence is stated separately for EN and CES.

Independence: each opinion was formed from the clause before I read the developer's W04 and W08 documents. I had already read the W11 gate 4 study during DR-05, so B and C were not formed blind to it.

## Summary

| Task | Verdict | Confidence (EN text / CES) |
|---|---|---|
| A. G7-1: e = 0.15b, z_i = 0.9d | **PERMITTED**, with the conditions below | High / medium |
| B(a). Search only perimeters inside the footing | **NOT PERMITTED as a general rule**; it gives the right answer for concentric load in all 22 blocked sweep cases | High / medium |
| B(c). The present BLOCK | **OVER-RESTRICTION** for concentric load; keep it for eccentric load until gate 4 is decided | High / medium |
| C. Horizontal column shear | **UNCLEAR**: the standard does not state a lever. H should not be ignored. | High (that it is silent) / medium |

---

## A. G7-1: RC12 parameters P33 and P34

**Clause:** §9.8.2.2(3), with (1), (2), (5), Figure 9.13 and Eq. 9.13.

**Paraphrase.** The lever arms z_e and z_i are to follow from the compression zones that N_Ed and F_c need. As simplifications, z_e may use e = 0.15b, and z_i may be 0.9d. In Figure 9.13, e is measured inward from the column face and b is the column width in the direction considered.

**Verdict: PERMITTED.** These are permitted simplifications. The paragraph has no National Annex note, so they are not nationally determined values.

**Conditions**
1. They belong to the §9.8.2.2 model only: bottom-bar anchorage in footings with F_s = R·z_e/z_i. They are not a general lever arm for flexure or shear.
2. The compression zones must be plausible. The permission rests on that, so it should not be used where the column joint is partly in tension (see AUD-R1-022 and -024).
3. For straight bars, checking x = h/2 is also a permitted simplification, §9.8.2.2(5). With bends or other end anchorage, larger x may govern and must be checked.

The engine (`Detailing.FootingAnchorage`) follows the figure and Eq. 9.13.

**Numbers: F01-S550, recomputed independently.** 3 × 3 × 0.5 m, column 0.6 m, Ø16@100, C30/37, N 2100 kN, concentric. The Y direction governs.

| Quantity | Auditor | Developer's note |
|---|---|---|
| RC04 U, Method A (production today) | **1.036640** | 1.0366 |
| RC04 U, Method B | **0.893801** (engine: the same) | 0.8938 |
| RC12 at x = 250 mm | σ 93 MPa; l_bd 160 mm of 190 mm available; U 0.842 | |
| Mean stress under N_Ed on a 0.3b zone | 8.3 MPa, against f_cd 17 MPa | |

- For straight bars, x = h/2 is the worst position in this case. I checked every x up to the column face.
- The anchorage result is not sensitive to the two values: it still passes with e = 0.5b or with z_i = 0.8d. It fails only with both far from the clause (0.5b and 0.7d).

**Effect on production if accepted**
- Today RC12 is BLOCKED because P33/P34 are unresolved, so RC04 uses Method A.
- Accepting them lets RC12 evaluate, and RC04 then uses Method B by default. **S550 changes from a calculated FAIL (1.0366) to a calculated PASS (0.8938).**
- The formal verdict stays non-final while the other gates are open.

**Advice.** Accepting G7-1 does not by itself approve Method B. The use of actual bar stress for l_bd in A_sl (§6.2.2(1), Figure 6.3) is a separate question, G7-2. Because the code switches automatically, the PO should decide G7-1 and G7-2 together.

---

## B. AUD-R1-016: punching search when a perimeter reaches a free edge

**Clauses and paraphrase**
- **§6.4.4(2):** column bases are verified at control perimeters within 2d of the column. No exception is given for an edge.
- **§6.4.2(2):** perimeters nearer than 2d are to be considered where soil pressure opposes the load.
- **§6.4.2(4), Figure 6.15:** near an edge or corner, the perimeter runs to the edge, and the unsupported edge is not counted in its length, if this gives a shorter perimeter.
- **§6.4.2(5):** where the loaded area is nearer than d to an edge, special edge reinforcement is always required (§9.3.1.4).

### (a) May the search be limited to perimeters inside the footing?

**Not as a general rule.** The standard tells the designer how to treat a perimeter that meets an edge. It does not say to leave it out. Perimeters between the edge clearance and 2d must be checked with the edge excluded from u, or shown not to govern.

### (b) What if no perimeter lies fully inside?

While there is any concrete beyond the column face, some small perimeter lies inside. None does only where the column face is at the edge. Then the edge or corner perimeters of Figure 6.15 apply, with §6.4.3(4)–(5) for eccentricity and edge reinforcement under §6.4.2(5). The check is still required. "Not applicable" would be wrong.

### (c) Is the engine's BLOCK required?

**No. For concentric load it is an over-restriction:** the clause gives a method for these cases. It is safe, but the standard does not require it. For eccentric load the BLOCK should stay until gate 4 is decided.

### Numerical check

The search was repeated with perimeters cut by the edge. The numerical method reproduces the WP1 oracle to 4e-6 on the 18 cases that are not blocked.

| Set | Cases with cut perimeters | Cut perimeter governs | Largest U inside / cut |
|---|---|---|---|
| 40-case sweep, concentric | 22 | **0** | 0.603 / 0.312 |
| Same cases, four moment sets, moment reduced by the soil pressure inside the perimeter | 88 | **0** | 0.712 / 0.356 |
| Same, full moment on every perimeter | 88 | **24** (all U > 1) | 0.719 / 7.320 |
| 600 narrow footings, concentric (L/B up to 3.5, clearance 0.1d to 1.9d) | 600 | **471** | — |

- **For concentric load, all 22 blocked cases would PASS, and the inside search gives the governing value.**
- **It does not hold in general.** In 86 of the 600 narrow footings the inside search gives PASS while a cut perimeter gives FAIL. One-way shear at d also fails in all 86, so RC04 would catch them in this sample. That is a numerical observation, not a rule in the standard.
- **With moment, the result depends on EP-1.** The full column moment applied to a perimeter that shrinks to the footing corners gives meaningless values. Deducting the soil-pressure moment removes the problem, but §6.4.4(2) does not state that deduction.
- Three of the 22 cases (S06, S28, S30) have the column face nearer than d to an edge, so §6.4.2(5) applies. I found no RC06 output that says so.

### Recommended rule for the PO

1. For concentric load, replace the BLOCK by a search over all a ≤ 2d, with edge lengths excluded from u.
2. If an inside-only search is preferred, require RC04 to be evaluated and PASS, and record the limits of the evidence above.
3. Report the edge-reinforcement requirement when a column face is nearer than d to an edge.
4. Keep eccentric cases BLOCKED until EP-1 is decided.

---

## C. AUD-R1-021: horizontal column shear in punching (EP-6)

**Clauses and paraphrase**
- **§6.4.3(3), Eq. 6.38–6.39:** where the reaction is eccentric to the perimeter, the shear stress is increased by β, which uses the moment M_Ed transferred.
- **§6.4.4(2), Eq. 6.51:** the same for column bases.
- **§6.4.2(6):** the control section extends over the effective depth, at right angles to the slab's middle plane.

**Verdict: UNCLEAR.** The punching clauses do not mention a horizontal column force, and they do not say at which level M_Ed is taken. H is not a separate punching demand. It can enter only through M_Ed.

**Opinion from statics (not from a clause).** H acts at the slab top and the stresses it causes act over the slab depth, so taking moments about mid-depth adds H·t/2. For row 8.8, a free body of the part inside the governing perimeter supports this: M_int 225 and H·t/2 22.5, plus 4.1 from base friction and minus 8.9 from the soil pressure gradient, gives 242.7 kN·m, against 247.5 with H·t/2 alone.

| N, H, M_int | Option 1: M_int only | Option 2a: signed | Option 2b: magnitudes | **Recommended: larger of 1 and 2a** |
|---|---|---|---|---|
| 2100, 75, 225 | 0.9609 | 0.9749 | 0.9749 | **0.9749** |
| 2100, 75, −45 | 0.8501 | 0.8364 | 0.8639 | **0.8501** |
| 2500, 150, −90 | 1.0346 | 1.0071 | 1.0622 | **1.0346** |
| 2550, 150, −90 | 1.0542 | 1.0267 | 1.0818 | **1.0542** |
| 2100, 75, 0 | 0.8227 | 0.8364 | 0.8364 | **0.8364** |

- **Option 1** leaves out a real moment when H and M add. The difference is 1.5 % in row 8.8.
- **Option 2a** is the signed equilibrium, but it takes credit for H when it opposes M. The standard does not address that credit.
- **Option 2b** is safe, but adds effects that oppose each other within the same combination.
- **Recommendation for EP-6: M_Ed = max(|M_int|, |M_int + H·t/2|)**, applied per axis with signs from the same combination. No verdict in the table changes between the options.

The W01 gate, which BLOCKS on any H, is consistent with this until the eccentric method is approved.

---

## Register effect

| Item | Status after this opinion |
|---|---|
| G7-1 | Auditor's opinion: PERMITTED with conditions. Open until the CES wording is confirmed and the PO decides. |
| AUD-R1-016 | OPEN. The BLOCK is an over-restriction for concentric load; rule recommended above. |
| AUD-R1-021 | OPEN. Recommendation given for EP-6. |

Nothing here authorizes production use. ETABS was not used, and no developer branch was changed.

## Addendum, 2026-12-18: opinion B checked against the exact Figure 6.15 shape

The numbers in section B used the rounded perimeter clipped at the edge. Figure 6.15 instead runs the perimeter straight and square to the edge, which is shorter. I repeated the concentric check with that shape (`probe-ref`, evidence `delta/ref-n1-n2-n4-e54f422.md`).

| Set | Edge or corner perimeter governs | Inside PASS but edge or corner FAIL |
|---|---|---|
| 22 compact cases of the 40-case sweep | **0** (unchanged) | 0 |
| Other 18 cases | 0 | 0 |
| 600 narrow footings | 459 (clipped shape: 471) | 18 (clipped shape: 86) |

**The verdicts are unchanged.** An inside-only search is right for the sweep but not as a general rule. In all 18 verdict changes one-way shear at d also fails, here without counting any bars. The two shapes also differ in which straight cuts they include, so the counts should not be compared as if they were the same check.

**Correction (DR-07).** The count of 471 in section B came from too coarse an arc division (400 points). With exact arc limits it is **470**, as the developer reported. The developer also reports 85 instead of 86 for "inside PASS, cut FAIL"; that second figure was not recomputed separately. No conclusion changes.
