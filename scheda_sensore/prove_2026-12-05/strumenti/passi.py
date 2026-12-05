"""Scan a passi: goto al cm successivo, linea FERMA, poi misure /gauge; cosi' fino al cm finale.
Separa il rumore della misura da quello del movimento.
Uso: python passi.py <cartella_uscita> <cm_inizio> <cm_fine> [passo_cm=1] [assest_s=1.0] [misura_s=2.0]
Prima: linea caricata, Reset/Reset Posizione dall'app (i punti di scan in memoria spostano il goto).
Sicurezza: se il goto non finisce entro 30 s o l'encoder non si muove per 8 s -> 'motor stop' e uscita."""
import json, os, sys, threading, time, urllib.request
import websocket

IP = "192.168.1.239"
out = sys.argv[1]; c0 = float(sys.argv[2]); c1 = float(sys.argv[3])
step = float(sys.argv[4]) if len(sys.argv) > 4 else 1.0
settle = float(sys.argv[5]) if len(sys.argv) > 5 else 1.0
meas = float(sys.argv[6]) if len(sys.argv) > 6 else 2.0
os.makedirs(out, exist_ok=True)

def http(path):
    return json.loads(urllib.request.urlopen(f"http://{IP}{path}", timeout=4).read())

ws = websocket.create_connection(f"ws://{IP}:81", timeout=1)
wslog = open(os.path.join(out, "ws.txt"), "a", encoding="utf-8")
done = threading.Event(); last_status = {}
def ws_reader():
    while not stop_all.is_set():
        try: s = ws.recv()
        except websocket.WebSocketTimeoutException: continue
        except Exception as e: wslog.write(f"{time.time():.3f}\tERR {e!r}\n"); break
        wslog.write(f"{time.time():.3f}\t{s}\n"); wslog.flush()
        try: j = json.loads(s)
        except Exception: continue
        if j.get("type") == "goto_status" and j.get("active") is False:
            last_status.clear(); last_status.update(j); done.set()
stop_all = threading.Event()
threading.Thread(target=ws_reader, daemon=True).start()

def motor_stop(why):
    ws.send("motor stop"); print("STOP:", why, flush=True)

f = open(os.path.join(out, "passi.jsonl"), "a", encoding="utf-8")
target = c0; nocable = 0
try:
    while target <= c1 + 1e-6:
        done.clear(); t0 = time.time()
        ws.send(f"goto {target:.2f}")
        enc_prev = http("/encoder").get("hwCounter"); t_move = time.time()
        while not done.wait(0.5):
            enc = http("/encoder").get("hwCounter")
            if enc != enc_prev: enc_prev = enc; t_move = time.time()
            if time.time() - t0 > 30: motor_stop("goto oltre 30 s"); raise SystemExit(1)
            if time.time() - t_move > 8 and time.time() - t0 > 8: motor_stop("encoder fermo 8 s"); raise SystemExit(1)
        t_goto = time.time() - t0
        time.sleep(settle)
        e = http("/encoder")
        R = []; end = time.time() + meas
        while time.time() < end:
            try:
                j = http("/gauge"); R.append({k: j[k] for k in ("n", "ok", "why", "diam", "center", "edge", "k", "used", "rej", "peak", "sat", "xl", "xr")})
            except Exception as ex: R.append({"err": repr(ex)})
            time.sleep(0.15)
        rec = {"t": time.time(), "target": target, "final_cm": last_status.get("final_cm"), "completed": last_status.get("completed"),
               "goto_s": round(t_goto, 2), "enc": e.get("hwCounter"), "enc_cm": e.get("cm"), "g": R}
        f.write(json.dumps(rec, separators=(",", ":")) + "\n"); f.flush()
        d = sorted(r["diam"] for r in R if r.get("ok"))
        print(f"{target:7.1f} cm  goto {t_goto:4.1f}s  enc {e.get('cm')}  misure {len(d)}/{len(R)}  "
              f"diam {d[len(d)//2]:.4f}" if d else f"{target:7.1f} cm  nessuna misura valida ({R[-1].get('why') if R else ''})", flush=True)
        nocable = nocable + 1 if not d else 0
        if nocable >= 3: print("3 passi senza misura: fine linea?", flush=True); break
        target += step
finally:
    stop_all.set(); f.close(); ws.close()
