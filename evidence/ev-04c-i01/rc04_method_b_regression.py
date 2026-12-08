#!/usr/bin/env python3
"""EV-04C-I01: independent closed-form oracle for the implemented RC04 Method B (does NOT import or call the KSD engine).
Run: python3 -I evidence/ev-04c-i01/rc04_method_b_regression.py > evidence/ev-04c-i01/rc04_method_b_regression_output.md

Implemented method (CES 149 §6.2.1(7), §6.2.2(1)/(5), §8.4.3-4, §9.2.1.3(2), §9.8.2.2; clauses verified by the PM):
  A  sigma = f_yd; counted if l_avail >= l_bd(f_yd) + d.
  B  shifted moment envelope a_l = d:  sigma_A = (M_A/z_A + N_A)/A_s,  sigma_face = (M_face/z_face + N_face)/A_s   (N = 0 here: no H)
     z = min(z_block(M), z_el): z_block = d - lambda_x/2, lambda_x = d - sqrt(d^2 - 2M/(f_cd b)); z_el = d(1 - xi/3),
         xi = -a rho + sqrt((a rho)^2 + 2 a rho), a = 200/E_cm, E_cm = 22((f_ck+8)/10)^0.3   (section equilibrium, NOT 0.9d)
     sigma > f_yd -> NOT capped: A_sl = 0 with an open item (never a final PASS, no fallback).
     B1: l_avail >= l_bd(sigma_A) + d;  B2: l_avail >= l_bd(sigma_face);  RC12 §9.8.2.2 PASS for the same direction/side.
     Not validated (RC12 not PASS) -> Method A fallback. Moment reversal -> A_sl = 0.
Differences from the EV-04C-R01 research script: z (stress-block/elastic minimum instead of the yield lever arm), no sigma cap,
the RC12 condition, and A_s per the engine's actual arrangement (n bars across the width; identical to the research count).
Fixtures and load basis are those of EV-04C-R01 (gamma_G 1.35, D_f 1.5, cover 60, gamma_c 25, gamma_s 18, backfill excludes the support).
RC12 (engine §9.8.2.2): x = min(h/2, projection), e = 0.15 b_support (P33 candidate), z_i = 0.9 d (P34 candidate), F_s = M_e/z_i.
"""
import math

GC, GS, D_F, COVER, GAMMA_C, GAMMA_S, FYK = 25.0, 18.0, 1.5, 60.0, 1.5, 1.15, 500.0
FCTK = {20: 1.5, 25: 1.8, 30: 2.0, 40: 2.5}
FYD = FYK / GAMMA_S
P33, P34 = 0.15, 0.9


def nbars(width_mm, phi, s):
    return math.floor((width_mm - 2 * COVER - phi) / s + 1e-9) + 1


def lbd(phi, sig, fbd):
    lb = phi / 4 * sig / fbd
    return max(lb, 0.3 * lb, 10 * phi, 100.0)


