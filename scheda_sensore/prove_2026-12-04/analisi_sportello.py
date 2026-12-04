"""Prova sportello a gola vuota: periodi a sportello chiuso (k stabile basso) e disegno della luce in ciascuno."""
import json, time, statistics as st, sys
D = sys.argv[1] if len(sys.argv) > 1 else 'sportello'
L=[json.loads(l) for l in open(f'{D}/gauge.jsonl')]; L=[x for x in L if 'err' not in x and x.get('why')=='nessun cavo']
kmed=st.median(x['k'] for x in L)
closed=[abs(x['k']-kmed)<0.03 and x['peak']<1950 for x in L]
segs=[]; cur=[]
for x,c in zip(L,closed):
    if c: cur.append(x)
    elif cur: segs.append(cur); cur=[]
if cur: segs.append(cur)
segs=[s for s in segs if len(s)>=25]
def prof(s):
    s=s[5:-3]   # scarta i bordi del periodo
    return [st.mean(x['raw'][i] for x in s) for i in range(128)], s
P=[prof(s) for s in segs]
print(f"periodi a sportello chiuso: {len(P)}")
base=P[0][0]
for n,(p,s) in enumerate(P):
    # differenza di disegno rispetto al primo periodo: rapporto pixel per pixel, tolta la media (energia)
    r=[p[i]/base[i] for i in range(16,120)]; m=st.mean(r); d=[100*(v/m-1) for v in r]
    rp=[p[i]/P[n-1][0][i] for i in range(16,120)] if n else [1]; mp=st.mean(rp); dp=[100*(v/mp-1) for v in rp]
    print(f"{n:2d} {time.strftime('%H:%M:%S',time.localtime(s[0]['t']))}-{time.strftime('%H:%M:%S',time.localtime(s[-1]['t']))} n {len(s):3d} flat {st.mean(x['flat'] for x in s):5.2f}% k {st.mean(x['k'] for x in s):.3f} | disegno vs primo: rms {(sum(v*v for v in d)/len(d))**.5:4.1f}% | vs precedente: rms {(sum(v*v for v in dp)/len(dp))**.5:4.1f}%")
# rumore dentro un periodo (stessa misura ripetuta)
p0,s0=P[0]; h=len(s0)//2
a=[st.mean(x['raw'][i] for x in s0[:h]) for i in range(128)]; b=[st.mean(x['raw'][i] for x in s0[h:]) for i in range(128)]
r=[a[i]/b[i] for i in range(16,120)]; m=st.mean(r); print(f"riferimento: due meta' dello stesso periodo differiscono di rms {(sum((100*(v/m-1))**2 for v in r)/len(r))**.5:.2f}%")
