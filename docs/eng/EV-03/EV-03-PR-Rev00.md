# KSD Foundation Designer | EV-03-PR Rev00
**Candidate parameter register — 2026-12-08**

Companion to EV-03 Rev00. Stable EV keys below are documentation keys, not new software IDs. Map to existing P keys by inspecting repository; do not overwrite IDs or invent mapping. Known mappings from earlier engineering records are indicative and must be confirmed against current register. Every row is candidate only; production activation NO. T = supplied text basis; N = recommendation subject to National Annex; E = engineer/project selection; S = supplementary unverified Ethiopian applicability. T/N does not imply controlled-copy approval. Record exact PDF hash, printed clause/table, edition, applicability, units, existing parameter key, old/new values, verification test, reviewer and activation decision in implementation matrix. Do not populate pending production values until authorized.

| EV key | Value / rule | Unit | Source | Status | Existing ID hint |
|---|---|---|---|---|---|
| A01 | αcc .85 | ratio | CES149 3.1.6 | T/N | audit |
| A02 | αct .85 | ratio | 3.1.6 | T/N | audit |
| A03 | γc 1.5/1.2/1.0 persistent/accidental/SLS | ratio | Table2.1N | T/N | audit |
| A04 | γs 1.15/1/1 same situations | ratio | Table2.1N | T/N | audit |
| A05 | Es 200000 | MPa | 3.2.7 | T | audit |
| A06 | fyk 500 | MPa | project | E | audit |
| A07 | fctm 2.2/2.6/2.9; fctk,.05 1.5/1.8/2.0 | MPa | Table3.1 C20/25–C30/37 | T | P18 tensile table audit |
| A08 | λ .8, η 1, εcu3 .0035 for fck≤50 | ratio | 3.1.7 | T | audit |
| B01 | Asmin coefficient .26 | ratio | 9.2.1.1 | T/N | P39 |
| B02 | Asmin floor .0013 | ratio | 9.2.1.1 | T/N | P40 |
| B03 | Asmax .04Ac outside laps | ratio | 9.2.1.1 | T/N | P19 |
| B04 | footing φmin 8 | mm | 9.8.2.1 | T/N | P25 |
| B05 | preferred Ø12–32; spacing100–250 step50 | mm | owner | E | audit |
| C01 | CRdc .18/γc | ratio | 6.2.2 | T/N | audit |
| C02 | k1 .15 | ratio | 6.2.2 | T/N | audit |
| C03 | size factor cap2, reference200 | ratio/mm | 6.2.2 | T | audit |
| C04 | ρl cap .02 | ratio | 6.2.2 | T | audit |
| C05 | vmin coefficient .035 | formula coefficient | 6.3N | T/N | audit |
| C06 | σcp<.2fcd | ratio | 6.2.2 | T | audit |
| C07 | eligible steel extension lbd+d | mm | 6.2.2 Fig6.3 | T | audit |
| D01 | punching CRdc .18/γc, k1 .10 general slab only | ratio | 6.4.4(1) | T/N | audit |
| D02 | ρl cap .02, averaging width+3d each side | ratio/mm | 6.4.4 | T | audit |
| D03 | footing enhancement2d/a; range≤2d | ratio | 6.4.4(2) | T | audit |
| D04 | face coefficient .5 | ratio | 6.4.5(3) | T/N | P10 |
| D05 | ν=.6(1−fck/250) | ratio | 6.2.2(6) | T/N | P41/P42 |
| D06 | eccentric moment factor .45/.60/.70/.80 | ratio | Table6.1 | T; blocked methodology | audit |
| E01 | bond2.25; η1 1/.7 | ratio | 8.4.2 | T | audit P02/P03 |
| E02 | η2=1 ≤32 else (132−φ)/100; cap C60/75 | ratio | 8.4.2 | T | audit |
| E03 | α1–5 default1 unless justified; α2α3α5≥.7 | ratio | 8.4.4 | T/E | audit |
| E04 | tension min .3lb,10φ,100; compression .6lb,10φ,100 | mm | 8.4.4 | T | audit |
| E05 | α6 1–1.5; sqrt(ρ1/25); lap min .3α6lb,15φ,200 | ratio/mm | 8.7.3 | T | audit |
| E06 | zi=.9d, e=.15b, xmin=h/2 straight bars | ratio | 9.8.2.2 | T | P33/P34 audit |
| F01 | wmax .4 X0/XC1; .3 XC2–4/XD1–3/XS1–3 | mm | Table7.1N | T/N | P22 |
| F02 | kc,k,fct,eff,Act,σs case-dependent | mixed | 7.3.2 | T/E | audit |
| F03 | k1 .8 ribbed; k2 .5 bending/1 tension | ratio | 7.3.4 | T | audit |
| F04 | k3 3.4, k4 .425 | ratio | 7.3.4 | T/N | P20/P21 audit |
| F05 | kt .6/.4; strain floor .6σs/Es | ratio | 7.3.4 | T | P35–38 audit |
| F06 | spacing threshold5(c+φ/2); wide1.3(h−x) | ratio | 7.3.4 | T | audit |
| F07 | clear max(φ,dg+5,20) | mm | 8.2 | T/N | P26/P27 |
| F08 | principal3h/400; concentrated2h/250; secondary3.5h/450 or3h/400 | mm | 9.3.1.1 | T/N | P23/P24 audit |
| G01 | durability table S1–S6 (42 cells in EV03 §8) | mm | Table4.4N | T/N | audit |
| G02 | S4 starting 50-year class; modifications Table4.3N | class | 4.4.1.2 | T/N/E | audit |
| G03 | Δcdev10 normal; special adjustments declared | mm | 4.4.1.3 | T/N | P29/P30 audit |
| G04 | casting minima40 prepared/75 direct soil | mm | 4.4.1.3(4) | T/N | P29/P30 audit |
| G05 | preferred60 | mm | owner | E | P17 |
| H01 | c .025/.20/.40/.50 by roughness | ratio | 6.2.5 | T/E | P31 keyed |
| H02 | μ .50/.60/.70/.90 | ratio | 6.2.5 | T | P32 keyed |
| H03 | σn<.6fcd; cohesion zero tension; dynamic c×.5 | ratio | 6.2.5 | T | audit |
| H04 | interface cap .5νfcd; α45–90 | ratio/deg | 6.2.5 | T | audit |
| H05 | local bearing cap3Ac0fcd; R1 screen Ac0fcd | ratio | 6.7 / owner | T/E | audit |
| I01 | DA1 both, DA2, DA3; no default | enum | CES158 2.4.7.3.4 | T/N/E | audit |
| I02 | γRv 1/1.4/1; γRh 1/1.1/1 | ratio | TableA.5 | T/N | audit |
| I03 | allowable pressure and design resistance separately supplied | kPa | 6.5.2 / owner | E | audit |
| I04 | drained δd or δk with γRh; precast2/3 | angle/ratio | 6.5.3 | T/E | audit |
| I05 | undrained cu,d or cu,k with γRh; cap .4Vd conditional | kPa/ratio | 6.5.3(11–13) | T/E | audit |
| I06 | passive default0; declared justification | kN | 6.5.3 / owner | E | audit |
| I07 | large eccentricity dimension/3; tolerance .10 unless special care | ratio/m | 6.5.4 | T | audit |
| I08 | static SLS full; ULS/seismic partial conditional | enum | owner / 6.8 | E | audit |
| I09 | settlement external or justified simplified; no universal limit | mixed | 6.6,2.4.8 | T/E | P12 audit |
| I10 | groundwater level, unit weights, factors, source weight flags | mixed | EV02 / CES158 | E | audit |
| J01 | γRd1 if q≤3 else1.2; Ω≤q | ratio | CES160 4.4.2.6(4) | T | audit |
| J02 | common foundation alternative Ω1 γRd1.4 | ratio | 4.4.2.6(8) | T; future | audit |
| J03 | low dissipative q≤1.5 concrete; elastic q1 upper bound | ratio | 4.4.2.6,5.8.1 | T | audit |
| J04 | tie width250 depth400/500; connecting slab200 and .002 top/bottom | mm/ratio | 5.8.2 | T/N; future | audit |
| J05 | seismic sliding/bearing/contact/ground failure external | mixed | EN1998-5:2004 supplementary | S/E | audit |
| J06 | tie k .3/.4/.6 B/C/D | ratio | EN1998-5:2004 5.4.1.2 | S; future | audit |

## Open source gates
National Annex selection and amendment status for CES149/158/160; applicable CES141/142 action factors; CES159 ground investigation; referenced ES EN1998-5:2015 and current CES160-5 relationship; seismic material factors; project geotechnical basis; eccentric punching and rigidity domain. Do not replace unresolved parameters with generic European defaults. Verify all hints against current code register. Where a parameter has multiple contexts use keyed rows, not one global override. Keep production pending values null if existing schema requires it. TEST-ONLY profile remains visibly preliminary. All rows require explicit implementation evidence and approval before activation.
