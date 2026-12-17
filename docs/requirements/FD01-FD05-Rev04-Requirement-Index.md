# FD-01 … FD-05 Rev04 requirement identifier index (R1 audit CI-11, AUD-R1-015)

Recovered 2026-12-17 from the project's own specification repository `Eyob69840388/ksd-foundation-docs.` (commit d798d4d).
Only the identifiers and a truncated first line are reproduced, for traceability. The controlled source is the .docx identified by its SHA-256 below.
The documents themselves are not committed here. They are the owner's specifications, kept in the docs repository; whether to vendor them is a PM choice.

| Document | File | SHA-256 |
|---|---|---|
| FD-01 Rev04 | KSD-FD-01-Rev04.docx | `d05c74bdd3c125d58d526ea275b639ae2b2240bdf22ab774689746100b647c65` |
| FD-02 Rev04 | KSD-FD-02-Rev04.docx | `474e2131d8d328147d1377ab404733426f77514b388c689fca4e3d1dd5ef8882` |
| FD-03 Rev04 | KSD-FD-03-Rev04.docx | `28a6b5c4ac033a06f6a0945c2baec4e325642de674334bcc08ae9bd51f861c17` |
| FD-04 Rev04 | KSD-FD-04-Rev04.docx | `68ac864153cf73d98509f9399fa42bd41806ca65718627ce7abeaf231a4128dc` |
| FD-05 Rev04 | KSD-FD-05-Rev04.docx | `bc4a2e79918bbdc3b6ac6b5ae6cc08694a2a3d13fe3258a64193ca5ff34ab80e` |

`KSD-FD-01-Rev04-1.docx` is byte-identical to `KSD-FD-01-Rev04.docx` (same SHA-256).

## FD-01 Rev04 (27 identifiers)

| ID | First line (truncated) |
|---|---|
| SRS-01 | (first mention) Supersedes FD-01 Rev 0.2 for requirements interpretation after review. Preserves SRS-01–17 identifiers; adds SRS-18–27. Research memos… |
| SRS-02 | Import selected supports → confirm saved settings → Design All → optional Categorize. Three to four primary actions after preconditions; advanced pane… |
| SRS-03 | Select support joints; one column support per candidate unless mapped group; walls expand using connected shells, pier ID and base elevation. Preview… |
| SRS-04 | Two-list ETABS-style SLS/ULS/seismic/EQU selector with add/remove selected/all, multiselect, refresh and OK/cancel. Same project selection for every f… |
| SRS-05 | Common defaults and per-footing override: αcc=0.85, γc=1.50, S500, cover 60 mm, subject to code. Default founding level with group/individual override… |
| SRS-06 | Static SLS full contact. Seismic partial contact only under engineer-confirmed limits. Static ULS partial contact provisionally allowed only with veri… |
| SRS-07 | Analytical-first for all systems. Analytical final eligibility requires validated system-specific geometry, stiffness, load and contact domain. Outsid… |
| SRS-08 | Optimize L/W independently; square/equal-projection options; plan increment 100 mm, depth 50 mm, min D 300 mm editable. Geometry/detailing minima, fin… |
| SRS-09 | Investigate one-step alternative when D≥600 mm and area≥9 m², editable; recommend only after full verification and ≥10% concrete saving versus optimiz… |
| SRS-10 | Bar library 12/14/16/20/24/32 mm, uniform diameter per direction, X/Y may differ. Preferred spacing 100–250 mm in 50 mm increments, editable subject t… |
| SRS-11 | Optional axial pregrouping; default postdesign similarity. Separate system types, uniform/stepped and punching configurations. Automatic number or tar… |
| SRS-12 | Individual and group DOCX/PDF/XLSX/PNG/JPEG reports, A4 Kin branding where applicable. Each check includes source, equation, variables, substitution,… |
| SRS-13 | Versioned JSON primary and relational CSV exchange for future detailer: approved revision, geometry, coordinates, levels, steps, materials, reinforcem… |
| SRS-14 | Architecture proposals retained for FD-02: SQLite, native plugin/reusable core, design history, backup, ETABS 22 first, similarity tolerances 200/200/… |
| SRS-15 | (first mention) SRS-01 Native ETABS workflow for all six systems in SRS-15. Uniform thickness default; single-step and punching links retained as vali… |
| SRS-16 | Select support groups and system; suggest combined/strap/strip on conflict, never silently convert. Preserve support positions and loads. Strap nonbea… |
| SRS-17 | Saved defaults, batch design, exceptions-first review, individual overrides and selective redesign. Measure active engineer time, elapsed time, manual… |
| SRS-18 | (first mention) Supersedes FD-01 Rev 0.2 for requirements interpretation after review. Preserves SRS-01–17 identifiers; adds SRS-18–27. Research memos… |
| SRS-19 | RSA: preserve signed modal vectors and correlation; reconstruct covariance C=AρAᵀ with verified modal scaling, participation, missing mass, rigid cont… |
| SRS-20 | Support automatic recommendation, Simple, Recommended and Manual spring methods for all six systems. Simple: direct ks or justified corresponding pres… |
| SRS-21 | Use compression-only contact; solve biaxial partial contact by equilibrium, never clip negative pressure without redistribution. Nodal stiffness = are… |
| SRS-22 | After whole-project analytical sizing and preliminary grouping, generate separate ETABS model(s) for required systems. Intelligent FEM default; Full F… |
| SRS-23 | Automatically define/read back materials, thick shell sections as applicable, strap sections, offsets, local axes, stiffness modifiers, footprints, me… |
| SRS-24 | Compare like-for-like analytical/FEM pressures, integrated forces, displacements and reinforcement. Investigate differences above provisional 5% trigg… |
| SRS-25 | Finite candidate search with provably safe pruning, deterministic ranking, coupled reinforcement verification (punching depends on both directions), a… |
| SRS-26 | Verify bearing/contact, stability, sliding, settlement where supported, flexure in both directions, one-way shear, punching from loaded face through r… |
| SRS-27 | One immutable controlled code profile FD-05 and tolerance registry FD-04, using C02 as working register. 0.4νfcd provisional conservative face screen;… |

