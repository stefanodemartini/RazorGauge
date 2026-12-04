"""python wscmd.py "<comando>" [attesa_s]  -> invia il comando al master e stampa le risposte che lo riguardano"""
import sys, time, websocket
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
cmd = sys.argv[1]; wait = float(sys.argv[2]) if len(sys.argv) > 2 else 20
ws = websocket.create_connection("ws://192.168.1.239:81", timeout=2); ws.send(cmd); end = time.time() + wait
while time.time() < end:
    try: s = ws.recv()
    except websocket.WebSocketTimeoutException: continue
    if '"speed"' in s or '"motor"' in s: continue
    print(s, flush=True)
    if cmd.split()[0] + " OK" in s or cmd.split()[0] + ":" in s: break
