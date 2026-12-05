"""Confronto fra due scan a passi sulla stessa linea (stesso zero): per ogni cm la mediana del passo.
Se la differenza A-B e' piccola rispetto al rumore da passo a passo, quel rumore e' la LINEA; se e' grande, e' la MISURA.
Mostra anche se la differenza va con la differenza di posizione nella gola (center).
Uso: python passi_confronto.py A/passi.jsonl B/passi.jsonl"""
import json, sys, statistics as st
def e40(r): return (r["xr"] - r["xl"]) * 0.0635   # valore del firmware in modo edge (riga 696)

def load(fn):
    D = {}
    for l in open(fn, encoding="utf-8"):
        s = json.loads(l); g = [r for r in s["g"] if r.get("ok")]
        if len(g) >= 3:
            D[round(s["target"])] = (st.median(e40(r) for r in g), st.median(r["center"] for r in g), s["enc_cm"])
    return D

A, B = load(sys.argv[1]), load(sys.argv[2])
# zero messo a occhio: cerca lo spostamento intero (cm) che rende minima la dev.std di B-A
def sd_shift(s):
    c = [x for x in B if x + s in A]
    return st.pstdev(B[x][0] - A[x + s][0] for x in c) if len(c) > 10 else 9
for s in range(-3, 4): print(f"spostamento {s:+d} cm: dev.std B-A {1000*sd_shift(s):.1f} um")
sh = min(range(-3, 4), key=sd_shift); print(f"-> uso spostamento {sh:+d} cm (B[c] confrontato con A[c{sh:+d}])")
A = {c - sh: v for c, v in A.items()}
cm = sorted(set(A) & set(B))
dd = [1000 * (B[c][0] - A[c][0]) for c in cm]; dc = [B[c][1] - A[c][1] for c in cm]
def noise(y): d = [y[i + 1] - y[i] for i in range(len(y) - 1)]; return 1000 * st.pstdev(d) / 2 ** .5
print(f"cm in comune {len(cm)} ({cm[0]}-{cm[-1]})")
print(f"rumore da passo a passo: A {noise([A[c][0] for c in cm]):.1f} um, B {noise([B[c][0] for c in cm]):.1f} um")
print(f"differenza B-A: media {st.mean(dd):+.1f} um, dev.std {st.pstdev(dd):.1f} um  (rumore di una misura ~ dev.std/sqrt2 = {st.pstdev(dd)/2**.5:.1f})")
a = [A[c][0] for c in cm]; b = [B[c][0] for c in cm]
ma, mb = st.mean(a), st.mean(b)
r = sum((x - ma) * (y - mb) for x, y in zip(a, b)) / len(a) / (st.pstdev(a) * st.pstdev(b))
print(f"correlazione dei profili A/B {r:+.3f}")
if st.pstdev(dc) > 0:
    m1, m2 = st.mean(dc), st.mean(dd)
    k = sum((x - m1) * (y - m2) for x, y in zip(dc, dd)) / sum((x - m1) ** 2 for x in dc)
    rc = sum((x - m1) * (y - m2) for x, y in zip(dc, dd)) / len(dc) / (st.pstdev(dc) * st.pstdev(dd))
    print(f"differenza di diametro contro differenza di centro: corr {rc:+.2f}, pendenza {k:+.0f} um/mm")
print("\n cm    A        B      B-A um   centro A  centro B")
for c in cm:
    print(f"{c:4d}  {A[c][0]:.4f}  {B[c][0]:.4f}  {1000*(B[c][0]-A[c][0]):+6.1f}   {A[c][1]:+.3f}   {B[c][1]:+.3f}")
