import json, statistics as st, sys
D = sys.argv[1]
names = ['D05', 'T01', 'L_on', 'L_off']
prof = {}
for nm in names:
    f = json.load(open(f"{D}/{nm}.json", encoding='utf-8-sig'))
    km = st.median(x['k'] for x in f); g = [x for x in f if abs(x['k'] - km) < 0.03]
    n = [sum(c)/len(c) for c in zip(*[[int(v)/1000 for v in x['norm'].split(',')] for x in g])]
    r = [sum(c)/len(c) for c in zip(*[[int(v) for v in x['raw'].split(',')] for x in g])]
    prof[nm] = (n, r, st.mean(x['diam'] for x in g), st.mean(x['center'] for x in g), km)
for nm in names:
    n, r, d, c, k = prof[nm]; print(f"{nm:6s} grezza {d:.4f} centro {c:+.3f} k {k:.3f}")
print("\npx  " + "".join(f"{nm:>14s}" for nm in names) + "     (norm x100 / raw mV)")
for i in range(40, 100):
    print(f"{i:3d} " + "".join(f"{100*prof[nm][0][i]:7.0f}{prof[nm][1][i]:7.0f}" for nm in names))
# contributo all'area per zone, rispetto a T01
def zones(n):
    i = min(range(16, 126), key=lambda k: n[k]); l = i; r = i
    while n[l] < 0.5: l -= 1
    while n[r] < 0.5: r += 1
    L, R = l - 8, r + 8
    left = sum(1 - n[k] for k in range(L, l + 1)); core = sum(1 - n[k] for k in range(l + 1, r)); right = sum(1 - n[k] for k in range(r, R + 1))
    return l, r, left * 0.0635, core * 0.0635, right * 0.0635
print("\nzone dell'area (mm): margine sinistro | nucleo | margine destro")
for nm in names:
    l, r, a, b, c = zones(prof[nm][0]); print(f"{nm:6s} bordi px {l}/{r}  {a:+.4f} | {b:.4f} | {c:+.4f}  tot {a+b+c:.4f}")
