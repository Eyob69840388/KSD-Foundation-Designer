#!/usr/bin/env python3
"""EV-04C-R01: RC04 longitudinal-reinforcement eligibility study (CES 149 §6.2.2(1), Figure 6.3). Independent closed form; does NOT
import or call the KSD engine. Run: python3 -I evidence/ev-04c-r01/rc04_eligibility_study.py > evidence/ev-04c-r01/rc04_eligibility_output.md

Methods compared at every RC04 critical section (d from the support face, both directions, both sides):
  A  full yield:  sigma_sd = f_yd                                  (implemented, conservative reference)
  B  actual stress with the shift rule (a_l = d, members without shear reinforcement, §6.2.2(5)/§9.2.1.3(2)), anchorage envelope:
       B1 (Figure 6.3 literal): the shifted tensile force at A + d equals M(A)/z  -> need l_avail >= l_bd(sigma_A) + d
       B2 (at the section A):   the shifted tensile force at A equals M(A - d)/z = M(face)/z -> need l_avail >= l_bd(sigma_face)
       B = eligible only if B1 and B2 are both satisfied (envelope); sigma capped at f_yd
  C  all provided steel counted (diagnostic only; historical engine behaviour before EV-04)
Basis: straight bottom bars, good bond (eta1 = 1), eta2 = 1 (phi <= 32), alpha1..5 = 1 (no cover/confinement credit),
l_b,rqd = (phi/4) sigma_sd/f_bd (§8.4.3), l_bd = max(l_b,rqd, l_b,min), l_b,min = max(0.3 l_b,rqd, 10 phi, 100 mm) (§8.4.4).
Lever arm z = d (1 - 0.5 omega), omega = A_s f_yd/(b d f_cd) (yield lever arm; slightly conservative for sigma < f_yd).
Loads as the KSD R1 convention (EV-02B corrected): N' = N_col + gG (W_slab + W_backfill(A - A_s)); structural net upward pressure
outside the support = linear rigid contact - gG (gc h + gs (D - h)). Full contact required (fixtures are inside the R1 domain).
Units: kN, m internally; reported N/mm/MPa where marked.
"""
import math

GC, GS, D_F, COVER, GAMMA_C, GAMMA_S, FYK = 25.0, 18.0, 1.5, 60.0, 1.5, 1.15, 500.0
FCTK = {20: 1.5, 25: 1.8, 30: 2.0, 40: 2.5}          # Table 3.1 f_ctk,0.05 (C40/50 2.5 used only for the fck 40 sizing fixture)
FYD = FYK / GAMMA_S
STEEL = 7850.0                                         # kg/m3


def bars(width_mm, phi, s):
    n = math.floor((width_mm - 2 * COVER - phi) / s) + 1
    return n


