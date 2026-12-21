# Firmware — dove sta, e quale gira

**Questa è l'unica casa del firmware.** Non esistono copie altrove: quelle che c'erano in
`Documents/Claude/RazorGauge/` sono state archiviate, perché tre copie dello stesso file con tre
contenuti diversi hanno già portato a leggere quella sbagliata per giorni.

| cartella | versione | board | stato |
|---|---|---|---|
| `master/` | **0.4.25-RB2** | ESP32 classico | **ATTIVO** — col calibro centesimale |
| `slave/` | **0.6.12** (scritto 21/12, NON caricato; sulla macchina 0.6.11) | ESP32 classico (DevKit V1 30p, RazorBoard) | **ATTIVO** — controllo motore + diagnostica Wi-Fi |
| `master_razorgauge/` | **1.0.22-alpha** (scritta 21/12, NON caricata; sulla macchina 1.0.21) | ESP32 classico | in uso sulla macchina — sostituisce il calibro col RazorGauge ottico, web UI rimossa |
| `gauge_esp32/` | — | ESP32 classico | **banco di collaudo** del RazorGauge: laser pulsato + CCD TSL1401, comandi seriali |
| `gauge_esp32s3/` | — | ESP32-S3 | lo stesso, per la scheda S3 precedente |
| `ccd_test/` | — | ESP32 classico | prova del **solo sensore** TSL1401, senza laser: integrazione regolabile in ms, profilo ASCII, test di linearità |
| `ccd_lcd/` | — | ESP-WROVER-KIT v4.1 | lo stesso sensore con **mappa dei pixel sul display** del kit: grafico, striscia e cascata dei frame, esposizione automatica |

I due `gauge_*` **non girano nel sistema finito**: sono firmware di banco, sugli stessi pin del
master, per provare la testa di misura (laser + CCD) prima di flashare il master vero. Si comandano
da seriale — `d` dark, `r` riferimento senza cavo, `m` misura, `p` profilo — e non parlano WebSocket.
Quando il RazorGauge entra in produzione è la **1.0.0** a leggere il sensore, non questi.

Si resta sulla linea **0.x-RB2 finché c'è il calibro**; si passa alla **1.0.0** quando si implementa il
laser. Le due non sono intercambiabili: la 1.0.0 non legge il calibro e non serve la pagina web.

**Perché 1.0.0 e non 0.6.0** (come si chiamava): il laser non è un passo avanti sulla linea col
calibro, è un **ramo diverso** — principio di misura diverso, hardware diverso. Numerate in fila,
`0.6.0` accanto a `0.4.22` diceva "più nuova quindi da usare", mentre quella che gira è la 0.4.22.
Così invece **0.x = era calibro, 1.x = era laser**, e la distanza fra i numeri dice che non sono la
stessa cosa. `-alpha` perché compila ma non è ancora stata provata sul banco.

## Compilare

L'`arduino-cli` è dentro l'IDE, non serve installarlo:

```
"C:\Users\Stefano\AppData\Local\Programs\Arduino IDE\resources\app\lib\backend\resources\arduino-cli.exe" compile --fqbn esp32:esp32:esp32 master/master.ino
"C:\Users\Stefano\AppData\Local\Programs\Arduino IDE\resources\app\lib\backend\resources\arduino-cli.exe" compile --fqbn esp32:esp32:esp32 master_razorgauge/master_razorgauge.ino
```

`gauge_esp32s3` vuole `--fqbn esp32:esp32:esp32s3`. Occupazione flash all'ultima verifica: master
85%, slave 26%, master_razorgauge 84%, gauge 23% e 25%.

Il firmware attivo del master è stato compilato per ESP32; per la scheda e la configurazione
correnti, il target del master è il classico ESP32. Anche lo slave attivo usa il classico ESP32.
Il master regola in retroazione la velocità di scansione; `SCAN_HZ = 1500` sullo slave è il valore
iniziale, non una frequenza fissa garantita durante tutta la scansione.

