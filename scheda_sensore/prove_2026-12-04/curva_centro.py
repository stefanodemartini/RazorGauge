"""Errore di larghezza in funzione della posizione dell'ombra sul chip: curva stimata su uno scan, provata sull'altro."""
import sys, numpy as np
sys.argv=['x','scan1','scan2']; src=open('bordi_per_pixel.py',encoding='utf-8').read().split('# stima b')[0]
exec(src)
PXu=1000*PX
for meth in ('bordi40','firmware'):
    for Dfit in S:
        d=S[Dfit]; cg=(d['xl']+d['xr'])/2
        if meth=='bordi40': e=d['err']*PXu
        else:
            fw=d['fw']; loc=np.array([fw[np.abs(d['cm']-c)<=10].mean() for c in d['cm']]); e=(fw-loc)*1000
        bins=np.arange(60,75,0.25); idx=np.digitize(cg,bins); f={i:e[idx==i].mean() for i in set(idx) if (idx==i).sum()>=10}
        for Dt in S:
            dt=S[Dt]; cgt=(dt['xl']+dt['xr'])/2
            if meth=='bordi40': et=dt['err']*PXu
            else:
                fw=dt['fw']; loc=np.array([fw[np.abs(dt['cm']-c)<=10].mean() for c in dt['cm']]); et=(fw-loc)*1000
            it=np.digitize(cgt,bins); m=np.array([i in f for i in it])
            corr=et[m]-np.array([f[i] for i in it[m]])
            print(f"{meth:9s} curva da {Dfit} su {Dt}: rms per lettura {et[m].std():5.1f} -> {corr.std():5.1f} um  ({m.mean()*100:.0f}% letture coperte)")
