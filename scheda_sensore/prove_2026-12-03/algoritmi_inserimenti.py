import json, statistics as st, sys
D = sys.argv[1]
names = ['B1','B2','B3','B4','B5','P0','P1','P2','P3','M01','M02','M03','M04','M05','M06','M07']
PX = 0.0635

def frames(nm):
    f = json.load(open(f"{D}/{nm}.json", encoding='utf-8-sig'))
    km = st.median(x['k'] for x in f)
    return [[int(v)/1000 for v in x['norm'].split(',')] for x in f if abs(x['k'] - km) < 0.03]

def core(n):
    i = min(range(16, 126), key=lambda k: n[k]); l = i; r = i
    while n[l] < 0.5: l -= 1
    while n[r] < 0.5: r += 1
    return i, l, r

def area(n, m=8):
    i, l, r = core(n); return sum(1 - n[k] for k in range(l - m, r + m + 1))

def edge50(n):
    i, l, r = core(n)
    xl = l + (0.5 - n[l]) / (n[l+1] - n[l]); xr = r - 1 + (n[r-1] - 0.5) / (n[r-1] - n[r]); return xr - xl

def edge_local(n, a=2, b=6, frac=0.5):
    # soglia fra il fondo dell'ombra e la luce LOCALE appena fuori da ciascun bordo
    i, l, r = core(n)
    floor = st.median(n[l+3:r-2])
    pl = st.median(n[l-b:l-a+1]); pr = st.median(n[r+a:r+b+1])
    tl = floor + frac * (pl - floor); tr = floor + frac * (pr - floor)
    k = i
    while n[k] < tl: k -= 1
    xl = k + (tl - n[k]) / (n[k+1] - n[k])
    k = i
    while n[k] < tr: k += 1
    xr = k - 1 + (n[k-1] - tr) / (n[k-1] - n[k])
    return xr - xl

def area_local(n, m=3):
    # area normalizzata sulla luce locale ai due lati, finestra stretta
    i, l, r = core(n)
    pl = st.median(n[l-6:l-1]); pr = st.median(n[r+2:r+7])
    s = 0
    for k in range(l - m, r + m + 1):
        ref = pl + (pr - pl) * (k - (l - m)) / ((r + m) - (l - m))
        s += 1 - n[k] / ref
    return s

algs = {'area fw (m8)': area, 'area m3': lambda n: area(n, 3), 'fronti 50%': edge50,
        'fronti locali 50%': edge_local, 'fronti locali 40%': lambda n: edge_local(n, frac=0.4),
        'fronti locali 60%': lambda n: edge_local(n, frac=0.6), 'area locale m3': area_local}
for name, f in algs.items():
    vals = [st.mean(f(n) for n in frames(nm)) * PX for nm in names]
    print(f"{name:20s} media {st.mean(vals):.4f}  dev.std fra inserimenti {1000*st.pstdev(vals):5.1f} um  escursione {1000*(max(vals)-min(vals)):5.1f} um |",
          ' '.join(f"{v:.3f}" for v in vals))
