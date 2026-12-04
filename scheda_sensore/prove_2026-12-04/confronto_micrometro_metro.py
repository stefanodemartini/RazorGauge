"""Punti al micrometro ogni metro (micrometro_ogni_metro.txt) contro i valori per cm degli scan 7 e 8."""
import json, statistics as st
def load(D):
    d={}
    for line in open(f'{D}/ws.txt', encoding='utf-8'):
        t, s = line.rstrip('\n').split('\t', 1)
        if '"cm"' in s:
            j=json.loads(s)
            if j['diameter']: d[j['cm']]=j['diameter']
    return d
S={'7':load('scan7_linea_nuova'),'8':load('scan8_linea_nuova')}
P=[(float(a),float(b)) for a,b in (l.split() for l in open('micrometro_ogni_metro.txt') if l.strip())]
def val(d,c,w=1):
    v=[d[k] for k in range(c-w,c+w+1) if k in d]; return st.mean(v) if v else None
def slope(d,c):  # um/cm sul tratto +-3 cm
    a,b=val(d,c-3),val(d,c+3); return None if a is None or b is None else 1000*(b-a)/6
for off in range(-6,7):
    e=[1000*(val(S['7'],round(100*m)+off)-mic) for m,mic in P if val(S['7'],round(100*m)+off) and abs(slope(S['7'],round(100*m)+off) or 99)<3]
    print('offset %+d: n %d  rms %.1f  media %+.1f' % (off,len(e),(sum(x*x for x in e)/len(e))**.5,st.mean(e)))
print('--- offset dai soli punti in pendenza (>=8 um/cm)')
for off in range(-10,11,1):
    e=[1000*(val(S['7'],round(100*m)+off)-mic) for m,mic in P if val(S['7'],round(100*m)+off) and abs(slope(S['7'],round(100*m)) or 0)>=8]
    print('offset %+d: n %d rms %.1f media %+.1f' % (off,len(e),(sum(x*x for x in e)/len(e))**.5,st.mean(e)))
import sys
OFF=int(sys.argv[1]) if len(sys.argv)>1 else -3
print('--- tabella, offset %+d' % OFF)
print(' m    mic    scan7  scan8   7-mic  8-mic  pendenza um/cm')
for m,mic in P:
    c=round(100*m)+OFF; a,b=val(S['7'],c),val(S['8'],c); sl=slope(S['7'],c)
    if a is None or b is None: print('%5.2f %.3f  fuori scan'%(m,mic)); continue
    print('%5.2f %.3f  %.3f  %.3f  %+5.0f  %+5.0f   %+5.1f' % (m,mic,a,b,1000*(a-mic),1000*(b-mic),sl or 0))
