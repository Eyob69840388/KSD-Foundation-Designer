#!/bin/bash
# usage: run.sh <worktree> <outfile>
W=$1; OUT=$2; D=$(dirname $0)
cd $W
dotnet build tests/Ksd.P0.Tests -v q -nologo >/dev/null 2>&1; dotnet build tests/Ksd.Presentation.Tests -v q -nologo >/dev/null 2>&1
python3 -I - "$W" "$OUT" "$D/mutants.py" <<'PY'
import sys, subprocess, re
W, OUT, MF = sys.argv[1:4]
ns = {}; exec(open(MF).read(), ns)
def tests():
    res = []
    for p, flt in (("Ksd.P0.Tests", "FullyQualifiedName~CI4|FullyQualifiedName~ArchitectureAudit|FullyQualifiedName~ForbiddenEtabs|FullyQualifiedName~IsolatedCopy"), ("Ksd.Presentation.Tests", "FullyQualifiedName~CI4")):
        r = subprocess.run(["dotnet","test","tests/"+p,"--filter",flt,"-nologo"], cwd=W, capture_output=True, text=True)
        s = r.stdout + r.stderr
        m = re.search(r"Failed:\s+(\d+), Passed:\s+(\d+)", s)
        err = re.findall(r"error CS\d+[^\n]*", s)
        fails = re.findall(r"^\s+Failed (\S+)", s, re.M)
        res.append((p, m.groups() if m else None, err[:2], fails[:6]))
    return res
with open(OUT, "w") as o:
    o.write("baseline: %s\n" % tests()); o.flush()
    for mid, f, old, new in ns["M"]:
        path = W + "/" + f; src = open(path, encoding="utf-8").read()
        if src.count(old) != 1:
            o.write(f"{mid}: NOT APPLIED (pattern count {src.count(old)})\n"); o.flush(); continue
        open(path, "w", encoding="utf-8").write(src.replace(old, new))
        r = tests()
        subprocess.run(["git","checkout","-q","--",f], cwd=W)
        o.write(f"{mid}: {r}\n"); o.flush()
    o.write("done\n")
PY
