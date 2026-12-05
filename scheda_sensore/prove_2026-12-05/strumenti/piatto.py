"""Profilo normalizzato a vuoto: media, deviazione e pixel più bassi nelle ultime letture.
Uso: python piatto.py gauge.jsonl [quante]"""
import json, sys
L = [json.loads(l) for l in open(sys.argv[1], encoding="utf-8") if '"norm"' in l]
k = int(sys.argv[2]) if len(sys.argv) > 2 else 6
print(len(L), "letture")
for j in L[-k:]:
    n = j["norm"]; s = n[16:126]
    m = sum(s) / len(s); sd = (sum((x - m) ** 2 for x in s) / len(s)) ** .5
    low = sorted(range(16, 126), key=lambda i: n[i])[:5]
    print(j["n"], j["why"] or j["diam"], "media %.0f sd %.0f" % (m, sd), "min", [(i, n[i]) for i in low])
