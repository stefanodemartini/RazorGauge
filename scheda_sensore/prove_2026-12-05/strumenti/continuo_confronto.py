"""Due scan continui della stessa linea (logger: ws.txt + gauge.jsonl). Confronto cm per cm di:
  FW   = valore per cm del firmware (ws.txt, metodo attivo nel firmware)
  NORM = bordi 40% sul segnale normalizzato, ricalcolati dalle letture /gauge (mediana per cm)
  RAW  = bordi 40% sul segnale grezzo (metodo 1.0.6-1.0.8), ricalcolati dalle stesse letture
Le letture /gauge non hanno posizione: il cm si ricava dal tempo, interpolando i messaggi {"cm":N} di ws.txt.
Uso: python continuo_confronto.py cartellaA cartellaB"""
import json, sys, os, bisect, statistics as st

PITCH, FIRST, LAST, FRAC = 0.0635, 2, 125, 0.40

def med(s, a, b):
    return st.median(s[a:b + 1])

def edges(s):
    """Copia di gEdgesLocal (master 1.0.8/1.0.9), come in bordi_normalizzati.py."""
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

def load(D):
    fw, tc = {}, []
    for line in open(os.path.join(D, "ws.txt"), encoding="utf-8"):
        t, s = line.rstrip("\n").split("\t", 1)
        if '"cm"' in s and '"diameter"' in s:
            j = json.loads(s)
            if j["diameter"] and j["diameter"] == j["diameter"]:
                fw[j["cm"]] = j["diameter"]; tc.append((float(t), j["cm"]))
    tc.sort(); ts = [a for a, _ in tc]
    raw, nrm = {}, {}
    for l in open(os.path.join(D, "gauge.jsonl"), encoding="utf-8"):
        r = json.loads(l)
        if not r.get("ok") or "raw" not in r: continue
        k = bisect.bisect_left(ts, r["t"])
        if k == 0 or k >= len(ts): continue
        # il messaggio del cm N arriva quando il cm N e' finito: la lettura appartiene al primo cm il cui messaggio arriva dopo
        c = tc[k][1]
        sig = [r["raw"][i] - r["darkmv"][i] for i in range(128)]
        ref = [max(1.0, r["refmv"][i] - r["darkmv"][i]) for i in range(128)]
        a = edges(sig); b = edges([sig[i] / ref[i] for i in range(128)])
        if a: raw.setdefault(c, []).append((a[1] - a[0]) * PITCH)
        if b: nrm.setdefault(c, []).append((b[1] - b[0]) * PITCH)
    return fw, {c: st.median(v) for c, v in raw.items()}, {c: st.median(v) for c, v in nrm.items()}

def corr(x, y):
    mx, my = st.mean(x), st.mean(y)
    return sum((a - mx) * (b - my) for a, b in zip(x, y)) / len(x) / (st.pstdev(x) * st.pstdev(y))

def noise(y):
    d = [y[i + 1] - y[i] for i in range(len(y) - 1)]; return 1000 * st.pstdev(d) / 2 ** .5

A, B = load(sys.argv[1]), load(sys.argv[2])
# allineamento sul firmware: spostamento intero che massimizza la correlazione
fa, fb = A[0], B[0]
best = max((corr(*zip(*[(fa[c + o], fb[c]) for c in fb if c + o in fa])), o) for o in range(-10, 11))
off = best[1]
print(f"cm A {min(fa)}-{max(fa)} ({len(fa)}), cm B {min(fb)}-{max(fb)} ({len(fb)}); allineamento B[c] = A[c{off:+d}], corr FW {best[0]:.3f}")
for nm, i in (("FW (firmware)", 0), ("NORM offline", 1), ("RAW offline", 2)):
    a, b = A[i], B[i]
    cs = [c for c in b if c + off in a and c >= 5]
    x = [a[c + off] for c in cs]; y = [b[c] for c in cs]
    d = [1000 * (q - p) for p, q in zip(x, y)]
    print(f"\n{nm}: {len(cs)} cm in comune")
    print(f"  differenza B-A: media {st.mean(d):+.1f} um, dev.std {st.pstdev(d):.1f} um  (per singolo scan ~{st.pstdev(d)/2**.5:.1f})")
    print(f"  correlazione profili {corr(x, y):+.3f}; rumore cm-cm A {noise(x):.1f} um, B {noise(y):.1f} um")
    for w in (5, 10):
        xa = [st.mean(x[k:k + w]) for k in range(0, len(x) - w + 1, w)]; yb = [st.mean(y[k:k + w]) for k in range(0, len(y) - w + 1, w)]
        dd = [1000 * (q - p) for p, q in zip(xa, yb)]
        print(f"  medie di {w} cm: differenza dev.std {st.pstdev(dd):.1f} um, corr {corr(xa, yb):+.3f}")
