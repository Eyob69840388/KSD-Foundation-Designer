#!/usr/bin/env python3
"""EV-04 independent numerical fixtures (EV-04 Rev00 §4). Closed-form only; does NOT call or import the KSD engine.
Run: python3 -I evidence/ev-04/ev04_benchmarks.py > evidence/ev-04/ev04_benchmarks_output.txt
Units: kN, m, kPa unless noted; concrete N, mm, MPa. Values are unrounded (repr)."""
import math

out = []
def rec(key, value, expected=None, tol=None, note=""):
    ok = "" if expected is None else ("PASS" if abs(value - expected) <= tol else "FAIL")
    out.append((key, value, expected, tol, ok, note))
    return value

# ---------------- A materials (EV-03 §2)
fctk = {"C20/25": 1.5, "C25/30": 1.8, "C30/37": 2.0}; fctm = {"C20/25": 2.2, "C25/30": 2.6, "C30/37": 2.9}; fck = {"C20/25": 20, "C25/30": 25, "C30/37": 30}
for g in fck:
    rec(f"A.fcd {g} (persistent)", 0.85 * fck[g] / 1.5)
    rec(f"A.fctd {g} (persistent)", 0.85 * fctk[g] / 1.5)
    rec(f"A.fcd {g} (accidental, gc=1.2)", 0.85 * fck[g] / 1.2)
rec("A.fcd C30/37", 0.85 * 30 / 1.5, 17.0, 1e-12)
rec("A.fctd C30/37", 0.85 * 2.0 / 1.5, 1.1333333333333333, 1e-12)
rec("A.fyd S500", 500 / 1.15, 434.782608695652, 1e-9)
rec("A.fyd S500 accidental (gs=1.0)", 500 / 1.0)

# ---------------- B minimum steel (EV-03 §3)
# R1 audit CI-8 / AUD-R1-007: the three rows below use TABULATED f_ctm (CES 149 Table 3.1 rounded values). They are kept as
# the historical EV-04 rows but are NOT the engine basis: the engine (Detailing.ReinforcementLimits) uses the Table 3.1
# formula f_ctm = 0.30 f_ck^(2/3) (f_ck <= C50/60). The formula-basis rows (B.As,min[formula] ...) follow and are the ones
# checked against engine output by tests/Ksd.Core.Tests/R1Audit_MinimumReinforcementTests.cs. Table vs formula is a PO
# national-choice decision (recorded in docs/eng/EV-04/Controlled-Parameter-Register-Rev01.md, f_ctm basis note).
for g, exp in (("C30/37", 754.0), ("C25/30", 676.0), ("C20/25", 650.0)):
    rho = max(0.26 * fctm[g] / 500, 0.0013)
    rec(f"B.As,min {g} b1000 d500 (mm2)", rho * 1000 * 500, exp, 1e-9)
# formula basis (engine basis): f_ctm = 0.30 f_ck^(2/3); expected values are independent closed forms
def fctm_formula(f): return 0.30 * f ** (2.0 / 3.0)
for g, exp in (("C30/37", 0.26 * 0.30 * 30 ** (2 / 3) / 500 * 1000 * 500), ("C25/30", 0.26 * 0.30 * 25 ** (2 / 3) / 500 * 1000 * 500), ("C20/25", 0.0013 * 1000 * 500)):
    rho = max(0.26 * fctm_formula(fck[g]) / 500, 0.0013)
    rec(f"B.As,min[formula] {g} b1000 d500 (mm2)", rho * 1000 * 500, exp, 1e-9, "engine basis (f_ctm formula)")
# audit probe D3: C25/30, b 3000, d 532 -> 2128.71 mm2 (formula) vs 2157.79 (tabulated 2.6 MPa)
rec("B.As,min[formula] C25/30 b3000 d532 (mm2)", max(0.26 * fctm_formula(25) / 500, 0.0013) * 3000 * 532, 2128.71, 0.005, "audit D3 formula value (2 dp)")
rec("B.As,min[table] C25/30 b3000 d532 (mm2)", max(0.26 * 2.6 / 500, 0.0013) * 3000 * 532, 2157.79, 0.005, "tabulated basis: NOT the engine basis")
rec("B.d outer T16 h600 c60 (mm)", 600 - 60 - 8, 532, 0)
rec("B.d inner T16 h600 c60 (mm)", 600 - 60 - 16 - 8, 516, 0)
def nbars(width, c, phi, s): return math.floor((width - 2 * c - phi) / s) + 1
rec("B.bar count W3000 c60 T16@150 = floor(2864/150)+1", nbars(3000, 60, 16, 150), 20, 0)

