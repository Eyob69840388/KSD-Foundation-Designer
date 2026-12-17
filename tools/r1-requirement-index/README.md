# R1 requirement index regeneration (CI-11)

These scripts regenerate `docs/requirements/FD01-FD05-Rev04-Requirement-Index.md` from the Rev04 .docx files in the owner's docs repository (`ksd-foundation-docs.`).

```
mkdir -p /tmp/fd
FD_TXT_DIR=/tmp/fd python3 -I fdtext.py <docs>/KSD-FD-0[1-5]-Rev04.docx
python3 -I fdindex.py <docs> /tmp/fd ../../docs/requirements/FD01-FD05-Rev04-Requirement-Index.md
```

After regenerating, re-append the two trailing notes (FD-04 T01–T46 and RC06 traceability).
