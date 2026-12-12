# 12/12/2026 - simulazione della correzione online del master 1.0.15 (stesso algoritmo di gCorrApply/gCorrLearn).
# Lanciare da scheda_sensore/prove_2026-12-05. Uso: python ../prove_2026-12-12/simula_correzione_online.py
import json,numpy as np
from numpy.lib.stride_tricks import sliding_window_view as sw
BIN=0.25; BETA=0.002; NB=int(128/BIN); NWIN=21; ALPHA=0.05; NMIN=20; RCLIP=0.05; CMAX=0.08
def online(ok):
    cL=np.zeros(NB);cR=np.zeros(NB);nL=np.zeros(NB,int);nR=np.zeros(NB,int);win=[];out=[];cm=0.0
    for d in ok:
        bl=min(NB-1,max(0,int(d['xl']/BIN))); br=min(NB-1,max(0,int(d['xr']/BIN)))
        c=(cL[bl] if nL[bl]>=NMIN else 0)+(cR[br] if nR[br]>=NMIN else 0)
        cm+=BETA*(c-cm)   # media lenta della correzione: si toglie, cosi' il livello medio non cambia
        v=d['e40']-(c-cm); out.append(v)
        win.append(v); win=win[-NWIN:]
        if len(win)==NWIN:
            r=float(np.clip(v-np.median(win[:-1]),-RCLIP,RCLIP))
            cL[bl]=np.clip(cL[bl]+ALPHA*0.5*r,-CMAX,CMAX); nL[bl]+=1
            cR[br]=np.clip(cR[br]+ALPHA*0.5*r,-CMAX,CMAX); nR[br]+=1
    return np.array(out)
def res(v):
    m=np.median(sw(np.pad(v,10,mode='edge'),21),axis=1); return v-m
for p in ('continuo_D_1012/gauge.jsonl','continuo_E_pulito/gauge.jsonl'):
    ok=[d for d in map(json.loads,open(p)) if d.get('ok') and d['e40']>0]
    e=np.array([d['e40'] for d in ok]); c=online(ok); h=len(e)//2
    for nm,sl in (('tutto',slice(None)),('2a meta',slice(h,None))):
        r0=res(e)[sl]; r1=res(c)[sl]
        print('%-30s %-8s n %5d  sd %.4f -> %.4f  scarti>0.03 %4.1f%% -> %4.1f%%  livello medio %+.4f mm'%(
            p,nm,len(r0),r0.std(),r1.std(),100*(abs(r0)>.03).mean(),100*(abs(r1)>.03).mean(),(c[sl]-e[sl]).mean()))
