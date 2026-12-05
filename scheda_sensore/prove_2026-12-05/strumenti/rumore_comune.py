"""Rumore cm-cm (dev.std salti/sqrt2 e salti > 20/30 um) di due scan sugli STESSI cm di linea, dato lo spostamento.
Uso: python rumore_comune.py cartellaA cartellaB spostamento   (B[c] = A[c+spost])"""
import json, sys, statistics as st

def load(D):
    d = {}
    for line in open(D + "/ws.txt", encoding="utf-8"):
        t, s = line.rstrip("\n").split("\t", 1)
        if '"cm"' in s and '"diameter"' in s:
            j = json.loads(s)
            if j["diameter"]: d[j["cm"]] = j["diameter"]
    return d

def stats(y):
    d = [1000 * (y[i + 1] - y[i]) for i in range(len(y) - 1)]
    return st.pstdev(d) / 2 ** .5, st.median(abs(v) for v in d), sum(abs(v) > 20 for v in d), sum(abs(v) > 30 for v in d)

A, B = load(sys.argv[1]), load(sys.argv[2]); o = int(sys.argv[3])
cs = [c for c in sorted(B) if c + o in A and c - 1 in B and c + o - 1 in A]
cs = [c for c in sorted(B) if c + o in A]
# solo tratti contigui in entrambi
a = [A[c + o] for c in cs]; b = [B[c] for c in cs]
for nm, y in (("A", a), ("B", b)):
    s, m, n20, n30 = stats(y)
    print(f"{nm}: {len(y)} cm, rumore {s:.1f} um, salto mediano {m:.1f} um, salti > 20 um {n20}, > 30 um {n30}")
