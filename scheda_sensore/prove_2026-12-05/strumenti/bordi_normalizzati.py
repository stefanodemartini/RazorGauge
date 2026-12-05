"""Prova offline: bordi al 40% (copia di gEdgesLocal, master 1.0.8) su
  A) segnale raw-buio (come il firmware)  B) segnale normalizzato (raw-buio)/(rif-buio) col riferimento in memoria.
Controlla prima che A riproduca l'e40 del firmware, poi confronta la dipendenza dalla posizione laterale.
Uso: python bordi_normalizzati.py gauge.jsonl"""
import json, sys, statistics as st

PITCH, FIRST, LAST, FRAC = 0.0635, 2, 125, 0.40

def med(s, a, b):
    return st.median(s[a:b + 1])

def edges(s):
    i = min(range(FIRST, LAST + 1), key=lambda k: s[k])
    half = 0.5 * med(s, FIRST, LAST)
    l = r = i
    while l > FIRST and s[l] < half: l -= 1
    while r < LAST and s[r] < half: r += 1
    if l - 8 < FIRST or r + 8 > LAST: return None
    floorv = med(s, l + 3, r - 3) if r - 3 >= l + 3 else s[i]
    pl, pr = med(s, l - 8, l - 3), med(s, r + 3, r + 8)
    tl, tr = floorv + FRAC * (pl - floorv), floorv + FRAC * (pr - floorv)
    k = i
    while k > FIRST and s[k] < tl: k -= 1
    xl = k + (tl - s[k]) / (s[k + 1] - s[k]) if s[k + 1] != s[k] else k + 0.5
    k = i
    while k < LAST and s[k] < tr: k += 1
    xr = (k - 1) + (tr - s[k - 1]) / (s[k] - s[k - 1]) if s[k] != s[k - 1] else k - 0.5
    return xl, xr

R = [json.loads(l) for l in open(sys.argv[1], encoding="utf-8")]
R = [r for r in R if r.get("ok") and "raw" in r and "refmv" in r]
rows, dev = [], []
for r in R:
    sig = [r["raw"][i] - r["darkmv"][i] for i in range(128)]
    ref = [max(1.0, r["refmv"][i] - r["darkmv"][i]) for i in range(128)]
    a = edges(sig); b = edges([sig[i] / ref[i] for i in range(128)])
    if not a or not b: continue
    eA = (a[1] - a[0]) * PITCH; eB = (b[1] - b[0]) * PITCH
    dev.append(abs(eA - r["e40"]))
    rows.append((r["t"], r["center"], r["e40"], eA, eB))
print(f"{len(rows)} letture; ricalcolo A contro e40 del firmware: scarto mediano {1000*st.median(dev):.2f} um, max {1000*max(dev):.2f} um")
print("(se lo scarto non e' ~0 il JSON 'raw' non e' lo stesso segnale usato dal firmware: confronto A/B comunque valido)")
q = [rows[i] for i in range(1, len(rows) - 1) if abs(rows[i][1] - rows[i - 1][1]) < 0.005 and abs(rows[i + 1][1] - rows[i][1]) < 0.005]
bins = {}
for x in q: bins.setdefault(round(x[1] / 0.025) * 0.025, []).append(x)
print("\n centro    n   firmware  A(raw)   B(normalizzato col rif.)")
for c in sorted(bins):
    v = bins[c]
    print(f"{c:+.3f}  {len(v):3d}   {st.median(x[2] for x in v):.4f}   {st.median(x[3] for x in v):.4f}   {st.median(x[4] for x in v):.4f}")
big = [c for c in bins if len(bins[c]) >= 10]
for nm, j in (("firmware", 2), ("A raw", 3), ("B normalizzato", 4)):
    m = [st.median(x[j] for x in bins[c]) for c in big]
    print(f"{nm:16s} posizioni con n>=10: escursione {1000*(max(m)-min(m)):5.1f} um, dev.std {1000*st.pstdev(m):5.1f} um, media {st.mean(m):.4f}")
