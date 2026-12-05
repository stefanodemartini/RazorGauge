"""Allineamento largo fra due scan (valori per cm del firmware, ws.txt): per ogni spostamento la dev.std della differenza.
Uso: python allinea.py cartellaA cartellaB [max_spost=80]"""
import json, sys, statistics as st

def load(D):
    d = {}
    for line in open(D + "/ws.txt", encoding="utf-8"):
        t, s = line.rstrip("\n").split("\t", 1)
        if '"cm"' in s and '"diameter"' in s:
            j = json.loads(s)
            if j["diameter"]: d[j["cm"]] = j["diameter"]
    return d

def corr(x, y):
    mx, my = st.mean(x), st.mean(y)
    return sum((a - mx) * (b - my) for a, b in zip(x, y)) / len(x) / (st.pstdev(x) * st.pstdev(y))

A, B = load(sys.argv[1]), load(sys.argv[2]); M = int(sys.argv[3]) if len(sys.argv) > 3 else 80
res = []
for o in range(-M, M + 1):
    cs = [c for c in B if c + o in A]
    if len(cs) < 150: continue
    x = [A[c + o] for c in cs]; y = [B[c] for c in cs]; d = [1000 * (b - a) for a, b in zip(x, y)]
    res.append((st.pstdev(d), o, st.mean(d), corr(x, y), len(cs)))
for r in sorted(res)[:6]:
    print(f"B[c] = A[c{r[1]:+d}]: dev.std diff {r[0]:.1f} um, media {r[2]:+.1f} um, corr {r[3]:.4f}, n {r[4]}")
