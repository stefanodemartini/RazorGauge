"""python punto.py <micrometro_mm> [nota] -> 20 letture /gauge, aggiunge la coppia a punti_linea.csv e stampa il riassunto"""
import json, sys, time, urllib.request, statistics as st, os
mic = float(sys.argv[1]); nota = ' '.join(sys.argv[2:])
out = []
while len(out) < 20:
    out.append(json.loads(urllib.request.urlopen("http://192.168.1.239/gauge", timeout=5).read())); time.sleep(0.25)
g = [x for x in out if x['ok']]
if not g: print('nessuna misura valida:', out[0]['why']); sys.exit()
e = st.mean(x['e40'] for x in g); c = st.mean(x['center'] for x in g)
new = not os.path.exists('punti_linea.csv')
with open('punti_linea.csv', 'a', encoding='utf-8') as f:
    if new: f.write('ora,micrometro,laser,devstd_um,centro,nota\n')
    f.write(f"{time.strftime('%H:%M:%S')},{mic:.3f},{e:.4f},{1000*st.pstdev(x['e40'] for x in g):.1f},{c:+.3f},{nota}\n")
L = [l.strip().split(',') for l in open('punti_linea.csv', encoding='utf-8')][1:]
print(f"micrometro {mic:.3f} -> laser {e:.4f} ({1000*(e-mic):+.0f} um), dev.std {1000*st.pstdev(x['e40'] for x in g):.1f} um | punti registrati: {len(L)}")