# ---------------- C one-way shear (EV-03 §4), b1000 d500 fck30
def vrdc(asl, d=500.0, b=1000.0, f=30.0, gc=1.5):
    k = min(1 + math.sqrt(200 / d), 2.0); rho = min(asl / (b * d), 0.02)
    v1 = 0.18 / gc * k * (100 * rho * f) ** (1 / 3); vmin = 0.035 * k ** 1.5 * math.sqrt(f)
    return k, rho, v1, vmin, max(v1, vmin) * b * d / 1000
k, rho, v1, vmin, V = vrdc(1000)
rec("C.k d500", k, 1 + math.sqrt(0.4), 1e-12); rec("C.rho Asl1000", rho, 0.002, 1e-15)
rec("C.v_Rd,c,1 (MPa)", v1); rec("C.v_min (MPa)", vmin); rec("C.V_Rd,c Asl1000 (kN/m)", V)
rec("C.V_Rd,c Asl0 minimum branch (kN/m)", vrdc(0)[4])
rec("C.V_Rd,c Asl3000 v1 branch (kN/m)", vrdc(3000)[4])
rec("C.V_Rd,c Asl12000 cap rho=0.02 (kN/m)", vrdc(12000)[4])
rec("C.V_Rd,c Asl10000 at cap (kN/m)", vrdc(10000)[4])
# eligibility (Figure 6.3): l_bd T16 good bond full yield
fbd = 2.25 * 1.0 * 1.0 * (0.85 * 2.0 / 1.5); lb = 16 / 4 * (500 / 1.15) / fbd; lbd = max(lb, 0.3 * lb, 160, 100)
rec("C.l_bd T16 C30/37 full yield (mm)", lbd, 682.0119352088662, 1e-6)

# ---------------- D punching (EV-03 §5)
nu = 0.6 * (1 - 30 / 250); fcd = 17.0
rec("D.nu C30/37", nu, 0.528, 1e-15); rec("D.face limit 0.5 nu fcd (MPa)", 0.5 * nu * fcd, 4.488, 1e-12)
rec("D.face 0.4 screen (diagnostic only, MPa)", 0.4 * nu * fcd, 3.5904, 1e-12)
c, a = 0.4, 0.5
rec("D.u(a) c0.4 a0.5 (m)", 4 * c + 2 * math.pi * a, 1.6 + math.pi, 1e-12)
rec("D.A(a) c0.4 a0.5 (m2)", c * c + 4 * c * a + math.pi * a * a, 0.16 + 0.8 + math.pi / 4, 1e-12)
# numerical integration of uniform pressure over A(a) (midpoint grid) vs analytic
n = 2000; q = 100.0; L = c + 2 * a; h = L / n; s = 0.0
for i in range(n):
    x = -L / 2 + (i + 0.5) * h
    for j in range(n):
        y = -L / 2 + (j + 0.5) * h
        dx = max(0.0, abs(x) - c / 2); dy = max(0.0, abs(y) - c / 2)
        if dx * dx + dy * dy <= a * a: s += q * h * h
rec("D.relief numeric / analytic (q=100 kPa)", s / (q * (c * c + 4 * c * a + math.pi * a * a)), 1.0, 2e-3)
def punchU(aM, cx, cy, d, rho, f, N, qs, gc=1.5):
    k = min(1 + math.sqrt(200 / (d * 1000)), 2.0)
    vb = max(0.18 / gc * k * (100 * min(rho, 0.02) * f) ** (1 / 3), 0.035 * k ** 1.5 * math.sqrt(f))
    A = cx * cy + 2 * (cx + cy) * aM + math.pi * aM * aM; u = 2 * (cx + cy) + 2 * math.pi * aM
    return ((N - qs * A) / (u * d) / 1000) / (vb * 2 * d / aM)
grid = [punchU(0.524 * 2 * i / 4000, 0.4, 0.4, 0.524, 0.0025, 30, 2100, 230) for i in range(1, 4001)]
rec("D.max U over (0,2d] grid 4000 (F01 c0.4 d0.524 N2100 q230)", max(grid))
rec("D.U at a=2d", punchU(2 * 0.524, 0.4, 0.4, 0.524, 0.0025, 30, 2100, 230))
rec("D.U at a=d", punchU(0.524, 0.4, 0.4, 0.524, 0.0025, 30, 2100, 230))

# ---------------- E bond and laps (EV-03 §6)
rec("E.fbd good C30/37 (MPa)", fbd, 2.55, 1e-12); rec("E.fbd poor (MPa)", 0.7 * fbd, 1.785, 1e-12)
rec("E.lb,rqd T16 good (mm)", lb, 682.01, 0.01); rec("E.lb,rqd T16 poor (mm)", 16 / 4 * (500 / 1.15) / (0.7 * fbd), 974.30, 0.01)
for p in (20, 25, 33, 50, 100):
    rec(f"E.alpha6 rho1={p}%", min(max(math.sqrt(p / 25), 1.0), 1.5))
