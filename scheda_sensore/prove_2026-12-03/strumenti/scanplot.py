import json, sys, statistics as st
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
cm = []; d = []
for line in open(sys.argv[1], encoding='utf-8'):
    t, s = line.rstrip('\n').split('\t', 1)
    if '"cm"' in s:
        j = json.loads(s); cm.append(j['cm']); d.append(j['diameter'])
print('punti', len(cm), 'cm da', cm[0], 'a', cm[-1], ' diam min %.2f max %.2f' % (min(d), max(d)))
dd = [d[i+1] - d[i] for i in range(len(d) - 1)]
print('salto medio fra cm vicini: %.3f mm, dev.std dei salti %.3f' % (st.mean([abs(x) for x in dd]), st.pstdev(dd)))
print('punti a zero:', sum(1 for x in d if x == 0))
for a in range(0, len(d), 100): print('%5d' % cm[a], ' '.join('%.2f' % x for x in d[a:a+100:10]))
plt.figure(figsize=(14, 4)); plt.plot(cm, d, lw=0.7); plt.xlabel('cm'); plt.ylabel('diametro (mm)'); plt.grid(alpha=.3)
plt.title('scan 03/12 23:41-23:53 (dati WebSocket del master, calibrazione aghi A 1.1147 B -0.0651)')
plt.savefig(sys.argv[2], dpi=110, bbox_inches='tight')
