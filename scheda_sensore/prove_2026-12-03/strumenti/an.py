import json, sys, statistics as st
D = sys.argv[1]
PX = 0.0635
files = {0.85: 'd085', 0.90: 'd090', 1.57: 'd157', 1.88: 'd188'}
data = {}
for d, f in files.items():
    fr = json.load(open(f"{D}/{f}.json", encoding='utf-8-sig'))
    ks = [x['k'] for x in fr]
    good = [x for x in fr if 0.97 < x['k'] < 1.03]
    norms = [[int(v) / 1000 for v in x['norm'].split(',')] for x in good]
    avg = [sum(c) / len(c) for c in zip(*norms)]
    data[d] = dict(frames=fr, good=good, norms=norms, avg=avg)
    diams = [x['diam'] for x in fr]; dg = [x['diam'] for x in good]
    print(f"{d}: {len(fr)} frame, k fuori 0.97-1.03: {len(fr)-len(good)} (k min {min(ks):.3f} max {max(ks):.3f})"
          f" | diam fw media {st.mean(diams):.4f} sd {1000*st.pstdev(diams):.1f}um | solo k buoni {st.mean(dg):.4f} sd {1000*st.pstdev(dg):.1f}um"
          f" | centro {st.mean(x['center'] for x in fr):+.3f}")
    bad = [x for x in fr if not (0.97 < x['k'] < 1.03)]
    for x in bad: print(f"     k={x['k']:.3f} diam={x['diam']:.4f}")

print()
for d in files:
    a = data[d]['avg']; i = min(range(16, 126), key=lambda k: a[k])
    print(f"{d} avg [{i-18}..{i+20}]:", ' '.join(f"{v:.2f}" for v in a[i-18:i+21]))

def fit(name, f, use='avg'):
    xs = list(files); ys = []
    for d in xs:
        if use == 'avg': ys.append(f(data[d]['avg']) * PX)
        else: ys.append(st.mean(f(n) for n in data[d]['norms']) * PX)
    m = len(xs); sx = sum(xs); sy = sum(ys); sxx = sum(x*x for x in xs); sxy = sum(x*y for x, y in zip(xs, ys))
    a = (m*sxy - sx*sy) / (m*sxx - sx*sx); b = (sy - a*sx) / m
    res = [(y - b)/a - x for x, y in zip(xs, ys)]
    print(f"{name:30s}", ' '.join(f"{y:.4f}" for y in ys), f"| scala {a:.4f} off {b:+.4f} | resid um", ' '.join(f"{1000*r:+.0f}" for r in res))

def shadow_idx(n): return min(range(16, 126), key=lambda k: n[k])
def walk(n, th):
    i = shadow_idx(n); l = i; r = i
    while n[l] < th: l -= 1
    while n[r] < th: r += 1
    return l, r
def area(n, marg=8, clip=False, th=0.5, fl=0.0):
    l, r = walk(n, th); s = 0
    for k in range(l - marg, r + marg + 1):
        v = min(n[k], 1.0) if clip else n[k]
        s += max(0.0, (1 - v)) / (1 - fl) if fl else (1 - v)
    return s
def edge(n, th):
    l, r = walk(n, th)
    xl = l + (th - n[l]) / (n[l+1] - n[l]); xr = r - 1 + (n[r-1] - th) / (n[r-1] - n[r])
    return xr - xl
print()
for use in ('avg', 'each'):
    print('---', use)
    fit("area fw (m8)", lambda n: area(n), use)
    fit("area m8 clip", lambda n: area(n, clip=True), use)
    fit("area m4", lambda n: area(n, 4), use)
    fit("area m14", lambda n: area(n, 14), use)
    for th in (0.2, 0.25, 0.3, 0.35, 0.4, 0.5, 0.6):
        fit(f"edge {th}", lambda n, th=th: edge(n, th), use)