def study(f):
    L, B, h = f["L"], f["B"], f["h"]; cx, cy = f["cx"], f["cy"]; fck = f["fck"]
    phx, sx, phy, sy = f["phx"], f["sx"], f["phy"], f["sy"]
    gG = 1.35
    A, As_sup = L * B, cx * cy
    Hb = D_F - h
    Wc, Wb = GC * A * h, GS * Hb * (A - As_sup)
    N = f["N"] + gG * (Wc + Wb)
    My, Mx = f.get("My", 0.0), f.get("Mx", 0.0)
    kx, ky = 12 * My / (B * L ** 3), 12 * Mx / (L * B ** 3)
    qmin = N / A - abs(kx) * L / 2 - abs(ky) * B / 2
    wd = gG * (GC * h + GS * Hb)
    fcd, fctd = 0.85 * fck / GAMMA_C, 0.85 * FCTK[fck] / GAMMA_C
    fbd = 2.25 * fctd
    nx, ny = bars(B * 1000, phx, sx), bars(L * 1000, phy, sy)       # x-bars are spread across B, y-bars across L
    Asx, Asy = nx * math.pi * phx ** 2 / 4, ny * math.pi * phy ** 2 / 4  # total mm2
    dx = h * 1000 - COVER - phx / 2; dy = h * 1000 - COVER - phx - phy / 2
    rows = []
    for direc, side in (("X", 1), ("X", -1), ("Y", 1), ("Y", -1)):
        if direc == "X":
            half, face, d, As, b, phi, k1 = L / 2, cx / 2, dx, Asx, B, phx, side * kx
        else:
            half, face, d, As, b, phi, k1 = B / 2, cy / 2, dy, Asy, L, phy, -side * ky
        dm = d / 1000; xs = face + dm
        if xs >= half:
            rows.append(dict(sec=f"{direc}{'+' if side > 0 else '-'}", inside=False)); continue
        p0 = N / A - wd                                            # uniform part of the net upward pressure
        def V(a):  # net upward force beyond section at distance a from centre (kN), full width b
            return b * (p0 * (half - a) + k1 * (half ** 2 - a ** 2) / 2)
        def M(a):  # moment of that force about the section (kN m)
            return b * (p0 * (half - a) ** 2 / 2 + k1 * (half ** 3 / 3 - a * half ** 2 / 2 + a ** 3 / 6))
        VEd, MA, Mf = V(xs), M(xs), M(face)
        omega = As * FYD / (b * 1000 * d * fcd)
        z = d * (1 - 0.5 * omega)
        sA, sF = MA * 1e6 / (z * As), Mf * 1e6 / (z * As)          # MPa
        flex_ok = sF <= FYD * (1 + 1e-12)
        avail = (half - xs) * 1000 - COVER                         # straight length beyond the section, mm
        def lbd(sig):
            sig = min(sig, FYD); lb = phi / 4 * sig / fbd
            return max(lb, 0.3 * lb, 10 * phi, 100.0)
        lA, l1, l2 = lbd(FYD), lbd(sA), lbd(sF)
        elig = {"A": avail >= lA + d - 1e-9, "B1": avail >= l1 + d - 1e-9, "B2": avail >= l2 - 1e-9}
        elig["B"] = elig["B1"] and elig["B2"]; elig["C"] = True
        k = min(1 + math.sqrt(200 / d), 2.0); vmin = 0.035 * k ** 1.5 * math.sqrt(fck)
        res = {}
        for m in ("A", "B", "C"):
            asl = As if elig[m] else 0.0
            rho = min(asl / (b * 1000 * d), 0.02)
            v1 = 0.18 / GAMMA_C * k * (100 * rho * fck) ** (1 / 3)
            VR = max(v1, vmin) * b * 1000 * d / 1000
            res[m] = dict(asl=asl, VRd=VR, U=abs(VEd) / VR, branch="v1" if v1 > vmin else "vmin")
        rows.append(dict(sec=f"{direc}{'+' if side > 0 else '-'}", inside=True, d=d, VEd=VEd, MA=MA, Mf=Mf, sA=sA, sF=sF, z=z,
                         avail=avail, lA=lA, l1=l1, l2=l2, elig=elig, res=res, flex_ok=flex_ok, As=As))
    ins = [r for r in rows if r["inside"]]
    gov = {m: (max(ins, key=lambda r: r["res"][m]["U"]) if ins else None) for m in ("A", "B", "C")}
    # punching-scope flag (R1 concentric screening needs the 2d perimeter inside the plan)
    dav = (dx + dy) / 2000
    punch_edge = (cx / 2 + 2 * dav > L / 2) or (cy / 2 + 2 * dav > B / 2)
    conc = A * h
    steel = (nx * (L - 2 * COVER / 1000) * math.pi * (phx / 1000) ** 2 / 4 + ny * (B - 2 * COVER / 1000) * math.pi * (phy / 1000) ** 2 / 4) * STEEL
    return dict(rows=rows, gov=gov, qmin=qmin, punch_edge=punch_edge, conc=conc, steel=steel, N=N, fbd=fbd)


def required_h(f, m):
    for hmm in range(300, 1501, 50):
        g = dict(f, h=hmm / 1000)
        r = study(g)
        if r["gov"][m] is None: return hmm, r
        if r["gov"][m]["res"][m]["U"] <= 1 + 1e-12: return hmm, r
    return None, None


