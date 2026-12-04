"""python grab.py <nome> [n]  -> <nome>.json con n letture /gauge complete"""
import json, sys, time, urllib.request
name = sys.argv[1]; n = int(sys.argv[2]) if len(sys.argv) > 2 else 20
out = []
for _ in range(n):
    out.append(json.loads(urllib.request.urlopen("http://192.168.1.239/gauge", timeout=5).read())); time.sleep(0.25)
json.dump(out, open(f"{name}.json", "w"), separators=(",", ":"))
import statistics as s
print(f"{name}: {len(out)} letture, why={out[0].get('why')}, k {s.mean(x['k'] for x in out):.4f}, flat {s.mean(x['flat'] for x in out):.2f}%, peak {s.mean(x['peak'] for x in out):.0f}, exp {out[0]['exp']}")
