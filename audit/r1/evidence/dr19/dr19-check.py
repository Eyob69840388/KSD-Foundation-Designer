# KSD-FD-AUDITOR DR-19: independent checks of evidence/r1-ci4-native at 8f0dfba (run from the extracted evidence folder).
import os, json, glob, csv, re, collections, sys
root, ref = sys.argv[1], sys.argv[2]   # extracted evidence/r1-ci4-native; reference reactions JSON (ev-04/windows-i02/row8)
def load(p):
    d = {}
    for l in open(p, encoding="utf-8-sig"):
        f = l.rstrip("\r\n").split("\t")
        if len(f) >= 4: d[f[0].split(".", 1)[1]] = (f[1], f[2], f[3])
    return d
print("## Hash files: H0 against each H1 (content = SHA-256 and length)")
for run in sorted(x for x in os.listdir(root) if os.path.exists(f"{root}/{x}/H0.txt")):
    H0 = load(f"{root}/{run}/H0.txt")
    for h in sorted(x for x in os.listdir(f"{root}/{run}") if x.startswith("H1")):
        H = load(f"{root}/{run}/{h}")
        cont = [k for k in H0 if k in H and H0[k][:2] != H[k][:2]]
        print(f"{run} {h}: files {len(H0)}->{len(H)}; content changed {cont}; gone {[k for k in H0 if k not in H]}; new {[k for k in H if k not in H0]}; time only {[k for k in H0 if k in H and H0[k][:2] == H[k][:2] and H0[k][2] != H[k][2]]}")
print("\n## Reactions against the EV-04 I02 row 8 extraction of the same fixture")
def rows(p):
    d = json.load(open(p, encoding="utf-8-sig")); return {(r["support"], r["case"], r["stepType"]): [r[k] for k in ("F1","F2","F3","M1","M2","M3")] for r in d["reactions"]}, d
R0, _ = rows(ref)
for p in sorted(glob.glob(f"{root}/*/isolated-reactions-*.json")):
    r, d = rows(p); ic = d["isolatedCopy"]
    print(f"{os.path.relpath(p, root)}: max |diff| over {sorted(R0)} = {max(abs(a-b) for k in R0 for a, b in zip(R0[k], r[k]))}; extra rows {sorted(k for k in r if k not in R0)}; copy PID {ic['copyProcessId']} != live PID {ic['liveProcessId']}: {ic['copyProcessId'] != ic['liveProcessId']}; closed without saving {ic['copyClosedWithoutSaving']}; forced end {ic['copyForcedEnd']}; folder deleted {ic['tempFolderDeleted']}; .EDB hash before = after {d['file']['sha256Before'] == d['file']['sha256After']}")
print("\n## Samples: window titles, ETABS processes, free memory (model names of row L masked)")
for p in sorted(glob.glob(f"{root}/*/samples.csv")):
    rs = list(csv.DictReader(open(p, encoding="utf-8-sig"))); c = collections.Counter()
    for d in rs:
        for w in d["windows"].split(" | "):
            t = re.sub(r"^\d+:", "", w).strip()
            c["ETABS Ultimate 22.7.0 - <model>" if t.startswith("ETABS Ultimate") and "Untitled" not in t else t] += 1
    print(f"{os.path.relpath(p, root)}: samples {len(rs)}; max ETABS {max(int(d['etabsCount']) for d in rs)}; min free {min(float(d['freeGB']) for d in rs)} GB; licence in any title: {any('licen' in k.lower() for k in c)}; titles {dict(c)}")
print("\n## Positive identification lines")
for p in sorted(glob.glob(f"{root}/*/isolated-run-*.txt")):
    t = open(p, encoding="utf-8-sig").read(); m = re.search(r"Copy instance positively identified[^\n]*", t); v = re.search(r"Verdict: [^\n]*", t)
    print(f"{os.path.relpath(p, root)}: {m.group(0) if m else '-'} | {v.group(0)[:110] if v else '-'}")