def run(f, method="B", fbd_factor=1.0):
    L, B, h = f["L"], f["B"], f["h"]; cx, cy = f["cx"], f["cy"]; fck = f["fck"]
    phx, sx, phy, sy = f["phx"], f["sx"], f["phy"], f["sy"]
    gG = 1.35; A = L * B; Hb = D_F - h
    N = f["N"] + gG * (GC * A * h + GS * Hb * (A - cx * cy))
    My, Mx = f.get("My", 0.0), f.get("Mx", 0.0)
    kx, ky = 12 * My / (B * L ** 3), 12 * Mx / (L * B ** 3)
    wd = gG * (GC * h + GS * Hb)
    p0 = N / A - wd
    fcd, fctd = 0.85 * fck / GAMMA_C, 0.85 * FCTK[fck] / GAMMA_C
    fbd = 2.25 * fctd * fbd_factor
    ecm = 22 * ((fck + 8) / 10) ** 0.3
    nx, ny = nbars(B * 1000, phx, sx), nbars(L * 1000, phy, sy)
    Asx, Asy = nx * math.pi * phx ** 2 / 4, ny * math.pi * phy ** 2 / 4
    dx = h * 1000 - COVER - phx / 2; dy = h * 1000 - COVER - phx - phy / 2
    out = []
    for direc, side in (("X", 1), ("X", -1), ("Y", 1), ("Y", -1)):
        if direc == "X": half, face, d, As, b, phi, k1 = L / 2, cx / 2, dx, Asx, B, phx, side * kx
        else: half, face, d, As, b, phi, k1 = B / 2, cy / 2, dy, Asy, L, phy, -side * ky
        dm = d / 1000; xs = face + dm
        if xs >= half - 1e-12: continue
        def V(a): return b * (p0 * (half - a) + k1 * (half ** 2 - a ** 2) / 2)
        def M(a, about=None):   # moment of the force beyond a, about 'about' (default a), positive outward lever
            if about is None: about = a
            # integral_a^half (p0 + k1 t)(t - about) dt * b
            I1 = (half ** 2 - a ** 2) / 2 - about * (half - a)
            I2 = (half ** 3 - a ** 3) / 3 - about * (half ** 2 - a ** 2) / 2
            return b * (p0 * I1 + k1 * I2)
        VEd, MA, MF = V(xs), M(xs), M(face)
        avail = (half - xs) * 1000 - COVER
        # RC12 for this direction/side
        proj = (half - face) * 1000
        xM = min(h / 2, proj / 1000); cw = cx if direc == "X" else cy
        nline = face - P33 * cw
        Me = M(half - xM, nline); Fs = max(0.0, Me / (P34 * d / 1000)); sig12 = Fs * 1000 / As
        av12 = xM * 1000 - COVER
        rc12 = sig12 <= FYD and av12 > 0 and lbd(phi, sig12, fbd) <= av12 + 1e-9
        k = min(1 + math.sqrt(200 / d), 2.0); vmin = 0.035 * k ** 1.5 * math.sqrt(fck)
        r = dict(sec=f"{direc}{'+' if side > 0 else '-'}", d=d, VEd=VEd, MA=MA, MF=MF, avail=avail, rc12=rc12, sig12=sig12, open=False)
        used = "A"
        if MA <= 0 or MF <= 0:
            elig = False; used = "reversal"
        elif method == "B" and rc12:
            used = "B"
            rho = As / (b * 1000 * d); a = 200 / ecm
            xi = -a * rho + math.sqrt((a * rho) ** 2 + 2 * a * rho); zel = d * (1 - xi / 3)
            def Z(Mk):
                disc = d * d - 2 * Mk * 1e6 / (fcd * b * 1000)
                if disc <= 0: return None
                return min(d - (d - math.sqrt(disc)) / 2, zel)
            zA, zF = Z(MA), Z(MF)
            if zA is None or zF is None:
                elig = False; r["open"] = True
            else:
                sA, sF = MA * 1e6 / zA / As, MF * 1e6 / zF / As
                r.update(zA=zA, zF=zF, zel=zel, sA=sA, sF=sF)
                if sA > FYD + 1e-9 or sF > FYD + 1e-9: elig = False; r["open"] = True
                else:
                    l1, l2 = lbd(phi, sA, fbd), lbd(phi, sF, fbd)
                    r.update(l1=l1, l2=l2, B1=avail >= l1 + d - 1e-9, B2=avail >= l2 - 1e-9)
                    elig = r["B1"] and r["B2"]
        else:
            elig = avail >= lbd(phi, FYD, fbd) + d - 1e-9
        asl_pm = (As / b) if elig else 0.0      # per metre, as the engine (A_s per m × b_w)
        rho = min(asl_pm / (1000 * d), 0.02)
        v1 = 0.18 / GAMMA_C * k * (100 * rho * fck) ** (1 / 3)
        VR = max(v1, vmin) * b * 1000 * d / 1000
        r.update(used=used, elig=elig, VRd=VR, U=abs(VEd) / VR)
        out.append(r)
    return out


