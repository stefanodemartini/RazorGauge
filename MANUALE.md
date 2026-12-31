# RazorGauge — Manuale Utente

**Versione**: corrente (giugno 2026)
**Piattaforma**: Windows 10/11 (x64), .NET 8

---

## Avvio

Aprire `RazorGauge.exe` oppure fare doppio-clic su un file `.flp` per aprire direttamente un progetto.

La scheda vuota mostra la **pagina iniziale** con tre scelte: **🔬 ANALYSIS** (linea esistente),
**📐 PROJECT** (progetto RazorBlade) o **🧩 PROTOTYPE** (linea costruita con pezzi di linee esistenti, dal 31/12/2026). Le prime
due decidono il tipo della scheda; il prototipo si apre nella sua finestra (§13) e la scheda resta vuota. Dal 28/12/2026 l'app parte **sempre** da qui: se il RazorGauge ha ancora uno scan in
memoria non lo apre da sola, ma mostra sotto le scelte **↻ Last scan in the gauge (N points)**, per recuperare uno scan
non salvato. Lo stesso pulsante c'è nella toolbar di un'analisi vuota. Premendo **SCAN** da zero con uno scan ancora in memoria
l'app chiede se cancellarlo (Yes), vederlo (No) o fermarsi. Se l'app viene riaperta mentre il RazorGauge sta scansionando,
lo scan in corso si apre da solo, compresi i cm già misurati.

## Analisi e Progetto: due tipi di scheda (23/12/2026)

Decisione di Stefano: la fase di **analisi di una linea esistente** (da copiare, o RazorBlade da verificare dopo la
produzione) e la fase di **progetto** non si devono confondere. L'interruttore **Design Mode non c'è più**: ogni
scheda è di un tipo solo e non cambia.

| | 🔬 **ANALYSIS** — linea esistente | 📐 **PROJECT** — linea RazorBlade |
|---|---|---|
| Colore | azzurro (badge in alto a destra, bordo dell'intestazione, linguetta) | arancio |
| Serve a | scansionare, pesare, leggere densità e affondamento teorico | disegnare profilo, materiali, ugelli, compensazione, foglio PDF |
| Strumenti | SCAN/STOP/FAST/GOTO, Gauge ▾, Reset Position, pannello **Existing Line** con **Use this line ▾** | Draw Segments, nodi, segmenti, ugelli, zone, **Reference ▾**, **Generate ▾** |
| **Save** | nell'**archivio delle linee** (mai un file .flp) | file **.flp** (Save As per una copia) |
| La scansione | è la linea analizzata | è la **linea di riferimento**: copia in sola lettura di una linea dell'archivio, contorno magenta |
| Ponte | **Use this line ▾ → 📐 New project from this line…** → nuova scheda progetto con questa linea come riferimento | **Reference ▾**: scegli dall'archivio, traccia i taper, copia la densità |

- **New ▾** chiede quale dei due (o un nuovo prototipo, che si apre nella finestra Prototype). Se la scheda contiene già l'altro tipo, il nuovo si apre in un'altra scheda.
- **Open** apre un .flp. Un file con nodi di progetto si apre come **progetto**. Un vecchio file con **solo la
  scansione** si apre come **analisi**: Save la mette nell'archivio, il file non viene toccato. Se la scheda
  contiene l'altro tipo, il file si apre in un'altra scheda.
- **Vecchi progetti con scansione e nodi**: si aprono come progetto, la scansione diventa la linea di riferimento.
  Se quella scansione è già nell'archivio (stessi punti), il progetto si collega da solo. Se non c'è, in
  **Reference ▾** compare **🗄 Put it in the Line Archive…**.
- **Si scansiona solo in un'analisi.** Una scheda progetto non si collega al RazorGauge. Una nuova analisi si
  collega da sola, se nessun'altra scheda lo tiene.
- **Verifica dopo la produzione** = un'analisi della linea prodotta. **Compare ▾** sovrappone il
  progetto per il confronto, senza cercare il file se l'analisi è collegata (§12).
- Un'analisi con modifiche non archiviate chiede sempre prima di chiudere o scartare, anche se si chiama
  "Untitled".
- Dove più avanti il manuale dice "Design Mode" si intende la **scheda progetto**. "Modalità SCAN" e
  "vista Scan" sono la **scheda analisi**.

---

## Interfaccia Principale

```
┌─────────────────────────────────────────────────────────────────┐
│ RazorGauge — [NomeProgetto]      [🔬 ANALYSIS | 📐 PROJECT] │
├─────────┬───────────────────────────────────────────────────────┤
│         │                                                         │
│ Pannello│              GRAFICO PRINCIPALE (ScottPlot)            │
│ Sinistra│                                                         │
│         │                                                         │
├─────────┴───────────────────────────────────────────────────────┤
│              GRAFICO ANALISI MASSA (solo Design)                 │
├─────────────────────────────────────────────────────────────────┤
│ Status Bar: info contestuali                        AFTMA badge │
└─────────────────────────────────────────────────────────────────┘
```

### Pannello sinistro (Design Mode)
- **Project**: gestione file, nomi, info
- **Design Tools**: disegno nodi, reverse, undo, clear
- **Nodes DataGrid**: tabella editabile dei nodi
- **Nozzles**: 4 ugelli (M1–M4) con colore e densità
- **Nozzle Zones**: assegnazione zone colore
- **Segments DataGrid**: tabella segmenti calcolata automaticamente
- **Sinking Tools**: fisica acqua, compensazione

---

## 1. Gestione Progetti

### Creare un nuovo progetto
1. **New ▾ → New project**, oppure **📐 New project** nella pagina iniziale
2. Inserire un nome nel dialogo
3. Il progetto parte vuoto

### Aprire un progetto
- **Open** → selezionare un file `.flp` o `.flproto`
- **Recent ▾** → lista dei file recenti
- **Doppio-clic** su un file `.flp` o `.flproto` da Esplora File (`.flproto` dal 31/12/2026)

### Salvare
- **Save** (`Ctrl+S`, attivo dal 31/12/2026): salva sul file corrente; in un'analisi salva nel Line Archive. Vale anche per un valore
  che si sta ancora scrivendo (es. la densità)
- **Save As**: sceglie un nuovo percorso; adotta il nome del file come nome del progetto
- Al salvataggio con serie importate attive, viene chiesto se includerle nel file

### Chiudere
- Con la **✕** della scheda, `Ctrl+W` o il tasto centrale. Il pulsante **Close** non c'è più (31/12/2026): lasciava una scheda vuota.
  Chiudendo l'ultima scheda si chiude la finestra
- L'app avvisa se ci sono modifiche non salvate (Yes = salva, No = scarta, Cancel = annulla)

> **Bug corretto (2026-09-09)**: dopo Close, la tabella segmenti mostrava ancora le righe del
> progetto appena chiuso. La tabella è collegata a `DisplaySegments` (una vista separata da
> `ProjectSegments`, usata per raggruppare le zone materiale di uno snapshot IsoSink — vedi
> `RefreshDisplaySegments`), e `ClearProjectState()` svuotava solo `ProjectSegments`, mai
> `DisplaySegments`. Corretto aggiungendo `DisplaySegments.Clear()` a `ClearProjectState()`
> (`Views/MainWindow.xaml.cs`).

### Schede: più file aperti, anche affiancati (dal 16/11/2026)
Sopra l'app c'è una barra di schede come quella di Chrome. Ogni scheda è un progetto completo e
indipendente: ha la sua tabella, il suo grafico, i suoi ugelli e il suo stato salvato o non salvato.
- **+** (`Ctrl+T`) apre una scheda vuota. Lì New, Open e Recent funzionano come prima. In una scheda
  già occupata, Open sostituisce il progetto di quella scheda, come prima.
- **Cambiare scheda**: clic sulla scheda, oppure `Ctrl+Tab` / `Ctrl+Shift+Tab`.
- **Chiudere una scheda**: **×**, clic con la rotella oppure `Ctrl+W`. Se ci sono modifiche non salvate,
  esce la stessa domanda di sempre. Chiudendo l'ultima scheda si chiude la finestra.
- **Riordinare**: trascinare la scheda lungo la barra.
- **Affiancare**: pulsante **◫ Side by side** in alto a destra, oppure trascinare una scheda sulla
  metà destra dell'area di lavoro. Le schede mostrate sono due, una per lato, e la riga centrale si
  trascina per cambiare le larghezze. Un clic su una scheda la mette nel lato attivo, cioè quello
  con la scheda evidenziata in azzurro e l'ultimo cliccato. **▭ Single view** torna a una vista sola.
  Quando il lato è stretto, il titolo "RazorGauge" e il nome del progetto spariscono
  dall'intestazione, perché li mostra già la scheda, e così i pulsanti New/Open/Save restano visibili.
- **Finestra separata**, per esempio per un secondo monitor: trascinare la scheda fuori dalla
  finestra, oppure tasto destro → *Move to new window*. Trascinandola sulla barra di un'altra
  finestra, la scheda entra in quella.
- Il titolo della finestra è quello della scheda attiva.
- **Gauge**: si collega solo la prima scheda aperta, all'avvio. Le altre non aprono una seconda
  connessione: Connect in un'altra scheda viene rifiutato finché la connessione è aperta altrove.
  Chiudendo la scheda collegata, la connessione si chiude e Connect funziona da un'altra scheda.
- Le impostazioni (Settings) sono in comune a tutte le schede.
- Lo stesso file aperto in due schede non viene segnalato: chi salva per ultimo sovrascrive.

Tecnica: `MainWindow` ora è il pannello di un progetto (UserControl), la finestra è `ShellWindow`.
La logica di `MainWindow` non è cambiata. Le aggiunte per le schede sono in `MainWindow.Tabs.cs`.

---

## 2. Modalità SCAN (acquisizione hardware)

Si lavora in una scheda **🔬 ANALYSIS** (New ▾ → New analysis, oppure "Scan a line" nella pagina iniziale). Ci sono
i pannelli di connessione e i controlli del motore.

### Connessione all'ESP32
1. Aprire **Settings** (ingranaggio) e verificare IP e porte:
   - Host: `192.168.1.50` (default)
   - WebSocket Port: `81`
   - HTTP Port: `80`
2. Premere **Connect** — il LED diventa verde e il pulsante diventa **Disconnect**. Se il RazorGauge non risponde l'app riprova da sola e
   il pulsante diventa **Stop trying**
3. Se **AutoConnect** è attivo nelle impostazioni, la connessione parte automaticamente all'avvio
4. **Riconnessione durante uno scan** (dal 18/12/2026, con master 1.0.17): il master continua a registrare ogni cm anche
   se la rete cade. Quando l'app si riconnette legge `/export` e aggiunge solo i cm che le mancano, in ordine. Lo fa
   solo se è lo stesso scan: sui cm in comune almeno il 90% dei diametri deve coincidere entro 0.002 mm (minimo 20 cm in
   comune). Altrimenti non tocca nulla. Il log dice quanti cm ha recuperato e da dove a dove.

### Avviare uno Scan
1. Premere **SCAN** — invia `motor scan` + `scan_on`
2. Il motore trasporta la linea attraverso il sensore laser
3. I punti appaiono in tempo reale sul grafico
4. Premere **STOP** per fermare il motore e disabilitare la ricezione

### Controlli Motore

| Pulsante | Comando inviato | Effetto |
|---|---|---|
| SCAN | `motor scan` + `scan_on` | Avvia scan completo |
| STOP | `motor stop` + `scan_off` | Ferma tutto |
| Fast → | `motor fast_s` | Avanzamento rapido stessa direzione |
| Fast ← | `motor fast_o` | Avanzamento rapido direzione opposta |
| GOTO | (`resetpos` / `setpos X`) + `goto X.XX` | Porta il punto X cm della linea sotto il laser (vedi GOTO POS) |
| Gauge ▾ → Ask the motor status | `motor status` | Legge stato motore dal firmware |
| Gauge ▾ → RX ON / RX OFF | `scan_on` / `scan_off` | Solo registrazione, senza motore (linea tirata a mano) |

**Fermata automatica (watchdog).** Se il motore gira ma l'encoder non conta per 5 s (linea che slitta sulla ruota,
impuntata o finita) il master ferma il motore. Dal master 1.0.22 l'app lo scrive nel Diagnostic Log ("MOTOR STOPPED BY THE
MASTER: encoder still for 5 s ... at X cm") e la card del motore mostra "STOP (watchdog)". Con master precedenti la causa
usciva solo sulla seriale USB del master.

#### GOTO POS (21/12/2026)

Serve a portare un punto preciso della coda di topo **sull'asse della ruota encoder**. Uso tipico: aprire il file
con lo scan, mettere il punto di partenza della linea sull'asse della ruota (= 0, partenza "zero"), scegliere il
punto (anche col tasto destro sul grafico): il motore avvolge e si ferma con quel punto sull'asse della ruota, mentre
il cursore nel grafico mostra la posizione corrente.

**Riferimento (verificato nel firmware e su un file, 21/12):** la X dello scan e' la distanza dal segno 0 che era
sull'asse della ruota al Reset Position (master 1.0.8+: encoder 0 = asse della ruota; il cm N viene salvato quando il
punto N arriva sotto il laser, 2.80 cm dopo la ruota, con la mediana delle misure del tratto N-1..N). Quindi X dello
scan = posizione sull'asse della ruota usata dal GOTO e dal cursore. Il firmware lavora sul punto sotto il laser:
l'app converte (+ `MEAS_OFFSET_CM`, letto da `/encoder` come ticks/ppc - cm, 2.80 cm). Target minimo 2.80 cm.

