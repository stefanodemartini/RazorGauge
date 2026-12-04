"""Logger dello scan: messaggi WebSocket del master (cm) + letture grezze /gauge, con tempo e ERRORI registrati.
Uso: python scanlog.py <cartella_uscita> [minuti]
Scrive ws.txt (tempo \t messaggio) e gauge.jsonl (una riga JSON per lettura: t, oppure t+err)."""
import json, sys, threading, time, urllib.request, os
import websocket

IP = "192.168.1.239"
out = sys.argv[1]; minutes = float(sys.argv[2]) if len(sys.argv) > 2 else 20
os.makedirs(out, exist_ok=True)
end = time.time() + minutes * 60
stats = {"ws": 0, "g_ok": 0, "g_err": 0}

def ws_loop():
    with open(os.path.join(out, "ws.txt"), "a", encoding="utf-8") as f:
        while time.time() < end:
            try:
                ws = websocket.create_connection(f"ws://{IP}:81", timeout=5)
                while time.time() < end:
                    try: s = ws.recv()
                    except websocket.WebSocketTimeoutException: continue
                    f.write(f"{time.time():.3f}\t{s}\n"); f.flush(); stats["ws"] += 1
            except Exception as e:
                f.write(f"{time.time():.3f}\tERR {e!r}\n"); f.flush(); time.sleep(1)

def gauge_loop():
    with open(os.path.join(out, "gauge.jsonl"), "a", encoding="utf-8") as f:
        while time.time() < end:
            t = time.time()
            try:
                j = json.loads(urllib.request.urlopen(f"http://{IP}/gauge", timeout=3).read())
                j["t"] = t; f.write(json.dumps(j, separators=(",", ":")) + "\n"); stats["g_ok"] += 1
            except Exception as e:
                f.write(json.dumps({"t": t, "err": repr(e)}) + "\n"); stats["g_err"] += 1
            f.flush(); time.sleep(0.15)

for fn in (ws_loop, gauge_loop): threading.Thread(target=fn, daemon=True).start()
while time.time() < end:
    time.sleep(10); print(time.strftime("%H:%M:%S"), stats, flush=True)
