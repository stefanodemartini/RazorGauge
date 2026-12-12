# 12/12/2026 - sensibilita' alla polvere. Lanciare da scheda_sensore/prove_2026-12-05 (legge continuo_D_1012 e continuo_E_pulito).
import json,sys,numpy as np
from numpy.lib.stride_tricks import sliding_window_view as sw
from scipy.optimize import least_squares
FR=0.40
def load(p):
    L=[json.loads(l) for l in open(p)]
    ok=[d for d in L if d.get('ok') and 0<d['e40']<1.0]
    return ok
def med(a): return float(np.median(a)) if len(a) else np.nan
def S(z): return 1/(1+np.exp(-z))
def edges(s,mask,W=None):
    s=np.asarray(s,float); good=~mask
    i=int(np.argmin(np.where(good[2:126],s[2:126],9e9)))+2
    half=0.5*med(s[2:126][good[2:126]])
    l=i
    while l>2 and s[l]<half: l-=1
    r=i
    while r<125 and s[r]<half: r+=1
    rng=lambda a,b:[k for k in range(a,b+1) if good[k]]
    fl=med(s[rng(l+3,r-3)]) if r-3>=l+3 else s[i]
    pl=med(s[rng(l-8,l-3)]); pr=med(s[rng(r+3,r+8)])
    out=[]
    for side,p,e0 in (('L',pl,l+0.5),('R',pr,r-0.5)):
        idx=np.array([k for k in range(int(e0)-4,int(e0)+5) if good[k]])
        sg=-1 if side=='L' else 1   # L: luce a sinistra
        def model(x0,w): return fl+(p-fl)*S(sg*(idx-x0)/w)
        if W is None:
            res=least_squares(lambda q: model(q[0],q[1])-s[idx],[e0,0.6],bounds=([e0-4,0.1],[e0+4,3]))
            x0,w=res.x
        else:
            w=W[side]
            res=least_squares(lambda q: model(q[0],w)-s[idx],[e0],bounds=([e0-4],[e0+4]))
            x0=res.x[0]
        # crossing 40% del modello
        z=np.log(FR/(1-FR))
        xc=x0+sg*w*z
        out.append((xc,w))
    return out
def run(p,maskpx,W=None,learn=False):
    ok=load(p)
    e=[];ws=[]
    for d in ok:
        s=np.array(d['norm'],float)/1000; m=np.zeros(128,bool); m[maskpx]=True
        try:
            (xl,wl),(xr,wr)=edges(s,m,W)
        except Exception: e.append(np.nan); continue
        e.append((xr-xl)*0.0635); ws.append((wl,wr))
    e=np.array(e); fw=np.array([d['e40'] for d in ok]); xl=np.array([d['xl'] for d in ok])
    out={}
    for name,v in (('firmware',fw),('fit',e)):
        g=np.isfinite(v); v2=v.copy(); v2[~g]=np.nanmedian(v)
        m=np.median(sw(np.pad(v2,10,mode='edge'),21),axis=1); r=v2-m
        bins=[ (px,r[(xl>=px)&(xl<px+1)].mean()) for px in range(59,65) if ((xl>=px)&(xl<px+1)).sum()>20]
        print('  %-8s sd res %.4f  scarti>0.03: %4.1f%%  bias per px bordo sx: %s'%(name,r.std(),100*(abs(r)>0.03).mean(),' '.join('%d:%+.3f'%b for b in bins)))
    if learn:
        ws=np.array(ws); return {'L':float(np.median(ws[:,0])),'R':float(np.median(ws[:,1]))}
print('scan E (pulito), larghezza libera'); W=run('continuo_E_pulito/gauge.jsonl',[],None,True); print('  W',W)
print('scan E, larghezza fissa'); run('continuo_E_pulito/gauge.jsonl',[],W)
print('scan D, nessuna maschera'); run('continuo_D_1012/gauge.jsonl',[],W)
print('scan D, maschera px 62-63'); run('continuo_D_1012/gauge.jsonl',[62,63],W)
print('scan D, maschera px 61-64'); run('continuo_D_1012/gauge.jsonl',[61,62,63,64],W)
