"""Rumore di e40 in funzione del diametro (10/12/2026).

Domanda: perche' sopra ~2 mm il profilo e' molto piu' rumoroso?
Metodo: dai frame /gauge registrati durante uno scan si ricava, pixel per pixel, l'errore fisso della luce normalizzata
(norm a gola illuminata = luce attuale / riferimento: con riferimento fresco vale 1 ovunque). Poi si costruisce un'ombra
ideale (bordo con la stessa pendenza di quella misurata), la si moltiplica per quell'errore, la si sposta di lato come
la linea vera (+/-0.6 px misurati) e si applica lo stesso algoritmo del firmware (gEdgesLocal, 40% luce locale).
Uscita: dev.std di e40 per diametro e centro dell'ombra, con l'errore attuale e con errore nullo (riferimento fresco).
Uso: python rumore_vs_diametro.py <scan_live.jsonl>
"""
import json, sys
import numpy as np

PX = 0.0635; P0, P1 = 2, 125; FRAC = 0.40

def med(s, a, b): return float(np.median(s[max(a, 0):min(b, 127) + 1]))

def edges(s):                       # copia di gEdgesLocal (firmware 1.0.14)
    i = P0 + int(np.argmin(s[P0:P1 + 1])); half = 0.5 * med(s, P0, P1)
    l = r = i
    while l > P0 and s[l] < half: l -= 1
    while r < P1 and s[r] < half: r += 1
    if l - 8 < P0 or r + 8 > P1: return None
    fl = med(s, l + 3, r - 3) if r - 3 >= l + 3 else s[i]
    pl, pr = med(s, l - 8, l - 3), med(s, r + 3, r + 8)
    tl, tr = fl + FRAC * (pl - fl), fl + FRAC * (pr - fl)
    k = i
    while k > P0 and s[k] < tl: k -= 1
    xl = k + (tl - s[k]) / (s[k + 1] - s[k])
    k = i
    while k < P1 and s[k] < tr: k += 1
    xr = (k - 1) + (tr - s[k - 1]) / (s[k] - s[k - 1])
    return xl, xr

def shadow(c, D, floor=0.10, w=0.45):   # ombra ideale: bordi con transizione ~1 px, fondo 0.10 come misurato
    x = np.arange(128.0); a, b = c - D / PX / 2, c + D / PX / 2
    t = 1 / (1 + np.exp(-(a - x) / w)) + 1 / (1 + np.exp(-(x - b) / w))
    return floor + (1 - floor) * np.clip(t, 0, 1)

rows = [json.loads(l) for l in open(sys.argv[1], encoding="utf-8") if l.strip()]
rows = [r for r in rows if r.get("ok") and r.get("norm")]
N = np.array([r["norm"] for r in rows]) / 1000.0
g = np.full(128, np.nan)
for i in range(128):
    v = [N[j, i] for j, r in enumerate(rows) if i < r["xl"] - 5 or i > r["xr"] + 5]
    if len(v) >= 10: g[i] = np.median(v)
print("errore fisso della luce normalizzata (px: valore), solo pixel visti illuminati:")
print(" ".join(f"{i}:{g[i]:.2f}" for i in range(P0, P1 + 1) if not np.isnan(g[i])))
gi = g.copy(); idx = np.arange(128); ok = ~np.isnan(g)
gi[~ok] = np.interp(idx[~ok], idx[ok], g[ok])   # pixel mai illuminati (sotto l'ombra): interpolati

offs = np.linspace(-0.6, 0.6, 25)
print("\n Ø mm  centro px | dev.std e40 mm con errore attuale | con riferimento fresco | escursione attuale")
for c in (64.5, 69.5):
    for D in (1.0, 1.4, 1.8, 2.0, 2.2, 2.5, 2.8):
        e_bad, e_ok = [], []
        for o in offs:
            s = shadow(c + o, D)
            r1, r2 = edges(s * gi), edges(s)
            if r1 and r2: e_bad.append((r1[1] - r1[0]) * PX); e_ok.append((r2[1] - r2[0]) * PX)
        if len(e_bad) < 5: print(f" {D:.1f}  {c:5.1f}  ombra fuori campo"); continue
        print(f" {D:.1f}  {c:5.1f}      {np.std(e_bad):.3f}                        {np.std(e_ok):.3f}               {max(e_bad)-min(e_bad):.3f}")
