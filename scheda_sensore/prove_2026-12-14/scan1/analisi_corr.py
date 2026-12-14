"""14/12: confronto e40raw / e40corr (master 1.0.15) sullo scan1. Residuo = valore meno mediana mobile di 21 frame."""
import json, re, statistics as st, bisect
G=[json.loads(l) for l in open('gauge.jsonl')]
ok=[g for g in G if g.get('ok') and 'e40raw' in g]
W=[]
for l in open('ws.txt'):
    t,m=l.split('\t',1); mm=re.search(r'"cm":(-?\d+)',m)
    if mm and '"n":1,' not in m: W.append((float(t),int(mm.group(1))))
W.sort(); wt=[w[0] for w in W]
def cm(t):
    i=bisect.bisect_left(wt,t); return W[min(i,len(W)-1)][1]
def res(v):
    return [v[i]-st.median(v[max(0,i-10):i+11]) for i in range(len(v))]
def report(name, sel):
    if len(sel)<50: return
    a=res([g['e40raw'] for g in sel]); b=res([g['e40corr'] for g in sel])
    f=lambda r: (st.pstdev(r), 100*sum(abs(x)>0.03 for x in r)/len(r))
    print(f"{name:28s} n={len(sel):5d}  raw sd {f(a)[0]:.3f} >0.03 {f(a)[1]:4.1f}%   corr sd {f(b)[0]:.3f} >0.03 {f(b)[1]:4.1f}%   "
          f"livello corr-raw {st.mean(g['e40corr']-g['e40raw'] for g in sel):+.3f}  e40 {st.median(g['e40raw'] for g in sel):.2f}")
print('letture ok',len(ok),'cm',cm(ok[0]['t']),'->',cm(ok[-1]['t']))
report('tutto',ok)
n=len(ok)
for k in range(6): report(f'sesto {k+1} cm {cm(ok[k*n//6]["t"])}-{cm(ok[(k+1)*n//6-1]["t"])}', ok[k*n//6:(k+1)*n//6])
for lo,hi in ((0,0.8),(0.8,1.0),(1.0,1.3),(1.3,1.7),(1.7,9)):
    report(f'e40 {lo}-{hi} mm',[g for g in ok if lo<=g['e40raw']<hi])
print('corrBins fine',ok[-1]['corrBins'],' |corr| medio %.3f max %.3f'%(st.mean(abs(g['corr']) for g in ok),max(abs(g['corr']) for g in ok)))
