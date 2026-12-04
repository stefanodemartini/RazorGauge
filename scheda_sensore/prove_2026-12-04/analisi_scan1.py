"""Scan 4/12: profilo per cm con il metodo del firmware (area col riferimento) e coi bordi 40% luce locale SENZA riferimento.
python analisi_scan1.py scan1 out.png"""
import json, sys, statistics as st, bisect
sys.path.insert(0, '../prove_2026-12-03')
D = sys.argv[1]; PX = 0.0635; DARK = 220.0
import importlib.util
spec = importlib.util.spec_from_file_location('alg', '../prove_2026-12-03/algoritmi_senza_riferimento.py')
# copia delle funzioni (lo script originale esegue il confronto all'import): le ridefinisco qui
def shadow_lr(s, thr):
    i = min(range(16, 126), key=lambda k: s[k]); l = i; r = i
    while s[l] < thr: l -= 1
    while s[r] < thr: r += 1
    return i, l, r
def cross(s, k, level):
    a, b = s[k], s[k + 1]
    return k + (level - a) / (b - a) if b != a else k + 0.5
def raw_local(s, frac=0.4, a=3, b=8):
    peak = st.median(s[16:126]); i, l, r = shadow_lr(s, 0.5 * peak)
    floor = st.median(s[l + 3:r - 2])
    pl = st.median(s[l - b:l - a + 1]); pr = st.median(s[r + a:r + b + 1])
    tl = floor + frac * (pl - floor); tr = floor + frac * (pr - floor)
    k = i
    while s[k] < tl: k -= 1
    xl = cross(s, k, tl)
    k = i
    while s[k] < tr: k += 1
    xr = cross(s, k - 1, tr)
    return (xr - xl) * PX

cmT = []; cmV = []; cmD = []
for line in open(f"{D}/ws.txt", encoding='utf-8'):
    t, s = line.rstrip('\n').split('\t', 1)
    if '"cm"' in s:
        j = json.loads(s); cmT.append(float(t)); cmV.append(j['cm']); cmD.append(j['diameter'])
t0, t1 = cmT[1], cmT[-1]
fr = [json.loads(l) for l in open(f"{D}/gauge.jsonl")]
fr = [x for x in fr if 'err' not in x and x['ok'] and t0 <= x['t'] <= t1]
# duplicati (stessa misura letta due volte)
seen = set(); uniq = []
for x in fr:
    if x['n'] in seen: continue
    seen.add(x['n']); uniq.append(x)
print(f"letture nello scan {len(fr)}, distinte {len(uniq)}")
def cm_at(t):  # posizione al tempo t interpolata fra i messaggi cm
    i = bisect.bisect_right(cmT, t) - 1
    if i >= len(cmT) - 1: return cmV[-1]
    return cmV[i] + (cmV[i+1] - cmV[i]) * (t - cmT[i]) / (cmT[i+1] - cmT[i])
bins = {}
bad = 0
for x in uniq:
    c = int(cm_at(x['t']))
    try: e40 = raw_local([v - DARK for v in x['raw']])
    except Exception: bad += 1; continue
    bins.setdefault(c, []).append((x['cal'], x['diam'], e40, x['k'], x['flat']))
print('frame scartati dal metodo bordi:', bad)
cms = sorted(bins)
fw = [st.median(v[0] for v in bins[c]) for c in cms]
e4 = [st.median(v[2] for v in bins[c]) for c in cms]
ws = dict(zip(cmV, cmD))
print(f"cm con dati {len(cms)}, letture per cm media {st.mean(len(bins[c]) for c in cms):.1f}")
def noise(y):
    d = [y[i+1] - y[i] for i in range(len(y) - 1)]
    return 1000 * st.pstdev(d) / 2**0.5, 1000 * st.mean(abs(v) for v in d)
for nm, y in (('firmware cal (area+rif.)', fw), ('bordi 40% senza rif.', e4)):
    s, m = noise(y); print(f"{nm:28s} rumore per cm (dev.std salti/sqrt2) {s:5.1f} um, salto medio {m:5.1f} um, min {min(y):.3f} max {max(y):.3f}")
# livelli per tratti di 50 cm e differenza fra metodi
print('\n  cm   ws(fw 2 dec)  fw cal   bordi40   diff   k     flat')
for a in range(0, cms[-1] + 1, 50):
    sel = [i for i, c in enumerate(cms) if a <= c < a + 50]
    if not sel: continue
    f = st.mean(fw[i] for i in sel); e = st.mean(e4[i] for i in sel)
    w = st.mean(ws[c] for c in range(a, a + 50) if c in ws)
    k = st.mean(v[3] for i in sel for v in bins[cms[i]]); fl = st.mean(v[4] for i in sel for v in bins[cms[i]])
    print(f"{a:5d}   {w:.3f}      {f:.3f}    {e:.3f}   {1000*(e-f):+5.0f}  {k:.3f} {fl:5.1f}")
# salti grandi fra cm vicini (mediana su 5 cm prima/dopo)
print('\nscalini > 40 um (mediana 5 cm dopo - 5 cm prima):')
for nm, y in (('fw', fw), ('bordi40', e4)):
    out = []
    for i in range(5, len(y) - 5):
        dlt = st.median(y[i:i+5]) - st.median(y[i-5:i])
        if abs(dlt) > 0.04: out.append((cms[i], round(1000*dlt)))
    # comprimi consecutivi
    comp = []
    for c, d in out:
        if comp and c - comp[-1][0] <= 5:
            if abs(d) > abs(comp[-1][1]): comp[-1] = (c, d)
        else: comp.append((c, d))
    print(f"  {nm}: {comp}")
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
fig, ax = plt.subplots(2, 1, figsize=(15, 8), sharex=True)
ax[0].plot(cmV, cmD, lw=0.6, color='0.6', label='WebSocket firmware (mediana 7, 2 decimali)')
ax[0].plot(cms, fw, lw=0.7, label='firmware cal per cm (area + riferimento)')
ax[0].plot(cms, e4, lw=0.7, label='bordi 40% luce locale, SENZA riferimento (non calibrato)')
ax[0].set_ylabel('diametro mm'); ax[0].legend(fontsize=8); ax[0].grid(alpha=.3)
kk = [st.median(v[3] for v in bins[c]) for c in cms]; ff = [st.median(v[4] for v in bins[c]) for c in cms]
ax[1].plot(cms, [1000*(e - f) for e, f in zip(e4, fw)], lw=0.6, label='bordi40 - firmware (um)')
ax2 = ax[1].twinx(); ax2.plot(cms, ff, lw=0.5, color='r', label='flat %'); ax2.set_ylabel('flat %', color='r')
ax[1].set_xlabel('cm'); ax[1].set_ylabel('um'); ax[1].legend(fontsize=8, loc='upper left'); ax[1].grid(alpha=.3)
plt.savefig(sys.argv[2], dpi=110, bbox_inches='tight')