rec("E.l0 T16 50% good (mm)", max(min(max(math.sqrt(2), 1), 1.5) * lb, 0.3 * math.sqrt(2) * lb, 15 * 16, 200))

# ---------------- G cover (EV-03 §8), S4 XC2 T16, dc_dev 10
cmin = max(16, 25, 10); rec("G.c_min S4 XC2 T16", cmin, 25, 0)
rec("G.required blinding (mm)", max(cmin + 10, 40), 40, 0); rec("G.required against soil (mm)", max(cmin + 10, 75), 75, 0)
rec("G.required S6 XD3 T16 blinding (mm)", max(max(16, 55, 10) + 10, 40), 65, 0)
rec("G.required S4 XC2 T32 blinding (mm)", max(max(32, 25, 10) + 10, 40), 42, 0)
rec("F.clear spacing T32 dg20 (mm)", max(32, 20 + 5, 20), 32, 0); rec("F.clear spacing T16 dg20 (mm)", max(16, 25, 20), 25, 0)

# ---------------- H interface / local bearing (EV-03 §9)
vri = 0.40 * (0.85 * 2.0 / 1.5) + 0.7 * 1.0 + 0.002 * (500 / 1.15) * (0.7 * 1.0 + 0.0)
rec("H.v_Rdi rough sn=1 rho=.002 uncapped (MPa)", vri, 0.4 * 1.1333333333333333 + 0.7 + 0.002 * 434.782608695652 * 0.7, 1e-12)
rec("H.v_Rdi cap 0.5 nu fcd (MPa)", 4.488); rec("H.v_Rdi governing (MPa)", min(vri, 4.488))
rec("H.local bearing screen Ac0 fcd, Ac0=0.16 m2 (kN)", 0.16 * 17.0 * 1000, 2720.0, 1e-9)

# ---------------- I contact / geotechnical (EV-03 §10)
Lb = Bb = 3.0; N = 1800.0
for My, tag in ((300.0, "My300"), (900.0, "My900"), (1200.0, "My1200")):
    e = My / N
    if 6 * e / Lb <= 1:
        qmax = N / 9 * (1 + 6 * e / Lb); qmin = N / 9 * (1 - 6 * e / Lb); Ac = 9.0
    else:
        lc = 3 * (Lb / 2 - e); qmax = 2 * N / (Bb * lc); qmin = 0.0; Ac = lc * Bb
    rec(f"I.{tag} qmax (kPa)", qmax); rec(f"I.{tag} qmin (kPa)", qmin); rec(f"I.{tag} contact area (m2)", Ac)
    rec(f"I.{tag} effective area A' (m2)", (Lb - 2 * e) * Bb)
rec("I.My300 qmax", N / 9 * (1 + 6 * (300 / 1800) / 3), 266.6666666666667, 1e-9)
rec("I.My1200 qmax", 2 * N / (3 * 3 * (1.5 - 1200 / 1800)), 480.0, 1e-9)
rec("I.GEO qEd My300 = N/A' (kPa)", N / ((3 - 2 * 300 / 1800) * 3), 225.0, 1e-9)
rec("I.biaxial ex=ey=0.3 full-contact index 6ex/L+6ey/B", 6 * 0.3 / 3 + 6 * 0.3 / 3, 1.2, 1e-12)
rec("I.sliding drained V1000 tan0.5", 1000 * 0.5, 500, 0); rec("I.sliding tan_k 0.5 / gRh 1.1", 1000 * 0.5 / 1.1, 454.5454545454545, 1e-9)
rec("I.undrained Ac6 cud100", 6 * 100, 600, 0); rec("I.undrained capped 0.4 Vd (Vd=1000)", min(600, 0.4 * 1000), 400, 0)

# ---------------- J seismic (EV-03 §11)
rec("J.gRd q=3", 1.0 if 3.0 <= 3 else 1.2, 1.0, 0); rec("J.gRd q=3.01", 1.0 if 3.01 <= 3 else 1.2, 1.2, 0)
rec("J.EFd = EF,G + gRd*Omega*EF,E (100,200,2.5,1.0)", 100 + 1.0 * 2.5 * 200, 600, 0)

