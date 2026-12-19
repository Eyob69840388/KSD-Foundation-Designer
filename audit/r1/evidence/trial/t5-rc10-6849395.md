# DR-09 probe: RC09 and RC10 (T3 to T5)

- RC09, split declared or moment present: 739/740 agree, worst 6.0E-12. Undeclared with a moment: 240, PASS 0.
- RC09, undeclared without a moment: 60, NOT VERIFIED 25, PASS 0.
- RC10: 800/800 agree, worst 4.4E-16; expected BLOCKED 63, FAIL 149; the N_min state governs in 52.

Row 8.8: RC10 NotVerified 0.665158 (auditor 0.665158).

Trace of row 8.8:

- N_comb = 2100 kN: imported column compression (structural vertical minus included design weights)
- A_c0 = 0.16 m²: loaded area (column footprint)
- f_cd = 17 MPa: α_cc·f_ck/γ_c (P01, P03)
- M_x,int = 0 kN·m: moment at the support–footing joint (slab top), r × F from the imported action
- M_y,int = 225 kN·m: moment at the support–footing joint (slab top)
- A_comp = 0.11143 m²: compressed part of the joint (same compression-only solution as RC09)
- A_eff = 0.07429 m²: (c_x − 2e_x)(c_y − 2e_y), e from the interface moments
- b_1 = 0.18571 m: loaded rectangle in x: c_x − 2e_x
- d_1 = 0.4 m: loaded rectangle in y: c_y − 2e_y
- k_c = 2.5 -: √(A_c1/A_c0) = min(3, 1 + h/b_1, 1 + h/d_1, plan limit in x, plan limit in y)
- A_c1 = 0.46429 m²: k_c²·A_c0,eff: design distribution area, similar and concentric
- N_Ed = 2100 kN: governing state: combination N
- F_Rdu = 3157.14286 kN: min(A_comp, A_eff)·f_cd·k_c ≤ 3·min(A_comp, A_eff)·f_cd

Disagreements: 1

- RC09 #268 0.25×0.8 on 1.3×1.1×0.6, N 1015, γ 1.35, G_k 220.1, M 0.0/27.5: expected 136.679772, engine Fail 136.675988
