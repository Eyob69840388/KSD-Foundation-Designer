"""ENG-02 / OD-4 benchmark: EC2 Eq. 6.51 footing punching with unreduced vs reduced MEd.
Research oracle only (not production code). Rigid full-contact linear net pressure
p(x,y) = p0 + gx*x (column-centred coordinates). Closed-form area moments of the rounded
control region are cross-checked by independent Monte-Carlo-free grid quadrature."""
import math

def region_props(c1, c2, a):
    """Area A and second moment Iyy=int x^2 dA of rounded rectangle (c1 along x, c2 along y, offset a)."""
    A = c1*c2 + 2*(c1+c2)*a + math.pi*a*a
    h = c1/2
    I = c2*c1**3/12                                  # core
    I += 2*c2*(((h+a)**3 - h**3)/3)                  # strips beyond x-faces
    I += 2*a*c1**3/12                                # strips beyond y-faces
    I += 4*(h*h*math.pi*a*a/4 + 2*h*a**3/3 + math.pi*a**4/16)  # quarter discs
    return A, I

def perimeter_props(c1, c2, a):
    """u and W (EC2 6.41 generalised to offset a, moment about axis parallel to c2)."""
    u = 2*(c1+c2) + 2*math.pi*a
    W = c1*c1/2 + c1*c2 + 2*c2*a + 4*a*a + math.pi*a*c1
    return u, W

def grid_check(c1, c2, a, n=1200):
    """Independent quadrature: midpoint grid over bounding box, point-in-region test."""
    X = c1/2 + a; Y = c2/2 + a; dx = 2*X/n; dy = 2*Y/n; A = I = 0.0
    for i in range(n):
        x = -X + (i+0.5)*dx; ax = max(abs(x)-c1/2, 0)
        for j in range(n):
            y = -Y + (j+0.5)*dy; ay = max(abs(y)-c2/2, 0)
            if ax*ax + ay*ay <= a*a:
                A += dx*dy; I += x*x*dx*dy
    return A, I

def run(N=2700.0, M=300.0, L=3.0, B=3.0, c=0.6, d=0.52, fck=30.0, rho=0.004028, gc=1.5, k_tab=0.60):
    p0 = N/(L*B); gx = M/(B*L**3/12)                 # net structural pressure (kPa, kPa/m)
    dmm = d*1000; kk = min(1+math.sqrt(200/dmm), 2)
    vrc = max(0.18/gc*kk*(100*rho*fck)**(1/3), 0.035*kk**1.5*fck**0.5)  # MPa
    rows = []; best = {'U':(0,0), 'R':(0,0)}
    n = 2000
    for i in range(1, n+1):
        a = 2*d*i/n
        A, I = region_props(c, c, a); u, W = perimeter_props(c, c, a)
        Vred = N - p0*A                              # kN
        dM = gx*I                                    # kNm relief moment of pressure inside perimeter
        vRd = vrc*2*d/a                              # MPa
        vU = Vred/(u*d)/1000*(1 + k_tab*M*u/(Vred*W))
        vR = Vred/(u*d)/1000*(1 + k_tab*(M-dM)*u/(Vred*W))
        UU, UR = vU/vRd, vR/vRd
        if UU > best['U'][0]: best['U'] = (UU, a)
        if UR > best['R'][0]: best['R'] = (UR, a)
        if i % 250 == 0: rows.append((a, A, I, Vred, dM, M-dM, vU, vR, vRd, UU, UR))
    return p0, gx, kk, vrc, rows, best

if __name__ == '__main__':
    for (c1, a) in [(0.6, 0.26), (0.6, 0.52), (0.6, 1.04), (0.4, 0.8)]:
        A, I = region_props(c1, c1, a); Ag, Ig = grid_check(c1, c1, a)
        print(f'check c={c1} a={a}: A={A:.6f} grid={Ag:.6f} relerr={abs(A-Ag)/A:.1e}; I={I:.6f} grid={Ig:.6f} relerr={abs(I-Ig)/I:.1e}')
    for M in (0.0, 150.0, 300.0, 600.0):
        p0, gx, kk, vrc, rows, best = run(M=M)
        print(f'\nM={M} kNm: p0={p0:.3f} kPa gx={gx:.3f} kPa/m k={kk:.6f} vRd,c0={vrc:.6f} MPa')
        print(' a(m)   A(m2)    I(m4)    Vred(kN)  dM(kNm)  Mred    vEd,U   vEd,R   vRd     U_unred U_red')
        for r in rows: print(' '.join(f'{v:8.4f}' for v in r))
        print(f' max U unreduced={best["U"][0]:.6f} at a={best["U"][1]:.4f}; reduced={best["R"][0]:.6f} at a={best["R"][1]:.4f}; ratio={best["R"][0]/best["U"][0]:.4f}')

def run_biaxial(N=2700.0, Mx=212.132, My=212.132, L=3.0, B=3.0, c=0.6, d=0.52, fck=30.0, rho=0.004028, gc=1.5, k_tab=0.60):
    """Biaxial: additive two-axis form (screening; ADV-01 C23 VR) vs SRSS form, unreduced and reduced."""
    p0 = N/(L*B); gx = My/(B*L**3/12); gy = Mx/(L*B**3/12)
    dmm = d*1000; kk = min(1+math.sqrt(200/dmm), 2)
    vrc = max(0.18/gc*kk*(100*rho*fck)**(1/3), 0.035*kk**1.5*fck**0.5)
    out = {}
    for name in ('add_U','add_R','srss_U','srss_R'):
        best = (0, 0)
        for i in range(1, 2001):
            a = 2*d*i/2000
            A, I = region_props(c, c, a); u, W = perimeter_props(c, c, a)
            V = N - p0*A
            mx, my = (Mx, My) if name.endswith('U') else (Mx-gy*I, My-gx*I)
            tx, ty = k_tab*mx*u/(V*W), k_tab*my*u/(V*W)
            beta = 1 + (tx+ty if name.startswith('add') else math.hypot(tx, ty))
            U = V/(u*d)/1000*beta/(vrc*2*d/a)
            if U > best[0]: best = (U, a)
        out[name] = best
    return out

if __name__ == '__main__':
    print('\nBiaxial Mx=My=212.132 kNm (resultant 300):')
    for k, v in run_biaxial().items(): print(f' {k}: maxU={v[0]:.6f} at a={v[1]:.4f}')