**master_razorgauge 1.0.5-alpha (4/12/2026)**: comando `scan_hz_fixed on` / `scan_hz_fixed off` (WebSocket o
Serial). Con `on` il master non manda più `SETHZ`: lo scan resta alla frequenza di partenza dello slave (1500 Hz).
Non è salvato: all'accensione la regolazione è attiva. Il messaggio `speed` ora porta anche `hz` (frequenza
chiesta), `fixed` e `sethz` (numero di SETHZ inviati dall'accensione), per verificare dai log se la regolazione
agisce. Serve alla prova sull'oscillazione di 3.2 s della velocità (STATO_PROGETTO, 04/12/2026).

**master_razorgauge 1.0.15-alpha (12/12/2026)** — **correzione dello sporco per posizione del bordo**. Per ogni bordo una
tabella (passo 0.25 px) impara durante lo scan lo scarto di e40 dalla mediana delle 20 misure precedenti e lo sottrae; una
media lenta della correzione viene tolta perche' il livello medio non cambi. Tabella azzerata a ogni `gauge_ref`, non salvata.
Comandi `gauge_corr on|off|reset|status` (accesa all'avvio). In /gauge: `e40` = valore usato, `e40raw` (senza correzione),
`e40corr`, `corr` (mm sottratti), `corrOn`, `corrBins` (passi pronti). Simulazione sugli scan D/E del 5/12:
`scheda_sensore/prove_2026-12-12/simula_correzione_online.py`. Compila (84%), NON ancora caricata ne' provata sul banco.

**master_razorgauge 1.0.16-alpha (18/12/2026)** — **blocco del master dopo ~3500 cm di scan**. I punti dello scan erano una
lista collegata con un `new` per punto (~39 byte di heap l'uno): con 3563 punti heap 55 KB e lo stack di rete non mandava piu'
le risposte grandi (/gauge 3.1 KB: intestazioni subito, corpo mai, loop fermo ~8 s a richiesta; handshake WebSocket nuovi
falliti; slave letto a rilento -> `motor OFFLINE`). Prova: `reset` -> heap 194 KB, loopMax 23 ms, /gauge in 0.02-0.1 s.
Ora array statico per cm (`SCAN_MAX_CM` 10000 = 100 m, diametro int16 in micron, 20 KB fissi, nessuna allocazione durante
lo scan, inserimento O(1)). Protocollo con l'app invariato. Compila (84%, globali 82.7 KB). Caricata il 18/12: heap
costante ~170 KB oltre 3550 cm.

**master_razorgauge 1.0.17-alpha (18/12/2026)** — **punti persi durante una caduta di rete**. Il punto di ogni cm era
registrato nel `loop()`, che resta fermo fino a decine di secondi se la rete cade (WebSockets aspetta 5 s per ogni invio a
un client morto). 18/12 12:18: Ethernet del PC caduta 4 s -> 132 cm persi. Ora la registrazione e' nel task `scanRec`
(core 1, priorita' 2, encoder ogni 2 ms, nessuna rete); il loop manda all'app i punti da una coda di 256. Coda piena: il
messaggio si perde, il punto resta in `/export` (contatore `ptWsLost` in /gauge). Mutex fra task e `reset`/`resetpos`.
App dal 18/12: alla riconnessione recupera da `/export` i cm mancanti (MANUALE, Connessione). Compila (84%), NON caricata.

**slave 0.6.12 (21/12/2026)** — **goto a frenata uniforme**. Stefano (prova con 0.6.11): rallenta avvicinandosi ma si
ferma di colpo sul target (fase 1 veloce fino a 4 cm, poi 400 Hz costanti e forceStop a 400 Hz). Ora un movimento
continuo con velocita' dalla distanza misurata dall'encoder: v = sqrt(2 x GOTOPOS_DECEL x passi mancanti), DECEL 600
passi/s^2 (frenata da 6600 Hz in ~45 cm, ~11 s), minimo 40 Hz, arresto quando l'encoder arriva sul target. Passi per
impulso misurati nel goto; passi mancanti contati dall'ultimo cambio dell'encoder. Sicurezze: stop se niente POS per
500 ms o encoder fermo 3 s. Simulazione (`strumenti/sim_goto_frenata.py`): arresto a 40-70 Hz (prima ~400), 1500 cm in
~195 s. Compila (83%), NON caricato. Master invariato (1.0.21).

**master_razorgauge 1.0.22-alpha (21/12/2026 sera)** — il **watchdog dell'encoder** (motore che gira ma encoder fermo
da 5 s -> STOP allo slave) ora lo dice anche all'app: `{"type":"watchdog","reason":"encoder","mode":"SCAN","cm":x.xx}`,
solo se l'ultimo STATUS dello slave non era STOP (una fermata normale non e' un allarme). Motivo: fermata del motore
durante lo scan del 21/12 sera senza causa visibile (prima solo `Serial.println`). App: riga nel Diagnostic Log e card
motore "STOP (watchdog)". Compila (85%), NON caricato. Il resto come 1.0.21.

**master_razorgauge 1.0.21-alpha (21/12/2026)** — **GOTO POS**. (1) Il bersaglio non viene piu' cercato fra i cm
salvati dello scan (dalla 1.0.16 l'indice del cm e' gia' la posizione dell'encoder): prima un bersaglio oltre la fine
dello scan si fermava all'ultimo cm salvato, e punti vecchi in memoria davano un bersaglio sbagliato. (2) Durante il goto
`{"type":"goto_pos","cm":x.xx,"target":y}` ogni 200 ms per il cursore dell'app; `final_cm` con 2 decimali; gia' sul
bersaglio -> `goto_status completed:true` subito (prima nessuna risposta). (3) `POS:` allo slave ogni 50 ms (era 100).
(4) Comando `setpos <cm>`: la posizione attuale (sotto il laser) diventa `<cm>`, dati invariati, rifiutato durante goto
e scan; risposta `{"type":"setpos","ok":...}`. (5) **Goto solo in avanti** (Stefano: il motore tira solo nel verso
dello scan, all'indietro la linea si allenta): bersaglio dietro la posizione -> rifiutato con
`goto_status ... "reason":"behind"`, il goto parte sempre in avanti. Compila (85%), caricata 21/12 (verificato /gauge).

**slave 0.6.11 (21/12/2026)** — goto: arresto a <= 1 impulso dal bersaglio (era 3 = ~1 mm; le prove del 25-27/11 si
fermavano a 1499.90-1499.97 su 1500). GOTOPOS solo in avanti: verso 'B' o bersaglio non davanti all'encoder ->
rifiutato (fermo, STATUS:STOP); il moto e' sempre SCAN_DIR_FWD. Compila (83%), caricato 21/12 (slaveFw 0.6.11 in /gauge). Da caricare insieme al master 1.0.21 (con POS ogni
100 ms il ritardo e' ~1.6 impulsi in creep).

**master_razorgauge 1.0.20-alpha (18/12/2026)** — **/export lento e bloccante**: 4075 punti (47 KB) in 16 s, loop del
master fermo per tutto l'invio (loopMaxAll 15919 ms). Ogni riga era un `sendContent` separato (un chunk HTTP e una
scrittura TCP a riga, delay(1) ogni 50). Ora righe in un buffer da 4 KB, inviate a blocchi. Formato del CSV invariato.
Compila (84%), caricata da Stefano 18/12 (velocita' di /export con uno scan lungo ancora da misurare).

**master_razorgauge 1.0.19-alpha (18/12/2026)** — **zeri nello scan** (file SA Med #5 del 18/12: 0 isolato a cm 3567 fra
0.796 e 0.767, zeri a fine linea). `gaugeReadSince` dava NAN -> punto a 0 se l'ultimo frame prima del cambio di cm non
vedeva la linea, anche con misure valide nel cm. Ora NAN solo se nel cm non c'e' nessuna misura valida, e quel cm NON
viene salvato (vuoto in /export, nessun messaggio all'app; contatore `ptNoLine` in /gauge). Nuovi campi /gauge `slaveFw`,
`slaveIp` dalla riga UARTDIAG dello slave (slave <= 0.6.9: `slaveFw` "<=0.6.9", IP presente). Buffer UART dallo slave
48 -> 128 caratteri. Compila (84%), caricata da Stefano 18/12 (verificato: slaveFw 0.6.10, slaveIp .229).

**slave 0.6.10 (18/12/2026)** — la riga UARTDIAG finisce con `:FW=<versione>` (letta dal master 1.0.19). Compila (83%),
caricato da Stefano 18/12.

**master_razorgauge 1.0.18-alpha (18/12/2026)** — **"Light changed" a sensore pulito inserendo la linea**. Misurato con linea
da 0.43 mm: minimo dell'ombra normalizzato 0.26-0.28 (soglia "nessun cavo" `G_SHADOW_MIN` 0.30), avviso al px 69 col 68.5% =
dentro l'ombra (bordi 63.7/70.6). Mentre la linea entra l'ombra puo' stare sopra 0.30: frame preso per gola vuota, ombra
scambiata per sporco. Ora il controllo dello sporco salta i frame con >= 5 px di fila sotto 0.6 attorno al minimo (sporco =
1-3 px). Limite: una macchia LARGA nuova (>= 5 px sotto il 60%) non darebbe piu' l'avviso. Soglia di misura invariata (linee
>= 0.5 mm). Compila (84%), NON caricata.

**slave 0.6.9 (18/12/2026)** — **SCAN nel verso sbagliato dopo l'avvolgimento veloce al contrario** (Stefano: FAST_O, stop,
SCAN -> gira al contrario). `startMotion()` salva in `fwd` il verso del movimento; FAST_O chiamava `startMotion(!fwd)` e
invertiva `fwd`, che SCAN e FAST_S usavano come verso dello scan (lo stesso dopo un GOTOPOS all'indietro). Ora costante
`SCAN_DIR_FWD`: SCAN e FAST_S sempre in quel verso, FAST_O sempre nell'altro, da comando UART e da pulsante. Compila (83%),
NON caricata.

**master_razorgauge 1.0.14-alpha (8/12/2026)** — **heartbeat WebSocket** (ping ogni 5 s, pong entro 3 s, 2 mancati ->
client staccato). Prima un client morto bloccava ogni broadcast per 5 s (WebSockets 2.7.2, WEBSOCKETS_TCP_TIMEOUT, nessuna
disconnessione): loop una passata ogni ~10 s, /gauge in 10-20 s, slave letto di rado -> `motor OFFLINE`. In /gauge nuovi campi:
`wsClients` (client collegati), `wsDrops` (disconnessioni dall'accensione), `heap`/`heapMin` (byte liberi, ora / minimo),
`loopMax` (ms, passata piu' lunga negli ultimi 10 s; normale < 100), `loopMaxAll` (dall'accensione), `uptime` (s). Passate
> 2 s scritte anche sulla seriale (`[LOOP]`). Compila 84%. Da caricare.

**master_razorgauge 1.0.13-alpha (5/12/2026)** — soglia dell'avviso sul riferimento **50% -> 30%** (zona dei bordi px 32-110).
Scan D: lo sporco ai px 62-64 calava del 36%, sotto la vecchia soglia, ma il bordo che ci cadeva sopra era 10-30 volte piu'
rumoroso (tratto 0.9 mm 13-20 um cm-cm); tolto con la pulizia, scan E 6-7 um. Riferimento pulito: 20%. Compila. Da caricare.

**master_razorgauge 1.0.12-alpha (5/12/2026)** — il controllo dello sporco sul riferimento gira anche **all'accensione**, sul
riferimento salvato (prima solo a `gauge_ref`: dopo un riavvio `refDirt` era 0 e la card diceva OK senza aver guardato).
Funzione unica `gRefDirtCheck()`. Compila (84%). Da caricare dall'IDE.

**master_razorgauge 1.0.11-alpha (5/12/2026)** — l'avviso "sensore sporco" guarda **solo la zona dei bordi dell'ombra**,
px 32..110 (Stefano: inutile avvisare per pixel che non toccano la misura). Bordi negli scan continui del 5/12 fra px 42.7
e 99.8 (percentili 0.5-99.5, anche con la linea spostata di lato e in pressione) + 10 px di margine. Motivo: dopo il
caricamento della linea l'estremo px 0-4 e' diventato scuro (-70%), la pulizia non lo toglie e la misura non ne risente.
Sul riferimento attuale: zona 36% px 64 (sotto 50%) -> OK; lo sporco del mattino (px 44, 51, 88) resta dentro la zona.
`FIRMWARE_DATE` aggiornata a 2026-12-05 (era ferma a 2026-10-10). Compila (84%). Da caricare dall'IDE.

**master_razorgauge 1.0.10-alpha (5/12/2026)** — **avviso "sensore sporco"**, su tutti i pixel 2..125 (agli estremi del
chip i vicini solo dal lato disponibile). Indice = calo stretto massimo: 1 - s[i] / mediana(vicini a 3..7 px per lato).
(1) A gola vuota ("nessun cavo") sul profilo normalizzato: oltre 25% per 50 letture di fila -> `dirty`, rientra sotto 15% per
50 letture (dati 5/12: sporco 54-70%, sportello aperto/chiuso 13%, riferimento vecchio 31%). (2) A ogni `gauge_ref` sul
riferimento grezzo (rif - buio): oltre 50% -> `refDirty` (chip pulito 17-41%, sporco 56-74%), anche nel messaggio del ref
("calo stretto max N% px P"). Il gauge_ref azzera lo stato `dirty`. Ai client WebSocket va
`{"type":"sensor","dirty","px","dip","refDirty","refPx","refDip"}` alla connessione e a ogni cambio; /gauge ha `dirt`,
`dirtPx`, `dirty`, `refDirt`, `refDirtPx` (buffer 480 -> 600). L'app lo mostra nella card **Sensor**. Compila (84%). Da
caricare dall'IDE.

**master_razorgauge 1.0.9-alpha (5/12/2026)** — **bordi al 40% sul segnale diviso per il riferimento** (`gNorm` =
(acc - buio) / (rif - buio)) invece che sul segnale grezzo. Il disegno fisso della luce sul chip (forma del fascio, sporco sul
vetro) spostava i bordi secondo dove cadeva l'ombra: spina 1.57 spostata di lato, prima della pulizia del chip 1.528-1.59.
Dopo pulizia + gauge_ref, spina tolta e rimessa 7 volte: escursione fra posizioni 15 um col metodo grezzo, 8.7 um col
normalizzato (calcolo offline sugli stessi dati). **Serve un `gauge_ref` fresco**, fatto a gola vuota con lo sportello nello
stato in cui si misura: con un riferimento vecchio il normalizzato non migliora. `gauge_method edgeraw` torna al metodo
1.0.6-1.0.8 (per confronto); `gauge_method edge` = normalizzato (default); il campo `method` di /gauge lo riporta. Buffer
del JSON /gauge 420 -> 480 caratteri. Compila (84%). Da caricare dall'IDE.

**master_razorgauge 1.0.8-alpha (4/12/2026)** — **lo zero si fa sull'asse della ruota encoder**, non piu' sotto il laser
(il sensore e' dietro e poco visibile). Reset/resetpos/accensione mettono l'encoder a 0 (`ZERO_ENCODER`); la posizione
resta encoder/PPC - 2.8, quindi alla partenza vale -2.8, i primi 2.8 cm non si registrano e il cm 0 e' il segno della
ruota quando arriva al laser. Goto invariato (stessa formula). Prova del nastro a 2 m del 4/12 (zero a occhio sotto il
laser): centro a ~201.1 cm.

**master_razorgauge 1.0.7-alpha (4/12/2026)** — in modo "edge" (default) i controlli del vecchio metodo dell'area
("energia laser anomala" = k fuori 0.5-1.5, "troppo pochi pixel illuminati", "area nulla") non invalidano piu' la misura:
i bordi al 40% si calcolano per primi, il motivo resta solo annotato in `why`; il centro viene dai bordi.
Causa: scan 7, cm 583 uscito a 0 perche' una misura scartata svuotava il buffer. Restano bloccanti "nessun cavo",
"ombra al bordo del sensore", "bordi non trovati". In modo "area" tutto come prima.

**master_razorgauge 1.0.6-alpha (4/12/2026)** — nuovo metodo di misura (dalle prove degli scan del 4/12):
- ogni frame è controllato da solo: energia = somma dei pixel meno il buio; si scartano i frame lontani più dell'8%
  dalla mediana degli 8 (il laser ha un secondo stato, +24% di energia e fascio di forma diversa);
- diametro = distanza fra i bordi al 40% fra il fondo dell'ombra e la luce locale accanto a ciascun bordo, sul
  segnale meno il buio, **senza riferimento e senza calibrazione** (`gauge_method edge`, default all'accensione);
  `gauge_method area` torna al metodo dell'area con riferimento e calibrazione degli aghi;
- valore di ogni cm = mediana delle misure fatte dentro quel cm (prima: ultime 7 misure, ~1.5 cm, in ritardo);
  il messaggio `{"cm"}` porta anche `n` (misure usate);
- diametro a **3 decimali** nel WebSocket, nella lista dei punti e nel CSV (l'app legge i numeri come double);
- `/gauge` porta anche `e40`, `xl`, `xr` (bordi in pixel), `used`/`rej` (frame usati/scartati), `method`.
Il riferimento (`gauge_ref`) serve ancora per trovare l'ombra e per il metodo dell'area.

## Diagnostica UART master-slave

Dopo aver caricato il master aggiornato, aprire `http://<IP-del-master>/motor_diag` per leggere i
contatori UART senza collegare un monitor seriale:

- `txLines`: righe trasmesse dal master;
- `wsCommands` / `lastWsCommand`: comandi WebSocket ricevuti dal browser/app;
- `wsControlCommands` / `lastWsControl`: comandi WebSocket, esclusi `getparams` e `motor status`;
- `txQueued` / `lastTx` / `lastTxAgeMs`: comandi UART messi in coda, ultimo comando trasmesso
  e sua età;
- `controlQueued` / `lastControlQueued` e `controlTxLines` / `lastControlTx` /
  `lastControlTxAgeMs`: conteggi e ultimo comando non periodico messo in coda e trasmesso;
- `rxBytes` / `rxLines`: byte e righe ricevuti dal master;
- `statusLines`: righe `STATUS:<MODE>:<DIR>` riconosciute;
- `slaveRxBytes` / `slaveRxLines` / `slaveRxCommands`: contatori cumulativi dei byte, righe e
  comandi ricevuti dallo slave dall'accensione;
- `slaveLastControl`: ultimo comando di controllo ricevuto dallo slave (esclude poll, POS e SETHZ);
- `slaveIp`: IP Wi-Fi dello slave segnalato sulla UART;
- `lastStatusAgeMs`: millisecondi dall'ultimo stato riconosciuto (`-1` se nessuno è mai arrivato);
- `watchdogArmed` / `watchdogStopSent`: se il watchdog encoder è attivo e se ha già inviato STOP;
- `mode` e `txPending`: stato corrente e presenza di un comando in coda.

Premere **Aggiorna Stato** nella pagina web o **Status** nell'app e ricaricare l'endpoint: `lastWsCommand`
conferma la ricezione dal browser, `lastTx` mostra il comando UART effettivamente trasmesso,
`rxBytes` mostra se lo slave risponde e `statusLines` indica se la risposta viene riconosciuta.

Il watchdog encoder del master si arma all'avvio di `SCAN`/`FAST` (o quando riceve uno stato attivo),
non al primo campione encoder dopo il boot. Se il motore è comandato ma l'encoder non si muove per
5 secondi, invia `STOP`; durante l'inattività non invia più stop spurii.

### Diagnostica Wi-Fi e UART sullo slave 0.6.8

Lo slave si collega alla stessa rete del master tramite WiFiManager. Al primo avvio, se non ha
credenziali salvate, crea l'AP `RazorGauge_Slave_Setup` (password `12345678`): collegarsi con
telefono/PC, selezionare la rete condivisa nel captive portal e attendere il riavvio della pagina.
Il motore continua a funzionare anche se il Wi-Fi non viene configurato; il portale iniziale può
però ritardare l'avvio del loop finché non si completa la configurazione o scade il timeout.

Aprire `http://<IP-slave>/diag` per leggere firmware, modalità, direzione e contatori UART. L'IP è
anche riportato come `slaveIp` da `http://<IP-master>/motor_diag`. In risposta a `STATUS?`, lo slave
invia inoltre `STATUS:<MODE>:<DIR>` e una riga `UARTDIAG` con contatori cumulativi e l'ultimo comando
di controllo ricevuto.

Per provare il pin RX2/GPIO16 indipendentemente dalla RazorBoard: spegnere tutto, rimuovere lo slave
dalla scheda e alimentarlo solo via USB. Aprire `http://<IP-slave>/rx_test`. Il test ferma il motore,
disabilita la lettura dei pulsanti fino al riavvio (GPIO34 non ha pull-up interna e fuori dalla
scheda può flottare), scollega temporaneamente RX dalla UART, attiva il pull-up interno e restituisce
il livello letto, poi ripristina la UART. `result: HIGH` indica che il pin RX sale alto quando il
master è isolato; `LOW` indica che il pin resta basso anche senza la RazorBoard. Firmware slave build
timestamp: `2026-10-20 22:10:02 +02:00`.

## Lo slave non è un riordino

La 0.5.1 era per **ESP32-S3**. Sul classico i **GPIO 6-11 sono cablati alla flash**, quindi i pin
di allora — ENA su 6, pulsanti su 10 e 11 — non possono funzionare. La 0.6.1 è il porting, non una
pulizia: non tornare indietro.

## Il banco sta altrove

Meccanica, scheda, ottica e CAD sono **in questo stesso repo** — `cad/`, `scheda/`,
`integrazione_profiler/` — e **`STATO_PROGETTO.md` è la fonte autorevole** per come è fatto il banco — leggerlo prima di
ragionare su encoder, calibro o geometria. Due decisioni già prese che da qui non si deducono:

- **contatto tangente con rullo di contrasto → nessuna correzione della lunghezza in base al
  diametro.** L'accumulatore `actualPositionCm` e il commento su `C_eff = 20 - π·d/10` ancora nel
  master sono i resti morti di un approccio che qui non si applica
- **il calibro legge ~7-8% in meno del reale** (il PVC si deforma sotto la molla), e nulla lo
  compensa: l'offset nel firmware è additivo, non un guadagno
