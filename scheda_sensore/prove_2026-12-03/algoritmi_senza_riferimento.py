import json, statistics as st, sys, math
D = sys.argv[1]
PX = 0.0635
DARK = 219.0
sets = {'punta 1.57': ['D01', 'D02', 'D03', 'D04', 'D05'],
        'linea 1.12': ['M01', 'M02', 'M03', 'M04', 'M05', 'M06', 'M07', 'M08', 'M09', 'M10']}

def frames(nm):
    f = json.load(open(f"{D}/{nm}.json", encoding='utf-8-sig'))
    km = st.median(x['k'] for x in f)
    g = [x for x in f if abs(x['k'] - km) < 0.03]
    return [([int(v) - DARK for v in x['raw'].split(',')], [int(v) / 1000 for v in x['norm'].split(',')]) for x in g]

def shadow_lr(s, thr):
    i = min(range(16, 126), key=lambda k: s[k]); l = i; r = i
    while s[l] < thr: l -= 1
    while s[r] < thr: r += 1
    return i, l, r

def cross(s, k, level, side):
    # interpolazione lineare del passaggio per 'level' fra k e k+1 (side=-1: bordo sinistro discendente)
    a, b = s[k], s[k + 1]
    return k + (level - a) / (b - a) if b != a else k + 0.5

def raw_local(raw, frac=0.5, a=3, b=8):
    # SENZA riferimento: soglia fra fondo dell'ombra e luce locale appena fuori da ciascun bordo
    s = raw
    i = min(range(16, 126), key=lambda k: s[k])
    peak = st.median(s[16:126])
    i, l, r = shadow_lr(s, 0.5 * peak)
    floor = st.median(s[l + 3:r - 2])
    pl = st.median(s[l - b:l - a + 1]); pr = st.median(s[r + a:r + b + 1])
    tl = floor + frac * (pl - floor); tr = floor + frac * (pr - floor)
    k = i
    while s[k] < tl: k -= 1
    xl = cross(s, k, tl, -1)
    k = i
    while s[k] < tr: k += 1
    xr = cross(s, k - 1, tr, 1)
    return xr - xl

def raw_grad(raw):
    # SENZA riferimento: posizione del gradiente massimo con interpolazione parabolica
    s = raw
    peak = st.median(s[16:126]); i, l, r = shadow_lr(s, 0.5 * peak)
    g = [s[k + 1] - s[k] for k in range(len(s) - 1)]
    kl = min(range(l - 3, l + 3), key=lambda k: g[k]); kr = max(range(r - 4, r + 2), key=lambda k: g[k])
    def par(k):
        y0, y1, y2 = g[k - 1], g[k], g[k + 1]; den = y0 - 2 * y1 + y2
        return k + 0.5 + (0.5 * (y0 - y2) / den if den != 0 else 0)
    return par(kr) - par(kl)

def erf_fit(s, k0, rising):
    # fit di un bordo: s = A + B*0.5*(1+erf((x-x0)/w)) su +/-5 px, griglia + raffinamento (senza librerie)
    xs = list(range(k0 - 5, k0 + 6)); ys = [s[x] for x in xs]
    best = None
    for x0c in [k0 - 2 + 0.05 * t for t in range(81)]:
        for w in (0.4, 0.6, 0.8, 1.0, 1.3, 1.7, 2.2):
            f = [0.5 * (1 + math.erf(((x - x0c) if rising else (x0c - x)) / w)) for x in xs]
            n = len(xs); sf = sum(f); sff = sum(v * v for v in f); sy = sum(ys); sfy = sum(a * b for a, b in zip(f, ys))
            den = n * sff - sf * sf
            if den == 0: continue
            B = (n * sfy - sf * sy) / den; A = (sy - B * sf) / n
            e = sum((A + B * a - b) ** 2 for a, b in zip(f, ys))
            if best is None or e < best[0]: best = (e, x0c, w)
    return best[1]

def raw_erf(raw):
    s = raw
    peak = st.median(s[16:126]); i, l, r = shadow_lr(s, 0.5 * peak)
    return erf_fit(s, r, True) - erf_fit(s, l, False)

def norm_area(norm):
    i = min(range(16, 126), key=lambda k: norm[k]); l = i; r = i
    while norm[l] < 0.5: l -= 1
    while norm[r] < 0.5: r += 1
    return sum(1 - norm[k] for k in range(l - 8, r + 9))

algs = [('area col riferimento (firmware)', lambda R, N: norm_area(N)),
        ('bordi 50% luce locale, SENZA rif.', lambda R, N: raw_local(R)),
        ('bordi 40% luce locale, SENZA rif.', lambda R, N: raw_local(R, 0.4)),
        ('bordi 60% luce locale, SENZA rif.', lambda R, N: raw_local(R, 0.6)),
        ('gradiente massimo, SENZA rif.', lambda R, N: raw_grad(R)),
        ('fit modello del bordo, SENZA rif.', lambda R, N: raw_erf(R))]
for setname, names in sets.items():
    print(f"== {setname}: {len(names)} inserimenti")
    for an, f in algs:
        per = []; sd_in = []
        for nm in names:
            v = [f(R, N) * PX for R, N in frames(nm)]
            per.append(st.mean(v)); sd_in.append(st.pstdev(v))
        print(f"  {an:36s} media {st.mean(per):.4f}  fra inserimenti dev.std {1000*st.pstdev(per):5.1f} um, escursione {1000*(max(per)-min(per)):5.1f} | dentro {1000*st.mean(sd_in):4.1f} um")
