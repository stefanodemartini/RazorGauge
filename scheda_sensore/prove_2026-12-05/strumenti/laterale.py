"""Spina spostata di lato: trova i tratti fermi (centro stabile >= 2 s) e per ognuno da' e40 medio e centro.
Poi e40 contro centro: escursione e pendenza. Uso: python laterale.py gauge.jsonl"""
import json, sys, statistics as st

R = [json.loads(l) for l in open(sys.argv[1], encoding="utf-8")]
R = [r for r in R if r.get("ok")]
t0 = R[0]["t"]
# tratti fermi: letture consecutive col centro entro 0.01 mm dalla mediana del tratto
seg, cur = [], [R[0]]
for r in R[1:]:
    if abs(r["center"] - st.median(x["center"] for x in cur)) < 0.01 and r["t"] - cur[-1]["t"] < 1.0:
        cur.append(r)
    else:
        seg.append(cur); cur = [r]
seg.append(cur)
seg = [s for s in seg if s[-1]["t"] - s[0]["t"] >= 2.0]
print(f"{len(seg)} tratti fermi >= 2 s")
print("   t s    centro    e40      dev.std um   n")
pts = []
for s in seg:
    c = st.median(x["center"] for x in s); e = st.median(x["e40"] for x in s)
    pts.append((c, e))
    print(f"{s[0]['t']-t0:6.1f}  {c:+.4f}  {e:.4f}   {1000*st.pstdev(x['e40'] for x in s):5.1f}     {len(s)}")
if len(pts) > 2:
    cs = [p[0] for p in pts]; es = [p[1] for p in pts]
    mc, me = st.mean(cs), st.mean(es)
    k = sum((a - mc) * (b - me) for a, b in pts) / sum((a - mc) ** 2 for a in cs)
    r = sum((a - mc) * (b - me) for a, b in pts) / len(pts) / (st.pstdev(cs) * st.pstdev(es))
    print(f"\ncentro da {min(cs):+.3f} a {max(cs):+.3f} mm; e40 da {min(es):.4f} a {max(es):.4f} (escursione {1000*(max(es)-min(es)):.1f} um)")
    print(f"pendenza {1000*k:+.1f} um/mm, corr {r:+.2f}")
    print("\nordinati per centro:")
    for c, e in sorted(pts): print(f"  {c:+.4f}  {e:.4f}")
