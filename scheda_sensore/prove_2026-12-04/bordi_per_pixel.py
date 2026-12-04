"""Quale bordo sbaglia e dove: per ogni frame bordo sinistro xL e destro xR (40% luce locale, senza riferimento).
Larghezza - larghezza locale vera (media mobile 21 cm) = errore. Modello: errore = b(xR) - b(xL), b = scostamento del
bordo in funzione della posizione assoluta sul chip (classi di 0.25 px). Si stima b su uno scan e si prova sull'altro."""
import json, bisect, statistics as st, sys
import numpy as np
PX = 0.0635; DARK = 220.0
def shadow_lr(s, thr):
    i = min(range(16, 126), key=lambda k: s[k]); l = i; r = i
    while s[l] < thr: l -= 1
    while s[r] < thr: r += 1
    return i, l, r
def cross(s, k, level):
    a, b = s[k], s[k + 1]; return k + (level - a) / (b - a) if b != a else k + 0.5
def edges(s, frac=0.4, a=3, b=8):
    peak = st.median(s[16:126]); i, l, r = shadow_lr(s, 0.5 * peak)
    floor = st.median(s[l + 3:r - 2]); pl = st.median(s[l - b:l - a + 1]); pr = st.median(s[r + a:r + b + 1])
    tl = floor + frac * (pl - floor); tr = floor + frac * (pr - floor)
    k = i
    while s[k] < tl: k -= 1
    xl = cross(s, k, tl)
    k = i
    while s[k] < tr: k += 1
    return xl, cross(s, k - 1, tr)
def load(D):
    cmT=[]; cmV=[]
    for line in open(f'{D}/ws.txt', encoding='utf-8'):
        t, s = line.rstrip('\n').split('\t', 1)
        if '"cm"' in s: j=json.loads(s); cmT.append(float(t)); cmV.append(j['cm'])
    fr=[json.loads(l) for l in open(f'{D}/gauge.jsonl')]
    fr=[x for x in fr if 'err' not in x and x['ok'] and cmT[1]<=x['t']<=cmT[-1]]
    def pos(t):
        i=bisect.bisect_right(cmT,t)-1
        if i>=len(cmT)-1: return cmV[-1]
        return cmV[i]+(cmV[i+1]-cmV[i])*(t-cmT[i])/(cmT[i+1]-cmT[i])
    out=[]
    for x in fr:
        xl,xr=edges([v-DARK for v in x['raw']]); out.append((pos(x['t']),xl,xr,x['cal'],x['center']))
    a=np.array(out); cm=a[:,0]; w=a[:,2]-a[:,1]
    loc=np.array([w[np.abs(cm-c)<=10].mean() for c in cm])   # larghezza "vera" locale
    return dict(cm=cm,xl=a[:,1],xr=a[:,2],err=(w-loc),fw=a[:,3],c=a[:,4])
S={D:load(D) for D in sys.argv[1:]}
lo,hi,step=20,110,0.25; nb=int((hi-lo)/step)
def design(d):
    n=len(d['err']); M=np.zeros((n,nb))
    for i,(l,r) in enumerate(zip(d['xl'],d['xr'])):
        M[i,int((r-lo)/step)]+=1; M[i,int((l-lo)/step)]-=1
    return M
for D,d in S.items():
    print(f"{D}: {len(d['err'])} frame, bordo sx px {np.percentile(d['xl'],5):.1f}-{np.percentile(d['xl'],95):.1f}, dx {np.percentile(d['xr'],5):.1f}-{np.percentile(d['xr'],95):.1f}")
    # pendenza di ciascun bordo rispetto al centro geometrico (deve essere 1 per entrambi)
    cg=(d['xl']+d['xr'])/2
    for nm,e in (('sx',d['xl']),('dx',d['xr'])):
        p=np.polyfit(cg-np.convolve(cg,np.ones(41)/41,'same'), e-np.convolve(e,np.ones(41)/41,'same'),1)[0]
        print(f"   bordo {nm}: pendenza rispetto al centro {p:.3f} (1 = segue la linea)")
    fase=np.mod((d['xl']+d['xr'])/2,1.0)
    print('   errore larghezza per fase sub-pixel del centro (um):', ' '.join(f"{1000*PX*d['err'][(fase>=f)&(fase<f+0.125)].mean():+.0f}" for f in np.arange(0,1,0.125)))
# stima b su ciascuno scan, prova sugli altri
lam=1.0
B={}
for D,d in S.items():
    M=design(d); A=M.T@M+lam*np.eye(nb); B[D]=np.linalg.solve(A,M.T@d['err'])
for Dfit in S:
    for Dtest,d in S.items():
        pred=design(d)@B[Dfit]; e=d['err']
        print(f"mappa da {Dfit} applicata a {Dtest}: rms errore larghezza {1000*PX*e.std():.1f} um -> {1000*PX*(e-pred).std():.1f} um")
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
xs=lo+step*(np.arange(nb)+.5)
plt.figure(figsize=(13,4))
for D in S: plt.plot(xs,1000*PX*B[D],label=D)
plt.xlabel('pixel'); plt.ylabel('scostamento del bordo (um)'); plt.grid(alpha=.3); plt.legend(); plt.title('scostamento del bordo per posizione sul chip')
plt.savefig('bordi_per_pixel.png',dpi=100,bbox_inches='tight')
