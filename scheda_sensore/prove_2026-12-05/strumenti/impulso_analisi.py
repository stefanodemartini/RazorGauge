"""Analisi di impulso.py: per ogni esposizione energia per lettura (somma raw-dark px 16..125), k, frame scartati, saturi."""
import glob, json, os, re, statistics as st, sys

def pct(a, p): a = sorted(a); return a[min(len(a) - 1, int(p * len(a)))]

for fn in sorted(glob.glob(os.path.join(sys.argv[1], "exp*.jsonl")), key=lambda f: int(re.findall(r"\d+", os.path.basename(f))[0])):
    R = [json.loads(l) for l in open(fn, encoding="utf-8")]
    R = [r for r in R if "raw" in r]
    E = [sum(r["raw"][i] - r["darkmv"][i] for i in range(16, 126)) / 110 for r in R]
    K = [r["k"] for r in R]; rej = [r["rej"] for r in R]; used = [r["used"] for r in R]
    med = st.median(E)
    hi = sum(1 for e in E if e > med * 1.08); lo = sum(1 for e in E if e < med * 0.92)
    print(f"{os.path.basename(fn):12s} n={len(R):3d}  energia media {st.mean(E):6.0f} mV  mediana {med:6.0f}  "
          f"sd {100*st.pstdev(E)/st.mean(E):5.1f}%  p5/p95 {pct(E,.05)/med:.2f}/{pct(E,.95)/med:.2f}  "
          f">+8%: {hi:3d}  <-8%: {lo:3d}  k med {st.median(K):.3f} max {max(K):.3f}  "
          f"scartati {sum(rej)}/{sum(rej)+sum(used)}  saturi max {max(r['sat'] for r in R)}  picco med {st.median(r['peak'] for r in R)}")
