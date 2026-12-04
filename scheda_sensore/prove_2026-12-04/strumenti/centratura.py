"""python centratura.py [secondi] -> ogni ~1 s: baricentro della luce (px, obiettivo 63.5), equilibrio sinistra/destra,
picco e luce minima, a gola vuota. Scrive anche centratura.log."""
import json, sys, time, urllib.request, statistics as st
dur = float(sys.argv[1]) if len(sys.argv) > 1 else 20
end = time.time() + dur
with open('centratura.log', 'a', encoding='utf-8') as f:
    while time.time() < end:
        R = []
        for _ in range(4):
            j = json.loads(urllib.request.urlopen("http://192.168.1.239/gauge", timeout=5).read())
            if j['k'] < 1.1 or True: R.append(j)
            time.sleep(0.15)
        dk = R[0]['darkmv']
        s = [st.median(x['raw'][i] for x in R) - dk[i] for i in range(128)]
        w = [max(v, 0) for v in s[2:126]]
        cg = sum((i + 2) * v for i, v in enumerate(w)) / sum(w)
        left = st.mean(s[10:41]); right = st.mean(s[87:118]); mid = st.mean(s[48:80])
        line = (f"{time.strftime('%H:%M:%S')} baricentro px {cg:5.1f} (obiettivo 63.5) | sinistra {left:5.0f} centro {mid:5.0f} destra {right:5.0f} mV"
                f" | sx/dx {left/right:4.2f} | picco {max(s[2:126]):5.0f} al px {max(range(2,126), key=lambda i: s[i])} | minimo {min(s[2:126]):4.0f}")
        print(line, flush=True); f.write(line + '\n'); f.flush()
