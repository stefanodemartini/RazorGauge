"""python ins.py <nome> -> 20 letture /gauge, riassunto del diametro 1.0.6 (e40) per un inserimento da fermo"""
import json, sys, time, urllib.request, statistics as st
name = sys.argv[1]; out = []
while len(out) < 20:
    j = json.loads(urllib.request.urlopen("http://192.168.1.239/gauge", timeout=5).read()); out.append(j); time.sleep(0.25)
json.dump(out, open(f"{name}.json", "w"), separators=(",", ":"))
g = [x for x in out if x['ok']]
if not g: print(name, 'nessuna misura valida:', out[0]['why']); sys.exit()
e = [x['e40'] for x in g]
print(f"{name}: {len(g)}/20 valide, diametro {st.mean(e):.4f} mm, dev.std {1000*st.pstdev(e):.1f} um, centro {st.mean(x['center'] for x in g):+.3f} mm,"
      f" frame scartati {sum(x['rej'] for x in g)}, area cal {st.mean(x['cal'] for x in g):.4f}")
