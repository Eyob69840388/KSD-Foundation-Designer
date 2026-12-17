#!/usr/bin/env python3
"""
R1 audit W05 (gate 5): DIAGNOSTIC study of where the rigid-footing (linear pressure) analytical method stays close to an
elastic plate on a Winkler foundation. This is NOT the gate-5 calibration (that needs a PO-approved FEM reference and a
holdout set). It is an independent, reproducible indication that informs the candidate applicability criteria
(docs/eng/R1-corrections/W05-Analytical-Applicability.md).

Model: Kirchhoff plate (E, nu, h), free edges, on bilateral Winkler springs k (kN/m^3), concentric column load N spread
uniformly over the column footprint c x c. Discrete energy method on an n x n node grid (natural free-edge conditions):
  U = 1/2 D sum_nodes A_i [w_xx^2 + w_yy^2 + 2 nu w_xx w_yy] + D(1-nu) sum_cells A_c w_xy^2 + 1/2 k sum_nodes A_i w^2 - f.w
Self-checks: (1) 1-D version vs Hetenyi closed form (free-free beam, central point load); (2) rigid limit -> uniform
pressure; (3) mesh refinement of the reported ratios.
Units: kN, m. Run: python3 winkler_plate_study.py > winkler_plate_study_output.txt
"""
import math
import numpy as np


def second_diff(n, hstep):
    """Rows for interior nodes (1..n-2): central 2nd difference; edge rows zero (free-edge natural condition)."""
    D = np.zeros((n, n))
    for i in range(1, n - 1):
        D[i, i - 1], D[i, i], D[i, i + 1] = 1, -2, 1
    return D / hstep ** 2


def trib(n):
    t = np.ones(n)
    t[0] = t[-1] = 0.5
    return t


