"""Luce nel fondo dell'ombra contro diametro e40: per ogni lettura del logger, fondo = mediana del segnale (raw-buio)
nel terzo centrale dell'ombra / luce locale ai lati (stessa idea di gEdgesLocal). Se e40 va insieme al fondo, la luce che
passa/devia attraverso la linea sposta i bordi.
Uso: python fondo_ombra.py gauge.jsonl"""
import json, sys, statistics as st

R = [json.loads(l) for l in open(sys.argv[1], encoding="utf-8")]
R = [r for r in R if r.get("ok") and "raw" in r]
rows = []
for r in R:
    s = [r["raw"][i] - r["darkmv"][i] for i in range(128)]
    xl, xr = r["xl"], r["xr"]; w = xr - xl
    a, b = int(xl + w / 3), int(xr - w / 3)
    floor = st.median(s[a:b + 1])
    pl = st.median(s[max(2, int(xl) - 8):int(xl) - 2]); pr = st.median(s[int(xr) + 3:min(125, int(xr) + 9)])
    rows.append((r["t"], r["e40"], floor / ((pl + pr) / 2), r["center"], pl, pr))

def corr(x, y):
    mx, my = st.mean(x), st.mean(y)
    return sum((a - mx) * (b - my) for a, b in zip(x, y)) / len(x) / (st.pstdev(x) * st.pstdev(y))

e = [x[1] for x in rows]; f = [x[2] for x in rows]; c = [x[3] for x in rows]
print(f"{len(rows)} letture; e40 {min(e):.4f}-{max(e):.4f}; fondo/luce {100*min(f):.1f}-{100*max(f):.1f}%")
print(f"corr e40/fondo {corr(e, f):+.2f}   corr e40/centro {corr(e, c):+.2f}   corr fondo/centro {corr(f, c):+.2f}")
mf, me = st.mean(f), st.mean(e)
k = sum((a - mf) * (b - me) for a, b in zip(f, e)) / sum((a - mf) ** 2 for a in f)
print(f"pendenza: {1000*k/100:+.1f} um per 1% di luce nel fondo")
t0 = rows[0][0]
for lo, hi in ((0, 5), (30, 38), (112, 130)):
    sel = [x for x in rows if lo <= x[0] - t0 < hi]
    if sel: print(f"  {lo:3d}-{hi:3d} s: e40 {st.median(x[1] for x in sel):.4f}  fondo {100*st.median(x[2] for x in sel):.1f}%  centro {st.median(x[3] for x in sel):+.3f}")
