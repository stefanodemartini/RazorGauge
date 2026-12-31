# Razionalizzazione dell'app RazorGauge — analisi (31/12/2026)

Richiesta di Stefano: trovare ciò che è ridondante e le sezioni che fanno cose simili in menu o posizioni diverse.
Base: lettura di tutte le finestre, dei comandi collegati e del firmware master; toolbar e grafici misurati nell'app vera.
**Stato (31/12/2026): gruppo 1 fatto** (F1–F5, D1–D7, A1–A6), secondo i consigli in fondo; **gruppo 2 fatto** (B1–B6: Compare, Generate, Reference, View, Use this line, Gauge); del gruppo 3 fatti B7 e il confronto col progetto collegato; C1 e C2 (densità, Set from), C3, C4 e A7; **gruppo 4 fatto** (finestra unica delle famiglie, testi in inglese). Tutto concluso. I codici (A1, B2…) servono per decidere punto per punto.

## In sintesi

1. **La struttura di base è giusta**: tre lavori (analisi, progetto, prototipo) e un archivio. Il problema è come sono esposti i comandi.
2. **La toolbar non ci sta.** Progetto: 22 pulsanti, 2490 px. Analisi: 23 pulsanti, 2055 px. Con la finestra a 1920 px c'è già la barra di
   scorrimento; alla larghezza predefinita (1400) quasi metà dei comandi di un progetto è fuori vista, tra cui Compensate e Sink Map.
3. **Le ridondanze più pesanti sono tre**: i confronti (sei comandi in quattro posti), la generazione di linee (quattro pulsanti), i comandi
   del vecchio calibro, inutili con il sensore ottico.
4. Raggruppando, la toolbar scende a circa 8 voci per tipo di scheda, senza perdere funzioni.

## A. Doppioni veri: stessa funzione, due comandi

