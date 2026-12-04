"""Confronto scan1 / scan2 della stessa linea: allineamento, ripetibilita' del livello e della componente veloce."""
import json, bisect, statistics as st, sys
ns = {}; exec(open('analisi_scan1.py', encoding='utf-8').read().split("cmT = []")[0].replace("D = sys.argv[1]", "D=''"), ns)
raw_local, DARK = ns['raw_local'], ns['DARK']
def load(D):
    cmT=[]; cmV=[]
    for line in open(f'{D}/ws.txt', encoding='utf-8'):
        t, s = line.rstrip('\n').split('\t', 1)
        if '"cm"' in s: j=json.loads(s); cmT.append(float(t)); cmV.append(j['cm'])
    fr=[json.loads(l) for l in open(f'{D}/gauge.jsonl')]
    fr=[x for x in fr if 'err' not in x and x['ok'] and cmT[1]<=x['t']<=cmT[-1] and abs(x['center'])<1.5]   # esclusa l'uscita della coda (ombra al bordo del chip)
    def pos(t):
        i=bisect.bisect_right(cmT,t)-1
        if i>=len(cmT)-1: return cmV[-1]
        return cmV[i]+(cmV[i+1]-cmV[i])*(t-cmT[i])/(cmT[i+1]-cmT[i])
    b={}
    for x in fr:
        x['e40']=raw_local([v-DARK for v in x['raw']]); b.setdefault(int(pos(x['t'])),[]).append(x)
    return {c:{k:st.median(x[k] for x in L) for k in ('cal','e40','center','flat')} for c,L in b.items()}
A=load(sys.argv[1] if len(sys.argv)>1 else 'scan1'); B=load(sys.argv[2] if len(sys.argv)>2 else 'scan2')
def hp(d, key, w=10):
    out={}
    for c in d:
        nb=[d[k][key] for k in range(c-w,c+w+1) if k in d]
        out[c]=d[c][key]-st.mean(nb)
    return out
def corr(x,y):
    mx,my=st.mean(x),st.mean(y); sx=sum((a-mx)**2 for a in x)**.5; sy=sum((b-my)**2 for b in y)**.5
    return sum((a-mx)*(b-my) for a,b in zip(x,y))/(sx*sy)
# allineamento: B[c] corrisponde ad A[c+off] (linea caricata dallo stesso capo) oppure ad A[L-c+off] (capo opposto)
def lev(d,key,w=25):
    return {c: st.mean(d[k][key] for k in range(c-w,c+w+1) if k in d) for c in d}
LA=lev(A,'e40'); LB=lev(B,'e40')
best=[]
for rev in (False,True):
    for off in range(-120,121):
        pairs=[(LA[(1583-c if rev else c)+off],LB[c]) for c in LB if ((1583-c if rev else c)+off) in LA]
        if len(pairs)<800: continue
        best.append((corr(*zip(*pairs)),rev,off,len(pairs)))
best.sort(reverse=True); print('allineamento migliore (corr, capo opposto, offset cm, n):', [tuple(round(v,3) if isinstance(v,float) else v for v in b) for b in best[:3]])
_,rev,off,_=best[0]
m=lambda c:(1583-c if rev else c)+off
common=[c for c in sorted(B) if m(c) in A]
print(f"cm in comune {len(common)}")
for key,nm in (('cal','firmware (area+rif.)'),('e40','bordi 40% senza rif.')):
    la=lev(A,key,10); lb=lev(B,key,10)
    dl=[lb[c]-la[m(c)] for c in common]
    ha=hp(A,key); hb=hp(B,key)
    print(f"{nm:24s} livello (media 21 cm) scan2-scan1: media {1000*st.mean(dl):+5.0f} um, dev.std {1000*st.pstdev(dl):4.0f} um, min {1000*min(dl):+5.0f} max {1000*max(dl):+5.0f}"
          f" | componente veloce: corr {corr([ha[m(c)] for c in common],[hb[c] for c in common]):+.2f}")
hca=hp(A,'center'); hcb=hp(B,'center')
print(f"centro (componente veloce) scan1 vs scan2: corr {corr([hca[m(c)] for c in common],[hcb[c] for c in common]):+.2f}")
for lag in (-6,-3,-1,1,3,6):
    cc=[c for c in common if m(c)+lag in hca]
    print(f"   con spostamento {lag:+d} cm: corr {corr([hca[m(c)+lag] for c in cc],[hcb[c] for c in cc]):+.2f}")
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
fig,ax=plt.subplots(3,1,figsize=(15,11),sharex=True)
for i,(key,nm) in enumerate((('cal','firmware (area + riferimento)'),('e40','bordi 40% SENZA riferimento'))):
    la=lev(A,key,3); lb=lev(B,key,3)
    ax[i].plot([m(c) for c in common],[la[m(c)] for c in common],lw=.7,label='scan 1')
    ax[i].plot([m(c) for c in common],[lb[c] for c in common],lw=.7,label='scan 2')
    ax[i].set_title(nm+' (media mobile 7 cm)'); ax[i].set_ylabel('mm'); ax[i].legend(); ax[i].grid(alpha=.3)
seg=[c for c in common if 300<=m(c)<=420]
ax[2].plot([m(c) for c in seg],[1000*hca[m(c)] for c in seg],'.-',lw=.7,label='centro scan 1')
ax[2].plot([m(c) for c in seg],[1000*hcb[c] for c in seg],'.-',lw=.7,label='centro scan 2')
ax[2].set_title('posizione laterale (componente veloce), cm 300-420'); ax[2].set_ylabel('um'); ax[2].set_xlabel('cm (scan 1)'); ax[2].legend(); ax[2].grid(alpha=.3)
plt.tight_layout(); plt.savefig(sys.argv[3] if len(sys.argv)>3 else 'confronto_scan.png',dpi=100)