# ---------------- EV-02 backfill and row 8.8 regeneration
H = 1.5 - 0.6
rec("EV02.historical backfill V (m3)", 9 * H, 8.1, 1e-12); rec("EV02.historical backfill W (kN)", 9 * H * 18, 145.8, 1e-9)
Vs = (9 - 0.16) * H; Wb = Vs * 18
rec("EV02.corrected backfill V (m3)", Vs, 7.956, 1e-12); rec("EV02.corrected backfill W (kN)", Wb, 143.208, 1e-9)
rec("EV02.difference (kN)", 145.8 - Wb, 2.592, 1e-9); rec("EV02.difference x1.35 (kN)", 1.35 * (145.8 - Wb), 3.4992, 1e-9)
rec("EV02.concrete pad W (kN)", 9 * 0.6 * 25, 135.0, 1e-9)
Wc = 135.0
Nsls = 1500 + Wc + Wb; Nuls = 2100 + 1.35 * (Wc + Wb)
rec("8.8 historical N'_SLS (kN)", 1500 + 135 + 145.8, 1780.8, 1e-9); rec("8.8 historical N'_ULS (kN)", 2100 + 1.35 * 280.8, 2479.08, 1e-9)
rec("8.8 corrected N'_SLS (kN)", Nsls); rec("8.8 corrected N'_ULS (kN)", Nuls)
qmax_sls = Nsls / 9 + 6 * 180 / (3 * 9)
rec("8.8 corrected SLS qmax (kPa)", qmax_sls); rec("8.8 corrected SLS qmin (kPa)", Nsls / 9 - 6 * 180 / 27)
rec("8.8 corrected GT01-SLS U (qa 250 gross)", qmax_sls / 250)
ex = 270 / Nuls; Ap = (3 - 2 * ex) * 3
rec("8.8 corrected e_x ULS (m)", ex); rec("8.8 corrected A' (m2)", Ap); rec("8.8 corrected GT01-ULS U (qRd 400)", Nuls / (400 * Ap))
# RC04 X+ outer layer d = 532: section at x = 0.2 + 0.532; q(x) = N/A + 12 My x/(B L^3); downward 1.35(25*0.6 + 18*0.9) outside the stem
xs = 0.2 + 0.532; w = 1.35 * (25 * 0.6 + 18 * 0.9)
def VEd(N): return 3 * ((N / 9 - w) * (1.5 - xs) + 12 * 270 / (3 * 27) / 2 * (1.5 ** 2 - xs ** 2))
k = 1 + math.sqrt(200 / 532); vmin = 0.035 * k ** 1.5 * math.sqrt(30); VRd = vmin * 3000 * 532 / 1000
rec("8.8 historical RC04 V_Ed (kN)", VEd(2479.08), 640.451, 1e-3); rec("8.8 RC04 V_Rd,c (kN, v_min branch)", VRd, 626.858, 1e-3)
rec("8.8 historical RC04 U", VEd(2479.08) / VRd, 1.02168, 1e-5)
rec("8.8 corrected RC04 V_Ed (kN)", VEd(Nuls)); rec("8.8 corrected RC04 U (computed engineering failure, U>1)", VEd(Nuls) / VRd)
rec("8.8 RC04 l_avail X+ (mm) = 1500-732-60", 1500 - 732 - 60, 708, 0)
rec("8.8 RC04 eligible? l_avail >= l_bd + d", 1.0 if 708 >= lbd + 532 else 0.0, 0.0, 0)

# groundwater equivalence (EV-02 §4): total weights + water pressure on the base vs submerged weights + buoyancy, never both
def gw_case(zw, gw=9.81, gsat=20.0, A=9.0, As=0.16, h=0.6, Df=1.5, g=18.0, gc=25.0):
    H = Df - h; hw = max(0.0, Df - zw); ha = min(H, max(0.0, zw)); hbw = H - ha
    Wtot = (g * ha + gsat * hbw) * (A - As) + gc * h * A; U = gw * hw * A
    # effective: gamma' for submerged soil, buoyant pad, and the submerged column length inside the backfill displaces water too
    Weff = (g * ha + (gsat - gw) * hbw) * (A - As) + (gc * h - gw * min(h, hw)) * A - gw * hbw * As
    return Wtot, U, Weff
for zw, tag in ((1.2, "water within pad (zw=1.2)"), (0.6, "water within backfill (zw=0.6)"), (2.0, "below base (zw=2.0)")):
    Wtot, U, Weff = gw_case(zw)
    rec(f"EV02.T04 {tag} total W (kN)", Wtot); rec(f"EV02.T04 {tag} uplift U (kN)", U)
    rec(f"EV02.T04 {tag} effective formulation (kN)", Weff, Wtot - U, 1e-9)

w_ = max(len(k_) for k_, *_ in out)
print("EV-04 independent fixtures (closed form, no engine call)\n")
for key, v, e, t, ok, note in out:
    print(f"{key:<{w_}}  {v!r:<24} " + ("" if e is None else f"expected {e!r} tol {t!r}  {ok}"))
fails = [o for o in out if o[4] == "FAIL"]
print(f"\n{len(out)} values, {sum(1 for o in out if o[4]=='PASS')} expectation checks PASS, {len(fails)} FAIL")
