"""Periodi a sportello chiuso (luce media stabile) e cambio del disegno fra un periodo e il successivo."""
import json, time, statistics as st, sys
D=sys.argv[1]
L=[json.loads(l) for l in open(f'{D}/gauge.jsonl')]; G=[x for x in L if 'err' not in x and x['k']<1.10 and x.get('why')=='nessun cavo']
t0=G[0]['t']; W={}
for x in G: W.setdefault(int((x['t']-t0)//1),[]).append(x)
keys=sorted(W); P={k:[st.mean(x['raw'][i] for x in W[k]) for i in range(128)] for k in keys}
def diff(a,b):
    r=[a[i]/b[i] for i in range(16,120)]; m=st.mean(r); return (sum((100*(v/m-1))**2 for v in r)/len(r))**.5, 100*(m-1)
# periodo "chiuso e fermo": disegno che cambia < 0.6% e luce < 0.8% rispetto a 2 s prima, per almeno 6 s
calm=[j>=2 and diff(P[keys[j]],P[keys[j-2]])[0]<0.6 and abs(diff(P[keys[j]],P[keys[j-2]])[1])<0.8 for j in range(len(keys))]
segs=[]; cur=[]
for j,c in enumerate(calm):
    if c: cur.append(keys[j])
    else:
        if len(cur)>=6: segs.append(cur)
        cur=[]
if len(cur)>=6: segs.append(cur)
def mean(seg): xs=[x for k in seg for x in W[k]]; return [st.mean(x['raw'][i] for x in xs) for i in range(128)], xs
S=[mean(s) for s in segs]
for n,(p,xs) in enumerate(S):
    a=time.strftime('%H:%M:%S',time.localtime(xs[0]['t'])); b=time.strftime('%H:%M:%S',time.localtime(xs[-1]['t']))
    dp=diff(p,S[n-1][0])[0] if n else 0; d0=diff(p,S[0][0])[0]
    print(f"{n:2d} {a}-{b} | vs periodo precedente {dp:4.1f}% | vs primo {d0:4.1f}% | flat {st.mean(x['flat'] for x in xs):.1f}")