F = [
    dict(id="F01-R88", note="row 8.8 (EV-02 historical inputs, corrected backfill)", L=3.0, B=3.0, h=0.6, cx=0.4, cy=0.4, fck=30, phx=16, sx=150, phy=16, sy=150, N=2100, My=270),
    dict(id="F01-S550", note="B8 Thickness_governed_by_one_way_shear (500 -> 550 case)", L=3.0, B=3.0, h=0.5, cx=0.6, cy=0.6, fck=30, phx=16, sx=100, phy=16, sy=100, N=2100),
    dict(id="F01-LOCK", note="B8 locked plan 3200x2400 (no R1-feasible h under A)", L=3.2, B=2.4, h=0.6, cx=0.5, cy=0.5, fck=30, phx=16, sx=100, phy=16, sy=100, N=2100),
    dict(id="F01-P40", note="B8 punching-governed case, C40/50", L=3.4, B=3.4, h=0.5, cx=0.4, cy=0.4, fck=40, phx=16, sx=100, phy=16, sy=100, N=2100),
    dict(id="F01-FLX", note="B8 flexure-governed case", L=3.4, B=3.4, h=0.7, cx=0.6, cy=0.6, fck=30, phx=16, sx=200, phy=16, sy=200, N=2100),
    dict(id="F01-SML", note="small footing, light load, C25/30", L=2.0, B=2.0, h=0.4, cx=0.3, cy=0.3, fck=25, phx=12, sx=150, phy=12, sy=150, N=800),
    dict(id="F01-LRG", note="large footing, heavy load", L=4.0, B=4.0, h=0.8, cx=0.6, cy=0.6, fck=30, phx=20, sx=150, phy=20, sy=150, N=4000),
    dict(id="F01-HVY", note="high reinforcement ratio T25@100", L=3.0, B=3.0, h=0.55, cx=0.5, cy=0.5, fck=30, phx=25, sx=100, phy=25, sy=100, N=2500),
    dict(id="F01-LGT", note="low reinforcement ratio T12@200, C20/25", L=2.8, B=2.8, h=0.55, cx=0.4, cy=0.4, fck=20, phx=12, sx=200, phy=12, sy=200, N=1800),
    dict(id="F01-ECC", note="eccentric action My = 400 kNm", L=3.0, B=3.0, h=0.6, cx=0.5, cy=0.5, fck=30, phx=16, sx=125, phy=16, sy=125, N=2200, My=400),
    dict(id="F01-RCT", note="rectangular plan 3600x2600", L=3.6, B=2.6, h=0.65, cx=0.5, cy=0.5, fck=30, phx=16, sx=150, phy=16, sy=150, N=2600),
    dict(id="F01-BIX", note="biaxial moments, C25/30, T20@200", L=3.0, B=3.0, h=0.6, cx=0.45, cy=0.45, fck=25, phx=20, sx=200, phy=20, sy=200, N=2400, My=250, Mx=150),
    dict(id="F02-NAR", note="wall footing, 0.25 wall full length, B 1800", L=3.0, B=1.8, h=0.4, cx=3.0, cy=0.25, fck=30, phx=12, sx=150, phy=12, sy=150, N=840),
    dict(id="F02-WID", note="wall footing, 0.30 wall full length, B 2600", L=3.0, B=2.6, h=0.5, cx=3.0, cy=0.30, fck=30, phx=16, sx=150, phy=16, sy=150, N=1500),
    dict(id="F02-ECC", note="wall footing with transverse moment Mx = 120 kNm", L=3.0, B=2.4, h=0.5, cx=3.0, cy=0.30, fck=30, phx=16, sx=125, phy=16, sy=125, N=1200, Mx=120),
]

o = print
o("# EV-04C-R01 RC04 eligibility study — independent output\n")
o("Generated by `evidence/ev-04c-r01/rc04_eligibility_study.py` (closed form, no engine call). Unrounded values in the CSV block; tables rounded for reading.\n")
o("## 1. Governing section per method at the fixture thickness\n")
o("| Fixture | h mm | q_min kPa | Sec | d mm | V_Ed kN | M_A kNm | σ_A MPa | σ_face MPa | l_avail mm | A: l_bd+d | B1: l_bd(σ_A)+d | B2: l_bd(σ_face) | Elig A/B/C | V_Rd A | V_Rd B | V_Rd C | U A | U B | U C |")
o("|---|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|")
csv = ["fixture,h_mm,section,d_mm,VEd_kN,MA_kNm,Mface_kNm,sigmaA_MPa,sigmaFace_MPa,z_mm,l_avail_mm,lbd_A_mm,lbd_B1_mm,lbd_B2_mm,eligA,eligB1,eligB2,eligB,AslA_mm2,AslB_mm2,AslC_mm2,VRdA_kN,VRdB_kN,VRdC_kN,UA,UB,UC"]
summary = []
for f in F:
    r = study(f)
    assert r["qmin"] >= 0, f["id"] + " outside full contact"
    for row in r["rows"]:
        if not row["inside"]: continue
        e = row["elig"]; rs = row["res"]
        csv.append(",".join(str(x) for x in [f["id"], f["h"] * 1000, row["sec"], row["d"], row["VEd"], row["MA"], row["Mf"], row["sA"], row["sF"], row["z"], row["avail"],
                   row["lA"], row["l1"], row["l2"], e["A"], e["B1"], e["B2"], e["B"], rs["A"]["asl"], rs["B"]["asl"], rs["C"]["asl"], rs["A"]["VRd"], rs["B"]["VRd"], rs["C"]["VRd"],
                   rs["A"]["U"], rs["B"]["U"], rs["C"]["U"]]))
    g = r["gov"]["B"]
    if g is None:
        o(f"| {f['id']} | {f['h']*1000:.0f} | {r['qmin']:.1f} | — | | | | | | | | | | no section inside (NA) | | | | | | |"); continue
    yn = lambda b: "Y" if b else "N"
    rs = g["res"]
    o(f"| {f['id']} | {f['h']*1000:.0f} | {r['qmin']:.1f} | {g['sec']} | {g['d']:.0f} | {g['VEd']:.1f} | {g['MA']:.1f} | {g['sA']:.1f} | {g['sF']:.1f} | {g['avail']:.0f} | {g['lA']+g['d']:.0f} | {g['l1']+g['d']:.0f} | {g['l2']:.0f} | "
      f"{yn(g['elig']['A'])}/{yn(g['elig']['B'])}/Y | {rs['A']['VRd']:.1f} | {rs['B']['VRd']:.1f} | {rs['C']['VRd']:.1f} | {r['gov']['A']['res']['A']['U']:.4f} | {rs['B']['U']:.4f} | {r['gov']['C']['res']['C']['U']:.4f} |")

