"""(valore = e40, quello del firmware in modo edge) Deriva nel tempo di un oggetto fermo nella gola (gauge.jsonl del logger): per minuto diametro, centro, bordi, k, picco.
Uso: python deriva.py gauge.jsonl [secondi_per_fascia=60]"""
import json, sys, statistics as st
w = float(sys.argv[2]) if len(sys.argv) > 2 else 60
R = [json.loads(l) for l in open(sys.argv[1], encoding="utf-8")]
R = [r for r in R if r.get("ok")]
t0 = R[0]["t"]; base = None
print(f"{len(R)} letture valide in {(R[-1]['t']-t0)/60:.1f} min")
print("  min    diam    delta um  dev.std  centro    xl      xr      k      picco")
i = 0
while True:
    sel = [r for r in R if i * w <= r["t"] - t0 < (i + 1) * w]
    if not sel: break
    d = st.median(r["e40"] for r in sel); base = d if base is None else base
    print(f"{i*w/60:5.1f}  {d:.4f}  {1000*(d-base):+6.1f}   {1000*st.pstdev(r['e40'] for r in sel):5.1f}  "
          f"{st.median(r['center'] for r in sel):+.4f}  {st.median(r['xl'] for r in sel):6.3f}  {st.median(r['xr'] for r in sel):6.3f}  "
          f"{st.median(r['k'] for r in sel):.3f}  {st.median(r['peak'] for r in sel):5.0f}")
    i += 1
