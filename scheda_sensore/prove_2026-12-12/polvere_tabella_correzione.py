# 12/12/2026 - sensibilita' alla polvere. Lanciare da scheda_sensore/prove_2026-12-05 (legge continuo_D_1012 e continuo_E_pulito).
import json,numpy as np
from numpy.lib.stride_tricks import sliding_window_view as sw
def res(v):
    m=np.median(sw(np.pad(v,10,mode='edge'),21),axis=1); return v-m
for p in ('continuo_D_1012/gauge.jsonl','continuo_E_pulito/gauge.jsonl'):
    ok=[d for d in map(json.loads,open(p)) if d.get('ok') and 0<d['e40']<1.0]
    e=np.array([d['e40'] for d in ok]); xl=np.array([d['xl'] for d in ok]); xr=np.array([d['xr'] for d in ok])
    n=len(e); h=n//2; r=res(e)
    B=0.25
    def table(x,rr):
        k=np.floor(x/B).astype(int); t={}
        for kk in np.unique(k):
            s=k==kk
            if s.sum()>=15: t[kk]=np.median(rr[s])
        return t
    # impara bordo sx e dx in modo alternato sulla prima meta'
    cl={};cr={}
    ec=e.copy()
    for it in range(3):
        rr=res(ec)[:h]
        tl=table(xl[:h],rr); 
        ec=ec-np.array([tl.get(int(np.floor(x/B)),0) for x in xl]); 
        for kk,v in tl.items(): cl[kk]=cl.get(kk,0)+v
        rr=res(ec)[:h]; tr=table(xr[:h],rr)
        ec=ec-np.array([tr.get(int(np.floor(x/B)),0) for x in xr])
    r0=res(e)[h:]; r1=res(ec)[h:]
    print(p,'seconda meta\': sd res %.4f -> %.4f   scarti>0.03 %.1f%% -> %.1f%%'%(r0.std(),r1.std(),100*(abs(r0)>.03).mean(),100*(abs(r1)>.03).mean()))