- **GOTO** apre un dialogo con la posizione attuale (letta da `/encoder`) e tre partenze:
  - **here**: dalla posizione che l'encoder legge adesso;
  - **zero**: Reset Position (punto di partenza della linea sull'asse della ruota, come prima di uno scan);
  - **known point**: "sull'asse della ruota la linea e' a ___ cm" -> comando `setpos` (master 1.0.21 o successivo; con un
    firmware piu' vecchio l'app vede che la posizione non e' cambiata e annulla il GOTO).
  Poi il **target** in cm (due decimali).
- **Solo in avanti.** Il motore tira la linea solo nel verso dello scan: girando al contrario la allenta e non la
  riporta indietro (servirebbe un motore di trazione dall'altra parte). Un target dietro la partenza e' rifiutato
  dall'app, dal master 1.0.21 (`reason:"behind"`) e dallo slave 0.6.11. Per tornare indietro: riportare la linea a
  mano, poi partenza **zero** (segno 0 sull'asse della ruota) o **known point**. Se l'arrivo supera il target di piu'
  di 0.5 cm lo stato e' "Target passed by X cm — bring the line back by hand".
- **Tasto destro sul grafico -> "Go to here (GOTO)..."**: stesso dialogo col target gia' messo nel punto cliccato
  (non in modalita' disegno nodi, dove il tasto destro toglie un nodo).
- Il motore parte e si ferma sull'encoder. Slave 0.6.12: frenata uniforme, la velocita' scende in modo continuo con la
  distanza che manca (circa gli ultimi 45 cm) e arriva quasi a zero sul bersaglio, dove si ferma senza strappo.
  (0.6.11: avvicinamento a velocita' fissa e arresto di colpo.)
- **Cursore nel grafico**: linea verticale magenta nel punto della linea che sta sull'asse della ruota, con etichetta "1234.56 cm (target
  1500.00)"; il target e' una linea arancione tratteggiata. Si muove durante il GOTO (ogni 200 ms col master 1.0.21,
  a cm interi coi firmware precedenti) e sparisce quando il GOTO finisce (posizione finale nello stato GoTo e nel log).
- A fine movimento: stato **✔ Target reached: 1499.98 cm** (entro 0.5 cm dal bersaglio) o **Movement
  stopped at ...**; nel log posizione finale, bersaglio e scarto con due decimali.

### Calibrazione
Si fa con la spina, nella **finestra Sensor** (§6). Set Zero, Set Offset, Reset Offset e Read Raw erano del vecchio calibro e non ci sono
più (31/12/2026). Il master però sottrae ancora dal diametro un eventuale **offset** rimasto in memoria: in quel caso compare una card
rossa **⚠ Offset**, e un clic lo azzera (chiede conferma). Se non si vede, l'offset è zero.

### Smoothing

In **View ▾** (scheda analisi), con spessore e opacità della linea.

- **EMA smoothing**: abilita/disabilita il filtro Exponential Moving Average (solo visualizzazione: i dati salvati non cambiano). **OFF all'avvio** (dal 9/12/2026); la scelta non viene ricordata tra una sessione e l'altra
- **Alpha slider**: `0.00` = nessun filtro (raw), `1.00` = massimo livellamento; default `0.10`

### Esportare i Dati Scan
Dal 28/12/2026 tutte le esportazioni stanno in un solo pulsante, **⬇ Export ▾**, in alto accanto a Save:
- in un'**analisi**: PDF (scheda dell'analisi), CSV (punti cm, mm), PNG (grafico);
- in un **progetto**: PDF (foglio di progetto), CSV dei segmenti, CSV dello scan di riferimento se c'è, PNG (grafico).

Le voci non ancora disponibili sono in grigio e dicono cosa manca (es. la densità per il PDF dell'analisi).

### Azzerare: posizione e scansione
**Reset Position** è un pulsante; quello che cancella una scansione sta in **Gauge ▾** (31/12/2026):

| Comando | Master | App | Conferma |
|---|---|---|---|
| **Gauge ▾ → Clear the scan here** (era *Clear Scan*) | niente (posizione e dati del master restano) | cancella la scansione, il design resta | sì |
| **Reset Position** | `resetpos`: posizione a 0, dati intatti | niente | no |
| **Gauge ▾ → Clear the scan here and in the gauge** (era *Reset All*; serve il collegamento) | `reset`: posizione a 0 **e** dati del master cancellati | cancella la scansione, il design resta | sì |

Se il comando non arriva al RazorGauge non viene cancellato niente. In un progetto **Reference ▾ → Remove the reference**
toglie la linea di riferimento dal progetto, non dall'archivio.

---

## 3. Modalità DESIGN

Si lavora in una scheda **📐 PROJECT** (New ▾ → New project, oppure Open di un .flp). I controlli di scansione non
ci sono; la scansione del progetto è la linea di riferimento, in sola lettura.

### Disegnare un Profilo

#### Attivare la modalità di disegno
- Menu **Design → Draw Segments** oppure checkbox nella toolbar
- Il cursore diventa una croce `+`

#### Aggiungere nodi
- **Click sinistro** sul grafico → aggiunge un nodo
  - X = cm (arrotondato all'intero più vicino)
  - Y = diametro in mm (dalla posizione verticale del cursore)
- **Shift + Click**: segmento cilindrico — blocca il diametro al nodo esistente più vicino

#### Rimuovere nodi
- **Click destro** vicino a un nodo (in Draw mode) → rimuove il nodo più vicino

#### Spostare nodi (Drag)
- **Click e trascina** su un nodo esistente (anche senza Draw mode attivo)
- Il profilo si aggiorna in tempo reale; il nodo si fissa al rilascio

#### Editare un nodo con precisione
- **Doppio clic** sul nodo → dialogo "Edit Node"
- Inserire posizione esatta in cm e diametro in mm
- OK per confermare

#### Tabella Nodi
- La **Nodes DataGrid** mostra tutti i nodi in ordine
- Cliccare su una cella per editare posizione o diametro direttamente
- **Add Node** (pulsante "+") → aggiunge un nodo in fondo alla lista con valori di default
- **Delete** su una riga selezionata → rimuove il nodo

#### Undo
- **Ctrl+Z** — annulla l'ultima modifica ai nodi (max 100 step)
- Funziona per: aggiunta, rimozione, drag, edit, reverse, clear, traccia dei taper

#### Fit from Scan — tracciare i taper dalla scansione (9/12/2026)
- **Reference ▾ → 📐 Trace its tapers as design nodes…** (prima *Fit from reference* / *Fit from Scan*) traccia la scansione con tratti dritti e li mette come nodi del
  design. Da lì è un design normale: si modifica a mano come sempre (drag, tabella, doppio clic), e
  **Ctrl+Z** riporta il design di prima. La scansione non viene toccata.
- Chiede il numero di tratti: **0 = automatico** (aggiunge tratti finché ognuno migliora lo scarto di
  almeno il 5%), oppure un numero da 1 a 20.
- Come funziona: mediana su 5 cm (toglie picchi isolati e le letture di ingresso/uscita), poi la
  spezzata continua più vicina ai punti con i nodi liberi in posizione (risoluzione 1 cm), diametri
  ai minimi quadrati. Due nodi possono stare a 1 cm: un gradino vero resta un gradino.
- La barra di stato riporta tratti, scarto rms e scarto peggiore. Riferimento (scan del 9/12, 20 m):
  automatico = 4 tratti, rms 8 µm, cioè il rumore di misura; più tratti guadagnano meno di 1 µm.
- Non disponibile sul profilo compensato (file IsoSink).

#### Invertire il Profilo
- **Reverse** — specchia le posizioni X mantenendo i diametri
- Utile per impostare l'orientamento corretto (tip=0, reel=max)

#### Correzione scan (Ø ±) — tolta il 16/11/2026
- Serviva a maggiorare il profilo tracciato sugli scan del vecchio calibro (che leggeva ~0.06 mm in
  meno). Col nuovo lettore a ombra la misura è diretta e la correzione non serve più: pulsante,
  casella e impostazioni sono stati rimossi. Gli scan vecchi, se servono ancora, vanno corretti a
  mano (scarto misurato: ~0.06 mm costante, vedi git log prima del 16/11/2026)

#### Cancellare il Profilo
- **Clear Segments** — rimuove tutti i nodi (undoable)

---

## 4. Segmenti e Geometria

### Tabella Segmenti
Con almeno 2 nodi la tabella **Segments** si popola automaticamente:

| Colonna | Descrizione |
|---|---|
| # | Indice segmento (S1, S2…) |
| Name | Nome editabile |
| Start cm / End cm | Posizioni dei nodi |
| Start Ø / End Ø | Diametri in mm (editabili) |
| Length | Lunghezza in cm (editabile — sposta il nodo finale) |
| Shape | Cylinder / Taper (rilevato automaticamente) |
| Taper mm/m | Variazione diametro per metro |
| Sp.W. g/cm³ | Densità specifica |
| Sink m/s | Velocità di affondamento calcolata |

### Totali
Sotto la tabella appare la riga **Totals**:
- Volume totale (cm³) e massa totale (g) se la densità è impostata
- Testa (segmenti con flag Head): **lunghezza** = somma delle lunghezze dei soli segmenti marcati, in cm e ft (un tratto non marcato in mezzo non conta), più volume/massa
- **CoM** % e **Rg** % — Centro di Massa e Raggio di Girabilità
- Classificazione del taper (hover sul testo per la descrizione completa)

---

## 5. Ugelli e Colori (Nozzle System)

### Definizione degli Ugelli (M1–M4)
- **M1**: materiale di base — definisce il colore del profilo di design e la sua densità è sempre quella impostata in **Compound ρ (M1)** (sezione 6). Nella griglia la densità di M1 è in grigio: il doppio clic porta alla casella dove si cambia
- Ogni ugello ha: **colore** + **densità** (g/cm³) + **etichetta**
- **La griglia mostra solo gli ugelli realmente in uso**: con un solo materiale si vede solo M1; M2–M4 compaiono automaticamente solo quando servono davvero (densità propria, zona colore assegnata, o attivati manualmente)
- Pulsante **＋ Material** → attiva deliberatamente il prossimo ugello nascosto, per poterlo configurare prima di usarlo in una zona
- Il badge "x/4" indica quanti ugelli sono attivi

### Cambiare Colore
1. Cliccare il swatch colorato accanto a M1/M2/M3/M4
2. Popup con:
   - Palette di colori rapidi (swatches predefiniti)
   - Campo hex manuale (6 caratteri, Enter per applicare)
   - Pulsante "Pick Color" per il dialogo Windows completo

### Zone Ugello
- **Add Zone** → aggiunge una zona al profilo (start cm, end cm, ugello assegnato)
- La zona viene colorata con Lambert cylindrical shading (aspetto 3D solido)
- **Delete** su riga selezionata → elimina la zona
- **La tabella Zones è la sequenza completa della linea (dal 18/11/2026)**: le zone in ordine di posizione e, al loro posto, i tratti di **M1** (il materiale base) che le zone lasciano liberi, dall'inizio alla fine della linea. Le righe M1 sono in grigio corsivo, calcolate dai buchi fra le zone: non si modificano né si cancellano (si spostano o si tolgono le zone intorno) e non vengono salvate nel file. Una zona si toglie selezionandola e premendo **✕ Remove** (accanto a ＋ Add Zone) oppure Canc.
- **Togliere un ugello non usato (dal 18/11/2026)**: selezionarlo e premere **✕ Material** (accanto a
  ＋ Material) oppure tasto destro sulla riga → *Remove Mx*. Si può solo se nessuna zona lo usa; M1
  (materiale base) resta sempre. Se nel menu la voce è grigia, dice il perché ("2 zones use it…").
  Gli slot sono fissi (M1–M4): togliendone uno in mezzo, quelli sopra scalano di un posto e le zone
  vengono rinumerate (M3 diventa M2), così non restano buchi. Dal menu anche *Use Mx for new zones*
- **Menu col tasto destro sulle righe Zones (dal 18/11/2026)**:
  - su una **zona**: *Change nozzle ▸* (M1–M4 con colore e densità), *Edit start* / *Edit end* (apre
    la cella in modifica), *Extend ▸* (fino alla zona precedente/successiva o a inizio/fine linea;
    "over the zones before/after" estende fino all'estremo della linea togliendo, dopo conferma, le
    zone che copre), *Split at…* (chiede la posizione, propone il centro; le due parti hanno lo
    stesso ugello), *Merge with next* (solo se la zona dopo ha lo stesso ugello ed è attaccata),
    *Show on chart* (zoom del grafico sulla zona), *Remove zone*
  - su una **riga M1**: *Make zone ▸* (trasforma quel tratto in una zona con l'ugello scelto, inizio e
    fine già giusti), *Show on chart*
  - un cambio di ugello che cambia densità chiede, come Add Zone, se adattare i diametri
  - nei **file IsoSink** (bloccati) le voci di modifica sono grigie: resta *Show on chart* Prima M1 era una riga fissa sopra la tabella e il suo tratto (spesso il più lungo, a metà linea) non compariva da nessuna parte

### Zona con Densità Propria (materiale diverso da M1)
Se la zona appena aggiunta (o un ugello già assegnato a una zona) ha una densità che differisce da quella di M1 di più di 0.02 g/cm³, l'app considera la zona un materiale realmente diverso — non solo un colore — e chiede:

> *"Adjust the diameters in those zones to preserve their current mass?"*
> **Yes** (default) — i diametri della zona vengono ricalcolati per mantenere la massa attuale (formula a massa costante ρ·d² = cost.)
> **No** — i diametri restano quelli disegnati; il peso della zona cambia di conseguenza

Dopo la conferma:
- **Una zona con materiale proprio è parte del design, non una compensazione**: la finestra resta in NC (griglie editabili, casella Compound ρ visibile) e il file resta uno solo — non viene forkato nessun file IsoSink
- Il grafico disegna direttamente il profilo reale, con i colori scelti per ciascun ugello/zona (non il gradiente automatico della compensazione fisica)
- La colonna **Sink** della tabella segmenti mostra la velocità di affondamento reale di ogni segmento (non un target unico — ogni zona affonda alla propria velocità fisica)
- Accanto alle colonne di disegno compaiono anche **Comp. Start / Comp. End / ρ Start / ρ End**: con l'adattamento di massa i diametri da produrre non sono quelli disegnati, e servono al produttore
- Le colonne **Sp.W.** e **Mass** mostrano la densità e la massa **realmente applicate** in quel tratto: dentro una zona è quella della zona, non la densità base del design (che resta invariata nel campo sottostante ed è ciò che si modifica digitando nella cella)
- **Massa = quella prodotta (dal 16/11/2026)**: Mass, totali, CoM/Rg, grafico dei pesi, badge AFTMA, Generate Family e peso testa/totale del PDF sommano i tratti **realmente estrusi** (diametri adattati, ciascuno alla propria densità, tagliati esattamente ai bordi zona). Prima usavano i diametri disegnati × la densità della zona, che con una zona più densa gonfiava il peso: su Nautilus 0.5 con una zona ρ 1.10 (500–1200 cm) mostrava 830.1 gr invece di 804.7. La colonna **Volume** resta quella del disegno
- Il profilo viene ricostruito automaticamente anche riaprendo il file e a ogni modifica della geometria, riusando in silenzio la scelta sulla massa salvata nel progetto
- La **tabella nodi** (in basso a sinistra) mostra i diametri **prodotti** ed è **di sola lettura**, e "＋ Add Node" sparisce: sono valori calcolati, una modifica a mano verrebbe ricalcolata. I nodi si spostano trascinandoli sul grafico. Il blocco c'è **solo** se almeno una zona ha densità diversa da M1 (> 0.02): zone con la stessa densità di M1 sono solo colore e lasciano la tabella libera. Togliere l'ultima zona "vera", o riportarne la densità uguale a M1, sblocca subito la tabella
- Un ugello aggiunto con "＋ Material" parte con la **stessa densità di M1**: la zona è solo colore finché non si cambia ρ. Per far sparire un ugello inutilizzato: nessuna zona su di esso, non selezionato, ρ = 0 (dal 29/10/2026; prima partiva da ρ = 0 e una zona su ρ = 0 bloccava la tabella come materiale diverso)
- *Corretto il 29/10/2026:* aprendo (o creando/chiudendo) un progetto dopo uno con una zona vera, la tabella nodi restava bloccata e le colonne Comp. restavano visibili anche se il nuovo progetto non aveva zone vere. Corretto anche: togliendo l'ultima zona vera, i colori di M1–M4 tornavano quelli di default (il verde di M1 diventava rosso)

### Il bordo della zona e il gradino di diametro
Con l'adattamento di massa attivo (**Yes**), un cambio netto di densità impone matematicamente un
salto di diametro sul bordo: la massa è proporzionale a ρ·d², quindi se ρ salta e la massa deve
restare quella, d salta con lei. Non è un difetto di calcolo — non esiste modo di avere insieme
densità esatta, massa esatta e diametro continuo attraverso un confine netto **usando un solo
segmento**. La soluzione (dal 2026-09-09): **il bordo della zona viene sempre trattato come un nodo**,
e il segmento appena fuori dalla zona viene *rimodellato* fino al suo nodo lontano per assorbire la
transizione:

- **Dentro la zona**: densità piena, nominale, per tutta la sua estensione — nessuna sfumatura.
  Il diametro al bordo della zona = disegnato × √(ρ_base/ρ_zona) (con floor a 0.88 g/cm³), la stessa
  identità usata ovunque per la massa costante.
- **Il segmento appena fuori dalla zona** (quello che la tocca) prende quello stesso valore esatto
  come proprio estremo vicino; il suo estremo lontano resta **esattamente quello disegnato**
  (invariato); resta una retta tra i due, solo con un'altra pendenza rispetto all'originale.
- La continuità al bordo è quindi strutturale (stesso numero, stesso identico calcolo, condiviso da
  entrambi i lati) — zero gradino per costruzione, non una rampa che lo nasconde.
- È lo stesso algoritmo già usato da `LineDesignBuilder` per la CLI (spec JSON → file), applicato ora
  anche alla modalità live delle Nozzle Zones nell'editor.
- **Caso limite**: due zone di densità diverse che si toccano bordo a bordo (senza un tratto M1 in
  mezzo) — quel nodo condiviso non può soddisfare esattamente entrambe. L'app applica la media dei
  due fattori su quel nodo e avvisa in fondo alla finestra ("Two adjacent zones... that node was set
  to the average of both"), senza bloccare.
- **Rinunciare alla massa costante** (**No**): il diametro resta quello disegnato — continuo per
  definizione — e a cambiare è il peso della zona; nessun rimodellamento del segmento adiacente in
  questo caso (non serve).

> **Storia del fix**: la prima versione usava una rampa di transizione di ~10 cm attorno al bordo
> (densità sfumata invece che netta). Il primo giro di correzioni (2026-09-09) ha eliminato l'errore
> di *lettura* del bordo (grafico/tabella/PDF leggevano il centro della fetta invece del bordo vero,
> poi lo leggevano per estrapolazione invece che con la formula esatta) — ma la rampa stessa lasciava
> comunque un gradino residuo minimo, perché proprio sul confine la densità non era mai esattamente
> quella nominale. Su proposta di Stefano, la rampa è stata rimossa del tutto e sostituita col
> rimodellamento del segmento adiacente descritto sopra (`ApplyZoneDensities` in
> `Views/MainWindow.xaml.cs`) — zero gradino per costruzione, non un'approssimazione più fine.
> Il resto del rendering (riempimento colore, Sink Map, `RigidBodySinkSpeed`) non ha dovuto cambiare:
> ogni tratto tra due punti risolti è ora esattamente lineare a densità costante, quindi ricampionarlo
> con le stesse fette fini da ~1cm di prima non introduce più nessun errore.
>
> **Bug correlato corretto lo stesso giorno**: le etichette dei nodi nel grafico a schermo (Ø/posizione,
> divisori, tag "S{n}"/"M{n}") in modalità compensata leggevano il diametro dal profilo **disegnato**
> (`sorted` = `_segmentNodes`) invece che da quello **compensato** (`GetCompNodes()`) — sembravano "non
> aggiornarsi" perché mostravano sempre il valore pre-rimodellamento. Il PDF/CLI (`ChartRenderer.cs`)
> non aveva questo problema, perché lì la variabile equivalente era già impostata al profilo giusto.
> Corretto in `RenderSegmentOverlay` (`Views/MainWindow.xaml.cs`): tutte le posizioni delle etichette
> in modalità compensata ora interpolano da `GetCompNodes()`.
>
> **Bug correlato corretto lo stesso giorno**: nella griglia Nozzles, premere Invio su una cella
> densità senza averla modificata faceva comunque comparire il dialogo "Adjust diameters?" e rilanciava
> il ricalcolo zona — comportamento standard del `DataGrid` WPF, che spara `CellEditEnding` con
> `EditAction.Commit` ogni volta che una cella esce dalla modifica, anche senza modifiche reali.
> Verificato con un log temporaneo (poi rimosso) che il calcolo stesso è corretto su un intero ciclo
> su/giù di densità (nessun accumulo, direzione sempre giusta) — il problema era solo il trigger
> spurio. Corretto in `NozzleDefsGrid_BeginningEdit`/`NozzleDefsGrid_CellEditEnding`
> (`Views/MainWindow.xaml.cs`): il valore viene confrontato prima/dopo l'edit, il dialogo/ricalcolo
> scatta solo se la densità è davvero cambiata.
>
> **Regressione e secondo fix, stesso giorno**: il primo tentativo confrontava il valore digitato
> leggendo `NozzleDefinitionVm.DensityGCm3` (il binding della griglia) dentro un `Dispatcher.InvokeAsync`
> — ma il commit del binding gira a priorità più bassa di `Normal`, quindi anche lì il valore letto era
> ancora quello *vecchio*: il confronto risultava sempre "non cambiato" e il dialogo non compariva più
> **mai**, nemmeno per un cambio vero. Il codice originale funzionava per puro caso: leggeva la densità
> solo *dopo* il dialogo modale di conferma, che pompando il proprio message loop dava al binding il
> tempo di arrivare. Corretto leggendo il testo digitato direttamente dalla `TextBox` di modifica
> (`e.EditingElement`) invece di aspettare il binding, con parsing a doppio tentativo (cultura corrente,
> poi invariante) per non confondersi tra punto e virgola decimale.
>
> **Terzo fix, stesso giorno — il diametro mostrato era sempre quello del passo precedente**: dopo i
> due fix sopra, cambiare densità mostrava un diametro coerente ma sfasato di un passo (a 1.10 il
> diametro mostrato era quello corretto per 1.05, a 1.15 quello di 1.10, ecc. — confermato passo per
> passo confrontando i valori riportati con quelli attesi dalla formula). Causa: `NozzleDefsGrid_CellEditEnding`
> chiamava `RefreshPlot()` **prima** di aprire il dialogo "Adjust diameters?", disegnando un frame con
> la compensazione ancora *vecchia* — chi guarda tabella/grafico mentre il dialogo è aperto (prima di
> cliccare Yes) vede quel frame stantio; il valore giusto arriva solo dopo, quando `ApplyZoneDensities`
> (chiamata dopo il click su Yes) fa il proprio `RefreshPlot()` con i dati nuovi. Corretto saltando il
> refresh intermedio quando sta per scattare un ricalcolo di zona: `ApplyZoneDensities` fa l'unico
> refresh, e lo fa con i dati già corretti.
>
> **Quarto fix, stesso giorno — vera race condition col binding della griglia**: rimuovendo il refresh
> del terzo fix è sparito anche il tempo "morto" che per caso lasciava al binding della griglia (una
> `TwoWay` che si aggiorna a priorità più bassa di `Normal`) il tempo di scrivere il valore digitato
> in `Nozzles[i].DensityGCm3` — così `ApplyZoneDensities`, chiamata subito dopo, tornava a leggere la
> densità **vecchia** anche dopo aver risposto Yes al dialogo (confermato dal log: `ApplyZoneDensities`
> vedeva ancora 1.1 anche dopo aver cambiato a 1.2). Non è un problema di ordine tra due `RefreshPlot()`
> ma una vera corsa critica sul timing del binding, sensibile a quanto lavoro sincrono capita di
> esserci prima della lettura. Fix definitivo: `NozzleDefsGrid_CellEditEnding` non aspetta più il
> binding della griglia per niente — scrive lei stessa il valore digitato (già letto dalla `TextBox`
> per il confronto "è cambiato?") dentro `editedNozzle.DensityGCm3`, sincrono, prima di qualunque cosa
> a valle legga quella proprietà. Il binding della griglia arriverà comunque più tardi e scriverà lo
> stesso valore, in modo innocuo.

---

## 6. Materiale e Fisica dell'Acqua

### Impostare la Densità

> **Scan = linea esistente, Design = progetto (decisione di Stefano, 21/12/2026).** Qui (Design Mode) ogni densità
> è quella del **compound** per il core scelto. La densità **reale** di una linea esistente (assieme compound + core)
> si misura nella **vista Scan**, pannello *Existing Line* (sezione 6b): sono due cose indipendenti nello stesso
> file, collegate solo da *Reference ▾ → Copy its density into the design…* qui sotto.
> (Per qualche ora, il 21/12, c'era un interruttore "Existing line / Design" in questa barra: tolto. Un file salvato
> con l'interruttore attivo viene convertito all'apertura: le densità misurate passano nella vista Scan e la zona
> "Head" creata da From weight viene tolta dal progetto.)

La barra *Design Project* è su due righe: nella seconda ci sono **Compound ρ (M1)**, **Set from ▾** e l'acqua.

**Dove si cambia una densità (31/12/2026).** Compare in quattro posti, ma si imposta in uno solo: quella di **M1** nella casella Compound ρ,
quelle di **M2–M4** nella tabella Nozzles. Un **doppio clic** su una densità delle tabelle dei segmenti (Sp.W.), degli ugelli o delle zone porta nel
punto giusto, pronto per scrivere. Nei file IsoSink le densità sono tutte bloccate.

**Metodo 1 — Dalla pesatura:**
1. **Set from ▾ → ⚖ Weight of the finished line…** (prima *From weight…*)
2. Scegliere cosa si è pesato: Intera linea / Solo testa / Segmenti personalizzati
3. Inserire il peso misurato in grammi (accetta `.` o `,` come decimale)
4. Il peso è quello della linea finita (core compreso), il risultato è il **compound** per il core scelto,
   (m − ρ_core·V_core)/(V − V_core), con V dai nodi; sotto sono indicati il core usato e la densità
   dell'assieme m/V come confronto. Senza core il risultato è m/V.
5. Apply per applicare

**Metodo 1b — Reference ▾ → ⇐ Copy its density into the design… (copiare una linea esistente; prima *From existing line…*):** porta nel progetto la densità misurata nella
vista Scan, trasformata in **compound per il core del progetto, a massa misurata conservata**:
compound = (m − ρ_core·V_core)/(V − V_core), con m = massa misurata (scan × densità misurata) e V dai nodi, sul tratto
dove scan e nodi si sovrappongono. Servono lo scan, la densità misurata e i nodi (es. *Trace its tapers*).
- Un materiale: diventa la densità condivisa (Compound ρ).
- Testa + running line: la running line va su **M1**, la testa su una **zona M2 "Head"** dall'inizio della linea alla
  fine della testa, **senza adattare i diametri** (i nodi copiano la geometria); le zone del progetto vengono sostituite.
- Prima di applicare mostra i numeri (densità di linea → compound, massa, differenza nodi/scan) e avvisa se un
  compound esce da 0.88–2.0. La linea misurata non viene toccata.

**Metodo 2 — Dalla velocità target:**
1. **Set from ▾ → ⏬ Sink speed wanted…** (prima *From sink speed…*)
2. Inserire la velocità target in in/s (es. `1.5`)
3. Il calcolo inverso determina la densità richiesta
4. Warning se superiore a 2.5 g/cm³ (limite pratico del tungsteno)
5. OK per applicare

**Metodo diretto:**
- Casella **Compound ρ (M1)** → inserire il valore e premere Enter

### Parametri Acqua
- **Water type**: Fresh / Salt
- **Temperature**: 0–40 °C — scrivere il valore e premere **Enter** (oppure Tab)
- Modificare questi parametri ricalcola automaticamente tutte le velocità, comprese quelle dei tratti con zone M2–M4 e dei file IsoSink

### Floating / Neutral / Sinking

In testa al pannello Design Project, **In water:** dice come si comporta la linea. Dal 31/12/2026 è un **indicatore, non una scelta**: lo
calcola l'app dalle densità e dall'acqua (prima il selettore veniva comunque riscritto dal calcolo). Senza densità mostra **—**, e così il PDF.

**Il neutro non è un terzo stato fisico.** Sotto la densità dell'acqua una linea galleggia, sopra
affonda: non c'è altro. "Neutral" è una **banda di affondamento molto lento**, abbastanza lenta da
pescare come se la linea restasse sospesa. Dove finisce quella banda è una convenzione di prodotto,
non un confine misurato, e per questo sta in una sola costante con un nome:
`SinkingSpeedCalc.NeutralMaxIns`.

| | condizione |
|---|---|
| **Floating** | non affonda (densità ≤ quella dell'acqua) |
| **Neutral** | affonda, ma sotto **0.15 in/s** |
| **Sinking** | affonda più veloce |

0.15 in/s è circa un centimetro ogni due secondi e mezzo. La soglia è tarata sull'archivio: la linea
più lenta che hai davvero progettato come sinking esce a **0.23 in/s** (`ST27 - 65`, ρ 1.006), quindi
la banda neutra le sta sotto senza toccarla. In archivio c'è anche un buco coerente: le floating
arrivano a ρ 0.972, le sinking partono da 1.006 — il neutro sta esattamente nel mezzo.

- Il tipo **si aggiorna da solo** a ogni cambio di densità, diametri o acqua. **Decide la sezione più veloce**: una linea con un tratto affondante
  non è una linea floating
- Per linee floating gli strumenti di compensazione restano nascosti; per le **neutre no** — una
  neutra è ingegnerizzata in densità, è semmai il caso in cui servono di più

### Tipo per sezione

La tabella segmenti ha una colonna **Type** accanto a Sink, con il tipo di *quella* sezione, ricavato
dalla velocità già calcolata per essa. Su un taper decide l'estremo più veloce, quindi una sezione è
"Floating" solo se non affonda in nessun punto.

Serve perché **un sink tip è esattamente una linea le cui sezioni non concordano** — la cosa che un
tipo unico per tutta la linea non può dire. L'indicatore in alto resta la sintesi (e per un sink tip
dirà "Sinking", perché la punta affonda); la colonna mostra com'è fatta davvero.

### RX ON / OFF — cosa ferma davvero

Accanto a STOP c'è un **badge di stato**: verde `RX ON`, rosso `RX OFF`. **SCAN** accende la ricezione e **STOP** la spegne. Per
accenderla o spegnerla senza il motore: **Gauge ▾** (dal 31/12/2026; prima erano due pulsanti).

**RX OFF ferma la registrazione, non l'encoder.** Il contatore avanza sempre: è una posizione, non
un campionamento. Quindi la linea fatta passare a ricezione spenta **è già nella posizione**, e una
scansione abilitata dopo parte da lì — ogni punto porta quel vantaggio iniziale.

Non è un difetto da correggere: serve per mettere in pausa una scansione e riprenderla senza perdere
il riferimento. È però la trappola che fa sembrare sbagliata una misura che non lo è.

Per questo, abilitando la ricezione la barra di stato dice **da dove** si parte:

```
Receiving ON — position 0
Receiving ON at 312.0 cm — the scan starts from here. Reset Position first for a run from zero.
```

**Per una corsa da zero: Reset Position subito prima di RX ON**, non prima di posizionare la linea.

### Reset Position

Il pulsante **Reset Position** (toolbar strumenti) azzera la lunghezza a 0 **senza toccare i dati
della scansione** — manda `resetpos` al dispositivo. È diverso da **Clear the scan here and in the gauge**, che azzera la
posizione *e* cancella i dati (app e master).

**Premilo subito prima di ogni corsa misurata.** La posizione è il riferimento a cui la corsa viene
rapportata: partendo da una posizione rimasta da prima la misura risulta corta esattamente di
quell'avanzo, e niente a schermo lo segnala. Un caso reale: una corsa di 100 cm letta 98 solo per
questo, mentre lo stesso banco su 1000 cm ha letto 1000 esatti.

Verifica a vista: **se la lunghezza viva non legge 0 prima di partire, premi Reset Position.**

**Avviso a Start Scan (dal 18/12/2026).** Premendo Start Scan l'app legge la posizione dal master (`/encoder`). Se non è
0 (scarto di 1 cm o più) chiede: **Yes** = scan da 0, **No** = scan da lì (per riprendere uno scan),
**Cancel** = non parte. Se si parte da 0 e nell'app c'è ancora uno scan caricato, seconda domanda (dice anche se non è
salvato): **Yes** = cancellarlo in app e master (come *Clear the scan here and in the gauge*, azzera anche la posizione) e partire, **No** = tenerlo e
scansionare sopra (ogni cm nuovo sostituisce quello vecchio), **Cancel** = non parte. Se la posizione non si legge, lo scan parte come prima senza domanda. Nato dallo scan del 18/12
partito per errore a 3638 cm.

### Sensor — avviso sensore sporco

La card **Sensor** (riga delle metriche, fra Motor e Length) riporta lo stato del vetro del sensore, calcolato dal
firmware del master (1.0.10 o successivo) e inviato all'app alla connessione e a ogni cambio. Dalla 1.0.11 guarda solo i pixel dove cadono i bordi
dell'ombra (32..110): sporco fuori da quella zona non tocca la misura e non fa scattare l'avviso:

- **OK** (verde) — nessun calo anomalo.
- **⚠ Clean the sensor** (rosso) — al momento dell'ultimo `gauge_ref` il riferimento mostra un calo stretto (pochi pixel,
  oltre il 30% rispetto ai vicini, dalla 1.0.13; prima 50%): sporco o granello sul vetro del chip. Il tooltip indica il pixel.
- **⚠ Light changed** (rosso) — a gola vuota la luce, rispetto al riferimento, ha un calo stretto oltre il 25% da almeno
  50 letture: sporco arrivato dopo il riferimento, oppure riferimento vecchio.
- **—** — firmware che non manda lo stato (prima della 1.0.10) o non connesso.

Cosa fare in entrambi i casi: pulire il vetro del chip (alcool isopropilico 99%, lasciare asciugare), chiudere lo sportello
e, **a gola vuota**, rifare `gauge_ref`. Il gauge_ref azzera l'avviso "Light changed" e ricontrolla il vetro. Ogni cambio di
stato compare anche nel log ("SENSOR: ...").

### Finestra Sensor (la pagina /diag nell'app)

**Clic sulla card Sensor** → si apre la finestra **Sensor**: è la pagina `http://<ip-del-master>/diag` portata nell'app
(la pagina resta nel firmware, utile da telefono). Legge `/gauge` ogni 0.7 s e manda i comandi su `/gauge/cmd`, via
HTTP, **solo mentre la finestra è aperta**.

- **Grafico dei 128 pixel**: segnale (blu), riferimento (grigio), buio (grigio scuro), normalizzato (rosso, scala a
  destra 0–1.1), finestra dell'ombra (verde). Tacche ai px 32 e 110 = zona controllata per lo sporco. Linee tratteggiate:
  **rossa** = pixel peggiore a gola vuota ("Light changed"), **arancio** = pixel peggiore nel riferimento.
- **Card**: **diametro e40** (la misura: bordi al 40%, nessuna calibrazione), display, **media ± dev.std di e40** (ultime 100
  letture valide a finestra aperta), fronti 50% con la vecchia calibrazione degli aghi (solo confronto), centro e
  bordi dell'ombra (px), stato, energia k / uniformità, picco / saturi / esposizione, calo a gola vuota, calo nel
  riferimento, e (firmware 1.0.14+) **giro più lungo del master** (ms, ultimi 10 s / dall'accensione: normale sotto 100,
  secondi = dati a rilento) e **client WebSocket / disconnessi · memoria libera** (kB, ora e minimo).
- **Comandi**: Reference…, Dark…, Calibrate with pin…, Reset calibration… chiedono conferma (sovrascrivono quanto salvato
  nel master). **Reference e Dark sono rifiutati se c'è una linea in gola o il motore è in SCAN/GOTO.** Calibrate with pin
  vuole la spina in gola. Statistics N, Status, Reset repeatability senza conferma.
  ⚠ **Statistics N** (`gauge_stat`) nel firmware usa i fronti al 50% con la vecchia calibrazione degli aghi, **non e40**:
  per la media e la dispersione della misura usare la card e40.
- **Save snapshot…**: salva la lettura completa di `/gauge` (raw, normalizzato, riferimento, buio, indici) in JSON — è il
  file che si allega alle prove in `scheda_sensore/prove_*`.
- In alto a destra: indirizzo e tempo di risposta del master (arancio oltre 2 s, rosso se non risponde).

### PPC — impulsi per centimetro

La card **PPC (pulses/cm)** nella riga delle metriche mostra il valore che il dispositivo sta
**realmente** usando per convertire gli impulsi dell'encoder in centimetri, e da dove viene:

- **formula** (grigio) — ricavato da `ENCODER_PPR` e `WHEEL_CIRC_MM` nel firmware
- **calibrated** (arancio) — valore scritto in EEPROM con `calibrate:<cm>` o `Imposta PPC`, che
  sopravvive al riavvio e **sostituisce** quello di formula

È in evidenza quando è calibrato perché quel numero **scala tutte le lunghezze registrate**: una
calibrazione vecchia o fatta in condizioni diverse sposta ogni misura, e prima non c'era nulla a
schermo che lo dicesse. Il dato arrivava già via WebSocket ma veniva scartato.

> Se una scansione risulta lunga o corta di qualche percento, questa card è il primo posto da
> guardare. Da lì si risale alla pagina web dell'ESP32, dove il valore si azzera (`Ripristina
> formula`) o si ritara.

### Core (anima)

Il selettore **Core** nel pannello materiali elenca i core realmente a magazzino, con materiale,
carico di rottura, Ø e, dove il fornitore l'ha dato, il **peso al metro** del core nudo:

| Materiale | lb | Ø | g/m | densità apparente |
|---|---|---|---|---|
| Polyester | 12 | **0.60** | 0.29 *(stima)* | 1.03 |
| Polyester | 17 | **0.72** | 0.43 | 1.06 |
| Polyester | 20 | **0.82** | 0.57 | 1.08 |
| Polyester | 25 | **0.90** | 0.61 | 0.96 |
| Polyester | 30 | **1.00** | 0.80 | 1.02 |
| Polyester | 35 | 1.15 | — | — |
| Kevlar | 60 | ≥ 0.90 | — | — |
| Kevlar | 80 | ≥ 0.90 | — | — |

- **19/11/2026:** per 17, 20 e 25 lb il fornitore ha mandato un Ø con il peso di 1 m, e quelle coppie
  sono **la specifica**: sostituiscono le vecchie gamme (17 lb 0.65–0.72, 20 lb 0.82–0.87, 25 lb
  0.90–0.95). Una gamma così larga spostava la densità del 17 lb da 1.06 a 1.30. La densità apparente
  è g/m diviso la sezione del Ø (aria nella treccia compresa) e compare sotto il selettore
- **Dedotti lo stesso giorno** (il fornitore non dà altri dati). I tre core noti portano 35–41 lb per
  g/m (media 38.5) e hanno densità 0.96–1.08 (media 1.03). La quarta coppia mandata, "0.95 mm /
  0.80 g", è il **30 lb**: come 25 lb darebbe 31 lb per g/m, fuori serie; come 30 lb 37.5, in serie.
  A densità 1.03 misura 0.99 mm, cioè l'inizio della vecchia gamma 30 lb ⇒ **1.00 mm** (0.95 è il
  limite alto del 25 lb, abbinato per errore). Il **12 lb** non ha dati: 0.60 mm (limite alto della
  sua gamma) alla densità media 1.03 ⇒ **0.29 g/m** (41 lb per g/m, dentro la serie) — segnato
  *(estimated)* sotto il selettore. Una prima stima 0.31 g/m dava densità 1.10, più del 17 lb: scartata
  (una treccia più sottile dello stesso filo non ha motivo di essere più compatta)
  Il 35 lb resta a 1.15 mm senza peso
- Dove il fornitore dà ancora una **gamma**, scegliendo la voce il campo **Ø** si riempie col
  **punto medio**; la gamma resta scritta accanto. Il Ø è sempre sovrascrivibile a mano
- Un progetto salvato con un'etichetta del catalogo vecchio ("Polyester 17 lb — 0.65–0.72 mm") viene
  riconosciuto per materiale e carico e mostrato con l'etichetta nuova. I progetti sono stati
  migrati sul disco il 19/11: 21 con 17/20 lb (Ø 0.685 → 0.72, 0.845 → 0.82; backup
  `FlyLineProfiler/backup_core_2026-11-19.zip`) e 3 con 12 lb (0.575 → 0.60; backup
  `backup_core12_2026-11-19.zip`)
- Restano in lista anche le vecchie descrizioni generiche ("Braided multifilament nylon"…): non
  hanno diametro, quindi un progetto che ne usa una si apre e si stampa come prima, semplicemente
  non disegna il core
- Il Kevlar è quotato solo come "sopra 0.90" per entrambi i carichi: il Ø registrato è quel **minimo**,
  non una misura. Da sostituire con i valori veri prima di fidarsi di un core Kevlar disegnato in scala

La spunta **Show** accanto al Ø decide **solo se il core è disegnato nel grafico** dell'app.
**Il PDF riporta sempre il core** (card Core con tipo e Ø) quando ne è scelto uno, che Show sia
accesa o spenta. Cambiato il 16/11/2026: prima Show valeva per tutti e due i posti, e spegnerlo per
pulire il grafico toglieva senza avviso il core dal foglio del produttore (successo su 8 file:
Bellaria #8 Opt.1, Opt.2 e Opt.2 C, Phantom V.2 e i suoi due C, ST27-60 V.2 e il suo C, Buck).
Vale anche per il CLI (`flyline pdf`).

**Nel grafico** (solo in Design Mode) il core è disegnato dentro il rivestimento **alla sua
dimensione vera**, come banda a diametro costante nello stesso sistema ±d/2 del profilo. Dove il
core è più grosso del rivestimento **la banda esce dal profilo**: non è un difetto del disegno, è
il progetto che dice che lì non si può costruire — per questo non viene tagliata via.

**Nel PDF** il core non è disegnato: compaiono la voce scelta e il Ø usato nella card Core.

Nel `.flp`: `CoreType` (come prima) più **`CoreDiameterMm`** e **`ShowCore`**. Un file più vecchio del catalogo non ha
il diametro e lo recupera dalla voce che il suo `CoreType` nomina, se ne nomina una.

### Linea = core + coating (dal 19/11/2026)

**Ogni densità dell'app è la densità del compound**, cioè di quello che esce dall'ugello: ugelli
M1–M4, densità condivisa, colonna Sp. W., densità per fetta dei file IsoSink. La linea vera è core +
coating, e la densità di una sezione di diametro D è

ρ(D) = ρ_coat + (ρ_core − ρ_coat) · (d_core / D)²

Il core è tutto il suo involucro (aria nella treccia compresa, il coating non entra nella treccia).
Dove il core occupa molta sezione (punta, running line) la linea si avvicina alla densità del core;
dove la linea è grossa conta il compound.

- **Cosa usa il core:** massa e grani (totale, testa, 30 ft, AFTMA), velocità per sezione (colonna
  Sink e Sink Map), velocità a corpo rigido delle zone e dei file IsoSink, Compensate (risolve il
  compound per fetta e il limite 0.88 vale sul compound), riscalatura a massa costante quando cambi
  densità o metti una zona (il fattore ora dipende dal diametro: le parti sottili, quasi tutte core,
  cambiano meno), famiglie per grammatura, Weight → Density (dà il compound), PDF.
- **Densità del core:** quella del catalogo (sotto il selettore). Il file può averne una sua
  (`CoreDensityGCm3`). Un core senza densità nota (Ø scritto a mano, voce generica) **non entra
  nei calcoli**: la linea è trattata come prima, a sezione piena.
- **Cambiare core cambia la massa** della linea: il compound resta quello, cambia ciò che ci sta
  dentro. Massa, velocità e grafici si ricalcolano subito.
- **File vecchi:** fino al 18/11 il numero nel file era la densità della linea vista come corpo
  unico. All'apertura (app e CLI) viene convertito **una volta** nel compound che dà la **stessa
  massa totale** per ogni materiale, e il file è segnato `DensityIsCompound`. La barra di stato lo
  dice; salvando la conversione resta. Il 19/11 tutta la cartella Projects è stata convertita con
  `flyline convert-compound <cartella>` (backup `FlyLineProfiler/backup_prima_del_compound_2026-11-19.zip`):
  24 progetti con core convertiti, 116 senza core solo segnati. Massa totale invariata
  (scarto ≤ 0.24 % sui file IsoSink, 0.00 % sugli altri).
- **Compensate col core:** per far andare veloce una sezione sottile a massa costante la si
  stringe verso il core, e il coating che resta deve essere sempre più denso. Il compound ha quindi
  un **tetto, 2.0 g/cm³** (valore confermato da Stefano il 19/11): la fetta che ci arriva
  resta a 2.0 e va più lenta del target, con avviso a fine Compensate (insieme al minimo 0.88). Un
  secondo avviso segnala un **coating più sottile di 0.10 mm per lato** (confermato da Stefano): lì la linea
  è stretta quasi sul core e può non essere costruibile — core più sottile o target più lento.
- **Avviso core in fase di disegno (20/11):** sotto il selettore del core compare in rosso
  "Core too thick" quando nel punto più sottile della linea (nodi, segmenti, fette dei file IsoSink) restano
  meno di 0.10 mm di coating per lato, con il core massimo ammesso lì (**Ø minimo − 0.20 mm**). La linea
  finita può scendere fino a **0.60 mm** (Stefano): il core si sceglie di conseguenza (punta 0.80 ⇒ 12 lb,
  0.92 ⇒ 17 lb, 1.02 ⇒ 20 lb, 1.10 ⇒ 25 lb; sotto 0.80 nessun core a catalogo).
- **Analisi di lancio (`flyline analyze`, FlyLinePhysics):** usa la **massa finale** della linea,
  qualunque sia la sua composizione: massa per metro m(x) e diametro D(x), con il core dentro. Il
  ρ·d è la densità vera della sezione (m/A) per D, non quella del compound.
- Effetto tipico: Bellaria #8 Opt.2 (core 17 lb, 1.06), compound 1.025 → 1.00; punta
  0.39 → 0.48 in/s, corpo 0.62 → 0.36 in/s.

### Full Line vs Shooting Head
- **Full Line**: attiva la colonna "Head" nella tabella segmenti
- Il CoM e i calcoli AFTMA usano solo i segmenti testa quando attivo

### Mappa Velocità Affondamento
- **View ▾ → Sink map** → sovrappone una heatmap colorata al profilo
  - **nel PDF (dal 18/11/2026)**: va chiesta esplicitamente. A ogni ⬇ Export ▾ → PDF una domanda chiede
    *"Include the sink speed map in the PDF?"* (Sì / No / Annulla, predefinito **No**); non dipende più
    dalla spunta Sink map sullo schermo. Con Sì il documento finisce con una **sezione a parte**,
    *"3 · SINK SPEED MAP — local sink speed along the line"* nei file IsoSink (dopo le tabelle 1 e 2), senza
    numero negli NC (dopo la tabella dei segmenti). È un grafico separato, per non mescolare i colori
    con quello dei materiali: il profilo colorato per velocità locale (blu = più lenta, rosso = più
    veloce su questa linea), con sotto la barra dei colori e la scala in in/s (minimo, centro,
    massimo). Una riga spiega il modello: ogni sezione come cilindro isolato del suo diametro e della
    sua densità; la linea intera, unita, affonda a una sola velocità intermedia. Titolo e grafico non
    vengono mai separati fra due pagine. Anche la CLI: `flyline pdf file.flp --sinkmap`
- Colore = velocità locale relativa (blu=lento → rosso=veloce)

---

## 6b. Linea esistente — vista Scan (fotografia)

**Scan = linea esistente, Design = progetto** (Stefano, 21/12/2026). Nella vista Scan, sotto il grafico, il pannello
**Existing Line** fa la "fotografia" della linea esistente: profilo dallo scan, densità dalla bilancia, velocità di
affondamento teorica. Tutto è salvato nel file a parte (`MeasuredLine`), **indipendente dal progetto** (compound,
core, ugelli e zone del Design Mode non vengono toccati, e viceversa).

**Densità (⚖ From weight… del pannello)** — la linea è un **corpo omogeneo** per materiale: densità **dell'assieme**
(compound + core), ρ = m / V con **V dalla scansione** (π/4·D² integrato sui punti misurati, senza smoothing). Il core
non entra. I nodi del progetto, se ci sono, servono solo come **controllo** (volume dai nodi e differenza in %, avviso
oltre ±2%). Scelte:
- **Whole line analysed** — tutta la linea pesata intera (il tratto *Analyse from … to …*, di norma tutto lo scan);
- **Head and running line weighed separately (two materials)** — per le linee con testa di densità diversa dalla
  running line. Una sola pesata dà solo la **media** (una equazione, due incognite): servono **due pesate separate**
  (pezzi staccati). **Prima** si scrive nel pannello dove finisce la testa (*Head ends at*), poi nella finestra si danno solo i due pesi:
  la testa va dall'inizio al confine, la running line dal confine alla fine. Senza *Head ends at* la scelta è spenta e lo dice. Se le due densità differiscono di ≤ 0.02 g/cm³ diventano un materiale solo.
  Massimo due materiali: le linee con più tratti di densità sono linee compensate, cioè progetto.
**Inizio, fine e confine della testa si indicano solo nel pannello** (31/12/2026); la finestra chiede solo che cosa si è pesato e quanto. Per un
solo spezzone pesato (prima *Stretch of the scan*): *Analyse from … to …* sullo spezzone, pesata, poi **↔ Whole scan** (la densità resta).
**Cambiare un peso (28/12/2026):** riaprendo **⚖ From weight…** ci sono già tipo di pesata e pesi registrati: si corregge la
cifra e Apply. Se il peso era stato preso su un tratto diverso da quello analizzato ora (nodo tolto dopo), un avviso lo ricorda.
Avvisi: scan che non copre il tratto, buchi > 3 cm. Le pesate (tratto, peso, volume, differenza coi nodi) vengono
registrate e compaiono nella fotografia e nel PDF.

**Campi del pannello (23/12/2026).** In alto tre riquadri grandi: **AFTMA #** (verde: la classe col peso standard più
vicino alla massa dei primi 30 ft dalla punta, con i grani misurati, il peso nominale della classe e la differenza, e il
peso dichiarato se la linea d'archivio lo ha), **Density** e **Sink speed**. Sotto, i valori in caselle con etichetta,
raggruppati per sezione: *Profile* (lunghezza, Ø min–max, volume, baricentro, fine testa), *Mass* (intera, primi 30 ft,
testa, running line), *Density* (per tratto e pesate), *Sink speed* (corpo rigido intero/testa/running, intervallo
locale). Un asterisco sui 30 ft = scan più corto di 30 ft (classe calcolata su tutto lo scan).

**Head ends at [cm]** — dove finisce la testa; si può scrivere anche prima della pesata. Con un materiale solo dice quale parte riportare come
testa (vuoto = nessuna testa). Se testa e running line sono state pesate separate è il punto del taglio: spostandolo le due densità
**si ricalcolano** dagli stessi pesi. Di sola lettura solo se le due densità non hanno pesate registrate (linee importate). **✕ Clear** toglie
densità e pesate, non il confine né inizio e fine. Sul grafico dello scan il confine è una linea arancione tratteggiata.

**Analyse from … to … [cm] (28/12/2026)** — quale tratto dello scan **è la linea**: serve a lasciare fuori un nodo di giunzione o
un'asola a un estremo. Si regola quando si vuole, anche su una linea già archiviata, in tre modi: scrivendo le due posizioni
(Invio), **trascinando la maniglia** di un estremo sul grafico (scatto di 1 cm), o col **tasto destro → ✂ Cut here, keep the left/right part**.
- Con **RX acceso** maniglie e *Cut here* non ci sono e il grafico mostra lo scan intero: un avviso arancione accanto alle caselle
  e nel menu del tasto destro lo ricorda (30/12/2026). Premere **STOP** a scan finito
- La parte in eccesso **sparisce dal grafico**, come nei pezzi dei prototipi (§13), e la vista si riadatta alla linea (se si è ingrandito
  un estremo lo zoom resta). Mentre si trascina, la forma originale compare tratteggiata: tirando indietro la maniglia si recupera
- Lo scan **non viene tagliato**: i punti esclusi restano salvati (ed *Export CSV* li contiene); **↔ Whole scan** li rimette
- Lunghezza, Ø, volume, massa, 30 ft/AFTMA, baricentro, velocità, Sink Map, PDF ed elenco dell'archivio usano solo il tratto scelto;
  così anche *Fit from Scan* e *New project from this line*. I 30 ft partono dall'inizio del tratto. Le posizioni restano quelle dello scan
- La **densità non cambia**: viene dalla pesata, che ricorda il proprio tratto. Per rifarla sul tratto scelto: ⚖ From weight… col peso
  della linea **senza** il nodo
- In una linea d'archivio, **Save** per conservare la scelta. Cancellando lo scan l'estensione si azzera

**La fotografia** (campi a sinistra; a destra la **Sink Map** — il profilo colorato per velocità locale come nel progetto, grigio = floating; passando col mouse mostra posizione, Ø e velocità in quel punto. Dal 23/12/2026 il grafico delle velocità in in/s non è più nel pannello, era la stessa informazione, ma resta nel PDF dell'analisi; si aggiorna con l'acqua e quando arrivano nuovi punti):
- densità e pesate; profilo: lunghezza, Ø min–max, volume;
- massa totale (g e grani), testa e running line, **primi 30 ft → classe AFTMA** (dalla punta; se lo scan è più corto
  lo dice), baricentro;
- **velocità di affondamento teorica** (acqua dolce/salata e temperatura del pannello, le stesse del progetto):
  - **corpo rigido** (il tratto come un corpo solo a una velocità di equilibrio, come la colonna Sink del progetto):
    linea intera, e con la testa indicata testa e running line;
  - **locale**: ogni punto dello scan come cilindro isolato del suo diametro e della sua densità — dice dove la linea
    affonderebbe più veloce o più lenta, non come si muove;
  - una velocità negativa (il tratto è più leggero dell'acqua) è sempre scritta **floating**, mai come numero
    negativo — nel testo, nei riquadri e nel PDF; nel grafico i tratti che galleggiano stanno a 0 (verde acqua per la
    curva locale, tratteggiate le linee di corpo rigido). Sono valori di modello, non misure.
- in cima al pannello e al PDF due **riquadri evidenziati**: arancione **DENSITY** (densità dell'assieme, o testa ·
  running line) e blu **THEORETICAL SINK SPEED** (linea intera · testa · running line, con l'acqua scelta).

**⬇ Export ▾ → PDF — analysis sheet…** — scheda A4 orizzontale della linea esistente (in inglese): profilo misurato, densità e tabella
delle pesate, massa/AFTMA/baricentro, velocità teoriche e grafico. Dal 28/12/2026 il profilo è disegnato come un corpo
pieno (ombreggiatura grigia e tratteggio diagonale, senza significato numerico): la velocità sta solo nel grafico in basso. Non è il foglio per il costruttore.
**✕ Clear** — dimentica densità e pesate della linea misurata (lo scan resta).

> La densità dipende molto dal diametro misurato (volume ∝ D²): 0.01 mm su 1.00 mm sposta la densità del 2%. Usare
> scan fatti col lettore attuale.

---

## 6c. Archivio delle linee (🗄 Line Archive)

**Impostazione (Stefano, 21/12/2026):** da una parte l'**archivio delle linee scansionate**, la banca dati delle linee
esistenti (di altri produttori, o RazorBlade scansionate per la verifica post-produzione) da cui attingere anche per
progettare; dall'altra i **progetti RazorBlade** (.flp, Design Mode, invariati) che servono alla produzione. Una linea
dell'archivio può essere il **template** di un nuovo progetto.

**Dove sta:** un database SQLite, `Documenti\FlyLineProfiler\Archive\LineArchive.db`, solo su questo PC. A ogni avvio
(al primo uso dell'archivio) ne viene fatta una copia in `Archive\Backups` (tenute le ultime 20). Non metterlo in una
cartella sincronizzata (OneDrive/Dropbox) mentre l'app è aperta. Ogni linea si esporta e si importa anche come file
singolo `*.rgline` (JSON). La variabile d'ambiente `RAZORGAUGE_ARCHIVE_DIR` sposta la cartella (prove).

**Cosa contiene ogni linea:** marca, modello, taglia, tipo, provenienza (*Competitor* / *RazorBlade – production check* /
*RazorBlade – prototype*), colore, fornitore, lotto/matricola, progetto RazorBlade di riferimento (.flp), valori
dichiarati dal produttore (peso in grani, lunghezza testa, lunghezza totale, affondamento, altro), note, data di scan;
poi lo **scan**, le **pesate e la densità** (come nel pannello Existing Line, §6b) e l'acqua. Lunghezza, Ø, massa, 30 ft
→ AFTMA e velocità teoriche sono ricalcolati a ogni salvataggio e mostrati nella lista.

**Finestra Line Archive** (pulsante 🗄 Line Archive nella barra del progetto):
- lista con ricerca (marca, modello, taglia, tipo, colore, fornitore, lotto, note…) e filtro per provenienza; colonne
  ordinabili (lunghezza, ρ, massa, 30 ft, AFTMA, affondamento — "floating" se galleggia). L'affondamento teorico ha due
  campi (dal 28/12/2026): con due densità **Sink line/head** è la testa e **Sink running** la running line; con densità
  uniforme è compilato solo il primo, per la linea intera. All'apertura l'ordine è per
  **data di scansione, dalla più recente**; anche nella scelta della linea di riferimento di un progetto;
- a destra la **fotografia** della linea selezionata: riquadri densità e velocità teorica, profilo, **Sink Map**
  (il profilo ± Ø/2 colorato per velocità locale come nel progetto: blu = più lenta, rosso = più veloce su quella
  linea, barra in in/s; i tratti che galleggiano in grigio con la scritta *floating*), confronto con i valori dichiarati (es. "weight 330 gr (measured head 335 gr, +5)"); selezionando
  **più linee** i loro profili si sovrappongono;
- **🔬 Open as analysis** (anche doppio clic) — apre la linea in una scheda analisi (icona 🔬 nel titolo; se la scheda
  in vista è vuota, usa quella): si pesa (⚖ From
  weight), si cambia la testa o l'acqua, si fa il PDF; **Save** (o Ctrl+S) riscrive nell'archivio;
- **📐 New project from this line…** — nuova scheda progetto con la linea come riferimento: copia dello scan (contorno
  magenta, sola lettura), nodi tracciati in automatico, densità misurata a disposizione del ponte.
  Poi: scegliere il core, quindi **Reference ▾ → Copy its density** (§6, metodo 1b) per avere il compound; Save per salvarlo. Il progetto ricorda da
  quale linea è nato (`TemplateLineUid` nel .flp); la linea in archivio non cambia;
- **🔗 Link to project…** (dal 28/12/2026) — collega in qualsiasi momento una o più analisi a un progetto (.flp): la colonna
  **Project** ne mostra il nome e la ricerca lo trova. Se il legame c'è già, il pulsante diventa **🔗 Project ▾**: apri il
  progetto, scegline un altro, togli il legame. Nell'analisi aperta è in **Use this line ▾**, che mostra il nome del progetto collegato. Il legame sta
  solo nell'archivio (il .flp non cambia) e usa il percorso del file: se il progetto viene spostato o rinominato va ricollegato.
  Nel **progetto aperto** il pulsante diventa **Compare · N 🔬 ▾** ed elenca le analisi collegate con data, peso e
  affondamento: ognuna si può sovrapporre al disegno o aprire nella sua scheda (§12);
- **🗑 Delete…** (o tasto **Canc**, o tasto destro) — cancella le righe selezionate, anche più di una (Ctrl/Maiusc + clic), dopo
  conferma. Una copia di ogni linea va in `Archive\Deleted`: **Import line…** la rimette in archivio. Se la linea è aperta in una
  scheda, lo scan resta lì e si può salvare di nuovo;
- **tasto destro** su una riga: tutte queste azioni in un menu;
- **Details…**, **📄 PDF…**, **Export…** (una o più linee in *.rgline);
- **⇪ Import .flp files…** — migrazione (vedi sotto); **Import line…** — file *.rgline (stessa linea già presente:
  chiede se sostituirla).

**Salvare uno scan nuovo:** in un'analisi, **Save** (o Ctrl+S) chiede i dati della linea e
la mette in archivio; da quel momento la scheda è legata a quella linea (Save aggiorna l'archivio, **Details…** riapre i
dati). Senza densità chiede conferma (in archivio va solo il profilo; si pesa e si salva dopo). I nodi di progetto
eventualmente disegnati in una scheda d'archivio **non** vanno nell'archivio: un progetto si salva come .flp.

**Migrazione dei vecchi .flp (lista di revisione):** elenca tutti i .flp con uno scan, precompilati — marca = prima
cartella ("Razorblade" → RazorBlade), modello = nome del file, taglia da "#n", provenienza RazorBlade *production check*
se il nome contiene "real", altrimenti *prototype*; gli altri *Competitor*. Scrivendo a mano RazorBlade come marca (file fuori dalla cartella Razorblade) la provenienza passa da *Competitor* a *prototype* (o *production check*); il marchio si salva sempre scritto "RazorBlade", in qualsiasi modo lo si digiti. Si spuntano quelli che sono linee esistenti, si
correggono i dati (marca e modello obbligatori) e **Import ticked**. Partono non spuntati: già importati, copie di
backup, e **scan identici** già presenti in un altro file (es. le varianti di progetto disegnate sullo stesso scan). Si
copiano solo scan, densità misurata, acqua e note: **i .flp non vengono modificati** e restano progetti.

> Correzione trovata con le prove dell'archivio (21/12): i pulsanti Fresh/Salt del pannello Existing Line e
> Floating/Neutral/Sinking avevano un nome di gruppo fisso, condiviso fra tutte le schede della stessa finestra: due
> schede con acqua diversa si rimbalzavano il valore all'infinito (blocco dell'app). Ora ogni scheda ha i suoi.

---

## 7. Compensazione del Profilo (NC → IsoSink)

La compensazione risolve il problema fisico: sezioni di diametri diversi affondano a velocità diverse. Il profilo compensato, chiamato **IsoSink**, modifica i diametri affinché ogni sezione affondi alla stessa velocità target.

> **Nome (dal 28/12/2026):** tutto ciò che riguarda una linea compensata si chiama **IsoSink** (prima "C"):
> file, pulsante di creazione, messaggi, grafico e PDF. I file già salvati col vecchio nome `… C X.XXips.flp`
> si aprono e si rigenerano come prima; l'app non li rinomina, e rigenerarli scrive un file nuovo col nome
> secondo la regola qui sotto, accanto al vecchio.

### Nomi dei file (dal 28/12/2026)
`<nome commerciale> <affondamento>ips [IsoSink] #<AFTMA>.flp`, per esempio `Bellaria Special Opt.2 1.00ips IsoSink #7.flp`.
- Il **nome commerciale** comprende versione e opzione (`Opt.2`, `V.2`); una linea galleggiante ha `Floating` al posto della velocità
- Compensate e i generatori di famiglia **sostituiscono** il pezzo che cambia (velocità o classe), non lo accodano più. Leggono
  anche i nomi vecchi, in qualsiasi ordine: da `… Opt.2 #7 0.50 ips #7 1.00ips` si ottiene `… Opt.2 1.00ips IsoSink #7`
- La classe è quella scritta nel nome. Se manca non viene aggiunta: le linee che non si vendono per classe, come le ST27, restano senza `#`
- Con 2 o 3 ugelli dopo `IsoSink` c'è `2noz` / `3noz`. Una nota finale fra parentesi, come `(real)`, resta in fondo
- Una variante che avrebbe lo stesso nome del progetto aperto **non viene scritta** (lo dice il messaggio finale)
- Il PDF ha lo stesso nome del progetto, senza più i suffissi `_NC` / `_IsoSink`

**Non esiste una "vista IsoSink" nella finestra di lavoro.** Compensare non trasforma il progetto aperto: calcola il profilo e lo **scrive subito in un file separato**, esattamente come fanno i generatori di famiglia. Il design NC aperto resta identico a prima (nemmeno il flag di modifica cambia). I toggle "Show C" / "Show NC" e lo slider Target in toolbar non esistono più.

### Workflow
1. Impostare la densità del materiale (sezione 6)
2. Verificare che la linea sia classificata come "Sinking"
3. **Salvare il progetto** — il file IsoSink prende il nome da quello del progetto
4. **Generate ▾ → ⚖ IsoSink…** (nel resto del manuale: *Compensate*)
5. Nel dialogo, scegliere la velocità target con lo slider (min/max mostrati come numeri ai lati) e il **numero di ugelli** (2, 3 o 4), poi premere **Create IsoSink file**
6. Il messaggio finale riporta **nome e cartella** del file IsoSink scritto e chiede se aprirlo (dal
   16/11/2026). **Yes**: il file IsoSink si apre in una **nuova scheda** accanto all'NC, che resta aperto
   così com'era. Se quel file IsoSink è già aperto in una scheda, viene mostrata quella e ricaricata da
   disco, perché il file è appena stato riscritto; se ha modifiche non salvate, prima chiede.
   **No**: resta sull'NC, e il file IsoSink si apre quando serve con Open o Recent

### Dialogo Compensate
- Il range dello slider è la velocità di affondamento più lenta e più veloce già raggiunta dalle sezioni attuali: qualsiasi target al suo interno è ottenibile cambiando solo la densità
- **Nozzles (materials): 2 / 3 / 4**: quanti materiali reali può usare la compensazione (dal 16/11/2026; prima sempre 4). Accanto a ogni scelta lo scarto di velocità dal target della linea che verrebbe scritta: **worst** (slice peggiore, ±in/s) e **mean** (media), ricalcolati quando lo slider si ferma. Meno ugelli = estrusione più semplice, scarto maggiore. L'ultima scelta viene ricordata
- Il nome del file che verrà scritto è mostrato dal vivo: `Nome X.XXips IsoSink #N.flp` con 4 ugelli, `Nome X.XXips IsoSink 3noz #N.flp` / `… 2noz #N.flp` con meno, così file alla stessa velocità con ugelli diversi non si sovrascrivono
- Se il file esiste già viene chiesta conferma di sovrascrittura
- Se il design ha **zone con materiale proprio** (sezione 5), il dialogo avvisa prima: la compensazione fisica risolve tutta la linea a partire dal materiale base M1 e dai diametri disegnati, quindi i materiali di zona **non** finiscono nel file IsoSink

### Compensazione vincolata a 2–4 materiali reali (non un continuo teorico)
La soluzione fisica pura vorrebbe una densità diversa a ogni centimetro — impossibile da
realizzare (nessun produttore ha un numero illimitato di ugelli). Il calcolo procede in due passi:
1. **Soluzione ideale continua**: densità e diametro risolti insieme, slice per slice (~1cm),
   per centrare esattamente la velocità target ovunque — è solo un passaggio interno, non quello
   che finisce nel file
2. **Vincolo ai materiali reali**: le densità ideali vengono raggruppate (k-means) nel **numero
   di materiali scelto nel dialogo** (2, 3 o 4: con 4 la precisione è massima, con meno
   l'estrusione è più semplice). Ogni slice prende il materiale più vicino, mentre il
   **diametro resta esattamente quello della soluzione continua ideale**: non viene mai ritoccato
   in funzione del materiale assegnato

Il diametro non viene corretto perché qualsiasi correzione legata al materiale (anche quella a
massa costante ρ·d² = cost. usata per le zone, §5) **salta** dove salta l'assegnazione del
materiale: la densità ideale è continua, ma il materiale più vicino cambia di colpo, e il diametro
con lui — producendo un gradino visibile proprio dove due materiali si incontrano. Lasciando il
diametro intatto il taper resta continuo ovunque, confine tra materiali compreso.

3. **Transizione fra ugelli di 30 cm**: dove un ugello passa al successivo la densità non cambia
   di colpo ma va **linearmente** da un materiale all'altro su 30 cm, centrati sul punto di
   cambio (in estrusione un ugello si chiude mentre l'altro si apre). Una transizione prende al
   massimo metà di ciascun tratto vicino, quindi anche un tratto più corto di 30 cm conserva un
   pezzo di materiale puro. Il diametro non cambia; la velocità nella transizione sta fra quelle
   dei due materiali. Nel file IsoSink:
   - **disegni (dal 16/11/2026)**: la transizione **non è disegnata**. Grafico e PDF mostrano un
     cambio d'ugello netto, tratteggiato, a metà della rampa: la prima metà va all'ugello prima,
     la seconda all'ugello dopo (fascia NOZZLE, tabella NOZZLES, colore del profilo). Nel PDF,
     riquadro NOZZLES · DENSITY, una **nota** dice che a ogni cambio d'ugello la densità passa
     linearmente da un materiale all'altro su 30 cm centrati sul confine tratteggiato. Masse e
     velocità per ugello restano calcolate dalle densità reali delle slice, rampa compresa
   - tabella Segments: una riga per transizione, con la densità media (pesata sulla massa)
   - un pezzetto di materiale puro più corto di 2 cm rimasto fra una rampa e il confine di un taper
     (es. "S8 1 cm") non fa riga a sé: viene unito alla riga della rampa accanto, nello stesso taper
     (dal 18/11/2026). La massa della riga resta la somma delle sue fettine reali

Risultato: **forma del taper perfettamente liscia**, e la velocità di affondamento diventa
un'**approssimazione** del target invece che un valore esatto ovunque — assorbe interamente
l'errore di discretizzazione. Lo scostamento peggiore viene mostrato nel messaggio di conferma
dopo il salvataggio. È il compromesso scelto deliberatamente: si accetta uno scarto di velocità
maggiore pur di non avere mai un salto di diametro.

### Ugelli nel file IsoSink
- M1–M4 del file IsoSink vengono popolati con le densità reali usate (più gli ugelli colore, vedi sotto);
  gli ugelli in più restano vuoti (ρ = 0)
- **Colori (dal 16/11/2026)**: ogni ugello è un compound, cioè **una densità in un colore**. Se il
  progetto NC ha zone colore (ugello di colore diverso da M1), il file IsoSink le conserva **quando ci
  stanno in 4 ugelli**: servono tanti ugelli quante coppie (densità, colore) distinte ci sono lungo
  la linea. Una zona colore che cade tutta su una densità costa un ugello, una che ne attraversa due
  ne costa due. Per questo, con zone colore, il dialogo parla di **densità** (2/3/4) e la colonna
  **colors** dice quanti ugelli servirebbero: `✓ 4 nozzles`, oppure `✗ needs 5`, e in quel caso il
  file IsoSink viene di un colore solo (M1), con un avviso prima di scriverlo
  - ordine degli ugelli nel file IsoSink: prima le densità del colore base (M1 = la più leggera), poi quelle
    colorate, nell'ordine in cui compaiono lungo la linea
  - due ugelli possono avere la stessa densità e differire solo nel colore; il cambio di colore è
    netto, al confine della zona NC (al cm); le rampe di densità prendono il colore della zona in
    cui cadono
  - Phantom ExtraHover V.2 (arancione 1900–2050 cm): con 2 densità servono 3 ugelli, con 3 ne
    servono 4 (colore conservato), con 4 ne servirebbero 5 (un colore solo)
- **Densità degli ugelli a 2 decimali (dal 18/11/2026)**: è la precisione con cui le densità vanno
  date al produttore del compound. I centri del k-means vengono arrotondati a 2 decimali **alla
  sorgente**, quindi slice, file IsoSink, ugelli, legenda, PDF e anteprima degli scarti nel dialogo usano
  tutti la densità che verrà davvero estrusa. Ovunque le densità sono mostrate a 2 decimali (label
  `ρ X.XX`). Le rampe di transizione restano valori intermedi, non sono materiali
- **Densità che coincidono a 2 decimali**: se due materiali, arrotondati, hanno la stessa densità
  vengono **fusi in uno**: la linea ha una densità in meno di quelle scelte. Non è mai silenzioso:
  - nel **dialogo Compensate**, sotto la tabella, un avviso arancione per la scelta selezionata:
    `⚠ 4 densities chosen, but at 2 decimals only 3 are distinct (1.02 / 1.03 / 1.04 g/cm³)…` —
    cioè quella scelta costa una coda multidensità ma rende come una con meno densità — e quanti
    ugelli restano **liberi, utilizzabili per differenziare i colori**
  - lo stesso avviso nel **messaggio finale** dopo il salvataggio del file IsoSink
  - **aprendo un file IsoSink** generato prima del 18/11/2026 (densità a 3 decimali), se due ugelli hanno
    densità diverse che a 2 decimali risultano uguali (es. 1.016 e 1.020 → 1.02) compare l'avviso
    "Nozzles with the same density", che chiede **"Regenerate it now?"**. Con **Sì** il progetto NC
    si apre in una nuova scheda e parte ⚖ Compensate… già impostato con la velocità e il numero di
    densità del file IsoSink; si conferma nel dialogo e si sovrascrive il file IsoSink (o se ne crea uno nuovo, se il vecchio si chiama ancora ` C `). Il progetto NC è
    ricavato dal nome solo per i file vecchi (`<progetto> C 0.50ips[ 3noz].flp` → `<progetto>.flp` nella stessa
    cartella); se non c'è (rinominato o spostato) viene chiesto di sceglierlo.
    Due ugelli con densità **esattamente** uguale e colore diverso sono invece voluti (vedi Colori)
- Le **zone del file IsoSink** vengono ricostruite da dove sta davvero ciascun materiale (M2–M4; M1 è la
  base dove non c'è zona). Le zone del progetto NC **non** vengono copiate: il grafico colora per
  zona, e una zona NC rimasta lì dipingeva un materiale sbagliato
- Gli ugelli del progetto NC aperto non vengono toccati: colori, label e densità tornano esattamente com'erano
- I file IsoSink generati prima del 3/11/2026 possono avere ancora zone NC copiate; quelli fra il
  3/11 e il 18/11/2026 hanno densità a 3 decimali: rigenerarli con ⚖ Compensate… dal file NC

### Nomi dei taper
I nomi automatici `S1`, `S2`, … seguono sempre l'ordine lungo la linea: inserendo o togliendo un
nodo vengono rinumerati, senza buchi né doppioni. Un nome scritto a mano nella colonna Name (per
esempio "Belly") viene mantenuto. Due tratti consecutivi con lo stesso nome scritto a mano vengono
trattati come un solo taper nel file IsoSink: evitarlo.

### Foglio di progetto: forma, ugello e colore separati
Il documento per il produttore (PDF, in inglese) e il grafico del profilo compensato tengono
distinte tre informazioni, che non si sovrappongono mai:
- **SHAPE (taper S)** — dove cambia la pendenza. Linee verticali **continue**, catena di quote
  sopra il profilo, etichette Ø solo a questi punti, fascia **TAPER**. Dal 16/11/2026 nella fascia
  è scritto anche il nome dei tratti corti di punta (S1 da 30 cm, S2 da 55 cm su 36 m): prima il nome
  compariva solo sopra il 2 % della lunghezza, ora con lo stesso spazio delle sigle M; nei tratti
  ancora più stretti il nome è scritto più piccolo
- **NOZZLE · DENSITY (ugelli M)** — quale compound si estrude dove. Fascia **NOZZLE** sotto il
  profilo: ogni ugello ha un grigio e un tratteggio propri (M1 pieno, M2 `///`, M3 incrociato,
  M4 a punti), la densità scritta sotto e la sua catena di quote; confini **tratteggiati**; le
  transizioni da 30 cm non sono disegnate (solo la nota nel PDF, vedi sopra)
- **COLOR** — il pigmento vero. Il profilo è disegnato **solo** nel colore reale della linea;
  fascia **COLOR** con il codice esadecimale

Nel PDF: riquadro riassuntivo SHAPE / NOZZLES · DENSITY / COLOR sopra il grafico, legenda degli
stili di linea sotto, schede ugello (motivo + densità + colore) e **due tabelle**:
1. **TAPER** — solo geometria: inizio, fine, lunghezza, Ø, pendenza, testa/running (fino a 20 tratti resta intera su una pagina)
2. **NOZZLES** — solo materiale: ugello (le transizioni sono divise a metà fra i due vicini), da/a, lunghezza, densità, colore,
   massa, velocità; totale di massa uguale a quello del piè di pagina

**Lingua del PDF**: in "⬇ Export ▾ → PDF — design sheet", nel menu *Tipo file* della finestra Salva si sceglie
*PDF — English*, *PDF — 中文* (cinese semplificato) o *PDF — English + 中文* (bilingue: il cinese
sotto l'inglese; nelle celle delle tabelle sulla stessa riga). L'ultima scelta viene ricordata.
Cambia solo il PDF, l'app resta in inglese. Numeri, unità, codici colore, M1–M4, S1–S10 non
cambiano; note e laser mark escono come scritti. Per i caratteri cinesi si usa Microsoft YaHei
(presente in Windows). Da CLI: `flyline pdf <file> --lang zh` (oppure `en`, `en+zh`).
La traduzione dei termini tecnici è una prima stesura: va fatta rivedere dal produttore.

Massa e testa del PDF vengono calcolate dalle fette a piena precisione: le righe raggruppate della
tabella Segments (una per tratto di materiale **e** di taper) servono solo a schermo.

### IsoSink e NC sono due file distinti
- Il file IsoSink ha la **propria geometria indipendente**, salvata alla **piena risoluzione di calcolo**
  (un nodo ogni ~1cm), ciascun nodo con la propria densità reale in `SegmentMetadata` — non la
  geometria NC con una "ricetta" da rieseguire. Riaprirlo non richiede il file NC di origine né
  alcun ricalcolo. La geometria salvata è esattamente quella calcolata: non viene mai semplificata
  o raggruppata prima di scriverla su disco
- Il **raggruppamento è solo una questione di visualizzazione**: la tabella Segments e il PDF
  mostrano una riga per zona di materiale (slice consecutive con la stessa densità reale unite in
  un'unica riga), quindi restano leggibili come una tabella NC normale invece di elencare centinaia
  di righe da 1cm. Il grafico, i totali e ogni calcolo continuano a leggere i dati completi
- Il file NC salva solo il proprio profilo, a densità unica (più le eventuali zone a materiale
  proprio) — resta sempre "puro" e ricompensabile. Salvare l'NC **non** genera più alcun file IsoSink
- Il file compensato è **bloccato** (`IsCompensatedDerivative`): la voce IsoSink di Generate ▾, i
  controlli densità e le densità di tutti gli ugelli (M1–M4) sono disabilitati. Per cambiare la compensazione si
  torna al file NC originale e si ricompensa da lì

---

## 8. Grafico Analisi Massa

Visibile solo in Design Mode, sotto il grafico principale.

| Elemento | Significato |
|---|---|
| Barre **rosse** | Segmenti della testa |
| Barre **blu** | Segmenti di running line |
| **◆ diamante** | Centro di massa del singolo segmento |
| **Linea tratteggiata colorata** | Centro di massa totale (colore = taper character) |
| **Linea gialla tratteggiata** | Limite 30 ft AFTMA (914.4 cm) |
| **Curva verde** | Peso cumulativo scalato sull'asse |

---

## 9. Badge AFTMA

Mostrato nella status bar in basso a destra:

```
AFTMA  LW 5   142.3 gr   ✓
```

- **LW**: Line Weight AFTMA (1–14)
- **X.X gr**: peso dei primi 30 ft (914.4 cm) in grains
- **✓/✗**: entro ±6 gr dalla classe nominale
- Se è attiva una zona con densità propria (sezione 5), il peso tiene conto della vera densità di quella zona invece di assumere materiale uniforme su tutta la linea — stesso calcolo usato dalla generazione famiglia (sezioni 10-11)

---

## 10. Generazione Famiglia Pesi Linea (#1–#14)

Dato un profilo disegnato (o ricostruito da scan), è possibile generare automaticamente le varianti dello stesso profilo per le altre classi AFTMA (#1–#14), mantenendo la stessa forma di taper e lo stesso materiale.

> **Una finestra sola (31/12/2026):** **Generate ▾ → Family of lines…**. In alto si sceglie che cosa cambia da una linea all'altra: **Line class (#)**
> (questa sezione), **Sink speed** (§11) o **Density** (§11b). Passando da una all'altra ogni elenco resta com'era; la finestra si riapre
> sull'ultima scelta usata e il pulsante dice quante linee verranno generate (*Generate 3*).

> **Messaggio finale** (uguale per i tre casi), dal 16/11/2026: elenca i file scritti, riporta **la cartella** e chiede se aprirli. Con
> **Yes** ogni file si apre in una propria **nuova scheda**, nell'ordine di generazione, e il design
> di partenza resta aperto. Un file già aperto in una scheda viene mostrato e ricaricato da disco
> invece di essere aperto una seconda volta. Lo stesso vale per il file IsoSink di ⚖ Compensate.

### Come funziona
- **Generate ▾ → Family of lines… → Line class (#)**: una checkbox per ciascuna classe #1–#14; la classe corrente del progetto è disabilitata
- Per ogni classe selezionata, **tutti** i diametri della linea (testa, transizione e running line) vengono scalati con lo stesso fattore, a parità di lunghezza — è quello che preserva la "forma" del profilo, running line inclusa
- Il fattore di scala si ricava in forma chiusa (la massa nei primi 30 ft scala esattamente come il quadrato del fattore, a parità di lunghezze), quindi **ogni classe è sempre raggiungibile**, per costruzione
- Nessuna posizione cambia (le lunghezze dei segmenti restano identiche), quindi zone ugello e laser mark non hanno bisogno di essere riposizionati
- La densità (materiale) non viene mai toccata — resta identica in ogni classe generata, zona a densità propria compresa (se presente, viene correttamente pesata invece di essere ignorata)

### File generati
Ogni classe selezionata produce un nuovo file `Nome [X.XXips] #N.flp` accanto al progetto originale (che deve essere già stato salvato in precedenza). Il progetto originale non viene mai modificato.

---

## 11. Generazione Famiglia per Velocità di Affondamento

L'opposto della generazione per peso linea (§10): stessa geometria (stesso taper, stessa classe AFTMA), densità uniforme diversa per ogni velocità di affondamento target.

### Come funziona
- **Generate ▾ → Family of lines… → Sink speed**: uno slider da **Floating** a **10.0 in/s**
- Si trascina lo slider sulla velocità desiderata e si preme **+ Add to list**; si ripete per ogni variante voluta, poi **Generate**
- Dal 16/11/2026 lo slider scatta a **passi di 0.05 in/s**: prima era continuo e su 0–10 in/s ogni pixel valeva circa 0.03, quindi un valore tondo come 0.70 non si centrava. Sotto lo slider c'è una **casella** dove scrivere la velocità esatta (es. 0.72, accetta anche la virgola, 0 = Floating); con Invio la velocità viene aggiunta alla lista
- Per ogni velocità, densità (uniforme) e diametro (fattore di scala uniforme su tutta la linea) vengono risolti **insieme**: la densità si ricava con lo stesso metodo di "Set from ▾ → Sink speed wanted…" (`SinkingSpeedCalc.DensityForTargetSinkSpeed`), il diametro si scala per compensarla in modo che la **massa nei primi 30 ft resti identica a quella della linea sorgente** — nessuna compensazione per-slice, ma nemmeno densità libera di far variare il peso
- Risultato: tutte le varianti generate restano nella **stessa classe AFTMA** della sorgente, esattamente come nelle linee reali in famiglia (es. WF6F / WF6I / WF6S3 / WF6S5 sono tutte "WF6"). Per andare più veloci a parità di peso, il diametro si riduce (materiale più denso, meno volume); per la variante Floating (densità fissata a `RhoFloor` = 0.88 g/cm³, che galleggia), il diametro invece aumenta
- Se una velocità richiesta supera quella raggiungibile a ρ = 2.0 g/cm³ (limite pratico) a parità di massa, il file viene generato comunque alla densità limite e segnalato nel riepilogo come "non esattamente raggiungibile"

### File generati
Ogni velocità produce un file `Nome X.XXips #N.flp` (o `Nome Floating #N.flp` per lo 0) accanto al progetto originale (che deve essere già stato salvato).

**Nodi e ugelli dei file generati (dal 18/11/2026, vale per tutti e tre i generatori: peso, sink speed, densità)**:
- la forma del file generato viene dai **nodi disegnati** del progetto: stessi nodi, stessi segmenti.
  Le zone del progetto aperto servono solo a calcolare la massa di partenza (ogni pezzo alla sua
  densità reale). Prima la linea veniva spezzata ai confini delle zone e quei tagli finivano nel
  file come nodi: due segmenti da 5 cm in più dove una zona iniziava/finiva
- nelle varianti a materiale unico (sink speed, densità) solo **M1** prende la nuova densità; gli
  altri ugelli vengono svuotati. Prima tutti e quattro prendevano lo stesso valore, e la linea
  sembrava a 4 ugelli

---

## 11b. Generazione Famiglia per Densità

Lo specchio della §11: lì la **velocità** è l'ingresso e la densità viene risolta; qui le **densità sono l'ingresso** — i materiali che hai davvero in magazzino — e la velocità di affondamento è il risultato.

### Come funziona
- **Generate ▾ → Family of lines… → Density**: uno slider da **0.88** a **2.00 g/cm³** (i limiti del fornitore; prima arrivava a 2.50) e una casella
  per scrivere il valore esatto
- **+ Add to list** aggiunge la densità corrente; **+ Add my M1–M4** aggiunge in un colpo le densità degli ugelli già definiti nel progetto
- Si sceglie **cosa resta fisso**:
  - **la classe di peso** (default) — tutti i diametri vengono riscalati di `√(ρ_vecchia/ρ_nuova)` perché la massa dei primi 30 ft resti identica. Materiale più denso ⇒ linea più sottile, stesso peso. È la logica di famiglia: una WF6 resta WF6
  - **i diametri disegnati** — cambia solo il materiale, e massa e classe si muovono con la densità. È la domanda da banco: «e se estrudessi questo stesso profilo nel materiale più denso?»
- Per ogni variante la **velocità di affondamento viene calcolata** sulla geometria che ne esce, come **corpo rigido unico** (`RigidBodySinkSpeed`, campionando ogni segmento a 1 cm) — non fetta per fetta isolata, perché le sezioni di una linea vera sono unite e condividono una sola velocità di equilibrio
- Una densità ≤ 1.00 g/cm³ galleggia a qualsiasi diametro: il dialogo lo dice già mentre trascini lo slider

### File generati
Ogni densità produce `Nome 0.45ips #N.flp`, con la velocità raggiunta; la densità è nel nome solo se la velocità non basta a distinguere le varianti (`Nome Floating #N 0.94gcm3.flp`), accanto al progetto originale (che deve essere già salvato).

---

## 11c. Cambiare la densità e vedere i diametri

Fuori dalla generazione famiglia, la stessa matematica è disponibile **dal vivo** mentre progetti.

Digitando una nuova densità nella casella **ρ g/cm³** (pannello materiale), l'app chiede se adattare i diametri per conservare la massa. Rispondendo sì, **ogni diametro viene moltiplicato per `√(ρ_vecchia/ρ_nuova)`** — la stessa costante per tutti, quindi la massa è conservata in **ogni punto**, non solo in media.

La barra di stato riporta la conseguenza:

```
ρ 0.96 → 1.10 g/cm³ · diameters ×0.9342 · mass held · sink 0.32 ips → 0.45 ips
```

Differenze dalle zone ugello (§5):
- una zona è un **overlay vivo**, ricalcolato a ogni caricamento, che non tocca mai i `DesignNodes`; questo invece **scrive nei nodi**, perché *è* il disegno. Per questo c'è l'undo e per questo viene chiesto
- non è reversibile ridigitando il numero vecchio: la riscalatura si applicherebbe una seconda volta. Usa **Ctrl+Z**
- la scelta è **sticky**: la risposta viene proposta come default alla modifica successiva

> Le due voci di **Set from ▾** (peso e velocità) non innescano la riscalatura: lì la densità viene risolta *a partire da* un obiettivo, e riscalare i diametri sotto combatterebbe proprio ciò che si è appena risolto.

---

## 12. Confronto e Overlay

Dal 31/12/2026 tutti i confronti stanno in **Compare ▾**. Quello che non si può ancora fare è in grigio e dice cosa manca.

| Scheda | Voci di Compare ▾ |
|---|---|
| Analisi | il **progetto collegato** (se c'è: sovrappone subito il suo disegno), un altro progetto, altre scansioni dell'archivio, un CSV, togli |
| Progetto | le **analisi collegate** (sovrapponi al disegno, o apri nella loro scheda), una linea dell'archivio, un altro progetto, un CSV, togli |

- Una linea dell'archivio si sovrappone nel solo tratto analizzato. La stessa serie non viene aggiunta due volte
- **Reference ▾** è un'altra cosa: la linea da cui il progetto nasce, salvata nel progetto e usata per taper e densità

### Importare una Serie di Confronto
- **Compare ▾ → Overlay a CSV file…** → selezionare file (2 colonne cm/mm, o formato Dataset)
- La serie appare sul grafico in colore diverso

### Confrontare due o più scansioni (dal 28/12/2026)
- Dal **Line Archive**: selezionare le righe (Ctrl/Maiusc + clic) → **📊 Compare scans…** (anche col tasto destro). Con una
  sola riga selezionata chiede quali altre aggiungere
- Dall'**analisi aperta**: **Compare ▾ → Compare with other scans of the archive…** → spuntare le scansioni. Quella della scheda
  entra com'è in quel momento, anche se non salvata
- Grafico in alto: i **diametri misurati** sovrapposti, un colore per scansione. Grafico in basso: la **differenza di Ø**
  da quella di riferimento (**Set as reference** per cambiarla). Zoom e spostamento valgono per tutti e due
- Muovendo il mouse la tabella mostra Ø e differenza di ogni scansione in quel punto, accanto a lunghezza, densità, massa,
  grani dei primi 30 ft e affondamento
- **Show** nasconde una scansione; **Shift cm** la sposta lungo la linea (+ = verso il mulinello); **✕ Remove** la toglie dal
  confronto. Le punte partono allineate, senza i tratti esclusi dall'analisi
- **➕ Add scans…** ne aggiunge altre, **⬇ PNG…** salva i due grafici in un'immagine. L'archivio non viene modificato

### Overlay di un Progetto Esterno
- **Compare ▾ → Overlay another project (.flp)…** → selezionare un file `.flp`
- Se il progetto contiene sia design nodes sia scan points, viene chiesto quale/i importare: **Design profile only**, **Scan profile only** o **Both profiles**
- Se il progetto ha solo uno dei due tipi di dati, viene importato direttamente senza chiedere
- Le serie importate appaiono in legenda

### Come appare l'overlay (Design Mode)
- L'overlay è un **contorno tratteggiato** nel suo colore, con un alone scuro sotto, disegnato
  **sopra** il design. Nessun riempimento: il design mantiene i suoi colori e il suo contorno pieno
- Così i due bordi restano distinguibili anche quando distano pochi centesimi di mm
- In Scan Mode l'overlay resta com'era (riempimento + contorno)

### Gestire le Overlay
- **Compare ▾ → Remove the overlay / Remove all** → toglie tutte le serie (con conferma se più di una)

### View ▾ — cosa si vede nel grafico
- **Auto-fit**; **Scan** (in un progetto **Reference line**): nasconde la scansione e con lei le scansioni e i CSV sovrapposti, non i
  disegni. Una nuova sovrapposizione la riaccende
- Solo progetto: **Design**, **Core** (prima nel riquadro Core), **Sink map** (assente nelle linee floating)
- Solo analisi: **EMA smoothing** con alpha, **spessore** e **opacità** (prima nella riga del Diagnostic Log)
- **Fit** resta un pulsante a sé. Nella scheda progetto la linea di riferimento è visibile all'apertura

---

## 13. Prototipo da Pezzi Scansionati

Finestra separata (**🧩 New prototype** / **Open prototype…** nella pagina iniziale, **New ▾ → New prototype**, o
**🧩 Prototype…** nella toolbar di un progetto) per costruire un prototipo di linea usando solo
pezzi reali già scansionati: si prendono dalla libreria, si sovrappongono sul grafico per confrontare
i diametri, si tagliano a una o entrambe le estremità e si ruotano di 180°. **Dove tagliare lo decide
l'utente** — la finestra mostra solo i diametri e segnala come combaciano le giunzioni. Non è una
progettazione: i diametri dei pezzi non si modificano mai, si tagliano e si posizionano soltanto.

**New prototype** parte sempre da un prototipo vuoto: se nella finestra ce n'è già uno non salvato chiede prima se salvarlo.
**🧩 Prototype…** nella toolbar riporta invece in primo piano quello aperto.

### Libreria pezzi
- Pannello a sinistra, due elenchi (dal 31/12/2026):
  - **🗄 Archive** (quello che si apre): le linee del **Line Archive**, dalla scansione più recente, con data, provenienza e colore. Un pezzo
    arriva già tagliato su *Analyse from … to …* e con le densità pesate. L'elenco si aggiorna da solo quando l'archivio cambia
  - **📐 Files**: i `.flp` con una scansione nella cartella libreria **e nelle sottocartelle** (esclusi i derivati IsoSink e i file senza scan)
- Ogni pezzo mostra sagoma, lunghezza, Ø min–max e ρ se c'è. Una linea importata nell'archivio da un `.flp` può comparire in tutti e due.
- La cartella si imposta in **Settings → Prototypes** oppure con **Folder…** nella finestra stessa.
  Vuota = cartella progetti predefinita (`Documenti\FlyLineProfiler\Projects`). **↻** la rilegge.
- Casella sopra la lista: cerca in tutti e due gli elenchi (più parole insieme: marca, modello, classe, colore, lotto, note, data, sottocartella);
  il numero di risultati è sui due pulsanti.
- **Doppio clic** o **Add to prototype →**: il pezzo viene aggiunto subito dopo l'ultimo sul grafico.
- **Da un'analisi (30/12/2026)**: nella scheda dell'analisi **Use this line ▾ → 🧩 Use it as a piece of a prototype…** aggiunge
  quella linea dopo l'ultimo pezzo (utile per una linea non ancora archiviata), già tagliata su *Analyse from … to …* (lo scan arriva intero: il taglio si può riprendere con
  la maniglia). Si ripete da altre analisi per unire più linee: la finestra Prototype è **una sola per tutte le schede** e si chiude
  con l'ultima. È una copia: analisi e archivio non cambiano. Con due densità (testa e running line) il pezzo resta **uno solo** e le
  porta entrambe, ognuna sul suo tratto (dal 31/12/2026). Con RX acceso la voce è disattivata
- **Densità del pezzo**: se il `.flp` contiene una linea pesata vale la densità misurata (core compreso), anche doppia; altrimenti
  quella del progetto, con le zone di materiale diverso da M1. Un pezzo con ρ 0 non ha velocità finché non la si scrive in tabella
- Pulizia automatica minima della scansione: si scartano solo le letture "senza linea" (< 0.10 mm) e le
  X ripetute (mediate). Loop saldati, picchi e punte sfilacciate alle estremità **restano** — si tagliano.

### Sul grafico
- Ogni pezzo è una banda colorata (solo la parte tenuta).
- **Original shape** (toggle nella toolbar, attivo di default): mostra per **ogni** pezzo la sua forma
  originale intera come contorno tratteggiato, nello stesso colore e orientamento — si vede cosa è stato
  tagliato (e lo si recupera trascinando la maniglia indietro) e, per una parte di uno split, l'intero
  pezzo da cui proviene. Disattivandolo restano solo le parti tenute.
- L'asse Y riporta il **diametro** (la sagoma è disegnata simmetrica ±raggio).
- **Trascinare il corpo** di un pezzo → lo sposta orizzontalmente (il diametro non cambia mai).
  Vicino all'estremità di un altro pezzo si aggancia testa-a-testa; **Shift** disattiva l'aggancio.
- **Trascinare una maniglia** (barra verticale alle estremità) → taglia quell'estremità, al cm.
- **Passando col mouse**, la barra di stato mostra il Ø di ogni pezzo sotto il cursore e, se sono due,
  la differenza Δ: serve a trovare il punto in cui i diametri coincidono.
- **Tasto destro:**
  - in una zona dove due pezzi si sovrappongono → **✂ Cut both here**: taglia la coda del pezzo di
    sinistra e la testa di quello di destra esattamente in quel punto (i due pezzi si toccano lì);
  - su un pezzo → **✂ Split here into two parts**, **✂ Cut here, keep the left/right part**, **🎨 Color**,
    **⇄ Flip 180°**, **Reset cuts**, **Remove piece**.

### Velocità di affondamento (31/12/2026)
Sotto il grafico, **THEORETICAL SINK SPEED** mostra la linea **finita** (pezzi uniti testa-a-testa, giunzioni tratteggiate) colorata
secondo la velocità locale: blu = più lenta, rosso = più veloce, grigio = galleggia, senza colore = pezzo senza densità.
- In alto: velocità della linea intera (solo se tutti i pezzi hanno una densità) e intervallo delle velocità locali.
- Mouse sulla mappa: posizione nella linea finita, pezzo, Ø, ρ e velocità. Sul grafico dei pezzi la velocità è accanto al Ø.
- Colonna **Sink** in tabella: il tratto tenuto di quel pezzo, da solo, come corpo unico.
- **Salt water** e **°C**: acqua del calcolo, salvata nel `.flproto` (default dolce, 20 °C).
- Durante un trascinamento la mappa si aggiorna al rilascio. **Sink speed** nella toolbar la nasconde.
- È lo stesso modello dell'analisi: valori teorici, non misurati; le giunzioni (colla, ago) non sono considerate.

### Colore dei pezzi
Ogni pezzo — e ogni parte dopo uno split, anche se viene dallo stesso pezzo — ha il suo colore.
- **Tasto destro sul pezzo → 🎨 Color**: 13 colori (blu, rosso, verde, ambra, viola, ciano, rosa, marrone,
  giallo, arancio, bianco, grigio, nero) oppure **Custom…** (selettore colori di Windows).
- Oppure **clic sul quadratino colore** nella tabella pezzi: stesso menu.
- Per i colori chiari (bianco, giallo) contorno, maniglie ed etichetta vengono scuriti per restare
  leggibili sul grafico; il riempimento resta del colore scelto.
- Il colore si salva nel `.flproto` ed è annullabile con Ctrl+Z.
- Zona gialla tratteggiata = i pezzi si sovrappongono ancora (non ancora tagliati).
- Etichetta di giunzione `Ø sinistra|destra` e `Δ`: verde ≤ 0.03 mm, arancio ≤ 0.08 mm, rosso oltre.
  Se tra due pezzi c'è spazio sul grafico viene indicato `gap`: nella linea finita i pezzi sono comunque
  uniti testa-a-testa.

### Split — dividere un pezzo in più parti
Un pezzo si può dividere in 2 o più parti, ognuna poi indipendente (si sposta, si taglia e si capovolge
da sola) — per esempio per usare due tratti dello stesso cilindro in punti diversi del prototipo.
- **Tasto destro → ✂ Split here** oppure tasto **S** con il mouse sul punto: divide nel punto del cursore.
  Ripetendo si ottengono 3, 4… parti.
- **✂ Split…** nella toolbar: divide il pezzo selezionato in 2, 3, 4 o 5 parti uguali.
- Dopo lo split le parti restano a contatto (giunzione Δ 0.00): trascinarle per separarle.
- Le parti sono numerate **#1, #2, …** lungo il pezzo fisico partendo dall'estremità di inizio scansione,
  qualunque sia l'ordine in cui sono state divise. Nella lista di taglio ogni parte indica il tratto del
  pezzo originale, es. `(= 429–758 cm of Rossa)`.
- Se due parti dello stesso pezzo usano lo stesso tratto (es. dopo *Reset cuts* su una parte) compare
  l'avviso *"… both use x–y cm of the same scan"*: fisicamente non è possibile.
- Con **Original shape** attivo ogni parte mostra tratteggiato l'intero pezzo originale da cui proviene.

### Flip 180°
Capovolge il pezzo mantenendo la sua posizione sul grafico: cambia solo quale estremità sta a sinistra.
I tagli restano riferiti alle estremità fisiche del pezzo (vedi sotto).

### Giunzioni: 4 cm per estremità (splice con ago)
Per unire due pezzi si scopre l'anima togliendo il rivestimento e si esegue la giunzione con l'ago: ogni
pezzo deve avere **almeno 4 cm in più ad ogni estremità che si unisce** a un altro pezzo. Questo tratto
è nel pezzo tagliato ma **non** nella linea finita.
- Il valore si imposta nella toolbar: **Splice [4] cm / end** (salvato nel `.flproto`, default 4 cm).
- Il grafico mostra sempre la linea **finita** (giunzione = punto di contatto dei due pezzi).
- La **lista di taglio** invece dà i tagli **al banco**: ad ogni estremità unita si taglia 4 cm più
  all'esterno, quindi il pezzo tagliato è più lungo, es. `piece 502 cm = 498 in line + 4 splice`.
- Le due estremità libere della linea (punta e coda) non ricevono il margine.
- Avvisi:
  - *"only X cm of line beyond the joint … the splice needs 4 cm"* → il pezzo non ha abbastanza linea
    oltre il punto di giunzione (es. estremità non tagliata o tagliata a meno di 4 cm): spostare il punto
    di giunzione verso l'interno del pezzo;
  - *"X cm of line between them, their two splices need 8 cm"* → due parti dello stesso pezzo (split)
    hanno troppo poca linea tra loro per i rispettivi margini. Subito dopo uno split le parti si toccano
    (0 cm): accorciarle di almeno 4 cm ciascuna sul lato del taglio.

### Tabella pezzi e lista di taglio
- Ordine = ordine sul grafico (da sinistra). Colonne: direzione, lunghezza intera, **Trim scan-start** /
  **Trim scan-end** (tagli sul grafico, editabili, cm), **In line** (lunghezza nella linea finita),
  **Cut length** (lunghezza del pezzo tagliato al banco, margini splice inclusi), Ø alle due estremità
  tenute, **ρ** (editabile), massa e **Sink**. Se la densità cambia lungo il pezzo la ρ mostra tutti i valori da sinistra a destra
  (`1.241 / 0.781`); scrivendo un numero solo diventa la densità di tutto il pezzo.
- I tagli sono sempre espressi rispetto alle **estremità della scansione** del pezzo: *scan-start* =
  l'estremità entrata per prima nel sensore (X = 0 nel file sorgente), *scan-end* = l'altra. Così la
  lista si legge uguale al banco qualunque sia l'orientamento nel prototipo.
- **CUT LIST** — il foglio per il banco, nell'ordine in cui si lavora:
  1. **CUTTING** — un blocco per ogni pezzo fisico (le parti di uno split stanno sotto il loro pezzo).
     Ogni riga è un tratto misurato **dall'estremità marcata** (quella entrata per prima nello scanner):
     `da – a – lunghezza` e la destinazione — `discard` (scarto) oppure `→ position N` nella linea, con
     `(in linea + splice)`. I margini splice sono già inclusi. Problemi (parti che si sovrappongono,
     linea insufficiente per lo splice) compaiono con ⚠ subito sotto la riga interessata.
  2. **ASSEMBLY** — dalla punta alla coda: posizione, pezzo, lunghezza nella linea, Ø lato punta → lato
     coda e **da che parte va l'estremità marcata** (`at tip` / `at back`). Tra un pezzo e l'altro la riga
     `↓ splice` con i due Ø e il gradino (⚠ oltre 0.03 mm, *big step* oltre 0.08 mm).
  3. **FINISHED LINE** — lunghezza, numero di pezzi e di splice, massa (se tutte le ρ sono note).
  **Copy cut list** la copia negli appunti.
- **🖨 Cut list PDF… (31/12/2026)** salva la stessa lista in un foglio A4 (in inglese) e lo apre nel lettore PDF, da cui si stampa. In più:
  il disegno di ogni pezzo fisico visto dall'estremità marcata ▼, con i tagli in rosso, lo scarto in grigio e il numero di posizione;
  il disegno della linea finita con le giunzioni; una casella da spuntare per ogni taglio e ogni splice; in testa, in rosso, gli
  avvisi ancora aperti (*CHECK BEFORE CUTTING*). Lunghezze in scala, spessore esagerato. Se il prototipo si chiama ancora "Prototype"
  il titolo è il nome del file. Dopo ogni taglio va rimarcata l'estremità più vicina a quella marcata: il montaggio si riferisce a quella
- La massa totale compare solo se tutti i pezzi hanno una densità (ρ = 0 → "density missing").
  Nota: la massa è calcolata sul diametro scansionato — la verifica vera è la bilancia.
- Dal 23/11/2026 ogni pezzo porta con sé il **core** del suo file: la ρ è quella del compound e la massa
  la conta attorno al core (come nella finestra principale). I pezzi di prototipi salvati prima lo
  rileggono dal file sorgente, se è ancora al suo posto. La linea assemblata esportata come progetto
  eredita il core solo se tutti i pezzi hanno lo stesso.

### Tasti
| Tasto | Azione |
|---|---|
| Ctrl+Z | Undo (anche Undo nella toolbar) |
| Canc | Rimuove il pezzo selezionato |
| F | Flip 180° del pezzo selezionato |
| S | Split del pezzo sotto il cursore, nel punto del cursore |

### Salvare ed esportare
- **Riaprire un `.flproto`**: **Open** in alto nella finestra principale, da qualsiasi scheda (dal 31/12/2026; i prototipi stanno in
  `Documenti\FlyLineProfiler\Prototypes`), oppure **Open…** nella finestra Prototype
- **Save / Save As…** → file `.flproto` (default `Documenti\FlyLineProfiler\Prototypes`). Contiene una
  copia di ogni scansione usata, quindi resta modificabile anche se il `.flp` sorgente viene spostato.
- **Close gaps** → fa scorrere i pezzi verso sinistra in modo che ognuno inizi dove finisce il precedente.
- **Export .flp…** → la linea finita come progetto normale: la sua *scansione* è il profilo assemblato
  (pezzi uniti testa-a-testa da X = 0; a ogni giunzione il salto di Ø è registrato con due punti alla
  stessa X). Le Notes contengono la lista di taglio. Dopo il salvataggio chiede **se aprirla subito** come progetto
  (dal 31/12/2026; prima c'era un secondo pulsante, *Open in Profiler*). Una sola ρ diventa la
  densità del progetto; da 2 a 4 diventano M1 (la più lunga) e zone, coi diametri lasciati come misurati. Se i pezzi hanno core
  diversi ogni tratto prende la densità della sezione intera (stessa massa) e il progetto resta senza core. Con più di 4 densità, o
  un tratto senza, la densità non viene scritta e le Notes lo dicono.
  Il file si apre come **progetto**: la scansione assemblata è la linea di riferimento e i **nodi** sono già tracciati su di essa (come
  *Fit from Scan*), con un nodo a ogni giunzione e a ogni cambio di densità; il gradino di una giunzione è disegnato in 0.1 cm.
  Le densità restano **esatte** anche se vicine (es. 1.018 e 1.022): sono pezzi reali. Negli altri progetti una zona a meno di
  0.02 g/cm³ da M1 vale come M1 (stesso materiale in produzione).
  **Famiglie e IsoSink da un prototipo**: la famiglia per classe tiene zone e densità esatte e scala i diametri; quelle per velocità e
  per densità diventano un materiale solo; Compensate conserva la massa che ogni tratto ha davvero, con materiali nuovi a 2 decimali. I
  gradini delle giunzioni restano anche nell'IsoSink: vanno raccordati a mano nel progetto prima di Compensate. Tagliare prima i cappi
  alle estremità dei pezzi, altrimenti finiscono nel profilo.
- Se al momento dell'export ci sono ancora sovrapposizioni viene chiesta conferma: le parti sovrapposte
  finirebbero due volte nella linea.

### CLI
`flyline assemble <in.flproto> [-o <out.flp>] [--pdf <out.pdf>]` stampa la lista di taglio (`--pdf`: il foglio da stampare) e, con `-o`, scrive il `.flp`
assemblato. Un `.flproto` scritto a mano può omettere le scansioni: basta `SourcePath`, `Flipped`,
`TrimStartCm`, `TrimEndCm`, `OffsetCm` per pezzo.

---

## 14. Export

| Funzione | Formato | Come accedere |
|---|---|---|
| Export Scan CSV | `.csv` | ⬇ Export ▾ → CSV — scan points |
| Export Design Segments | `.csv` | ⬇ Export ▾ → CSV — design segments |
| Export Chart PNG | `.png` | ⬇ Export ▾ → PNG — chart |
| Export PDF | `.pdf` | ⬇ Export ▾ → PDF |
| Analisi come pezzo di prototipo | `.flproto` (Save nella finestra Prototype) | Use this line ▾ → 🧩 Use it as a piece |

### Export PDF — Contenuto
1. **Header**: nome progetto, data, tipo profilo (`IsoSink profile`, `NC — Original profile` o, con zone a materiale proprio, `NC — Multi-material profile`)
2. **Grafico profilo** (3200×600 px) con etichette nodi e segmenti
3. **Tabella segmenti** completa
4. **Card informazioni**: tipo core, laser mark, **Note**
5. **Nozzle swatches**: colori materiali con densità
6. **Badge AFTMA + CoM/Rg + classificazione taper** (dal 28/12/2026 l'AFTMA è stampato solo se il nome del progetto contiene `#n`: le linee senza classe, come le ST27, non lo riportano)

### Laser mark di default (dal 28/12/2026)
Se la casella *Laser mark* è vuota, il PDF di un progetto stampa una dicitura abbreviata ricavata dal nome del progetto:
`NOME [ISOSINK] - #classe velocità IPS`. La casella la mostra in grigio.
- `Bellaria Special Opt.2 1.00ips IsoSink #8` → `BELLARIA SPECIAL ISOSINK - #8 1.00 IPS`; `ST27 - 60 V.2 0.50ips IsoSink` →
  `ST27-60 ISOSINK - 0.50 IPS`; galleggiante → `… - #8 F`. Versione e opzione (`V.2`, `Opt.2`) e note finali restano fuori
- Un testo scritto a mano ha la precedenza e non viene aggiornato: Compensate e le famiglie lo copiano com'è, vecchia velocità compresa.
  La dicitura di default invece segue sempre il nome (non è salvata nel `.flp`)
- `-` nella casella = nessuna marcatura. Le schede di analisi non hanno default. Vale anche per `flyline pdf`

### La casella Note

Era "Color note" ed era limitata al colore. Adesso è una **nota libera per il produttore** — colori, finitura, imballo, qualunque cosa valga la pena stampare sul foglio.

- La casella nel pannello materiali è più alta (il blocco che la contiene è passato da 160 a 210 px, e la casella ha `MinHeight` 90): ci stanno comodamente quattro o cinque righe
- **Gli a capo che digiti vengono mantenuti nel PDF**: ogni riga è emessa separatamente, non riflusso in un unico paragrafo
- Nel PDF la nota ha un **riquadro a tutta larghezza** tutto suo, sotto il laser mark (che a sua volta ha ora la propria riga). Prima i due si dividevano la stessa riga, stretto, il che andava bene per "rosso/bianco/verde" e non per una nota vera

> Nel file `.flp` la chiave resta **`ColorNote`**: rinominarla avrebbe reso illeggibile la nota di tutti i progetti già salvati e delle spec CLI esistenti. È solo il nome della chiave — il campo è a tutti gli effetti generico.

Non viene più chiesto se esportare NC o IsoSink: il PDF documenta **quello che il file aperto è davvero**. Un file IsoSink (o un design NC con zone a materiale proprio) esporta il profilo per-slice con densità reali; un design NC a materiale unico esporta il profilo disegnato. Il PDF prende il nome del progetto (sezione 7, *Nomi dei file*); un design con zone a materiale proprio è un NC, non un IsoSink.

---

## 15. Impostazioni

**Settings** (pulsante ingranaggio) → finestra modale. Dal 31/12/2026 tutti i testi dell'app sono in inglese: Settings, stati e Diagnostic Log
compresi, e l'intestazione del CSV esportato (`Length cm,Diameter mm`; i CSV vecchi si importano come prima).

### Connection

| Campo | Default | Descrizione |
|---|---|---|
| Host | 192.168.1.50 | IP dell'ESP32 |
| WebSocket port | 81 | Porta WebSocket |
| HTTP port | 80 | Porta HTTP |
| Connect automatically at startup | ON | Connette all'avvio |
| Reconnect every (s) | 3 | Secondi tra tentativi automatici |
| Connection timeout (s) | 5 | Timeout connessione iniziale |
| Read the gauge parameters after connecting | ON | Legge `getparams` alla connessione |
| Read the motor status after connecting | ON | Legge `motor status` alla connessione |

### Grafico
Auto-fit, smoothing, spessore e opacità sono in **View ▾** (§12) e vengono ricordati (lo smoothing no: è spento a ogni avvio). La scheda "Grafico" di Settings è
stata tolta (31/12/2026): ripeteva questi comandi, e tema e unità dell'asse non avevano effetto.

### Prototypes

| Campo | Default | Descrizione |
|---|---|---|
| Piece library folder | (vuoto) | Cartella letta, con le sottocartelle, dalla finestra Prototype. Vuoto = `Documenti\FlyLineProfiler\Projects` |

---

## 16. Interazione con il Grafico

### Navigazione
- **Scroll mouse**: zoom in/out
- **Click e trascina** (fuori dai nodi): pan
- **Fit** button: riadatta la vista ai dati

### Hover Readout
Muovendo il mouse sul grafico, la status bar mostra:

```
S3  Design Ø 3.40 mm   |   Scan Ø 3.35 mm   |   Δ -1.5%   @   245.0 cm
```

Un'annotazione contestuale appare anche sul grafico (soppressa durante Draw mode).

### Drag Etichette
In Design Mode è possibile trascinare il box dell'etichetta di ogni nodo. La posizione viene salvata nel file `.flp`.

Vale anche sul **profilo compensato** (file IsoSink, o NC con zone a materiale proprio), dove le etichette
sono solo ai cambi di pendenza: dal 16/11/2026 si trascinano anche lì, e il PDF usa la posizione
scelta. Prima nel profilo compensato restavano ferme, perché il clic veniva confrontato con i nodi
da ~1 cm del file IsoSink invece che con le etichette disegnate, e il disegno ignorava la posizione salvata.

Un'etichetta si prende cliccando **in qualunque punto del suo riquadro**. Quando due riquadri si
sovrappongono (es. nodi a 0 e 30 cm in punta) vince quello col centro più vicino al clic, quindi
ognuna si afferra dalla sua parte visibile. Prima contava solo un raggio intorno al bordo superiore
e vinceva sempre la prima etichetta trovata.

### Quote di Lunghezza
Sopra il profilo, ben distanziata dai tag "S{n}"/"M{n}" che restano attaccati al bordo, corre una catena continua di quote in stile disegno tecnico: un tick a 45° a ogni confine di taper fisico reale, una linea di quota fra due tick consecutivi e il numero (lunghezza in cm, senza unità di misura e senza zeri decimali inutili — es. "30" non "30.0") scritto orizzontale appena sopra la linea. Le quote seguono sempre e solo i tapers fisici reali (`GetTaperShapeBoundaries`), mai i cambi di materiale/colore — stesso principio delle etichette "S". Presente sia a schermo sia nel PDF esportato (stessa funzione condivisa `ChartGeometry.DrawLengthDimensionChain`).

Le etichette Ø/posizione dei nodi restano sotto il profilo — le due catene non si sovrappongono mai.

---

## 17. Shortcut Tastiera

| Shortcut | Azione |
|---|---|
| **Ctrl+S** | Salva (progetto nel file, analisi nel Line Archive) |
| **Ctrl+T / Ctrl+W / Ctrl+Tab** | Nuova scheda / chiude la scheda / scheda successiva |
| **Ctrl+Z** | Undo (solo Design Mode, non durante edit testo) |
| **Shift + Click** | Aggiungi nodo livellato (segmento cilindrico) |
| **Delete** su riga DataGrid | Elimina il nodo / la zona ugello selezionata |
| **Enter** | Conferma in dialoghi e field input |
| **Escape** | Chiude i popup colore |

---

## 18. Analisi fisica — Livello 2 (`flyline analyze`)

```
flyline analyze <in.flp> -a <accel m/s2>
                [--csv <out.csv>]
                [--tail-d <mm>] [--tail-rho <g/cm3>] [--tail-len <cm>]
                [--kind auto|shootinghead|fullline]
```

Calcola massa lineare m(s), massa cumulata M(s), Reynolds, drag normale e tangenziale, Π e
l'indice di continuità C, campionati ogni cm. Con `--csv` accoda le righe per segmento a
precisione piena (il testo a video arrotonda troppo per calibrare).

### Testa vs linea completa

Le due famiglie sono **strutturalmente diverse nel file** e non sono confrontabili fetta per fetta:

- **Linea completa** — la running line è dentro il profilo (in archivio: 960÷1475 cm di tratto
  costante finale a 0.75÷1.19 mm).
- **Shooting head** — il profilo si ferma alla coda della testa, e quello che segue è un
  **monofilo che nel file non c'è**.

L'analisi quindi appende alla testa la shooting line che traina, così le due famiglie vengono
valutate come lo stesso tipo di oggetto. Il default è il riferimento di Stefano: **0.40 mm nylon
(ρ 1.14), 40 m**.

La shooting line **non è salvata nel `.flp`**: descrive come la linea viene pescata, non la linea.
È un parametro di analisi con default globale, sovrascrivibile con `--tail-*`.

Il riconoscimento è automatico dal tratto costante finale (soglia 300 cm: in archivio le linee
complete ne hanno ≥ 960, le teste ≤ 30, quindi il margine è ampio). `--kind` forza la scelta.

### ρ·d — il "taper inerziale"

Nel range reale (d 0.4÷2.0 mm, v 15÷35 m/s) la parte di drag dipendente da Re vale solo il 2÷11%
del totale, quindi

```
Π ≈ 1.31 · ρ[g/cm³] · d[mm] · a / v²     (entro ~5%)
```

Tre conseguenze pratiche:

1. **Diametro e densità si scambiano 1:1.** −10% di diametro con +10% di densità lascia il
   carattere balistico invariato.
2. **Velocità e accelerazione sono solo fattori di scala**: spostano il *livello* di Π, non la sua
   *forma* lungo s. Siccome castabilità e turnover dipendono dalla forma, `ρ·d` porta
   l'informazione di progetto senza bisogno di indovinare né v né a.
3. Resta una correzione del second'ordine: a parità di ρ·d un tratto sottile-e-denso è ~3% peggio
   di uno grosso-e-leggero (più drag per unità di massa). Non si può assottigliare all'infinito
   compensando in densità.

### Lo scalino alla giunzione

Per una testa viene riportato il salto di ρ·d fra coda della testa e shooting line. Non è un
difetto — è il prezzo della shooting head — ma la sua **entità** conta, ed è controllata dal back
taper. La leva di progetto è quella.

Valori misurati sulle 30 teste in archivio: **da 1.32× a 2.66×, mediana 2.08×**. Le copie della
SA MED stanno a 1.47÷1.65×, le ST Rossa / Rosa ST27 a 2.33÷2.66×.

Con un mono nylon fisso il ranking dello scalino coincide con quello del ρ·d di coda; la metrica
diventa indipendente quando la densità varia (linee compensate, sink tip) o cambia la shooting
line. Esempio: **fluorocarbon 0.40 mm** (`--tail-rho 1.78`) ha ρ·d = 0.712, quasi identico a una
running line coated 0.75 mm (0.701) — porta lo scalino di `ST27 - 60` da 2.11× a 1.35×, al costo
di 3.2 g di traino in più.

### Metriche di forma su ρ·d

Calcolate sul **design** (la scansione è solo traccia di riferimento, non entra nella valutazione).
Tutte adimensionali e indipendenti da v e a.

| Metrica | Cosa dice | Range in archivio (52 linee) |
|---|---|---|
| **front backup** | quanto ρ·d *risale* andando verso la punta, in frazione della discesa picco→punta. 0 = scende monotono | 0 su 49 linee, poi 5.7% / 28% / 35% |
| **spikiness** | p99/mediana di \|Δ(ρ·d)/Δs\|/(ρ·d) — quanto l'evento locale più brusco spicca sul fondo della linea stessa | 1.1 ÷ 105, mediana 12.6 |
| **junction step** | scalino ρ·d testa → shooting line | 1.32 ÷ 2.66, mediana 2.08 |

**Front backup** è il difetto non opinabile: un punto dove la linea davanti è inerzialmente più
pesante di quella dietro, cioè dove un loop può incernierare o fermarsi. Viene riportata anche la
**posizione**, perché serve.

**Spikiness** è scale-free di proposito: un taper ripido non è un difetto, un *gradino* su un taper
regolare sì.

> **Zone di densità: come funziona davvero l'adattamento.** Con `ZoneDensityAdaptDiameters = true`
> il bordo della zona è un **nodo esatto** e il segmento **appena fuori** dalla zona viene
> rimodellato: il suo estremo vicino prende il valore scalato della zona
> (`d·√(ρ_base/ρ_zona)`), l'estremo lontano resta il diametro disegnato, lineare in mezzo
> (`MainWindow.ApplyZoneDensities`, stesso algoritmo di `LineDesignBuilder.Build`). Quindi:
>
> - **il diametro è continuo per costruzione** — un nodo, un valore, condiviso dai due lati;
> - **la massa è conservata dentro la zona** — più densa e più sottile a pari massa;
> - **la differenza di massa la paga il segmento adiacente rimodellato**, che resta più sottile del
>   disegnato su tutta la sua lunghezza. È il costo accettato, non un errore.
>
> `ProfileAnalyzer` replica questo: insieme dei breakpoint (nodi + bordi zona interni), diametro
> risolto in ogni breakpoint con test **chiuso** ai bordi (media dei fattori su un nodo condiviso da
> due zone), interpolazione lineare fra breakpoint, densità di ogni pezzo letta al **punto medio**.
> Siccome i bordi zona sono breakpoint, ogni pezzo sta tutto dentro o tutto fuori: la domanda "da
> che parte del bordo sta questo campione" non si pone.
>
> Due divergenze deliberate: la densità **base** non è clampata a `RhoFloor` (l'app clampa ogni
> pezzo, ma `RhoFloor` è il limite di fabbricazione del solutore di compensazione, mentre una
> densità condivisa impostata a mano è un dato di progetto — diversi file reali stanno a
> 0.917÷0.92); e una zona che punta a un ugello non definito (ρ = 0) ricade sulla base invece di
> azzerare la massa di quel tratto.

> **A parità di massa, più denso = più sottile = meno drag.** Verificato sul modello per
> 0.96 → 1.10 g/cm³ **dentro la zona**: diametro **−6.6%** (`√(0.96/1.10)`), drag normale
> **−6.4%**, Π **+6.9%**, uniforme a 15/25/35 m/s e su tutti i diametri. Il drag cala un filo meno
> del diametro per il termine di Reynolds.
>
> Al bordo però, siccome il diametro è continuo, **l'intero salto di materiale finisce in ρ·d e
> nella massa lineare** — il rapporto pieno `ρ_zona/ρ_base`, non la sua radice. Su `STD 27g 60` a
> 310 cm, andando verso la punta: diametro −0.08% (continuo), massa lineare **+14.4%**, ρ·d
> **+14.5%**.
>
> Le tre linee con front backup > 0 sono queste: `ST27-60 (2nd version)` 29.0% a 499 cm,
> `STD 27g 60` 23.5% a 309 cm, `STD 27g 60 (Italian Flag) - Front Taper Density` 5.5% a 309 cm
> (frazione della discesa picco→punta, non il gradino). L'aumento di Π nel front taper **è
> l'effetto voluto**, non un difetto.

> ⚠️ **Progetti senza densità** (`SharedDensityGCm3 = 0`, nessuna zona, nessun SpecWeight) vengono
> segnalati esplicitamente invece di riportare massa 0.0 g: in archivio sono `SA MED Original #5
> (New)`, `SA MED #5 Fake 2nd 2 of 3`, `Leader 15m`.

### Tasso di taper per segmento — `k`

La metrica su cui si legge l'effetto di una modifica. Per ogni intervallo fra due nodi di design:

```
k = ln(ρ·d_out / ρ·d_in) / L      [per 100 cm]
```

Positiva dove la linea ingrossa verso il codino (front taper, ventre), negativa lungo il back
taper, ~0 su un tratto cilindrico. È un **tasso**, quindi confrontabile fra un tip di 20 cm e un
ventre di 600, e fra progetti diversi. È agganciata ai **nodi**, non a `SegmentMetadata`: se i
metadati sono sfasati si perde solo il nome, non la geometria.

**Perché questa e non le altre.** Le metriche globali (spikiness, front backup, junction step) non
rispondono a una modifica di progetto, o rispondono col segno sbagliato. Misurato su `ST27 - 60`:

| modifica | segmento 20–310 | segmento 310–fine | spikiness globale |
|---|---|---|---|
| front taper 630 → 930 cm | 0.088 invariato | 0.074 → **0.038** | 9.3 → 17.1 (peggiora) |
| Ø nodo 310: 1.06 → 1.26 | 0.056 → **0.116** | 0.063 → **0.030** | 11.4 → 22.0 |
| Ø punta: 0.80 → 1.00 | 0.128 → **0.051** | 0.046 invariato | 14.5 → 14.6 |

La spikiness si muove solo perché si muove la sua mediana — il p99 è inchiodato dal back taper, che
queste modifiche non toccano — quindi allungare il front taper la fa *peggiorare*. `k` invece è
monotona, localizzata (si muove solo il segmento toccato) e mostra il compromesso: alzare il nodo
intermedio irripidisce la prima metà e addolcisce la seconda.

### Inviluppo di riferimento (misurato, non scelto)

345 intervalli su 52 progetti. |k| per 100 cm:

| | p10 | p25 | mediana | p75 | p90 |
|---|---|---|---|---|---|
| segmenti in **salita** (front taper, ventre) | 0.016 | 0.037 | **0.074** | 0.093 | 0.125 |
| segmenti in **discesa** (back taper) | — | 0.045 | 0.126 | 0.371 | — |

**Banda commerciale** — segmenti in salita delle copie di linee commerciali: **0.065 ÷ 0.103**. Le
sei della SA MED stanno dentro 0.073÷0.103, abbastanza strette da sembrare una regola di progetto
deliberata. La famiglia ST27/STD27 ha mediana **0.046** — circa la metà — con dispersione
0.007÷0.644.

> È un **riferimento, mai un verdetto**: un front taper fuori banda può essere esattamente quello
> che si voleva. Le costanti stanno in `TaperReference`.

> ⚠️ Lo **score 0-100 per segmento è stato rimosso**: su 363 segmenti reali stava fra 70 e 75 per il
> 94% di essi, perché la penalità sul livello di Π assumeva Π≈1 come ideale mentre le linee vere
> stanno a Π≈0.05, saturandola ovunque. Anche `ScanDesignDeltaMm` non torna in un indice di qualità:
> misura se l'estrusore ha fatto quello che era disegnato — controllo di produzione — non se il
> disegno è buono. Resta come lettura separata.

---

## 19. Formati File

### `.flp` (FlyLine Project)

JSON con i campi principali:

```json
{
  "Version": 1,
  "Name": "Nome Progetto",
  "ScanPoints": [...],
  "DesignNodes": [...],
  "NozzleDefinitions": [...],
  "NozzleZones": [...],
  "SharedDensityGCm3": 1.25,
  "IsSinking": true,
  "LineType": "Neutral",
  "IsFullLine": false,
  "WaterType": "fresh",
  "WaterTempC": 15.0,
  "CompTargetSpeedMs": 0.042,
  "ShowCompProfile": true,
  "IsCompensatedDerivative": false
}
```

> **`LineType` e `IsSinking` convivono.** `LineType` ("Floating" / "Neutral" / "Sinking") è il campo
> vero; `IsSinking` viene comunque scritto come *"tutto tranne floating"*, così una versione
> precedente dell'app continua a mostrare gli strumenti di compensazione su una linea neutra invece
> di nasconderli. Un file scritto prima che `LineType` esistesse non lo ha: viene letto da
> `IsSinking`.


### `.flproto` (Prototipo da pezzi)

JSON: `Name`, `Notes`, `JointAllowanceCm` (margine splice per estremità unita, default 4) e `Pieces`, ognuno con `Name`, `SourcePath`, `ColorHex`, `DensityGCm3`,
`PartNumber` (0 = pezzo intero, 1…n = parte dopo uno split), `Xs`/`Ds` (copia pulita della scansione, cm/mm), `Flipped`, `TrimStartCm`, `TrimEndCm`, `OffsetCm`
(posizione sul grafico dell'estremità sinistra del pezzo intero).

---

## Appendice — Terminologia

| Termine | Significato |
|---|---|
| **NC** | Non Compensato — profilo originale di design |
| **IsoSink** | Linea compensata — profilo modificato per velocità di affondamento uniforme (fino al 28/12/2026 indicata con "C") |
| **CoM** | Centro di Massa (% dalla punta della testa) |
| **Rg** | Raggio di Girabilità (% della lunghezza testa) |
| **AFTMA LW** | Line Weight AFTMA (classe standard peso linea da mosca) |
| **Nozzle / Ugello** | Estrusore con cui viene prodotto il tratto di linea |
| **Sink speed** | Velocità terminale di affondamento in acqua |
| **EMA** | Exponential Moving Average — filtro digitale smoothing |
| **Frustum** | Tronco di cono — forma geometrica di un segmento conico |
| **ρ (rho)** | Densità del materiale in g/cm³ |
| **Snapshot compensato** | File `.flp` scritto da Generate ▾ → ⚖ IsoSink…, con geometria e densità proprie — non ricompensabile |