## FD-02 Rev04 (18 identifiers)

| ID | First line (truncated) |
|---|---|
| ARC-01 | (first mention) 1. Architecture boundaries — ARC-01 |
| ARC-02 | (first mention) 3. Typed contracts and persistence — ARC-02 |
| ARC-03 | (first mention) 5. Source integration — ARC-03, ARC-13 |
| ARC-04 | (first mention) 6. Owned FEM sandbox — ARC-04, ARC-14 |
| ARC-05 | (first mention) 9. Design orchestration — ARC-05, ARC-12 |
| ARC-06 | (first mention) 10. Optimization, grouping and invalidation — ARC-06, ARC-17 |
| ARC-07 | (first mention) 13. Reporting and detailer exchange — ARC-07, ARC-08 |
| ARC-08 | (first mention) 13. Reporting and detailer exchange — ARC-07, ARC-08 |
| ARC-09 | (first mention) 14. Release gates and traceability — ARC-09 |
| ARC-10 | (first mention) 2. Foundation strategies — ARC-10, ARC-11 |
| ARC-11 | (first mention) 2. Foundation strategies — ARC-10, ARC-11 |
| ARC-12 | (first mention) 9. Design orchestration — ARC-05, ARC-12 |
| ARC-13 | (first mention) 5. Source integration — ARC-03, ARC-13 |
| ARC-14 | (first mention) 6. Owned FEM sandbox — ARC-04, ARC-14 |
| ARC-15 | (first mention) 7. Soil model services — ARC-15 |
| ARC-16 | (first mention) 8. Seismic action service — ARC-16 |
| ARC-17 | (first mention) 10. Optimization, grouping and invalidation — ARC-06, ARC-17 |
| ARC-18 | (first mention) 11. UI and operational states — ARC-18 |

## FD-03 Rev04 (23 identifiers)

