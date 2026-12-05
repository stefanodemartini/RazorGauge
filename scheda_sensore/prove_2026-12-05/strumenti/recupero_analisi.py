"""Recupero dopo il rullo: per ogni passo (linea ferma per la durata della misura) diametro e centro per fasce di tempo
dalla fermata. passi.py non salva il tempo di ogni lettura: le letture sono a passo quasi costante, il tempo e'
ricostruito come frazione della durata (argomento, default 120 s).
Uso: python recupero_analisi.py passi.jsonl [durata_s]"""
import json, sys, statistics as st
def e40(r): return (r["xr"] - r["xl"]) * 0.0635   # valore del firmware in modo edge (riga 696)

dur = float(sys.argv[2]) if len(sys.argv) > 2 else 120
bands = [(0, 5), (5, 15), (15, 30), (30, 60), (60, 90), (90, 120)]
for l in open(sys.argv[1], encoding="utf-8"):
    s = json.loads(l); g = s["g"]; n = len(g)
    pts = [(dur * i / n, r) for i, r in enumerate(g) if r.get("ok")]
    print(f"\ncm {s['target']:.0f} (enc {s['enc_cm']}), {len(pts)} letture valide su {n}")
    base = None
    for a, b in bands:
        sel = [r for t, r in pts if a <= t < b]
        if not sel: continue
        d = st.median(e40(r) for r in sel); c = st.median(r["center"] for r in sel)
        base = d if base is None else base
        print(f"  {a:3d}-{b:3d} s  diam {d:.4f}  ({1000*(d-base):+5.1f} um)  centro {c:+.3f}  n {len(sel)}")
    t = [p[0] for p in pts]; y = [e40(p[1]) for p in pts]
    mt, my = st.mean(t), st.mean(y)
    k = sum((a - mt) * (b - my) for a, b in zip(t, y)) / sum((a - mt) ** 2 for a in t)
    print(f"  pendenza {1000*k*60:+.1f} um/min")
