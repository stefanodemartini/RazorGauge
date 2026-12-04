# Come misura oggi RazorGauge (master 1.0.4-alpha) — descrizione per il ragionamento del 4/12/2026

Fonte: `master_razorgauge/master_razorgauge.ino` (righe citate), numeri dai log degli scan del 4/12
(`scheda_sensore/prove_2026-12-04/`). Dove scrivo IPOTESI non è verificato.

## 1. Il percorso della linea (dai disegni)
Entra dal lato ruota: ruota encoder Ø63.66 (20 cm/giro) premuta da un rullo Ø16 a molla → guida a J (gola 3.0 mm)
→ fascio laser, chip TSL1401CL 2.5 mm sotto la linea → guida a J → rullo inferiore Ø16 + spintore Ø16.
Il chip vede la linea 28 mm dopo il punto di contatto dell'encoder (`MEAS_OFFSET_CM 2.8`, riga 46).
Di lato la linea è tenuta solo dalle guide a J: gioco 1.7–1.9 mm con linee 1.1–1.3.

## 2. Un frame (una "fotografia" dell'ombra)
`gCapture` (righe 345–363):
1. scarico veloce del chip, che azzera i pixel e fa partire l'integrazione;
2. impulso laser di **97 µs**, a interruzioni bloccate. In 97 µs la linea a 2 cm/s avanza di 2 µm, quindi è "congelata";
3. lettura dei 128 pixel (63.5 µm l'uno, campo 8.13 mm): per ogni pixel 5 µs di assestamento + 2 letture ADC mediate, in mV.

Una linea da 1.2 mm fa un'ombra di circa 19 pixel.

## 3. Una misura = media di 8 frame
`gaugeMeasureRaw` (righe 388–439), task dedicato sul core 0:
- 8 frame mediati pixel per pixel. Il task fa **9.4 misure/s** (106 ms l'una), quindi una misura copre ~2 mm di linea;
- **normalizzazione col riferimento**: norm = (frame − buio) / (riferimento − buio), pixel per pixel. Il riferimento è
  quello preso a gola vuota con `gauge_ref`;
- ombra: pixel più scuro; se norm ≤ 0.3 c'è un cavo; i bordi sono dove norm risale a 0.5; finestra = bordi ± 8 pixel;
- **k** = media della luce fuori finestra (deve valere 1); tutto viene diviso per k (corregge l'energia dell'impulso);
- **flat** = scarto rms della luce fuori finestra dopo la correzione: dice quanto il riferimento vale ancora;
- **diametro = area dell'ombra** = Σ(1 − norm) nella finestra × 0.0635 mm;
- centro = baricentro dell'ombra; "edge" = distanza fra i bordi al 50% (solo controllo).

## 4. Il buffer
Le ultime **7 misure** riuscite (righe 590–600); una misura fallita svuota il buffer.

## 5. Il valore di ogni cm
In `loop()` (righe 1272–1295):
- cm corrente = floor(impulsi encoder / 30.02 − 2.8);
- **quando cambia il cm**: mediana delle 7 misure del buffer → × calA 1.1147 + calB −0.0651 (calibrazione degli aghi)
  → **arrotondata a 0.01 mm** → inviata (`{"cm":…,"diameter":…}`).

Conseguenze:
- a 2 cm/s ci sono ~4.7 misure per cm; le 7 del buffer coprono gli ultimi **~0.74 s = ~1.5 cm**;
- il valore del cm N è la mediana del tratto da N−1.5 a N: **due cm vicini condividono ~5 misure su 7** (non sono
  indipendenti) e il valore è **in ritardo di ~0.7 cm** sulla posizione dichiarata;
- l'arrotondamento a 0.01 aggiunge fino a ±5 µm.

## 6. La velocità
`calculateSpeed` (righe 1211–1231), **ogni secondo**:
- velocità = impulsi dell'ultimo secondo / 30.02 (l'intervallo reale è 1.000 s ± 0.01, verificato dai log);
- se sta scannando: nuova frequenza del motore = frequenza attuale × (2.0 / velocità misurata), correzione **intera**
  in un colpo solo, inviata allo slave (`SETHZ`).

Misurato nei due scan: velocità media 2.02 cm/s, **oscillazione ±0.13 cm/s (6.5%) con periodo 3.20 s**, uguale in
tutti e due gli scan.

## 7. Cosa abbiamo misurato oggi contro questo schema
| fatto | numeri |
|---|---|
| il livello del metodo "area + riferimento" non si ripete fra due scan | +103 µm di media, fino a +201 |
| bordi al 40% senza riferimento (calcolati sul PC dagli stessi frame) si ripetono | +6 µm di media, dev.std 21 |
| la luce (flat) cambia stato da sola durante lo scan | 12.5% ↔ 18.7% |
| il diametro letto dipende da dove cade l'ombra sul chip | fino a 100–150 µm su 0.3 mm |
| la linea oscilla di lato | periodo 6.2–6.6 cm = **3.0–3.3 s**, ±25–50 µm, non negli stessi cm nei due scan |
| la velocità oscilla | periodo **3.20 s**, ±6.5% |

IPOTESI (da verificare): la regolazione della velocità, che corregge tutto in un colpo ogni secondo su una misura
vecchia di un secondo, fa oscillare il motore con periodo ~3 s; le variazioni di tiro fanno serpeggiare la linea
nella gola da 3 mm; lo spostamento dell'ombra sul chip, attraverso il punto precedente, diventa errore di diametro.

## 8. Punti deboli dello schema attuale
1. Dipende da un riferimento che invecchia e cambia stato (punto 7, prime righe).
2. La calibrazione (pendenza 1.11) corregge un difetto del metodo dell'area, di causa non nota.
3. Il valore del cm è in ritardo di ~0.7 cm e mescola 1.5 cm di linea.
4. La regolazione della velocità ha un'oscillazione propria.
5. 2 decimali.

## 9. Prova proposta (modifica minima del firmware)
Un comando per **disattivare la regolazione della velocità** (frequenza fissa durante lo scan) e uno scan con il logger.
- Se spariscono insieme l'oscillazione di 3.2 s della velocità e quella laterale → è la regolazione.
- Se la velocità resta ferma ma la linea oscilla ancora → la causa è altrove (bobine, rulli).
Questa prova distingue più chiaramente che cambiare solo la velocità.
