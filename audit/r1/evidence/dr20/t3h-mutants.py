import subprocess, re, sys
W="/home/user/wt-t3hm"
A="src/Ksd.Abstractions/IsolatedCopyContracts.cs"; X="src/Ksd.Application/IsolatedCopyExtraction.cs"; P="src/Ksd.Presentation/Import.cs"; T="tools/Ksd.Etabs.Extract/Program.cs"
M=[
("H1 label ignores rows per support", P, ': MaxRowsPerSupport > 1 ? $"Not importable: {MaxRowsPerSupport} rows per support (R1 allows one)"', ': false ? ""'),
("H2 rows per support = support count", P, ".GroupBy(r => r.SupportName).Max(g => g.Count())", ".Select(r => r.SupportName).Distinct().Count() > 0 ? 1 : 0"),
("H3 summary of a blocked run says reactions read", X, "Run.Describe(Verdict == Verdict.Pass ? null : Reason ?? \"the run was not completed\")", "Run.Describe(null)"),
("H4 tool log uses Describe()", T, "File.WriteAllLines(logFile, result.Log.Concat(result.Summary()));", "File.WriteAllLines(logFile, result.Log.Concat(result.Run.Describe()));"),
("H5 tool console uses Describe()", T, 'foreach (var line in result.Summary()) Console.WriteLine("  " + line);', 'foreach (var line in result.Run.Describe()) Console.WriteLine("  " + line);'),
("H6 unidentified shown as plain NO", A, ': !CopyInstanceIdentified ? "The separate ETABS instance could not be identified: KSD released it without closing it; close any extra ETABS yourself."', ': false ? ""'),
("H7 started flag never set", X, "run.CopyInstanceStarted = true;", ""),
("H8 identified flag never set", X, "identified = true; run.CopyInstanceIdentified = true;", "identified = true;"),
("H9 no-instance line dropped", A, ': !CopyInstanceStarted ? "No separate ETABS instance was started."', ': false ? ""'),
]
def run():
    out=[]
    for p,f in (("Ksd.P0.Tests","FullyQualifiedName~Ksd"),("Ksd.Presentation.Tests","FullyQualifiedName~Ksd"),("Ksd.Core.Tests","FullyQualifiedName~T3h|FullyQualifiedName~Batch06|FullyQualifiedName~B6_")):
        r=subprocess.run(["dotnet","test","tests/"+p,"--filter",f,"-nologo"],cwd=W,capture_output=True,text=True); s=r.stdout+r.stderr
        m=re.search(r"Failed:\s+(\d+), Passed:\s+(\d+)",s); out.append((p,m.groups() if m else ("ERR",re.findall(r"error CS\d+[^\n]*",s)[:1]),re.findall(r"^\s+Failed (\S+)",s,re.M)[:3]))
    return out
res=["baseline: %s"%(run(),)]
for mid,f,a,b in M:
    src=open(W+"/"+f).read()
    if src.count(a)!=1: res.append(f"{mid}: NOT APPLIED ({src.count(a)})"); continue
    open(W+"/"+f,"w").write(src.replace(a,b)); res.append(f"{mid}: {run()}"); subprocess.run(["git","checkout","-q","--",f],cwd=W)
open(sys.argv[1],"w").write("\n".join(res)+"\ndone\n")