| # | Cosa | Dove | Proposta |
|---|---|---|---|
| A1 | **Fit** e **Fit View** fanno la stessa cosa | stessa toolbar, agli estremi opposti | uno solo |
| A2 | In analisi **Save** e **🗄 Save to archive** | testata e pannello Existing Line | tenere Save; nel pannello resta Details… |
| A3 | **Auto-fit, alpha, spessore linea** | toolbar o riga del log, e Settings → Grafico (l'auto-fit anche nella barra di stato) | toglierli da Settings |
| A4 | **Stato della connessione** | testata (pallino e testo) e prima card | togliere la card |
| A5 | **Connect** e **Disconnect** sempre visibili insieme | testata | un pulsante che cambia nome |
| A6 | **RX OFF** compare due volte (stato e comando); SCAN accende già la ricezione, STOP la spegne | toolbar analisi | resta l'indicatore; i comandi vanno in Gauge ▾ (servono tirando la linea a mano) |
| A7 | **Export .flp…** e **Open in Profiler** (= esporta e apre) | finestra Prototype | un solo comando, con la domanda "aprirlo adesso?" |

## B. Funzioni sorelle sparse: da riunire

**B1. Confronti — sei comandi, quattro posti.** È il punto più confuso.

| Comando | Dove | Confronta con |
|---|---|---|
| Overlay Project (in analisi: Compare with project…) | toolbar | un `.flp` |
| Import CSV | toolbar | un CSV |
| 📊 Compare scans… | pannello dell'analisi e archivio | altre linee d'archivio, in finestra a parte |
| 📎 Reference line… | toolbar progetto | una linea d'archivio, sullo sfondo |
| 🔬 N linked analyses | toolbar progetto | nulla: le apre soltanto |
| Clear Overlays | toolbar | — |

C'è anche un salto logico: se l'analisi è **già collegata** a un progetto, *Compare with project…* chiede lo stesso di cercare il file. E dal
progetto si possono aprire le analisi collegate, ma non sovrapporle al disegno.
**Proposta:** un solo **Compare ▾**: prima il progetto o le analisi collegate, poi altra linea d'archivio, altro progetto, CSV, togli confronti.

**B2. Generazione — quattro pulsanti.** Generate Family, by Sink Speed, by Density e Compensate creano tutti nuovi file `.flp` da quello aperto. Le
prime tre hanno finestre quasi uguali (elenco di valori, aggiungi, togli, Generate).
**Proposta:** **Generate ▾** con IsoSink…, per classe #…, per velocità…, per densità…; in un secondo tempo una finestra unica per le tre famiglie.

**B3. Linea di riferimento — cinque comandi, tre posti.** Reference line…, Fit from reference…, Archive reference…, Hide/Remove reference (toolbar) e
⇐ From existing line… (pannello, vicino alla densità). Sono i passi di un unico lavoro: copiare una linea.
**Proposta:** **Reference ▾** con i passi in ordine: scegli, traccia i taper, copia la densità, mostra/nascondi, togli.

**B4. Cosa si vede sul grafico — comandi in tre punti.** Fit, Auto-Fit, Sink Map, Show Design, Hide Reference/Scan (toolbar), Show core (riquadro Core),
smoothing, spessore e opacità (**dentro la riga del log diagnostico**, dove nessuno li cerca). **Proposta:** **View ▾** con le spunte.

**B5. Cosa fare con una linea analizzata.** New project from this line, Link to project, Compare scans (pannello) e *use as a prototype piece*, che sta
in **Export ▾** pur non esportando un file. **Proposta:** **Use this line ▾** con le quattro voci; Export ▾ resta solo per PDF, CSV e PNG.

**B6. Azzerare — quattro modi.** Reset Position, Reset All, Clear Scan, e SCAN che chiede già se partire da zero e se cancellare lo scan precedente.
**Proposta:** in vista solo Reset Position; Reset All e Clear Scan in Gauge ▾, con nomi che dicono cosa si perde ("Clear scan here",
"Clear scan here and in the gauge").

**B7. Pezzi per i prototipi — due strade.** La libreria legge solo i file `.flp`, ma le analisi ora stanno nell'archivio e arrivano solo da Export ▾,
una alla volta. **Proposta:** la libreria elenca anche le linee d'archivio. È la mancanza che pesa di più nell'uso.

## C. Lo stesso dato in più punti

| # | Dato | Situazione | Proposta |
|---|---|---|---|
| C1 | **Densità del progetto** | visibile in quattro punti (casella, colonna Sp.W., riga M1 degli ugelli, riga M1 delle zone), modificabile solo dalla casella; sulla riga M1 il doppio clic non fa nulla e non lo dice | M1 in grigio, con un suggerimento che rimanda alla casella |
| C2 | **Da dove viene la densità** | From weight, From sink speed, From existing line: tre pulsanti accanto alla casella | un solo "Set from ▾" |
| C3 | **Floating / Neutral / Sinking** | sembra una scelta, ma appena c'è una densità il calcolo la riscrive | indicatore, non selettore |
| C4 | **Tratti in cm dell'analisi** | "Analyse from/to" e "Head ends at" nel pannello; "from–to", testa e running line nella finestra del peso | inizio e fine solo nel pannello; nella finestra solo il pezzo pesato |
| C5 | **Card Display** | col sensore ottico è uguale a Diameter, salvo un offset diverso da zero | toglierla |

## D. Residui: comandi e impostazioni che non servono più

| # | Cosa | Perché | Proposta |
|---|---|---|---|
| D1 | **Set Zero**, card **Display Zero** | il master ottico imposta sempre 0 | togliere |
| D2 | **Read Raw** | la risposta esce solo sulla seriale, l'app non la vede | togliere |
| D3 | **Set Offset / Reset Offset**, card **Offset** | erano del calibro; ora si calibra con la spina nella finestra Sensor. **Attenzione:** il master sottrae ancora l'offset dal diametro | togliere i pulsanti; avviso rosso con "azzera" solo se l'offset non è 0 |
| D4 | **Status** (motore) | già richiesto a ogni connessione | in Gauge ▾ |
| D5 | Settings: **Tema**, **Unità asse X**, **Nome profilo** | si salvano ma non hanno alcun effetto | togliere |
| D6 | Settings: **serie raw** | senza offset coincide con quella normale; il suo cursore di opacità è nascosto | togliere |
| D7 | Codice senza pulsanti: Save/Load Nodes, Exit, interruttore Design Mode, alcuni testi di stato | resti di versioni precedenti | eliminare |

## E. Sembrano doppioni, ma vanno tenuti

- **⚖ From weight** in analisi e in progetto: la prima dà la densità della linea intera, la seconda il compound attorno al core.
- **Acqua e temperatura** in ogni scheda e nel prototipo: ogni linea ha la sua.
- **Pagina iniziale e New ▾**: stesse scelte, ma la pagina guida e il menu serve quando la scheda è piena.
- **Open project…** e **Open prototype…** nella pagina iniziale: Open accetta già entrambi i file, ma le cartelle di partenza sono diverse.
- **Tasto destro** su zone, ugelli e archivio, uguale ai pulsanti: comodità normale.
- **Finestra Sensor** e pagina `/diag` del master: la seconda serve senza l'app.
- **Reference line** e **Compare scans**: una è la base del disegno, l'altra un'indagine. Vanno nello stesso ordine di idee, non fuse.

## F. Difetti trovati durante l'analisi (da correggere comunque)

1. **Il selettore dice Floating anche per linee Sinking** quando si apre un progetto (3 progetti su 3, provato nell'app). Il valore interno è
   giusto, e così calcoli e file: il caricamento non aggiorna i tre pulsanti (`MainWindow.xaml.cs`, `LoadProject`).
2. **Ctrl+S non esiste**, ma il manuale e un suggerimento dell'app lo promettono.
3. **Close lascia una scheda vuota "PROJECT"** invece di tornare alla pagina iniziale (provato). E Close, ✕ della scheda e Ctrl+W sono due
   comportamenti diversi con nomi simili.
4. **All'avvio con un file si aprono solo i `.flp`**: un `.flproto` passato da Esplora file viene ignorato.
5. **Manuale**: cita un menu File e i comandi Save/Load Nodes, che non esistono più.
6. **Lingua mista**: Settings, log e stati in italiano ("Disconnesso", "Filtro", "Annulla"), il resto in inglese.

## Come diventerebbe la toolbar

**ANALYSIS:** `SCAN  STOP  ◂ FAST ▸  GOTO  Reset Position  [RX]` | `Compare ▾  Use this line ▾  View ▾  Gauge ▾`

**PROJECT:** `Draw  Undo  Reverse  Clear nodes` | `Reference ▾  Generate ▾  Compare ▾  View ▾`

**Testata** (uguale ovunque): `New ▾  Open  Recent ▾  Save  Save As  Export ▾  Line Archive  Settings`. Settings passa dalla toolbar alla testata; la
finestra Prototype si apre da New ▾, Open e pagina iniziale.
**Card dello scan:** da 12 a 8 (Motor, Sensor, Length, Diameter, Speed, Points, PPC, GoTo).

## Ordine consigliato

1. **Difetti** (F1–F5) e **residui** (D1–D7), più i doppioni A1–A6. Nessuna funzione utile persa, rischio basso.
2. **Menu** Compare, Generate, Reference, View, Gauge, Use this line (B1–B6): i comandi sono gli stessi, cambia solo dove stanno.
3. **Miglioramenti di flusso**: archivio nella libreria dei prototipi (B7), confronto automatico col progetto collegato (B1), C1–C4, A7.
4. **Finestra unica** per le tre famiglie e lingua uniforme (F6).

## Decisioni di Stefano

Confermate col "procedi" del 31/12/2026, seguendo i consigli.

1. **STOP, SCAN, FAST e GOTO restano sempre in vista?** Consiglio sì: sono comandi del motore e non vanno in un menu.
2. **Set Offset sparisce del tutto?** Consiglio sì, con l'avviso se nel master è rimasto un offset diverso da zero.
3. **Close**: riporta alla pagina iniziale o chiude la scheda? Consiglio di toglierlo e usare solo la ✕ della scheda.
4. **Lingua dell'app**: tutto in inglese? Consiglio sì, dato che comandi e PDF lo sono già.