| ID | First line (truncated) |
|---|---|
| ETD-01 | –23 retained baseline |
| ETD-02 | Right-handed global and local systems, local z upward; reaction on structure negated to action on foundation. F=ΣFi; M_O=Σ(Mi+ri×Fi). Transfer to actu… |
| ETD-03 | Local rectangular plan L along x, B along y, centered origin. For downward N>0 define signed first moments Qx=∫xq dA and Qy=∫yq dA derived from equili… |
| ETD-04 | EQU verify stabilizing/destabilizing actions and uplift against approved design basis (no arbitrary factor of safety). Sliding demand H=√(Fx²+Fy²); re… |
| ETD-05 | Integrate actual signed distributed vertical load p=qgross−downward distributed loads over each free-body region. At each column/wall face, M=∫p lever… |
| ETD-06 | First-gen EC2 §§3.1, 3.2, 6.1, 9.2, 9.8. fcd=αcc fck/γc; fyd=fyk/γs (γs provisional 1.15 subject to confirmation). For rectangular singly reinforced s… |
| ETD-07 | EC2 §6.2.2 provisional: k=min(1+√(200/d),2), ρl=min(Asl/(bw d),0.02), vmin=0.035 k^1.5√fck; VRdc=[max(CRdc k(100ρl fck)^(1/3),vmin)+k1σcp]bw d, CRdc=0… |
| ETD-08 | EC2 §§6.4.2–6.4.5, 9.4.3. For internal rectangular footprint cX×cY and complete rounded perimeter at offset a: u=2(cX+cY)+2πa; enclosed area=cX cY+2(c… |
| ETD-09 | Vertical punching links optional after depth-first sizing. EC2 §6.4.5 generic reinforced perimeter expression vRd,cs=0.75vRd,c+1.5(d/sr)Asw fywd,ef si… |
| ETD-10 | EC2 §§8.4, 8.7, 9.8. fbd=2.25η1η2 fctd; lb,rqd=φσsd/(4fbd); lbd=α1α2α3α4α5 lb,rqd ≥ applicable lb,min (tension provisional max(0.3lb,rqd,10φ,100 mm)).… |
| ETD-11 | Crack control EC2 §7.3: simplified spacing/diameter tables only if applicable; explicit wk=sr,max(εsm−εcm), using approved effective tension area, str… |
| ETD-12 | EC8 §4.4.2.6 and applicable §5.8 plus foundation part 5: identify structural system, ductility class, supported element capacity, applicable overstren… |
| ETD-13 | One concentric step only. Compute actual volume V=LB hedge+Aplatform(hcentral−hedge); iterate thicknesses and platform boundaries. Check local effecti… |
| ETD-14 | Model plate/shell thickness and stiffness by actual geometry; correct offsets and supported footprint load transfer; no singular nodal force as defaul… |
| ETD-15 | Enumerate bounded L/W/D and reinforcement candidates on approved increments; prune only with proved bounds. Actual checks determine feasibility; prior… |
| ETD-16 | Report sequence: geometry and coordinate sketch; input table; six-component action table; weight/free-body diagram; pressure contour and contact polyg… |
| ETD-17 | Synthetic 3×3 m base, total gross N=1800 kN, Qx=1200 kNm, Qy=0. e=1200/1800=0.666667 m>L/6=0.5 m. t=3(1.5−0.666667)=2.5 m. Contact area=7.5 m²=83.333%… |
| ETD-18 | (first mention) 13. Common multi-support mechanics (ETD-18) |
| ETD-19 | (first mention) 14. Rectangular combined footing (ETD-19) |
| ETD-20 | (first mention) 15. Strap footing (ETD-20) |
| ETD-21 | (first mention) 16. Continuous column and wall strips (ETD-21) |
| ETD-22 | (first mention) 17. Additional resistance and detailing branches (ETD-22) |
| ETD-23 | (first mention) 18. Numerical seeds and engineering evidence (ETD-23) |

## FD-04 Rev04 (3 identifiers)

| ID | First line (truncated) |
|---|---|
| VVS-01 | (first mention) Supersedes FD-04 Rev 0.2 after review. Retains VVS-01–03 and T01–T46; adds corrective test suites and traceability. FD-01 defines scop… |
| VVS-02 | (first mention) 2. Central tolerance register (VVS-02) |
| VVS-03 | (first mention) 6. Requirement traceability (VVS-03) |

## FD-05 Rev04 (17 identifiers)

| ID | First line (truncated) |
|---|---|
| AC01 | EC0 §6; EC1 — Selected concurrent SLS/ULS/EQU actions; no ordinary combination generator |
| GT01 | EC7-1 §6 — Bearing resistance, net/gross basis, effective area and stability |
| GT02 | EC7-1 §6 — Sliding; effective normal force, interface strength, passive resistance only if justified |
| GT03 | EC7-1 §6; EC7-2 — Settlement and investigation data; pressure–settlement provenance |
| RC01 | 3; 2.4.2.4 — Material strengths and partial factors |
| RC02 | 4 — Durability, exposure, cover |
| RC03 | 6.1 — Flexure and axial force |
| RC04 | 6.2.2–6.2.3 — One-way shear, with/without links |
| RC05 | 6.3 — Torsion |
| RC06 | 6.4.4; Eq. 6.51 — Footing punching, eccentricity, relevant perimeters |
| RC07 | 6.4.5; 9.4.3 — Face crushing, punching links, kmax |
| RC08 | 6.5 — Strut-and-tie |
| RC09 | 6.2.5 — Interface shear |
| RC10 | 6.7 — Local bearing |
| RC11 | 7.3–7.4 — Cracking and deflection |
| RC12 | 8.2; 8.4; 8.7 — Spacing, anchorage, laps |
| RC13 | 9.2–9.3; 9.8 — Beam, slab and foundation detailing |


FD-04 Rev04 also defines verification test suites T01–T46 (for example T01 exact arithmetic, T02 code oracle, T04 rigid contact). They are referenced by VVS-01 to VVS-03 and are not indexed individually here.

**R1 traceability note:** FD-05 RC06 is titled "6.4.4; Eq. 6.51: footing punching, eccentricity, relevant perimeters". Eccentric punching is therefore within the RC06 requirement. R1 keeps it BLOCKED pending gate 4; see docs/eng/R1-corrections/W04-Eccentric-Punching-Methodology.md.
