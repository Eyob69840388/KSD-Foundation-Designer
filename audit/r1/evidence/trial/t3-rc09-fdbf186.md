# DR-09 probe: RC09 and RC10 (T3 to T5)

- RC09, split declared or moment present: 739/740 agree, worst 6.0E-12. Undeclared with a moment: 240, PASS 0.
- RC09, undeclared without a moment: 60, NOT VERIFIED 25, PASS 0.
- RC10: 63/800 agree, worst 0.0E+0; expected BLOCKED 63, FAIL 149; the N_min state governs in 52.

Row 8.8: RC10 Fail 1.662896 (auditor 0.665158).

Trace of row 8.8:

- N_comb = 2100 kN: imported column compression (structural vertical minus included design weights)
- A_c0 = 0.16 m²: loaded area (column footprint)
- f_cd = 17 MPa: α_cc·f_ck/γ_c (P01, P03)
- M_x,int = 0 kN·m: moment at the support–footing joint (slab top), r × F from the imported action
- M_y,int = 225 kN·m: moment at the support–footing joint (slab top)
- A_comp = 0.11143 m²: compressed part of the joint (same compression-only solution as RC09)
- A_eff = 0.07429 m²: (c_x − 2e_x)(c_y − 2e_y), e from the interface moments
- N_Ed = 2100 kN: governing state: combination N
- F_Rdu = 1262.85714 kN: min(A_comp, A_eff)·f_cd (no √(A_c1/A_c0) enhancement); PROVISIONAL

Disagreements: 738

- RC09 #268 0.25×0.8 on 1.3×1.1×0.6, N 1015, γ 1.35, G_k 220.1, M 0.0/27.5: expected 136.679772, engine Fail 136.675988
- RC10 #0 0.4×0.4 on 4×4×0.6, N 2721, γ 1, G_k none, M 0.0/0.0: expected 0.400147, engine Fail 1.000368 
- RC10 #1 0.3×0.6 on 4×4×0.6, N 3474, γ 1, G_k none, M 0.0/-0.0: expected 0.567647, engine Fail 1.135294 
- RC10 #2 0.6×0.3 on 4×4×0.6, N 1691, γ 1, G_k blank source, M 0.0/-0.0: expected 0.276307, engine NotVerified 0.552614 
- RC10 #3 0.25×0.8 on 4×4×0.6, N 2665, γ 1, G_k 2138.5, M 0.0/0.0: expected 0.447899, engine NotVerified 0.783824 
- RC10 #4 0.5×0.4 on 4×4×0.6, N 5116, γ 1, G_k 2801.2, M 0.0/0.0: expected 0.683957, engine Fail 1.504706 
- RC10 #5 0.4×0.4 on 1.3×1.1×0.6, N 4497, γ 0.9, G_k 3903.6, M 0.0/-0.0: expected 0.661324, engine Fail 1.653309 
- RC10 #6 0.3×0.6 on 1.3×1.1×0.6, N 2912, γ 0.9, G_k 722.8, M 0.0/0.0: expected 0.519073, engine NotVerified 0.951634 
- RC10 #7 0.6×0.3 on 1.3×1.1×0.6, N 4656, γ 1.35, G_k 4656.1, M 0.0/-0.0: expected 0.760784, engine Fail 1.521569 
- RC10 #8 0.25×0.8 on 1.3×1.1×0.6, N 4078, γ 1, G_k none, M 0.0/18.1: expected 0.904412, engine Fail 1.243567 
- RC10 #9 0.5×0.4 on 1.3×1.1×0.6, N 4138, γ 0.9, G_k none, M 0.0/-15.1: expected 0.556893, engine Fail 1.235038 
- RC10 #10 0.4×0.4 on 3×3×0.3, N 3252, γ 1.35, G_k blank source, M 0.0/-36.6: expected 0.723889, engine Fail 1.266806 
- RC10 #11 0.3×0.6 on 3×3×0.3, N 1944, γ 1, G_k 1477.3, M 0.0/24.9: expected 0.46303, engine NotVerified 0.694545 
- RC10 #12 0.6×0.3 on 3×3×0.3, N 515, γ 1.35, G_k 188.6, M 0.0/-3.8: expected 0.114051, engine NotVerified 0.172498 
