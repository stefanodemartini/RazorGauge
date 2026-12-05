"""Prova della durata dell'impulso laser a gola vuota: per ogni esposizione legge /gauge per N secondi
e salva energia (peak, somma raw-dark) e k. Alla fine rimette l'esposizione originale. NON fa gauge_ref.
Uso: python impulso.py <cartella_uscita> <secondi> <us1> <us2> ..."""
import json, os, sys, time, urllib.request, urllib.parse

IP = "192.168.1.239"
out = sys.argv[1]; secs = float(sys.argv[2]); exps = [int(x) for x in sys.argv[3:]]
os.makedirs(out, exist_ok=True)

def get(path):
    return urllib.request.urlopen(f"http://{IP}{path}", timeout=4).read()

def cmd(c):
    get("/gauge/cmd?c=" + urllib.parse.quote(c)); time.sleep(0.5)

j0 = json.loads(get("/gauge")); exp0 = j0["exp"]
print("esposizione originale", exp0, "us", flush=True)
try:
    for e in exps:
        cmd(f"gauge_exp {e}"); time.sleep(1.0)
        rows = []; end = time.time() + secs
        with open(os.path.join(out, f"exp{e}.jsonl"), "w", encoding="utf-8") as f:
            while time.time() < end:
                try:
                    j = json.loads(get("/gauge")); j["t"] = time.time()
                    f.write(json.dumps(j, separators=(",", ":")) + "\n"); rows.append(j)
                except Exception as ex:
                    f.write(json.dumps({"t": time.time(), "err": repr(ex)}) + "\n")
                time.sleep(0.15)
        print(e, "us:", len(rows), "letture, exp letto", rows[-1]["exp"] if rows else None, flush=True)
finally:
    cmd(f"gauge_exp {exp0}")
    print("ripristinato", json.loads(get("/gauge"))["exp"], "us", flush=True)
