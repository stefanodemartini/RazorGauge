"""Scan 7 vs scan 8 (stessa linea nuova, stesso capo): valori per cm del firmware (ws.txt), allineamento,
rumore cm-cm per fascia di diametro e correlazione del rumore fra i due scan (alta = la linea, bassa = la misura)."""
import json, sys, statistics as st
def load(D):
    d={}
    for line in open(f'{D}/ws.txt', encoding='utf-8'):
        t, s = line.rstrip('\n').split('\t', 1)
        if '"cm"' in s:
            j=json.loads(s); d[j['cm']]=j['diameter']
    return d
A=load('scan7_linea_nuova'); B=load('scan8_linea_nuova')
print('cm scan7', min(A), max(A), len(A), 'zeri', [c for c,v in A.items() if not v or v!=v])
print('cm scan8', min(B), max(B), len(B), 'zeri', [c for c,v in B.items() if not v or v!=v])
A={c:v for c,v in A.items() if v and v==v}; B={c:v for c,v in B.items() if v and v==v}
def corr(x,y):
    mx,my=st.mean(x),st.mean(y); sx=sum((a-mx)**2 for a in x)**.5; sy=sum((b-my)**2 for b in y)**.5
    return sum((a-mx)*(b-my) for a,b in zip(x,y))/(sx*sy)
best=max((corr(*zip(*[(A[c+o],B[c]) for c in B if c+o in A])),o) for o in range(-60,61))
off=best[1]; print('allineamento: scan8 cm c = scan7 cm c%+d, corr %.4f' % (off, best[0]))
def hp(d,w=10):
    return {c: d[c]-st.mean(d[k] for k in range(c-w,c+w+1) if k in d) for c in d}
HA,HB=hp(A),hp(B)
common=[c for c in B if c+off in A and 60<c<max(B)-20]
dl=[1000*(B[c]-A[c+off]) for c in common]
print('livello scan8-scan7: media %+.1f um, dev.std %.1f um, n %d' % (st.mean(dl), st.pstdev(dl), len(dl)))
print('fascia Ø   n   rumore7 rumore8 (um rms, cm-cm dopo media mobile 21 cm)  corr rumore 7/8  diff rms')
bands=[(0.9,1.2),(1.2,1.45),(1.45,1.7),(1.7,1.9),(1.9,2.3)]
for lo,hi in bands:
    cs=[c for c in common if lo<=B[c]<hi]
    if len(cs)<20: continue
    a=[1000*HA[c+off] for c in cs]; b=[1000*HB[c] for c in cs]
    r=lambda x:(sum(v*v for v in x)/len(x))**.5
    print('%.2f-%.2f %4d   %5.1f   %5.1f          %+.2f      %5.1f' % (lo,hi,len(cs),r(a),r(b),corr(a,b),r([x-y for x,y in zip(a,b)])/2**.5))
a=[HA[c+off] for c in common]; b=[HB[c] for c in common]
print('tutto: corr rumore %.2f' % corr(a,b))
# 15 cm piu' rumorosi dello scan7: ricompaiono nello scan8?
top=sorted(common,key=lambda c:-abs(HA[c+off]))[:15]
print('cm (scan8)  scan7 hp  scan8 hp (um)')
for c in sorted(top): print('%5d   %+6.0f   %+6.0f' % (c,1000*HA[c+off],1000*HB[c]))