F = [
    dict(id="F01-R88", L=3.0, B=3.0, h=0.6, cx=0.4, cy=0.4, fck=30, phx=16, sx=150, phy=16, sy=150, N=2100, My=270),
    dict(id="F01-S550", L=3.0, B=3.0, h=0.5, cx=0.6, cy=0.6, fck=30, phx=16, sx=100, phy=16, sy=100, N=2100),
    dict(id="F01-LOCK", L=3.2, B=2.4, h=0.6, cx=0.5, cy=0.5, fck=30, phx=16, sx=100, phy=16, sy=100, N=2100),
    dict(id="F01-P40", L=3.4, B=3.4, h=0.5, cx=0.4, cy=0.4, fck=40, phx=16, sx=100, phy=16, sy=100, N=2100),
    dict(id="F01-FLX", L=3.4, B=3.4, h=0.7, cx=0.6, cy=0.6, fck=30, phx=16, sx=200, phy=16, sy=200, N=2100),
    dict(id="F01-SML", L=2.0, B=2.0, h=0.4, cx=0.3, cy=0.3, fck=25, phx=12, sx=150, phy=12, sy=150, N=800),
    dict(id="F01-LRG", L=4.0, B=4.0, h=0.8, cx=0.6, cy=0.6, fck=30, phx=20, sx=150, phy=20, sy=150, N=4000),
    dict(id="F01-HVY", L=3.0, B=3.0, h=0.55, cx=0.5, cy=0.5, fck=30, phx=25, sx=100, phy=25, sy=100, N=2500),
    dict(id="F01-LGT", L=2.8, B=2.8, h=0.55, cx=0.4, cy=0.4, fck=20, phx=12, sx=200, phy=12, sy=200, N=1800),
    dict(id="F01-ECC", L=3.0, B=3.0, h=0.6, cx=0.5, cy=0.5, fck=30, phx=16, sx=125, phy=16, sy=125, N=2200, My=400),
    dict(id="F01-RCT", L=3.6, B=2.6, h=0.65, cx=0.5, cy=0.5, fck=30, phx=16, sx=150, phy=16, sy=150, N=2600),
    dict(id="F01-BIX", L=3.0, B=3.0, h=0.6, cx=0.45, cy=0.45, fck=25, phx=20, sx=200, phy=20, sy=200, N=2400, My=250, Mx=150),
    dict(id="F02-NAR", L=3.0, B=1.8, h=0.4, cx=3.0, cy=0.25, fck=30, phx=12, sx=150, phy=12, sy=150, N=840),
    dict(id="F02-WID", L=3.0, B=2.6, h=0.5, cx=3.0, cy=0.30, fck=30, phx=16, sx=150, phy=16, sy=150, N=1500),
    dict(id="F02-ECC", L=3.0, B=2.4, h=0.5, cx=3.0, cy=0.30, fck=30, phx=16, sx=125, phy=16, sy=125, N=1200, Mx=120),
]

o = print
o("# EV-04C-I01 RC04 Method B regression oracle — independent output\n")
o("Generated by `evidence/ev-04c-i01/rc04_method_b_regression.py` (closed form, no engine call). Unrounded values are quoted by "
  "`tests/Ksd.Core.Tests/EV04C_MethodBTests.cs`.\n")
o("| Fixture | Sec (gov B) | used | σ_A MPa | σ_face MPa | z_A mm | z_el mm | 0.9d mm | B1 | B2 | RC12 | open | U_B | U_A |")
o("|---|---|---|---:|---:|---:|---:|---:|---|---|---|---|---:|---:|")
cs = []
for f in F:
    rb, ra = run(f, "B"), run(f, "A")
    gb = max(rb, key=lambda r: r["U"]) if rb else None
    ga = max(ra, key=lambda r: r["U"]) if ra else None
    if gb is None: o(f"| {f['id']} | — | no section inside | | | | | | | | | | | |"); continue
    g = gb
    fm = lambda k: f"{g[k]:.1f}" if k in g else "—"
    o(f"| {f['id']} | {g['sec']} | {g['used']} | {fm('sA')} | {fm('sF')} | {fm('zA')} | {fm('zel')} | {0.9*g['d']:.1f} | {g.get('B1','—')} | {g.get('B2','—')} | {g['rc12']} | {g['open']} | {g['U']:.6f} | {ga['U']:.6f} |")
    nopen = sum(1 for r in rb if r["open"])
    cs.append(f'        [InlineData("{f["id"]}", {gb["U"]!r}, {ga["U"]!r}, {sum(1 for r in rb if r["elig"])}, {sum(1 for r in ra if r["elig"])}, {nopen})]')
o("\nσ_face > f_yd (434.78 MPa) makes the section open (eligibility withheld, no cap). z_A < 0.9d where the stress block or the cracked elastic lever arm is shorter.\n")
o("## C# InlineData (fixture, U_B governing, U_A governing, eligible sections B, eligible sections A, open sections B)\n\n```\n" + "\n".join(cs) + "\n```")
# boundary data used by the tests
o("\n## Boundary data\n")
s550 = F[1]
for fac, nm in ((1.0, "good"), (0.7, "poor")):
    rb = run(s550, "B", fac); ra = run(s550, "A", fac)
    o(f"- F01-S550 {nm} bond: U_B = {max(r['U'] for r in rb)!r}, U_A = {max(r['U'] for r in ra)!r}, eligible B = {sum(r['elig'] for r in rb)}, A = {sum(r['elig'] for r in ra)}")
for r in run(s550, "B"):
    if r["sec"] == "X+": o(f"- F01-S550 X+ detail: " + ", ".join(f"{k}={v!r}" for k, v in r.items()))
