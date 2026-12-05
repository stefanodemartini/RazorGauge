"""Analisi dello scan a passi (passi.py): rumore DENTRO il passo (linea ferma, misure ripetute) e rumore da passo a passo
(stessa metrica degli scan: dev.std dei salti fra cm consecutivi / sqrt2). Opzionale: confronto coi valori per cm di uno
scan in movimento (ws.txt del logger), stessi cm.
Uso: python passi_analisi.py passi.jsonl [ws.txt_scan]"""
import json, sys, statistics as st
def e40(r): return (r["xr"] - r["xl"]) * 0.0635   # valore del firmware in modo edge (riga 696)

S = [json.loads(l) for l in open(sys.argv[1], encoding="utf-8")]
rows = []
for s in S:
    g = [r for r in s["g"] if r.get("ok")]
    if len(g) < 3: continue
    d = [e40(r) for r in g]; c = [r["center"] for r in g]
    rows.append((s["target"], s["enc_cm"], st.median(d), st.pstdev(d), st.median(c), max(d) - min(d),
                 sum(r["rej"] for r in g), sum(r["used"] for r in g)))
print(f"passi validi {len(rows)} su {len(S)}")
within = [r[3] for r in rows]
print(f"DENTRO il passo (linea ferma): dev.std mediana {1000*st.median(within):.1f} um, media {1000*st.mean(within):.1f}, "
      f"max {1000*max(within):.1f} um; escursione mediana {1000*st.median(r[5] for r in rows):.1f} um")
print(f"frame scartati {sum(r[6] for r in rows)}/{sum(r[6]+r[7] for r in rows)}")

def noise(y):
    d = [y[i + 1] - y[i] for i in range(len(y) - 1)]
    return 1000 * st.pstdev(d) / 2 ** .5, 1000 * st.median(abs(v) for v in d), d

y = [r[2] for r in rows]
s, m, d = noise(y)
print(f"DA PASSO A PASSO (mediane): rumore {s:.1f} um (dev.std salti/sqrt2), salto mediano {m:.1f} um, "
      f"salti > 30 um: {sum(abs(v) > .03 for v in d)}, > 50 um: {sum(abs(v) > .05 for v in d)}")
print(f"posizione della linea nella gola (center): da {min(r[4] for r in rows):+.3f} a {max(r[4] for r in rows):+.3f} mm")
# correlazione fra centro e diametro (la linea che si sposta nella gola cambia la misura?)
cx = [r[4] for r in rows]
if len(rows) > 5:
    mx, my = st.mean(cx), st.mean(y)
    cov = sum((a - mx) * (b - my) for a, b in zip(cx, y)) / len(y)
    print(f"corr centro/diametro {cov / (st.pstdev(cx) * st.pstdev(y)):+.2f}")

if len(sys.argv) > 2:
    W = {}
    for line in open(sys.argv[2], encoding="utf-8"):
        try: j = json.loads(line.split("\t", 1)[1])
        except Exception: continue
        if "cm" in j and "diameter" in j: W[int(j["cm"])] = float(j["diameter"])
    # il cm N dello scan contiene le misure fra N-1 e N: centro N-0.5
    pairs = [(r[2], W.get(int(round(r[1] + 0.5)))) for r in rows]
    pairs = [(a, b) for a, b in pairs if b]
    if pairs:
        a = [p[0] for p in pairs]; b = [p[1] for p in pairs]
        print(f"\nconfronto con lo scan in movimento su {len(pairs)} cm: livello scan-passi {1000*st.mean(bb-aa for aa,bb in pairs):+.1f} um")
        print(f"  rumore passi {noise(a)[0]:.1f} um, rumore scan {noise(b)[0]:.1f} um sugli stessi cm")
