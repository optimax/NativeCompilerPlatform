# lp64.py SRC DST - copies a CORE-MATH function folder's .c and .h files for the Windows reference build, with C's long as
# 64 bits as CORE-MATH assumes (LP64): long -> long long, and the l and ul suffixes of integer literals -> ll and ull.
import os, re, sys
src, dst = sys.argv[1], sys.argv[2]
os.makedirs(dst, exist_ok=True)
for name in os.listdir(src):
    if not name.endswith((".c", ".h")):
        continue
    text = open(os.path.join(src, name), encoding="utf-8", errors="surrogateescape").read()
    text = re.sub(r"\blong\s+long\b", "@LL@", text)
    text = re.sub(r"\blong\s+double\b", "@LD@", text)
    text = re.sub(r"\blong\b", "long long", text)
    text = text.replace("@LL@", "long long").replace("@LD@", "long double")
    text = re.sub(r"\b((?:0[xX][0-9a-fA-F]+)|(?:[0-9]+))([uU]?)([lL])(?![lL])\b", lambda m: m.group(1) + m.group(2) + m.group(3) * 2, text)
    open(os.path.join(dst, name), "w", encoding="utf-8", errors="surrogateescape", newline="").write(text)
