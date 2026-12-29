import subprocess, re, sys
W="/home/user/wt-t3fm"; F="src/Ksd.Engineering/Geotechnical.cs"
M=[
("F1 seismic treated as fundamental (0.9/0)", "if (s == DesignSituation.Seismic)\n", "if (false)\n"),
("F2 seismic cap 1.0 -> 1.1", "public const double SeismicAccidentalStabilisingCap = 1.0;", "public const double SeismicAccidentalStabilisingCap = 1.1;"),
("F3 unknown situation not checked in EQU", "Add(Overturning, list.Where(c => c.Situation == DesignSituation.EQU || c.Situation == DesignSituation.Seismic || !Known(c.Situation))", "Add(Overturning, list.Where(c => c.Situation == DesignSituation.EQU || c.Situation == DesignSituation.Seismic)"),
("F4 unknown situation not checked in UPL", "Add(Uplift, list.Where(c => c.Situation == DesignSituation.EQU || c.Situation == DesignSituation.Seismic || !Known(c.Situation))", "Add(Uplift, list.Where(c => c.Situation == DesignSituation.EQU || c.Situation == DesignSituation.Seismic)"),
("F5 seismic surcharge cap 0 (as fundamental Q only)", "G = SeismicAccidentalStabilisingCap, Q = SeismicAccidentalStabilisingCap,", "G = SeismicAccidentalStabilisingCap, Q = 0,"),
("F6 trace situation code dropped for unknown", "Code = Known(s) ? 1 : 9,", "Code = 1,"),
("F7 seismic blocked without P45/P46", "Situation = \"seismic combination: declared", "Blocked = i.StabilisingPermanentFactor == null ? \"missing\" : null, Situation = \"seismic combination: declared"),
]
def run():
    r=subprocess.run(["dotnet","test","tests/Ksd.Core.Tests","--filter","FullyQualifiedName~T3f|FullyQualifiedName~T3e|FullyQualifiedName~Geotech|FullyQualifiedName~Batch04","-nologo"],cwd=W,capture_output=True,text=True); s=r.stdout+r.stderr
    m=re.search(r"Failed:\s+(\d+), Passed:\s+(\d+)",s); return (m.groups() if m else ("ERR",re.findall(r"error CS\d+[^\n]*",s)[:1]), re.findall(r"^\s+Failed (\S+)",s,re.M)[:4])
out=["baseline: %s"%(run(),)]
for mid,a,b in M:
    p=W+"/"+F; src=open(p).read()
    if src.count(a)!=1: out.append(f"{mid}: NOT APPLIED ({src.count(a)})"); continue
    open(p,"w").write(src.replace(a,b)); out.append(f"{mid}: {run()}"); subprocess.run(["git","checkout","-q","--",F],cwd=W)
    print(out[-1],flush=True)
open(sys.argv[1],"w").write("\n".join(out)+"\n")
