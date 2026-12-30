import subprocess, re, sys
W="/home/user/wt-t3im"
P="src/Ksd.Presentation/Import.cs"; X="src/Ksd.Application/IsolatedCopyExtraction.cs"; A="src/Ksd.App.Wpf/App.cs"; V="src/Ksd.App.Wpf/Views.cs"
M=[
("I1 multi-row can be ticked", P, "public bool CanInclude => Concurrent && MaxRowsPerSupport <= 1;", "public bool CanInclude => Concurrent;"),
("I2 setter ignores CanInclude", P, "if (value && !CanInclude)", "if (value && !Concurrent)"),
("I3 tooltip message empty for multi-row", P, ': MaxRowsPerSupport > 1\n            ? $"{Name} cannot be included: {MaxRowsPerSupport} result rows', ': false\n            ? $"{Name} cannot be included: {MaxRowsPerSupport} result rows'),
("I4 excluded reason generic for multi-row", P, 'c.MaxRowsPerSupport > 1 ? $"not importable ({c.MaxRowsPerSupport} rows per support)" : ', ''),
("I5 free joint message reverts", X, 'notSupports.Add($"Point {p.Name} is not a support: select support joints only."); continue;', 'problems.Add($"point {p.Name} is not a restrained joint of the saved model"); continue;'),
("I6 free joint not blocked", X, 'if (notSupports.Count > 0)\n                    throw', 'if (false)\n                    throw'),
("I7 app passes the TEST-ONLY switch to the tool", A, "psi.EnvironmentVariables.Remove(Ksd.Abstractions.FixtureModeGate.Variable);", ""),
("I8 tooltip not bound", V, ", nameof(CombinationRow.CanInclude), nameof(CombinationRow.IncludeMessage))", ", nameof(CombinationRow.CanInclude))"),
]
def run():
    out=[]
    for p,f in (("Ksd.P0.Tests","FullyQualifiedName~Ksd"),("Ksd.Presentation.Tests","FullyQualifiedName~Ksd")):
        r=subprocess.run(["dotnet","test","tests/"+p,"--filter",f,"-nologo"],cwd=W,capture_output=True,text=True); s=r.stdout+r.stderr
        m=re.search(r"Failed:\s+(\d+), Passed:\s+(\d+)",s); out.append((p,m.groups() if m else ("ERR",re.findall(r"error CS\d+[^\n]*",s)[:1]),re.findall(r"^\s+Failed (\S+)",s,re.M)[:3]))
    return out
res=["baseline: %s"%(run(),)]
for mid,f,a,b in M:
    src=open(W+"/"+f).read()
    if src.count(a)!=1: res.append(f"{mid}: NOT APPLIED ({src.count(a)})"); continue
    open(W+"/"+f,"w").write(src.replace(a,b)); res.append(f"{mid}: {run()}"); subprocess.run(["git","checkout","-q","--",f],cwd=W)
open(sys.argv[1],"w").write("\n".join(res)+"\ndone\n")
