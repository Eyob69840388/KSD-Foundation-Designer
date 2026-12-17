import re, sys, hashlib, os
src, fd, out = sys.argv[1], sys.argv[2], sys.argv[3]
docs = [("FD-01","KSD-FD-01-Rev04.docx",r"SRS-\d+"),("FD-02","KSD-FD-02-Rev04.docx",r"ARC-\d+"),("FD-03","KSD-FD-03-Rev04.docx",r"ETD-\d+"),
        ("FD-04","KSD-FD-04-Rev04.docx",r"VVS-\d+"),("FD-05","KSD-FD-05-Rev04.docx",r"(?:RC|GT|AC)\d{2}")]
def short(t, n=150):
    t = re.sub(r"\s+"," ",t).strip()
    return (t[:n].rstrip() + "…") if len(t) > n else t
L = ["# FD-01 … FD-05 Rev04 requirement identifier index (R1 audit CI-11, AUD-R1-015)", "",
     "Recovered 2026-12-17 from the project's own specification repository `Eyob69840388/ksd-foundation-docs.` (commit d798d4d).",
     "Only the identifiers and a truncated first line are reproduced, for traceability. The controlled source is the .docx identified by its SHA-256 below.",
     "The documents themselves are not committed here. They are the owner's specifications, kept in the docs repository; whether to vendor them is a PM choice.", "",
     "| Document | File | SHA-256 |", "|---|---|---|"]
for d, f, _ in docs:
    L.append(f"| {d} Rev04 | {f} | `{hashlib.sha256(open(os.path.join(src,f),'rb').read()).hexdigest()}` |")
L += ["", "`KSD-FD-01-Rev04-1.docx` is byte-identical to `KSD-FD-01-Rev04.docx` (same SHA-256).", ""]
for d, f, pat in docs:
    lines = open(os.path.join(fd, f + ".txt")).read().split("\n")
    seen = {}
    for i, ln in enumerate(lines):
        if d == "FD-05":
            m = re.match(r"^(" + pat + r")\b\s*(.*)$", ln)
            if m and m.group(1) not in seen:
                rest = m.group(2).strip()
                seen[m.group(1)] = (rest + " — " if rest else (lines[i + 1] + " — ")) + (lines[i + 2] if not rest else lines[i + 1])
            continue
        m = re.match(r"^(" + pat + r")\b[:\s]*(.*)$", ln)
        if m and m.group(1) not in seen:
            seen[m.group(1)] = m.group(2)
        for k in re.findall(r"\b(" + pat + r")\b", ln):
            if k not in seen: seen[k] = "(first mention) " + ln
    key = lambda k: (re.sub(r"\d", "", k), int(re.sub(r"\D", "", k)))
    L += [f"## {d} Rev04 ({len(seen)} identifiers)", "", "| ID | First line (truncated) |", "|---|---|"]
    for k in sorted(seen, key=key):
        L.append(f"| {k} | {short(seen[k]).replace('|', '/')} |")
    L.append("")
open(out, "w").write("\n".join(L) + "\n")
print(out)