o("\nσ = M/(z·A_s) with the full-width moment and total steel of the direction; σ_face > f_yd (434.8 MPa) would mean flexure is inadequate (flagged below).\n")
o("## 2. Minimum thickness for RC04 alone (same bars, 50 mm steps) and quantities\n")
o("| Fixture | Note | h_req A | h_req B | h_req C | B vs A concrete saving m³ | Punching 2d-perimeter at h_req A / B / C | Concrete A / B / C m³ | Steel kg | σ_face ≤ f_yd at h_req B |")
o("|---|---|---:|---:|---:|---:|---|---|---:|---|")
for f in F:
    hr = {m: required_h(f, m) for m in "ABC"}
    def cell(m): return "—" if hr[m][0] is None else f"{hr[m][0]}"
    def pe(m): return "—" if hr[m][1] is None else ("edge→BLOCKED" if hr[m][1]["punch_edge"] else "inside")
    def cq(m): return "—" if hr[m][1] is None else f"{hr[m][1]['conc']:.3f}"
    sav = "" if hr["A"][0] is None or hr["B"][0] is None else f"{hr['A'][1]['conc'] - hr['B'][1]['conc']:.3f}"
    fl = "—" if hr["B"][1] is None else ("yes" if all(rw["flex_ok"] for rw in hr["B"][1]["rows"] if rw["inside"]) else "NO (flexure governs)")
    st = study(f)["steel"]
    o(f"| {f['id']} | {f['note']} | {cell('A')} | {cell('B')} | {cell('C')} | {sav} | {pe('A')} / {pe('B')} / {pe('C')} | {cq('A')} / {cq('B')} / {cq('C')} | {st:.1f} | {fl} |")
    summary.append((f["id"], hr["A"][0], hr["B"][0], hr["C"][0]))

o("\nh_req considers RC04 only; bearing, flexure, punching, crack and detailing checks are evaluated by the engine sizer and may govern. \"edge→BLOCKED\": at that thickness the concentric punching screening is outside the R1 domain (2d perimeter reaches a free edge), so the candidate is BLOCKED in KSD.\n")
o("## 3. Cross-checks against engine results already on record\n")
r88 = study(F[0])["gov"]
o(f"- Row 8.8 Method A U = {r88['A']['res']['A']['U']!r} (engine EV-04 test: 1.0202541182879972).")
s5 = study(F[1]); s55 = study(dict(F[1], h=0.55))
o(f"- F01-S550 Method A: U(500) = {s5['gov']['A']['res']['A']['U']!r} > 1, U(550) = {s55['gov']['A']['res']['A']['U']!r} ≤ 1 (engine sizer: 550 governed by RC04).")
o(f"- F01-S550 Method C: U(500) = {s5['gov']['C']['res']['C']['U']!r} (engine before EV-04: 500 feasible).")
o("\n## 4. Unrounded section data (CSV)\n\n```csv\n" + "\n".join(csv) + "\n```")
