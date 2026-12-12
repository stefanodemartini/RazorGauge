# 12/12/2026 - sensibilita' alla polvere. Lanciare da scheda_sensore/prove_2026-12-05 (legge continuo_D_1012 e continuo_E_pulito).
import json,sys,numpy as np
def load(p):
    L=[json.loads(l) for l in open(p)]
    return [d for d in L if d.get('ok') and d['e40']>0]
for p in sys.argv[1:]:
    ok=load(p)
    e=np.array([d['e40'] for d in ok]); xl=np.array([d['xl'] for d in ok]); xr=np.array([d['xr'] for d in ok])
    thin=e<1.0
    e,xl,xr=e[thin],xl[thin],xr[thin]; ok=[d for d,t in zip(ok,thin) if t]
    # residuo da mediana mobile 21
    from numpy.lib.stride_tricks import sliding_window_view as sw
    m=np.median(sw(np.pad(e,10,mode='edge'),21),axis=1); r=e-m
    print(p,len(e),'sd res %.4f'%r.std(), 'xl range',xl.min().round(2),xl.max().round(2))
    # residuo per pixel intero del bordo sinistro
    for px in range(int(xl.min()),int(xl.max())+1):
        s=(xl>=px)&(xl<px+1)
        if s.sum()>20: print('  xl in [%d,%d): n=%4d  res medio %+.4f sd %.4f'%(px,px+1,s.sum(),r[s].mean(),r[s].std()))
    ref=np.array(ok[0]['refmv'])-np.array(ok[0]['darkmv'])
    print('  ref-dark px55-70:',ref[55:71].round(0))
