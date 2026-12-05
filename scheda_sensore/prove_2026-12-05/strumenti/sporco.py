"""Indice di sporco a gola vuota: nel profilo normalizzato (norm, 1000 = come il riferimento) per ogni pixel
calo = 1 - n[i] / mediana(n[i-7..i-3] + n[i+3..i+7])  (vicini esclusi i 2 adiacenti: un granello copre 1-3 px).
Indice = calo massimo (%) nei pixel FIRST..LAST; si riportano anche i pixel sopra soglia.
Uso: python sporco.py file.jsonl|file.json [...]   (letture /gauge con why 'nessun cavo')"""
import json, sys, statistics as st

FIRST, LAST = 2, 125

def dips(n):
    out = []
    for i in range(FIRST, LAST + 1):
        # vicini a 3..7 px da entrambi i lati; agli estremi del chip solo dal lato disponibile (3..12 px)
        nb = n[i - 7:i - 2] + n[i + 3:i + 8] if FIRST + 7 <= i <= LAST - 7 else (n[i + 3:i + 13] if i < FIRST + 7 else n[i - 12:i - 2])
        base = st.median(nb)
        out.append((100 * (1 - n[i] / base) if base > 0 else 0, i))
    return out

def flat(n):
    s = n[FIRST:LAST + 1]; m = st.mean(s); return 100 * st.pstdev(s) / m

for fn in sys.argv[1:]:
    if fn.endswith(".json"):
        R = [json.load(open(fn, encoding="utf-8-sig"))]
    else:
        R = [json.loads(l) for l in open(fn, encoding="utf-8")]
    R = [r for r in R if r.get("why") == "nessun cavo" and "norm" in r]
    if not R: print(fn, "nessuna lettura a vuoto"); continue
    idx = []; worst = None
    for r in R:
        d = sorted(dips(r["norm"]), reverse=True)
        idx.append(d[0][0])
        if worst is None or d[0][0] > worst[0][0]: worst = (d[0], d[:5], flat(r["norm"]))
    print(f"{fn.split('prove_2026-12-0')[-1]:50s} n {len(R):4d}  indice mediano {st.median(idx):5.1f}%  max {max(idx):5.1f}%  "
          f"flat {worst[2]:4.1f}%  peggiori {[(i, round(v)) for v, i in worst[1]]}")
