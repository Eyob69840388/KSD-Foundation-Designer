# WP5: Controlled Parameter Register Rev01 against the CES text

**Scope:**
- Baseline: 9e8ecda; seed `ETH-EC-2015` 0.2.1-draft, hash 4e997d7d….
- Reference: the auditor checked the auditor's local copies of CES 149:2015 and CES 158:2015 (text extraction). They are not committed, and only clause references and short phrases are cited.
- **Purpose:** this check confirms that a value is the code's recommended value. It does **not** establish National Annex status. Activation still needs controlled copies and NA status (release gate 1).

**Kind:** **V** = verified against the CES text; **O** = observation; **R** = recommendation.

| ID | Parameter | TEST / production value | CES text | Kind | Note |
|---|---|---|---|---|---|
| P01/P02 | α_cc, α_ct | 0.85 / 0.85 | CES 149 §3.1.6 Notes, recommended values (text checked earlier) | V | — |
| P07, P08 | C_Rd,c one-way, k₁ | 0.18/γ_c, 0.15 | §6.2.2(1) Note: "0.18/γc … k1 is 0.15" | V | — |
| — | v_min | 0.035 k^1.5 f_ck^0.5 | Eq. 6.3N | V | Engine and oracle agree (WP4) |
| P09a | C_Rd,c punching | 0.18/γ_c | §6.4.4(1) Note | V | WP1: 40/40 agree |
| P10 | punching face coefficient | prod null; TEST 0.5 | §6.4.5(3) Note: the recommended v_Rd,max is 0.5 ν f_cd. The extraction shows "0.5 fcd"; ν was lost in extraction, see Eq. 6.53 context. | **V/O** | The CES 149:2015 copy carries the amended (2014) value **0.5**, not 0.4. This is evidence toward resolving PD-1; the PO still decides. |
| P41/P42 | ν = 0.6(1 − f_ck/250) | 0.6 / 250 | Eq. 6.6N; Eq. 6.57N (same form) | V | — |
| P12 | EC7 design approach | null (PD-2) | CES 158 §2.4.7.3.4 lists DA1–DA3 with no national selection in this copy | O | **PO decision required.** It affects how the engineer must supply q_Rd and the combinations (DA1 needs two combination sets). |
| P18 | f_ctk,0.05 | engineer input (C30/37: 2.0) | Table 3.1 | V | — |
| P19 | A_s,max | 0.04 A_c | §9.2.1.1(3) Note 2 | V | — |
| P20/P21 | k₃, k₄ | 3.4 / 0.425 | §7.3.4(3) Note | V | WP/probe A3-RC11 agree |
| P35/P36 | k₁, k₂ crack | 0.8 / 0.5 | §7.3.4(3) (high bond; bending) | V | — |
| P37/P38 | k_t | 0.6 / 0.4 | §7.3.4(2) | V | — |
| P23/P24 | s_max | 3h ≤ 400 mm | §9.3.1.1(3): 3h ≤ 400 for principal slab reinforcement, but "in areas with concentrated loads or areas of maximum moment": **2h ≤ 250 mm** | **O** | The engine applies 3h/400 everywhere. Below a column the footing is an area of concentrated load and maximum moment. Generated layouts are capped at 250 mm (`ProjectSpacingMaxMm`), but declared layouts are checked against 3h/400 only. See AUD-R1-018. |
| P25 | φ_min footing | 8 mm | §9.8.2.1(1) Note: recommended 8 mm | V | — |
| P26/P27 | clear spacing k₁, k₂ | 1.0 / 5 mm | §8.2(2) Note | V | — |
| P29/P30 | c_min on prepared ground / against soil | 40 / 75 mm | §4.4.1.3(4) Note: "k1 and k2 are 40 mm and 75 mm" | V | — |
| P31/P32 | interface c / μ (rough) | 0.40 / 0.7 | §6.2.5(2) (very smooth 0.025–0.10 / 0.5; smooth 0.20 / 0.6; rough 0.40 / 0.7; indented 0.50 / 0.9) | V | — |
| P33/P34 | e/b, z_i/d | 0.15 / 0.9 | §9.8.2.2(3) | V | Probe A3-RC12 agrees |
| P39/P40 | A_s,min | 0.26 f_ctm/f_yk; 0.0013 | §9.2.1.1(1) Note 2, Eq. 9.1N, given **for beams** | **O** | Applying it to footings is a project assumption; the code itself labels it "footing applicability pending, RC13". The PO should confirm it with the national-choice gate. |
| P15/P16 | γ_Rd | 1.0 (q ≤ 3) / 1.2 | Not re-verified (no CES 160 text extracted) | — | Recorded, not used to generate actions |

## Result

- All TEST-ONLY numerical values used by R1 checks equal the recommended values in the CES copies examined.
- Two new observations: **P10 evidence (0.5)** and **s_max in areas of concentrated load (2h ≤ 250 mm)**.
- One confirmation of an open assumption: **A_s,min is a beam rule**.
- No parameter defect was found.