def beam_center_deflection(L, EI, kb, P, n):
    h = L / (n - 1)
    Dxx = second_diff(n, h)
    W = np.diag(trib(n) * h)
    K = EI * Dxx.T @ W @ Dxx + kb * W
    f = np.zeros(n)
    f[n // 2] = P
    return np.linalg.solve(K, f)[n // 2]


def hetenyi(L, EI, kb, P):
    lam = (kb / (4 * EI)) ** 0.25
    lL = lam * L
    return P * lam / (2 * kb) * (math.cosh(lL) + math.cos(lL) + 2) / (math.sinh(lL) + math.sin(lL))


def plate(L, h, c, N, k, E=30e6, nu=0.2, n=41):
    """Square L x L plate. Returns pressures (kN/m^2) grid, x coords, face moment (kN.m, whole width) at x = c/2."""
    D = E * h ** 3 / (12 * (1 - nu ** 2))
    s = L / (n - 1)
    x = np.linspace(-L / 2, L / 2, n)
    I = np.eye(n)
    d2 = second_diff(n, s)
    Dxx = np.kron(I, d2)        # index = j*n + i  (j = y row, i = x column)
    Dyy = np.kron(d2, I)
    tr = trib(n) * s
    An = np.kron(tr, tr)
    Wn = np.diag(An)
    # w_xy at cell centres from the 4 corners
    m = (n - 1) ** 2
    Dxy = np.zeros((m, n * n))
    r = 0
    for j in range(n - 1):
        for i in range(n - 1):
            a, b, cc, d = j * n + i, j * n + i + 1, (j + 1) * n + i, (j + 1) * n + i + 1
            Dxy[r, a], Dxy[r, b], Dxy[r, cc], Dxy[r, d] = 1, -1, -1, 1
            r += 1
    Dxy /= s * s
    Wc = np.eye(m) * s * s
    K = D * (Dxx.T @ Wn @ Dxx + Dyy.T @ Wn @ Dyy + nu * (Dxx.T @ Wn @ Dyy + Dyy.T @ Wn @ Dxx) + 2 * (1 - nu) * Dxy.T @ Wc @ Dxy) + k * Wn
    inside = np.kron((np.abs(x) <= c / 2 + 1e-9).astype(float), (np.abs(x) <= c / 2 + 1e-9).astype(float))
    f = inside * An
    f *= N / f.sum()
    w = np.linalg.solve(K, f)
    p = (k * w).reshape(n, n)
    # face moment: integrate reaction minus nothing (outside the column) about the face line x = c/2, for x > c/2
    col = np.abs(x) <= c / 2 + 1e-9
    face = c / 2
    trx = trib(n) * s
    Mface = 0.0
    for i, xi in enumerate(x):
        if xi > face + 1e-9:
            Mface += (p[:, i] * trx).sum() * trx[i] * (xi - face)
    # half-cell at the face node
    return p, x, Mface


def rigid(L, c, N):
    q = N / (L * L)
    return q, q * L * (L / 2 - c / 2) ** 2 / 2


def main():
    print("W05 Winkler plate diagnostic (NOT gate-5 calibration)")
    print("== Self-check 1: 1-D discretisation vs Hetenyi free-free beam, central point load ==")
    for (L, EI, kb, P) in [(3.0, 30e6 * 1.0 * 0.6 ** 3 / 12, 50000 * 1.0, 1000), (6.0, 30e6 * 1.0 * 0.4 ** 3 / 12, 50000 * 1.0, 1000)]:
        exact = hetenyi(L, EI, kb, P)
        for n in (41, 81, 161):
            fd = beam_center_deflection(L, EI, kb, P, n)
            print(f"L {L} EI {EI:.4g} kb {kb:.4g}: n {n:4d} w_c {fd:.6e} Hetenyi {exact:.6e} rel {abs(fd - exact) / exact:.3e}")
    print("== Self-check 2: rigid limit (E x 1e6) ==")
    p, x, M = plate(3.0, 0.6, 0.4, 2000, 50000, E=30e12, n=31)
    q, Mr = rigid(3.0, 0.4, 2000)
    print(f"p_max/q_rigid {p.max() / q:.6f}  p_min/q_rigid {p.min() / q:.6f}  M_face/M_rigid {M / Mr:.6f}")
    print("== Self-check 3: mesh refinement (L 3, h 0.6, k 50 MN/m3) ==")
    for n in (31, 41, 51):
        p, x, M = plate(3.0, 0.6, 0.4, 2000, 50000, n=n)
        q, Mr = rigid(3.0, 0.4, 2000)
        print(f"n {n}: p_max/q {p.max() / q:.4f} p_corner/q {p[0, 0] / q:.4f} M_face/M_rigid {M / Mr:.4f}")
    print("== Study: square footing, column 0.4 m, E_c 30 GPa (gross), nu 0.2, concentric N 2000 kN, n = 41 ==")
    print("L(m)  h(m)  overhang/h  k(MN/m3)  K_r=(E_c/E_s)(h/L)^3/12 [E_s~k.L]  p_max/q  p_corner/q  M_face/M_rigid")
    rows = []
    for L in (2.0, 3.0, 4.0, 5.0):
        for h in (0.4, 0.6, 0.8, 1.0):
            ov = (L - 0.4) / 2 / h
            for kMN in (20, 50, 100):
                k = kMN * 1000.0
                Es = k * L
                Kr = 30e6 / Es * (h / L) ** 3 / 12
                p, x, M = plate(L, h, 0.4, 2000, k, n=41)
                q, Mr = rigid(L, 0.4, 2000)
                rows.append((L, h, ov, kMN, Kr, p.max() / q, p[0, 0] / q, M / Mr))
                print(f"{L:4.1f}  {h:4.1f}  {ov:6.3f}  {kMN:5d}  {Kr:10.4f}  {p.max() / q:7.4f}  {p[0, 0] / q:7.4f}  {M / Mr:7.4f}")
    print("== Summary against the TOL-T08 5 % investigation trigger (face moment, unconservative side only) ==")
    for lim in (1.0, 1.5, 2.0, 2.5, 3.0):
        sel = [r for r in rows if r[2] <= lim]
        if sel:
            worst = max(sel, key=lambda r: r[7])
            print(f"overhang/h <= {lim}: {len(sel)} cases, max M_face/M_rigid {worst[7]:.4f}, min {min(r[7] for r in sel):.4f}, "
                  f"max p_max/q {max(r[5] for r in sel):.4f}")


if __name__ == "__main__":
    main()
