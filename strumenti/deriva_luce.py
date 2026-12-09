"""Deriva della luce dopo il Reference (9/12/2026).

Domanda: subito dopo gauge_ref il normalizzato a gola vuota e' piatto, poi a poco a poco si deforma. Come?
Il logger legge /gauge a intervalli fissi e salva tutto (una riga JSON per lettura). L'analisi dice, per ogni
lettura rispetto alla prima:
  - flat (firmware) e k (energia dell'impulso)
  - variazione LARGA (media mobile su 15 px)  -> fascio / sportello / geometria
  - variazione STRETTA (resto, pochi pixel)    -> granelli sul chip
  - se cambia a scatti o con continuita' (salto massimo fra due letture consecutive)

Uso:
  python deriva_luce.py log  <file.jsonl> [secondi=10] [minuti=60] [host=192.168.1.239]
  python deriva_luce.py anal <file.jsonl>
Solo letture HTTP GET di /gauge: non manda comandi al master.
"""
import json, sys, time, urllib.request
import numpy as np

PX0, PX1 = 16, 125          # pixel validi (master 1.0.1+: 0-13 morti, bordi esclusi)


def log(path, every=10.0, minutes=60.0, host="192.168.1.239"):
    t0 = time.time()
    n = 0
    with open(path, "a", encoding="utf-8") as f:
        while time.time() - t0 < minutes * 60:
            t = time.time()
            try:
                with urllib.request.urlopen(f"http://{host}/gauge", timeout=8) as r:
                    d = json.load(r)
                d["_t"] = t
                f.write(json.dumps(d) + "\n"); f.flush()
                n += 1
                print(f"{(t - t0) / 60:6.1f} min  why={d.get('why')}  flat={d.get('flat'):.2f}%  k={d.get('k'):.4f}  dirt={d.get('dirt')}", flush=True)
            except Exception as e:
                print(f"{(t - t0) / 60:6.1f} min  errore: {e}", flush=True)
            time.sleep(max(0.0, every - (time.time() - t)))
    print(f"fatto: {n} letture in {path}")


def smooth(v, w=15):
    k = np.ones(w) / w
    p = np.pad(v, w // 2, mode="edge")
    return np.convolve(p, k, mode="valid")


def anal(path):
    rows = [json.loads(l) for l in open(path, encoding="utf-8") if l.strip()]
    # base = prima lettura dopo l'ULTIMO gauge_ref fatto durante il log (cambia msg/refDirt), se c'e'
    key = lambda r: (r.get("msg"), r.get("refDirt"), r.get("refDirtPx"))
    start = 0
    for i in range(1, len(rows)):
        if key(rows[i]) != key(rows[i - 1]) and str(rows[i].get("msg", "")).startswith("gauge_ref"):
            start = i
    if start:
        print(f"Reference rifatto durante il log: base = lettura {start}")
    rows = [r for r in rows[start:] if r.get("why") == "nessun cavo" and r.get("norm")]
    if len(rows) < 2:
        print("servono almeno 2 letture a gola vuota"); return
    t0 = rows[0]["_t"]
    N = np.array([np.array(r["norm"][PX0:PX1 + 1]) / 1000.0 for r in rows])
    base = N[0]
    print(f"{len(rows)} letture a gola vuota, {(rows[-1]['_t'] - t0) / 60:.1f} min, fw {rows[0].get('fw')}")
    print("  min   flat%   k       larga_rms%  larga_max%(px)   stretta_rms%  stretta_max%(px)  salto_dal_prec%")
    prev = base
    for r, n in zip(rows, N):
        d = n - base
        wide = smooth(d); narrow = d - wide
        iw = int(np.argmax(np.abs(wide))); i_n = int(np.argmax(np.abs(narrow)))
        step = 100 * np.sqrt(np.mean((n - prev) ** 2)); prev = n
        print(f"{(r['_t'] - t0) / 60:6.1f} {r['flat']:6.2f}  {r['k']:.4f}   {100 * np.sqrt(np.mean(wide ** 2)):6.2f}    "
              f"{100 * wide[iw]:+6.2f} ({iw + PX0:3d})    {100 * np.sqrt(np.mean(narrow ** 2)):6.2f}     "
              f"{100 * narrow[i_n]:+6.2f} ({i_n + PX0:3d})     {step:5.2f}")


if __name__ == "__main__":
    a = sys.argv
    if len(a) >= 3 and a[1] == "log":
        log(a[2], float(a[3]) if len(a) > 3 else 10.0, float(a[4]) if len(a) > 4 else 60.0,
            a[5] if len(a) > 5 else "192.168.1.239")
    elif len(a) >= 3 and a[1] == "anal":
        anal(a[2])
    else:
        print(__doc__)
