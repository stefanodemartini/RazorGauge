"""Oscillazioni cm per cm: legame con la posizione del centro dell'ombra, coerenza fra letture vicine."""
import json, sys, statistics as st
src = open('analisi_scan1.py', encoding='utf-8').read()
ns = {}; exec(src.split("cmT = []")[0].replace("D = sys.argv[1]", "D='scan1'"), ns)
raw_local = ns['raw_local']; DARK = ns['DARK']
cmT=[]; cmV=[]
for line in open((sys.argv[1] if len(sys.argv)>1 else 'scan1')+'/ws.txt', encoding='utf-8'):
    t, s = line.rstrip('\n').split('\t', 1)
    if '"cm"' in s: j=json.loads(s); cmT.append(float(t)); cmV.append(j['cm'])
fr = [json.loads(l) for l in open((sys.argv[1] if len(sys.argv)>1 else 'scan1')+'/gauge.jsonl')]
fr = [x for x in fr if 'err' not in x and x['ok'] and cmT[1] <= x['t'] <= cmT[-1]]
for x in fr: x['e40'] = raw_local([v - DARK for v in x['raw']])
def hp(y, w=15):  # togli la media mobile (componente lenta)
    out = []
    for i in range(len(y)):
        a = max(0, i - w); b = min(len(y), i + w + 1); out.append(y[i] - st.mean(y[a:b]))
    return out
def corr(a, b):
    ma, mb = st.mean(a), st.mean(b); sa = sum((x-ma)**2 for x in a)**.5; sb = sum((x-mb)**2 for x in b)**.5
    return sum((x-ma)*(y-mb) for x, y in zip(a, b)) / (sa*sb)
for lo, hi in ((0, 530), (530, 1600)) if len(sys.argv)<2 else ((0,800),(800,1600)):
    sel = [x for x in fr if lo <= x['t'] and True]
    # selezione per cm tramite tempo
    import bisect
    def cm_at(t):
        i = bisect.bisect_right(cmT, t) - 1; return cmV[min(i, len(cmV)-1)]
    sel = [x for x in fr if lo <= cm_at(x['t']) < hi]
    fw = hp([x['cal'] for x in sel]); e4 = hp([x['e40'] for x in sel]); c = hp([x['center'] for x in sel])
    w = hp([x['edge'] for x in sel]); k = hp([x['k'] for x in sel])
    d1 = [sel[i+1]['cal'] - sel[i]['cal'] for i in range(len(sel)-1)]
    d2 = [sel[i+1]['e40'] - sel[i]['e40'] for i in range(len(sel)-1)]
    print(f"cm {lo}-{hi}: {len(sel)} letture | rms veloce fw {1000*st.pstdev(fw):.1f} um, bordi40 {1000*st.pstdev(e4):.1f} um, centro {1000*st.pstdev(c):.0f} um")
    print(f"   lettura->lettura successiva (~0.4 cm): fw {1000*st.pstdev(d1)/2**.5:.1f} um, bordi40 {1000*st.pstdev(d2)/2**.5:.1f} um")
    print(f"   correlazioni: fw~bordi40 {corr(fw,e4):+.2f} | fw~centro {corr(fw,c):+.2f} | bordi40~centro {corr(e4,c):+.2f} | fw~k {corr(fw,k):+.2f} | bordi40~k {corr(e4,k):+.2f}")
    # pendenza diametro vs centro
    sl = sum(a*b for a, b in zip(e4, c)) / sum(b*b for b in c)
    print(f"   pendenza bordi40 / centro: {sl:+.3f} mm/mm ; escursione centro (5-95%): {sorted(x['center'] for x in sel)[len(sel)//20]:+.3f} .. {sorted(x['center'] for x in sel)[-len(sel)//20]:+.3f} mm")

import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
fig, axs = plt.subplots(2, 2, figsize=(13, 9))
for row, (lo, hi) in enumerate(((0, 530), (600, 1090)) if len(sys.argv)<2 else ((0,800),(800,1600))):
    sel = [x for x in fr if lo <= cm_at(x['t']) < hi]
    fwh = hp([x['cal'] for x in sel]); e4h = hp([x['e40'] for x in sel]); cc = [x['center'] for x in sel]
    for col, (nm, y) in enumerate((('firmware cal', fwh), ('bordi 40%', e4h))):
        ax = axs[row][col]; ax.scatter(cc, [1000*v for v in y], s=3, alpha=.4)
        # media per classi di 0.02 mm
        bins = {}
        for c, v in zip(cc, y): bins.setdefault(round(c / 0.02), []).append(v)
        bx = sorted(b for b in bins if len(bins[b]) >= 8)
        ax.plot([b*0.02 for b in bx], [1000*st.mean(bins[b]) for b in bx], 'r-o', ms=3)
        ax.set_title(f"cm {lo}-{hi}: {nm} (componente veloce) vs centro"); ax.set_xlabel('centro ombra mm'); ax.set_ylabel('um'); ax.grid(alpha=.3)
        # quanto spiega la curva media
        res = [v - st.mean(bins[round(c/0.02)]) for c, v in zip(cc, y) if round(c/0.02) in bx]
        print(f"cm {lo}-{hi} {nm}: rms {1000*st.pstdev(y):.1f} um -> togliendo la curva media per posizione {1000*st.pstdev(res):.1f} um")
plt.tight_layout(); plt.savefig((sys.argv[1] if len(sys.argv)>1 else 'scan1')+'_centro.png', dpi=100)
