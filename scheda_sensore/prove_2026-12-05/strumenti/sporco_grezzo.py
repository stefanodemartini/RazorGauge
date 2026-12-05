"""Indice di sporco sul profilo GREZZO (raw - buio) a gola vuota, senza riferimento: calo stretto rispetto ai vicini
(come sporco.py). Serve a capire se lo sporco si riconosce anche nel riferimento stesso, contro la grana del fascio.
Uso: python sporco_grezzo.py etichetta=file.jsonl[:campo] ...   campo = raw (default, letture a vuoto) o refmv (riferimento)"""
import json, sys, statistics as st
FIRST, LAST = 2, 125

def dips(s):
    out = []
    for i in range(FIRST, LAST + 1):
        # vicini a 3..7 px da entrambi i lati; agli estremi del chip solo dal lato disponibile (3..12 px)
        nb = s[i - 7:i - 2] + s[i + 3:i + 8] if FIRST + 7 <= i <= LAST - 7 else (s[i + 3:i + 13] if i < FIRST + 7 else s[i - 12:i - 2])
        base = st.median(nb)
        out.append((100 * (1 - s[i] / base) if base > 0 else 0, i))
    return sorted(out, reverse=True)

for arg in sys.argv[1:]:
    lab, spec = arg.split("=", 1)
    fn, _, field = spec.partition(":"); field = field or "raw"
    R = [json.loads(l) for l in open(fn, encoding="utf-8")]
    if field == "refmv":
        r = next(r for r in R if "refmv" in r)
        s = [r["refmv"][i] - r["darkmv"][i] for i in range(128)]
        d = dips(s); print(f"{lab:34s} RIFERIMENTO  indice {d[0][0]:5.1f}%  peggiori {[(i, round(v)) for v, i in d[:5]]}")
    else:
        E = [r for r in R if r.get("why") == "nessun cavo" and "raw" in r]
        idx = []
        for r in E:
            s = [r["raw"][i] - r["darkmv"][i] for i in range(128)]
            idx.append(dips(s))
        m = st.median(x[0][0] for x in idx)
        print(f"{lab:34s} VUOTO n {len(E):4d} indice mediano {m:5.1f}%  peggiori (prima) {[(i, round(v)) for v, i in idx[0][:5]]}")
