import os, sys, zipfile, re, html
def text(path):
    x = zipfile.ZipFile(path).read("word/document.xml").decode("utf8")
    paras = re.findall(r"<w:p[ >].*?</w:p>", x, flags=re.S)
    out = []
    for p in paras:
        t = "".join(re.findall(r"<w:t[^>]*>(.*?)</w:t>", p, flags=re.S))
        if t.strip(): out.append(html.unescape(t))
    return out
for f in sys.argv[1:]:
    open(os.path.join(os.environ.get("FD_TXT_DIR", "fd"), f.rsplit("/",1)[-1] + ".txt"), "w").write("\n".join(text(f)))
