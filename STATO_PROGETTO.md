# RazorGauge — stato del progetto e punto di ripresa

> **Questo è il repository unificato** (`github.com/stefanodemartini/RazorGauge`): CAD, schede,
> app WPF, CLI, libreria fisica e firmware sono versionati insieme. Il firmware attivo è il master
> **0.4.25-RB2** col calibro e lo slave **0.6.7**, entrambi per ESP32 classico, nelle cartelle
> `master/` e `slave/`. Il master ottico **1.0.0-alpha** è in `master_razorgauge/`: preliminare,
> non ancora operativo.
>
> Le copie in `Claude outputs/` e `_archivio_NON_USARE/` non sono sorgenti attive.
>
> Indici: `README.md` per la struttura, `FIRMWARE.md` per firmware/versioni, `MANUALE.md` per l'app.

Aggiornato: 31 dicembre 2026 (punto di ripresa sotto).

## PUNTO DI RIPRESA — 31/12/2026 (9): finestra unica delle famiglie, testi in inglese (gruppo 4)

**Richiesta di Stefano:** procedere con la finestra unica delle famiglie e i testi in inglese. **Fatto:** `Views/GenerateFamilyDialog` al posto delle tre
finestre, da **Generate ▾ → Family of lines…** (Line class, Sink speed, Density); casella per il valore esatto anche per la densità. Settings, stati di
connessione e GOTO, Diagnostic Log, errori e intestazione del CSV in inglese (il firmware non è toccato: `/export` resta com'è). **Corretti:** lo slider
delle densità arrivava a 2.50 g/cm³ e il messaggio parlava di 2.5, ma il limite del fornitore è 2.00; taper quasi nullo scritto "-+0.000" in tabella
e, se serve, nel PDF. **Provato** via harness: 39 file generati (3 progetti, 4 casi) identici a quelli delle finestre vecchie; cambio di scelta,
valori fuori limite, elenchi, menu. **Non provato:** uso col mouse, messaggi del RazorGauge vero (tradotti, stessa logica).
**La razionalizzazione (gruppi 1-4) è finita.** Restano le prove a mano di Stefano sull'app e sul RazorGauge.

## 31/12/2026 (8): indicatore, tratti in cm, finestra Prototype (C3, C4, A7)

**Richiesta di Stefano:** procedere con indicatore, tratti in cm e finestra Prototype. **Fatto:** (C3) Floating/Neutral/Sinking è un indicatore
**In water:**, "—" senza densità, anche nel PDF; (C4) inizio, fine e *Head ends at* solo nel pannello Existing Line, la finestra del peso chiede
solo che cosa si è pesato e i grammi. *Head ends at* si scrive anche prima della pesata e, con due pesate, spostarlo ricalcola le densità. Tolto
*Stretch of the scan* (mai usato in 65 linee d'archivio; al suo posto Analyse from/to, pesata, Whole scan); (A7) nel Prototype un solo **Export .flp…**, che
poi chiede se aprire il progetto. **Corretto:** aprendo una linea floating il pulsante Sink Map restava visibile. **Provato** via harness su copia
dell'archivio: Airflo 40+ con le stesse densità di prima (1.058/0.793), confine 1080→1200→1080 torna identico, pesate vecchie con avviso, linee
importate, linea mai pesata, Clear, scan cancellato, export con e senza apertura. **Non provato:** uso col mouse.

## 31/12/2026 (7): densità del progetto e Set from (C1, C2)

**Richiesta di Stefano:** procedere con la densità del progetto e Set from. **Fatto** (`Views/MainWindow.Density.cs`): la casella si chiama
**Compound ρ (M1)**; **Set from ▾** riunisce From weight e From sink speed (la densità della linea di riferimento resta in Reference ▾); M1 in grigio
nella tabella Nozzles; doppio clic su una densità di segmenti, ugelli o zone = si va dove si imposta. **Corretti:** nei file IsoSink si potevano
riscrivere le densità di M2-M4 (il profilo restava quello di prima); in un progetto nuovo la colonna Sp.W. era modificabile fino al primo
salvataggio e riapertura. **Provato** via harness: doppi clic su linea a 4 materiali, a uno e su file bloccato, voci del menu e i due dialoghi, il
progetto non risulta modificato. **Non provato:** uso col mouse.

## 31/12/2026 (6): l'archivio nella libreria dei prototipi (B7)

**Richiesta di Stefano:** l'archivio nella libreria dei prototipi. **Fatto:** nella finestra Prototype la libreria ha due elenchi, **🗄 Archive** (quello
iniziale) e **📐 Files** (i .flp della cartella, come prima). Un pezzo d'archivio arriva tagliato su inizio e fine dell'analisi, con le densità pesate, e ha
la stessa chiave del pezzo mandato dall'analisi: riconosciuto come lo stesso pezzo fisico. Ricerca a più parole nei due elenchi; aggiornamento
automatico quando l'archivio cambia. **Provato** via harness su copia dell'archivio: 65 linee in 0.12 s, pezzo con tratto scelto (100-1500 cm = 14.00 m),
pezzo a due densità (41.20 g come in archivio), ricerca, linea archiviata a finestra aperta, salva/riapri. **Non provato:** uso col mouse. Resto: vedi (7).

## 31/12/2026 (5): Use this line e Gauge, gruppo dei menu chiuso

**Richiesta di Stefano:** procedere con B5 e B6. **Fatto:** nell'analisi **Use this line ▾** riunisce nuovo progetto, pezzo di prototipo (tolto da
Export ▾, che ora fa solo PDF/CSV/PNG) e legame col progetto; se la linea è collegata il pulsante mostra il nome del progetto. In **Gauge ▾**
*Clear the scan here* (era Clear Scan) e *Clear the scan here and in the gauge* (era Reset All); in vista resta solo Reset Position. **Corretto:**
Reset All cancellava la scansione nell'app anche quando il comando non arrivava al master; ora serve il collegamento e, se il comando non parte,
non si cancella niente. **Provato** via harness col finto master locale: voci e stato, `reset` inviato, pezzo di prototipo, legame tolto.
**Non provato:** RazorGauge vero, comando non consegnato, uso col mouse. B7: vedi (6).

## 31/12/2026 (4): menu Compare, Generate, Reference, View

**Richiesta di Stefano:** procedere coi quattro menu dell'analisi (B1-B4). **Fatto** (`Views/MainWindow.Menus.cs`): **Compare ▾**, **Generate ▾**,
**Reference ▾**, **View ▾** al posto dei comandi sparsi in toolbar, pannelli e riga del log; le voci non possibili sono grigie col motivo. **Nuovo:**
dall'analisi collegata il disegno del progetto si sovrappone senza cercare il file; dal progetto si sovrappone un'analisi collegata o una linea
d'archivio qualsiasi; niente doppioni; una sovrapposizione riaccende le scansioni nascoste. Corretti anche i valori tagliati accanto ai cursori;
scarti della traccia dei taper in mm (erano micron). Toolbar senza scorrimento a 1400 px per progetto (11 pulsanti) e analisi (13). **Provato** via
harness nell'app vera su copia dell'archivio: voci e stato su linee sinking, floating, da archivio e analisi; sovrapposizioni; View. ogni voce apre
la sua finestra. **Non provato:** scelta di un .flp o di un CSV da Windows, uso col mouse. B5 e B6: vedi (5).

## 31/12/2026 (3): PROTOTYPE, terza scelta all'apertura

**Richiesta di Stefano:** all'apertura una terza scelta per creare prototipi da pezzi di flyline esistenti. **Fatto:** scheda
**🧩 PROTOTYPE** nella pagina iniziale (New prototype, Open prototype...) e voce in **New ▾**. Il prototipo resta nella sua finestra, unica per
tutte le schede, e la scheda resta vuota; New parte da un prototipo vuoto e chiede prima di scartarne uno non salvato. **Provato** via harness
nell'app vera: pagina a 1600, 1200 e 900 px (la larghezza minima), nuovo, apri, nuovo con prototipo non salvato, voci del menu. **Non provata a
mano:** la scelta del file in Open prototype. Da fare: le prove a mano aperte qui sotto.

**Razionalizzazione dell'app (richiesta di Stefano, 31/12):** analisi in `ANALISI_RAZIONALIZZAZIONE.md`. **Gruppo 1 fatto** (difetti, residui,
doppioni: F1-F5, D1-D7, A1-A6): selettore Floating/Neutral/Sinking giusto all'apertura, Ctrl+S, tolti Close, Fit View doppio, Save to archive (=
Save), Set Zero, Set/Reset Offset, Read Raw, card Connection/Display/Display Zero/Offset, scheda Grafico di Settings; Connect e Disconnect sono un
pulsante solo; RX ON/OFF e Status in **Gauge ▾**; `.flproto` da Esplora file. Se nel master resta un offset compare una card rossa, clic = azzera.
Trovati e corretti altri tre difetti: salvare Settings riportava lingua del PDF e numero di ugelli ai valori iniziali; LED verde anche da
"Disconnesso"; una scheda chiusa o diventata progetto mentre ritentava la connessione continuava a ritentare. **Provato** via harness, anche con un
finto master locale (collega, offset, RX, scollega). **Non provato** col RazorGauge vero. Toolbar: analisi 1880 px (era 2055), progetto 2415 (era
2490): risolto coi menu, vedi (4).

## 31/12/2026 (2): densita' e velocita' di affondamento nei prototipi

**Richiesta di Stefano:** i pezzi conservano la densita', per vedere nella finestra la sink speed del prototipo assemblato.
**Fatto:** un pezzo puo' avere piu' densita' (`PrototypePiece.DensityZones`), quindi testa + running line resta un pezzo solo, senza
giunzione finta; tagli, flip, split e salvataggio le conservano. Mappa della velocita' della linea finita sotto il grafico, velocita' al
cursore, colonna Sink, velocita' della linea intera, acqua dolce/salata e temperatura nel `.flproto` (`Services/PrototypeSink.cs`, stesso
modello dell'analisi). La libreria legge la densita' misurata se c'e', altrimenti quella del progetto con le sue zone. Export .flp: fino a
4 densita' diventano M1 + zone, diametri non toccati. `flyline assemble` stampa anche la velocita'.
**Provato** via harness su copie: Di3 (1.241/0.781) = analisi (36.05 g, 0.21 ips linea intera), identica anche girata e divisa; prototipo di
3 pezzi salvato/riletto ed esportato/riletto (141.92 g, 1.28 ips); finestra vera con acqua, temperatura e rho scritta in tabella; liste di
taglio dei 5 .flproto di Stefano identiche a prima. **Non provato a mano:** mouse sulla mappa, Export da un'analisi a due densita', aspetto a schermo.
**Open in Profiler con piu' densita' (Stefano, 31/12), provato nell'app vera via harness: non andava, corretto.** L'.flp aveva solo lo scan,
quindi si apriva come ANALISI e le densita' non contavano (valeva gia' per ogni prototipo esportato). Ora l'export scrive anche i nodi, tracciati
tratto per tratto (`DesignNodes`), e il tipo di linea: si apre come progetto. 3 pezzi, 4 densita': 141.95 g contro 141.92, invariato dopo salva e
riapri. Provati anche un prototipo a una densita' e uno senza. Corretta anche la tabella nodi dei profili a zone: mostrava il diametro a meta' della
prima fetta, non quello del nodo (fino a 0.06 mm su un gradino). Finestra di salvataggio non provata.
**Densita' esatte (decisione di Stefano, 31/12):** nei progetti nati da un prototipo la soglia di 0.02 (`DensityMergeThreshold`, regola di
produzione) non vale: contrassegno `ExactDensities` nel .flp, conservato dal salvataggio. Li' non compare neanche l'avviso "stessa densita' a 2
decimali". Altri progetti invariati.
**Famiglie e IsoSink da un prototipo (Stefano, 31/12), provati via harness: tre difetti trovati e corretti.** (1) Famiglia per classe: non
salvava "diametri come disegnati" (`ZoneDensityAdaptDiameters`), alla riapertura i diametri cambiavano: #10 = 318.7 gr invece di 280, #8 = 239.0
invece di 210; ora 280.0 e 210.0, densita' esatte conservate (`ClassFamilyMember`), anche con core. (2) Compensate usava la densita' di M1 su tutta
la linea: 156.7 g contro 141.95 del progetto; ora 142.55 g, massa giusta quarto per quarto (`CompSourceDensity`). (3) Dopo Compensate il
progetto aperto con zone restava calcolato con le densita' dell'IsoSink (128.3 g invece di 141.95), solo a schermo, anche nei progetti normali;
corretto. (1) e (2) valevano per ogni progetto con zone e diametri lasciati come disegnati; nessun .flp Razorblade di Stefano ha zone oltre 0.02.
Controlli: ST27 V.2 identica a prima. Famiglie per velocita' e densita': gia' giuste. Non provati: le finestre di scelta (velocita', classi).
Nell'IsoSink restano i gradini delle giunzioni (0.11-0.24 mm nella prova): e' la geometria dei pezzi.
Provato via harness: pezzi a 1.018/1.022/1.030 distinti, anche dopo salva e riapri; `Phantom ExtraHover V.2 0.30ips #9` si comporta come prima.
**Da sapere:** in 4 dei 5 .flproto di Stefano le rho sono 0: la velocita' compare scrivendole in tabella. Non fatto: velocita' obiettivo con
scostamento per pezzo; velocita' nel PDF della lista di taglio.

## PUNTO DI RIPRESA — 31/12/2026: lista di taglio dei prototipi in PDF

**Richiesta di Stefano:** stampare la cutting list dei prototipi, con schema e istruzioni dal testo gia' nell'app. **Fatto:** pulsante
"Cut list PDF..." nella finestra Prototype (`CutListPdfExporter`, A4, inglese; si apre da solo per la stampa) e `flyline assemble --pdf`.
Disegno di ogni pezzo dall'estremita' marcata coi tagli, disegno della linea finita, caselle da spuntare, avvisi in testa. Lista a schermo
e PDF leggono lo stesso calcolo (`PrototypeAssembler.CuttingPlan`). Aggiunta rispetto al testo dell'app: rimarcare ogni pezzo tagliato.
**Open** della finestra principale apre anche i `.flproto`, da ogni scheda (nell'analisi il pulsante Prototype e' nascosto).
**Provato:** i 5 .flproto di Stefano (copie): testo a schermo identico a prima, PDF controllati; Open via harness. Non provati a mano:
pulsante PDF e finestra Salva. Le prove a mano e i punti aperti del 28 e 30/12 restano validi.

**FATTO il 31/12, vedi sopra (era: da fare alla prossima sessione) - prototipi compensati con pezzi di linea:** nella gestione dei prototipi va conservata
l'informazione della densita', e quindi della velocita' di affondamento, per realizzare profili compensati (IsoSink) unendo pezzi di linea.
Come sta oggi il codice: ogni pezzo ha UNA densita' (`PrototypePiece.DensityGCm3`), usata solo per la massa; la finestra Prototype e il PDF
non mostrano velocita'; con due densita' (testa/running line) dall'analisi la rho resta vuota; "Export .flp" conserva la densita' solo se
e' uguale in tutti i pezzi (`ToFlyLineProject`), altrimenti si perde. Da definire con Stefano prima di scrivere codice.

## PUNTO DI RIPRESA — 30/12/2026: avviso "RX is ON" nell'analisi

**Segnalato da Stefano:** sul grafico dell'analisi non vedeva le maniglie di inizio/fine perche' RX era acceso (voluto: scan
considerato in corso), ma l'app non lo diceva. **Fatto:** con RX acceso e uno scan presente, avviso arancione accanto a "Analyse
from ... to ..." e nel menu del tasto destro al posto di "Cut here"; spento RX, maniglie e tagli tornano. RX non si spegne da solo.
**Provato** via harness sulla finestra vera (RX acceso/spento, con e senza tagli, punti in arrivo); non col RazorGauge collegato.
**Analisi come pezzo di prototipo (Stefano, 30/12):** Export -> "Prototype - use this line as a piece": la linea va nella finestra
Prototype dopo l'ultimo pezzo, scan intero gia' tagliato su inizio/fine dell'analisi (`PieceLibrary.FromScan`, `ExportToPrototype_Click`).
Prima non si poteva: la libreria legge solo i .flp e gli scan stanno nell'archivio. La finestra Prototype ora e' una sola per tutte le
schede e si chiude con l'ultima. Due densita': rho vuota (un pezzo ne ha una) e avviso con punto di divisione e valori; niente media.
**Provato** via harness su copia dell'archivio: T.L.T. #3 0-2743 cm = 20.11 g come nell'analisi; seconda scheda, due densita', RX acceso,
annulla, salva/rileggi .flproto, chiusura schede. Non provato a mano. La libreria a sinistra NON elenca ancora le linee d'archivio.
Le prove a mano e i punti aperti del 28/12 qui sotto restano validi.

## PUNTO DI RIPRESA — 28/12/2026 (2): regola unica per i nomi dei file

**Decisione di Stefano:** `<nome commerciale> <affondamento>ips [IsoSink] #<AFTMA>` (es. `Bellaria Special Opt.2 1.00ips
IsoSink #7.flp`). **Fatto:** regola in `app/Models/LineFileName.cs` (legge anche i nomi vecchi), usata da Compensate, dalle
tre famiglie e dal nome del PDF (niente piu' `_NC`/`_IsoSink`); i pezzi si sostituiscono invece di accodarsi; una variante
col nome del progetto aperto non viene scritta; classe mancante = non aggiunta (le ST27 non la vogliono). **Provato:** 23 casi sui nomi, famiglie per
classe/velocita'/densita' via harness su copia (sorgente intatta). Dialogo Compensate col nome nuovo NON provato.
**Risposte di Stefano:** nei Nautilus 0.5/1.5 il numero e' la velocita'; ST27 senza numero AFTMA; ExtraHover V.2 base = 0.30ips.
**File rinominati (34 .flp in Projects, contenuto identico; il campo `Name` interno si allinea al primo salvataggio)** e i 7 PDF
IsoSink del 28/12 rifatti col titolo nuovo. Non toccati: scansioni `(real)`, altri produttori, PDF vecchi.
**Aperto:** `Bellaria Special Opt.4 0.50ips #8` pesa 255 gr (piu' da #9).
**Poi (28/12):** `Nautilus 1.5 0.50ips.flp` (copia esatta di Nautilus 1.50ips #9) nel Cestino. `Nautilus 0.65ips IsoSink #9`
rigenerata da `Nautilus 0.50ips #9` via harness, .flp e PDF sostituiti, vecchio .flp in `backup_isosink_2026-12-28/`: ora ha il core
20 lb 0.82 mm dell'NC (prima nessuno), 4 densita' chieste ma 3 distinte (0.99/1.00/1.01, M4 libero), 0.592-0.718 in/s, massa +0.11 %
(811.1 gr), peggior 30 cm +0.36 %, coating >= 0.11 mm per lato. "Full Line" conservato dal vecchio IsoSink (l'NC dice Shooting Head).
**Corretto (28/12, Stefano: e' una linea intera):** `Nautilus 0.50ips #9` ora Full Line, con running line da 1670 cm (era tutta testa);
IsoSink 0.65 e PDF rigenerati, profilo e densita' invariati, testa separata dalla running line. Rigenerate anche le
IsoSink 0.50 (0.95/0.97/0.99/1.00; 0.420-0.574 in/s; massa +0.04 %) e 0.60 (0.98/0.99/1.00, M4 libero; 0.557-0.635 in/s; massa -0.03 %),
entrambe a 13 C (la 0.60 era a 20 C), con PDF; nessun avviso sul coating. 
Rigenerate anche le tre **ST27 - 60 V.2 IsoSink** (NC 12 lb 0.60 mm, 20 C, 4 ugelli), con PDF: 0.50 (1.01/1.02/1.03/1.04; 0.430-0.563 in/s;
massa -0.14 %; prima aveva 2 densita'), 0.66 (1.03/1.04/1.06/1.08; 0.606-0.735; +0.21 %), 0.75 (1.04/1.05/1.07/1.10; 0.698-0.846; +0.32 %);
nessun avviso. Nota nelle tre IsoSink ridotta a "Color Optical White"
(Stefano) e PDF riesportati; poi anche nell'NC (vedi sotto).
**PDF senza AFTMA (Stefano):** se il nome non contiene `#n` il PDF non stampa la classe (`showAftma` in FlyLinePdfExporter, app e CLI). I tre PDF ST27 riesportati.
**Laser mark di default (Stefano, 28/12):** casella vuota = dicitura abbreviata dal nome del progetto (`LineFileName.ToLaserMark`, es.
`ST27-60 ISOSINK - 0.50 IPS`), in grigio nella casella e stampata nel PDF (app e CLI); testo a mano ha la precedenza, `-` = nessuna.
`flyline pdf` ora usa il nome del file, non il `Name` interno. Tolta la nota sulla Phantom anche dall'NC `ST27 - 60 V.2` (originale nel
backup 28/12). **Poi (28/12, ok di Stefano):** svuotate 14 marcature a mano copiate da altre linee (Bellaria Special 0.60/1.00, Opt.2 tutte tranne 0.50 #8
e Floating, anche in `Option2/`; NC Phantom Hover V.2 0.70 e 2.50), ora vale il default; riesportati 9 PDF IsoSink (Bellaria Opt.2 0.60 e 1.00 #8,
Nautilus x4, ST27 V.2 x3), testo identico salvo il laser mark. Originali in `FlyLineProfiler/backup_lasermark_2026-12-28/`.
Anche `Phantom Hover V.2 0.70ips IsoSink #9`: marcatura "Phantom Hover #9 Comp." svuotata, PDF rifatto.
**Estensione dell'analisi (Stefano, 28/12; `MainWindow.AnalysisRange.cs`):** la T.L.T. #3 (archivio id 65) finisce con un nodo di giunzione
(1.60 mm a 2744 cm, linea 0.79 mm). Ora inizio e fine dell'analisi si regolano a posteriori (caselle o trascinando start/end sul grafico);
scan mai tagliato, `RangeFromCm/RangeToCm` in `MeasuredLineData`, densita' invariata (e' della pesata). Provato su copia dell'archivio:
0-2743 cm -> 27.43 m, 20.17 g, diam. max 1.02, #3, 0.17 ips, velocita' locale max 0.28 -> 0.18; le altre linee dell'archivio non cambiano.
L'archivio vero NON e' stato modificato: la fine a 2743 la imposta Stefano. Trascinamento col mouse vero da provare.
**Poi (Stefano):** la parte esclusa sparisce dal grafico come nei pezzi dei prototipi (maniglie agli estremi, originale tratteggiato
solo mentre si trascina, tasto destro "Cut here"); vista riadattata, scan sempre intero in archivio.
**Poi (Stefano):** From weight riapre con pesate e pesi gia' inseriti; archivio ordinato per data di scansione, piu' recenti in alto.
**Avvio (Stefano):** l'app parte sempre dalla pagina iniziale; lo scan rimasto nel master si carica solo a richiesta ("Last scan in
the gauge"). SCAN con memoria piena: chiede. SCAN da zero in una linea d'archivio aperta: nuova analisi, non sovrascrive la linea.
Provato con un RazorGauge simulato, non ancora con quello vero.
**PDF dell'analisi (Stefano):** profilo senza colori della velocita' (doppione del grafico in basso), riempito come solido con ombreggiatura e
tratteggio a 45 gradi (`DrawSolidProfile` in ExistingLinePdfExporter). La Sink Map a video resta. Provato su T.L.T. #3 e Airflo Di3 (copia dell'archivio).
**Esportazioni (Stefano):** PDF, CSV e PNG riuniti in un solo pulsante **Export** in alto accanto a Save, in analisi e in progetto (`ExportMenu_Click`).
**Archivio (Stefano):** affondamento in due campi separati, testa e running line; densita' uniforme = un campo solo (linea intera). Le colonne
`sink_head_ips`/`sink_running_ips` c'erano gia' nel database (nessuna migrazione); ora restano vuote se la densita' e' una sola.
**Archivio (Stefano):** cancellazione di una o piu' righe (pulsante, Canc, tasto destro; copia .rgline in `Archive/Deleted`) e legame di
un'analisi a un progetto a posteriori (`ProjectLink.cs`, campo `project_path` gia' esistente, colonna Project; il .flp non cambia). Le schede
aperte seguono cancellazioni e legami. Provato su copia dell'archivio.
**Progetto (Stefano):** aprendo un progetto, il pulsante "N linked analyses" nella barra elenca le analisi collegate e le apre
(`LineArchive.LinkedTo`, confronto sul percorso del file; nascosto se non ce ne sono; segue l'archivio). Provato su copia dell'archivio.
**Confronto di scansioni (Stefano):** finestra `CompareScansWindow` (dall'archivio con piu' righe selezionate, o dall'analisi con lo scan della
scheda): diametri sovrapposti, differenze da un riferimento, valori al cursore, spostamento per scan, PNG. Sola lettura. Provato su copia (61 scan).
**Chiusura 28/12 sera:** app sul Desktop aggiornata all'ultimo commit. **Da provare a mano:** avvio con il RazorGauge vero collegato (pagina
iniziale, scan in memoria solo a richiesta); archivio: tasto Canc, tasto destro, scelta del file nel legame; confronto: rotella e trascinamento.
Nel PDF la tabella TAPER non si spezza piu' fra due pagine (fino a 20 tratti). **Aperto:** `Bellaria Special Opt.2 1.00ips IsoSink #7` non ha PDF.

| Prima (da Projects) | Dopo |
|---|---|
| `Razorblade/Bellaria Special/Bellaria Special #8 0.50ips Opt.2 IsoSink 0.60ips` | `Bellaria Special Opt.2 0.60ips IsoSink #8` |
| `Razorblade/Bellaria Special/Bellaria Special #8 Opt.2 1.00ips_IsoSink` | `Bellaria Special Opt.2 1.00ips IsoSink #8` |
| `Razorblade/Bellaria Special/Bellaria Special #8 Opt.2 1.00ips` | `Bellaria Special Opt.2 1.00ips #8` |
| `Razorblade/Bellaria Special/Bellaria Special #8 Opt.2 Floating` | `Bellaria Special Opt.2 Floating #8` |
| `Razorblade/Bellaria Special/Bellaria Special Opt.2 #7 0.50 ips` | `Bellaria Special Opt.2 0.50ips #8` |
| `Razorblade/Bellaria Special/Bellaria Special Opt.2 #7 0.50 ips #7` | `Bellaria Special Opt.2 0.50ips #7` |
| `Razorblade/Bellaria Special/Bellaria Special Opt.2 #7 0.50 ips #7 1.00ips` | `Bellaria Special Opt.2 1.00ips #7` |
| `Razorblade/Bellaria Special/Bellaria Special Opt.2 #7 0.50 ips #7 1.50ips` | `Bellaria Special Opt.2 1.50ips #7` |
| `Razorblade/Bellaria Special/Bellaria Special Opt.2 #7 0.50 ips #7 1.00ips IsoSink 1.00ips` | `Bellaria Special Opt.2 1.00ips IsoSink #7` |
| `Razorblade/Bellaria Special/Bellaria Special #8 Floating` | `Bellaria Special Floating #8` |
| `Razorblade/Bellaria Special/Bellaria Special #8 Floating 0.60ips` | `Bellaria Special 0.60ips #8` |
| `Razorblade/Bellaria Special/Bellaria Special #8 Floating 1.00ips` | `Bellaria Special 1.00ips #8` |
| `Razorblade/Bellaria Special/Bellaria Special #8 0.50ips Opt.4` | `Bellaria Special Opt.4 0.50ips #8` |
| `Razorblade/Bellaria Special/Option1/Bellaria Special #8 0.50ips Opt.1` | `Bellaria Special Opt.1 0.50ips #8` |
| `Razorblade/Bellaria Special/Option2/0.5 ips/Bellaria Special Opt.2 0.50ips #8 1.00ips` | `Bellaria Special Opt.2 1.00ips #8` |
| `Razorblade/Bellaria Special/Option2/1 ips/Bellaria Isosink 1.00ips #8` | `Bellaria Special Opt.2 1.00ips IsoSink #8` |
| `Razorblade/Bellaria Special/Option2/1 ips/Bellaria Special 1.00ips #8 ` | `Bellaria Special Opt.2 1.00ips #8` |
| `Razorblade/Phantom/Phantom Hover V.2 0.70ips` | `Phantom Hover V.2 0.70ips #9` |
| `Razorblade/Phantom/Phantom Hover V.2 0.70ips 2.50ips` | `Phantom Hover V.2 2.50ips #9` |
| `Razorblade/Phantom/Phantom Hover V.2 0.70ips IsoSink 0.70ips` | `Phantom Hover V.2 0.70ips IsoSink #9` |
| `Razorblade/Phantom Extrahover/Phantom ExtraHover V.2` | `Phantom ExtraHover V.2 0.30ips #9` |
| `Razorblade/Phantom Extrahover/Phantom ExtraHover V.2 2.40ips` | `Phantom ExtraHover V.2 2.40ips #9` |
| `Razorblade/Phantom Extrahover/Phantom ExtraHover V.2 2.40ips IsoSink 2.40ips` | `Phantom ExtraHover V.2 2.40ips IsoSink #9` |
| `Razorblade/Phantom Extrahover/Phantom ExtraHover V.2 IsoSink 0.62ips` | `Phantom ExtraHover V.2 0.62ips IsoSink #9` |
| `Razorblade/Nautilus/Nautilus 0.5` | `Nautilus 0.50ips #9` |
| `Razorblade/Nautilus/Nautilus 0.5 IsoSink 0.50ips` | `Nautilus 0.50ips IsoSink #9` |
| `Razorblade/Nautilus/Nautilus 0.5 IsoSink 0.60ips` | `Nautilus 0.60ips IsoSink #9` |
| `Razorblade/Nautilus/Nautilus 0.5 IsoSink 0.65ips` | `Nautilus 0.65ips IsoSink #9` |
| `Razorblade/Nautilus/Nautilus 1.5` | `Nautilus 1.50ips #9` |
| `Razorblade/Nautilus/Nautilus 1.5 IsoSink 1.50ips` | `Nautilus 1.50ips IsoSink #9` |
| `Razorblade/ST27 60 (2nd version)/ST27 - 60 V.2 IsoSink 0.50ips` | `ST27 - 60 V.2 0.50ips IsoSink` |
| `Razorblade/ST27 60 (2nd version)/ST27 - 60 V.2 IsoSink 0.66ips` | `ST27 - 60 V.2 0.66ips IsoSink` |
| `Razorblade/ST27 60 (2nd version)/ST27 - 60 V.2 IsoSink 0.75ips` | `ST27 - 60 V.2 0.75ips IsoSink` |
| `ST27 - 60 0.30ips IsoSink 0.20ins` | `ST27 - 60 0.20ips IsoSink` |

## PUNTO DI RIPRESA — 28/12/2026: la linea compensata si chiama "IsoSink" (non piu' "C")

**Decisione di Stefano:** tutto cio' che riguarda una linea compensata si chiama **IsoSink** al posto di "C". Regola
aggiunta in CLAUDE.md. Le note storiche qui sotto e i documenti di progetto (`compensation*.md`) restano com'erano: "file C" = IsoSink.
**Fatto (app, CLI, MANUALE):** nome dei file nuovi `<progetto> IsoSink 0.50ips[ 3noz].flp`; pulsante "Create IsoSink
file", messaggi, tooltip, legenda; PDF "IsoSink profile" (anche in cinese) e suffisso `_IsoSink` (omesso se il nome lo
contiene gia'). Il comando resta "⚖ Compensate…" e il progetto non compensato resta "NC". Chiave JSON
`IsCompensatedDerivative` e nomi interni del codice invariati.
**Corretto insieme:** un progetto NC con zone a materiale proprio usciva in PDF come "C — Compensated profile" con
suffisso `_C`: ora "NC — Multi-material profile" e `_NC`, perche' non e' una linea compensata.
**File esistenti:** il 28/12, su richiesta di Stefano, rinominati i 14 `.flp` compensati in Projects da "C" a "IsoSink"
(solo il nome del file, contenuto identico; il campo `Name` interno dice ancora "C" fino al prossimo salvataggio dall'app
e lo usa solo la CLI). PDF gia' esportati e zip di backup non toccati. "Regenerate" riconosce entrambi i nomi.
**PDF vecchi (28/12, richiesta di Stefano: riesportarli come IsoSink):** 11 PDF "C" in Projects, nessuno cancellato.
Riesportati accanto ai vecchi, stessi pesi: Nautilus 0.5 IsoSink 0.65ips (M1 e M2 coincidono a 1.02: da rigenerare),
Phantom ExtraHover V.2 IsoSink 0.62ips. **NON messi in cartella 5**, perche' il .flp e' quello convertito il 19/11, non
valido, e il foglio cambierebbe (poi rigenerati, sotto): Bellaria #8 Opt.2 0.60 e 1.00 (max 1.13 -> 1.41 g/cm3), Nautilus 1.5 1.50 (1.19 -> 1.41),
ExtraHover 2.40 (1.53 -> 3.57), Hover 0.70. **Senza .flp 4:** Coastal 1.00,
Bellaria #8 Floating 1.00, Phantom 2.40ips C, STD 27g 60.
**Le 5 rigenerate (28/12, ok di Stefano):** Compensate dell'app (`WriteCompensatedFile` via harness, 4 ugelli) dagli NC,
.flp sovrascritti e PDF esportati; vecchi in `FlyLineProfiler/backup_isosink_2026-12-28/`. NC non modificati.
| IsoSink | ugelli g/cm3 | in/s reali per tratto | massa tot. vs NC | peggior 30 cm | coating min per lato |
|---|---|---|---|---|---|
| Bellaria #8 Opt.2 0.60 | 1.01/1.02/1.03/1.05 | 0.546-0.650 | -0.04% | -0.35% | 0.06 mm |
| Bellaria #8 Opt.2 1.00 | 1.07/1.19/1.27/1.44 | 0.808-1.140 | +0.23% | -2.10% | 0.04 mm |
| Nautilus 1.5 1.50 | 1.10/1.17/1.27/1.40 | 1.326-1.654 | +0.22% | -1.89% | 0.09 mm |
| Phantom Hover V.2 0.70 | 1.01/1.02/1.03/1.05 | 0.626-0.767 | 0.00% | -0.40% | >= 0.10 mm |
| ExtraHover V.2 2.40 | 1.21/1.38/1.64/2.00 (tetto) | 1.712-2.717 | +0.50% | -4.73% | 0.05 mm |
NC di partenza: Bellaria 0.60 = `Bellaria Special Opt.2 #7 0.50 ips.flp` (Name interno "#8 0.50ips Opt.2", massa identica;
0.60 e' sopra il suo intervallo 0.36-0.49 in/s); Nautilus 1.5 non ha core: usato in copia il 20 lb 0.82 mm dell'IsoSink a
massa conservata. Solo Hover 0.70 e' senza avvisi (coating sotto 0.10 mm nelle altre). Riesportato anche il PDF di
ExtraHover 0.62 con le etichette spostate a mano, che la CLI ignora (come la posizione del laser mark).
**Provato:** build app e CLI; PDF da CLI su copie di Nautilus 1.5 C 1.50ips (IsoSink, bilingue) e Phantom Hover (zone);
espressione del nome provata a parte (vecchio e nuovo). Creazione di un file IsoSink provata via harness, senza passare dal dialogo.
**App sul Desktop:** RazorGauge.exe 28/12. Master 1.0.22 ancora NON caricato.

## PUNTO DI RIPRESA — 23/12/2026: ANALISI e PROGETTO separati (due tipi di scheda)

**Richiesta di Stefano:** "le due fasi sembrano confondersi": analisi di una coda esistente (da copiare o verificare
dopo la produzione) e progetto. **Scelte (domande del 23/12):** (1) schede di due tipi, niente interruttore Design Mode;
(2) analisi -> archivio, .flp = progetto + linea di riferimento; (3) si scansiona solo nell'analisi (verifica
post-produzione = analisi + "Compare with project"); (4) vecchi .flp con scan+nodi = progetto, lo scan diventa la linea
di riferimento, proposto all'archivio se non c'e'; .flp con solo scan = analisi.
**Fatto (app):** `TabKind` None/Analysis/Project (`Views/MainWindow.Workspace.cs`); pagina iniziale nella scheda vuota;
badge + bordo intestazione + linguetta colorati (analisi #2BB3C0, progetto #E8913A); New ▾ (analisi/progetto, altro tipo
-> nuova scheda); Open: il tipo segue il file, altro tipo -> nuova scheda; analisi: Save = archivio, Save As e Prototype
nascosti, "Compare with project…", "📐 New project from this line…" (archivia prima se serve), chiede sempre prima di
scartare uno scan non archiviato (anche Untitled); progetto: niente scansione (la scheda lascia il RazorGauge), scan =
"Reference line" magenta visibile, "📎 Reference line…" (scelta dall'archivio, `ArchivePickDialog`), "🗄 Archive
reference…", "Remove reference", "Fit from reference…"; vecchio progetto: riferimento trovato nell'archivio per punti
identici (`LineArchive.FindByScan`) e collegato; nuova analisi si collega al RazorGauge se libero; dati che arrivano in
una scheda vuota -> analisi. Archivio: "🔬 Open as analysis", la scheda vuota in vista viene riusata.
**Provato (harness, archivio in cartella temporanea, nessuna connessione al RazorGauge, file reali in sola lettura):**
scheda vuota -> pagina iniziale; DT.flp (scan+nodi) -> progetto, riferimento non archiviato, pulsante Archive reference;
Med returned.flp (solo scan) da una scheda progetto -> chiesta nuova scheda; in scheda nuova -> analisi, Save ->
archivio (path null, non dirty); DT riaperto dopo aver archiviato il suo scan -> collegato (uid); linea d'archivio ->
analisi; New project from line -> progetto con riferimento; punto in arrivo in scheda vuota -> analisi. Cartella
Projects: 0 file modificati. Linguette colorate della ShellWindow NON viste nell'harness (icona non trovata fuori
dall'app): da guardare nell'app.
**App sul Desktop:** RazorGauge.exe 23/12 11:56 (analisi e progetto separati + campi/AFTMA + solo Sink Map). Master 1.0.22 ancora NON caricato.
**Da fare:** Stefano prova l'app; poi eventuale confronto misurato vs progetto piu' ricco per la verifica post-produzione.
**Poi (23/12):** pannello Existing Line dell'analisi: i campi (prima testo monospazio in basso a sinistra) ora sono caselle
con etichetta per sezione (Profile, Mass, Density, Sink speed) + nuovo riquadro grande **AFTMA #** (classe dai primi 30 ft,
grani, nominale della classe e differenza, peso dichiarato dall'archivio). Provato con harness su copia del DB: Airflo Di3
#9 (253.0 gr, nominale 240), ST27_reverse #8 (204.5 gr, nominale 210), linea senza densita' -> "—".
Poi: AFTMA al posto di AFFTA in tutti i testi (app, CLI, MANUALE; nomi interni e colonna DB invariati). Pannello
analisi: tolto il grafico in/s (ridondante con la Sink Map, resta nel PDF), Sink Map a tutta altezza con lettura al
mouse (posizione, Ø, velocita' locale del punto piu' vicino). Lettura al mouse NON provata nell'harness: da provare.

## PUNTO DI RIPRESA — 21/12/2026 notte: fermata del motore durante lo scan + watchdog nell'app

**Fatto:** durante uno scan (21/12 sera) il motore si e' fermato da solo; Stefano l'ha fatto ripartire. Causa NON
accertata. Dal firmware, in SCAN il motore si ferma solo per: (a) watchdog del master (encoder fermo >= 5 s, non in goto)
-> STOP allo slave — ipotesi piu' probabile, non verificata; (b) pulsante SCAN dello slave o disturbo su quell'ingresso;
(c) riavvio dello slave; (d) STOP dall'app (solo se premuto). L'app non ha log su file; il watchdog prima scriveva solo
sulla seriale USB del master.
**Modifica:** master **1.0.22-alpha** (compila 85%, NON caricato) manda `{"type":"watchdog",...}` all'app quando il
watchdog ferma un motore che girava; app: riga "MOTORE FERMATO DAL MASTER ..." nel Diagnostic Log + card "STOP
(watchdog)". Codice app committato, NON ancora sul Desktop (app aperta). Archivio: corretti nel DB 10 linee RazorBlade
rimaste Competitor (vedi sotto).
**Da fare domani:** (1) chiusa l'app: publish + Desktop; (2) caricare master 1.0.22 (upload con BOOT se serve);
(3) a macchina ferma leggere /diag dello slave (lastControl, lastCommandAgeMs, uptime = riavvio?); (4) se la fermata si
ripete, guardare il Diagnostic Log: con la riga del watchdog = linea che non avanzava (slittamento/impuntamento), senza =
pulsante/riavvio slave.

## PUNTO DI RIPRESA — 21/12/2026: ARCHIVIO DELLE LINEE (nuova impostazione dell'app)

**Decisione di Stefano:** da una parte l'archivio delle linee scansionate (banca dati: linee di altri produttori o
RazorBlade per verifica post-produzione; profilo, peso, densita', velocita' di affondamento); dall'altra i progetti
RazorBlade (.flp, Design invariato) per la produzione; una linea esistente puo' essere template di un progetto.
Scelte (domande del 21/12): **SQLite + export JSON**, **solo questo PC**, migrazione con **lista di revisione**, dati in
piu': progetto di riferimento, lotto/matricola, colore/fornitore, valori dichiarati (peso gr, testa m, lunghezza m, sink).
**Fatto (app):** `Models/ArchivedLine.cs`, `Services/LineArchive.cs` (DB `Documenti\FlyLineProfiler\Archive\LineArchive.db`,
backup a ogni avvio in Archive\Backups (ultimi 20), colonne ricercabili + profilo blob + pesate JSON, statistiche in
cache; `RAZORGAUGE_ARCHIVE_DIR` per le prove), finestra **Line Archive** (lista/filtri, fotografia, profili sovrapposti,
Open in scan view, New project from this line, Details, PDF, Export/Import *.rgline, Delete), **Import .flp files**
(lista di revisione: marca da cartella, modello/taglia dal nome, provenienza RB da "real", scan identici e backup non
spuntati; .flp mai modificati), pannello Existing Line: **Save to archive** (la scheda resta legata: Save/Ctrl+S
aggiorna l'archivio). Progetto da template: scan copiato, nodi Fit from Scan automatico, `TemplateLineUid` nel .flp;
il compound si fa dopo aver scelto il core con From existing line. MANUALE §6c.
**Correzione:** radio Fresh/Salt (Existing Line) e Floating/Neutral/Sinking con GroupName fisso condiviso fra schede ->
due schede con acqua diversa = rimbalzo infinito (stack overflow, trovato dalla prova); ora per pannello / per scheda.
**Provato (harness, archivio in cartella temporanea, file reali in sola lettura):** lista 76 .flp con scan, 70 spuntati
(duplicati: ST Rossa/ST Rossa Floating = stesso scan di ST Rossa (special); Phantom ExtraHover V.2 (3 file) = stesso
scan di Phantom Hover.flp; backup Phantom Hover); import di 4 -> Di3 ρ 1.241/0.781, 36.05 g, 30 ft 253.0 gr AFFTA #9,
affondamento 0.21/2.27/floating; apri in scheda, cambia acqua, Save -> archivio aggiornato; template -> 5 segmenti rms
0.02 mm, uid nel progetto; Save to archive da una scheda .flp; export/import .rgline (300 KB, stesso uid); cartella
Projects: 0 file modificati. DB ~85 KB per linea.
**App sul Desktop:** RazorGauge.exe 21/12 21:10 (archivio; marca RazorBlade normalizzata; Sink Map anche nel pannello Existing Line; archivio vuoto -> Import .flp files; Sink Map a colori come nel progetto nell'archivio e nel PDF di analisi, grigio = floating).
**Archivio reale (21/12 sera):** 62 linee importate da Stefano + scansione nuova "Object 1" salvata direttamente. 10 file
fuori dalla cartella Razorblade (Reverse, Reverse 27, Salmon 55g Bianca/Rossa/Tricolor, ST 55, ST Rossa (special), ST27 - 65,
STD 27g 60 (Italian Flag) e "2") avevano marca scritta a mano e provenienza rimasta Competitor -> corretti nel DB su richiesta
(-> RazorBlade - prototype, marca "RazorBlade"), backup Archive/Backups/LineArchive_before_brandfix_20261221.db. Codice:
nell'import la marca RazorBlade cambia la provenienza; Save scrive sempre "RazorBlade".
**Da fare:** Stefano: aprire Line Archive -> Import .flp files, rivedere la lista (i file nella radice di Projects non
hanno marca) e importare; provare Save to archive su uno scan nuovo e New project from this line. Poi: libreria pezzi
del Prototype dall'archivio (oggi legge i .flp), confronto misurato vs progetto per le linee "production check".

## PUNTO DI RIPRESA — 21/12/2026 sera: densita' da pesata, linea esistente vs progetto

**AGGIORNAMENTO (21/12 sera) — SOSTITUISCE l'interruttore Existing line / Design descritto sotto.** App sul Desktop: RazorGauge.exe 21/12 16:37 (con floating e riquadri).
**Decisione di Stefano:** "scan = linea esistente, design = progetto"; nello stesso file due cose INDIPENDENTI; il ponte
serve (lo scan di una linea esistente serve spesso a copiarla); fotografia anche in PDF.
**App:** interruttore tolto (progetto tornato a compound + core come prima, barra Design Project su due righe con
"Compound rho"). Nuovo `FlyLineProject.MeasuredLine` (`Models/MeasuredLine.cs`: densita' singola o testa/running +
HeadEndCm + pesate registrate). Vista Scan: pannello **Existing Line** (From weight con V dallo scan, Whole scan /
tratto / testa+running pesate separate; Head ends at; acqua; Analysis PDF; Clear) con la **fotografia**: densita' e pesate,
profilo, massa, 30 ft -> AFFTA, baricentro, velocita' teorica a corpo rigido (linea, testa, running) e locale (ogni punto
cilindro isolato), grafico in in/s; confine testa sul grafico dello scan. Calcolo in `Services/MeasuredLineAnalysis.cs`
(core escluso), PDF in `Services/ExistingLinePdfExporter.cs`. Design: **"From existing line..."** = ponte: densita'
misurata -> compound per il core del progetto a MASSA MISURATA conservata (testa+running -> M1 + zona M2 "Head",
diametri non adattati). File col vecchio interruttore (Di3.flp) convertiti all'apertura (densita' nella vista Scan,
zona Head tolta dal progetto).
**Provato con l'harness (copie dei file):** Di3 convertito: testa 1.241 fino a 1200 cm, running 0.781; massa 36.05 g,
30 ft 253.0 gr AFFTA #9, corpo rigido linea 0.21 ips, testa 2.27, running -1.62 (galleggia), PDF generato e controllato.
Ponte su Nautilus 0.5 real con core 0.57/1.15 e misura finta 1.10/1.00: compound 1.0928/0.9634, masse del progetto
19.545/36.707 g contro misurate 19.545/36.706 g; linea misurata invariata.
**Poi (Stefano):** "se ci sono affondamenti negativi scrivi sempre floating; evidenzia densita' e velocita' teorica".
Fatto: velocita' negative scritte sempre "floating" (testo, PDF, legende; la curva locale che galleggia sta a 0 in verde
acqua, le linee di corpo rigido che galleggiano tratteggiate a 0); due riquadri in cima al pannello e al PDF: arancione
DENSITY, blu THEORETICAL SINK SPEED. Di3: "Whole line 0.21 ips · Head 2.27 ips · Running line floating", locale
"floating – 2.58 ips". Controllati screenshot e PDF.

**Stato macchina:** master 1.0.21-alpha e slave 0.6.12 caricati (GOTO provato: "funziona", sezione sotto). App nuova (RazorGauge.exe 21/12 16:05, From weight anche senza nodi: Existing line/Design + testa e running line pesate separatamente; barra Design Project su due righe)
sul Desktop (vedi sotto).
**Domanda di Stefano:** "From weight" restituisce la densita' del compound o dell'assieme compound+core?
**FATTO (codice):** fino a oggi un solo significato: con core noto restituiva il COMPOUND, (m - rho_core*V_core)/(V - V_core);
senza core m/V. V sempre dai NODI disegnati, mai dalla scansione. Etichetta "rho = m / V" sbagliata col core.
**Decisioni di Stefano (21/12):** analisi di una linea esistente e progetto sono due cose diverse.
- Linea esistente (analisi): densita' REALE = dell'ASSIEME (compound + core), m/V; la linea e' un CORPO OMOGENEO (il core
  non entra nei calcoli: peso, affondamento). Volume DALLA SCANSIONE, i nodi solo come controllo.
- Progetto: al costruttore si da' il compound, tenendo conto del core scelto (come prima).
- Interruttore nel file, in inglese.
**Misura (59 file con scan + nodi, stesso tratto):** volume dai nodi vs scansione: entro +/-0.2% dove i nodi seguono lo
scan (Nautilus/Phantom real, Buck, Sixth Sense, Soldarini, Verde), -0.6..-2.1% con nodi radi (Celestial, ST27 V.2),
+10..+20% dove i nodi sono un progetto sopra uno scan (Rosa ST27 Original, WF Gialla Original, Coastal Original).
Con V dai nodi la densita' sarebbe sbagliata della stessa percentuale.
**App (fatto):** `FlyLineProject.IsExistingLine` (default false = Design, tutti i file vecchi). Barra in alto:
**Existing line / Design**. Existing line: `LineCore.FromProject` e `CurrentCoreModel` = null (core ignorato anche in CLI e
prototipi), etichetta "Line rho:" (Design: "Compound rho:"), nessuna riscalatura dei diametri al cambio di densita'
(la geometria e' quella misurata). Il cambio di modo non riscrive densita': lo stato dice come cambia il peso calcolato.
Dialogo From weight: Existing line -> V = integrale di pi/4*D^2 sui punti dello scan (FilteredY, senza smoothing), scope
Whole scan / Head / Custom / tratto from-to; riga "Volume from the nodes (check)" con Delta%, avviso oltre 2% (il peso
mostrato dopo viene dai nodi e differira' circa della stessa %), avvisi per scan che non copre il tratto e buchi > 3 cm.
Design -> "Compound density" con il core usato (Diam, rho) e m/V dell'assieme come confronto; senza core "Density (m / V)".
**Provato con l'harness (file veri, nessun salvataggio):** Nautilus 0.5 real: scan 54.475 cm3, nodi +0.04%; WF Gialla
Original: nodi +19.85% -> avviso; Phantom Hover (core 0.72/1.056): Existing line peso 61.13 -> 60.54 g (core tolto),
Design compound 0.97 con m/V 0.99. Immagini dei dialoghi controllate.
**Testa e running line di densita' diversa (Stefano, 21/12):** con una pesata sola From weight da' la MEDIA (una pesata =
una equazione, due incognite). Decisione: secondo dato SOLO da pesate separate (testa e running line staccate); solo DUE
materiali (piu' tratti = linee compensate = progetto, non analisi). App: opzione "Head and running line weighed
separately (two materials)" (Existing line con scan): tratto from-to + peso per pezzo, rho = m/V dallo scan per ognuno,
controllo nodi; Apply: running line = M1, testa = zona M2 "Head" dall'inizio linea alla fine del tratto testa, zone
esistenti sostituite con conferma. In Existing line una zona NON adatta mai i diametri (ApplyZoneDensities forzato a
"No", domanda non fatta). Se |rho_testa - rho_RL| <= 0.02: un solo materiale (m1+m2)/(V1+V2).
Harness su Nautilus 0.5 real con pesi inventati: testa 0-1000 cm 20 g, RL 1000-3751 cm 30 g -> rho 1.126 / 0.817, masse
dell'app 19.98 / 30.03 g, diametri invariati; 18.5 + 38.2 g -> un materiale 1.041, totale 56.72 g; tratti sovrapposti ->
Apply disattivato.
**Segnalato da Stefano:** in Existing line From weight diceva "No segments yet" (progetto con lo scan ma senza nodi):
richiedeva sempre i segmenti. Corretto: in Existing line basta lo scan (provato su "Med returned.flp", 0 nodi).
Barra Design Project su due righe (From weight/From sink speed/acqua prima tagliati a destra), Existing line / Design
subito dopo il titolo, arancione in Existing line.
**Provato da Stefano (21/12, app 16:05):** "ora funziona" (Existing line + From weight).
**Decisioni chiuse (non riproporre):** analisi = assieme m/V corpo omogeneo, V dallo scan; progetto = compound col core;
secondo dato per testa/running line SOLO pesate separate; massimo due materiali (linee compensate = progetto).
**Da fare (Stefano):** su una linea pesata: Existing line -> From weight con peso intero; controllare Delta% nodi/scan;
se l'asola e' nel tratto scansionato, escluderla col tratto from-to (l'ombra del tratto doppio falsa il volume).
Densita' molto sensibile al diametro: 0.01 mm su 1.00 mm = 2% di densita' -> usare scan del lettore attuale.

## PUNTO DI RIPRESA — 21/12/2026: GOTO POS (posizionamento su un punto + cursore nel grafico)

**Stato macchina:** sulla macchina master 1.0.20 e slave 0.6.10 (nessun caricamento oggi). App nuova sul Desktop
(RazorGauge.exe 21/12 12:54: GOTO solo in avanti, sull'asse della ruota, cursore solo durante il GOTO). Firmware nuovi scritti e compilati, NON caricati.
**Richiesta di Stefano:** GOTO per portare la coda di topo su un punto preciso, partendo dall'inizio o da un punto noto;
il motore si ferma sull'encoder; durante il moto un cursore nel grafico dello scan mostra la posizione attuale.
**FATTO (codice, letto prima di cambiare):** il goto esisteva gia' (slave 0.6.8+ ripianificato sull'encoder, prove del
25-27/11 ferme a 1499.90-1499.97 su 1500). Difetto trovato nel master: il bersaglio veniva sostituito col cm SALVATO piu'
vicino dello scan in memoria -> bersaglio oltre la fine dello scan = fermo all'ultimo cm salvato; con punti vecchi in
memoria bersaglio sbagliato (era la nota "dopo una prova va sempre dato reset" del 27/11). Dalla 1.0.16 la ricerca non
serve (indice del cm = posizione encoder): tolta.
**Master 1.0.21:** niente ricerca; `goto_pos` (cm con 2 decimali) ogni 200 ms durante il goto; POS allo slave ogni 50 ms;
`setpos <cm>` (punto noto); risposta anche se gia' sul bersaglio. **Slave 0.6.11:** arresto a <= 1 impulso (era 3).
**Correzione di Stefano (21/12):** il motore tira la linea solo in avanti; all'indietro la allenta e non la riporta
(servirebbe un motore di trazione a sinistra). => GOTO SOLO IN AVANTI a tre livelli: app (dialogo rifiuta un target
dietro la partenza), master 1.0.21 (rifiuto con reason "behind", verso sempre avanti), slave 0.6.11 (rifiuta 'B' e
bersagli non davanti all'encoder). Target superato = riportare la linea a mano, poi partenza zero o punto noto; l'app
lo dice ("Target superato di X cm"). Per questo l'arresto a 1 impulso conta: un errore in eccesso non si recupera.
**Riferimento = ASSE DELLA RUOTA (Stefano 21/12):** il suo uso: apre il file dello scan, mette il punto di partenza
sull'asse della ruota (= 0), sceglie il punto, il motore si ferma con quel punto sull'asse della ruota. Prima l'app
portava il punto sotto il LASER (2.80 cm oltre la ruota): corretto nell'app, firmware invariato (app: asse = laser +
MEAS_OFFSET_CM, offset letto da /encoder = ticks/ppc - cm). Verificato: X dello scan = distanza dal segno 0 messo
sull'asse della ruota al resetpos (firmware: cm N salvato quando il punto N e' sotto il laser, mediana del tratto
N-1..N, quindi il punto X del grafico descrive il cm prima di X); file Airflo 40+ Untitled.flp: X da 0 a 2212, l'app non
sposta le X. Prova a banco simulata: resetpos -> cursore 0.00; goto 1500 -> firmware 1497.20 -> arrivo 1499.99.
**App:** dialogo GOTO (partenza: qui / zero = Reset Position / punto noto = setpos; target a 2 decimali; solo in
avanti; tutte le posizioni sull'asse della ruota); tasto destro sul grafico "Go to here (GOTO)..."; cursore magenta nella posizione + target tratteggiato,
resta dopo l'arresto, sparisce con FAST/SCAN. Funziona anche coi firmware attuali (cursore a cm interi, "punto noto"
rifiutato con messaggio). Provato SENZA macchina: messaggi finti al ViewModel (firmware nuovo e vecchio) e immagine
del cursore; NON provato sulla macchina.
**21/12 pomeriggio — caricati master 1.0.21 e slave 0.6.11** (/gauge: fw 1.0.21-alpha, slaveFw 0.6.11). Prova di Stefano:
"sembra tutto bene"; unico difetto: rallenta avvicinandosi ma si ferma di colpo sul target. **Slave 0.6.12** (frenata
uniforme: v = sqrt(2 x 600 x passi mancanti), minimo 40 Hz, arresto sul target; simulazione `strumenti/sim_goto_frenata.py`:
arresto a 40-70 Hz invece di ~400, 1500 cm in ~195 s). Compila, NON caricato.
**21/12 — slave 0.6.12 caricato** (/gauge: slaveFw 0.6.12). Stefano: "funziona correttamente". Chiesto: la linea del
cursore deve sparire a fine GOTO (prima restava nel punto d'arrivo) -> app: cursore e target solo durante il GOTO,
posizione finale nello stato GoTo e nel log.
**Da fare (prova, Stefano):**
1. ~~Caricare lo slave 0.6.12~~ fatto, prova OK (Stefano). Restano da guardare: GOTO lungo (es. 1500) e corto (es. 5 cm) -> frenata continua, nessuno
   strappo all'arresto, posizione finale nel log. Se la frenata e' troppo lunga/corta: GOTOPOS_DECEL (600).
2. Linea col punto di partenza sull'asse della ruota, GOTO con partenza "zero", target 1500 -> cursore che avanza,
   arresto: posizione finale nel log (atteso entro +/-0.03 cm), segno dei 1500 SULL'ASSE DELLA RUOTA.
3. Da li' GOTO "here" a 1600, poi "known point" (es. 1600.00) e GOTO 1650: controllare lo spostamento reale di 50 cm.
4. Target oltre la fine di uno scan in memoria: deve arrivare al target (prima si fermava a fine scan).
5. GOTO con target dietro la linea: rifiutato dall'app; il motore non deve muoversi.

## PUNTO DI RIPRESA — 18/12/2026: blocco del master risolto (1.0.16), caricati master 1.0.18 e slave 0.6.9

**Stato macchina:** master 1.0.15 acceso, dati cancellati con `reset` (anche encoder a 0; Stefano: scan gia' salvato
nell'app). Firmware **1.0.16-alpha** scritto e compilato (84%), NON caricato.
**FATTO (misurato, 18/12, nessuno scan in corso):** master con 3563 punti in memoria (cm 3569), heap 55 KB (min 50 KB).
Loop fermo ~8 s ogni ~8.5 s (loopMax 8002 ms; messaggi WebSocket a buchi di 8-10 s). /gauge: intestazioni in 0.15 s, corpo
di 3106 byte mai arrivato, connessione chiusa dal master a ~8 s; /encoder (150 byte) in 0.01 s. Handshake WebSocket nuovi
falliti. La finestra Sensor dell'app chiede /gauge ogni 0.7 s e andava sempre in timeout (5 s), richiedendo subito.
Dopo `reset` (nessun riavvio): heap 194 KB, loopMax 23 ms, /gauge completo in 0.02-0.1 s.
**Causa:** ogni punto dello scan era un `new DataPoint` (~39 byte di heap l'uno: 139 KB liberati da 3563 punti). Oltre
~3500 punti lo stack di rete non manda piu' le risposte grandi e il loop resta bloccato nella scrittura. E' lo stesso quadro
del 14/12 (blocco a cm ~3500, heap 58-62 KB, `motor OFFLINE`, WebSocket nuovi in timeout). Non dipendeva dalla 1.0.15 ne'
dal logger. Il dettaglio di quale allocazione fallisce nello stack di rete non e' misurato (heap a blocchi grandi non esposto).
**1.0.16:** punti in un array statico per cm (100 m, diametro int16 in micron, 20 KB fissi allocati all'avvio), nessuna
allocazione durante lo scan, protocollo con l'app invariato (vedi FIRMWARE.md).
**18/12 pomeriggio — 1.0.16 caricata (Stefano), scan in corso, controllo ogni 10 s da PC:** FATTO: heap costante
169-171 KB da cm 1343 a cm 3018, loopMax 6-11 ms, /gauge in 0.01-0.06 s; superati i 3550 cm senza blocchi (prima: blocco a
~3500). Il blocco della memoria e' risolto.
FATTO, problema DIVERSO: alle 12:18:00 il PC ha perso il collegamento via cavo (Ethernet "link lost", ripreso 12:18:04, log
di Windows; per qualche secondo Windows e' passato al WiFi). Il master e' rimasto fermo fino a 40 s (loopMaxAll 40051 ms),
wsDrops 1 -> 11 (riconnessioni dell'app), heap 171 -> 157 KB e poi stabile. Persi 132 cm di punti: buchi cm 3042-3129 e
3131-3174 in /export. Causa dei punti persi: la registrazione per cm sta nel loop(), che resta fermo mentre WebSockets 2.7.2
aspetta fino a 5 s per ogni invio verso il client morto (finche' l'heartbeat non lo stacca); i cm passati in quel tempo non
vengono salvati. Possibili rimedi (da decidere, non fatti): registrare i punti per cm fuori dal loop (task senza rete) e/o
ridurre WEBSOCKETS_TCP_TIMEOUT; lato PC verificare il cavo/porta Ethernet.
**1.0.17 + app (18/12 pomeriggio, Stefano: "si', prepara la 1.0.17"):** registrazione dei cm nel task `scanRec`, non piu'
nel loop: una caduta di rete non fa piu' perdere punti sul master. App: alla riconnessione unisce da `/export` i cm che le
mancano (solo se e' lo stesso scan, 90% dei diametri in comune uguali entro 0.002 mm). Firmware compilato (84%), NON
caricato; app pubblicata in `publish/` (13:39), NON ancora copiata sul Desktop (app aperta durante lo scan).
Prova da fare: durante uno scan staccare il cavo di rete del PC ~30 s -> nel log dell'app "recuperati dal master N cm",
/export senza buchi, `ptWsLost` in /gauge.
**Slave 0.6.9 (18/12):** Stefano: dopo l'avvolgimento veloce al contrario, fermato, lo scan parte nel verso opposto. Causa
nel codice dello slave: FAST_O invertiva la variabile `fwd` usata poi da SCAN (anche dopo un GOTOPOS all'indietro). Ora verso
dello scan fisso (`SCAN_DIR_FWD`). Compilato (83%), NON caricato.
**18/12 14:15:** Stefano ha caricato master 1.0.17 e slave 0.6.9; /gauge: fw 1.0.17-alpha, heap 167 KB, loopMax 2 ms, ptWsLost 0. App copiata sul Desktop (RazorGauge.exe 14:14) e riaperta. Versione dello slave non verificata da PC (IP della diagnostica dello slave non noto). Prove del verso e del cavo di rete ancora da fare.
**Master 1.0.18 (18/12):** "Light changed" con sensore pulito all'inserimento della linea = ombra della linea (0.43 mm,
minimo 0.26-0.28, soglia 0.30) presa per sporco a gola "vuota"; il controllo ora salta le ombre larghe (>= 5 px sotto 0.6).
Stefano: linee piu' sottili 0.5 mm -> soglia di misura invariata. Compilato, NON caricato. NOTA: la linea inserita misurava
0.431 mm, sotto il minimo di 0.5 indicato da Stefano: da chiarire cosa fosse. CHIUSO (Stefano, sera): era un pezzo di linea da 0.45 mm -> misura 0.431, -0.02 mm.
**18/12 ~15:30 — 1.0.18 caricata (Stefano).** /gauge con linea inserita: fw 1.0.18-alpha, heap 160.6 KB (min 144.2), loopMax 4 ms,
ptWsLost 0, e40 1.088 mm, dirty false; riferimento: uniformita' 52%, calo stretto 21% al px 56. Prova inserisci/togli
la linea sottile (0.5 mm) ancora da fare.
**18/12 — file `SA Med #5 (Out of standard).flp`** (Projects/Scientific Anglers/Mastery Expert Distance): scan partito senza
Reset Posizione (primo punto a 3638 cm). Su richiesta di Stefano, modificato il file su disco: X - 3638 (0..3581 cm), tolti
gli ultimi 4 punti (3578 = 0, 3579 = 1.352, 3580 = 0, 3581 = 0.389: fine linea), punto isolato a 0 a 3567 cm -> 0.782 (media
dei vicini 0.796/0.767). Risultato: 3578 punti, 0..3577 cm, nessuno zero. Copie .bak di ogni passaggio nella stessa cartella.
**18/12 pomeriggio — miglioramenti scelti da Stefano dal survey ("ok procedi"):** (1) app: a Start Scan legge /encoder e,
se la posizione non e' 0, chiede Reset Position (Yes/No/Cancel); pubblicata e copiata sul Desktop (RazorGauge.exe 16:20), riaperta.
(2) master 1.0.19: un cm senza misura valida non viene piu' salvato a 0 (prima: bastava che l'ultimo frame del cm non
vedesse la linea); contatore ptNoLine. (3) versione e IP dello slave in /gauge (slaveFw, slaveIp), slave 0.6.10 manda la
versione. Firmware compilati, NON caricati. Restano dal survey: comando Sposta a zero/Taglia nell'app, fine linea automatica,
controllo di taratura con le spine, micrometro sullo scan1, chiarire la linea da 0.43 mm.
**18/12 16:30 — caricati master 1.0.19 e slave 0.6.10 (Stefano).** /gauge: fw 1.0.19-alpha, slaveFw 0.6.10, slaveIp
192.168.1.229 (diag dello slave: firmware 0.6.10), heap 162-164 KB, loopMax 4 ms, ptNoLine 0. FATTO: a gola vuota flat
12.5% e dirty (34% al px 78), stabile dopo 1 min; gia' alle 16:18 con la 1.0.18 (prima del caricamento) flat 14% e dirty al
px 78: non dipende dalla 1.0.19. Il profilo a vuoto differisce dal riferimento di +/-10-27% su tutto il chip (non un calo
stretto): il riferimento non corrisponde piu' alla luce attuale. Causa non nota. Da fare: sportello chiuso, gola vuota,
Reference, poi flat < 1% e dirty false.
**18/12 ~17:45 — scan sopra lo scan vecchio.** Dopo uno scan di 4075 cm (salvato, Stefano) e FAST_O fino a 59.6 cm, Start Scan
-> avviso -> Yes = solo resetpos: i 4075 punti restavano nel master, e nell'app (svuotata, "Untitled") era rimasto UN punto
a 4072 cm / 0.402 mm (dump dell'app: 275 punti, il primo X=4072). Il grafico tirava una retta da 387 a 4072 cm, la casella
Points mostrava il totale del master (4075): sembrava fermo. Il tratto scansionato era di ~4 m (Stefano): 3.88 m misurati.
App corretta (sul Desktop 18/12 17:58, riaperta): partendo da 0 con punti caricati chiede se cancellarli
(Reset All). FATTO: /export di 4075 punti (47 KB) in 16 s (~3 KB/s) -> lento, da guardare.
**18/12 ~18:10 — scan pulito in corso** (dopo Reset All): punti = cm+1 (357..389), ptNoLine 0, heap 160 KB, loopMax 6-10 ms.
FATTO: loopMaxAll 15919 ms dall'avvio = durata di un /export da 4075 punti (il mio o quello dell'app alla riapertura): il
loop resta fermo per tutto l'invio. **Master 1.0.20** (Stefano: "si', prepara"): /export a blocchi da 4 KB invece di una
scrittura per riga. Compila, NON caricata (da caricare a fine scan). Prova: /export di uno scan lungo in < 1 s,
loopMaxAll basso dopo il download.
**18/12 sera — 1.0.20 caricata** (fw 1.0.20-alpha, slave 0.6.10; master vuoto dopo il riavvio: velocita' di /export non
ancora misurata). Riferimento rifatto da Stefano verso le 17:50 (picco 2118, poi 2224 dopo il riavvio): a gola vuota flat
10.7%, luce TOTALE uguale (mediana 1.016) ma forma diversa (79-134% del riferimento a gruppi di pixel).
**Prova deriva da fermo (22:33-22:58, gola vuota, sportello chiuso, master acceso da 163 s, Reference appena fatto)**:
`scheda_sensore/prove_2026-12-18/flat_prova.jsonl` (+ `flatlog.py`, /gauge ogni 30 s). FATTO: flat 0.15% -> 0.81% (5 min)
-> 1.69% (15 min) -> 2.42% (25 min); velocita' 0.13 -> 0.09 -> 0.07 %/min: rallenta ma non si ferma in 25 min. Picco
2046 -> ~2015 mV (-1.5%). Non e' uno scorrimento rigido della figura (shift migliore 0.1 px, toglie solo il 20% dello
scarto): cambi locali di pochi % lungo il chip. Sporco (dirt) 0.3 -> 5.9%, segue la deriva. Causa NON nota (IPOTESI:
riscaldamento dopo l'accensione, del laser o dell'ottica). Il 9/12 la deriva era molto minore (piatta 45 min, poi +/-1% in
75 min). Effetto sul diametro non misurato: serve una spina (o un pezzo di linea fermo) e e40 nel tempo col riferimento
che invecchia. Regola provvisoria: Reference subito prima di ogni scan.
**Prova spina 0.80 mm ferma, 18/12 23:07 - 19/12 00:07** (Reference a gola vuota, poi spina inserita e bloccata, sportello
chiuso; `scheda_sensore/prove_2026-12-18/spina_deriva.jsonl` + `pinlog.py`, mediana di 5 letture ogni 30 s, 121 righe, 605/605
letture valide). FATTO: e40 da 0.7901 a 0.7833 (minimo a 9 min) e risale a 0.788 (escursione totale 0.007 mm in 60 min;
e40raw 0.009 mm); mediana 0.788 = -0.012 mm dal nominale. Bordo sinistro fermo (xl escursione 0.03 px), si muove il destro
(xr 72.23 -> 72.07 -> 72.18, 0.16 px). Flat (con la spina) 1.0 -> 1.96%. Rumore fra letture consecutive 0.0004 mm.
Conclusione per questo diametro e questa posizione: la deriva della luce in 1 h sposta il diametro di meno di 0.01 mm.
NON provato: altre posizioni laterali (durante lo scan la linea si sposta) e altri diametri.
**Natura della linea rossa "normalized" che si sporca (analisi 19/12 su flat_prova.jsonl)**: FATTO: NON e' rumore. Rumore
fra frame consecutivi invariato (0.0014) per tutta la prova; cresce uno scarto FISSO dal riferimento (dev.std 0.0018 -> 0.024
in 25 min), a grana fine (pixel vicini in verso opposto), stabile nel tempo (forma a meta' prova correlata 0.9 con quella
finale), media sempre 1.00. Il fascio laser ha gia' nel riferimento una grana fine di ~6% pixel-pixel (frange/granelli tipici
del laser): e' quella grana che si ridispone (correlazione 0.47 col gradiente del riferimento = in parte piccolo spostamento).
**Prova deriva a macchina calda, 19/12 15:27-15:57** (master acceso da ~17 h, uptime 61030 s; Reference fatto da Stefano a
gola vuota; `scheda_sensore/prove_2026-12-19/flat_caldo.jsonl`, /gauge ogni 30 s, 61/61 letture). FATTO: flat 0.12% ->
0.13 (5 min) -> 0.33 (15 min) -> 0.42% (30 min), a piccoli scalini (15:33, 15:39, 15:49) invece che in salita continua;
dev.std della linea rossa 0.0012 -> 0.0042; rumore fra frame 0.0009-0.0015. A freddo (18/12, uptime 163 s): 2.42% in 25 min.
=> a macchina calda la deriva e' ~6 volte piu' lenta: il riscaldamento dopo l'accensione spiega la gran parte del fenomeno
(quale parte si scalda, laser o ottica, non misurato). Anche il riferimento del 18/12 lasciato 16 h era solo al 4.1%.
REGOLA: accendere la macchina e aspettare prima del Reference (tempo minimo non misurato: tra 25 min e 17 h; proposta
di prova: riaccensione e flat ogni 30 s per 2 h, senza Reference intermedi), poi Reference prima dello scan.
**Controllo 19/12 19:56 (stesso Reference delle 15:27, Stefano non ha toccato nulla, uptime 77170 s)**: FATTO: flat 4.95%,
dirt 10.2%, picco 2046 mV (alle 15:27-15:57 1982-2006, +2.5%); linea rossa media 1.013, dev.std 0.049 (doppio dei 25 min a
freddo), e ora anche scarti a gruppi di 10 px fino a +/-5% (non solo grana fine). => la deriva NON finisce col riscaldamento:
dopo la prima mezz'ora continua a ~1%/h in media. Il riferimento del 18/12 dopo 16 h era al 4.1%: non cresce senza limite,
oscilla. Causa della parte lenta NON nota (IPOTESI: temperatura della stanza, picco del laser +2.5%). Effetto sul diametro
oltre il 2% di flat non misurato. REGOLA corretta: Reference subito prima di ogni scan, sempre (riscaldamento in piu').
**18/12 ~16:45 — Reference rifatto (Stefano).** FATTO: gola vuota flat 0.20-0.28%, dirt 0.3-1.3%, dirty false. Riferimento:
picco 1789 mV (prima 1918-1958), uniformita' 54%, calo stretto max 27% al px 107 (soglia d'avviso 30%; prima 21% al px 56).
uptime 267 s al controllo: il master era stato riavviato da poco. Tabella di correzione ripartita (corrBins 0).
**Da fare:**
1. ~~Caricare la 1.0.16~~ fatto 18/12. Caricare la 1.0.18; prova: inserire/togliere la linea piu' volte -> nessun avviso. Caricare la 1.0.17 e copiare l'app sul Desktop (a app chiusa), poi la prova sopra.
   Caricare lo slave 0.6.9, prova: FAST_O, STOP, SCAN -> verso dello scan; GOTOPOS indietro, poi SCAN -> verso dello scan.
2. Scan completo (> 36 m) con la finestra Sensor aperta: heap deve restare costante (~175 KB), loopMax < 100 ms fino in fondo,
   /export a fine scan identico all'app.
3. Restano i punti del 14/12 qui sotto (pulizia chip px 52 + Reference, micrometro sullo scan1, correzione accesa si'/no).

## PUNTO DI RIPRESA — 14/12/2026 (dettagli nel blocco "14/12" qui sotto)

**Stato macchina:** master **1.0.15-alpha** caricato e riavviato (heap 197.7 KB all'avvio, correzione accesa, tabella vuota).
A gola vuota col riferimento vecchio: flat 10% e sporco 25% al px 52 -> da pulire + Reference prima del prossimo scan.
**Fatto:** macchia larga px 82-87 sparita; scan1 completo (41.06 m, salvato nell'app) col log grezzo: la correzione abbassa gli
scarti > 0.03 mm da 2.6% a 1.2% senza spostare il livello (`prove_2026-12-14/scan1/analisi_corr.py`).
**Problema aperto:** a cm ~3500 il master ha smesso di rispondere a /gauge e ai nuovi WebSocket (lo scan e' arrivato in fondo
sul WebSocket gia' aperto); servito spegni/riaccendi. Causa NON nota (1.0.15? logger a ~5 letture/s come secondo client?).
**Da fare:**
1. Pulire il chip (px 52), sportello chiuso, Reference.
2. Scan SENZA logger, solo app (al massimo una lettura /gauge ogni tanto per heap/loopMax): si blocca ancora?
3. Micrometro su 3-4 punti dello scan1 (cm + mm al centesimo) -> confronto con e40raw/e40corr.
4. Decidere se tenere la correzione accesa; se il blocco si ripete, cercarne la causa nel firmware (memoria a blocchi, loop).

## PUNTO DI RIPRESA — 9/12/2026 (dettagli nelle sezioni del 9/12 sotto "Modifiche dal lato software")

**10/12 (chat Cowork):** ottica (carrello L2 a fine corsa in basso, effetto < 0.01 mm), filtro non adottato, misure in mm
al centesimo: vedi "10/12/2026 - NOTE DALLA CHAT" in fondo al file.

**12/12:** polvere sotto il bordo: correzione software per posizione del bordo provata offline sullo scan D (0.022 -> 0.007 mm),
vedi sezione "12 dicembre 2026". Stefano: si' -> **master 1.0.15-alpha** scritto e compilato (84%), NON caricato.
Simulazione online (`prove_2026-12-12/simula_correzione_online.py`): scan D 2a meta' 0.02 -> 0.01 mm, scarti > 0.03 mm 20% -> 2%,
livello medio +0.005 mm; scan E pulito 0.011 -> 0.006, livello 0.000. Scan in corso (12/12): riferimento con macchia LARGA ai
px 82-93 sotto il bordo destro, il chip pulito non la toglie (IPOTESI: sporco su lente/finestra).
**Da fare (domani):** (1) a gola vuota: profilo, pulire SOLO lenti/finestra, profilo di nuovo -> la macchia px 82-93 sparisce?;
(2) Reference; (3) caricare 1.0.15 (`gauge_corr status`); (4) scan con log grezzo /gauge (e40raw ed e40corr insieme) e
micrometro in qualche punto; (5) confronto e40raw/e40corr, decidere se tenerla accesa.

**14/12:** riferimento nuovo a gola vuota (master 1.0.14, `scheda_sensore/prove_2026-12-14/gauge_ref_dopo_pulizia_lente.json`):
FATTO: la macchia larga ai px 82-87 non c'e' piu' (rif-buio 1620-1775 mV contro i 720-820 del 12/12; vicini ~1700).
Resta un calo stretto a 3 px, il 22% al px 76 (1352 contro ~1700). E' stretto come i granelli visti sul chip, ma non e'
verificato. Uniformita' 51% (era 42%), flat 0.13-0.25% a gola vuota.
FATTO: **1.0.15 caricata** (Stefano), Reference rifatto (uniformita' 53%, calo stretto 19% px 93), un primo scan passato
(corrOn, 96 passi pronti, correzione fino a ±0.06 mm per lettura). Nessun log grezzo di quello scan (solo 13 letture a 1 Hz
in `prove_2026-12-14/gauge_1s_corr.jsonl`): confronto e40raw/e40corr ancora da fare, col logger
`prove_2026-12-04/strumenti/scanlog.py` acceso durante lo scan.
FATTO: heap da 197 KB all'avvio a ~75 KB a fine scan. Durante lo scan cala in modo lineare e a fine scan si ferma: e' la lista
dei punti dello scan (un DataPoint per cm, allocato con new), non una perdita di memoria della 1.0.15 (le tabelle nuove sono statiche).
**Scan1 col log grezzo** (`prove_2026-12-14/scan1/`: gauge.jsonl ~5/s, ws.txt, `analisi_corr.py`; 7608 letture valide, cm 0-3652):
FATTO, residuo dalla mediana mobile di 21 frame: e40raw 0.013 mm, scarti > 0.03 mm 2.6% -> e40corr 0.010 mm, scarti 1.2%;
livello medio invariato (corr-raw entro 0.004 mm in ogni sesto). Sopra 1.7 mm: scarti 3.1% -> 0.4%; 0.8-1.0 mm: 3.5% -> 2.2%.
Tabella: 124 passi pronti, |corr| medio 0.007 max 0.050 mm. Micrometro non ancora confrontato.
FATTO, GUASTO: a t=1569 s (cm ~3500) il master smette di rispondere a /gauge (timeout); da t=1503 lo slave risulta `motor OFFLINE`
a tratti; il WebSocket continua a mandare cm fino al 4106 (fine linea, 41.06 m; scan completo nell'app, Stefano) e motor STOP a t=2016. Dopo: ping OK, ma /gauge e nuovi WebSocket
non rispondono (handshake in timeout). Subito prima: heap 72 KB -> 58-62 KB, heapMin 47.5 KB, loopMax 78 ms (prima 13-17).
Causa NON nota: non si sa se dipende dalla 1.0.15, dal logger (2 client: app + logger, /gauge ~5/s) o da altro.
Dopo spegni/riaccendi: risponde, heap all'avvio 197.7 KB (come la 1.0.14), corrBins 0. A gola vuota col riferimento
vecchio: flat 10%, sporco 25% al px 52 (`dirty`) -> rifare Reference a sportello chiuso.

**Fatto oggi:** app sul Desktop 9/12 13:13 — Reset All (ex Clear Chart) con conferma, Clear Scan una volta sola, EMA OFF
all'avvio, **📐 Fit from Scan** (taper a tratti dritti dalla scansione -> nodi del design, modificabili, undo), scan magenta
in Design Mode. Log della luce a macchina ferma: piatta per 45 min, poi deriva continua a +/-1% per pixel (flat 0.2 -> 0.5%
in 75 min), ~10 volte meno del 6.4% visto prima del Reference.

**Da fare:**
1. Deriva della luce: scegliere fra (A) log lungo da fermo 2-3 h (`strumenti/deriva_luce.py log <file> 10 180`) e (B) lo
   stesso logger durante uno scan. Reference a gola vuota e sportello chiuso prima di partire.
2. Provare Fit from Scan dall'app (pulsante non provato da Claude: InputBox/MessageBox) sullo scan del 9/12 (reimportare
   dal master); gradino a cm 1703 (~0.05 mm + picco 1.270): chiedere a Stefano cosa c'e' in quel punto della linea.
3. Restano i punti 1-5 dell'8/12 qui sotto (pesata dei core, fornitore, gauge_stat su e40, feltro).

## PUNTO DI RIPRESA — 8/12/2026 sera (dettagli in fondo al file, sezioni dell'8/12)

**Stato macchina:** master **1.0.14-alpha** caricato (heartbeat WebSocket: risolto il loop lento di ~10 s / `motor OFFLINE`;
in /gauge loopMax, wsClients, wsDrops, heap). Riferimento fatto dall'app: card OK, ma calo 24.6% ai px 64-66 (centro):
pulire il centro del chip + Reference prima di misurare tratti sottili. App sul Desktop 8/12 22:14: **finestra Sensor**
(clic sulla card Sensor = /diag nell'app, e40, comandi con conferma, Save snapshot); card Expected/Δ tolta.

**Da fare domani:**
1. **Pesare i core** (bilancia 0.001 g, ~1 m, 2-3 pesate): core 0.45 e core 0.57 (Bellaria). -> massa al metro e densita'
   apparente con il diametro LIBERO (deciso: il core non si comprime nel compound; il compound non entra nella treccia).
2. Risposta del fornitore sull'identita' dei core (ipotesi di Stefano: 12 lb = 0.45, 17 lb = 0.57). Catalogo e file del
   Bellaria INVARIATI fino ad allora. Conflitto noto: 17 lb del fornitore 0.72 mm / 0.43 g/m non compatibile con 0.57 mm.
3. Poi: catalogo, eventuale ricalcolo del compound del Bellaria; opzionale metodo dei due pezzi di linea (corpo + running
   line: volume dalla scansione + peso) per la densita' del compound.
4. Firmware: `gauge_stat` usa ancora i fronti 50% con la calibrazione degli aghi, non e40 -> da correggere.
5. Polvere sul sensore: provare il feltro all'ingresso; a fine scan guardare la card a gola vuota prima di aprire.


Verifica hardware completa del 19 ottobre: vedi VERIFICA.md.

Documento di progetto (versione modificabile): https://claude.ai/code/artifact/2273b50c-6248-4ea4-96ce-31eaccdc175b
Copia PDF: `RazorGauge_documento_progetto.pdf` in questa cartella.

## Modifiche dal lato software — leggere qui cosa è cambiato

Software e hardware sono ora nello stesso repository. Le modifiche al progetto vanno annotate qui
quando cambiano decisioni o stato del banco; il dettaglio puntuale resta nel `git log`.

### 20 dicembre 2026 — LED al posto del laser: stima (Stefano: "cosa succederebbe?"), NIENTE provato
**DECISO (Stefano, 20/12): idea ABBANDONATA, "l'effort e' troppo rispetto ai benefici". Si resta col laser. Non riproporre.**
SOLO CALCOLO, nessuna prova al banco. Motivo: la deriva della linea "normalized" (18-19/12) e' la grana fine del laser
(frange/speckle, ~6% pixel-pixel) che si ridispone; in piu' il laser ha un secondo stato (+24% energia, fascio diverso).
- LED = luce poco coerente: niente speckle ne' frange da lenti/finestra -> resta solo una variazione GLOBALE di luce, che la
  ri-normalizzazione per frame gia' toglie. IPOTESI: la deriva del flat sparirebbe quasi del tutto (termine "frange che si
  spostano" stimato 0.002-0.005 mm nella tabella del 25/10).
- Collimazione: un LED non e' un punto. Togliere L1 e mettere LED + foro (pinhole) nel fuoco di L2 (f100: ~124.5 mm dal chip
  con L2 a 24.5; il laser oggi e' a 120.2, carrello di L2 -5/+6 -> da verificare sul CAD). Divergenza = foro / 100 mm:
  foro 0.3 mm -> 3 mrad -> sfumatura del bordo a ~5.5 mm dal chip ~0.02 mm (1/3 di pixel); foro 1 mm -> ~0.06 mm (1 pixel).
  Il metodo ad AREA non cambia con la sfumatura se la finestra la contiene tutta (margine 8 px).
- Luce: f100 su Ø20 raccoglie ~1% di un LED lambertiano; LED rosso pulsato ad alta corrente -> pochi mW, fascio piu' largo
  del laser: posa stimata alcune volte quella attuale (decine di us, il limite e' 20000). Pilota Q1 della RazorBoard: corrente
  massima da verificare sullo schema (un LED vuole 100-500 mA impulsati).
  CONTROLLATO 20/12 (scheda_smd/script/board_def.py + BOM SMD): Q1 = 2N7002 SOT-23 (C8545, "60V 115mA"), interruttore
  verso massa: JP2 (3.3V o 5V) -> R43 0 ohm -> J5 pin 6 LASER_P -> laser -> J5 pin 7 LASER_N -> drain Q1; gate da GPIO23
  via R44 100 ohm, R45 100k a massa. Sulla scheda NESSUNA resistenza di limitazione (il modulo laser ha il suo driver).
  Piste LASER_* classe Supply3V3 0.5 mm. => Q1 regge 115 mA continui (dato di targa); con gate a 3.3 V non e' pienamente
  acceso (Rds(on) di ohm, soglia fino a 2.5 V nei datasheet tipici del 2N7002: valori del produttore di C8545 NON letti).
  Per un LED a 100-500 mA: sostituire Q1 con un MOSFET logic-level SOT-23 (es. AO3400, stessa piedinatura G-S-D: DA
  VERIFICARE sul datasheet), JP2 su 5V (+3V3_M e' il regolatore del DevKit), resistenza in serie al LED nella testa.
- Il LED si orienta meno critico del laser: la direzione del fascio la decide la posizione del foro rispetto a L2, non
  l'inclinazione della sorgente (sede laser instabile, 28/10).
- Prova proposta: LED rosso + foro 0.3-0.5 mm al posto del laser, senza L1; a freddo flat ogni 30 s per 1 h (come
  flat_prova.jsonl) e spina 0.80 ferma 1 h (come spina_deriva.jsonl), confronto diretto col laser.

### 12 dicembre 2026 — misura meno sensibile alla polvere: analisi offline (Stefano: "c'e' possibilita'?")
Dati: scan D del 5/12 (sporco -35% ai px 62-63 GIA' NEL riferimento, bordo sinistro sopra) e scan E (pulito), tratto < 1.0 mm,
frame per frame da `gauge.jsonl`. Script in `scheda_sensore/prove_2026-12-12/`. Residuo = e40 meno mediana mobile di 21 frame.
- FATTO: dividere per il riferimento NON cancella un granello sotto il bordo. Scan D: l'errore dipende da dove cade il bordo
  sinistro: +0.01/+0.02 mm con xl fra 59 e 62, -0.01/-0.03 mm con xl fra 63 e 65 (escursione ~0.05 mm). Scan E: entro 0.01.
- FATTO: il bordo e' piu' stretto di un pixel (larghezza della rampa 0.4-0.7 px dal fit): la posizione e' scritta in 1-2 pixel.
  Se quei pixel sono sporchi, togliere i pixel (maschera) PEGGIORA (residuo 0.03 -> 0.04-0.05 mm): non resta informazione.
- FATTO: bordo trovato con un fit (curva a S di larghezza fissa su 9 px) invece dell'incrocio 40% fra due pixel: pulito
  0.010 -> 0.006 mm; scan D scarti > 0.03 mm 20% -> 7%, ma il bias per posizione resta.
- FATTO: tabella di correzione dell'errore in funzione della posizione di ciascun bordo (passo 0.25 px), imparata sulla PRIMA
  meta' dello scan D e applicata alla SECONDA: residuo 0.022 -> 0.007 mm, scarti > 0.03 mm 16% -> 0.2% (= scan pulito).
  Sullo scan E pulito: 0.009 -> 0.006 mm. Funziona perche' la linea si sposta di lato di continuo (+/-0.6 px).
- LIMITI (non verificati): la tabella toglie la variazione con la posizione, non un errore costante se il bordo resta fermo
  sullo sporco; livello assoluto non controllato col micrometro; un granello nuovo a meta' scan richiede che la tabella si
  aggiorni da sola (versione online, media lenta). Tratto sottile soltanto (< 1.0 mm).
- Proposta: (1) fit del bordo + tabella per posizione nel master, aggiornata durante lo scan; (2) prima verificarla su uno
  scan nuovo con log grezzo; il feltro all'ingresso resta utile (meno polvere = meno da correggere).

- **Scan in corso (12/12, master 1.0.14, uptime ~1 h)**: `/gauge` per 1 min (`prove_2026-12-12/scan_live/gauge_1s.jsonl`, 56
  letture, tratto ~1.8 mm). Stefano: chip pulito piu' volte, l'errore non sparisce.
  FATTO: riferimento con un disegno LARGO ai px 82-93 (rif-buio 720-820 mV ai px 82-87, poi 1650-1710 ai px 90-91, contro
  ~1000 attorno); il 6/12 (`ref_dopo_pulizia5.json`) gli stessi pixel erano piatti. Non e' il calo stretto (1-3 px) dei granelli
  sul chip visti prima. Il gauge_ref stesso lo segnala (uniformita' 42%, calo 30% px 87). flat 8.7-10.2% durante lo scan.
  FATTO: il bordo destro cade proprio li' (xr 81.4-84.6): e40 medio 1.86 con xr 81-82, 1.81 con xr 82-83; correlazione
  e40-centro -0.62 (0.02 mm per px di spostamento). Nel minuto anche la linea cambia, quindi la stima e' indicativa.
  IPOTESI (non verificata): macchia di luce larga = ombra sfocata di qualcosa LONTANO dal chip (lente, finestra, gola),
  per questo pulire il chip non la toglie. Verifica: a gola vuota, profilo grezzo prima/dopo aver pulito la sola lente/finestra.

### 10 dicembre 2026 sera — rumore che cresce col diametro (Stefano: sopra 2 mm profilo troppo rumoroso, "non e' la linea")
Durante uno scan in corso: `/gauge` ogni 1 s per 3 min (`scheda_sensore/prove_2026-12-10/scan_live.jsonl`, 180 letture, tratto
1.39 -> 0.96 mm) + `strumenti/rumore_vs_diametro.py`. Il tratto sopra 2 mm era gia' passato: NESSUN frame registrato sopra 2 mm.
- FATTO: fra 0.96 e 1.39 mm il rumore di e40 e' ~0.01 mm, senza crescita col diametro; i due bordi si spostano INSIEME di
  +/-0.6 px (la linea si sposta di lato), la larghezza no.
- FATTO: riferimento vecchio (caricato da NVS, master acceso da ~25 min): flat 10.7-11.9% (dopo un Reference fresco 0.2%),
  refDirt 25.8% al px 83. Errore fisso della luce normalizzata +/-15-25% fra px 90 e 125.
- FATTO: la simulazione (ombra ideale x quell'errore fisso, spostamento +/-0.6 px, algoritmo gEdgesLocal) da' 0.00-0.01 mm a
  OGNI diametro fino a 2.8: l'errore fisso dei pixel da solo NON spiega il rumore sopra 2 mm. Il Reference va rifatto comunque.
- FATTO: l'ombra e' asimmetrica: a sinistra, dentro l'ombra, una rampa di luce (0.3 -> 0.1 in ~7 px); a destra, fuori
  dall'ombra, un gradino a ~0.70-0.77 per ~6 px prima di tornare a 1. La stessa rampa c'e' con la spina metallica 1.57
  (5/12, spina_10min): viene dall'ottica, non dalla coda di topo. Fondo dell'ombra 0.10 sulla linea, 0.04-0.05 con la spina.
- IPOTESI (non verificata): una seconda luce (~25%) che arriva inclinata da sinistra (~8 gradi, riflesso?) fa una seconda
  ombra spostata di h*tan(theta), con h = altezza dei bordi sul chip = 2.45 + D/2 mm: cresce col diametro.
- IPOTESI (non verificata): sopra 2 mm la linea tocca la gola o il feltro d'ingresso e salta.
- Prossimo: a fine scan `/export` (rumore per cm in funzione di D su tutto lo scan); Reference a gola vuota; linea FERMA in un
  punto > 2 mm con logger 1 s per 2 min, poi la stessa cosa facendola scorrere piano -> frame veri sopra 2 mm.
- Export a fine scan (`prove_2026-12-10/export.csv`, 37.24 m, max 2.50; `strumenti/rumore_export.py`):
  FATTO: scatto mediano cm-cm 0.01 mm fino a 1.8, 0.01 a 2.0-2.2, 0.02 a 2.2-2.5; scatti > 0.03 mm: 1% -> 7% -> 25%.
  FATTO: sopra 2 mm non e' rumore casuale ma un'ONDA lenta (autocorrelazione lag 1: 0.75-0.82 contro 0.1-0.4 sotto 1.5),
  periodo non fisso 13-42 cm, ampieza (dev.std attorno al trend) 0.01 mm a 1.5, 0.02 a 2.1, 0.05 a 2.3; esempio cm 1150-1210:
  2.25 <-> 2.50 mm. Periodo variabile -> non una ruota.
  FATTO: la simulazione con l'errore fisso del riferimento attuale e l'ombra spostata su 22 px da' al massimo 0.02 mm a 2.4:
  non spiega un'onda di 0.25 mm (3-4 px di larghezza).
  Candidati (IPOTESI): ovalita' della linea che ruota; luce che passa nel rivestimento (fondo 0.10 con la linea, 0.04-0.05
  con la spina) e cambia con la rotazione; moto della linea (laterale/verticale) con la seconda luce inclinata.
  Prova decisiva proposta: Reference fresco, linea ferma in un punto ~2.3-2.4 mm, logger 1 s, (a) girarla su se stessa
  lentamente di 360 gradi, (b) spostarla di lato; calibro nello stesso punto in due orientamenti a 90 gradi.
- Prove da fermo dopo il Reference (21:01, `ferma_24.jsonl`, `spina_240.jsonl`):
  FATTO: linea ferma in un punto che il calibro di Stefano da' 2.40: sensore 2.21 costante (+/-0.001), poi maneggiata a
  mano (rotazione? spostamento laterale di 4 px): 2.21-2.25, poi ferma 2.24 -> 2.25 in 2 min. Fondo dell'ombra 0.03 col
  Reference fresco (lo 0.10 di prima era il riferimento vecchio, non luce attraverso il rivestimento).
  FATTO: spina 2.40 -> 2.369 (dev.std 0.0001), spina 1.57 (5/12) -> 1.575: sul cilindro rigido il sensore sbaglia di
  -0.03 mm a 2.40. Sulla linea: -0.15...-0.19 mm rispetto al calibro.
  Lettura: il sensore non spiega l'onda di 0.25 mm; l'onda dello scan (2.25 <-> 2.50) va dal valore da fermo (2.21-2.25) a
  oltre il calibro. IPOTESI: linea ovale (o schiacciata in macchina) che ruota scorrendo. Da verificare: calibro in due
  direzioni a 90 gradi nello stesso punto; rotazione completa davanti al sensore con logger.
- Secondo punto della linea, calibro 2.41 (`linea_241.jsonl`, `rotazione_241.jsonl`): sensore 2.388 da fermo (-0.02, come
  la spina); FATTO: un giro completo a mano davanti al sensore: 2.38-2.42 (0.04 mm), centro +/-0.06 mm. La linea in quel
  punto e' tonda e il sensore la legge giusta in ogni orientamento. Da fermo NON si riproduce l'onda 2.25<->2.50 dello scan.
  Il 2.21 del primo punto resta da capire (calibro in un altro punto/direzione?).
  Prossimo: log /gauge a 2 Hz mentre il tratto grosso passa lentamente -> xl, xr, centro durante l'onda.
- Passaggio lento del tratto grosso con log a 2 Hz (`passaggio_grosso.jsonl`): FATTO: in movimento 2.20-2.44, ombra sempre
  netta (nessun frame scartato, nessun bordo sfumato), si muovono entrambi i bordi; fermata su un punto: 2.205 stabile.
  FATTO: giro a mano in QUEL punto: prima 2.20 stabile, durante il giro 2.20-2.43, dopo 2.386 stabile. Stesso punto, due
  orientamenti -> 0.19 mm di differenza; al punto 2.41 il giro dava solo 0.04.
  Lettura: il sensore legge stabile e netto in ogni orientamento; la larghezza vista dipende dall'orientamento della linea in
  alcuni punti (ovale ~0.2 mm) e non in altri. IPOTESI: belly ovalizzato (schiacciato sulla bobina?) che ruota scorrendo ->
  l'onda dello scan. Conferma mancante: calibro nello stesso punto in due direzioni a 90 gradi.

### 9 dicembre 2026 — deriva della luce a macchina FERMA dopo il Reference
Stefano: dopo il Reference la curva normalizzata e' piatta, poi a macchina ferma si deforma. Prima della prova, a gola
vuota (Reference di eta' ignota, master acceso da 4.5 h, scan di 20 m fatto in mattinata): flat **6.4%**, grana larga
+/-3-5% su tutto il chip, +12...+18% ai px 16 e 121-124, -21% al px 19, nessun calo stretto.
Prova: Reference alle 13:21 (gola vuota, sportello chiuso), nessuno tocca la macchina, `/gauge` ogni 10 s per 75 min
(`strumenti/deriva_luce.py`, dati `scheda_sensore/prove_2026-12-09/deriva_ferma.jsonl`, 448 letture, 0 errori).
- FATTO: per ~45 min la curva resta piatta: flat 0.12-0.23%, nessuna deriva oltre il rumore fra letture (~0.15%).
- FATTO: da ~14:06 (45-50 min) cambia **con continuita'** (nessun salto fra letture consecutive): flat 0.2 -> 0.5-0.6% a
  fine prova, variazione **pixel per pixel di +/-1% con segno alterno** (px 45 +1.1, 48 +1.2, 72 +1.1, 102 +1.1; 38 -1.0,
  54 -1.3, 60 -1.0, 114 -0.9); dev.std della differenza 0.48%. Non e' polvere (la polvere toglie luce, qui sale e scende).
  Esposizione 97 us fissa, picco 2005 -> 1993 mV, k 1.00-1.01, dirt 0.1 -> 1.1% (sotto soglia).
- FATTO: in 75 min da fermo la deformazione e' ~10 volte piu' piccola del 6.4% visto prima della prova.
- IPOTESI (non verificate): la grana del fascio (struttura a ~1 px gia' vista il 3-4/12) si sposta piano, per esempio per
  temperatura (laser o supporto); il 6.4% di prima viene dal tempo piu' lungo e/o da quello che e' successo prima (scan,
  sportello, linea). Stima (non misurata): +/-1% sul livello a un bordo sposta il bordo al 40% di pochi um.
- Prossimo: stesso logger durante uno scan, e un log lungo (2-3 h) da fermo per vedere se la deriva continua a crescere.

### 9 dicembre 2026 — Fit from Scan: taper a tratti dritti dalla scansione
Scan del 9/12 (linea da 20.17 m, export del master): rumore cm-cm 6-9 um (come lo scan E pulito del 5/12), salto mediano
6 um, 1% oltre 30 um; picco isolato a cm 1703 (1.270) con gradino di ~0.05 mm in 2-3 cm subito dopo (natura non nota).
- La spezzata continua con nodi liberi descrive la linea al livello del rumore: 4 tratti, rms 8 um (0-1.28 m 0.929->1.071,
  ->3.66 m 1.545, ->13.24 m 1.415, ->20.17 m 0.878); 6-8 tratti guadagnano < 1 um.
- Nell'app: **📐 Fit from Scan…** (toolbar Design, `Services/ScanTaperFit.cs`): mediana 5 cm, nodi aggiunti dove l'errore
  e' massimo e rifiniti a 1 cm, diametri ai minimi quadrati; 0 = automatico (stop sotto il 5% di miglioramento). Scrive i
  nodi del design (undo), poi modifica a mano come sempre. Verificato fuori dall'app sullo scan del 9/12: stessi nodi del
  calcolo in Python, 6-30 ms.
- Stesso giorno: "Clear Chart" -> **Reset All** con conferma, Clear Scan una sola volta; EMA spento all'avvio.
- Scartato: EMA come filtro del profilo (a una via, ritarda e sposta i taper).

### 23 novembre 2026 — revisione generale del codice (calcoli)

Controllati: SinkingSpeedCalc (cilindro isolato, corpo rigido, Compensate, densità per velocità), LineCore
(ρ_eff, massa, compound, conversione file), CoreCatalog, ProjectSegment (massa, colonna Sink), famiglie
(AFFTA, peso, velocità, densità), zone (ApplyZoneDensities), quantizzazione C, PDF (masse e velocità per
ugello), Sink Map app e PDF, CLI build/report, Prototype, gemello FlyLinePhysics (45/45 test).
Formule di base corrette: equilibrio peso/spinta/drag, unità, acqua (densità polinomiale, ν tabellata),
massa core + coating, inversi. Verifica incrociata: CLI `report` sul vecchio Phantom Hover (0.993) dà
0.156 → 0.481 in/s, identico a un ricalcolo indipendente in Python.

**Errori trovati e corretti:**
1. **Core condiviso fra le schede.** `LineCore.Current` è unico per tutta l'app, ma ogni scheda ha il suo
   core: affiancate o dopo un cambio scheda, masse e velocità usavano il core dell'ultima scheda caricata
   o modificata. Ora ogni scheda rimette il suo core quando diventa visibile e prima di ogni
   clic/tasto/rotella (`MainWindow.Tabs.cs`). Probabile causa della Sink Map di stamattina (0.060 → 0.443
   in/s nell'app contro 0.156 → 0.481 del calcolo).
2. **CLI `build`: zone a massa conservata senza core.** Il core veniva impostato solo dopo `Build`, quindi
   la riscalatura usava √(ρ_base/ρ_zona) da linea omogenea. Ora `Build` imposta il core della spec prima
   di riscalare. Verifica (Phantom Hover, zona 0–325 a 1.40): S1 0.264 g come senza zona, Ø 0.964 (prima
   sarebbe stato 0.888).
3. **Prototype: massa senza core.** I pezzi portavano solo la ρ del compound. Ora portano il core del file
   (salvato nel .flproto, ricaricato dalla sorgente per i vecchi), la massa usa ρ_eff(D) e il progetto
   assemblato eredita il core se è uguale per tutti i pezzi.

**Osservazioni (non errori, da decidere):**
- Zone a massa conservata con nodo al bordo: il tratto vicino fuori zona parte dal Ø riscalato e cambia
  massa (prova sopra: S3 3.101 → 2.800 g, 30 ft 246.0 → 241.4 gr). È la scelta "bordo zona = nodo".
- Compensate: la quantizzazione a ≤ 4 densità lascia i Ø e cambia le densità ⇒ anche la massa del file C
  si scosta dall'NC (oltre alla velocità). Da misurare su un file vero.
- Sink Map / colonna Sink = cilindro isolato; tratti con zona = corpo rigido (velocità unica): due modelli
  voluti, ma la mappa e la colonna non sono confrontabili su quei tratti.
- Drag Cd = 1 + 10/Re^(2/3): poco affidabile sotto Re ≈ 1 (tratti quasi neutri, < ~0.1 in/s).
- Codice morto: `LineSinkSpeed`, `LineSinkSpeedRange` (ancora 1.001–2.5), `TaperedSegmentSinkSpeed`.

### 23 novembre 2026 — Sink Map "invertita": primo dato reale, compound hover ≥ 1.02

- Stefano: la Sink Map di **Phantom Hover** dava la pancia (Ø 2.16) più lenta (blu) e la running line
  (Ø 0.98) più veloce (rosso). **In acqua si osserva il contrario: dove il Ø è maggiore affonda più
  veloce.** Primo dato reale sulle velocità.
- Legenda e colori corretti (blu = lento, rosso = veloce, app e PDF). Causa: compound del file 0.993
  (< acqua) con core 17 lb a 1.056 ⇒ le parti sottili affondano per il core, la pancia è quasi neutra.
- Calcolo: con core 17 lb il Ø più grosso affonda più veloce solo se compound ≳ **1.005** (inversione;
  a 1.00 la pancia è già più lenta, a 1.01 già più veloce). ⇒ un compound sinking/hover sotto ~1.005
  contraddice l'osservazione.
- **Decisione di Stefano: compound Phantom Hover = 1.02.** Applicato a `Phantom Hover.flp` con diametri
  invariati (backup `Phantom Hover.backup_2026-11-23.flp`): massa totale 59.95 → 61.13 g, testa
  0–1900 cm 43.95 → 44.93 g, 30 ft 240.8 → 245.8 gr. Le varianti 0.70 / 0.75 ips erano già 1.020 / 1.025.
- Controllo dei 26 progetti in Projects (23/11): nessun altro da correggere. Sotto 1.02 solo
  Phantom Hover 0.70ips (1.0198, sopra l'inversione) e ST27 - 60 0.30ips / C 0.20ins (1.007) e
  ST27 - 65 (1.006), che hanno core generico senza Ø o nessun core ⇒ calcolati omogenei, pancia
  più veloce comunque. Da valutare: avviso nell'app per compound sinking/hover sotto l'inversione.
- Anche: finestra About ad altezza automatica (titolo tagliato) e pulsante "?" con padding 0.

### 20 novembre 2026 — PUNTO DI RIPRESA (chiusura sessione)

**Stato:** peso e velocità di affondamento calcolati con core + coating in tutta l'app (NC, C/Compensate,
zone, famiglie, mappa, PDF). Core unico dalla punta alla fine della linea; la velocità varia lungo la linea
per il Ø (equilibrio peso/drag, Cd = 1 + 10/Re^(2/3)) e per la quota di sezione del core.
Verificato: pesi dei campioni tornano (hover 2.02 g, floating 0.78 g); Phantom Hover 0.75 punta
0.48 → 0.64 in/s con core 17 lb. **Velocità mai misurate in acqua.**

**Decisioni del giorno (Stefano):**
- compound minimo **0.88** (era 0.94), massimo 2.0; coating minimo 0.10 mm per lato;
- linea finita fino a **Ø 0.60**: core massimo = Ø minimo − 0.20 (avviso "Core too thick" già in disegno);
- assunti: floating di riferimento = core 17 lb (0.72 / 0.43 g/m) + compound 0.88; hover compound 1.066.
  Ritirata l'ipotesi "floating galleggia per l'aria nel core"; pesata del core estratto (0.10 g) messa da parte.
- Stefano: "keep it simple" — obiettivo = sapere quanto pesa e quanto veloce affonda la linea.

**Da fare (ripresa 21/11):**
1. Rigenerare i file C pre-19/11 con Compensate dagli NC.
2. Prova in acqua: cilindro hover 50 cm, acqua dolce ~20 °C, previsto 3.8 cm/s (1.50 in/s).
3. Fornitore: core ~0.40 mm (e carico di rottura) se servono punte < 0.80.

Commit del giorno: 07bd39f … 01c7473 (dettagli nella sezione core + coating più sotto).

### 19 novembre 2026 — core + coating nell'app (fase 1: calcoli) e conversione dei file

**Decisioni di Stefano:** "compound per tutti" (la densità di ogni ugello e di ogni file è il
compound, i file vecchi convertiti a massa conservata) e, in questo giro, solo i calcoli.

Fatto:
- `app/Models/LineCore.cs`: ρ(D) = ρ_coat + (ρ_core − ρ_coat)(d_core/D)², correzione di massa, compound
  da densità di linea, diametro a massa per lunghezza data, conversione dei file.
  `LineCore.Current` = core della linea in calcolo (app: al caricamento e a ogni cambio core; CLI:
  dopo il load). Senza core noto tutto torna identico a prima.
- `SinkingSpeedCalc`: tutte le velocità (cilindro, corpo rigido, linea, segmento) usano ρ(D);
  CompensateProfile conserva la massa col core dentro e restituisce il **compound**, limite 0.94 sul
  compound; DensityForTargetSinkSpeed restituisce il compound (minimo ora 0.94, non 1.001).
- Masse: `FrustumMassG`, `MassG`, 30 ft/AFTMA, PDF per ugello, Weight → Density (dà il compound).
- Riscalature a massa costante col core: Generate by Density, zone dell'app e della CLI, famiglie
  per grammatura (s iterato sulla massa vera).
- `.flp`: nuovi campi `DensityIsCompound`, `CoreDensityGCm3`. `ProjectService.Load` converte i file
  vecchi (un compound per materiale, massa del materiale conservata, materiali/zone/≤4 ugelli
  preservati). CLI `flyline convert-compound <cartella>`: cartella Projects convertita
  (backup `FlyLineProfiler/backup_prima_del_compound_2026-11-19.zip`, 140 file): 24 convertiti,
  116 senza core solo segnati. Massa totale: scarto ≤ 0.24 % (file C ExtraHover V.2 2.40 C),
  0.00–0.06 % altrove.
- Esempio: Bellaria #8 Opt.2 (17 lb, 1.06): compound 1.00, massa 493.2 gr invariata, punta
  0.39 → 0.48 in/s, corpo 0.62 → 0.36 in/s.

**Verifica funzionale nell'app vera (19/11 notte, banco WPF via reflection, copie dei file in temp).**
Stefano: i file C sono solo esperimenti, si rifanno tutti; verificare che il sistema nuovo funzioni.
Provati Bellaria #8 Opt.2 (17 lb), Phantom Hover V.2 0.70 (17 lb), Nautilus 0.5 (20 lb), ExtraHover
V.2 2.40 (17 lb), ST27-60 V.2 (12 lb):
- File vecchio aperto → convertito, massa 31.960 g invariata; salva + riapri → nessuna seconda
  conversione, massa identica.
- Cambio core (12/20 lb/generico) → core, massa e velocità ricalcolati subito, segno giusto.
- Famiglie per grammatura #5/#8/#11 → 140.0/210.0/330.0 gr esatti col core.
- `flyline pdf` di un C nuovo → PDF creato (contenuto non controllato a vista).
- Compensate 0.5–1.0 in/s → compound 0.95–1.38, massa totale ±0.3 %, finestra 30 cm ≤ 2 %, Ø continuo.
- **Trovato e corretto: Compensate veloce chiedeva compound assurdi** (2.4 in/s: 8.75, 59, 190, 408).
  Col core, stringere una sezione sottile a massa costante la porta verso il core e il poco coating
  rimasto dovrebbe essere densissimo. Aggiunto **tetto del compound `RhoCeiling` = 2.0 PROVVISORIO**
  (come il minimo 0.94: la fetta resta a 2.0, Ø a massa conservata, va più lenta del target, avviso).
  Dopo: compound 1.21–2.00, massa totale ±0.5 %, finestra 30 cm fino a −4.7 % a 2.4 in/s.
- **Aggiunto avviso spessore coating** sotto `MinCoatWallMm` = 0.10 mm per lato PROVVISORIO (solo
  avviso). Esempio: Bellaria a 2.4 in/s scende a Ø 0.787 sul core da 0.72 ⇒ 0.03 mm per lato.
- **Decisione di Stefano (19/11):** si tengono buoni **compound massimo 2.0 g/cm³** e **coating minimo
  0.10 mm per lato**. Non più provvisori.
- I file C in Projects sono ancora quelli convertiti (non validi): da rifare con Compensate nuovo.

**Non ancora adeguati (da sapere):**
- ~~`FlyLinePhysics`~~ **fatto (19/11 sera)**. Principio di Stefano: *FlyLinePhysics usa la massa
  finale, indipendentemente da come è composta.* L'analisi lavora solo su m(x) e D(x); la
  composizione serve solo a calcolare m(x). ρ·d = (m/A)·D, cioè densità vera della sezione, non del
  compound. Riscalatura delle zone a massa finale conservata col core. `flyline analyze` carica il
  file passando dall'app (conversione + core da catalogo), poi lo dà al gemello. Verifica Bellaria #8
  Opt.2: 32.0 g e masse per segmento identiche all'app. Test FlyLinePhysics 45/45 (2 nuovi sul core).
- Gli script `strumenti/stima_affondamento_core*.py` sono **SUPERATI** (19/11, controllato: nessuno
  li richiama, si usavano solo per le stime del 18-19/11). Segnati in testa al file; restano come
  documentazione. Leggono la densità del file come densità di linea, quindi sui file convertiti
  sbagliano: il calcolo ora lo fa l'app.
- `strumenti/verifica_massa_C.py` e `verifica_massa_zone.py` (verifiche indipendenti del 16/11):
  **tenuti e aggiornati al core** (19/11 sera), perché servono proprio a controllare l'app. Core dal
  file o dal catalogo (copia di CoreCatalog nello script). Lanciare con `python -X utf8`.
  - Zone (Bellaria #8 Opt.2, core 17 lb): dentro la zona massa conservata 0.00 %; scarto solo nel
    segmento appena fuori, come accettato il 16/11. OK.
  - **File C convertiti: NON validi.** Massa totale ok (≤ 0.3 %), ma localmente no. Peggior finestra
    30 cm prima/dopo la conversione: ExtraHover V.2 2.40 C +3.5 % → **+32 %** (punta), Nautilus 0.5 C
    0.50 −0.27 → −2.1 %, Phantom Hover V.2 C 0.70 +0.43 → −0.97 %, ST27-60 V.2 C 0.50 invariato.
    Causa: un file C è la soluzione di Compensate col modello omogeneo; il materiale più denso sta
    nelle parti sottili, dove il core occupa fino al 70 % della sezione. Per mantenerne la massa il
    compound esplode: ExtraHover 2.40 C 1.53 → **3.57**, Bellaria 1.00 C 1.13 → 1.41, Nautilus 1.5 C
    1.19 → 1.41. 3.57 non è producibile. I progetti NC convertiti invece sono plausibili (compound
    0.85–1.47).
  - **Da fare:** rigenerare i file C con Compensate nuovo (col core) partendo dagli NC, e dare a
    Compensate un **limite massimo del compound** producibile (oggi c'è solo il minimo 0.94): serve
    il valore massimo che il fornitore può estrudere. Fino ad allora i file C con core non vanno in
    produzione.
- I 4 QC "(Real)" con Ø core 0.575 e CoreType vuoto non hanno densità del core ⇒ niente core nei calcoli.
- Nessun campo nell'interfaccia per scrivere a mano la densità del core (solo da catalogo o nel file).
- Fase 3 (PDF con compound per ugello + ρ per sezione + avvisi) non fatta: il PDF usa già le
  masse e velocità col core, ma le etichette dicono ancora "density".
- Non provato a mano nell'interfaccia (solo build + CLI su tutti i progetti).

### 18 novembre 2026 — core + coating: stima sui profili esistenti (solo calcolo, app invariata)

Finora la linea è trattata come materiale unico. Modello nuovo discusso con Stefano:
`ρ_eff(x) = [ρ_core·A(d_core) + ρ_coat·(A(D) − A(d_core))] / A(D)`, dove si controlla solo ρ_coat
(l'ugello). **Il coating non penetra nella treccia**: con l'acetone si ammorbidisce e poi, con un
cappio di nylon, scivola via come un tubo, quindi non è agganciato alle fibre. Il core è
tutto l'involucro d_core, aria compresa. In punta il core occupa il **30–69 %** della sezione
(nel corpo il 6–22 %).

Incognita decisiva: la **densità apparente del core** (λ/A(d_core)). Il fornitore dà solo i Ø; si
chiede il dtex/g·m. Stimata con PET 1.38 × impaccamento 0.50/0.65/0.80 ⇒ **0.69 / 0.90 / 1.10**.
Script: `strumenti/stima_affondamento_core.py` (densità del file = coating, tutti i progetti con
core da catalogo) e `strumenti/stima_affondamento_core_misurate.py` (file QC "(Real)": densità =
media della linea finita, massa totale conservata, coating ricavato).

Risultati (in/s, acqua del file):
- **Densità del file letta come coating**: il segno della punta dipende dal core. Con core 0.90 le
  linee da ~0.4–0.5 in/s (Bellaria, Nautilus, Phantom Hover, ST27 V.2, Buck) **galleggerebbero in
  punta** (−0.4…−0.75); con core 1.10 affonderebbero più veloci (0.7–0.9).
- **Densità media misurata (QC Real)**: punta più lenta, corpo più veloce. Con core 0.90 la punta
  passa da 0.93 a 0.69 e il corpo da 1.69 a 1.93 (Phantom Extra Hover real 001). Con core 1.10
  (≈ densità della linea) quasi invariato. Coating ricavato ≈ 1.12–1.22.

Conclusione: finché non si conosce ρ_core le previsioni sulla punta non sono affidabili nemmeno
nel segno. Misura proposta, fattibile subito: pesare ~10 m di core nudo (bilancia 0.01 g) e misurarne
il Ø col RazorGauge ⇒ ρ_core. In alternativa si calibra all'inverso da una linea vera di cui si
conosce il comportamento della punta. **Chiarito da Stefano (corretto la stessa sera):** le densità
dei .flp sono la **densità della linea finita**, core compreso, NON quella del compound. Prima
aveva detto "compound" e si è corretto. Vale quindi la seconda lettura, quella a massa conservata
(`stima_affondamento_core_misurate.py --tutti`, progetti NC con core e senza zone). La massa totale
e la velocità media restano giuste. Cambia la **distribuzione**: se il core è più leggero della
linea, le parti sottili (punta, running line) rallentano e il corpo accelera. Se è più pesante,
succede il contrario. La densità del compound **non è nota** e va ricavata:
`ρ_coat = (ρ_linea·A(D) − ρ_core·A(d_core)) / (A(D) − A(d_core))`.
Esempi (core 0.90): Bellaria #8 Opt.2 punta +0.39 → −0.17, corpo +0.62 → +1.19, coat 1.12.
Phantom Hover V.2 0.70: punta +0.53 → −0.07, corpo +0.97 → +1.37, coat 1.07. Con core 1.10 le punte
accelerano leggermente (+0.5…+0.7) e il corpo di alcune linee da 1.02 arriva a galleggiare.
**Precisazione di Stefano:** finora la coda è stata trattata **come un corpo unico omogeneo**, non
come core + coat. Il numero del .flp è quindi la densità di quel corpo, uguale in ogni sezione,
non una misura fatta su un pezzo particolare. Nel modello nuovo diventa la **media** della linea a
massa totale fissa, mentre la densità reale ρ_eff(x) varia con D. Il compound si ricava riferendo
la massa alla linea intera (è quello che fa lo script). Per i progetti nuovi converrà progettare
direttamente con compound + core e mostrare la densità media solo come dato derivato.

**In attesa (18/11):** Stefano ha chiesto al fornitore il **peso in g/m di ogni size** di core.
Procedura all'arrivo dei dati:
1. ρ_core = λ [g/m] / A(d_core) [mm²], con il Ø minimo e il Ø massimo del catalogo per vedere
   quanto pesa la tolleranza. Esempio 17 lb (0.685 mm): 0.33 g/m ≈ 0.90, 0.40 g/m ≈ 1.10.
2. Controllo incrociato: pesare 10 m di almeno un size di core nudo (bilancia 0.01 g).
3. Rilanciare `strumenti/stima_affondamento_core*.py` con i valori veri al posto degli scenari.
4. Aggiungere λ a ogni voce di `app/Models/CoreCatalog.cs` (e al gemello FlyLinePhysics).

**19/11 — arrivati i dati del fornitore** (riportati così, Ø + peso di 1 m):
`0.72 → 0.43 g · 0.82 → 0.57 g · 0.90 → 0.61 g · 0.95 → 0.80 g` (Stefano ha corretto l'ultima
riga, prima riportata per errore come 0.89 g).
Densità apparente λ/A(d) col Ø dichiarato: **1.056 / 1.079 / 0.959 / 1.129**.
Abbinamento al catalogo (da confermare col fornitore): 0.72 = 17 lb, 0.82 = 20 lb, 0.90 = 25 lb;
0.95 è probabilmente il 30 lb (a catalogo 1.00–1.05 ⇒ 0.92–1.02), ma non è detto.
Peso della tolleranza sul Ø (densità con Ø max / nominale / min del catalogo):
17 lb 1.06 / 1.17 / 1.30 · 20 lb 0.96 / 1.02 / 1.08 · 25 lb 0.86 / 0.91 / 0.96. Il 12 lb non è
nella risposta (3 progetti lo usano).
Conclusione: **il core è circa 1.0–1.1, cioè quasi uguale alla linea**, non leggero (gli scenari
0.69/0.90 sono esclusi). Ma per il 17 lb (17 progetti su 28) basta la tolleranza 0.65–0.72 per
spostarlo da 1.06 a 1.30, e lì il segno del corpo cambia:
- con Ø 0.72 (1.06): modello quasi omogeneo, punta e corpo cambiano di ±0.1–0.3 in/s
  (Bellaria Opt.2: punta +0.39 → +0.47, corpo +0.62 → +0.38, coat 1.00);
- con Ø nominale 0.685 (1.17): coat ricavato < 1 (0.92) ⇒ punta più veloce, **corpo che galleggia**
  (Bellaria Opt.2 corpo +0.62 → −0.69, Nautilus invariata perché core 20 lb).
Prossimo passo decisivo: **misurare il Ø del core 17 lb nudo col RazorGauge** (e pesarne 10 m,
bilancia 0.01 g). Controllo di realtà: se il corpo delle linee da 0.5 in/s non galleggia in acqua,
il core 17 lb è sul lato 0.72 mm.

**Decisione di Stefano (19/11):** niente tolleranze così ampie sui core. Valgono le coppie Ø/peso del
fornitore: **17 lb = 0.72 mm, 0.43 g/m (ρ 1.06) · 20 lb = 0.82 mm, 0.57 g/m (1.08) · 25 lb =
0.90 mm, 0.61 g/m (0.96)**. Fatto: `CoreCatalog` con Ø singolo e g/m (densità mostrata sotto il
selettore), etichette vecchie riconosciute per materiale + carico, 21 `.flp` migrati sul disco
(backup `FlyLineProfiler/backup_core_2026-11-19.zip`). Il 0.95 mm / 0.80 g non è ancora abbinato a
un carico (30 lb a catalogo è 1.00–1.05): 30 lb invariato. Il 12 lb (3 progetti) è senza dati.
Con 17 lb a 1.06 il modello core + coating cambia poco rispetto alla linea omogenea (scenario
"r1.06" sopra): la punta accelera e il corpo rallenta di 0.1–0.3 in/s, senza cambi di segno.

**Dedotti (19/11), il fornitore non dà altro.** Stefano: "0.95 è il limite del 25 lb". Coerenza dei
tre core noti: 35–41 lb per g/m (media 38.5), densità 0.96–1.08 (media 1.03). Il 0.80 g/m come 25 lb
farebbe 31 lb per g/m (fuori serie), come 30 lb 37.5 (in serie); a densità 1.03 è Ø 0.99 ⇒
**30 lb = 1.00 mm, 0.80 g/m, ρ 1.02**. **12 lb stimato = 0.60 mm, 0.29 g/m, ρ 1.03** (flag
Estimated nell'app). Prima stima 0.31 g/m (12/38.5) ⇒ ρ 1.10, più denso del 17 lb: Stefano l'ha
scartata, giustamente; ora densità media dei noti e 41 lb per g/m, dentro la serie. 35 lb senza peso. Migrati i 3 progetti 12 lb (Buck, ST27-60 V.2 e il suo C;
backup `backup_core12_2026-11-19.zip`). 4 progetti hanno Ø 0.575 con CoreType vuoto: non toccati.

**Ricerca web (19/11) su trecce di poliestere:** nessun produttore di core per coda pubblica g/m.
Ashaway (core nylon) dà solo Ø .012–.040". Dati di cordini in poliestere con g/m e Ø ⇒ densità
apparente: Extremtextil 1.5 mm 1.2 g/m ⇒ 0.68; Teufelberger 3 mm 6.70 g/m ⇒ 0.95; Showtex Ribcord
1 mm 0.872 g/m (Dyneema/Dacron) ⇒ 1.11. I nostri 0.96–1.08 cadono dentro questo intervallo.
Prossimo: Stefano pesa campioni da 50 cm dei vari core (17 lb da 50 cm ≈ 0.21 g ⇒ serve bilancia
da 0.001 g, o più campioni insieme) e ne misura il Ø al RazorGauge con una tensione leggera e
sempre uguale (la treccia tubolare si schiaccia e si allunga).

**Protocollo misure concordato (19/11, da fare):**
1. *Core nudi* (12/17/20/25/30 lb), 50 cm ciascuno: Ø medio su più punti + peso ⇒ ρ_core vera,
   sostituisce stime/deduzioni nel CoreCatalog.
2. *Spezzone di linea finita*, tratto cilindrico da 50 cm: Ø linea, peso intero, poi via il coating
   (acetone + cappio), Ø e peso del core asciutto ⇒ ρ_core, ρ_coat e ρ_linea misurate. Su una linea
   nostra con .flp: confronto col coat dello script a massa conservata. Su una linea di altri
   produttori: frazione (d/D)².
Taglio a caldo e a lunghezza esatta; più spezzoni insieme se la bilancia è da 0.01 g.
Ragionamento collegato (19/11): altri produttori usano core relativamente più grossi in hover/slow
sink. Spiegazioni: linee veloci più sottili (spazio), core come volume perso nelle affondanti,
core ≈ neutro come riempitivo che stabilizza la densità delle hover; il rischio acqua nella
treccia (coating che non penetra) si gestisce sigillando le estremità.
**Approfondimento (20/11) — perché core più grossi in floating/hover.** ρ_linea = f·ρ_core + (1−f)·ρ_coat,
f = (d/D)². Il core non è una scelta "per la galleggiante": è un costo nelle affondanti e quasi gratis nelle altre.
- *Affondanti:* il core è volume morto. Con tetto compound 2.0, corpo Ø 1.00: core 0.45 ⇒ ρ 1.80, core 0.60 ⇒
  1.65; punta 0.80 con core 0.60 ⇒ 1.45. In più sono sottili e MinCoatWall 0.10 limita il core. ⇒ core fini.
- *Hover:* core ≈ 1.03–1.06 ≈ compound hover (1.066) ⇒ filler neutro: la scelta del core non sposta la densità,
  solo meccanica (allungamento). Riduce la sensibilità all'errore di dosaggio: dρ_linea = (1−f)·dρ_coat; con
  Δρ ≈ 0.03–0.06 dall'acqua, ±0.01 di compound vale 20–30 % della velocità.
- *Floating:* con un core ~1.05 il core spessore è una piccola penalità nel corpo (Ø 1.47, core 0.70: con
  compound 0.94 ⇒ 0.965) e grande in punta (Ø 0.90: core 17 lb ⇒ 1.017, **affonda**; 12 lb ⇒ 0.98; 0.45 ⇒ 0.96).
  La floating misurata (0.919, core ~0.70) richiede compound ≈ 0.88, **sotto il nostro RhoFloor 0.94**, oppure
  un core più leggero del nostro (treccia lasca con aria sigillata, ~0.7). Il vantaggio del core grosso nelle
  floating è meccanico: meno allungamento ⇒ meno deformazione del coating caricato di microsfere (più fragile,
  si crepa), più sensibilità/ferrata; e le floating sono più grosse, c'è spazio.
- Dato contrario da tenere presente: la nostra hover misurata ha core 0.45 (4 %), la floating 0.70 (21 %).
Da verificare: densità del compound floating realizzabile dal fornitore (se < 0.94 abbassare RhoFloor), e
controllo punta floating nell'app (core vs Ø punta) prima di scegliere il core.
**Pesata core floating (20/11):** 50 cm del core estratto dalla floating 1.47 = **0.10 g** ⇒ 0.20 g/m (meno del
nostro 12 lb, 0.29). Con Ø 0.65–0.70 ⇒ **ρ_core 0.52–0.60** (vuoti ~56–62 % su poliestere 1.38): treccia lasca.
Compound ricavato (linea 1.56 g/m, Ø 1.47): **≈ 1.00–1.04** (0.96 se il core in linea fosse 0.60 e si è gonfiato
all'estrazione); ±0.01 g sulla pesata ⇒ ±0.015. **La linea galleggia grazie all'aria nel core, non al compound**
(compound ≈ acqua, sopra il nostro RhoFloor 0.94). Risponde alla domanda sui core grossi delle floating: il core
è il galleggiante. Se l'acqua riempie i vuoti la linea passa a ~1.03–1.06 e affonda ⇒ estremità sigillate
indispensabili. Il nostro core (~1.05) non può fare questo lavoro: per una floating serve un core leggero.
**Pesate ripetute (20/11, con zavorra) confermano 0.10 g / 50 cm.** Resta incognito solo il Ø del core in linea (0.60–0.70 ⇒ compound 0.96–1.04).
**Floating col core leggero (20/11, analisi):** core 0.65 mm / 0.20 g/m (ρ 0.60, vuoti ~57 %, allagato ~1.17).
Punta minima costruibile Ø 0.85 (coat 0.10). Densità linea asciutta / allagata:
compound 0.94 — punta 0.90: 0.76 / 1.06, corpo 1.47: 0.87 / 0.98 · compound 1.00 — 0.79 / 1.09, 0.92 / 1.03 ·
compound 1.03 — 0.81 / 1.10, 0.95 / 1.06. Asciutta galleggia con qualsiasi compound fino a ~1.07 (anche quello
hover 1.066: corpo 0.97, punta 0.82) ⇒ niente compound galleggiante con microsfere. Allagata affonda sempre
in punta; solo corpo + compound 0.94 resta a galla. Punti critici: tenuta delle estremità (punta e loop),
il compound non deve entrare nella treccia lasca in estrusione (prova acetone + cappio sul primo pezzo),
Ø del core sotto la tensione di linea, carico di rottura del core (non noto). Nell'app basta il core nel
CoreCatalog (o CoreDensityGCm3 nel progetto): il modello è generico.
**Verifica obiettivo peso + velocità (20/11, flyline report su cilindri 50 cm, vecchio omogeneo vs core+coat):**
hover Ø 2.20: 2.020 g / 1.496 in/s in entrambi (misurato 2.02 g). Floating Ø 1.47: 0.780 / 0.783 g (misurato 0.78).
Punta floating Ø 0.90 (core leggero): **0.292 g vecchio vs 0.252 g nuovo (−14 %)**. ⇒ peso: verificato sui campioni;
la differenza fra i modelli c'è solo dove il core è una parte grande della sezione (punte, core leggeri).
Velocità: calcolata in modo coerente ma **mai misurata in acqua** ⇒ obiettivo non ancora dimostrato.
Prove semplici proposte: pesare 50 cm di punta della floating (0.25 nuovo vs 0.29 vecchio) e cronometrare
il cilindro hover 50 cm in acqua dolce a 20 °C (previsto 1.50 in/s = 3.8 cm/s).
**Pesata 20/11:** spezzone Ø 1.02, 50 cm = **0.41 g** ⇒ ρ_linea **1.00 ± 0.04**. Se è della floating 1.47:
previsto 0.375 g (omogeneo 0.919) e 0.343 g (core leggero + compound 1.00) ⇒ pesa più di entrambi; servirebbe
compound 1.28 in quel tratto (zona densa in punta?) — da chiarire con Stefano da che linea/tratto viene.
Stefano: viene da una floating con core ~uguale (0.65 mm). Se il core pesa come quello della 1.47 (0.10 g/50 cm)
serve compound 1.28 (non da floating) ⇒ quasi certamente il core qui è più pesante. Compound in funzione del peso
del core (50 cm): 0.10→1.28, 0.14→1.11, 0.16→1.03, 0.18→0.95, 0.20→0.87. Da fare: togliere il coating a questo
spezzone e pesarne il core (atteso 0.16–0.18 g se il compound è da floating).
**ASSUNTI DI LAVORO (20/11, Stefano: "facciamo assunti e andiamo avanti"):**
- *Nostre linee:* core del catalogo fornitore (già nell'app), nessun assunto nuovo.
- *Floating di riferimento (spezzoni 1.47 e 1.02, stessa famiglia):* risolvendo i due pesi insieme
  (stesso compound, stesso core) ⇒ compound **0.84** (0.76–0.93 con gli errori) e core ~0.41–0.48 g/m, cioè un
  core normale tipo 17 lb. Assunto: **core 0.72 mm / 0.43 g/m (ρ 1.06) + compound 0.88** ⇒ previsti 0.783 g e
  0.395 g contro 0.78 e 0.41 misurati. La pesata 0.10 g del core estratto è messa da parte (probabile parte della
  treccia rimasta nel tubo di coating, o impregnazione tolta dall'acetone).
  ⇒ **Ritirata** la conclusione "galleggia per l'aria nel core": galleggia per il compound 0.88.
- *Hover:* compound 1.066, core 12 lb (invariato).
Conseguenza: compound 0.88 < RhoFloor 0.94 ⇒ per floating così serve sapere se il fornitore estrude ~0.88.
**Decisione Stefano (20/11): il fornitore estrude ~0.88 ⇒ RhoFloor 0.94 → 0.88** (app, FlyLinePhysics, PDF,
dialogo Generate by Density, doc). Cambia anche la variante Floating delle famiglie (densità = RhoFloor).
**Ø minimo linea finita: 0.60 mm (Stefano).** Il core si sceglie di conseguenza: core max = D_min − 2·0.10.
Punta 0.60 ⇒ core ≤ 0.40 (nessuno a catalogo: il più fine è 12 lb 0.60 stimato); 0.80 ⇒ 12 lb; 0.92 ⇒ 17 lb;
1.02 ⇒ 20 lb; 1.10 ⇒ 25 lb. Un core poliestere 0.40 a ρ 1.03 pesa ~0.13 g/m e tiene ~5 lb (serie 38–41 lb per g/m):
più debole di molti finali ⇒ per punte < 0.80 valutare core più resistenti a parità di Ø. Archivio attuale:
punte ≥ 0.97, nessun progetto sotto la parete minima.
Avviso "Core too thick" nel pannello core mentre si disegna (Ø minimo − 0.20), verificato nell'app vera con
harness: Phantom Hover 0.75 (Ø min 0.969) con core 0.82 ⇒ avviso, 0.72 ⇒ nulla, 0.95 ⇒ avviso.

**Prime misure (19/11), spezzoni cilindrici da 50 cm di due linee finite.** Bilancia da 0.01 g con
ripetibilità pessima a vuoto: risolto con una **zavorra** (moneta sul piatto, poi tara), che evita
l'auto-zero sui carichi piccoli.
- **Hover, Ø 2.20, 2.02 g** ⇒ ρ_linea **1.063 ± 0.012** (Ø ±0.01 mm pesa più della bilancia).
  Cilindro da 2.20: ~1.5 in/s in acqua dolce a 20 °C, ~1.1 in salata; alto per un'hover, ma è il
  corpo, che è la parte più grossa.
- **Floating, Ø 1.47, 0.78 g** ⇒ ρ_linea **0.919 ± 0.018** (−1.25 in/s, galleggia).
Misurate solo le ρ delle linee finite. **Core dei due spezzoni ignoto (Ø e peso)** — osservazione di
Stefano: senza quei dati il compound non si può ricavare. Solo come ipotesi, con un core del nostro
fornitore (ρ ~1.03–1.06): hover compound ≈ 1.06 (= linea); floating compound 0.88–0.90, cioè core
che appesantisce. Con una treccia lasca (ρ ~0.7) sarebbe il contrario. Servono Ø del core estratto
(RazorGauge) e la sua densità (5–10 m dalla bobina, se è un core che abbiamo).
**Core estratti (19/11):** hover 2.20 ⇒ core **~0.45 mm** (4.2 % della sezione); floating 1.47 ⇒
core **0.65–0.70 mm** (~21 %, classe 17 lb). Core in bobina non disponibili, solo questi.
- Hover: con ρ_core qualunque fra 0.7 e 1.3 il compound è 1.079…1.053 ⇒ **ρ_coat ≈ 1.066 ± 0.013**,
  primo compound ricavato da misura, indipendente dal core. 0.45 mm è sotto tutto il catalogo (≈8–10 lb?).
  **Decisione di Stefano:** per la hover si assume core **12 lb** (0.60 mm, 0.29 g/m stimati, ρ 1.03,
  7.4 % della sezione) ⇒ **ρ_coat = 1.066**, invariato: il core qui non sposta il risultato.
- Floating: stesso intervallo ⇒ compound 0.82…0.98, troppo largo. Prossimo: pesare il core estratto
  (zavorra, 10 ripetizioni; atteso 0.16–0.20 g; ogni 0.01 g sposta il compound di ~0.015).

Piano di integrazione nell'app, concordato in linea di principio e da fare dopo i dati:
- **Fase 1, solo lettura:** ρ_eff e velocità con il core accanto a quelle attuali, nessuna modifica
  alla geometria, interruttore per progetto.
- **Fase 2:** Compensate (risolve ρ_coat per sezione) e riscalatura a massa costante corretta
  `A(D_new) = A_core + (m − λ_core)/ρ_coat_new`. Il limite minimo 0.94 passa al coating.
  Segnalare le punte non costruibili.
- **Fase 3:** PDF con coat density per ugello, ρ_eff per sezione e avvisi.

Non cambia: forma, ugelli, zone sui nodi (niente rampa), file C separati, etichette S/M.
Da tenere presente, non modellato: l'acqua che risale nella treccia dalla punta tagliata.

### 18 novembre 2026 — densità a 2 decimali, tabella Zones, ugelli, PDF

Richieste di Stefano nella stessa sessione (dettaglio d'uso in `MANUALE.md`, commit `3313367`…`b08f3da`).

- **Densità degli ugelli a 2 decimali alla sorgente**: i centri della quantizzazione k-means
  (`QuantizeSliceDensities`) sono arrotondati a 0.01 g/cm³ prima di costruire il file C. Così file C,
  legenda, PDF e anteprima degli errori usano le densità che si danno davvero al produttore. Tutte
  le visualizzazioni di densità sono ora a 2 decimali (tabella segmenti, etichetta del grafico,
  ugelli, PDF).
- **Densità coincidenti dopo l'arrotondamento**: due centri diversi a 3 decimali possono diventare
  uguali a 2, e allora si pagherebbe una coda multidensità con due ugelli uguali. Vengono uniti (un
  ugello in meno) e c'è un avviso in tre punti: nel dialogo Compensate (riga gialla), nel messaggio
  finale e all'apertura di un file C vecchio. L'avviso dice che l'ugello liberato si può usare per
  differenziare i colori. Per i file C vecchi l'avviso offre **Regenerate**: apre il progetto NC e
  rilancia Compensate con la stessa velocità e lo stesso numero di densità. Caso reale:
  4 densità chieste, intervallo ideale 1.016–1.033, a 2 decimali diventano 1.02 / 1.03, cioè 2.
- **Riga verde (volume e massa di testa e totali) nei file C controllata**: ricalcolata dal file,
  torna (C: 26.351 cm³ / 26.895 g; NC: 26.033 cm³ / 26.814 g). Nella tabella segmenti del C i
  pezzetti < 2 cm fra una rampa e un confine di taper sono uniti alla riga della rampa (prima
  compariva una riga S8 da 1 cm); vale solo per la visualizzazione, la geometria salvata non cambia.
- **Tabella Zones = sequenza completa della linea**: tolta la riga M1 fissa in alto (confondeva).
  I tratti scoperti compaiono al loro posto come righe M1 derivate, in corsivo e di sola lettura.
  Bug trovato da Stefano: Canc non cancellava più. Causa: la ricostruzione a ogni aggiornamento
  (`Items.Refresh`) rubava il fuoco. Ora le righe vengono notificate, non ricostruite; c'è anche il
  pulsante ✕ Remove.
- **Menu col tasto destro sulle zone** (Stefano: "fai tutto"): cambia ugello, modifica
  inizio/fine, estendi (alla precedente, alla successiva, alle estremità, anche sopra altre zone
  con conferma), dividi, unisci con la successiva, mostra sul grafico, rimuovi. Sulle righe M1 c'è
  "crea zona". Nei file C le voci che modificano sono disattivate.
- **Rimozione degli ugelli non usati** (pulsante ✕ Material e tasto destro): M1 e gli ugelli usati
  da zone non si possono togliere, e il menu dice perché. Gli slot sono fissi, quindi il buco si
  chiude: gli ugelli sopra scendono di un posto e le zone vengono rinumerate.
- **PDF, etichette dei nodi senza sovrapposizioni**: l'altezza dell'immagine del grafico segue la
  scala usata per disporre le etichette (600–1600 px). Prova su Coastal: 933 px, nessuna
  sovrapposizione.
- **Generate by Sink Speed creava due segmenti da 5 cm**: erano nodi spuri ai confini delle zone.
  Ora i generatori di famiglie prendono la forma dai nodi disegnati e la massa dal progetto
  effettivo. Le varianti a materiale unico hanno solo M1.
- **Sink Map nel PDF** (`SinkMapRenderer`, stesso modello dello schermo: ogni fetta è un cilindro
  isolato col suo Ø e la sua densità): è un'immagine a parte con barra dei colori in in/s, mai
  sovrapposta al grafico dei materiali. **Decisione di Stefano**: è l'ultima sezione del documento
  ("3 · SINK SPEED MAP" nei file C, senza numero negli NC) e va inclusa esplicitamente. A ogni
  Export PDF c'è la domanda Sì/No/Annulla (predefinito No), indipendente dall'interruttore Sink Map
  dello schermo. Da CLI: `flyline pdf … --sinkmap`. Verificato coi PDF della CLI su ST27 V.2 C
  0.50ips (pagina 2, dopo le tabelle 1 e 2) e Coastal(Original) (pagina 2, dopo la tabella). La
  domanda all'esportazione nell'app non è stata provata.

### 16 novembre 2026 — tolta la correzione scan Ø ±

**Decisione di Stefano:** col nuovo dispositivo a ombra la misura è diretta, quindi la correzione
degli scan del vecchio calibro (Ø ±, +0.06 mm o +8%) non serve più. Tolti pulsante, casella,
interruttore mm/% e le tre impostazioni. Per uno scan vecchio, lo scarto da ricordare è ~0.06 mm
costante (analisi 21/10).

### 16 novembre 2026 — Compensate con 2, 3 o 4 ugelli

Richiesta di Stefano: la compensazione usava sempre 4 ugelli (k = 4 fisso). Ora il dialogo
Compensate ha la scelta **2 / 3 / 4 nozzles** (ricordata nelle impostazioni, `CompNozzleCount`),
con accanto lo scarto di velocità, peggiore e medio, di ciascuna scelta alla velocità dello slider.
È calcolato con la stessa quantizzazione del file vero (`QuantizeSliceDensities`: k-means + rampe
di 30 cm), su copie, senza toccare il progetto. File: `… C 0.55ips.flp` con 4, `… C 0.55ips 3noz.flp`
/ `2noz` con meno. Prova con banco WPF su Phantom ExtraHover V.2 (scarto in/s, peggiore / medio):

| Target | 2 ugelli | 3 ugelli | 4 ugelli |
| --- | --- | --- | --- |
| 0.45 ips | 0.110 / 0.031 | 0.067 / 0.017 | 0.055 / 0.011 |
| 0.55 ips | 0.131 / 0.037 | 0.080 / 0.020 | 0.065 / 0.013 |
| 0.65 ips | 0.152 / 0.043 | 0.093 / 0.023 | 0.076 / 0.016 |

Il valore con 4 ugelli a 0.55 ips (0.065) è quello del 3/11, quindi il caso di sempre resta
invariato. I file C a 2/3 ugelli contengono 2/3 densità, gli altri ugelli restano a ρ = 0.
**Stesso giorno, ugelli liberi per il colore (Stefano: "ottima idea").** Ogni ugello è una coppia
(densità, colore) (`CompoundsOf`): le zone colore dell'NC passano nel C se le coppie distinte sono
≤ 4, altrimenti il C viene di un colore solo, con avviso. Con zone colore il dialogo dice
"densities" e mostra, per ogni scelta, gli ugelli necessari. Zone del C assegnate per colore e
densità (`ZonesFromBakedMaterials` con `colorAt`); rampe colorate secondo la zona quando due ugelli
hanno la stessa densità (`ChartGeometry.GetSliceColor`). Prova sul V.2 (arancione FF5C00,
1900–2050 cm) a 0.55 ips:
- 2 densità → 3 ugelli: 1.0147 / 1.0336 verde + 1.0336 arancione (M3 = 1900–2050)
- 3 densità → 4 ugelli: 1.0121 / 1.0205 / 1.034 verde + 1.034 arancione (M4 = 1900–2050)
- 4 densità → ne servirebbero 5: un colore solo, come prima
PDF non controllato a vista (manca un renderer PDF sul PC): da guardare la prima volta.

### 3 novembre 2026 — compensazione: grafico, ugelli e colori incoerenti nel file C

Verificato su `Phantom ExtraHover V.2 C 0.50ips.flp`. I **dati erano giusti** (4 densità reali:
1.0095 / 1.0150 / 1.0215 / 1.0291 in 7 tratti); sbagliata la presentazione, per due motivi:
- il file C ereditava le **zone del progetto NC** (qui 1900–2050 cm su M2). Grafico e tag M{n}
  colorano per zona → linea a 2 colori (M1 ovunque + M2 a 1900–2050, dove il materiale vero è M4)
  e legenda con 2 voci, contro 4 ugelli in tabella. Ora le zone del C vengono ricostruite dai
  materiali reali (`ZonesFromBakedMaterials`)
- densità ugelli arrotondate a **2 decimali**: 1.0150 e 1.0215 diventavano entrambe 1.02, e la
  ricerca "ugello più vicino" (tag, fasce PDF) sbagliava. Ora 3 decimali, mostrate con `0.00#`

Correzione anche della temperatura dell'acqua: la casella confermava solo perdendo il focus (ora
anche Enter), e zone / file C non ricalcolavano la velocità al cambio d'acqua.
I file C già generati vanno rigenerati da NC.

Seconda verifica (file C 0.55 ips, PDF esportato da CLI):
- **quote sopra il profilo**: nel C seguivano solo i confini dei taper NC, quindi un tratto di
  materiale non aveva la sua lunghezza. Ora la catena usa gli stessi punti delle etichette Ø
  (cambi di taper + cambi di materiale), a schermo e nel PDF
- **M3 sparito dalle "Density zones" del PDF**: il k-means partiva con i centri sui quantili; con
  M4 su più di metà linea due centri cadevano sullo stesso valore e 1.018 + 1.025 diventavano un
  "1.02" inesistente. Ora i centri iniziali sono distribuiti sull'intervallo dei valori. Lo stesso
  difetto c'era nel calcolo vero (`QuantizeCompensationToRealMaterials`): una linea con lungo
  running line poteva uscire con meno di 4 materiali
- aperto: `flyline pdf` su un file C stampa la tabella a righe da 1 cm (106 pagine) — la CLI non
  usa il raggruppamento per zona dell'app

**Decisione di Stefano (3/11): transizione di 30 cm fra un ugello e l'altro** (non "tratto minimo
di 30 cm"). Implementata nella compensazione fisica (`ApplyNozzleTransitions`,
`NozzleTransitionCm = 30`): rampa lineare di densità centrata sul cambio, al massimo metà di
ciascun tratto vicino; diametro invariato. Una densità "fra due ugelli e uguale a nessuno" è una
transizione (`ChartGeometry.TransitionTest`): per questo gli ugelli del C ora sono salvati a
precisione piena; i C vecchi (densità arrotondate) non hanno transizioni e restano come prima.
Prova con banco WPF sul V.2 a 0.55 ips: 6 transizioni da 30 cm, 13 righe in tabella, scarto
peggiore 0.065 in/s. Corretti strada facendo: la CLI per un file C sovrascriveva la densità con
quella della zona (appiattiva le rampe); la riga "Density zones" del PDF con 13 fasce mandava in
errore QuestPDF (ora va a capo).

**Decisione di Stefano (3/11): foglio di progetto con forma, ugello e colore separati, tutto in
inglese.** Mockup approvato, poi implementato (`ProductionSchedule`, `NozzlePattern`,
`ChartGeometry.DrawProductionStrips`): profilo nel solo colore vero; fasce TAPER / NOZZLE ·
DENSITY / COLOR sotto il grafico (schermo e PDF); confini taper continui, ugelli tratteggiati;
ugelli distinti da grigio + tratteggio fitto, mai dal colore; PDF con riepilogo, legenda, schede
ugello e due tabelle (TAPER, NOZZLES). **4 ugelli = 4 densità ⇒ colore unico**: gli ugelli del C
prendono tutti il colore di M1 dell'NC; Compensate avvisa se l'NC ha zone di solo colore.
Bug trovati strada facendo e corretti:
- il PDF C dell'app calcolava massa e testa dalle righe raggruppate (una riga attraversava più
  taper, tronco di cono fra i soli diametri estremi): Head/Total 825/825 gr invece di 682.5/925.3,
  testa 3965 cm invece di 1900. Ora dalle fette; righe a schermo spezzate anche a cambio taper e
  testa/running
- compensazioni "a due punti" (CLI, C caricati, righe raggruppate) estrapolavano il diametro di
  bordo come se i punti fossero centri di fetta: nel PDF NC della CLI Ø 1.58 a 325 cm invece di
  1.40, massa gonfiata. Ora diametri di bordo esatti
- legenda a schermo "Comp. 1.00 in/s" su un C caricato (velocità non salvata): ora "Compensated profile"
Nomi dei taper (Stefano: "i tratti non dovrebbero chiamarsi entrambi con lo stesso nome"): il nome
era legato all'X di partenza, quindi inserire un nodo lasciava buchi (S6, S9) e doppioni (due S10
nel Phantom: il cambio di pendenza a 1760 cm spariva dal C). Ora i nomi automatici `S{n}` sono
sempre rinumerati per posizione (`SegmentNaming`), i nomi scritti a mano restano; i file C non
vengono rinumerati. Phantom V.2: S1…S10, S8 1530–1760, S9 1760–1900.
Temperatura/acqua su un file C aperto: la tabella non cambiava (righe raggruppate costruite a
parte, mai ricostruite). Ora sì: test C 0.55 ips, prima riga 0.580 → 0.498 in/s a 5 °C.
PDF in cinese (richiesta di Stefano, solo il PDF): lingua scelta nel menu Tipo file del Salva
(English / 中文 / English + 中文), ricordata nelle impostazioni; CLI `--lang`. Testi in `SheetText`
(chiave = testo inglese, chiave mancante → inglese), font Microsoft YaHei di riserva. Traduzione
dei termini tecnici = prima stesura, da far rivedere al produttore.

### 28 ottobre 2026 — laser pulsato sulla RazorBoard SMD (master 1.0.1-alpha)

Laser + TSL1401 montati sulla RazorBoard SMD; sul modulo master c'era ancora il master del calibro.
Il modulo non si può tenere sulla scheda con l'USB collegato: **caricato fuori scheda** (COM5,
`arduino-cli upload`), poi rimesso sulla scheda. Prova tutta via WiFi con `/gauge/cmd?c=...` e
`/gauge` (JSON), IP **192.168.1.213**. EEPROM comune ai due firmware: PPC 30.21 e WiFi conservati.
JP2 su 3.3 V.

- **Niente saturazione con l'impulso corto.** Picco (mV) / pixel saturi su 16–125 al variare di
  `gauge_exp`: 2 µs 1345/0 · 4 µs 1368/0 · 8 µs 1813/0 · 16 µs 2981/8 · 30 µs 3155/88. 2 e 4 µs
  danno quasi lo stesso segnale: sotto ~4–5 µs l'impulso effettivo non si accorcia più (commutazione
  Q1 + accensione del diodo), non serve. Saturazione ADC a ~3155 mV. Il problema del banco `ccd_lcd`
  è risolto: R43 = 0 Ω va bene, **trimmer/ND16 non servono**.
- **Buio** (`gauge_dark`, 10 µs): 142 mV identico su tutti i 128 pixel = fondo scala dell'ADC
  dell'ESP32 (sotto ~140 mV non legge), cioè 0 V. I pixel 0–13 a 142 mV sono quindi gli stessi
  pixel morti del 25/10.
- **Riferimento** (`gauge_ref`, 10 µs): picco 1655 mV, accettato ma "uniformita 0% — bordi poco
  illuminati". Pixel 16–24 al buio, salita fra 28 e 40 (metà altezza ~px 32), poi luce fino al 127:
  il bordo sinistro del fascio cade dentro la finestra di misura, il destro fuori dal chip.
  **Fascio decentrato di ~4 mm verso i pixel alti** (come sul banco prima del ricentraggio):
  va ricentrato nella sede prima di buio/riferimento definitivi.
- Profilo in luce ancora "a buccia d'arancia" (±30% fra pixel vicini), come il 27/10.

- **Dopo un primo spostamento del laser** (10 µs, picco ~2050 mV, 0 saturi): luce da px 0 a ~103,
  salita lenta da sinistra (px 8 ≈ 770 mV, px 90 ≈ 1900) e **taglio netto a destra** (px 100 → 108:
  1420 → 480 mV, dal 113 buio). Il fascio è passato oltre: prima il bordo netto era a sinistra (px 33),
  ora a destra. Larghezza illuminata ~100 px ≈ 6.3 mm, **meno dei Ø13 attesi**. Il bordo netto segue il
  fascio: probabile **diaframma nel percorso** (vicino al laser/L1, ingrandito ×5.2 sul chip), non
  verificato.
- **"Rumore" del blu su /diag** (12 frame a 10 µs, pixel 4–105 illuminati): differenza fra pixel
  vicini 12.9% in media ma **ferma** fra un frame e l'altro (frange/speckle, come il 27/10). Nel tempo
  ogni pixel varia del 2.7%, ma quasi tutto è energia dell'impulso comune a tutti i pixel (2.6%);
  dopo la normalizzazione sull'energia, come fa il master, resta **0.16%**. Lo schema fisso lo toglie
  la divisione per il riferimento.
- **I pixel 0–13 rispondono alla luce** (px 0 208 mV, px 9 876 mV): non sono morti. Il 24–25/10 a 0
  fisso, probabilmente perché non illuminati; da ricontrollare prima di cambiare `G_PIX_FIRST`.

- **Sede laser instabile** (Stefano): i 3 grani M3 non tengono fermo il laser. Sezione in
  `immagini/sede_laser_sezione.png` (schema) e `immagini/sede_laser_pezzo_unico.png` (sezioni reali
  dell'STL del pezzo unico, quote verificate: Ø3 / Ø4.3 / Ø5 come nel CAD): solo 4 mm guidati nel perno Ø4.3 (0.15 mm per lato), 10 mm liberi
  nel Ø5 (0.5 mm per lato), grani a 11.5 mm dalla battuta con ~4 mm di filetto nella plastica.
  Inclinazione libera ~44 mrad ≈ ±3.5 mm sul chip. Rimedi: nastro/guaina sulla punta, guaina sotto i grani,
  allineare e incollare; per la ristampa sede più lunga e precisa con molla o O-ring.

**Prossimo passo:** ricentrare il fascio guardando `http://192.168.1.213/diag` (campana che copra
16–125 senza tratti piatti), esposizione ~10–14 µs per picco 1700–2300 mV, poi `gauge_dark` +
`gauge_ref` e prove di `PROCEDURA_PRIMO_AVVIO.md` dal punto 3.

### 27 ottobre 2026 — TSL1401 col laser acceso fisso attraverso L1–L2 (banco `ccd_lcd`)

Laser 650 nm 1 mW alimentato con 2 pile da 1.5 V (acceso fisso, non pulsato), fascio attraverso
L1 + L2, sensore sul kit WROVER con `ccd_lcd`. Misure lette da seriale (`w`) a integrazione fissa.

- **Luce ambiente da sola** (laser spento): risposta lineare ~0.5 LSB/µs al centro, profilo liscio,
  più scuro verso il pixel 14 (~1/3 del centro). Pixel 46, 75, 81 (forse 31) 7–10% sotto i vicini
  in tutti i frame: probabile polvere sulla finestra, **non verificato**.
- **Laser acceso: satura.** Senza filtri, alla posa minima di allora (200 µs richiesti, ~342 µs
  effettivi) i pixel 31–127 sono a 4095. Il fascio ha un bordo verso i pixel 31–40 (salita in
  ~10 px ≈ 0.6 mm) e prosegue oltre il pixel 127: o è **decentrato di ~4 mm** verso i pixel alti
  (fascio atteso Ø13–14 dopo l'espansione ×5.2), o qualcosa lo taglia. **Da verificare**; la
  collimazione non è giudicabile finché satura e non si vedono entrambi i bordi.
- Col fascio in luce piena il profilo è "a buccia d'arancia" (±30–40% fra pixel vicini) ma
  **identico fra un frame e l'altro**: frange/speckle del laser attraverso lenti e finestra, non
  rumore del sensore (con la sola luce ambiente il profilo è liscio). Una soglia sui bordi ne
  risentirebbe; l'algoritmo ad area del master lo media.
- **Sacchetto antistatico argentato** come attenuatore: 1 tentativo ~7–15× (ancora ~20 pixel saturi
  a 200 µs); al secondo il fascio passava in parte fuori dal film (luce ×8). Pellicola solare OD 5.6
  scartata (~10⁴ volte troppo scura); scelto un **ND16 Cokin P** (OD 1.2, da verificare a 650 nm:
  le resine economiche nel rosso attenuano meno del dichiarato).
- **`ccd_lcd`: minimo d'integrazione da 200 a 1 µs** (comando `t` ed esposizione auto) e stampa
  dell'integrazione effettiva in `?`. Minimo effettivo misurato **143 µs** (era ~342): sono i 110
  clock di svuotamento con `digitalWrite` (~1 µs l'uno) + 20 µs di trasferimento carica. Risposta
  lineare con intercetta ~0 fra 143 e 342 µs (px 14: 300 → 768). Ancora 92/110 pixel saturi.
  Con clock via registri si scenderebbe a ~35–45 µs (limite TSL1401 ≈ (n−18) clock a 8 MHz + 20 µs
  ≈ 34 µs), probabilmente non abbastanza da solo.
- **Conclusione:** col laser acceso fisso la saturazione non si toglie dal software. Il laser da
  1 mW **non** è da sostituire: nel master la posa è l'impulso di µs e si regola accorciandolo.
  Sul banco: ND16 (eventualmente + clock veloci) oppure pulsare il laser dal kit con un NPN come
  nel master.
- **Fascio ricentrato, sacchetto tolto** (Stefano scarta la soluzione del sacchetto): a 143 µs
  effettivi saturano 109/110 pixel, solo px 125–127 in scala (3228 → 2385, bordo destro del fascio).
  Il bordo sinistro di prima era quindi il fascio decentrato, non un taglio. Col fascio centrato i
  bordi del fascio escono dal chip: la prova successiva è l'ombra di un filo appoggiato sulla finestra.

**Deciso: il 28/10 si prova con la RazorBoard e il master**, che già pulsa il laser: Q1
(2N7000/2N7002) su GPIO25, JP2 per 3.3/5 V, R43 = 0 Ω pronta per limitare la corrente; firmware
`gCapture` accende il laser solo per `gExposureUs` (default 20 µs, 2–20000 con `gauge_exp`), cioè
7–70 volte meno luce dei 143 µs del banco `ccd_lcd`. Le opzioni qui sotto restano di riserva.

**Opzioni di riserva:** attenuare agendo sul laser.
- Il modulo ha **solo due fili**: non si vede se dentro c'è una resistenza o un driver a corrente
  costante (APC). I Ø4 mm da 1 mW economici di solito hanno solo la resistenza.
- **Trimmer 500 Ω–1 kΩ in serie**, partendo da 0 Ω, regolato mentre si legge il sensore (centro a
  2500–3500). Zona utile stimata 50–200 Ω con 3 V. Se la luce cala gradualmente → resistenza, ok; se
  resta uguale e poi si spegne di colpo → driver, il trimmer non serve. Limite: per ridurre di 10–30×
  il diodo lavora pochi decimi di mA sopra la soglia, quindi la potenza deriva con temperatura e
  tensione delle pile.
- In alternativa (più stabile, indipendente dal tipo di modulo): **laser pulsato dal kit** con NPN
  (2N2222/BC337 + 1 kΩ) su un GPIO libero, impulso di µs dentro l'integrazione, come il master.
  Sketch da scrivere; prima verificare quale GPIO è libero sul WROVER-KIT (GPIO25 è il MISO del display).
- Oppure ND16 Cokin P quando arriva.

### 26 ottobre 2026 — TSL1401 con mappa dei pixel sul display (ESP-WROVER-KIT)

Sketch nuovo **`ccd_lcd/`** per l'ESP-WROVER-KIT v4.1 (board Arduino "ESP32 Wrover Kit", PSRAM
abilitata): stessi pin del sensore di `ccd_test` e del master (SI 26, CLK 27, AO 34), che sul kit
sono liberi **solo senza fotocamera montata**. Sul display 320×240: testata con integrazione, fps,
min/max/media sui pixel 16–125 e ombra trovata (bordi interpolati, larghezza in px e mm); grafico a
aste (rosso = saturo, fondo scuro = pixel morti); striscia con la mappa del frame; cascata degli
ultimi 66 frame. BOOT congela l'immagine. Comandi seriali in testa allo sketch.

**Provato sull'hardware**, funziona:
- Il display del kit è un **ILI9341** che risponde **0** sia a RDDID (04) sia a ID4 (D3). Lo
  sketch quindi sceglie ILI9341 di ripiego e ST7789 solo se legge l'ID 85 85 52. Con ST7789 forzato
  rosso e blu escono scambiati.
- **Svuotamento del sensore con soli clock** (senza `analogRead`): pochi µs invece dei ~5.5 ms di un
  frame letto. L'integrazione minima scende da ~5.2 ms a ~0.2 ms. Con la luce della stanza la
  prima versione restava satura su tutti i 110 pixel anche al minimo; ora l'esposizione automatica si
  ferma a ~2 ms con i pixel tra 2750 e 3500.
- Pixel 0–13 a zero, come sul primo banco: è il sensore, non la scheda.
- Pixel 31 a ~2400 contro ~2800 dei vicini, in un frame sotto luce ambiente: forse polvere sulla
  finestra, **non verificato**.

**La larghezza dell'ombra in mm è molto approssimativa** (osservato da Stefano): senza laser non
misura il diametro. La luce della stanza è una sorgente estesa: penombra larga e ingrandimento che
dipendono dalla distanza del filo dal chip (errore di solito in eccesso). In più la soglia è a metà
fra min e max di tutto il profilo, che non è uniforme (~1400 → saturo), e la misura è su un solo frame.
Il conto di precisione del 25/10 vale col laser collimato, non qui. Migliorie possibili, **non fatte**:
soglia locale per ciascun bordo, media su N frame con deviazione standard, fattore di calibrazione
con un filo noto (come `gauge_cal`); sul banco filo appoggiato sulla finestra e sorgente piccola e
lontana.

Pratico: il kit è su **COM10** (FT2232: COM9 = JTAG, COM10 = UART). L'upload vuole **BOOT premuto**
(l'auto-reset non entra in download). Dopo l'upload non riparte da solo: serve un reset (EN, o RTS
da seriale). Aprire la porta seriale può resettare la scheda; le impostazioni del display sono in NVS
(namespace `ccdlcd`) e sopravvivono.

### 25 ottobre 2026 — LED del modulo Hiwonder: va coperto

Prova con `ccd_test`, modulo sotto una scatola (stanza esclusa), laser spento, media dei pixel 16–125
su 5 frame. Integrazione effettiva = `t` + ~5.5 ms di lettura.

| Integrazione effettiva | LED acceso | LED coperto con nastro |
| --- | --- | --- |
| ~5.7 ms | 0 | 0 |
| ~10.5 ms | 33 LSB | 0 |
| ~25.5 ms | 197 LSB (gradiente 174–212 lungo il chip) | 0 |

- Il LED vale circa **11 LSB/ms (~9 mV/ms)**. Lo 0 a 5.7 ms non vuol dire assenza di luce: la retta
  passa per lo zero a ~85 LSB (~70 mV), cioè la **zona morta dell'ADC** dell'ESP32 sotto ~70 mV.
- Nel master la luce continua si integra per tutta la lettura (~11 ms con 2 letture/pixel), contro un
  impulso laser di µs: il LED aggiunge ~100 mV, circa il **5% del picco** di riferimento (1700–2300 mV).
- Se costante lo toglie il frame di buio, ma consuma scala dell'ADC e, se varia (temperatura,
  alimentazione), entra nella misura: un 2% di variazione del LED vale ~2 µm sul diametro, più l'effetto
  del gradiente. Il buio della stanza col LED coperto è sotto la soglia dell'ADC anche a 25 ms.
- **Decisione: coprire il LED** (nastro nero o vernice) oppure dissaldarlo con la sua resistenza, come
  già previsto. Nella torre chiusa sarebbe l'unica luce parassita.

### 25 ottobre 2026 — precisione teorica del laser e misura della densità

**Precisione attesa (stima teorica, da confermare al banco):** ripetibilità **1–3 µm**, accuratezza
**±3–5 µm** dopo la calibrazione con le spine. Il diametro è l'area dell'ombra, quindi la risoluzione
non è limitata dal pixel (63.5 µm) ma dal rumore. Diffrazione: a 2.5 mm dal chip le frange sono
larghe √(λ·z) ≈ 40 µm, la finestra con 8 pixel di margine (~12 volte) le conteggia quasi tutte.

| Sorgente (Ø 2 mm, finestra ~48 px) | Stima | Tipo |
| --- | --- | --- |
| Rumore ADC (~8 mV su ~2000, 2 letture/px, 8 frame) | ~0.5 µm | casuale |
| Stima energia `k` (~60 px fuori ombra) | < 0.1 µm | casuale |
| Non linearità ADC sui pixel di bordo | ~3 µm | sistematico → offset della calibrazione |
| **Frange d'interferenza che si spostano (temperatura → λ del diodo)** | **2–5 µm** | **deriva: il limite vero** |
| Altezza linea ±0.1 mm con 5 µm/mm di collimazione residua | ~0.5 µm | casuale |
| Linea inclinata 2° sulla fila di pixel | ~1 µm | sistematico |
| Spine di calibrazione | ±1–2 µm | sistematico |

- Controllo della deriva: indice **`flat`** in `/diag` (residuo RMS fuori ombra). Sotto ~1% → deriva
  di pochi µm; se cresce, rifare `gauge_ref`. Far scaldare il laser qualche minuto prima di calibrare.
- Esclusi dal bilancio: ovalità (un solo asse), pixel morti (nessun effetto, vedi sotto).
- Rispetto al calibro (ripetibilità ~50 µm + offset da schiacciamento ~0.05–0.06 mm): 10–20 volte meglio.
- **Tempi di misura da ricontrollare:** con `G_OVERSAMPLE` = 2 e ~43 µs per lettura ADC un frame dura
  ~11 ms, quindi 8 frame ≈ 90 ms per misura e la mediana di 7 ≈ 0.6 s, non i ~35 ms / 0.25 s della
  tabella in "Sviluppi futuri". A 2 cm/s ogni punto mediarebbe ~1.3 cm di linea: misurare il tempo
  reale al primo avvio (`gauge_stat`) e, se serve, scendere a 1 lettura/pixel o meno frame.

**Densità da scan + pesata** (l'app ha già "From Weight", `WeightToDensityDialog`):
ρ = m / Σ V_slice, con V = π/4 · d² · 1 cm. L'errore sul volume è il **doppio** di quello sul
diametro (δρ/ρ ≈ 2·δd/d); peso e lunghezza contano poco (bilancia 0.01 g su 10–20 g ≈ 0.1%,
encoder < 0.5%). Il rumore casuale si media sulle slice, l'offset sistematico no.

| Errore sistematico su Ø | Punta Ø 1.0 | Ventre Ø 2.0 |
| --- | --- | --- |
| Calibro, ~0.05 mm | ~10% | ~5% |
| Laser ±0.01 mm | 2% | 1% |
| Laser ±0.005 mm | 1% | 0.5% |

Floating/neutra differiscono del 5–10%: col calibro non si distinguono, col laser sì.
Limiti che restano: ovalità (sezione non circolare, un solo asse misurato), core incluso (per il
coating: ρ = (m − m_core)/(V − V_core)), una pesata = una sola densità media (le zone richiedono tagli).

**Riferimento indipendente: pesata idrostatica (Archimede)**, ρ = m_aria / (m_aria − m_liquido) · ρ_liquido.
Problema riscontrato: bolle d'aria tra le spire a contatto. Ordine di grandezza: testa 10 m Ø 1.2 ≈ 11 cm³,
l'1% sono 0.11 cm³ d'aria (una bolla Ø ~6 mm o decine di millimetriche). Metodo consigliato:
- **spezzoni dritti** da 20–30 cm appesi a un gancio sottile (niente spire a contatto), oppure telaio
  aperto con spire distanziate (tarato a parte in aria e immerso);
- **etanolo/isopropanolo** invece dell'acqua: bagna meglio (niente bolle) e con ρ ≈ 0.79 fa affondare
  anche le floating senza zavorra. ρ_liquido varia ~−0.1%/°C e con l'umidità: misurarla a ogni sessione
  con un corpo di riferimento (cilindro acciaio/vetro pesato in aria e immerso). Immersione di pochi
  minuti (il PVC plastificato non va lasciato a bagno);
- immersione lenta e inclinata, picchiettare, ripetere finché 3 letture sono stabili (le bolle fanno
  salire le letture successive).
Uso previsto: una volta su uno spezzone già scansionato → errore reale del gauge (e ovalità, se il
volume Archimede è sistematicamente minore di quello dello scan). Se concordano entro 1–2%, da lì in
poi basta scan + pesata.

### 25 ottobre 2026 — pixel 0–13 del TSL1401: morti

Ripresa dai passi del 24/10, con l'ESP32 di prova su COM8 letto direttamente dal PC.
`ccd_test` ha tre comandi nuovi: `z` (primi 24 pixel + zeri in testa), `o <us>` (attesa dopo SI),
`p <us>` (attesa per pixel). Per caricare serve il tasto **BOOT**: il reset automatico non entra in
download mode.

- **Non è un problema di tempi.** Da 0.2 a 20 ms di integrazione, con attesa dopo SI 0–3 ms e
  1–100 µs per pixel (frame da 5.5 a 18 ms), i pixel a zero sono sempre **esattamente 0–13**.
- **Non è una copertura.** Il bordo è netto, senza penombra: pixel 13 = 0 col pixel 14 a 4095. Col
  laser nudo puntato a mano sul chip (circa 25 s, spazzando anche l'estremità 0–13) i pixel 14–127
  sono quasi sempre saturi per la luce diffusa nel package, e i 0–13 non escono mai da 0. Una
  copertura esterna lascerebbe passare almeno la luce diffusa.
- **Conclusione: pixel 0–13 morti** (danno sul chip a quell'estremità o difetto di fabbrica; le
  connessioni invertite non spiegano un blocco di pixel contigui). Restano 114 pixel ≈ 7.2 mm,
  sufficienti fino a 3 mm. Un TSL1401 di scorta conviene ordinarlo comunque.
- Il laser nudo satura tutto il sensore già alla posa minima di `ccd_test` (~5 ms, lettura lenta):
  normale, nel master la posa è un impulso di µs.
- **Master laser 1.0.1-alpha:** `G_PIX_FIRST` = 16 / `G_PIX_LAST` = 125 (pixel usati, inclusi).
  Prima i pixel morti venivano forzati a 1.0 ed entravano nella stima dell'energia `k` e
  nell'uniformità, falsando il diametro; ora ricerca dell'ombra, `k`, uniformità, picco e controllo
  "ombra al bordo" usano solo la zona utile; `center` resta riferito al centro fisico del chip.
  Margine: l'ombra sta sempre entro 1.5 mm dal centro della gola J (larga 3.0) + 0.51 mm di frange;
  verso il lato morto restano 3.02 mm → la gola tollera ~1.0 mm di disallineamento da quel lato
  (1.9 mm dall'altro). Lato fisico del pixel 0 ancora da individuare (segno di `center` in `/diag`).
  Con un sensore sano rimettere `G_PIX_FIRST` = 2. Compilato (82%), non provato sul banco.
  Il simulatore `strumenti/firmware_sim/gauge_v06.inc` ha una sua copia dell'algoritmo, non aggiornata.

### 24 ottobre 2026 — prima prova del sensore CCD (senza laser)

In attesa della ristampa MJF, il modulo **Hiwonder TSL1401** è stato collegato a un **ESP32 di
ricambio** (DevKit V1, identico agli altri) con lo sketch nuovo **`ccd_test/`**: stessi pin del
master (VCC 3V3, SI 26, CLK 27, AO 34; laser non collegato), integrazione regolabile in ms
(`t <us>`), profilo ASCII continuo (`g`), dump raw (`w`), test di linearità (`a`). Il
`gauge_esp32` non serviva: senza laser integra solo ~1.5 ms, troppo poco con luce ambiente.

Risultati:
- **Il sensore funziona.** I pixel **14–127** rispondono alla luce: buio con la mano, ~2400 LSB
  uniformi sotto la torcia del telefono, transizioni morbide e coerenti spostando la luce.
- Luce della stanza a 5 ms: **satura** (4095) su parte del sensore → con la luce ambiente usare
  `t 1000` o meno.
- **Lettura lenta: ~43 µs per pixel** (analogRead del core 3.3.12; dedotto dal primo output, dove
  il valore errato −774 µs era proprio il tempo di 18 letture). Un frame intero richiede ~5.5 ms, e
  la lettura stessa aggiunge ~4.7 ms di integrazione: l'integrazione effettiva di 5728 µs letta
  dopo la correzione è compatibile con `t 1000` + 4.7 ms. **Conta per il master 1.0.0**: con
  laser pulsato la luce ambiente si integra anche durante la lettura, e 8 frame per misura sono
  ~45 ms, non i ~35 ms stimati. Da verificare: è il valore stampato con `t` noto, oppure misurare
  con `t 200`.
- **Punto aperto: i pixel 0–13 leggono 0 fisso, anche con la torcia puntata sopra** (~0.9 mm a
  un'estremità). Lo 0 è il valore del buio pieno, e il passaggio a valore pieno è netto: ipotesi
  principale **copertura fisica della finestrella** (residuo del supporto dell'obiettivo rimosso,
  colla, bordo di plastica), non un difetto di lettura. Non ancora verificato.
- Restano comunque 114 pixel ≈ 7.2 mm di campo, sufficienti per un cavo da 3 mm, ma l'ombra non
  sarebbe più centrata sul fascio.

**Si riprende da qui:**
1. Guardare il chip con lente / macro del telefono sull'estremità dei pixel 0–13: finestrella
   trasparente per tutti gli ~8 mm?
2. Con `g` attivo far passare lentamente l'ombra di una matita verso quell'estremità: se sparisce
   di colpo entrando nella zona → copertura netta.
3. `w` e leggere i primi 20 valori: salto 0 → pieno in un pixel = bordo dell'ostacolo appoggiato
   sul chip; salita graduale = ombra di un bordo più alto (supporto).
4. Lanciare `a` (linearità) con luce costante e annotare l'esito; non è ancora stato fatto.

Corretti nello sketch durante la prova: esecuzione dei comandi anche con il Serial Monitor su
"No Line Ending" (dopo 100 ms di silenzio), e calcolo del tempo d'integrazione effettivo (veniva
negativo → 4294966522 µs).

### 20 ottobre 2026 — firmware diagnostico

- **UART master↔slave: funziona, causa non accertata.** Continuità R10/R11 tra i fori 6/7 degli
  zoccoli corretta (≈ 470 Ω). Ripartita dopo spegnimento e manipolazione dei moduli; il 21/10 si è
  fermata di nuovo nella notte senza che nessuno toccasse nulla ("Motor offline") ed è ripartita
  dopo un nuovo spegnimento. Ipotesi: contatto intermittente (saldature J7 da rifare) oppure blocco
  firmware dopo ore. Al prossimo blocco, senza toccare: leggere `/motor_diag` e `/diag`, poi EN solo
  sullo slave, poi solo sul master; J7 solo se nessun reset basta.

- **UART master→slave non funzionante: il modulo slave è sano.** Slave fuori dalla RazorBoard,
  alimentato da USB: GPIO16 a riposo ≈ 3 V (pull-up, nessun corto). Loopback con ponticello
  GPIO17→GPIO16 e reset (lo slave rimanda a sé stesso il proprio `STATUS`): `/diag` riporta
  `rxBytes` 99965, `rxLines` 5900 → RX2 e TX2 del modulo funzionano.
  Stesso loopback sul master fuori scheda (si interroga da solo con `STATUS?` ogni 2 s):
  `/motor_diag` riporta `txLines` 84, `rxLines` 84, `rxBytes` 672 (= 84 × `STATUS?\n`) → anche
  il master è sano. **Entrambi i moduli funzionano: il guasto è sulla RazorBoard** — R10/R11,
  piste UART, saldature dei fori 6/7 degli zoccoli master e slave.

- **Slave 0.6.7**: `/rx_test` disabilita i pulsanti fino al riavvio, evitando l'attivazione
  intermittente di FAST_O quando GPIO34 è flottante fuori dalla RazorBoard.
  Build timestamp: `2026-10-20 22:10:02 +02:00`.
- **Slave 0.6.6**: `/rx_test` ora arresta lo stepper prima della lettura, evitando il rifiuto
  dovuto a stati transitori dei pulsanti. Build timestamp: `2026-10-20 22:09:07 +02:00`.
- **Slave 0.6.5**: aggiunto `/rx_test`, che verifica RX2/GPIO16 con pull-up interno isolando
  temporaneamente la UART. Build timestamp: `2026-10-20 21:41:38 +02:00`.
- Corretto l'armamento del watchdog encoder: ora parte con un comando di movimento, non dopo
  inattività a motore fermo. Aggiunti contatori diagnostici WebSocket/UART consultabili da
  `/motor_diag`. Build timestamp: `2026-10-20 19:40:43 +02:00`.
- **Master 0.4.25-RB2 e slave 0.6.4**: diagnostica UART lato slave e pagina Wi-Fi `/diag`;
  IP dello slave esposto in `/motor_diag`. Rimosso il test LED GPIO2, non presente sul modulo.
  Build timestamp: `2026-10-20 20:13:29 +02:00`.

### 19 ottobre 2026 — dal lato software

- **Firmware e software sono riuniti in questo repository.** Le sorgenti canoniche sono
  `master/` (0.4.25-RB2, attivo), `slave/` (0.6.7, attivo),
  `master_razorgauge/` (1.0.0-alpha, preliminare) e `gauge_esp32*/` (banco). Indice in
  `FIRMWARE.md`.
- **Il master laser è stato rinumerato 0.6.0 → `1.0.0-alpha`**: il laser è un ramo diverso, non un
  passo avanti sulla linea col calibro. 0.x = era calibro, 1.x = era laser.
- **Tutti gli sketch compilano davvero** con l'`arduino-cli` dell'IDE (core esp32 3.3.8). Prima
  c'era solo un controllo di sintassi con g++ simulato.
- **PPC encoder misurato e verificato** su linea graduata al metro: attivo 30.2100, corretto
  **30.1837** (errore di scala 0.087%). Conferma sperimentale che il contatto tangente non richiede
  correzione in base al diametro.
- **Questa cartella è ora un repo git** (sorgenti: SCAD, KiCad, script, documenti; fuori mesh,
  render, PDF, DXF e le `.history` di VS Code, che contengono repo annidati).
- Aggiornati qui: i riferimenti di versione del firmware, la nota "mai compilato con il core reale",
  e due punti aperti che nel frattempo erano stati chiusi.

## In una riga
Misuratore ottico a ombra per il diametro delle code di topo (0.5–3 mm, tipico ~2 mm), che sostituisce il calibro centesimale nel sistema esistente (master ESP32 + encoder + slave motore passo-passo + app WPF via WebSocket). Precisione attesa ±3–5 µm dopo calibrazione.

## Decisioni prese (non rimettere in discussione senza motivo)
| Tema | Decisione |
| --- | --- |
| Orientamento | Torre verticale: laser in alto, sensore in basso (chip verso l'alto), cavo orizzontale |
| Fissaggio | Piano verticale dietro la torre, faccia d'appoggio a 35.4 mm dall'asse del fascio; 4 viti M4 a ±21 mm, Z = 36 e 86.2 mm dalla faccia del chip (v2; v1: 36 e 126.2) |
| Ottica | Laser 650 nm 1 mW Ø4×14 (1.2 mrad) · L1 biconcava F12F-19.3 (Ø12.47 × 3.11 mm) · L2 plano-convessa f100 (Ø19.95, bordo 2.35, faccia piana in alto — v2) · distanza L1–L2 = 80.7 mm · espansione ×5.2 |
| Quote Z (dalla faccia del chip) | laser 120.2 · L1 105.2 · L2 24.5 (carrello −5/+6) · appoggio cavo 2.5 · chip 0 |
| Cavo | Max 3 mm; tasca guida a J larga 3.5 mm |
| Sensore | Hiwonder CCD TSL1401 V1.0: obiettivo+supporto rimossi, connettore XH spostato sul retro (fatto), LED da togliere/coprire |
| Algoritmo | Diametro = AREA dell'ombra (non soglia) + ri-normalizzazione per frame sull'energia dell'impulso; laser pulsato = tempo di posa |
| Stampa | HP MJF PA12; versione alleggerita 67.5 cm³ totali (torre 58.2, coperchio 7.0, carrello 2.3) |
| Nome | RazorGauge, inciso sul coperchio |
| Controller | ESP32 **classico** (WROOM/DevKit), NON S3. Il master attuale verrà sostituito da un ESP32 identico nuovo |
| Encoder | Contatto tangente con rullo di contrasto → nessuna correzione della lunghezza in base al diametro |
| **Lastre CNC già ordinate** | Le lastre in alluminio (piastra verticale, mensola, base, piastrina IEC) e la ruota encoder sono **fisse**: ogni modifica agli STL stampati deve adattarsi a loro. **Dopo OGNI modifica degli STL** rilanciare `strumenti/verifica_piastre_cnc.py` (legge gli STEP in `piastra_alluminio/cnc`): impronta del pezzo unico dentro la piastra, 8 viti M3×12 allineate ai fori filettati con 7.2 mm di PA12 (4.8 in presa), foro distanziale RazorBoard P12 coperto a filo, aperture A1/A3, nessuna compenetrazione piastra–assieme, encoder nel foro Ø42, ruota CNC reale (mozzo Ø18 + battistrada) con gioco ≥ 0.5 mm. Regola chiesta da Stefano il 30/10/2026. |
| **Montabilità** | Dopo ogni modifica controllare anche che **ogni pezzo si possa montare** nell'ordine reale (non solo che non compenetri da montato): percorsi di inserimento, accesso di viti e chiavi. Sezione M di `verifica_finale_profiler.py`. Regola chiesta da Stefano il 30/10/2026. |
| Calibro centesimale | Tenuto SOLO per il collaudo del laser, poi rimosso. Rullino a cuscinetto con molla verticale dall'alto contro appoggio fisso; legge ~7–8% in meno del reale (deformazione PVC). Niente ovalità, niente secondo RazorGauge; la RazorBoard v0.1 resta senza ingresso calibro |

## Pezzi stampati (arrivati 7/10/2026) — problemi trovati
- **Sede laser senza battuta (errore di progetto, corretto):** nel file SCAD il foro libero Ø9 di L1 era alto 40 mm e arrivava a Z 125.2, asportando la battuta Ø3 e il perno Ø4.3 della sede laser. Nella torre stampata il laser non ha appoggio sotto.
  - Riparazione senza ristampare la torre: inserto `stl/RazorGauge_laser_insert.stl` (Ø8.7 × 7.5 mm, sorgente `cad/RazorGauge_laser_insert.scad`), da infilare DA SOTTO nel foro Ø9 (coperchio tolto, dal canale tra il blocco L1 e il solaio) fino allo scalino del Ø5, e incollare. Ricrea battuta Ø3 + perno Ø4.3. Vedi `immagini/sede_laser_riparazione.png`.
  - `cad/RazorGauge.scad` corretto (parametro `clear_h` in `lens_seat`) e `stl/RazorGauge_tower.stl` rigenerato (58.6 cm³): le prossime stampe hanno la sede giusta.
- **L2 sbagliata:** la lente Ø12.7 disponibile ha f = 20 mm (inutilizzabile: ingrandimento 1.04). La f = 100 disponibile è Ø20 e non entra nel canale 18 × 18. Opzioni: comprare PCX Ø12.7 f = 100 (es. Thorlabs LA1207; torre invariata; il carrello accetta f ≈ 94–105 mm) oppure ridisegnare torre + carrello per la Ø20 (servono spessore al bordo e al centro). **Deciso 7/10/2026: torre v2 per la lente Ø20 (vedi sotto).**

## Torre v2 (7/10/2026) — da stampare
- L2 = PCX **Ø20 f=100**, misurata Ø19.95, bordo 2.35 mm (centro ≈ 3.3): canale interno 24 × 24 (v1: 18 × 18), carrello 23.6 × 23.6 × 12, sede lente Ø20.25 × 3.2 con foro libero Ø14; la faccia curva (in basso) appoggia sul bordo del foro, faccia piana in alto. Vite di blocco del carrello spostata 3.5 mm sopra la sede (asola nella torre spostata di conseguenza).
- Sede laser corretta (battuta Ø3 + perno Ø4.3 + Ø5).
- Fascia di fissaggio superiore abbassata di 40 mm: fori M4 a Z 36 e **Z 86.2** (era 126.2), sempre a ±21 mm; interasse verticale 50.2 mm. Piano sempre a 35.4 mm dall'asse.
- Coperchio: costola più profonda nella zona di L2 (trattiene la lente Ø20 con 0.3 mm di gioco).
- Volumi: torre 68.1 cm³, coperchio 8.3, carrello 3.9 (totale 80.3). Verificato al modello: carrello e lente nelle 3 posizioni (−5/0/+6) senza interferenze con torre e coperchio.
- File: `stl/` (v2), `cad/RazorGauge.scad` (v2), `dxf/` rigenerati, `immagini/preview_v2*.png`. La v1 stampata e l'inserto di riparazione sono in `stl/v1_stampata/` e `cad/RazorGauge_v1.scad`.

## Integrazione nel FlylineProfiler V3 (8/10/2026) — pezzo unico piastra + torre
Cartella `integrazione_profiler/`. Sostituisce torre separata e comparatore: piastra del profiler e torre RazorGauge stampate in **un unico pezzo** (MJF).
- Vincoli: piano di scorrimento del cavo invariato (sopra la ruota encoder, premuto dal rullo superiore), fondo cavo Y 66.91 (coordinate STL originale); asse cavo a **19.2 mm** dalla faccia anteriore della piastra; supporto encoder invariato.
- Chip TSL1401 2.5 mm sotto il cavo; scheda Hiwonder com'è, lato corto (8.5 mm dal chip) verso la ruota, connettore verso il rullo.
- Punto di misura a Z 21.0 (8.55 mm dalla vecchia sede del comparatore verso il rullo) per non toccare la ruota (Ø63.7, circonferenza 200 mm): gioco scheda-ruota 0.9 mm, scheda-rullo 1.2 mm. *(Superato: dopo lo spostamento a Z 21.55 il gioco scheda-ruota è 0.6 mm, vedi sotto.)*
- Rullo inferiore (cuscinetti 625 Ø16), suo braccio e supporto dello spintore spostati di **13 mm** verso l'esterno; piastra allargata di 13 mm su quel lato (Z −9.4). Appoggio centrale con la vecchia sede rimosso.
- Torre = colonna v2 (L2 Ø19.95, sede laser corretta) fusa alla piastra; coperchio con viti a 40/75/133 mm dal chip; vite carrello a X −6 (lontana dal perno dello spintore).
- **Gioco scheda sensore ↔ ruota encoder troppo stretto (28/10/2026, segnalato dall'utente: sembra toccare)**: al modello il punto più vicino è lo spigolo della PCB Hiwonder sul lato corto verso la ruota, faccia posteriore (Y 60.91, Z 30.05): **0.6 mm** con ruota Ø63.66, 0.33 mm con Ø64.2 (massimo tollerato). La slitta è a 1.0 mm. Rimedio provvisorio sul pezzo stampato attuale: smusso a lima 45° × 1 mm su quello spigolo → 1.2 mm. **Superato nel pezzo da ristampare** dalla scheda propria col lato ruota corto (gioco 2.7 mm, vedi sotto).
- **Mensola piena + slitta v2 per la scheda TSL1401CL propria (28/10/2026, pezzo unico NON ancora ristampato)**: l'utente segnala la slitta flessibile *compreso il supporto*: la colonnina della vite era retta solo da una trave 2.5 × 5 mm lunga ~28 mm (stima ~6 N/mm). Sostituite sede + trave + colonnina con una **mensola piena fusa con la piastra** (X 7.22 → 41.5, Z 3 → 30, Y 47 → 58.11; scarico radiale 1.5 mm per la ruota nel tratto X 12–34, anche per la ruota originale 5 mm avanti). Rigidezza stimata ~40 volte maggiore. **Slitta v2** 3.5 mm appoggiata a piano sulla mensola (Y 58.11 = riferimento di quota), linguetta posteriore 2 × 12 nella piastra, **2 viti M3 × 12 verticali dall'alto** a X 38.2 (Z 24.05 e 6.05), autofilettanti 10 mm nella mensola. Il foro di fissaggio Y 52 / Z 18.67 resta raggiungibile da un canale Ø6.5 aperto verso la ruota (serve un cacciavite lungo ~35 mm). Scheda v2: 24 × 18, chip TSL1401CL al centro (datasheet: 9.4 × 3.0 × 1.2, pixel 0.22 sotto la faccia, linea di pixel 0.305 fuori dal centro verso i pin 5–8), 3 fori M2 autofilettanti (posizioni da confermare), connettore 6 poli a ingresso laterale sul bordo anteriore; cavo giù davanti alla mensola, sotto di essa, fino alla tacca della piastra. Chip alla stessa quota (2.5 mm sotto il fondo della coda di topo) e sullo stesso asse. **Gioco scheda ↔ ruota 2.7 mm** (era 0.6), slitta 1.6, mensola 1.5; rullo inferiore ≥ 1.5. Verifica completa (`strumenti/verifica_finale_profiler.py`): nessuna interferenza, estrazione della slitta libera per 45 mm, viti raggiungibili, fascio e forcelle liberi; (gli avvisi sulla linea Ø2/Ø3 a Z 78–83 sono stati risolti il 31/10 allargando il foro di uscita). Slitta 2.57 cm³. **La scheda Hiwonder non si monta sulla slitta v2.** Sorgenti: `cad/FlylineProfiler_RazorGauge.scad` (moduli `pedestal`, `sensor_tray`, `sensor_pcb`), `strumenti/build_profiler.py`. Immagine `integrazione_profiler/mensola_slitta_prima_dopo.png`.
- **Sede laser v3 per Picotronic LFD650-1-12(9x20) (29/10/2026) — SUPERATA il 31/10/2026 dalla sede precisa (vedi sotto): niente cono, grani né O-ring**: la sede Ø4 stampata non dava una direzione certa e stabile (laser che balla nel perno Ø4.3, grani M3 autofilettanti nel PA12 che si spingono a vicenda, 1/8 di giro = 0.3° = 0.8 mm sul chip). Calcolo ABCD: **1° di inclinazione del laser = ~2.8 mm sul chip** (il decentramento di ~4 mm del 27/10 = ~1.4°); per ±0.5 mm serve ±0.2°. Scelta utente: soluzione definitiva, laser **annegato in epossidica** una volta allineato; solo MJF + minuteria. Laser: Picotronic **LFD650-1-12(9x20)** (Order 70103984, datasheet REV 22 in `integrazione_profiler/LFD650-1-12_9x20_datasheet.pdf`): 650 nm classe 2, 0.5–1 mW, ottone Ø9 × 20, fronte piano con foro Ø6, apertura 3 mm, 3–12 V / 25 mA, fascio ~3 mm (ellittico con 3 lobi nelle immagini del produttore), divergenza 1 mrad; **involucro a potenziale VDD (+)**, filo rosso +, nero GND. Sede (`laser_block` / `laser_cuts` / `laser_cap` in `cad/RazorGauge.scad`): **appoggio a cono 90°** sul bordo anteriore Ø9 (punto di rotazione all'uscita del fascio, Z_LF = Z_L1 + 9 = 114.2: laser abbassato di 6 mm, Z_TOP invariato), foro Ø11 (inclinazione max ±2.9°), **2 grani M3 × 8 in nylon a 90°** a 14 mm dalla faccia in **inserti a caldo M3** (foro Ø4 × 6): frontale dal foro del coperchio, laterale dal fianco lato rullo (grani in nylon perché l'involucro è a +3.3 V: un attrezzo a massa sul grano cortocircuiterebbe i 3.3 V del master); **O-ring 8 × 1.5** sul corpo a 8 mm dalla faccia come ritorno; **tappo** (2 M3 in inserti) che preme il laser sul cono con un O-ring 6 × 1.5, con foro fili e 2 fori Ø1.6 per colare la resina sopra l'O-ring. Foro del carrello L2 da Ø14 a **Ø17** (fascio ~15.6 mm). JP2 su 3.3 V. Firmware: nessuna modifica necessaria (`k` per misura assorbe la potenza media); tempo di accensione da verificare con impulsi 5–100 µs. **Allineamento guidato**: modulo `master_razorgauge/gauge_align.inc` (istruzioni in `master_razorgauge/ALLINEAMENTO_LASER.md`), pagina `http://<ip>/align` con istruzioni esplicite (quale grano, verso, ottavi o sedicesimi di giro; ricerca dei due punti all'80% per la direzione di traverso; controllo di stabilità prima della resina). **Da includere nello sketch (3 righe)**: controllato (sintassi) sulla 0.6.0 e sulla 1.0.1-alpha, logica della pagina provata in simulazione. Verifica del modello (`integrazione_profiler/verifica_sede_laser_29-10.txt`): nessuna interferenza (20 parti), fascio Ø16 libero da chip a L2 e cono fino a L1, carrello libero. Pezzo unico 118.4 cm³ (mensola + sede laser), coperchio 8.19, carrello 3.24, tappo laser 0.69 (nuovo), kit 138.7 cm³. Immagine `integrazione_profiler/sede_laser_v3.png`.
- **Fondo delle gole delle guide a J troppo sottile (30/10/2026, segnalato da Stefano; pezzo unico NON ancora ristampato)**: errore di modellazione in `build_profiler.py`: l'invito svasato alle due facce era un unico inviluppo convesso tra le facce, quindi la gola risultava allargata di 0.7 mm su tutta la lunghezza e il fondo era sceso a **0.81 mm**; inoltre il fondo tondo R1.5 non c'era (fondo piano). Correzione: invito solo negli ultimi 1.5 mm di ogni faccia e mai sotto il fondo della gola; fondo davvero tondo R1.5 (la Ø3 ci sta, fondo 0.3 sotto la linea come prima); **fondo ispessito a 3.1 mm** (sotto fino a Y 63.5) dove sotto non c'è niente: guida lato rullo Z 2.1–9.0 (fuori dalla scheda e dalla sua corsa di estrazione), guida lato ruota Z 30–32.7, poi segue la ruota con 1.5 mm di gioco radiale fino a 1.5 mm di fondo verso Z 36. Sopra la scheda (Z 9–13) il fondo resta 1.5 mm (sotto ci sono i componenti 0603 a ~1 mm). Verifica completa ripetuta: nessuna interferenza, estrazione slitta libera, fascio libero. Pezzo unico 118.8 cm³, kit 139.2 cm³. Immagine `integrazione_profiler/guide_J_fondo_prima_dopo.png`.
- **Controllo contro le lastre CNC (30/10/2026)**: nuovo `strumenti/verifica_piastre_cnc.py`, eseguito sul pezzo unico con il fondo delle guide J ispessito: **tutto OK** (`integrazione_profiler/verifica_piastre_cnc_30-10.txt`). Note: il gioco minimo con la ruota CNC è 0.78 mm, sull'estremità lato ruota della guida J (Z 37); era già così prima di questa modifica. Le 4 tasche cieche dal retro (Z −10.3 / 53.4, Y 129 / 173.5, profonde 5.6) vengono dal pezzo originale e non toccano i fori della piastra.
- **Ruote encoder intercambiabili + ruota montabile (30/10/2026, richiesta di Stefano; pezzo unico NON ancora ristampato)**:
  - **Fondo della zona encoder riportato a X 0–3 come nel FlylineProfiler originale** (prima X 4.22–7.22 con sede Ø53 sul retro): l'encoder appoggia sul retro del pezzo (X 0), il corpo Ø38.2 × 34.3 entra nel foro Ø42 della piastra in alluminio (gioco 1.9 radiale; dietro non c'è niente nel raggio di 1 mm + 10 mm per il cavo). Davanti c'è una **tasca Ø38 (era Ø40, vedi 'Difetti di mesh') da X 7.22 a X 3** per le teste delle 3 viti M3×6 dell'encoder (viti invariate: 3 mm di fondo + 3 nell'encoder) e per il mozzo Ø29 della ruota originale. Fori Ø22, 6 × Ø3.3 e finestre ad arco invariati.
  - **Vanno bene tutte e due le ruote sullo stesso albero**: **originale** (`Stl_esterrni/Decoder+Ruota.stl`: disco Ø63.8 × 10, mozzo Ø29 × 10, battuta Ø44) montata come nell'originale, mozzo a 1.6 mm dal codolo → cerchio X 17.84–27.84 (0.6 mm dalla mezzeria, come nel FlylineProfiler); **CNC** `RG_ruota_encoder` → cerchio X 17.22–27.22 con la stessa regola del disegno: **10.0 mm dalla faccia anteriore del pezzo (X 7.22) alla faccia posteriore del cerchio**; il mozzo resta a 5.2 mm dal codolo, l'albero entra nel foro per 7.8 mm (prima 11.8) e i grani (X 13.83) sono sull'albero.
  - **Errore trovato (segnalato da Stefano): con la mensola del 28/10 la ruota non si poteva montare** — si infila in asse dal davanti, ma la parte anteriore della mensola (X 34–41.5, Z 20–30) e la vite della slitta a Z 24.05 erano sul suo percorso. Correzioni: scarico ruota (r 33.3) **passante fino al fronte della mensola** (`WHEEL_CUT_X` 12…45); **vite della slitta lato ruota spostata a Z 12.55** (`TR_SCREWS` [15.9, 9.0]): fuori dalla ruota e dal canale Ø6.5 del cacciavite (parete 1.6), fuori dalla proiezione del coperchio (accesso dall'alto); è una **M3×12 a testa svasata ISO 10642** a filo della slitta, perché sopra passa la spina del connettore (staccare la spina per svitarla). L'altra vite (Z 6.05, testa cilindrica) invariata. Slitta allungata di 0.5 mm a filo della mensola (2.60 cm³).
  - **Nuovi controlli di montabilità** in `strumenti/verifica_finale_profiler.py` (sezioni D3 e M, da rilanciare sempre): viti dell'encoder con accesso dal davanti; ruota CNC e ruota originale infilate in asse con slitta, scheda e viti montate (+0.3 mm); grani del mozzo raggiungibili radialmente (16 direzioni su 24); corridoio delle teste delle 8 viti pezzo → piastra. Esito: **tutto OK** (restano solo i due avvisi noti sulla linea Ø2/Ø3 a Z 78–83). Giochi minimi: ruota CNC 0.80, ruota originale 0.72 (entrambi sull'estremità della guida J lato ruota), slitta 1.6. Lastre CNC (`verifica_piastre_cnc.py`): **tutto OK** (`integrazione_profiler/verifica_piastre_cnc_30-10.txt`).
  - Pezzo unico 120.1 cm³, kit 140.5 cm³. Assieme con la ruota CNC reale dallo STEP. Immagine `integrazione_profiler/ruote_encoder_intercambiabili.png`.
- **Forcelle troppo lasche nelle sedi, vibrano al passaggio della coda di topo (30/10/2026, segnalato da Stefano; pezzo unico e tappi NON ancora ristampati)**: la forcella è guidata solo nel tratto basso della sede (prisma 16 × 12 in sede per 1.75 mm senza cavo, ~3 mm con cavo 0.5, ~6 mm al massimo; sotto c'è il rullo, sopra solo il cilindro Ø8 dentro la molla) con 0.3 mm per lato, più lo stelo M5 nel foro Ø5.5 del tappo. Restringere la sede rischierebbe di farla impuntare (tolleranze MJF + forcella stampata). Soluzione: **linguette elastiche anti-gioco** ricavate nelle pareti di ogni sede (`build_profiler.py`, `FLX_*`): una sulla **parete anteriore** (larga 7, spessa 1.0, lunga 14, libera in basso, dente 0.7 → 0.4 mm di interferenza) che spinge la forcella verso la piastra, e una sulla **parete esterna lungo il cavo** (larga 15.4, due denti da 0.6 → 0.3 mm, sui due bracci) che la spinge verso la parete interna. Denti a 0.2–3.6 mm dal fondo della sede con rampa in alto (la forcella si infila dall'alto come prima, la linguetta si apre di 0.3–0.4 mm). Forza stimata ~0.4 N (X) e ~0.7 N (Z) per linguetta → gioco zero anche se la stampa viene più larga o più stretta di qualche decimo. **Tappo dei blocchi guida: foro dello stelo Ø5.2** (era 5.5) per una guida più precisa in alto (se stretto, passare una punta Ø5.2). Verifica: i denti premono la forcella su tutta la corsa (cavo 0 → 3 + 2 mm), spazio libero per la flessione, forcelle/rulli/bulloni liberi, tutte le altre verifiche e le lastre CNC invariate (OK). Pezzo unico 119.5 cm³, tappo 2.83 (×2), kit 139.9 cm³. Immagine `integrazione_profiler/linguette_antigioco_forcelle.png`. Se servisse più o meno precarico: `FLX_BUMP`/`FLX_BUMP_Z` (interferenza) o `FLX_T` (rigidezza).
- **Luce ambiente sul chip + sportellino frontale scorrevole (30/10/2026, segnalato da Stefano; da stampare)**: calcolo di visibilità (400k raggi dal chip, assieme completo): il chip vedeva l'esterno per l'**11% dell'emisfero** (7–15% lungo la fila di pixel), tutto dalla **fessura frontale di carico della coda di topo** (tra scheda, Y ~64, e fondo del coperchio, Y 76.4), con angoli da pochi gradi a ~45°; lati e retro già schermati. Stima: in ufficio ~2% della luce del laser per tempo di integrazione = impulso, ma il TSL1401 integra l'ambiente per tutto il tempo di integrazione (×10–100) ed è più sensibile nel vicino IR (finestre, alogene); il frame di buio toglie solo la parte costante. Diaframmi fissi compatibili col carico frontale avrebbero ridotto solo ~metà. Scelta di Stefano: **sportellino in MJF scorrevole su due guide, senza attrezzi** (`strumenti/build_sportello.py`, `FlylineProfiler_RazorGauge_sportello_luce.stl`, 6.99 cm³): lastra 2 mm a X 39.75–41.75, Y 63.5–101, Z −18.5…61.6, con due fianchi lungo la coda di topo (fermano i raggi radenti lungo il canale; lato ruota da X 30.5) e due incavi in basso (spina + cavo del sensore, testa della vite M3 della slitta). Guide a T nel pezzo unico sul fronte dei due blocchi delle forcelle (`SH_*` in `build_profiler.py`: Z −12.45 e 55.55, Y 86–111.8, piede in basso = fermo), graffe sullo sportellino con 0.25 di gioco, **2 nottolini elastici** (linguette 4 × 8 × 1.0 nella lastra, dente 0.45) che scattano negli incavi delle guide **da chiuso e da aperto (+13 mm)**. Non si premono: basta spingere/tirare lo sportellino dalla presa. **31/10/2026**: incavi delle guide con fianchi a 30° (prima a spigolo vivo: ~1.6 N per nottolino e possibile impuntamento) → ~0.7 N per nottolino (~1.4 N in tutto), ampiamente sopra il peso dello sportellino (~0.07 N) che resta su da aperto. Da chiuso lo tiene giù anche la gravità; lo scatto in basso evita solo che vibri sul gioco di 0.25 delle guide. Aperto: fondo a Y 76.5, sopra i labbri delle guide J → si carica la coda di topo dal fronte; sfilandolo verso l'alto si toglie (serve per montare la ruota encoder e conviene per estrarre la slitta). Verifica (`verifica_finale_profiler.py`, sezione S): **luce diretta sul chip 0.0000 / 0.0000 / 0.0008 dell'emisfero** (prima 0.069 / 0.108 / 0.144), scorrimento e sfilamento senza contatti, nottolini liberi negli incavi e in presa a metà corsa, slitta estraibile a sportellino aperto; tutto il resto e le lastre CNC invariati (OK). Pezzo unico 120.6 cm³, kit 148.0 cm³. Immagini `integrazione_profiler/luce_ambiente_sezione.png`, `sportellino_luce.png`. Consigliato comunque (altra sessione): frame a laser spento alternati e tempo di integrazione minimo; eventuale filtro passa-banda 650 nm sul chip.
- **Difetti di mesh nella tasca dell'encoder e altrove (30/10/2026, segnalato da Stefano: "linee" nella tasca circolare)**: controllo completo della mesh (spessore del materiale dietro ogni faccia, piani, pareti, triangoli). Trovati e corretti, tutti miei:
  1. **Lamelle lungo la parete della tasca**: la tasca anteriore aveva **r 20, esattamente il raggio interno delle 4 finestre ad arco (r 20–26)** → due cerchi uguali con tassellature diverse = 151 facce di lamelle < 0.3 mm (28.8 mm²), le "linee". Provati r 21–23: il cerchio taglia di sbieco gli spigoli delle finestre (cunei 0.05–0.4 mm). Scelto **r 19 (tasca Ø38)**: anello pieno di 1 mm verso le finestre, niente lamelle; teste delle viti dell'encoder a 1.25 mm dalla parete, mozzo Ø29 della ruota originale libero.
  2. **Anelli a gradini sul bordo**: l'invito era fatto a 5 gradini da 0.1 mm → sostituito da un **cono vero 0.5 × 45°**.
  3. **Gradino nella finestra lato mensola**: la mensola parte da X 2.82 e riempiva un angolo della finestra sinistra (faccia a X 2.82) → finestre di nuovo passanti fino alla faccia anteriore.
  4. **Inserti del tappo laser**: a r 10 dall'asse il foro Ø4 usciva dal mozzo Ø22 (pareti 0.03–0.1) → **bossoli Ø8** attorno ai due inserti (`laser_block` in `cad/RazorGauge.scad`).
  5. **Linguette anti-gioco delle forcelle**: l'invito 0.8 sul bordo inferiore delle sedi le lasciava spesse 0.2 mm in fondo → invito tolto (la forcella entra dall'alto).
  6. **Mensola**: filo di 0.4 mm dove lo scarico della ruota esce dal piano della mensola → gradino a 1 mm; cuneo 0.15–0.4 mm tra il canale del cacciavite (Ø6.5) e lo scarico della ruota → tolto.
  Esito: materiale < 0.5 mm in tutto il pezzo **0.50 mm²** (prima ~82), solo piccoli residui già presenti nell'STL originale del FlylineProfiler; zona encoder spessore minimo 0.93 mm, solo piani X 0 / 3 / 7.22 e il cono dell'invito. Nuovo controllo **Q** in `verifica_finale_profiler.py`. Tutte le altre verifiche (montaggio, ruote, sportellino, forcelle) e le lastre CNC: OK. Pezzo unico 121.3 cm³, kit 148.7 cm³. Immagine `integrazione_profiler/tasca_encoder_prima_dopo.png`.
- **Scritta RazorGauge sul coperchio alzata (30/10/2026, richiesta di Stefano)**: centro da z 62 a **z 76** (coordinate torre; scritta da Y 117 a 164 nel pezzo montato), sopra lo sportellino anche da aperto (cima a Y 114). Sotto il foro di accesso al grano frontale del laser (z 128.2) e sopra l'asola della vite del carrello. Da ristampare il coperchio (era già nel kit per la sede laser v3).
- **Logo RazorBlade sullo sportellino (30/10/2026, richiesta di Stefano)**: dal PDF vettoriale di Stefano (`logo/RazorBladeFlyLines.pdf`) → `strumenti/logo_da_pdf.py` (raster 1200 dpi, contorni OpenCV con i fori delle lettere) → `logo/logo_razorblade_76mm.json`. **Inciso 0.6 mm come la scritta RazorGauge del coperchio** (prima versione in rilievo, cambiata su richiesta), **largo 76 mm (alto 14.6), centrato** lungo la lastra (Z 21.55, asse di misura), Y 72.8–87.4 (sotto i nottolini, sopra gli incavi); solchi allargati 0.05 per lato; sotto il logo restano 1.4 mm di lastra (nessun passaggio di luce). Solchi delle linee ~0.7–0.8 mm, delle lettere ~0.5–0.6 mm, lettere alte ~3.3 mm: al limite delle incisioni MJF. Sportellino 6.90 cm³. Verifiche invariate (OK). Immagine `integrazione_profiler/sportellino_logo.png`.
- **Foro di uscita della coda di topo dopo la ruota allargato (31/10/2026, richiesta di Stefano)**: gli avvisi 'Linea Ø2/Ø3' delle verifiche venivano dal foro chiuso di uscita del blocco ORIGINALE (Z 78.5–83.4): 3.0 × 2.8 mm (Y 65.6–68.4), fondo che scende ~4°; identico nel FlylineProfiler originale. La Ø2 dritta toccava il soffitto di 0.5 (in realtà scendeva di <1° e passava), la **Ø3 passava schiacciata di ~0.2 mm e strisciando**. Ora **3.6 × 3.7 mm** (Y 65.3–69.0; pareti 0.9 sopra, 1.4 sotto), spigoli R0.6, fondo raccordato a rampa da Z 69 (niente gradino), smusso all'uscita. Controllo F di `verifica_finale_profiler.py` rifatto sul percorso reale: dritta tra rullo inferiore e ruota, poi filo teso su ruota e fondo della guida di uscita. Esito: **Ø0.5 e Ø2 passano dritte, Ø3 passa libera con una piega di 2.9°** appoggiata sul fondo della guida; nessun avviso residuo. Tutte le verifiche e le lastre CNC OK. Immagine `integrazione_profiler/avviso_linee_uscita_ruota.png`.
- ~~Tappino a incastro della gola d'uscita~~ (31/10/2026, **superato** dalla piastrina girevole qui sotto: troppo complicato secondo Stefano; i file `FlylineProfiler_RazorGauge_tappo_uscita.*` e `strumenti/build_tappo_uscita.py` non vanno più usati). Dettagli originali: **Copertura della gola d'uscita (a sinistra guardando dal fronte, lato ruota) rimovibile (31/10/2026, richiesta di Stefano)**: la gola chiusa del blocco originale trattiene la coda di topo durante la scansione ma per inserirla bisognava infilarla. Tolto dal pezzo unico il tratto sopra la gola (X 16 – fronte, Y 67.4 – 69.9, Z 77.9 – fine, compreso l'invito originale del soffitto); al suo posto il **tappino** `FlylineProfiler_RazorGauge_tappo_uscita.stl` (0.30 cm³, `strumenti/build_tappo_uscita.py`): a U rovesciata, rifà il soffitto a Y 69.0 (foro 3.6 × 3.7 come prima, soffitto spesso 2.4: sporge 1.5 sopra il braccio), **2 perni Ø2.4 nei fori Ø2.6** delle due pareti, **clip elastica** sul fronte del braccio con dente sotto il braccio (Y 63.9). Si mette premendo dall'alto (la clip scatta), si toglie tirando in avanti la clip e sollevando; senza tappino la gola è aperta in alto per tutta la lunghezza e la coda di topo si cala dall'alto. Verifiche nuove (sezione TU): tappino sfilabile in alto senza toccare nulla, clip in presa, gola aperta senza tappino; linee Ø0.5/2/3 come prima (Ø3 piega 2.9°). Corretto anche il controllo del laser nella sede (non segnala più il contatto voluto sul cono). Tutte le verifiche e le lastre CNC OK. Pezzo unico 121.1 cm³, kit 148.7 cm³. Immagine `integrazione_profiler/tappo_uscita.png`.
- **Revisione completa della slitta (31/10/2026, richiesta di Stefano)**: controlli su spessori, fori, posizionamento e montaggio. Corretti:
  1. **Foro della vite M3 lato rullo a 0.3 mm dal bordo** della slitta (y 15.5, bordo a y 17.5) → spostato a **y 14.3** (parete 1.6; testa a 1 mm dalla spina del connettore, cacciavite dall'alto libero). Aggiornato anche l'incavo dello sportellino sopra la testa.
  2. **Svasatura della vite sotto la spina a 0.36 mm dal bordo anteriore** → slitta allungata di 1 mm oltre il fronte della mensola (bordo 1.36).
  3. **Ripetibilità quando si rimette la slitta**: fori delle viti nella slitta da Ø3.4 a **Ø3.2** e gioco laterale della linguetta nella piastra da 0.25 a **0.15** → posizione del chip ripetibile entro ~±0.1 mm (importante perché il frame di riferimento è per pixel).
  Esito: slitta senza pareti < 1.18 mm; estrazione 45 mm, viti raggiungibili, sportellino, ruota: tutto OK. Nuovo controllo **Q2** (spessori di slitta, sportellino, tappino, coperchio, carrello) che ha trovato anche: **foro M3 frontale del carrello che sfondava nel foro centrale Ø17** (parete 0.01, effetto dell'allargamento del 29/10) → profondità da 5.5 a **4.1** (vite M3×6 invariata, 3.8 in presa, parete 0.8); nel logo inciso dello sportellino tolto l'allargamento dei solchi (creste tra le lettere meno sottili). Restano creste sottili solo dentro le scritte incise (logo e RazorGauge): dettaglio grafico, non strutturale. Da ristampare anche il carrello (era già nel kit). Immagine `integrazione_profiler/slitta_revisione.png`.
  Note (non modificate): la quota del chip dipende da mensola + slitta 3.5 + PCB 1.6 (MJF ±0.2: col fascio collimato non cambia la misura); il chip guarda in alto sotto la coda di topo, quindi raccoglie polvere e residui del rivestimento → pulirlo estraendo la slitta; eventuale vetrino/filtro 650 nm da valutare.
- **Piastrina girevole sulla gola d'uscita (31/10/2026, richiesta di Stefano: al posto del tappino)**: tolto dal pezzo unico il soffitto della gola (Z 77.8 – fine): gola aperta in alto per tutta la lunghezza. Sopra il braccio la **piastrina** `FlylineProfiler_RazorGauge_piastrina_uscita.stl` (0.16 cm³, spessa 1.8, `strumenti/build_piastrina_uscita.py`) gira su una **vite a spalla M3 con spalla Ø4 × 2** avvitata in un **inserto a caldo M3** nel braccio (foro Ø4 × 6, a X 13.5 / Z 80, accanto alla gola). **Chiusa** copre la gola (soffitto a Y 69.9: foro 3.6 × 4.6), **ruotata di 90° verso l'interno** sta sopra il braccio pieno e la gola è libera; **due scatti** (dente sotto la piastrina, incavi nel braccio). Nervatura per spingerla con un dito. Verifiche (sezione TU): rotazione 0–90° senza toccare nulla, scatti liberi a 0° e 90° e in presa a metà, gola libera da aperta; linee Ø0.5/2/3 ora tutte dritte (piega 0°). Immagine `integrazione_profiler/piastrina_uscita.png`.
- **Fissaggio della slitta più robusto (31/10/2026)**: le 2 viti della slitta ora vanno in **inserti a caldo M3 in ottone** nella mensola (foro Ø4 × 6 + 2 mm Ø2.6), **viti M3 × 8** (una a testa svasata, una cilindrica): il filetto non si consuma togliendo e rimettendo la slitta (pareti attorno ≥ 1.3 mm). **Passaggio per una fascetta** sotto la mensola (2 asole dal basso a Z 4.5–6.1 e 12.9–14.5 unite da un tunnel sopra un ponticello di 1.5 mm, X 24–27; fascetta fino a 2.5 × 1.1) come fermacavo del cavo del sensore: lasciare tra fascetta e spina un'ansa di almeno 45 mm per estrarre la slitta. Dopo ogni estrazione della slitta rifare `gauge_dark` e `gauge_ref` (nota per l'altra sessione: ricordarlo nella pagina di calibrazione).
- **Sede del laser PRECISA (31/10/2026, decisione di Stefano)**: il laser deve entrare quasi forzato e si fissa dopo averlo posizionato. Tolti cono, foro Ø11, 2 grani in nylon con i loro inserti, O-ring 8×1.5 e 6×1.5, foro d'accesso al grano nel coperchio. Ora: **foro Ø9.0 esatto per tutta la lunghezza del laser (20 mm)** (prima versione Ø8.9 da alesare, cambiata su richiesta di Stefano: niente alesatura; invito 0.6×45° in cima), **battuta piana** su cui appoggia la faccia anteriore (foro Ø6 per il fascio). Montaggio: infilare il laser fino in battuta, **ruotarlo a mano** per orientare l'ellisse lungo la fila di pixel (pagina /align, passo 'ellisse'), fissarlo con un **cordone di epossidica nello smusso 1×45° in cima al foro** (tra laser e torre). **Tappo eliminato** (31/10/2026, decisione di Stefano) con i suoi 2 inserti e i bossoli: la cima della torre è liscia; i fili escono liberi (fermarli con un punto di colla o una fascetta più avanti). I file `FlylineProfiler_RazorGauge_tappo_laser.*` non vanno più stampati. La direzione del fascio è data dal foro (il gioco reale dipende dalla tolleranza MJF del foro) più la tolleranza del laser stesso tra fascio e corpo. **Nota per l'altra sessione**: nella pagina /align (`gauge_align.inc`) i passi con i grani non servono più; restano 'fascio', 'ellisse' e 'stabilità'; il centraggio residuo si verifica (deve stare entro la fila di pixel) ma non si regola. Minuteria: niente grani, niente O-ring, niente tappo: 4 inserti e 2 viti M3 in meno rispetto alla v3. Pezzo unico 122.0 cm³, coperchio 8.21, tappo 0.61, kit 149.5 cm³. Verifica: foro Ø9.00 su tutta la lunghezza, battuta sotto la faccia del laser, fascio libero, tutto il resto OK. Immagine `integrazione_profiler/sede_laser_precisa.png`.
- **Sensore su slitta estraibile** (`FlylineProfiler_RazorGauge_slitta_sensore.stl`, 0.74 cm³): la scheda si avvita alla slitta al banco (4 viti M2 con dado sotto, fori della scheda a 0 e +6.5 mm lungo il cavo); la slitta entra da davanti sotto il cavo (anche con il cavo montato), la linguetta posteriore va in battuta nella sede sul lato piastra, una vite M3 verticale dall'alto nella linguetta anteriore la blocca sulla colonnina. Verificato: estrazione libera per 40 mm, nessun contatto con ruota (anche se larga fino alla piastra), rullo, cavo.
- **Interasse ruota encoder ↔ laser = 28.00 mm (8/10/2026)**: punto di misura (asse laser / linea di pixel) spostato da Z 21.00 a **Z 21.55** (+0.55 verso la ruota): `ZC` nello SCAD integrato, `ZS` in `build_profiler.py`, `ZM` in `make_assembly_profiler.py`. Firmware master **0.5.5**: `MEAS_OFFSET_CM` = **2.800**. Minimo possibile ~27.5 mm (limite: bordo della scheda Hiwonder ↔ ruota): 28.0 scelto per margine. Spostati con la torre: sede linguetta slitta, nervature e pieni sul retro; guida J lato rullo allungata a Z 4.8–13.05, lato ruota accorciata a Z 30.05–37.8 (fascio Z 14.55–28.55 libero con 1.5 mm). Verificato: scheda ↔ ruota 0.62, slitta ↔ ruota 1.02, J ↔ ruota 0.49, fili ≥ 0.7 dal pezzo e ≥ 3.9 dalla ruota, fascetta ≥ 0.5 in estrazione, slitta/carrello/forcelle liberi, fascio libero, tutte le viti raggiungibili.
- **Verifica fissaggio slitta sensore (8/10/2026)**: linguetta posteriore nella sede del blocco: giochi 0.1 sopra/sotto, 0.15 ai lati, 0.1 in fondo, presa 4.5 mm su 4.8; appoggio anteriore: cima colonnina esattamente alla faccia inferiore della slitta (tz −5.50), linguetta anteriore appoggiata su tutta l'area; foro slitta Ø3.42, foro colonnina Ø2.5. **Corretto**: il foro della colonnina era profondo solo 6.5 mm → una M3 × 10 andava a fondo prima di stringere; ora **9.0 mm** (fondo a tz −14.5, 1.5 mm di fondo pieno): vite **M3 × 10** (8 mm in presa) o M3 × 8. Pareti: 1.5 mm attorno al foro nella colonnina, 1.05 mm attorno al foro nella linguetta (sotto la testa Ø5.5). Testa vite ↔ scheda 1.65 mm; accesso dall'alto libero. Trave di sostegno colonnina 2.5 × 5 × 32 mm. Pezzo unico 109.3 cm³.
- **Foro di fissaggio della zona encoder spostato (8/10/2026)**: dei 4 fori Ø3 originali della parte bassa (Y 3 / 57.97 × Z 18.7 / 80.4), quello a **Y 57.97, Z 18.67** era cieco (davanti c'è la sede della linguetta della slitta). Chiuso il tratto cieco e rifatto il foro passante a **Y 52.0, Z 18.67** (5.97 mm più in basso, stessa Z): libero dal davanti (accanto alla ruota encoder) e dal retro, pareti attorno ≥ 3 mm. Gli altri 3 fori invariati e passanti. Sulla piastra di supporto quel foro va spostato di conseguenza. Immagine `foro_fissaggio_spostato_retro.png`. Verifica completa ripetuta: invariata.
- **Piastra allargata sotto i blocchi guida (8/10/2026)**: i blocchi guida delle forcelle sporgevano ~2.2 mm oltre i bordi laterali della piastra. Bordi portati a filo dei blocchi: lato rullo **Z −14.6** (era −12.4), lato ruota **Z 57.7** (era 55.6) → piastra larga 72.3 mm nella zona torre. Fori di fissaggio ricentrati a 8.5 mm dai nuovi bordi: **Z −6.1 e 49.2** (Y 133 / 169.5 invariati) → rettangolo **55.3 × 36.5**; corridoi delle viti liberi (2.7 mm sopra lo stelo della forcella alla corsa massima). Verifica completa ripetuta: invariata. Correzione: l'allargamento lato ruota partiva da Y 41 e lasciava una striscia verticale (Z 55–57.7, Y 41–46) dentro il foro centrale Ø22 dell'encoder; ora parte da Y 69 (sopra la zona encoder): foro Ø22, 6 fori Ø3 e finestre ad arco liberi, identici all'originale. Pezzo unico 109.4 cm³. Sulla piastra di supporto i 4 fori vanno fatti con le nuove quote.
- **Alleggerimento finale (8/10/2026)** — pezzo unico da 118.8 a **107.2 cm³** (−11.6, −10%) senza cambiare funzioni, ingombri, sedi o giochi: (1) tasche sul retro con pelle anteriore 1.6 mm (era 2.0), nervature 2.2 (era 3.0), bordo 3.0 (era 3.5); (2) dietro al canale della torre le tasche arrivano alla faccia anteriore della piastra: resta la parete posteriore della colonna, 3 mm come le pareti laterali; (3) blocco di L1 alleggerito: mozzo attorno alla sede + razza anteriore larga 17.2 mm (inserimento della lente e scanalatura per la costola del coperchio) + 3 razze da 6 mm; (4) pareti dei blocchi guida delle forcelle sulle facce dei bracci 2.0 mm (erano 2.5). Rifatta la verifica completa: tutto invariato (linea, fascio, L1 inseribile dal fronte, coperchio, carrello, slitta, forcelle, fili, fascetta, accessi alle viti); nessuna nuova parete < 0.8 mm. Coperchio, carrello e slitta invariati.
- **Sede del corpo encoder (8/10/2026)**: con la piastra a 7.22 mm l'albero dell'encoder non arrivava più nella sede della ruota. Sul retro c'è ora una **sede Ø53 profonda 4.22 mm** centrata sull'asse ruota (Y 35, Z 49.55): il corpo dell'encoder (Ø38) appoggia sul **fondo spesso 3.0 mm come la piastra originale** (X 4.22–7.22), quindi albero, foro centrale Ø22, 6 fori Ø3 e viti dell'encoder sono **identici all'originale** (viti della stessa lunghezza di prima). Il diametro Ø53 comprende le 4 finestre ad arco (r 20–26) per non lasciare pareti sottili; attorno 4 mm di pieno. Verificato: pezzo chiuso, nessuna parete < 0.8 mm nella zona, encoder ↔ pezzo nessuna compenetrazione. Pezzo unico 118.8 cm³. Immagine `sede_encoder_retro.png`.
- **Rulli simmetrici rispetto al laser (8/10/2026)**: rullo inferiore (con il suo braccio originale) e spintore di misura spostati di altri 3.0 mm verso l'esterno: centro **Z −6.45** → **28.00 mm dal laser**, come la ruota encoder dall'altra parte (Z 49.55): appoggi della coda di topo a 56.00 mm tra loro, punto di misura in mezzo. In `build_profiler.py`: `DZ` = −16 (braccio spostato), `ZE` = −12.4 bordo piastra lato rullo (piastra larga 68 mm, il blocco guida sporge fino a Z −14.6 come prima), `Z_FORK` = (−6.45, 49.55); guida J lato rullo Z 1.8–13.05 (12.4 mm con l'invito); **fori di fissaggio lato rullo a Z −3.9** (8.5 mm dal nuovo bordo; l'altra coppia resta a Z 47.1 → interasse 51 × 36.5, simmetrico sulla piastra). Verificato: linea Ø0.5–3 libera da Z −30 a 76, rullo inferiore tangente al fondo linea (Y 66.91), J ↔ rullo spintore 0.48 (tutta la corsa), ↔ rullo inferiore 2.3, ↔ scheda 0.49; forcelle/carrello/slitta/fascio liberi; fori passanti e raggiungibili; nessuna parete < 0.8 mm nuova. Pezzo unico 122.3 cm³ (118.8 dopo la sede encoder). Immagine `rulli_simmetrici_fronte.png`.
- **Smussi di stampa (10/10/2026)** — solo su spigoli esterni liberi, nessun accoppiamento toccato:
  - Pezzo unico: angoli convessi del contorno piastra raccordati **R3** (come l'originale); smusso **0.6** sul perimetro della faccia posteriore (resta piana per l'appoggio) e della faccia anteriore dove non c'e' nulla attaccato; invito **0.5** sulla bocca della sede encoder Ø53; smusso **0.7** sugli spigoli verticali anteriori dei blocchi guida. Tolta anche una lamella da 0.15 mm sul bordo inferiore (Y 41) rimasta dallo spostamento del braccio del rullo.
  - Tappi: spigoli verticali anteriori 0.7 (uguali ai blocchi), bordo superiore 0.5 (escluso il lato davanti al foro M3), invito 0.3 sul dente di centraggio.
  - Coperchio: perimetro della faccia esterna 0.6, escluse le zone attorno ai 6 fori viti (parete 1.05).
  - Carrello: 4 spigoli lungo lo scorrimento 0.5 e perimetro delle facce di estremita' 0.3 (escluso lo spigolo vicino al foro M3 frontale).
  - Lasciati vivi: slitta del sensore (riferimento di quota del chip e sedi), fori, sedi, guide, facce di appoggio, tacca dei fili.
  - Verifica completa ripetuta: invariata (interferenze, fascio, carrello, slitta, forcelle, tappi, J, viti, fori). Nessuna nuova parete < 0.8 o fessura < 0.5. Volumi: pezzo unico 107.23, coperchio 8.19, carrello 3.85, slitta 1.16, tappo 2.82 (×2); kit 126.06 cm³. Script: `strumenti/build_profiler.py`, `build_tappo.py`, `smussi_coperchio_carrello.py`.
- **VERIFICA DEFINITIVA PRE-STAMPA (8/10/2026, 4 giri completi)** — su richiesta "il pezzo deve essere definitivo": controllati ogni spessore, foro, interferenza e movimento, ripetendo tutto dopo ogni correzione. Correzioni fatte in questa verifica:
  1. **Forcella lato misura non inseribile dal basso** (i bracci urtano il supporto del rullo inferiore dopo 3.5 mm) → blocchi guida **aperti in alto** con **tappo avvitato removibile** (`FlylineProfiler_RazorGauge_tappo_guida.stl`, ×2, 2.83 cm³: piastra 6 mm con foro stelo Ø5.5 alla stessa quota del vecchio cappello Y 111.8–117.8, dente 16.2 × 12.2 × 1.5 che centra il tappo nella sede, 2 fori Ø3.4). Fissaggio: **2 × M3 × 12 per tappo** nei fori Ø2.5 profondi 8.4 mm delle spalle del blocco (6 mm in presa). Forcelle inseribili/estraibili dall'alto per 44.4 mm, libere.
  2. **Gioco forcella ↔ guida 0.3 mm per lato** (sede 16.6 × 12.6, era 0.15): con MJF (fori ~0.1 più piccoli) e forcella stampata 0.15 rischiava di impuntarsi.
  3. **Sede linguetta posteriore della slitta**: gioco 0.25 sopra e ai lati (era 0.1), 0.1 sotto (riferimento di quota del chip). Labbro della sede accorciato di 0.5 mm: il bordo posteriore della scheda era a 0.2 mm (con le asole della scheda poteva toccare prima che la linguetta andasse in battuta) → ora 0.49.
  4. **Guide a J**: estremità accorciate di 0.3 mm (lato rullo, Z 2.1) e 0.8 mm (lato ruota, Z 37.0): giochi verso rullo spintore e ruota che girano da 0.48/0.49 a **0.78/0.79 mm**. Radice della J portata dentro la piastra (eliminate intaccature 0.1–0.3 mm all'attacco).
  5. **Vecchio foro (Y 57.97, Z 18.67) chiuso del tutto**: restava una fessura 0.4 × 4 mm davanti (polvere intrappolata).
  6. Spalle delle viti dei tappi: fondo pieno 1.9 mm sotto il foro (era 0.4). Foro M3 del carrello a z 3.8 (pareti 0.95). Finestre di alleggerimento del coperchio lontane dalle 6 viti.
  - **Esiti finali**: 5 pezzi a corpo unico e chiusi; nessuna fessura < 0.5 né parete < 0.8 mm nuove (restano solo spigoli originali: fori grani laser, invito della guida originale, vertici delle finestre ad arco dell'encoder; fondo della gola J 0.81 agli inviti; slitta 0.85 attorno alle asole M2; carrello 0.95). Nessuna interferenza statica (24 parti). Fori misurati sul modello: 10 fori piastra Ø3.30, 4 fissaggi Ø3.40, encoder Ø22.0, sede encoder Ø53 con fondo 3.0, 12 fori M3 Ø2.50 (coperchio 10 mm, colonnina 9 mm, tappi 8.4 mm). L1, laser, fascio, carrello −5/+6 con vite e asola, slitta+scheda+fascetta estraibili 45 mm (scheda ≥ 0.49, fascetta 0.50), forcelle + bulloni liberi su tutta la corsa (fine corsa alto: dado contro il fondo del blocco a d ≈ 5.4), linee Ø0.5–3 libere da Z −30 a 76, interasse 28.00/28.00, chip ↔ linea 2.50, fili ≥ 0.7, tutte le viti raggiungibili (anche le 4 dei tappi dall'alto). Giochi più stretti rimasti (statici, per costruzione): scheda ↔ ruota 0.63, scheda ↔ fondo J 0.49.
  - Pezzo unico **107.6 cm³**, coperchio 8.24, carrello 3.86, slitta 1.16, tappo 2.83 (×2).
  - **Montaggio forcelle**: (1) bullone+dado e rullo sulla forcella; (2) forcella nella sede dall'alto, rullo sotto; (3) molla sullo stelo; (4) tappo con il dente nella sede, stelo M5 attraverso il foro Ø5.5 avvitato nella boccola; (5) 2 viti M3 × 12.
- **VERIFICA PRE-STAMPA (8/10/2026)** — rigenerati tutti gli STL dai sorgenti (identici ai file in cartella) e controllati:
  - Stampabilità MJF: 4 pezzi a corpo unico, chiusi, nessun vuoto interno (niente polvere intrappolata), ingombri entro il volume MJF (pezzo unico 42 × 202.6 × 95). Spessori: corretti 3 punti sottili trovati → foro M3 del carrello accorciato a 5.5 mm (era 0.1 mm dal foro centrale), linguetta anteriore della slitta e colonnina allargate a 5.5 mm (pareti attorno al foro M3 da 0.55 a ≥ 1 mm), tolte due alette da 0.1 mm lasciate dallo spostamento del braccio del rullo inferiore. Restano solo spigoli dei fori grani del laser e dell'invito della guida originale.
  - Vite di bloccaggio della slitta spostata a tx 17 (X 39.2): prima il cacciavite dall'alto sfiorava il coperchio; ora corridoio libero Ø5.5.
  - Funzionale: nessuna interferenza statica tra 18 parti; laser, L1, L2 nelle sedi; carrello libero su −5/+6 mm e asola del coperchio allineata; slitta + scheda + fascetta estraibili per 45 mm; fascio Ø13 chip→L2 e cono L2→L1 liberi; linee Ø0.5–3 libere da Z −20 a 76 (oltre, l'uscita della guida originale lato ruota è identica all'originale: la linea scende); chip ↔ linea 2.50; forcelle + rulli + bulloni liberi su tutta la corsa; fori M2 scheda allineati; fili ≥ 0.7 dal pezzo; fascetta ≥ 0.5.
  - Accessi: viti coperchio (6), vite carrello, vite slitta, 4 fori di fissaggio, steli delle forcelle: tutti raggiungibili.
  - Firmware master 0.5.4 (`MEAS_OFFSET_CM` 2.855, poi 0.5.5 con 2.800): modifica di una costante; compilazione non eseguita qui (core ESP32 non scaricabile) → compilare in Arduino IDE.
  - Volumi: pezzo unico 120.95 cm³, coperchio 8.20, carrello 3.86, slitta 1.16.
  - **Minuteria per il montaggio integrato**: 6 × M3 × 10 (coperchio, autofilettanti nelle borchie); **4 × M3 × 12 (tappi dei blocchi guida, 2 per tappo)**; 1 × M3 × 6 (blocco carrello L2, dal davanti); 1 × M3 × 10 (blocco slitta, dall'alto nella colonnina); 4 × M2 × 8 + 4 dadi M2 (scheda sulla slitta, fori a ty 0 e 6.5); 3 grani M3 (laser); 4 × M3 + dadi per il fissaggio alla piastra di supporto (lunghezza = 7.2 + spessore piastra + dado); viti encoder come le originali (fondo della sede 3 mm); 1 fascetta 2.5 mm; dalle forcelle originali: 2 boccole filettate, 2 steli M5, 2 molle, 2 bulloni M5 + dado, 4 cuscinetti 625.
- **Guide a J tra i rulli (7/10/2026, allungate al massimo)**: due guide a J nel pezzo unico, **Z 4.8–12.5** (7.7 mm, tra rullo spintore di misura e fascio) e **Z 29.5–37.8** (8.3 mm, tra fascio e ruota encoder); il fascio utile (L2 Ø14, Z 14–28) resta libero con 1.5 mm di margine. **Gola larga 3.0 mm come la guida originale lato ruota** (fondo tondo R1.5), fondo **0.3 mm sotto la linea** (la linea appoggia sempre su ruota e rullo), parete alta verso la piastra (Y 72), labbro davanti (Y 69.9), spigoli R0.5, invito svasato 0.7 mm alle due estremità. Limiti che fissano la lunghezza (giochi minimi verificati): rullo spintore senza cavo 0.54 mm, ruota encoder 0.49, scheda durante l'estrazione della slitta 0.49, rullo inferiore 2.3, forcelle ≥ 3.4, bulloni ≥ 4.5. Linee Ø0.5 e Ø3 passano (Ø3 a gioco zero come la guida originale). Consigliato: levigare la gola. Immagini `guide_J_vista.png`, `guide_J_lato.png`, `guide_J_sezione.png`. Pezzo unico 120.9 cm³.
- **Vite di blocco del carrello L2 dal davanti (7/10/2026)**: l'asola sul fianco della colonna (lato spintore di misura) era coperta dal blocco guida della forcella → vite non raggiungibile. Ora la vite M3 × 6 entra **dal davanti, attraverso un'asola verticale nel coperchio** (Ø3.4, corsa −5/+6 mm come prima, a 6.5 mm dall'asse fuori dalla costola) e si avvita nel carrello (foro Ø2.5 profondo 5.5, a z +3.75 sopra il centro lente, ≥ 0.95 mm di parete sopra/sotto e ≥ 1.2 verso il foro centrale). Stringendo, il carrello si blocca contro l'interno del coperchio. Parametri `CAR_FRONT_SCREW`, `CAR_FS_Y/L/Z` in `RazorGauge.scad` (attivi solo nel file integrato; la torre standalone resta con la vite sul fianco). Asola laterale della colonna eliminata. Da ristampare: coperchio e carrello (oltre al pezzo unico). Accesso frontale verificato libero. Immagine `vite_carrello_frontale.png`.
- **Piastra a spessore unico (7/10/2026)**: tutta la piastra (anche la parte bassa con encoder, rullo inferiore e sensore) ha lo spessore della zona torre, **7.22 mm** (fronte piano a X 7.22, retro a X 0): la sagoma della piastra con tutti i fori e le asole è estrusa per l'intero spessore. Alleggerimento con tasche aperte sul retro su tutta la piastra (pelle anteriore 2 mm, nervature 3 mm, bordo 3.5 mm attorno al contorno e a ogni foro/asola), pieno sotto encoder (disco Ø42, retro piano per il montaggio), braccio del rullo inferiore, sede slitta/trave/colonnina e blocchi guida. Tacca dei fili e sede della linguetta della slitta rifatte nello spessore. (Encoder: vedi 'Sede del corpo encoder' — fondo 3 mm come l'originale.) Pezzo unico 119.6 cm³. Verificato: nessuna interferenza con slitta (anche estratta), scheda, ruota, encoder, albero, coperchio, carrello, rulli, forcelle; fili ↔ pezzo ≥ 0.7.
- **Porta rulli: forcelle ORIGINALI guidate (7/10/2026, definitiva)** — forcelle originali dell'utente (`porta_rullo_spintore_originale.stl`) **senza modifiche**: resta la sede della boccola filettata nel cilindro Ø8, lo stelo M5 si avvita nella boccola, la molla sta attorno a cilindro e stelo tra il ponte della forcella e il cappello; perno dei cuscinetti = bullone M5 + dado. Nel pezzo unico due **blocchi guida chiusi** (Z −3.45 e 49.55) con **sede rettangolare 16.3 × 12.3** (gioco 0.15, più stretta del rullo Ø16), aperta solo in basso, **da Y 85** al **cappello Y 111.8–117.8 con foro Ø5.5** (stessa quota del supporto originale → molla montata identica: 21.9 mm a cavo Ø2). Niente finestre né guide d'angolo. **[Superato dalla verifica definitiva: blocchi aperti in alto con tappo avvitato, gioco 0.3, montaggio dall'alto]** Montaggio dal basso, senza rullo: forcella nella sede, stelo avvitato nella boccola dall'alto attraverso il cappello, poi rullo e bullone (restano sotto la sede). Per la forcella sopra il rullo inferiore conviene smontare prima quel rullo (i bracci passano a ~1–2 mm dal suo perno). Verifica (con bullone e dado): libera da cavo assente fino a 3 mm + 2.2 mm; ponte e bracci in sede 3.4 mm (cavo 0.5) – 5.9 mm (cavo 3); oltre d ≈ 5.2 il dado tocca il fondo del blocco (fine corsa in alto). Forcella tenuta in due punti (sede in basso + stelo nel foro del cappello): inclinazione < 1°, rotazione impedita. Opzione: foro del cappello Ø5.2 per una guida più precisa dello stelo. Anime verso la piastra: centrale + due laterali. Pezzo unico 107.9 cm³.
- **Cavi del sensore (7/10/2026)**: il connettore originale della scheda è un XH 5 poli **a 90°** (foto utente): i fili escono paralleli alla scheda verso il lato dei fori = verso la ruota encoder → incompatibile (ruota e slitta); girato di 180° la spina sporgerebbe oltre il bordo verso il rullo inferiore. Deciso: l'utente dissalda e monta un **XH 5 poli VERTICALE (JST B5B-XH-A o equivalente) negli stessi 5 fori** (fila pin stimata dalla foto a ty ≈ 9.1, cioè ~6.4 mm dal bordo scheda lato connettore — DA MISURARE), spina XHP-5 con fili verso il basso. Ordine pin: GND, VCC5V, AO, CLK, SI. Modifiche: asola della slitta ty 5.3–12.8 (±8 in X); colonnina e trave dell'appoggio anteriore spostate a fianco della spina (ty 13.3–17.8 / 13.3–15.8, trave tz −16..−11), linguetta anteriore e vite M3 di bloccaggio (vedi verifica pre-stampa: ora a tx 17, ty 16.65). Verificato: connettore/spina ↔ pezzo ≥ 1.0 mm anche durante tutta l'estrazione della slitta (si sfila con la spina inserita), spina ↔ ruota 5.7, ↔ rullo inferiore 5.1; fili ↔ ruota ≥ 3.9, passano dalla tacca della piastra (Z 10.5–15.5, aperta dal bordo inferiore). Lasciare ~45 mm di gioco ai fili per estrarre la slitta. Immagini `xh_verticale_montato.png`, `xh_verticale_slitta_estratta.png`.
- **Fili saldati direttamente (7/10/2026, decisione finale)**: niente connettore sotto la scheda; i 5 fili (GND, VCC5V, AO, CLK, SI) entrano dal lato inferiore nei fori della fila a **ty 9.7 (misurata: 5.8 mm dal bordo scheda)**, saldati sopra con reofori tagliati < 1 mm, ed escono verso il basso fino alla tacca della piastra. Slitta: asola fili 13 × 2.8 (tx ±6.5, ty 7.9–10.7) e **aletta antistrappo** sotto la slitta (18 × 1.6, alta 6 mm, a ty 10.7–12.3) con **2 asole 1.6 × 3.1 per fascetta da 2.5 mm** a tx ±(5.9–7.5): la fascetta stringe il nastro dei fili contro l'aletta, chiusura sul lato fili. Slitta 1.14 cm³. Verificato: fili ↔ slitta 0.4, ↔ ruota ≥ 3.9; aletta+fascetta ↔ pezzo ≥ 0.5 mm durante tutta l'estrazione, fascetta ↔ rullo inferiore 3.8, ↔ ruota 7.1. Consigliato un connettore in linea sul retro della piastra per staccare il sensore. Colonnina/trave/linguetta anteriore a **ty 13.9+**, vite M3 di bloccaggio a (16, 16.15); trave ↔ rullo inferiore 1.8, ↔ braccio 1.6. Immagini `fili_saldati_fascetta.png`, `slitta_aletta_fascetta.png`.
- **Fori di fissaggio alla piastra di supporto** (viti M3 da davanti, lato cavo; 7/10/2026): 4 fori Ø3.4 passanti, rettangolo **48 (lungo il cavo) × 36.5 (verticale)** simmetrico sulla piastra: **8.5 mm da entrambi i bordi laterali**, coppia alta a **8.4 mm** dal bordo superiore, coppia bassa a 44.9 mm (coordinate Y 133 / 169.5 × Z −0.9 / 47.1). Accesso frontale libero (testa e cacciavite Ø7) anche con forcelle alla corsa massima (gioco 1 mm dalla testa M5). I 4 fori originali (A–D) sono chiusi; la piastra di supporto va forata col nuovo schema (`fori_fissaggio_fronte.png`).
- Ruota encoder confermata dall'utente (7/10/2026): circonferenza 200 mm, **spessore 10 mm** (X 17.22–27.22, centrata sull'asse del cavo). Giochi verificati: scheda 0.93, slitta 1.40, pezzo unico 1.58 mm.
- Rulli confermati dall'utente: Ø16 × 10 mm (inferiori e degli spintori). Verificati anche i rulli degli spintori sopra cavi da 0.5, 2 e 3 mm: liberi (gioco minimo 1.45 mm dalla colonna).
- Verificato al modello: nessuna interferenza con ruota, rulli, perni degli spintori, fascio, carrello (3 posizioni) e coperchio. Il cavo passa libero (il blocco a destra della ruota è quello originale).
- Piastra ispessita da 3 a 7.2 mm nella zona della torre (Y 76.4 - 177.9, tutta la larghezza): la faccia anteriore coincide con il retro della colonna. Altezza piastra originale (177.9); la torre sporge sopra di 24.7 mm.
- Finestra rettangolare originale chiusa.
- Alleggerimento: tasche aperte sul retro della zona ispessita (pelle anteriore 2 mm, nervature 3 mm allineate a pareti colonna e asse, bordo 3.5 mm, bossoli Ø9 sui fori Ø3, pieno sotto i supporti degli spintori).
- File: `FlylineProfiler_RazorGauge_pezzo_unico.stl` (107.6 cm³ dopo la verifica definitiva; `_tappo_guida.stl` ×2; piastra 7.22 alleggerita e allargata, guide a J, rulli simmetrici a 28 mm, sede encoder), forcelle originali `porta_rullo_spintore_originale.stl` (×2), `_coperchio.stl`, `_carrello.stl`, `_slitta_sensore.stl`; assieme da guardare `_assieme.glb/.3mf/.stl`; sorgente `cad/FlylineProfiler_RazorGauge.scad` (VIEW="column") + `strumenti/build_profiler.py` (unione con la piastra).
- Da chiarire: i 2 fori Ø3 della piastra a Z 6.55 (Y 126.8 e 174.85) finiscono sotto la colonna (quello a Y 174.85 è passante solo nella piastra).

## Collegamenti RazorGauge → ESP32 master
| Modulo | ESP32 |
| --- | --- |
| SI | GPIO26 (ex clock calibro) |
| CLK | GPIO27 (ex dato calibro) |
| AO | GPIO34 (ADC1, solo ingresso — mai ADC2 con WiFi) |
| Laser | GPIO25 via NPN (2N2222/BC337 + 1 kΩ) o MOSFET logic-level (AO3400 + 100 Ω + 100 kΩ) |
| VCC/GND | 3V3 / GND |
Il cavo analogico AO va tenuto corto (≤30–50 cm) e schermato.

## Firmware
- **Master ottico 1.0.0-alpha (10/10/2026)** — era numerato 0.6.0; versione per il primo avvio: ADC in mV calibrati + 2 letture/pixel, scarico veloce senza lettura (meno luce ambiente), buio alla stessa posa del laser, indici di qualità per misura, `gauge_stat [n]`, pagina di servizio **http://<ip>/diag** e JSON `/gauge`; protocollo WPF invariato. Algoritmo provato su simulatore (`strumenti/firmware_sim`). Procedura di prova: `PROCEDURA_PRIMO_AVVIO.md`. Obiettivo dichiarato dall'utente: **±0.01 mm**. È preliminare e non ancora collaudato sul banco; per compilazione e stato attuali vedere `FIRMWARE.md`.
- Master col laser — **v1.0.0-alpha** (USE_RAZORBOARD = 1: encoder su GPIO32/33 della scheda). Era numerata 0.5.3 → 0.6.0 → **rinumerata major il 19/10/2026**: il laser non è un passo avanti sulla linea col calibro, è un ramo diverso (0.x = era calibro, 1.x = era laser). **Ora sta nel repo** in `master_razorgauge/`, non più qui.
  - Calibro rimosso, RazorGauge integrato in un task FreeRTOS su core 0; il loop legge un buffer mediano (7 misure × 8 frame).
  - UI web rimossa; restano gli endpoint `/export` e `/encoder`.
  - Protocollo WebSocket verso l'app WPF **invariato** (verificato confrontando tutti i messaggi e i comandi). Unica aggiunta: messaggio `{"type":"gauge"}` inviato solo al client che manda comandi `gauge_*`.
  - Offset ruota encoder ↔ punto di misura: `MEAS_OFFSET_CM` = **2.800 cm** (master 0.5.5, 8/10/2026): asse ruota Z 49.55, asse laser / linea di pixel Z 21.55 → **28.00 mm** lungo la linea (calibro: 20.0 mm; il punto di misura è 8.0 mm più lontano dalla ruota, stesso verso). Valore da CAD: verificarlo al collaudo con un segno sulla linea.
  - Corretto il bug `goto_status completed:true` non inviato a fine GOTOPOS.
  - Nuovi comandi: `gauge_dark`, `gauge_ref`, `gauge_cal <mm>`, `gauge_calreset`, `gauge_exp <us>`, `gauge_status`, `gauge_profile`. Dati salvati in NVS (namespace `razorgauge`).
  - PPC encoder: invariato (`calibrate:<cm>`, `setppc:<val>`, `calibrate_reset`, EEPROM addr 4).
- `gauge_esp32/gauge_esp32.ino` — sketch di banco (solo sensore), non firmware attivo.
- `ccd_test/ccd_test.ino` — prova del solo modulo TSL1401 **senza laser** (24/10/2026): integrazione regolabile, profilo ASCII, test di linearità. **Provato sull'hardware**: sensore OK sui pixel 14–127, vedi sezione 24 ottobre.
- `ccd_lcd/ccd_lcd.ino` — prova del TSL1401 sull'**ESP-WROVER-KIT** con profilo, mappa dei pixel e cascata sul display (26/10/2026). **Provato sull'hardware**, vedi sezione 26 ottobre. Dal 27/10 integrazione minima 1 µs richiesti (~143 µs effettivi), vedi sezione 27 ottobre.
- ~~Solo controllo di sintassi con g++ su librerie simulate: mai compilato con il core ESP32 reale~~ → **compilato davvero il 19/10/2026** con l'`arduino-cli` dentro l'IDE Arduino (core esp32 3.3.8): master laser 82% di flash, banco 23% e 25%, master calibro 85%, slave 26%. **Provato sull'hardware: ancora no.**
- Slave — **0.6.7**, porting su ESP32 classico con diagnostica UART/Wi-Fi. **Nel repo** in `slave/`. Sul classico i GPIO 6-11 sono la flash, quindi i pin S3 della 0.5.1 non possono funzionare: non è un riordino.

## Da fare / punti aperti
- [x] ~~Eliminare a mano `firmware/RazorGauge_esp32s3`~~ → **fatto 19/10/2026**: archiviato in `_archivio_NON_USARE/`, e la copia nel repo (`gauge_esp32s3/`) è conservata come variante S3, non come firmware attivo.
- [x] ~~Leggere dal vecchio ESP32 il PPC attivo e annotarlo~~ → **fatto 19/10/2026. PPC attivo letto: 30.2100 (calibrato).** Verificato su linea graduata al metro, 18 punti da 100 a 1798 cm: un solo errore di scala dello **0.087%** (il salto da −1 a −2 cm è il troncamento `(int)`, non due regimi). **PPC corretto da impostare: 30.1837** (`setppc:30.1837`). Niente slittamento, nessuna dipendenza dal diametro — conferma sperimentale della decisione "contatto tangente → nessuna correzione".
- [x] **Pixel 0–13 del TSL1401 a 0 fisso** (24/10/2026): morti, esclusi nel master 1.0.1-alpha (`G_PIX_FIRST`) — vedi sezione 25 ottobre
- [ ] Ordinare un TSL1401 di scorta
- [x] **App, pulsanti di reset (Stefano, 5/12/2026)** — FATTO 9/12/2026: "Clear Chart" rinominato **Reset All** (manda `reset`:
  posizione + dati del master, piu' la scansione dell'app) e ora chiede conferma; tolto il doppione di "Clear Scan" nel gruppo
  RX (resta quello accanto a Hide Scan, visibile anche in Design Mode); tooltip: Clear Scan = solo app. Tabella in MANUALE.md.
- [x] **Avviso "sensore sporco"** (richiesta di Stefano, 5/12/2026) — FATTO in master 1.0.10-alpha + app (card Sensor), DA CARICARE E VERIFICARE; vedi sezione 5/12 "Avviso sensore sporco": il firmware lo rileva e lo manda all'app (messaggio
  WebSocket, mostrato nell'app). Base dei dati del 5/12: lo sporco sul vetro del chip da' cali STRETTI e fissi (pochi pixel,
  -20...-50% rispetto ai vicini) nel profilo a gola vuota diviso per il riferimento (px 28-29, 44, 51, 88), mentre lo
  sportello da' deformazioni larghe e lente (+/-2-3% al centro). Proposta da definire: (1) a gola vuota ("nessun cavo"),
  cercare nel profilo normalizzato cali locali stretti oltre una soglia -> avviso "pulire il chip + gauge_ref";
  (2) a ogni gauge_ref, confrontare il nuovo riferimento col precedente e segnalare cali stretti nuovi; (3) flat a vuoto oltre
  soglia -> avviso "riferimento vecchio, rifare gauge_ref". Soglie da tarare sui dati di `prove_2026-12-05/` (rumore1 =
  sporco, vuoto dopo pulizia, aperture dello sportello).
- [x] **Caricato master 1.0.4-alpha** (27/11/2026 13:11, verificato via WiFi: fw 1.0.4-alpha, ppc 30.0200, dark/ref presenti, exp 20 ms, slave in STOP). (Era: compilato 27/11, core 3.3.8.) Innocuo anche prima dell'MCP6001 (solo attesa per pixel 1 -> 5 us). IDE: ESP32 Dev Module, COM8, **Erase All Flash Before Sketch Upload = Disabled** (altrimenti si perdono PPC 30.02, WiFi, dark/ref/esposizione), BOOT premuto su "Connecting...", rifiutare l'aggiornamento del core. Dopo: verificare via WiFi fw 1.0.4-alpha (/gauge) e ppc 30.02 (getparams).
- [ ] (rimandato, 27/11/2026) Porting dell'encoder del master al driver PCNT nuovo (esp_driver_pcnt) per il core ESP32 4.x; fino ad allora core 3.3.8 e niente aggiornamenti dall'IDE. Dopo il porting rifare prova 10 giri a mano + corsa da 15 m.
- [ ] Banco `ccd_lcd` col laser: togliere la saturazione (trimmer in serie, laser pulsato dal kit o ND16), poi ombra di un filo sulla finestra — vedi sezione 27 ottobre
- [ ] Al primo avvio: misurare il tempo reale di una misura (8 frame) e rifare la tabella velocità/rumore
- [ ] Prova Archimede in etanolo su spezzoni dritti già scansionati (verifica indipendente del gauge)
- [x] ~~Ricontrollare l'interasse dei fori della scheda sensore~~ → **chiuso 25/10/2026** col disegno quotato del modulo (`immagini/516cwokwrwL._AC_SX679_.jpg`): scheda 25 × 24, fori Ø2 interasse **21** × passo 6.5, 2 mm dai bordi, chip 8.5 dal lato corto. Coerente con `sensor.stl` e con le asole 20–21.2.
- [ ] Pezzo unico da ristampare (mensola + slitta v2 + sede laser v3 + fondo guide J + zona encoder per le due ruote + linguette anti-gioco delle forcelle + guide dello sportellino, 28–30/10/2026) — stampare anche slitta, sportellino e piastrina girevole della gola d'uscita; i 2 tappi dei blocchi guida (foro stelo Ø5.2) sono facoltativi — prima confermare i fori di fissaggio della scheda sensore
- [ ] Includere `master_razorgauge/gauge_align.inc` nello sketch (3 righe in ALLINEAMENTO_LASER.md) e compilare
- [ ] Misurare lo spot del laser a 5–10 cm (serve ≥ ~1.3 mm per i cavi da 3 mm)
- [x] `MEAS_OFFSET_CM` = 2.800 cm da CAD nel master 0.5.5 — [ ] verifica al collaudo (segno sulla linea)
- [x] (master 0.6.0: corretto, slave invariato) Decidere se correggere nel master la conversione GOTOPOS verso lo slave (lo slave usa 30 impulsi/cm fissi; con PPC calibrato ≠ 30 il GOTOPOS si ferma nel punto sbagliato della stessa percentuale). Proposta: inviare `cm × PPC_attivo / 30`, solo nel master
- [ ] Acquistare: transistor, filtro ND OD 2–3 (solo se il sensore satura), passabanda 650 nm (~12×6×1 mm, sul chip), spine calibrate 0.5 / 1.5 / 2.0 / 2.5 / 3.0 mm
- [x] Ordinare la stampa MJF (stl/) — in stampa dal 4/10/2026
- [ ] Primo collaudo: compilare, flash, WiFiManager (AP "DiametroLinea_Setup", pwd 12345678), prenotazione DHCP, `gauge_dark` + `gauge_ref` senza cavo, collimazione, calibrazione con spine, verifiche al banco
- [ ] Collaudo laser vs calibro: stessa coda passata due volte (sistema vecchio 0.4.22 col calibro, poi sistema nuovo col RazorGauge), export CSV da `/export`, confronto per cm. Atteso rapporto calibro/laser ≈ 0.92–0.93 e STABILE lungo la coda (non uguaglianza)
- [ ] Confermare i diametri delle spine (domanda lasciata come commento nel documento)

## Sviluppi futuri (decisi di rimandare)
- **Velocità di scansione** (6/10/2026, non implementato per scelta): oggi 2 cm/s, limite ereditato dal calibro. Il firmware registra 1 punto/cm; il RazorGauge fa ~1 misura ogni 35 ms (8 letture) e il punto è la mediana delle ultime 7 misure (~0.25 s). **[25/10/2026: probabilmente ottimistico — con 2 letture ADC/pixel a ~43 µs servono ~90 ms per misura e ~0.6 s per punto; vedi sezione 25 ottobre, tabella da rifare coi tempi misurati.]**
  | Velocità | Media | Cavo per punto | Rumore atteso |
  | --- | --- | --- | --- |
  | 2 cm/s (oggi) | 8 × 7 | 0.5 cm | ±3–5 µm |
  | 4 cm/s | invariata | 1 cm | ±3–5 µm |
  | 8–10 cm/s | 4 × 5 | ~0.8 cm | ~±5–7 µm |
  | > ~16 cm/s | — | — | limite motore (FAST 12000 Hz) |
  Coda da 30 m: 25 min a 2 cm/s, ~12 a 4 cm/s, ~5 a 10 cm/s. Da toccare: `TARGET_SCAN_SPEED_CMS` (master), limite `SETHZ` 200–3000 Hz (slave, 3000 Hz ≈ 4 cm/s), `GAUGE_FRAMES_PER_MEAS` / `GAUGE_BUF_SIZE` (master). Idea: renderli impostabili dall'app WPF con comandi. Verificare al collaudo le vibrazioni laterali del cavo nella guida.

## Scheda controller (RazorBoard) — in corso
Cartella `scheda/`. Stato: **schema + layout PCB v0.1 completati** (175 × 125 mm, 2 strati, tutto a foro passante). DRC KiCad: 0 errori, 0 connessioni mancanti. Gerber + foratura in `scheda/produzione/RazorBoard_gerber.zip`. Non ancora ordinata.
- Specifiche decise: ingresso 24 V (fusibile 5x20 1A, 1N5822, TVS P6KE33CA) → Traco TSR 2-2450 (5 V 2 A) con jumper per 5 V esterno; zoccoli per due ESP32 DevKit V1 30 pin (master e slave, WROOM-32 — lo slave S3 è stato sostituito da un DevKit V1 CH340C), file a 25.4 mm; 1N5819 in serie al VIN di ciascun modulo.
- Encoder LPD3806-600BM-G5-24C (NPN OC, 5 V): pull-up 4.7k a 3.3 V, RC 1k/10nF, 74HC14 a 3.3 V (doppia inversione) → **GPIO32/33** (non più 12/13: cambiare ENCODER_DATA_PIN/CLOCK_PIN nel master quando si passa alla scheda).
- TB6600 a catodo comune: 74HCT245 a 5 V, R 100 ohm in serie, LED su PUL/DIR/ENA; ENA con pull-up (motore libero all'accensione). Morsetto con +5V per eventuale anodo comune. Il TB6600 si alimenta direttamente dal 24 V.
- RazorGauge: morsetto 8 poli (3V3, GND, SI, CLK, AO, LASER+, LASER-, calza), R serie 100 ohm, clamp 1N4148 su AO, 2N7000 per il laser, jumper 3.3/5 V per il laser. Cavo schermato max 50 cm.
- Pulsanti SCAN/FAST_S/FAST_O (slave) e WIFI_RST (master) a bordo + morsetto, pull-up 10k, RC 1k/100nF.
- UART master↔slave su pista con R 470 ohm, header debug.
- Montaggio: solo PCB, componenti a foro passante saldati a mano. Ingombro libero.
- Netlist dello schema verificata identica alla netlist sorgente (`scheda/script/board_def.py`); schema rigenerabile con `script/gen_sch.py`.
- Slave attivo 0.6.7 su ESP32 classico: PUL/DIR/ENA GPIO25/26/27, pulsanti GPIO32/33/34, UART GPIO16/17 e diagnostica Wi-Fi → `slave/slave.ino`. La versione S3 precedente è storica e non va usata al posto dello slave attivo.
- Master laser (1.0.0-alpha): `#define USE_RAZORBOARD 1` (scheda, encoder 32/33). Per tornare al vecchio cablaggio volante (encoder 12/13) mettere 0.
- Da verificare: interasse file del nuovo slave CH340C (atteso 25.4 mm), dimensioni dei moduli per la serigrafia.
- Layout: moduli con USB sul bordo superiore, aree senza rame sotto le antenne, morsetti su bordo inferiore (encoder, RazorGauge, TB6600, pulsanti) e sinistro (24 V, 5 V ext), pulsanti a destra, fori M3 agli angoli; piste di potenza 1 mm, segnali 0.4 mm, piani GND su entrambi i lati. Sbroglio con Freerouting 1.9; pipeline rigenerabile con `scheda/script/run_all.sh` (KiCad 7 + Java).
- Viste 3D: `scheda/immagini/RazorBoard_3D_iso/top/morsetti/retro.png` (texture reale dei layer + modelli semplificati dei componenti; script `scheda/script/render3d.py`, pyvista). Ingresso fili dei morsetti verso il bordo scheda.
- Prossimo passo: revisione visiva (aprire RazorBoard.kicad_pcb in KiCad 7+), verifica del verso d ingresso fili dei morsetti, ordine PCB.

## Scheda sensore TSL1401CL v1 (29/10/2026; fori definiti 31/10/2026) — PRONTA PER L'ORDINE
Cartella `scheda_sensore/` (KiCad 7 generato da `script/`: `sens_def.py` unica fonte, `run_all.sh` rigenera tutto). Sostituisce il modulo Hiwonder sulla slitta v2 del pezzo unico.
- 24 × 18 mm, 2 strati, 1.6 mm, tutto SMD lato TOP, montaggio JLCPCB (Economic). TSL1401CL **C2802316** Extended, montabile da JLCPCB **con pre-ordine** (verificato su jlcpcb.com il 29/10); 100 pezzi LCSC a ~21.82 $.
- Circuito: TSL1401CL a 3.3 V, 100 nF + 10 µF, R 100 Ω su SI/CLK, carico 330 Ω su AO; buffer LMV321 (C7972) con offset: **Vout = 0.958·AO + 0.154 V** (sopra la zona morta ~70 mV dell'ADC ESP32); 100 Ω in uscita. Connettore JST GH 6 poli a ingresso laterale (C133065): 1 3V3, 2 GND, 3 SI, 4 CLK, 5 AO, 6 calza = J5 pin 1–5, 8.
- Footprint dal datasheet (fig. 9/10): origine = centro della linea di pixel (0.305 dal centro del package verso i pin 5–8), al centro scheda = asse laser; pixel 1 verso il fronte. Il CPL usa il centro del package.
- Lato ruota libero (fori), lato rullo: sotto la guida J solo 0603; U2 a 0.53 mm (diagonale) dallo spigolo della guida J anche in estrazione.
- DRC 0 errori / 0 connessioni mancanti. **Da fare prima dell'ordine:** decidere i fori di fissaggio (ora 3 aree vietate provvisorie), rigenerare, controllare rotazioni U1/U2/J1 nell'anteprima JLCPCB. Note d'ordine in `scheda_sensore/NOTE_ORDINE_JLC.txt` (ENIG + maschera nera consigliati, 2–3 schede montate, remark MSL 5a).

- **Fori di fissaggio definiti (31/10/2026)**: 3 fori **NPTH Ø2.2** per **viti M2 × 5** autofilettanti nella slitta (non più lunghe: slitta 3.5 + PCB 1.6, sotto c'è la mensola), in **X 2.0 Y 14.0 / X 2.0 Y 6.0 / X 22.0 Y 14.5** (KiCad) = x torre ±10 (spostati di 0.5 verso l'interno rispetto alle posizioni provvisorie ±10.5: foro a 0.9 mm dal bordo invece di 0.4). Area senza rame Ø4.4 attorno (testa M2 Ø3.8). Aggiunti alla scheda già sbrogliata (tracce a ≥ 2.8 mm): `script/add_holes_s.py` + `script/fill_drc_s.py` (in `run_all.sh`). DRC: 0 errori elettrici, 0 collegamenti mancanti; 1 avviso di sovrapposizione delle aree di ingombro H3/J1 (solo disegno: ~0.5 mm tra testa della vite e connettore). Gerber con il file NPTH (3 fori), BOM e CPL invariati (17 componenti). Slitta aggiornata con i fori Ø1.7 alle stesse posizioni (verifica montaggio OK, teste fuori dal fascio Ø16). `NOTE_ORDINE_JLC.txt` aggiornato: stato PRONTA PER L'ORDINE.
- **Cavo saldato, niente connettore (31/10/2026, decisione di Stefano)**: tolto il JST GH; il cavo si salda su **5 piazzole passanti J1** (passo 2 mm, foro 0.8, bordo anteriore, nomi in serigrafia sopra): **1 3V3 → J5-1, 2 GND → J5-2, 3 SI → J5-3, 4 CLK → J5-4, 5 AO → J5-5**. **La calza del cavo schermato va SOLO a J5-8** sulla RazorBoard, dal lato sensore tagliata e isolata (niente anello di massa sul segnale AO). J1 non è nella BOM né nel CPL (JLCPCB monta 16 componenti, 9 righe). Scheda risbrogliata (Freerouting), vie di cucitura GND messe solo dove libere (`add_zones_s.py` ora controlla le distanze), DRC 0 errori / 0 collegamenti mancanti; sparito anche l'avviso H3/J1. Slitta: **scarico 0.8 mm sotto le piazzole** per le saldature/fili tagliati a filo; il cavo appoggia sulla slitta ed esce dall'incavo dello sportellino (come prima la spina). Verifica montaggio e lastre CNC OK. `NOTE_ORDINE_JLC.txt`, schema PDF e anteprima aggiornati.

## Scheda controller versione SMD (RazorBoard SMD v0.2) — alternativa alla v0.1
**4/10/2026: PCB SMD v0.2 ORDINATO a JLCPCB (montaggio SMD in fabbrica) con i file di `scheda_smd/produzione`. STL della torre (tower, lid, carriage) in stampa MJF.** La v0.1 THT non viene prodotta.
Cartella `scheda_smd/`. Stesso circuito della v0.1 (netlist identica, verificata su schema e PCB) con componenti SMD montati in fabbrica (JLCPCB).
- 150 × 95 mm (v0.1: 175 × 125), 2 strati, DRC 0 errori / 0 connessioni mancanti. Fori M3 agli angoli (4,4)(146,4)(4,91)(146,91).
- In fabbrica (61 pezzi, 23 righe BOM, tutti lato TOP): 0603 R/C, MLCC 0805/1206 al posto degli elettrolitici (5 V: 3 × 10 µF 25 V C15850, basic — ex 22 µF C45783), polyfuse 1812 SMD1812P050TF/30 (0.5 A hold, 30 V) al posto del fusibile 5x20, SS34 (ex 1N5822), SMBJ33CA (ex P6KE33CA), B5819W (ex 1N5819), 1N4148W, 2N7002 (ex 2N7000), 74HC14D, 74HCT245D (SOIC-20W), LED 0603 (verde KT-0603G C12624, giallo KT-0603Y C2287, rosso KT-0603R C2286 — sostituiti C72043/C72038 per scorte basse). Resistenze LED portate a 1k (ex 2.2k).
- A mano (THT): morsetti, zoccoli ESP32, Traco TSR 2-2450, pulsanti, jumper JP1/JP2/J7.
- Codici LCSC verificati sul sito JLCPCB (01/10/2026). File: `produzione/RazorBoard_SMD_gerber.zip`, `_BOM_JLCPCB.csv`, `_CPL_JLCPCB.csv`.
- Da controllare nell'anteprima JLCPCB prima di confermare: rotazione/pin 1 di U3, U4, Q1 e polarità di D1–D10 (le rotazioni KiCad a volte differiscono da quelle JLCPCB).
- Note tecniche (TB6600, calza, jumper) sulla serigrafia lato BOTTOM.
- Rigenerabile con `scheda_smd/script/run_all.sh` + `produzione.py` (percorsi di lavoro /home/claude/board_smd).

## Contenuto della cartella
| Cartella | Contenuto |
| --- | --- |
| VERIFICA.md | rapporto della verifica completa del 6/10/2026 (esiti, rischi, controlli al collaudo) |
| stl/ | RazorGauge_tower / lid / carriage — da stampare |
| dxf/ | piante e sezioni 1:1 |
| cad/ | RazorGauge.scad (sorgente parametrico), RazorGauge_dxf_views.scad, sensor.stl (modello scheda, serve per l'assieme) |
| master/, slave/, master_razorgauge/, gauge_esp32*/ | Firmware canonico attivo, firmware ottico preliminare e sketch di banco; versioni e schede in `FIRMWARE.md` |
| immagini/ | tavola posizione sensore, anteprime, coperchio con nome |
| scheda/ | progetto KiCad della scheda controller THT v0.1 (schema, BOM, librerie, script) |
| scheda_smd/ | RazorBoard SMD v0.2: progetto KiCad, file JLCPCB (gerber, BOM, CPL), immagini, script |
| strumenti/ | simulazioni Python (metodo ad area, energia impulso), script tavole/sezioni, script che genera il master dall'originale, versione pesante v1 della torre |
| Claude outputs/ | file originali forniti (master.ino 0.4.22, slave.ino) e copie precedenti |

## Comandi utili
- Rigenerare un pezzo: `openscad -D 'PART="tower"' -o RazorGauge_tower.stl cad/RazorGauge.scad` (PART = tower | lid | carriage | assembly)
- DXF: `openscad -D 'VIEWSET="tower"' -o RazorGauge_tower.dxf cad/RazorGauge_dxf_views.scad`
- Simulazioni: `python3 strumenti/sim_fresnel_metodo_area.py` (numpy, scipy, matplotlib)

## Per riprendere con Claude
Apri una nuova conversazione collegando questa cartella e scrivi: "Riprendiamo RazorGauge: leggi STATO_PROGETTO.md".

---
## Struttura in alluminio e ruota encoder (2026-10-13) — FILE DEFINITIVI PER L'ORDINE
Cartella `piastra_alluminio/`. Sorgenti: `layout.py` (assieme), `fori.py` (unica fonte di fori/linguette), `disegni.py` (PDF), `step_export.py` (STEP), `build_viewer.py`.
- Lastre 6 mm, Al 6061: piastra verticale 314×227, mensola 89×116, base 314×165, piastrina presa IEC 56×41 sul retro (bordo posteriore della base). Fissaggi con linguette nelle asole (22.4×6.2 R1, gioco 1.2) + viti svasate M3×12 nei filetti nel bordo (foro 10, filetto utile ≥8).
- Presa IEC C14 a vite: foro 27.6×19.6 R1 (dima 27×19), 2 × Ø3.4 interasse 40, cover all'interno con le stesse viti.
- Alimentatore 24 V 150 W (183×49): asole 3.5 mm in angoli opposti, interasse 175×35 → 4 fori M3 sulla base (B14–B17, entrambe le diagonali).
- Pulsanti Ø12 (filetto 12 mm): fori passanti Ø12.2, dado + controdado.
- Staffa NEMA: asole 4.2×30 a 30 mm verificate col disegno; asole mensola 4.5×14 a croce (tensione cinghia ±5).
- `cnc/`: 5 STEP + 5 PDF + `NOTE_PREVENTIVO.txt`; `RG_preventivo_cnc.zip`, `cnc_per_pezzo/*.zip`. `VITERIA_E_MONTAGGIO.txt` = viteria e sequenza.
- Preventivo JLCCNC (prima delle ultime modifiche ai fori): piastra 42.22, base 31.63, piastrina 16.05, mensola 14.48 (sabbiatura + anodizzazione naturale), ruota 27.96 (senza finitura) = 132.34 € + spedizione/IVA.
- ERRORE NOTO nel pezzo unico già stampato: parete encoder a X 4.2–7.2 (nell'originale X 0–3) → la ruota originale con mozzo resta 5 mm avanti. Soluzioni: ruota girata + Loctite 641, mozzo accorciato a 6 mm, oppure ruota su misura `RG_ruota_encoder` (Al, Ø63.66 ±0.10, disco pieno, mozzo Ø18×6.78, foro Ø6 6.01–6.03, 2 grani M3; montaggio 10.0 mm parete→cerchio, un grano sul piano dell'albero LPD3806). In una ristampa del pezzo unico riportare la parete a X 0–3. **Fatto nel pezzo da ristampare (30/10/2026)**: vanno bene sia la ruota originale sia quella CNC.
- Vista 3D sede encoder: `integrazione_profiler/Ruota_encoder_3D.html`.
- RazorBoard sulla piastra verticale, lato posteriore (componenti verso il retro), fori P9–P12 M3 filettati passanti, interasse 87 × 142, bordo superiore scheda a filo della piastra (USB in alto). **Distanziali scelti (26/10/2026): 4 × M3 maschio-femmina, filetto maschio 4 mm, OD 5, corpo 10 mm** (maschio ≤ 6 mm: davanti a P12 c'è il pezzo MJF); scheda fissata con viti M3×6 nella femmina. Va bene anche corpo 12 mm.
- RazorBoard SMD (già ordinata): U1 TRACO TSR 2-2450 da saldare a mano, pin 1 sul pad quadrato (corpo 14 mm, sporge ~1 mm dalla serigrafia TSR-1: ok). D2 SMBJ33CA protegge poco il TSR (max 36 V): eventuale sostituzione a mano con SMBJ28A (stesso SMB). Accendere dal lato 220 V con i 24 V già collegati, oppure aggiungere 22–47 µF/50 V elettrolitico sui poli di J1.

### 30/10/2026 - Scheda sensore: serigrafie in inglese, file d'ordine JLCPCB rigenerati
- Serigrafie sotto: "LATO RULLO" -> "ROLLER SIDE"; "FRONTE ->" -> "<- FRONT" (la freccia prima puntava dalla parte opposta al fronte = bordo piazzole cavo). Aggiunto "JLCJLCJLCJLC" (numero d'ordine: "Specify a location").
- Gerber zip senza le mappe di foratura (solo PTH/NPTH .drl). DRC 0 errori / 0 non collegati. BOM/CPL invariati (16 componenti, 9 righe).
- LCSC 30/10: C2802316 TSL1401CL 100 pz a magazzino, 21.82 $ (1+). Procedura d'ordine passo passo in scheda_sensore/NOTE_ORDINE_JLC.txt.

### 31/10/2026 - Slitta sensore: 1 vite + chiavetta di centraggio (richiesta di Stefano: le 2 viti M3 erano a 5.3 mm, teste quasi a contatto)
- Prima: 2 viti M3 x 8 a Z 12.55 (svasata) e Z 7.25 (cilindrica), costrette tra X ~38 (accesso dall'alto davanti al coperchio) e Z <= ~15 (sotto, la mensola e' scavata per la ruota e per il canale del cacciavite).
- Ora: UNA vite M3 x 8 svasata a filo (X 38.12, Z 9.0) in un inserto a caldo M3 (Ø4 x 6) + **chiavetta** 6 x 3 x 1.8 sotto la slitta (X 34-40, Z 19.5-22.5, lato ruota) in una **cava 3.2 x 2.0 aperta sul fronte** della mensola (invito 45° all'imbocco). Si infila in orizzontale come prima. Vincoli: quota = appoggio piano; lungo la coda di topo e rotazione = linguetta (dietro) + chiavetta (davanti, 12 mm dalla vite); X e serraggio = vite nel foro Ø3.2.
- `cad/FlylineProfiler_RazorGauge.scad`: TR_SCREWS = [[15.9, 12.55, 1]], nuovi TR_KEY / TR_KEY_SLOT (costola in sensor_tray, cava in column_v3). `build_sportello.py`: tolto l'incavo per la testa della vite cilindrica (Z 3.9-10.6). `make_assembly_profiler.py`, `verifica_finale_profiler.py` (nuovo controllo J: chiavetta, gioco 0.10, inserimento/estrazione 45 mm libero, parete della cava >= 1.35 mm).
- Verifica montaggio: 42 OK, 0 problemi (`integrazione_profiler/verifica_montaggio_31-10.txt`); lastre CNC: TUTTO OK (`verifica_piastre_cnc_31-10.txt`). Pezzo unico 121.95 cm3, slitta 2.72, sportellino 6.93, kit 148.9 cm3. **Scheda sensore invariata** (vite e chiavetta fuori dalla scheda, X > 34.2).
- Minuteria: inserti M3 da 3 a 2 (1 slitta + 1 piastrina), 1 sola vite M3 x 8 svasata per la slitta. Disegno `integrazione_profiler/slitta_fissaggio.png`, lista `ORDINE_MJF_E_MINUTERIA.txt`.
- **Inserti a caldo verificati per il montaggio (31/10/2026, richiesta di Stefano)**: pareti attorno ai fori Ø4 troppo sottili per il godronato (mensola 1.35 mm verso il fronte, braccio d'uscita 1.4 mm verso la fine del pezzo). Aggiunte due borchie cilindriche: mensola r 4.4 attorno all'inserto (fronte a X 42.52, a filo della slitta, sotto il piano) -> parete 2.35 mm; braccio d'uscita r 4.6 (Y 63.8-69.9, fino a Z 84.6, dentro il contorno della piastra) -> parete 2.55 mm. Punta del saldatore in asse dall'alto libera (cilindro r 3.5 per 40 mm) per entrambi; ordine: inserti PRIMA di coperchio, slitta e piastrina. Nuovo controllo K in `verifica_finale_profiler.py`. Verifica montaggio 44 OK / 0 problemi, lastre CNC TUTTO OK. Pezzo unico 122.02 cm3, kit 149.0 cm3.
- **01/11/2026 (Stefano): spigoli della faccia posteriore del pezzo unico VIVI** (in appoggio sulla piastra in alluminio). Tolto lo smusso 0.6 a gradini sul perimetro posteriore (`build_profiler.py`, smussi di stampa punto 2); i raccordi R3 degli angoli del contorno ora vanno a tutto spessore (prima partivano da X 0.6). Impronta posteriore da 6656 a 6963 mm2, identica alla sezione a X 1.5 (nessuno smusso). Restano solo gli smussi sulla faccia anteriore libera. Verifica montaggio 44 OK, lastre CNC TUTTO OK (impronta dentro la piastra). Pezzo unico 122.12 cm3, kit 149.1 cm3. Regola: niente smussi sugli spigoli che toccano la piastra.
- **01/11/2026 (Stefano): braccio d'uscita (mensolina sopra la sede encoder) con gli spigoli smussati come il resto.** La faccia di testa (Z 83.43) aveva spigoli vivi mentre gli spigoli lungo Z sono raccordati R0.5: smusso 0.5 a gradini sul perimetro della faccia di testa (sopra, fronte, sotto, labbri della gola), esclusi la gola (ha gia' il suo smusso d'uscita) e lo spigolo sulla faccia posteriore (vivo, da X 0.5). Borchia del perno della piastrina con smussi 0.5 sopra e sotto. Faccia posteriore invariata (6963 mm2). Verifica montaggio 44 OK, lastre CNC TUTTO OK. Pezzo unico 122.11 cm3. Immagine `integrazione_profiler/braccio_uscita_smussi.png`.
- **02/11/2026: STL riparati per il service** (il service segnalava STL da riparare, soprattutto il pezzo unico). Il pezzo unico era chiuso ma aveva 581 spigoli < 1 micron e 519 triangoli di area quasi nulla lasciati dai booleani (coperchio: 24 spigoli < 1 micron). Nuovo `strumenti/ripara_stl.py` (manifold3d simplify 0.001 mm + fusione vertici 0.0012 mm + controlli: chiuso, normali, 0 autointersezioni, 0 non-manifold, 0 microspigoli, 0 facce nulle, scostamento <= 0.001 mm). Applicato a tutti gli 8 file del kit; da lanciare su ogni STL prima dell'invio al service. Report `integrazione_profiler/controllo_stl_service.txt`. Verifiche dopo la riparazione: montaggio 44 OK, lastre CNC TUTTO OK.
- **02/11/2026: scheda sensore verificata sul datasheet del componente acquistato (C2802316, ams TSL1401CL v1-01, `scheda_sensore/C2802316_ams_TSL1401CL_datasheet_v1-01.pdf`)**. Pinout, package, linea di pixel (0.305 verso i pin 5-8, 0.22 sotto la faccia), passo e piazzole: OK, tranne **la piazzola del pin 1 (1.4 mm) che era allungata verso l'esterno: il datasheet (fig. 18) la allunga verso il pin 2** -> spostata di 0.6 mm (footprint + scheda, `script/gen_lib.py`), spostato un tratto di pista GND vicino; DRC 0 errori / 0 non collegati; CPL e BOM invariati; Gerber rigenerati. Remark JLCPCB aggiornato: MSL 5a, eventuale bake SOLO 60 C x 24 h (datasheet), reflow max 260 C. **Nota firmware (altra sessione)**: a VDD 3.3 V il TSL satura a 2.5-2.8 V -> all'ADC fino a ~2.84 V dopo il buffer, ma l'ADC ESP32 a 11/12 dB e' lineare solo fino a ~2.45 V: tenere il bianco sotto ~2.3 V con impulso laser / tempo di integrazione. Clock 5 kHz - 8 MHz, tint min 33.75 us, esercizio 0-70 C.
- **02/11/2026 (Stefano): sede del laser Ø9.03** (laser misurato Ø8.97 -> gioco 0.03 per lato; era Ø9.00). `cad/RazorGauge.scad`: LAS_BORE = 9.03 misurato sui PIATTI del poligono a 96 lati (diametro ai vertici LAS_BORE_V = 9.035; prima il Ø9.00 ai vertici dava 8.995 sui piatti). Controllo in `verifica_finale_profiler.py` ora su 48 direzioni. Pezzo unico rigenerato e riparato (ripara_stl), verifica montaggio 44 OK, lastre CNC TUTTO OK. Coperchio e carrello invariati.
- **02/11/2026: stampa MJF da PolyD (polyd.com, HP MJF, Rimini), adattamento alle loro linee guida** (tolleranza +/-0.3 fino a 100 mm; gioco tra pezzi da montare >= 0.4 con +/-0.2 per pezzo; scritte >= 1 mm; pareti <= 10 mm). Applicato (scelta di Stefano): cava della chiavetta 0.2 per lato (era 0.1, TR_KEY_SLOT), sede della linguetta della slitta 0.2 per lato (era 0.15); scritta RazorGauge del coperchio e logo dello sportellino incisi 1.0 mm (erano 0.6; sotto restano 1.0 mm); tasca di alleggerimento chiusa dal basso nella mensola (X 9-20.5, Z 5.5-11.5, Y 46.5-52): spessore massimo del pezzo da 11.9 a ~10.4 mm (solo punti). Verifica montaggio 44 OK, lastre CNC TUTTO OK, STL riparati. Pezzo unico 121.76, coperchio 8.16, sportellino 6.87, kit 142.9 cm3 (148.6 con i tappi). Colore: nero standard.
- **02/11/2026: PolyD segnala parti sotto 1 mm nel pezzo unico -> corrette** (`integrazione_profiler/spessori_pezzo_unico_02-11.txt`, misura con `strumenti/spessori_minimi.py`). Da 78.5 a 0.15 mm2 sotto 1 mm (restano solo punti sugli spigoli degli smussi). Modifiche: cava chiavetta 1.6 profonda e chiavetta 1.4 (TR_KEY/TR_KEY_SLOT; sotto la cava 1.26 mm); fondo della gola d'uscita tolto fino a Z 62.6 (era 0.56 mm sopra lo scarico ruota; la linea li' appoggia sulla ruota); ENC_FR 18.8 (anello encoder 1.18 mm); incavi di scatto dello sportellino passanti su tutta la testa delle guide; niente smusso anteriore vicino ai fori M3 a Y 3; tolte pellicole (soffitto gola, alette orecchie rullo, gradino scarico ruota 24.7, smussi del braccio). Verifica montaggio 44 OK, lastre CNC TUTTO OK. Pezzo unico e slitta rigenerati, kit 148.7 cm3 (con tappi). Possibile prossima segnalazione: creste sottili tra le lettere incise (coperchio/sportellino), inevitabili con lettere piccole incise 1 mm.

### 03/11/2026 - TERMINOLOGIA (precisazione di Stefano): verso della coda di topo
- La coda di topo **ENTRA dal lato ruota** (estremita' Z+ del pezzo unico, Z ~83.4, braccio sopra la sede dell'encoder), passa sulla ruota encoder, poi sotto il laser, tra i rulli, ed **ESCE dal lato rullo inferiore** (Z-).
- Quindi quelli che nelle note dal 31/10 al 02/11 sono chiamati "braccio d'uscita", "gola d'uscita", "foro di uscita", "piastrina d'uscita" sono in realta' **braccio / gola / foro / piastrina d'INGRESSO**. I nomi dei file restano quelli storici (`FlylineProfiler_RazorGauge_piastrina_uscita.stl`, `strumenti/build_piastrina_uscita.py`) per non confondere gli ordini gia' caricati.
- Verificato che il verso non cambia nulla nel progetto: lo smusso all'estremita' Z 83.4 e' l'invito d'ingresso (giusto), la rampa del fondo sale verso la ruota, lo spigolo a Z 62.6 (fine del fondo della gola, verso la ruota) e' raccordato; il controllo della linea (filo teso su ruota e fondo) non dipende dal verso.
- **03/11/2026: file rinominati** (nulla era ancora caricato in modo definitivo): `FlylineProfiler_RazorGauge_piastrina_uscita.*` -> `..._piastrina_ingresso.*` (anche in `kit_stampa_stl`), `strumenti/build_piastrina_uscita.py` -> `build_piastrina_ingresso.py`, parte `piastrina_ingresso` nell'assieme e nelle verifiche; testi delle verifiche con "braccio/gola d'ingresso". Verifica montaggio 44 OK. **Da cancellare a mano sul PC**: `..._piastrina_uscita.*` (integrazione_profiler e kit_stampa_stl), `strumenti/build_piastrina_uscita.py`, `..._tappo_laser.*`, `..._tappo_uscita.*`.

## 03/11/2026 - Sensore TSL1401CL (C2802316): approvvigionamento
- Primo pre-ordine JLCPCB di 2 pezzi ANNULLATO e rimborsato: il fornitore esterno vuole MOQ 15.
- Verificato: il TSL1401CL e' **fuori produzione** (ams "Discontinued", scorte passate a Rochester Electronics); anche il successore indicato TSL1401CCS e' discontinued. LCSC a magazzino 0.
- **Ripreso pre-ordine JLCPCB da 15 pezzi, pagato 76 EUR** (~5 EUR/pz). I pezzi vanno in "My Parts Lib": 2 per l'ordine PCBA (qty 2), 13 restano di scorta nel magazzino JLCPCB per ordini futuri. Il file della scheda NON cambia.
- Alternativa futura (RazorGauge v2): Hamamatsu S9226-04 (in produzione), 1024 px da 7.8 um su 7.99 mm, 3.3-5 V, uscita analogica con buffer, max 200 kHz (~5 ms/riga). Richiederebbe nuova scheda, adattamento ADC e firmware; non su JLCPCB/LCSC.

## 03/11/2026 - Braccio d'ingresso: raccordi tutti R0.5 tondi
- Stefano: gli smussi della mensola d'ingresso (dove c'e' la piastrina) non erano tutti uguali; preferisce il raccordo dell'STL originale (R0.5 tondo sugli spigoli lungo Z).
- `strumenti/build_profiler.py`: la testata del braccio (Z 83.43) passa dallo smusso a gradini 0.5 a un **raccordo tondo R0.5** (sfera fatta scorrere sul profilo, minkowski con manifold3d), stesse esclusioni (faccia posteriore X 0-1 viva, blocco sotto, gola col suo invito); **spigoli alti della gola aperta** (Z 77.8-fine) raccordati R0.5 (prima vivi); **borchia del perno** con raccordi R0.5 sopra e sotto (prima smusso dritto).
- Volume invariato (121.87 cm3). STL riparato e pulito; verifica montaggio 44 OK; piastre CNC TUTTO OK; area sotto 0.98 mm da 0.15 a 0.05 mm2.
- Aggiornati: pezzo unico STL/3MF (anche in kit_stampa_stl), kit_stampa STL/3MF, assieme, visualizzatore 3D, `braccio_ingresso_raccordi.png`.
- Restano a gradini 0.6 gli smussi del perimetro anteriore della piastra (tutto il contorno), non toccati.
- **03/11/2026 (2): TUTTI gli smussi a gradini -> raccordi tondi R0.5** (Stefano). Pezzo unico: perimetro della faccia anteriore (prima 0.6 a gradini), ora R0.5 da minkowski; tolta anche l'esclusione vicino ai fori M3 a Y 3 (con R0.5 restano >= 1 mm: area sotto 0.98 mm ora 0.01 mm2). Coperchio (`smussi_coperchio_carrello.py`): perimetro della faccia esterna R0.5 (prima 0.6 a gradini). `ripara_stl.py` fa fino a 3 passate. Volumi: pezzo unico 121.92, coperchio 8.20 cm3. Montaggio 44 OK, piastre CNC TUTTO OK. Restano smussi dritti 45 gradi (non a gradini): carrello, tappi guida, spigoli verticali dei blocchi guida, slitta. Immagine: `raccordi_R05.png`.
- **03/11/2026 (3): gola della mensola d'ingresso rifatta UNIFORME** (Stefano: non uniforme, difetti). Prima: gola originale larga 3.0 (Z 60.5-78.5) + foro allargato a 3.6 solo sotto Y 69.0 (sbalzo delle pareti in Z 69-78), fondo con due pendenze, gradino 0.05 dove era stato tolto il soffitto, raccordo degli spigoli alti che non tagliava (segno invertito). Ora in `build_profiler.py`: riempita e ritagliata come una sola gola aperta in alto, larga 3.6 (X 20.42-24.02), spigoli del fondo R0.6, fondo a pendenza unica da Y 66.78 (Z 62.6, come l'originale: sotto restano >= 1 mm) a Y 65.30 (Z 83.43), invito 0.4 all'imbocco, spigoli alti R0.5 per tutta la lunghezza. Verifiche: 44 OK (linee Ø0.5/2/3 libere, piastrina TU OK), piastre CNC TUTTO OK, area sotto 0.98 mm 0.01 mm2. Immagine `gola_ingresso_uniforme.png`.
- **03/11/2026 (4): finestre ad arco della zona encoder rifatte** (Stefano: confronto foro Ø42 piastra CNC / pezzo). Foro Ø42 centrato sull'asse (scarto 0.00), encoder Ø38.2 con 1.9 di gioco: OK. Le 4 finestre originali r 20-26 (servono solo a risparmiare materiale) cadevano nel foro Ø42 solo per 1 mm -> da dietro 4 fessure a mezzaluna. Ora richiuse e rifatte r 21.5-27.3 (stessi settori, angoli R1, lontane 1 mm dalla base della mensola): nel foro Ø42 restano solo foro centrale Ø22 e 6 fori viti; davanti le finestre sono aperte e il fondo e' l'alluminio. Pezzo unico 121.83 cm3 (prima 121.91). 44 OK, CNC TUTTO OK. Immagine `foro_encoder_piastra_vs_pezzo.png`.

## 04/11/2026 - Controllo approfondito prima della stampa MJF
- Kit sul PC = sorgenti rigenerati (8 file + kit .stl/.3mf). STL tutti puliti. PolyD: pareti, spessori max, scritte, giochi, fessure: OK (eccezioni grafiche note).
- Correzioni nel pezzo unico (`build_profiler.py`): smusso 0.65 a filo sotto la radice delle guide dello sportellino (prima tacca 0.35, blocchi lato rullo e lato ruota, tratto basso e spalla alta); vecchio foro (Y 57.97, Z 18.67) richiuso tutto e sede della linguetta della slitta ritagliata (prima tasca cieca 1.5 e rialzo 0.19). Pezzo unico 121.84 cm3. 44 OK, CNC TUTTO OK.
- Rapporto: `integrazione_profiler/CONTROLLO_PRE_STAMPA_04-11.txt`. Aperti: vite del perno della piastrina; file obsoleti da cancellare sul PC.
- **05/11/2026: 8 fori di fissaggio pezzo unico -> piastra a Ø3.6** (prima 3.3-3.4), per la tolleranza MJF +/-0.4% oltre 100 mm (Stefano valuta JLC3DP: molto piu' economico, MJF PA12 solo grigio naturale). Pareti >= 1.19, 44 OK, CNC TUTTO OK, pezzo unico 121.76 cm3. Stampa in GRIGIO (scelta di Stefano): sportellino e coperchio eventualmente da tingere/verniciare di nero se la luce ambiente disturba. Inserti a caldo a mano (regole di inserimento JLC3DP non applicabili: parete >= 3, zona piana 14 x 14).
- **05/11/2026: perno della piastrina d'ingresso STAMPATO** (Stefano: niente vite a spalla). Braccio: borchia piena (tolto l'inserto), perno Ø4.0 alto 2.0 con raccordo alla base, foro Ø1.7 per vite M2 x 5 autofilettante + rondella M2 larga Ø6 stretta sulla testa del perno. Piastrina: foro Ø4.3 + smusso 0.4 sotto. Assieme: parte `vite_perno_piastrina` (era `vite_spalla_piastrina`); verifica K2 nuova. 44 OK, CNC TUTTO OK. Minuteria: 1 solo inserto (slitta), 4 viti M2 x 5, 1 rondella M2 Ø6. Scartato il rivetto filettato M4 sotto la slitta (sportellino subito sopra la vite; svasata M4 non entra nella slitta).
- **05/11/2026: sportellino, difetto nella gola del logo sotto la R** (segnalato da Stefano): nel PDF la linea curva ha una fessura bianca di ~0.07 mm dove si uniscono due tratti -> nella gola restava una lamella sottile di materiale. `build_sportello.py`: chiusura morfologica 0.1 solo sulle parti lunghe del logo (linea curva e trattini); lettere invariate. Volume invariato 6.87 cm3; S1-S5 OK, 44 OK. Immagine `sportello_logo_gola_R.png`.

## 05/11/2026 - PEZZI MJF ORDINATI (versione CONGELATA)
- Stefano ha ordinato la stampa MJF (PA12 grigio) dei file in `integrazione_profiler/kit_stampa_stl/`: pezzo_unico (3 080 284 byte, 121.85 cm3), coperchio, sportello_luce (108 984 byte), carrello, slitta_sensore, piastrina_ingresso (135 684 byte). Tappi guida gia' stampati in grigio.
- Da qui questi STL sono CONGELATI: nessuna modifica senza decidere esplicitamente una ristampa. Eventuali correzioni dopo il montaggio vanno annotate come "revisione 2".
- In attesa: pezzi MJF; chip C2802316 (15 pz, stato "purchasing" su JLCPCB) per l'ordine PCBA della scheda sensore (2 schede).

## 08/11/2026 - Scheda sensore: ordine PCBA
- Chip C2802316 arrivati in My Parts Lib (15). Verifica scheda vs pezzi MJF / assieme: tutto coerente (`scheda_sensore/verifica_scheda_vs_mjf_cnc_08-11.txt`).
- Ordine PCB + montaggio (2 schede) fatto con Remark su MSL 5a (cottura solo 60 C x 24 h). Nell'ordine era "Confirm Parts Placement: No" e "No bake": chiesta al supporto l'anteprima di posizionamento (U1/U2) prima del montaggio.
- Modello 3D della scheda (solo visualizzazione) corretto: linea di pixel sull'origine del footprint (asse laser), package centrato sulle piazzole. Produzione invariata.
- Dettaglio di montaggio scheda/slitta: `integrazione_profiler/montaggio_scheda_slitta.png`.
- PROSSIMO: arrivo pezzi MJF + schede -> montaggio -> FIRMWARE (note gia' presenti: bianco < ~2.3 V all'ADC, dark/ref dopo ogni estrazione della slitta, frame a laser spento alternati, ruota CNC Ø63.66 = 200 mm/giro).

## 11-19/11/2026 - Hardware (sessione Cowork): scheda sensore in produzione, disegno di assieme
- Ordine PCBA JLCPCB SMT026110862413 (2 schede): anteprima di posizionamento verificata sul .kicad_pcb e confermata a JLC.
  U1 TSL1401CL (rot 180) pin 1 in alto a destra, fila 1-4 verso i condensatori; U2 LMV321 pin 1 in basso a sinistra.
  Il contorno della libreria JLC di U1 sembra sovrapporsi a R1-R3/C1: e' solo grafica (corpo reale 3.0 mm, 0.78 mm dai pad).
- Collegamenti: encoder LPD3806-600BM-G5-24C su J4 (rosso +5V, nero GND, verde A, bianco B, calza SH);
  pulsanti con LED su J6 (SCAN/F_S/F_O + GND comune), LED da alimentare a parte secondo la tensione (da misurare).
- Firmware (ipotesi da verificare): ~500 frame/s, laser alternato acceso/spento -> ~250 misure valide/s;
  un punto ogni 1 cm (come i .flp) agganciato all'encoder (120 conteggi/cm), media di tutte le misure del cm;
  velocita' standard proposta 50 mm/s (prove a 25/50/100/150). Taratura lunghezza con 2 segni di nastro a ~10 m
  rilevati dal sensore stesso (fattore k su 0.08333 mm/conteggio, salvato in NVS).
- Nuovo disegno: integrazione_profiler/RazorGauge_assieme_slitta_sensore_ruota.pdf/.png (A3, esploso, vista frontale
  quotata, distinta, sequenza di montaggio). Il PDF e' versionato (eccezioni .gitignore del 19/11), il PNG no.
- 19/11 incidente 99fa94b: la scrittura di STATO_PROGETTO dalla sessione Cowork (via ponte col PC) ha consegnato una copia
  vecchia del file (08/11) invece di quella aggiornata -> cancellate le righe core + coating, ripristinate in 581491b.
  Da ora la sessione Cowork: rilegge il file dal disco subito prima, aggiunge solo la sua parte, scrive con controllo
  della data di modifica e RILEGGE il file dopo la scrittura confrontandolo (hash) con quello voluto.

## 24/11/2026 - PEZZI MJF ARRIVATI E MONTATI: tutto OK. REVISIONE 2 - elenco delle modifiche (da fare solo a una futura ristampa)
- Stefano: pezzi MJF (JLC3DP, PA12 grigio) arrivati e montati, tutto OK.
- R2-1 Sportellino: gli scatti (chiuso / aperto +13) NON si sentono -> denti piu' consistenti.
  Oggi: dente sul nottolino BUMP 0.45 oltre la lastra (X 39.75), gioco lastra-testa guida 0.25 -> interferenza nominale
  solo 0.20 mm; incavo nella testa della guida profondo 0.35 (fianchi 30 gradi). Con la tolleranza MJF (+/-0.3) lo scatto sparisce.
  Proposta: BUMP 0.45 -> 0.8 (interferenza ~0.55) e incavi 0.35 -> 0.6 di profondita' (stessi fianchi inclinati, nessuno spigolo vivo);
  nottolino FIN_T 1.0 e lungo 8 mm invariato (PA12 flette abbastanza); verificare la forza con S1-S5 e la parete residua della testa
  della guida (oggi 1.5 mm, resterebbe ~0.9: eventualmente testa 1.5 -> 1.8 verso il fronte). File: build_sportello.py (BUMP),
  build_profiler.py (SH_DET_Y / _x0 incavi, SH_HEAD_X).
- R2-2 Sede del laser: Stefano ha dovuto ALESARLA (poco) per infilare il laser Ø8.97. Oggi LAS_BORE = 9.03 sui piatti
  (gioco 0.03 per lato, cad/RazorGauge.scad): i fori MJF escono piu' piccoli del nominale. Proposta: LAS_BORE 9.03 -> ~9.20
  (gioco ~0.1 per lato; il laser si blocca comunque con epossidica dopo l'allineamento). Se Stefano sa il Ø dell'alesatore
  usato, mettere quello. Aggiornare anche il controllo del laser in verifica_finale_profiler.py (oggi atteso 9.03).

## 24/11/2026 - Firmware per le schede RazorSensor: master 1.0.2-alpha (G_PIX_FIRST=2), compilazione master e slave OK, documentazione corretta
- master_razorgauge 1.0.1-alpha -> 1.0.2-alpha: G_PIX_FIRST 16 -> 2 (TSL1401CL nuovo della scheda RazorSensor, montato da JLCPCB,
  tutti i pixel buoni; il 16 escludeva i pixel 0-13 morti del vecchio modulo Hiwonder). G_PIX_LAST invariato (125).
- Pin verificati, invariati. Master: USE_RAZORBOARD 1, encoder 32/33, SI 26, CLK 27, AO 34, LASER 25, WIFI_RESET 14, UART RX 16 / TX 17.
  Slave 0.6.7: PUL 25, DIR 26, ENA 27, BTN_FAST_O 34, UART RX 16 / TX 17.
- Compilazione arduino-cli (esp32:esp32:esp32), niente caricato sulle schede:
  master_razorgauge 1 083 951 byte (82% di 1 310 720), RAM 54 688 (16%); slave 1 083 075 byte (82%), RAM 51 396 (15%).
  Librerie gia' installate: WiFiManager 2.0.17, WebSockets 2.7.2, FastAccelStepper 2.0.1.
- Doc corretta: PROCEDURA_PRIMO_AVVIO (titolo, master_razorgauge.ino al posto di master/master.ino, ESP32 Dev Module non S3,
  librerie slave, BOOT, rete "RazorGauge_Slave_Setup", note Hiwonder, sezione 1.0.2-alpha), FIRMWARE.md (versione + riga
  di compilazione), README (1.0.2-alpha).

## 25/11/2026 - Diagnosi scheda RazorSensor: segnale zero = U2 (LMV321) collegato con la piedinatura sbagliata -> comparatore bloccato
- Sintomo: sensore collegato, /gauge raw = 142 mV (pavimento dell'ADC) su tutti i 128 pixel, gauge_ref sale a 20000 us con
  picco 0. Catena ADC della RazorBoard OK (J5-5 a 3V3 -> 3155 mV). AO col tester: prima 0 V, poi 3.2 V DC. Pin del firmware OK.
- CAUSA (dai file di progetto, da confermare al banco): in scheda_sensore/script/sens_def.py U2 e' collegato come se fosse
  1 OUT / 3 IN+ / 4 IN- (piedinatura tipo MCP6001), ma l'LMV321IDBVR (C7972) e il simbolo KiCad usato hanno
  1 IN+ / 2 V- / 3 IN- / 4 OUT / 5 V+. Sul PCB quindi: OUT (pin 4) sta sulla rete VN, IN+ (pin 1) su AO_BUF, IN- (pin 3) su VP.
  AO_BUF e' collegato all'uscita tramite R8 10k (e verso l'ADC c'e' solo alta impedenza) -> IN+ = OUT: reazione POSITIVA.
  L'operazionale e' un comparatore con isteresi a due stati fissi: 0 V oppure ~3.2 V, indipendenti dalla luce
  (VP resta tra 0.08 e ~1.4 V e non riesce a ribaltarlo). Spiega sia la prima misura (0 V) sia la seconda (3.2 V),
  e il segnale nullo anche con 20 ms di laser. Sensore e laser non sono ancora stati provati davvero: il segnale non arriva all'ADC.
- Verifica col tester (scheda alimentata): pin 1 e pin 4 di U2 alla stessa tensione (0 V oppure ~3.2 V, piena scala), pin 3 ~0.08 V,
  C3 (VREF) ~0.148 V. Se lo stato e' 0 V, il valore non cambia illuminando il sensore.
- SOLUZIONI per le schede gia' montate:
  A) (giusta, mantiene l'offset +0.15 V) sostituire U2 con un operazionale SOT-23-5 con piedinatura 1 OUT / 2 V- / 3 IN+ / 4 IN- / 5 V+,
     rail-to-rail, 3.3 V, ~1 MHz: MCP6001T-I/OT (Microchip). Il PCB e' gia' giusto per quella piedinatura: nessun'altra modifica.
     Verificare sul datasheet del pezzo comprato la piedinatura prima di saldarlo.
  B) (prova rapida senza ricambi) togliere U2 e fare un ponticello da AO_RAW (lato di R3/R4 verso U1) alla piazzola 1 di U2 (AO_BUF):
     AO arriva all'ADC tramite R10 100R, senza offset (il buio cade sul pavimento ~142 mV dell'ADC, come col vecchio modulo).
     Carichi residui trascurabili: R8+R9 20k a GND e R4+R7 verso VREF, in parallelo a R3 330R.
  Per le prossime schede (rev 1.2): correggere sens_def.py (U2 pins {1: VP, 3: VN, 4: AO_BUF} tenendo l'LMV321, oppure BOM -> MCP6001
  tenendo il PCB) e rigenerare schema/PCB/produzione.
- Laser: resta da controllare a parte. LFD650-1-12 vuole 3-12 V; con JP2 su 1-2 (3.3 V) e' al limite minimo. Dopo aver sistemato U2:
  se il picco resta basso, JP2 su 2-3 (5 V). La prova "torcia nella gola, 20 ms" serve solo DOPO la correzione di U2.
- Firmware: nessuna modifica necessaria. Utile in futuro un comando gauge_laser on|off per l'allineamento (non fatto).

## 25/11/2026 - Diagnosi RazorSensor CONFERMATA al banco: U2 (LMV321) bloccato dalla piedinatura sbagliata
- Piedinatura verificata su tre fonti: datasheet TI SLOS263Y (ago 2023) Table 5-2, LMV321 DBV/DCK: 1 IN+ / 2 GND / 3 IN- / 4 OUT / 5 VCC+;
  LCSC C7972 = TI LMV321IDBVR; gerber prodotti (attributi del rame): U2 pin 1 = AO_BUF, 3 = VP, 4 = VN. Uscita vera (pin 4) -> R8 ->
  ingresso + (pin 1) = reazione positiva.
- Letture del master 192.168.1.239 (/gauge): fino alla misura n. 6514 tutti i 128 pixel a 142 mV (uscita U2 a 0 V); poi, dopo apertura
  dello sportello / contatto col puntale, n. 8733+ tutti a 3155 mV piatti (= stesso valore del ponticello J5-5 -> 3V3). Mai valori intermedi.
  Un sensore buono col buffer progettato non supera ~2.84 V e non da' 128 pixel identici.
- Tester (Stefano): U2 pin 1 - pin 2 = 3.2 V, pin 4 - pin 2 = 3.2 V (uscita e ingresso + uguali, stato alto bloccato). Spiega anche la vecchia
  misura di 3.2 V su J5-5 / D34 e la prima a 0 V (stato basso).
- Conclusione: la causa e' U2 collegato con la piedinatura sbagliata (errore di progetto: la verifica del 02/11 controllo' U1 sul datasheet,
  per U2 solo la rotazione, con l'ipotesi errata "pin 1 = OUT" in NOTE_ORDINE_JLC.txt riga 66). Sensore e laser non ancora provati.
- Soluzione senza rifare le schede: A) togliere U2 + ponticello R4 (piazzola AO_RAW) -> U2 piazzola 1; B) U2 -> MCP6001T-I/OT
  (1 OUT / 2 V- / 3 IN+ / 4 IN- / 5 V+, NON le versioni R o U). Disegno: scheda_sensore/script/disegna_rilavorazione_u2.py
  (immagine rilavorazione_U2.png, non in git). Prossimi ordini: solo BOM U2 -> MCP6001T-I/OT, gerber e CPL invariati.
- 25/11/2026: ordinato MCP6001T-I/OT da RS Components (marcatura vista: AA39 = MCP6001 I-temp, corretta). Datasheet Microchip
  DS20001733L / DS21733J, Table 3-1: MCP6001 SOT-23-5 = 1 VOUT / 2 VSS / 3 VIN+ / 4 VIN- / 5 VDD (= PCB); 1R e 1U NO.
  Al montaggio: pin 1 verso R4, controllo pin 2 = GND e niente corto 5-2; acceso: pin 1 ~0.15 V al buio e sale con la luce,
  poi gauge_dark + gauge_ref. Esposizione oggi bloccata a 20000 us (salvata dal gauge_ref fatto con U2 bloccato): laser acceso ~80%.

## 25/11/2026 - Encoder con la ruota CNC: verso invertito (master 1.0.3-alpha) e PPC calibrato 29.9787
- Prima corsa (goto 1500 con 1.0.2-alpha): la linea avanzava nel verso giusto ma l'encoder contava all'indietro -> goto senza fine,
  motore fermato a mano via "motor stop" a -1586 cm. Lezione: il monitor della corsa deve fermare il motore appena il conteggio
  va nel verso sbagliato o supera la destinazione (fatto nella seconda corsa).
- Firmware 1.0.3-alpha: #define ENCODER_REVERSE 1 (scambia INC/DEC dei fronti di A in setupPCNT, decodifica invariata). Commit 0db6e5e.
  Caricato su COM8 dall'IDE (con esptool da riga di comando il modulo non entrava in download: "Wrong boot mode 0x13").
  Verifica: ruota girata a mano in avanti -> ticks da 84 a 1421 (+).
- Calibrazione: linea con due segni a 1500 cm, resetpos, goto 1500 -> arresto a 1499.93 cm (44 998 impulsi), lunghezza reale
  1501 cm (Stefano) -> PPC = 44998/1501 = 29.9787 impulsi/cm (199.86 mm/giro, nominale 200). Salvato con setppc:29.9787 (EEPROM).
  Ruota vecchia: 30.21. Da fare: corsa di verifica (resetpos + goto 1500, il segno deve cadere sul riferimento).
- Corsa di verifica (PPC 29.9787, primo segno sul riferimento): goto 1500 fermo a 1498.97 cm (44 937 impulsi), al secondo segno
  mancavano 4 cm -> linea percorsa 1496 cm -> 30.038 impulsi/cm. Le due corse NON concordano (29.979 vs 30.038, 0.2%) a parita' di
  procedura; Stefano: la linea non scivola sulla ruota. Ipotesi aperte: ruota che slitta sull'albero (grani M3), allungamento della
  linea sotto tensione, impulsi persi (prova: 10 giri a mano = 6000 impulsi). Su richiesta di Stefano PPC riportato a 30.0000 (setppc:30).
- goto fermo ~1 cm prima: lo slave 0.6.7 fa fase 1 e fase 2 a passi contati con STEPS_PER_ENC = 25; con la ruota CNC il rapporto
  reale e' ~26 -> fase 1 finisce ~60 cm prima (creep lento ~2 min) e la fase 2 si ferma a fine passi senza conferma dell'encoder.
  Correzione proposta (slave, non fatta): fase 2 fino a conferma dell'encoder + STEPS_PER_ENC misurato.
- Slave 0.6.8 (correzione del goto): STEPS_PER_ENC resta 25 (stima per difetto = mai oltre il bersaglio), ma il goto si
  ripianifica sull'encoder: a fine fase 1, se mancano piu' di 8 cm, altro tratto veloce fino a 4 cm dal bersaglio; a fine
  fase 2, se l'encoder non e' entro 3 impulsi, altro tratto in creep. Max 10 ripianificazioni per goto, stop se l'encoder non si
  e' mosso dall'ultima (encoder guasto o linea che slitta). Compilato (82%), da caricare dall'IDE e provare con goto sotto monitor.
- Slave 0.6.8, prima del caricamento: velocita' della fase veloce del goto ridotta da 8400 a 6600 Hz (GOTOPOS_MAX_HZ = FAST_HZ*0.55), richiesta di Stefano.
- Prova slave 0.6.8 (PPC 30.0000, resetpos, goto 1500 sotto monitor): fase 1 ripianificata a ~1430 cm, creep finale, arresto a 1499.97 cm (44 999 impulsi dal reset, ~200 s) -> il goto ora arriva sul bersaglio. Segno a 1500 ancora 2.8 cm prima del riferimento -> linea percorsa 1497.2 cm -> 30.055 impulsi/cm. Tre corse: 29.979 / 30.038 / 30.055; le ultime due concordano (0.06%), la prima e' fuori.
- Stefano conferma che segno di partenza e segno dei 1500 sono letti sullo stesso riferimento -> PPC impostato a 30.0500 (setppc:30.05, EEPROM). Posizione ricalcolata 1497.5 cm (reale 1497.2). Da fare: corsa di verifica (rimettere la linea, resetpos, goto 1500: il segno deve cadere sul riferimento).
- Corsa di verifica a PPC 30.05: resetpos, goto 1500 -> arresto a 1499.93 cm (45 072 impulsi dal reset); segno dei 1500 oltre il riferimento di ~1 cm -> linea percorsa ~1501 cm -> 30.028 impulsi/cm. Quattro corse: 29.979 / 30.038 / 30.055 / 30.028 (media 30.025, dispersione +/-0.13% = +/-2 cm su 15 m): non e' piu' un errore di taratura ma dispersione da corsa a corsa, causa da trovare (prova dei 10 giri a mano, tensione della linea, grani della ruota).
- Decisione di Stefano (25/11): si lascia PPC 30.05 cosi' com'e'; la dispersione +/-0.13% fra corse resta nota e non indagata per ora (prova dei 10 giri a mano rimandata).
- 27/11/2026, quinta corsa (PPC 30.05, slave 0.6.8, comandi via WebSocket ws://192.168.1.239:81 con monitor di stop): resetpos, goto 1500 -> arresto a 1499.9 cm in ~202 s (fase veloce fino a ~1415, poi creep), nessuno stop di sicurezza; ~45 071 impulsi. Segno dei 1500 OLTRE il riferimento di 2.5 cm -> linea percorsa 1502.5 cm -> 29.998 impulsi/cm. Cinque corse: 29.979 / 30.038 / 30.055 / 30.028 / 29.998 -> media 30.020, dev.std 0.031 (0.10%), escursione +/-0.13%. Con PPC 30.05 la misura e' in media ~0.1% corta (30.02 centrerebbe la media), ma l'errore dominante resta la dispersione da corsa a corsa (+/-2 cm su 15 m), non la taratura.
- Nota firmware: a fine goto il master manda goto_status "completed":false, "reason":"stopped" anche se e' arrivato sul bersaglio (goToEncoderReached non viene impostato quando e' lo slave a concludere). Solo l'etichetta, la posizione e' giusta.
- 27/11/2026, prova dei 10 giri a mano (senza motore). Il conteggio grezzo non e' leggibile via WebSocket (readenc solo su Serial, master non su USB): trucco temporaneo setppc:5 + resetpos + scan_on -> i messaggi {"cm":N} danno impulsi = 5N..5N+4. Prima prova 1080 = 5400 = 9 giri (Stefano: un giro in meno, contato male). Seconda prova, 10 giri: 1199 -> 5995..5999 impulsi su 6000 attesi (scarto <= 5 impulsi = 3 gradi di ruota, entro la precisione dell'allineamento a mano). => NESSUN IMPULSO PERSO: encoder, 74HC14 e PCNT a posto; la dispersione +/-0.13% fra le corse e' meccanica (linea sulla ruota: tensione/allungamento, slittamento ruota-albero, posizione della linea sulla ruota). Ripristinati setppc:30.05, scan_off e reset (ATTENZIONE: i punti registrati con scan_on restano in memoria e il goto li usa per cercare il bersaglio -> dopo una prova del genere va sempre dato reset).
- Durante la prova lo stato del motore alternava OFFLINE / STOP ogni 4 s (slave che non risponde a un'interrogazione su due?), mentre il goto delle 10:36 aveva funzionato: da tenere d'occhio, vedi guasto UART di ottobre.
- 27/11/2026, sesta corsa = corsa A della prova "due corse di fila senza toccare niente" (PPC 30.05): resetpos, goto 1500 -> 1499.9 cm in ~206 s (~45 071 impulsi). Segno dei 1500 OLTRE il riferimento di 3 cm -> 1503 cm -> 29.987 impulsi/cm. Novita': segno a matita sulla ruota allineato al segno 0 della linea; quando il segno dei 1500 della linea e' arrivato sulla ruota il segno della ruota coincideva ancora (75 giri interi, linea e ruota senza scorrimento relativo), poi il motore ha trascinato altri ~3.5 cm prima di fermarsi. 45 000 impulsi = 75 giri (prova a mano: 600/giro) -> con PPC 30.00 il goto si sarebbe fermato proprio li'. Le due corse di oggi (29.998, 29.987) stanno su ~30.00; quelle del 25/11 (30.028-30.055, tranne la prima) piu' alte.
- Corsa B, primo tentativo (11:29): anomalo, conteggio fermo a 3 cm per ~40 s, rallentamento a 1139-1269 e arresto a 1269.2 cm dopo ~40 s fermo (goto abbandonato dallo slave); Stefano l'ha fatta rifare. Causa non chiarita (linea toccata? slittamento? UART).
- Corsa B (11:38, linea riportata a mano al segno 0, freno invariato, PPC 30.05): regolare, 1499.9 cm in ~204 s (~45 071 impulsi). Segno dei 1500 oltre il riferimento di ~1.5 cm -> 1501.5 cm -> 30.017 impulsi/cm. A motore fermo il segno dei 1500 della linea e' ~1 cm avanti rispetto al segno sulla ruota (nella corsa A coincidevano al passaggio) -> scorrimento linea-ruota dell'ordine di 1 cm su 15 m (0.07%), non costante fra le corse.
- Esito A/B: due corse di fila senza toccare il freno danno 29.987 e 30.017 (1.5 cm di differenza su 15 m, 0.1%) -> la dispersione c'e' anche senza toccare niente, non dipende dal rimontaggio. Il segno sulla ruota indica uno scorrimento piccolo e variabile della linea sulla ruota come causa probabile (da verificare: pressione del rullino, tensione). Sette corse: media 30.015.
- Pressione del rullino non aumentabile (limite meccanico, Stefano) -> lo scorrimento resta; precisione accettata ~+/-0.1% (~+/-1.5 cm su 15 m), sufficiente per i profili (1 punto/cm).
- DECISIONE (27/11/2026, Stefano): PPC 30.05 -> **30.02** (setppc:30.02, EEPROM), media delle corse.
- Corsa di verifica a PPC 30.02 (11:50): regolare, 1499.9 cm in ~203 s (~45 025 impulsi). Segno dei 1500 ~1 cm PRIMA del riferimento -> 1499 cm -> 30.037 impulsi/cm; segno della linea ~2 cm indietro rispetto al segno sulla ruota (scorrimento nell'altro verso rispetto alla corsa B: varia di segno, +/-1-2 cm). Otto corse: 29.979 / 30.038 / 30.055 / 30.028 / 29.998 / 29.987 / 30.017 / 30.037 -> media 30.017, dev.std 0.027 (0.09%), escursione +/-0.13%. PPC 30.02 confermato, calibrazione encoder CHIUSA.
- App (commit eada791, Desktop 27/11 11:58): a fine goto la lunghezza viene da final_cm arrotondato al cm (1499.9 -> 1500; i messaggi {"cm":N} durante il moto restano troncati dal firmware) e lo stato e' "Target raggiunto" se final_cm e' entro 0.5 cm dal bersaglio (aggira completed:false del firmware 1.0.3). Provato da Stefano con GOTO 1500 dall'app (12:04-12:07, 1499.9 cm): lunghezza 1500, stato e log corretti.
- Attenzione operativa: riportare la linea a mano al segno 0 fa variare il conteggio (12:03: da 1499.9 a 1618.8, non a 0) -> Reset Posizione sempre DOPO aver rimesso la linea. Un GOTO lanciato senza reset da 1618.8 verso 1500 sarebbe andato all'indietro (la macchina non puo'): fermato dal monitor.
- Misura della sola lunghezza di una linea sconosciuta (domanda di Stefano, 27/11). Verificato nel codice: durante un GOTO il motore NON si ferma quando la ruota si ferma. Master: watchdog encoder 5 s soppresso in GOTOPOS (FW-10). Slave 0.6.8: la fase 1 fa tutti i passi pianificati senza guardare l'encoder; a fine fase 1 una ripianificazione veloce, poi fase 2 in creep (400 Hz, ~16 impulsi/s) per tutta la distanza mancante -> con GOTO 4000 su linea da 30 m decine di minuti a vuoto prima dello stop per stallo. Quindi col GOTO bisogna premere STOP (la lunghezza resta giusta: dopo l'uscita della coda la ruota non conta piu').
  Alternative: (1) Reset Posizione + scan_on + motor fast_s: fuori dal goto il watchdog di 5 s ferma il motore da solo; lunghezza in cm interi per difetto; registra punti fittizi -> reset prima del goto successivo; non ancora provata. (2) Proposta (non fatta): nel master watchdog dei 5 s attivo anche in GOTOPOS (in creep l'encoder avanza ~16 impulsi/s, nessun falso stop); da caricare dall'IDE.

## 26/11/2026 - RazorSensor: analisi dell'errore su U2, rimedio, JP2 e prevenzione (sessione Cowork)
- Analisi completa in `scheda_sensore/ANALISI_ERRORE_U2.md`: errore = U2 collegato per numero di pin con la piedinatura
  "1 OUT / 3 IN+ / 4 IN-" presa a memoria (TI LMV321 DBV: 1 IN+ / 3 IN- / 4 OUT) -> reazione positiva. Cause: piedinatura
  non presa dal datasheet del codice ordinato, collegamenti per numero e non per nome, controlli (ERC, DRC, anteprima JLC sul
  solo pin 1, nota "pin 1 (OUT)" scritta da noi) tutti coerenti con l'errore, nessuna simulazione della catena analogica.
- Rimedio confermato: U2 -> MCP6001T-I/OT (solo T-I/OT, marcatura AA..), nessun'altra modifica; rilavorazione con U1
  protetto (finestrella coperta, niente aria calda diretta, U2 a ~4 mm dal TSL1401CL). Ponticello senza U2 solo come prova.
- Da fare nel firmware: attesa per pixel in gReadFrame 1 -> 5 us (slew MCP6001 0.6 V/us, gradino ~2 V al bordo dell'ombra).
- JP2: dopo la riparazione gauge_ref con JP2 1-2 (3.3 V, 0.3 V sopra il minimo del laser); se l'esposizione sale verso il
  massimo o il picco e' basso/instabile -> JP2 2-3 (5 V). L'esposizione salvata (20000 us) viene dal riferimento con U2 bloccato.
- Prevenzione: skill `verifica-progetto-scheda` (nuova) e `jlcpcb-ordine-pcba` (aggiornata); lavoro per VS Code in
  `scheda_sensore/PROMPT_VSCODE_rev1.2.md` (pinout_datasheet.json, sens_def per nome di pin, verifica_elettrica_scheda.py con
  test di non regressione v1 = ERRORE, BOM rev 1.2 U2 MCP6001T-I/OT, note d'ordine, attesa 5 us). Regola: nessun ordine
  PCB/PCBA senza verifica elettrica tutto OK e revisione indipendente delle piedinature sul datasheet.

## 27/11/2026 - RazorSensor rev 1.2 (solo BOM) e verifica elettrica (eseguito PROMPT_VSCODE_rev1.2.md)
- `scheda_sensore/pinout_datasheet.json`: piedinature dai datasheet ufficiali, con documento e pagina:
  TSL1401CL (ams v1-01, fig. 3-4 p. 5), MCP6001T-I/OT (Microchip DS20001733L, tab. 3-1 p. 11, codici p. 47, slew 0.6 V/us p. 4);
  non compatibili col PCB: TI LMV321IDBVR (SLOS263Y tab. 5-2 p. 3), MCP6001RT-I/OT e MCP6001UT-I/OT (DS20001733L tab. 3-1).
- `sens_def.py`: nuova `ic()` che collega i circuiti integrati per NOME di funzione e ricava i numeri dal JSON (errore
  bloccante se un nome manca o un pin resta senza rete e non e' dichiarato NC). U1 e U2 convertiti; U2 = MCP6001T-I/OT
  (simbolo Amplifier_Operational:MCP6001-OT). Netlist identica al PCB v1 (U2: 1 AO_BUF, 2 GND, 3 VP, 4 VN, 5 VDD).
- `strumenti/verifica_elettrica_scheda.py`: pad -> funzione -> rete (sens_def == PCB), reazione degli operazionali con
  percorsi resistivi, ingressi non flottanti, alimentazioni, reti con un solo pad, simulazione DC nodale (A 1e5, AO 0..2 V).
  Test di non regressione (`--non-regressione`, esito in `scheda_sensore/verifica_elettrica_2026-11-27.txt`):
  v1 (LMV321IDBVR) = ERRORE (4: nessun percorso OUT->IN-, reazione positiva VN->R8->AO_BUF, dVdiff/dVout = +1, uscita
  bloccata a 0 V come al banco); rev 1.2 (MCP6001T-I/OT) = TUTTO OK (dVdiff/dVout = -0.5, AO_BUF = 0.958*AO + 0.154 V,
  scarto massimo 0.4 mV). ngspice non installato: solo calcolo nodale.
- BOM rev 1.2: U2 -> MCP6001T-I/OT **LCSC C116490** (verificato su lcsc.com/product-detail/C116490.html: MICROCHIP
  MCP6001T-I/OT, SOT-23-5). Aggiornate `produzione/RazorSensor_BOM_JLCPCB.csv` (solo la riga di U2) e `RazorSensor_BOM.csv`.
  Gerber e CPL invariati (U2 rotazione 270: pad 1 = angolo verso R4, fila 1-3 verso U1; nell'anteprima JLC controllare che
  il pallino del C116490 cada sul pad 1). `NOTE_ORDINE_JLC.txt` aggiornato (rev 1.2, controllo di OGNI pad, verifica prima dell'ordine).
- Schema: modifica puntuale di `RazorSensor.kicad_sch` (non rigenerato, UUID e legami col PCB invariati): simbolo incorporato
  LMV321 -> MCP6001-OT (stessa geometria, pin rinumerati 1 OUT / 3 + / 4 -), etichette di U2 scambiate (+ VP, - VN, uscita
  AO_BUF), cartiglio rev 1.2. Netlist dello schema (kicad-cli 10) identica pin per pin a prima. ERC: gli stessi 2 errori della v1
  (power_pin_not_driven su U1 4/6, manca PWR_FLAG: alimentazione dal cavo) + 1 avviso lib_symbol_mismatch (copia del simbolo nello
  schema diversa da quella della libreria KiCad 10, pin uguali). `RazorSensor_schema.pdf` rigenerato con kicad-cli.
  ATTENZIONE: `gen_sch_s.py` (pipeline Linux) con MCP6001-OT non funzionerebbe com'e': il simbolo e' derivato ("extends
  MCP6L91T-EOT") e raw_symbol/kiutils leggono solo la parte derivata -> da sistemare se si rigenera lo schema.
- Firmware: master_razorgauge **1.0.4-alpha**, gReadFrame attesa per pixel 1 -> 5 us (assestamento MCP6001). NON compilato:
  il core ESP32 installato sul PC e' passato a 4.0.0 (25/11 22:20) e `driver/pcnt.h` (PCNT legacy dell'encoder) non esiste
  piu' -> il master non compila nemmeno senza la modifica. Serve il core 3.3.x (prima 3.3.8) oppure il porting al driver
  PCNT nuovo (esp_driver_pcnt). FIRMWARE.md e README aggiornati a 1.0.4-alpha.
  AGGIORNAMENTO 27/11: decisione di Stefano, niente porting (l'encoder e' appena stato validato col driver legacy) ->
  core esp32 riportato a **3.3.8** (`arduino-cli core install esp32:esp32@3.3.8`; la prima estrazione aveva perso
  esp32-libs/3.3.8/bin, bootloader_*.elf mancanti -> core disinstallato e reinstallato). Compilati: master 1.0.4-alpha
  1 104 987 byte (84%), RAM 54 168 (16%); slave 0.6.8 1 099 887 byte (83%), RAM 50 876 (15%). Lo slave compila anche col
  4.0.0 (87%). NON aggiornare il core ESP32 dall'IDE finche' il master usa driver/pcnt.h.

## 27/11/2026 - RazorSensor rev 1.2: pacchetto di produzione pronto (NON ordinato)
- Richiesta di Stefano: preparare tutto per la produzione della versione funzionante. Condizione: ordinare solo DOPO che
  una scheda v1 riparata con l'MCP6001 funziona al banco (sensore e laser mai provati davvero finora).
- PCB: serigrafia sotto "RazorGauge TSL1401CL v1" -> "v1.2" (testo 1.75..19.25 mm, dentro i 24 mm); valore di U2 su F.Fab
  LMV321 -> MCP6001 (non va nei gerber). DRC KiCad 10: 0 errori, 0 non collegati, stessi 16 avvisi di libreria della v1.
- Gerber + foratura rigenerati con kicad-cli 10 (stesse opzioni di produzione_s.py) -> produzione/RazorSensor_gerber.zip
  (12 file). Confronto v1/v1.2 entrambi da KiCad 10: cambia SOLO B_Silkscreen (+ il .gbrjob). Confronto v1 KiCad 10 con lo
  zip originale (KiCad 7): stesse piazzole/tratti per livello, stessi 21 fori PTH + 3 NPTH.
- BOM JLCPCB e CPL rigenerati dal PCB con la logica di produzione_s.py (python di KiCad 10): identici ai file in produzione/
  (CPL = v1; BOM = v1 con U2 C116490). Verifica elettrica rifatta sul PCB aggiornato: v1 ERRORE, rev 1.2 TUTTO OK.
- NOTE_ORDINE_JLC.txt: rev 1.2, condizione per ordinare, checklist del giorno dell'ordine (verifica elettrica, piedinature,
  TSL1401CL ~13 in My Parts Lib, stock C116490 senza sostituti, pallino U2 sul pad 1, "v1.2" sotto, Remark MSL), comandi
  kicad-cli per rigenerare i gerber su Windows. Immagine del lato sotto: scheda_sensore/RazorSensor_rev1.2_lato_sotto.png.

## 27/11/2026 - Laser: JP2 spostato su 2-3 (5 V)
- Stefano: laser visibile ma troppo fioco con JP2 1-2. Il firmware non ha un comando "laser fisso": il laser si accende solo
  nelle pose; con dark+ref salvati il master misura di continuo (~10 misure/s, posa 20 ms) -> laser acceso ~85% del tempo,
  quindi la luminosita' non si alza da software. Causa: alimentazione al minimo (3.3 V meno la caduta del pilota ~3.1 V).
- Datasheet Picotronic LFD650-1-12(9x20) (integrazione_profiler/LFD650-1-12_9x20_datasheet.pdf): 3 (min) / 3 (tip) / 12 (max)
  V DC, 15/25/30 mA, potenza ottica max 1 mW regolata, classe 2. ATTENZIONE: corpo in ottone = VDD(+) -> non deve toccare
  metallo a massa (con JP2 2-3 il corpo e' a 5 V).
- JP2 spostato su 2-3 (5 V) a scheda spenta. Al riavvio master OK (fw 1.0.4-alpha, ppc 30.02 conservato, misure in corso).
  Dopo l'MCP6001 il gauge_ref ridurra' da solo l'esposizione (oggi 20 ms, salvata con U2 bloccato).
- Regola: nessun ordine PCB/PCBA senza `python strumenti/verifica_elettrica_scheda.py` tutto OK e revisione indipendente
  delle piedinature sul datasheet del codice esatto.

## 03/12/2026 - RazorSensor v1: U2 sostituito con MCP6001T-I/OT -> la catena analogica FUNZIONA
- Stefano ha sostituito U2 (LMV321 -> MCP6001T-I/OT). JP2 su 2-3 (5 V), master 1.0.4-alpha su 192.168.1.239.
- Prima lettura /gauge (n. 1327, riferimenti vecchi): pixel diversi fra loro 408..673 mV (prima: 142 mV o 3155 mV piatti)
  -> il segnale del TSL1401CL arriva all'ADC. Esposizione in uso 20 us (non 20 ms come scritto il 25-27/11: il campo "exp" e' in us).
- Gola vuota, comandi via WebSocket ws://192.168.1.239:81:
  - `gauge_dark` OK: buio 216..221 mV, piatto (offset VREF ~0.15 V + pavimento ADC, come previsto dal progetto).
  - `gauge_ref` OK: esposizione **82 us**, picco 1778 mV, minimo 758 mV, uniformita' 43%, nessun pixel saturo.
    Profilo del fascio: sale da ~940 mV (pixel 0) a ~1500-1900 mV (pixel 60-127), con creste/avvallamenti di ~20-30%
    (lobi del fascio LFD650, gia' visti nelle immagini del produttore). Il fascio e' spostato verso i pixel alti (da ricentrare,
    vedi allineamento laser). Pixel 0..15 vivi su questo sensore (i pixel morti 0-13 erano del sensore della prova ccd_test).
  - Dopo il ref: k 0.997, flat 0.279, "nessun cavo" corretto a gola vuota.
- Esito: rimedio U2 confermato al banco. Sensore e laser ora funzionano insieme per la prima volta.
- Da fare: prova con una linea (o un filo calibrato) nella gola -> ombra, L/R, diametro; poi gauge_cal con un calibro noto;
  ricentrare il fascio (pagina /align) per migliorare l'uniformita'. Condizione per ordinare la rev 1.2 quasi soddisfatta:
  manca la misura di un'ombra reale.
- PRIMA OMBRA REALE (stesso giorno): cilindro Ø 0.90 mm (nominale, Stefano) nella gola.
  - Misura grezza ~0.866 mm, ok=true, k ~1.005, centro +0.175 mm, fronti al 50% 0.930 mm, nessun pixel saturo.
    Ombra profonda sui pixel ~56-70 (norm 70-150/1000), a destra una fascia in penombra pixel ~71-80 (norm 650-880) da capire
    (riflesso sul cilindro, fascio non uniforme o polvere).
  - `gauge_stat 200` (20.4 s, ~10 misure/s): media 0.8672 mm, **dev.std 10.5 um**, min 0.8059, max 0.8809 (escursione 75 um,
    dovuta a qualche misura isolata fuori), centro dev 4 um, uniformita' fuori ombra 8.4%.
  - `gauge_cal 0.90` (1 punto): mm = 1.000000 * misura + **0.0342** (con un solo punto il firmware corregge solo l'offset).
    Nel JSON di /gauge "diam" resta la misura grezza, "cal"/"disp" quella calibrata: subito dopo 0.903-0.911 (deriva della
    grezza 0.866 -> 0.870 nei minuti successivi).
- Esito: la RazorSensor v1 con MCP6001 misura un'ombra vera -> condizione per ordinare la rev 1.2 SODDISFATTA (decisione
  sull'ordine a Stefano). Da fare: secondo cilindro di diametro diverso (es. 1.5-2 mm) per la pendenza (calA), capire le
  misure isolate fuori di 50-75 um e la penombra a destra dell'ombra, ricentrare il fascio.
- Ricontrollo sul 0.90 (calibrazione +0.0342): `gauge_stat 200` media **0.9029** mm, dev.std 12.0 um, escursione 79 um.
- VERIFICA con cilindro Ø 0.85 mm (NON usato come punto di calibrazione: 0.05 mm di distanza dal 0.90 con ~10 um di rumore
  darebbero una pendenza sbagliata del ~20%): `gauge_stat 200` media **0.8536** mm (+3.6 um), dev.std 6.5 um, escursione 53 um,
  fronti 50% 0.852, centro +0.457 mm. -> offset a un punto confermato fra 0.85 e 0.90 (errore < 4 um).
- Penombra (norm 580-730) a destra dell'ombra anche col 0.85: si e' spostata con l'ombra (px 71-80 -> 75-81, centro +0.28 mm)
  -> legata all'oggetto (riflesso/diffrazione sul cilindro o fascio non perpendicolare), non polvere fissa sul chip.
- Cilindro Ø 1.57 mm con la sola calibrazione di offset: `gauge_stat 200` media **1.4995** mm (**-70 um**), dev.std 8.3 um,
  escursione 52 um, fronti 50% 1.698, centro +0.299 (dev 2 um). -> serve la pendenza: la misura grezza sottostima di ~11%
  la differenza fra diametri.
- `gauge_cal 1.57` (secondo punto): **mm = 1.114701 * misura - 0.0651** (2 punti, residui 0). Letture subito dopo 1.560-1.570.
  Ricalcolo a posteriori sulle medie grezze: 0.85 -> ~0.848 (-2 um), 0.90 -> ~0.903. Calibrazione salvata nelle preferenze del master.
  Da fare: ricontrollare 0.85 e 0.90 con questa calibrazione; un cilindro piu' grosso (2-3 mm) per vedere se la scala e' lineare.
- Verifica 0.90 con la calibrazione a 2 punti (cilindro rimesso, centro +0.537 mm invece di +0.175): `gauge_stat 200` media
  **0.9040** mm (+4 um), dev.std 4.8 um, escursione 41 um. Anche con il cilindro spostato di ~0.36 mm nel fascio l'errore resta
  ~4 um -> calibrazione valida, poco sensibile alla posizione.
- Cilindro Ø 1.88 mm (calibrazione a 2 punti 0.90/1.57): `gauge_stat 200` media **1.8242** mm (**-56 um**), dev.std 5.4 um,
  escursione 33 um, fronti 50% 2.0327, centro +0.312. NON aggiunto alla calibrazione.
  Misura grezza (area dell'ombra) / vero: 0.85 -> 0.819 (0.964), 0.90 -> 0.866 (0.962), 1.57 -> 1.467 (0.934), 1.88 -> 1.695 (0.902):
  pendenza locale 1.08 (0.85-0.90), 1.11 (0.90-1.57), **1.36** (1.57-1.88) -> la risposta NON e' lineare, oppure il 1.88 non e'
  1.88 (da verificare col micrometro).
  Il diametro ai fronti 50% invece e' proporzionale per 1.57 e 1.88: 1.698/1.57 = 1.0815, 2.033/1.88 = 1.0813 (fascio divergente,
  ingrandimento ~1.081); sui piccoli no (0.85 -> 0.852, 0.90 -> 0.93-0.96).
  Nell'ombra profonda il segnale non va a zero: norm 0.04-0.07 (raw ~331 mV contro buio 218) = luce diffusa/parassita; il fronte
  sinistro dell'ombra scende lento su ~8 pixel, il destro sale netto.
- Misure isolate fuori: legate a salti di k (energia dell'impulso) - nelle letture sul 1.88 k ~1.00 di solito, ogni tanto 1.18 o
  1.46 (picco 2210 invece di ~1815), con la misura che si sposta di 20-30 um nonostante la correzione k. Ipotesi: accensione del
  pilota del laser variabile con impulsi brevi (82 us) e intervalli irregolari fra le pose.
- Stefano: 1.88 confermato al micrometro.
- Profili medi (60 letture di /gauge per cilindro, scartate quelle con k fuori 0.97-1.03; dati e script in
  `scheda_sensore/prove_2026-12-03/`): misura grezza ADESSO 0.85 -> 0.777, 0.90 -> 0.797, 1.57 -> 1.397, 1.88 -> 1.684
  (dev.std 2-4 um dentro ogni serie). Prima: 0.819 / 0.866 / 1.467 / 1.695 -> la misura si e' spostata fino a 70 um fra
  le serie. La "non linearita'" del 1.88 era in realta' una DERIVA, non un errore di scala.
- Gola vuota dopo ~1 h: uniformita' (flat) 9.9% contro 0.28% subito dopo il gauge_ref -> il disegno del fascio sul chip cambia.
  gauge_ref rifatto (82 us, picco 1797, min 649) e flat seguito per 5 min a gola vuota: 0.2 -> 0.6% di deriva lenta, piu'
  salti improvvisi (k 1.17-1.18 con flat ~5% nello stesso frame, due in 5 min) dopo i quali la deriva riparte piu' in alto.
  Interpretazione: laser coerente -> frange di interferenza (riflessioni nel percorso ottico, es. vetro del TSL1401) che si
  spostano con temperatura e salti di modo del diodo; il riferimento fotografa un disegno che poi cambia.
- 0.90 con riferimento fresco: grezza **0.9326** (dev.std 2.3 um), centro +0.164 (la prima volta, sempre con riferimento
  fresco e centro +0.175: 0.866). Stessa posizione, 7% di differenza -> NON basta rifare il riferimento.
  Il cilindro sta nella gola e non si puo' spostare lungo il fascio (Stefano): l'ipotesi "profondita' lungo il fascio
  divergente" non e' verificabile cosi' ed e' improbabile (posizione fissata dalla gola).
- Lettura continua 40 s sul 0.90 (fermo): frame normali raw 0.926-0.940, edge 0.971-0.973; nei frame con salto di k
  (1.17-1.28) raw 0.864-0.895 (-40/-66 um) mentre il diametro ai fronti 50% cambia di soli 2-20 um -> il metodo ad AREA
  e' molto sensibile al disegno del fascio, quello ai FRONTI molto meno (ma anche i fronti si spostano fra serie: 0.908-0.972).
- CONCLUSIONE PROVVISORIA: limite attuale = disegno del fascio laser non stabile (frange/modi), non l'elettronica (rumore 2-4 um).
  Rimedi da valutare: (hardware) diffusore/vetro smerigliato o riduzione della coerenza, eliminare le superfici riflettenti
  parallele davanti al chip; (firmware) scartare i frame con k fuori 0.97-1.03, misura ai fronti con livello locale invece
  dell'area, riferimento aggiornato a gola vuota. Calibrazione sul master ancora quella a 2 punti (0.90/1.57), da rifare
  dopo il rimedio.
- Stefano: prima di rimedi (diffusore) capire PERCHE'. Confronto pixel per pixel delle tre serie del 0.90 (0.866 / 0.797 /
  0.933, script `cmp090.py` in scratchpad, dati in `scheda_sensore/prove_2026-12-03/`):
  - Il NUCLEO dell'ombra (fronti al 50% sul profilo medio) e' stabile: 0.930 / 0.908 / 0.931 mm. La variabilita' viene da
    fuori dal nucleo, dentro la finestra dell'area (+/-8 px).
  - (a) Fascia in penombra (norm 0.65-0.88) a destra del nucleo che FINISCE SEMPRE al pixel 80-81, qualunque sia la posizione
    del cilindro (centri da -0.02 a +0.46 mm; idem 0.85 e 1.57) -> difetto fisso in coordinate del chip, presente solo
    col cilindro. Nel riferimento i pixel 77-81 sono gia' piu' scuri (~1100 contro ~1700 dei vicini); il 27/10 erano stati
    notati pixel 46, 75, 81 piu' scuri anche con la sola luce ambiente (polvere sulla finestra? mai verificato).
  - (b) Gobba chiara fissa ai pixel 49-51 (norm 1.2-1.6) con i riferimenti vecchi, sparita col riferimento fresco
    -> disegno del fascio cambiato rispetto al riferimento in quel punto.
  - (c) Salti di k (+17..28%) in ~5% dei frame, con disegno diverso nello stesso frame.
- DATO (Stefano): i "cilindri" sono **aghi da lana metallici lucidi**, non spine calibrate. Il diametro e' stato misurato al
  micrometro (1.88 confermato) ma la sezione che attraversa il fascio puo' non essere la stessa a ogni inserimento.
  Le spiegazioni sopra (frange, salti di modo, polvere) restano IPOTESI non verificate.
- FLY LINE Ø 1.12 (opaca, diametro dato da Stefano), riferimento di ~25 min prima, linea mai toccata:
  - 60 letture: grezza 1.1841 (dev.std 3.1 um), fronti 50% 1.2193, centro -0.020. Con la calibrazione degli aghi (A 1.1147,
    B -0.0651) darebbe ~1.255 -> aghi e linea NON stanno sulla stessa calibrazione.
  - Fascia in penombra a destra (0.63-0.81) larga ~5 px e finita al px 77-78, piu' una a sinistra px 48-50 (0.61-0.83):
    la "fascia fissa al px 80" vista con gli aghi NON e' fissa (smentito).
  - **30 minuti di lettura (179 letture, una ogni 10 s, `prove_2026-12-03/fly112_30min.json`)**: medie su 1 minuto della grezza
    1.1797-1.1855, fronti 1.2193-1.2212, centro fermo, flat 5.13 -> 5.26, k ~1.004. **Nessuna deriva nel tempo** con
    l'oggetto fermo. 7 letture su 179 (4%) con k 1.11-1.18 e diametro fino a -95 um (1.0875).
  - => la variabilita' fino a 70 um vista con gli aghi NON viene dal tempo (almeno su 30 min): viene dall'inserimento
    (sezione dell'ago, inclinazione, riflessi) o da qualcosa successo nell'ora precedente. I salti di k restano un problema a parte.
- Gola vuota dopo i 30 min (riferimento di ~1 h): flat 7.5%, picco 1680 (rif. 1797), 3 frame su 6 con k ~1.17.
  Nuovo gauge_ref: esposizione **97 us** (prima 82), picco 1972, poi 40 frame a gola vuota: flat 0.11-0.32%, k mai anomalo.
- PROVA B (fly line 1.12 reinserita 5 volte nello stesso punto segnato, riferimento fresco, 20 letture per inserimento,
  `prove_2026-12-03/B1..B5.json`):
  | ins. | grezza | sd | fronti 50% | centro | bordo sinistro dell'ombra |
  | 1 | 1.0995 | 3.1 | 1.2916 | +0.478 | netto |
  | 2 | 1.0347 | 3.2 | 1.2040 | +0.576 | graduale su 3-4 px |
  | 3 | 1.0719 | 5.8 | 1.2595 | +0.509 | netto |
  | 4 | 1.0620 | 4.0 | 1.2251 | +0.673 | graduale |
  | 5 | 1.0518 | 2.2 | 1.2078 | +0.651 | graduale |
  -> anche con un oggetto opaco la misura cambia di 65 um (grezza) e 88 um (fronti) fra inserimenti, contro 2-6 um dentro
  ogni inserimento. Il problema NON e' l'ago lucido. Fatto osservato: le serie con il bordo sinistro netto danno misure
  piu' alte. Fondo dell'ombra 0.09-0.16. La causa del bordo graduale non e' nota (ipotesi da verificare: altezza/posizione
  della linea nella gola con fascio non collimato, linea non dritta o non tonda nel punto).
- Stefano: la linea appoggia sempre sui cuscinetti inferiori (in gola) e sulla ruota dell'encoder; e' tonda (ovalita' trascurabile).
- CONTO POSIZIONE L2 (domanda di Stefano, dati dal CAD: Z_L1 105.2, Z_L2 24.5, L2 PCX R 51.68 N-BK7, L1 F12F-19.3 assunta
  biconcava simmetrica N-BK7, n(650) 1.5145): f2 = 100.45, f1 = -19.39 a 650 nm; L2 spessore al centro 3.32, faccia piana
  Z 25.78, piano principale anteriore Z 23.59. Collimazione: fuoco virtuale di L1 a Z 124.59 -> piano principale di L2 ideale
  a Z 24.14 = carrello **+0.55 mm** sopra il nominale (incertezza dominata dalla focale vera di L1, +/-1-2% = +/-0.3-0.4 mm).
  Effetto sull'ombra (oggetto a 2.5 mm dal chip): carrello -5 mm -> ingrandimento 0.9987 (-1.5 um su 1.12), +6 mm -> 1.0014
  (+1.6 um); 1 mm di altezza in piu' della linea cambia la misura di < 0.7 um in tutta la corsa.
  => la posizione di L2 NON puo' spiegare ne' il rapporto 1.08 dei fronti ne' i 65 um fra inserimenti (smentita la mia
  ipotesi "fascio non collimato, si sistema con L2"). Neanche la luce nel fondo dell'ombra (4-16%): servono raggi a >= ~12°,
  L2 cambia gli angoli di meno di 1 mrad.
- PROVA SPEGNIMENTI (fly line 1.12 appoggiata e MAI toccata, RazorBoard spenta e riaccesa 3 volte, 30 letture per serie,
  `prove_2026-12-03/P0..P3.json`): grezza 1.0523 / 1.0539 / 1.0551 / 1.0546 (escursione 2.8 um), fronti 1.2155-1.2161,
  centro +0.640 fisso, k 1.026-1.029. Al riavvio il master riprende buio, riferimento, calibrazione ed esposizione 97 us.
  => la riaccensione del laser (partenza a freddo) NON sposta la misura. I 65 um della prova B vengono dall'inserimento.
  Dati di tutte le serie con la stessa linea (centro -> grezza): 0.478 -> 1.0995, 0.509 -> 1.0719, 0.576 -> 1.0347,
  0.640 -> 1.053, 0.651 -> 1.0518, 0.673 -> 1.0620 (non monotona). Ipotesi da verificare: errore che dipende da dove cade
  l'ombra sul chip (disegno del fascio, luce parassita, coda della lettura dei pixel).
- MAPPA INSERIMENTI (stessa fly line 1.12, 10 inserimenti M01..M10, 20 letture ciascuno, stesso riferimento, Stefano:
  la gola dei cuscinetti tiene la linea in un punto solo, ma il centro misurato varia da +0.281 a +0.676):
  grezze 1.0545 / 1.0345 / 1.0531 / 1.0534 / 1.0531 / 1.0573 / 1.0810 / 1.0696 / 1.0708 / 1.0792.
  M01-M10: media 1.0606, **dev.std 13.6 um**, escursione 47 um; con B1-B5: dev.std 16.8 um, escursione 65 um.
  Dentro ogni inserimento dev.std 1.5-4.2 um. CORREZIONE: il "gruppo di 10 serie entro +/-1.7 um" detto in chat contava
  P0-P3 (stesso inserimento, solo spegnimenti) -> sbagliato; gli inserimenti veri variano di ~14-17 um (dev.std).
  Nessun legame con il centro (M02 1.0345 e M07 1.0810 entrambi a +0.49) ne' con la posizione dei bordi dentro il pixel.
- ALGORITMI provati offline sugli stessi 16 inserimenti (`alg2.py` in scratchpad): area fw +/-8 px dev.std 15.3 um;
  area +/-3 px 17.8; area normalizzata sulla luce locale 16.1; fronti 50% 20.4; fronti al 40/50/60% della luce locale 17-18.
  Nessuno riduce la variazione -> la larghezza dell'ombra cambia davvero fra inserimenti, non e' un artefatto del calcolo.
  Nota: il chip legge una fetta della linea alta 55 um (altezza del pixel).
- Prossima prova: oggetto di diametro sicuramente uniforme (gambo di punta da trapano o spina calibrata) reinserito
  5-10 volte: se si ripete entro pochi um la variazione viene dagli oggetti, se no dallo strumento.
- PROVA PUNTA DA TRAPANO Ø 1.57 (gambo rettificato, punta corta appoggiata sul FONDO della gola, non sui cuscinetti;
  `prove_2026-12-03/D01..D05.json`), 5 inserimenti:
  | ins. | grezza | fronti 50% | centro | k |
  | 1 | 1.3523 | 1.6970 | +0.446 | 1.002 |
  | 2 | 1.3683 | 1.6999 | +0.457 | 1.001 |
  | 3 | 1.4116 | 1.6956 | +0.214 | 0.997 |
  | 4 | 1.3279 | 1.6654 | +0.386 | 1.020 |
  | 5 | 1.3374 | 1.6915 | +0.217 | 0.970 |
  -> con un oggetto uniforme la grezza varia di 84 um e i fronti di 35 um: la variazione e' (anche) dello STRUMENTO.
  k (luce media lontano dall'ombra / riferimento) cambia di +/-3% fra inserimenti, mentre e' fermo senza toccare (30 min,
  spegnimenti: 1.026-1.029).
- PROVA "TOCCATO" (T01): punta lasciata ferma, Stefano ripete i gesti dell'inserimento senza muoverla: grezza 1.3324
  (prima 1.3374), fronti 1.6907 (1.6915), centro +0.220 (+0.217), k 0.971 (0.970) -> maneggiare la macchina NON cambia la
  misura. Cambia solo quando si sposta l'oggetto.
  => l'oggetto, a seconda di come e' messo, cambia la luce anche su pixel lontani dalla sua ombra (k +/-3%) e dentro
  l'ombra (fondo 4-16%). In un fascio collimato un oggetto puo' cambiare solo i pixel sotto di se': quindi al chip arriva
  una parte di luce NON diretta (diffusa/riflessa, da direzioni inclinate) che l'oggetto intercetta in modo diverso a ogni
  posizione. IPOTESI di lavoro, da quantificare: luce parassita di alcuni % (fondo dell'ombra) -> errori di decine di um.
- PROVA LUCE DELLA STANZA (idea di Stefano; punta 1.57 non toccata, `L_on.json` / `L_off.json`):
  stanza illuminata: grezza 1.2808, fronti 1.6805, centro +0.213, fondo dell'ombra 297 mV (norm 0.041);
  stanza al buio: grezza 1.2935, fronti 1.6850, centro +0.225, fondo 293 mV (norm 0.039); luce fuori ombra px 20-40
  1514 -> 1492 mV, px 100-120 1804 -> 1804. => la luce della stanza vale ~4 mV (0.3%): trascurabile. Il fondo dell'ombra
  (~75 mV sopra il buio salvato) c'e' anche al buio -> viene dal laser (luce non diretta) o dall'elettronica, non dalla stanza.
  Nota: fra "toccato" (1.3324, centro +0.220) e luce accesa (1.2808, +0.213) la punta, che non doveva essere toccata, ha dato
  -52 um; fra luce accesa e buio il centro si e' spostato di 12 um -> la punta appoggiata sul fondo si muove di poco
  (forse rotola) e anche spostamenti di ~10 um del centro vanno insieme a cambi di 10-50 um nella misura.
- PROVA DEL CARTONCINO (disegno `prove_2026-12-03/prova_cartoncino.png`): gola vuota, cartoncino nero nel fascio a >= 3 mm
  dalla fila di pixel, lato opposto alla ruota, sportello aperto. Con/senza cartoncino (`C_card2` / `C_none`): differenza
  pixel 16-125 media -0.2%, rms 0.8%, max +3/-4% (cambiano solo px 0-2). => da quella zona del fascio NON arriva luce
  inclinata: ipotesi "secondo fascio inclinato" smentita per quel lato. (Il primo `C_card` aveva ancora la punta nella gola.)
- Gola vuota a fine prove (riferimento delle 22:05 circa): flat 12.6%, e la zona chiara px 48-51 (161/143/133) c'e' ANCHE
  senza oggetti -> non la creano gli oggetti (corretto quanto detto prima).
- **CRONOLOGIA DEL DISEGNO DELLA LUCE** (norm sui pixel lontani dall'ombra e px 48-51, 116-117 per ogni serie, in ordine di
  tempo): il disegno resta FERMO finche' nessuno inserisce/toglie un oggetto (P0-P3 con 3 spegnimenti; D05 -> T01 "toccato"
  -> L_on -> L_off -> cartoncino: px 116 = 57/57/56/57/57-62) e CAMBIA A SCATTI agli inserimenti (es. px 116: D03 87 ->
  D04 107 -> D05 57; px 48: M10 97 -> D01 168; rms lontano: B1 2.4% -> B4 8.5%, D03 3.9% -> D05 12.8%), e il cambiamento
  RESTA anche dopo aver tolto l'oggetto (gola vuota = come D05). => ogni inserimento (non il toccare la macchina, non la
  luce della stanza, non il cartoncino) sposta in modo permanente il disegno della luce rispetto al chip, e il riferimento
  non vale piu'. IPOTESI piu' semplice compatibile: inserendo l'oggetto si sposta di pochi um qualcosa fra fascio e chip
  (slitta/scheda del sensore o un elemento della gola), e il disegno a grana fine (+/-30% fra pixel vicini) scorre sul chip.
- Prossima prova: gola vuota, premere/spingere leggermente dove appoggia l'oggetto (fondo della gola sopra il chip,
  slitta del sensore) e rilasciare: se il disegno cambia a scatto e resta -> movimento meccanico confermato e localizzato.
- Stefano: la meccanica NON si muove (garantito) -> ipotesi "spostamento meccanico" scartata.
- Ipotesi "il laser cambia modo per la luce riflessa indietro dall'oggetto e resta cosi'": SMENTITA. RazorBoard spenta e
  riaccesa a gola vuota (`R_after.json`): disegno identico a prima (flat 12.5%, px 48 161%, px 116 62%).
- Ipotesi polvere: Stefano ha pulito la finestra del chip. Effetti (stesso riferimento vecchio): luce cambiata rms 4.5%,
  alcuni pixel di 8-20% (23, 24, 77, 87, 102), ma px 48 e 116 INVARIATI (1943 -> 1978, 1249 -> 1200). Rifatti gauge_dark
  (220 mV) e gauge_ref (97 us, picco 1983, min 863, flat 0.15%). Grana del riferimento (scarto dalla media su 7 px) uguale
  prima e dopo: 10.1% -> 10.6%; macchie scure fisse ai px 58, 63, 64, 77, 80, 81 in entrambi. => polvere sulla finestra
  NON confermata come causa principale.
- Riferimento vecchio contro nuovo: differenza rms 13.4%; il miglior spostamento rigido del disegno (-0.35 px) la riduce
  solo a 12.6% -> il cambiamento NON e' uno scorrimento del disegno lungo la fila (coerente con meccanica ferma): cambiano
  alcune macchie e altre no (cambiamento "locale" del disegno). Causa ancora sconosciuta.
- Stefano: "stiamo complicando? serve una misura ogni cm a linea in movimento, tolleranza 0.01 mm". Firmware controllato
  (master 1.0.4-alpha): scan a 2 cm/s (regolato sull'encoder), ~10 misure/s da 8 frame, a ogni nuovo cm invia la mediana
  delle ultime 7 misure (~0.7 s = ~1.4 cm; la mediana scarta gia' i salti di k), MA arrotonda il diametro a 0.01 mm
  (roundf x100, riga ~1283) -> da portare a 3 decimali; calibrazione attuale degli aghi, da rifare con linee.
- PRIMO SCAN REALE (23:41-23:53, riferimento fresco + finestra pulita, `prove_2026-12-03/scan_ws.txt` = messaggi {"cm"} del
  master, cm 112-1601; il primo tratto 0-111 non registrato; il log parallelo di /gauge e' rimasto vuoto):
  diametro 1.02-1.37 con la calibrazione degli aghi, salti fra cm vicini dev.std 16 um (media 10), picchi isolati di
  -50/-90 um, **gradino di -0.16 mm in un cm al cm ~1480** (1.22-1.27 -> 1.05-1.09). Stefano: "il profilo e' completamente
  sbagliato". Grafico in scratchpad (scan1.png).
- Stefano: il tratto finale della linea scansionata e' Ø 1.06 -> scan cm 1490-1601 media 1.062 (livello giusto); gli
  scalini ai cm ~1100 (salita a 1.36) e ~1480 (-0.16 mm) sono "errori di sicuro". Rumore cm per cm 16-21 um: fuori tolleranza.
- Proposta LED + foro al posto del laser (luce non coerente, niente macchie): Stefano NON vuole cambiare ancora l'hardware,
  chiede una strada di elaborazione dell'ombra. => prima si esaurisce la strada software.
- ALGORITMI SENZA RIFERIMENTO (bordi trovati sul segnale grezzo meno il buio, rispetto alla luce locale accanto all'ombra;
  `prove_2026-12-03/algoritmi_senza_riferimento.py`), sugli stessi inserimenti:
  | metodo | punta 1.57: media / fra ins. / dentro | linea 1.12: fra ins. |
  | area col riferimento (firmware) | 1.360 / 29.4 um / 2.6 um | 13.5 um |
  | bordi 50% luce locale | 1.599 / 19.0 / 0.3 | 21.5 |
  | bordi 40% luce locale | **1.576 / 15.7 / 0.4** | 17.1 |
  | bordi 60% luce locale | 1.622 / 22.1 / 0.3 | 27.4 |
  | gradiente massimo | 1.608 / 22.0 / 0.2 | 41.0 |
  | fit modello erf del bordo | 1.593 / 20.1 / 0.7 | 19.9 |
  => senza riferimento: valore quasi giusto SENZA calibrazione (1.576 vs 1.57), rumore a oggetto fermo < 1 um, niente
  riferimento che invecchia; ma fra inserimenti restano 15-20 um (M02 e M07 quasi stessa posizione: 1.153 vs 1.193).
  Nessun legame con la posizione del centro o la fase sub-pixel.
- **PROSSIMO PASSO (4/12 mattina)**: scan di prova registrando le letture grezze (/gauge raw+norm, ~5/s) insieme ai cm
  (WebSocket), firmware invariato; sul PC profilo col metodo attuale e col metodo "bordi 40% luce locale senza riferimento".
  Se gli scalini spariscono e il rumore scende verso 10 um -> nuovo metodo nel firmware (+ 3 decimali). Se restano ->
  prova che il problema e' nella luce (allora LED/diffusore). Da sistemare il logger parallelo di /gauge (stanotte file
  vuoto: probabilmente richieste HTTP fallite in silenzio mentre era aperto il WebSocket; registrare gli errori).
  Stato macchina: riferimento fresco delle ~23:35 (97 us), finestra del chip pulita, calibrazione ancora quella degli aghi.
- Esperimenti proposti (in ordine): 1) guardare/pulire la finestra del TSL1401 nella zona dei pixel 70-82; 2) mappa del
  difetto fisso: lo stesso cilindro in 4-5 posizioni laterali, si guarda se la fascia resta inchiodata al px 80;
  3) salti di k: registrare k e il tempo fra le pose, poi provare a "scaldare" il laser prima della posa (firmware di prova).

## 04/12/2026 - RazorSensor: scan di prova con log grezzo (dati e script in `scheda_sensore/prove_2026-12-04/`)

- Strumenti nuovi (Python, `strumenti/`): `scanlog.py` (WebSocket cm + /gauge grezzo ~5/s, errori registrati: 0 errori su
  4655 letture col WebSocket aperto -> il file vuoto del 3/12 era colpa dello script PowerShell, non della macchina),
  `grab.py` (n letture /gauge in json), `wscmd.py` (comando al master via WebSocket).
- Mattina, gola vuota col riferimento del 3/12 sera: flat 13% alle 08:48 (il disegno era cambiato con lo scan di ieri),
  poi 18.9% con k 1.07: **sportello aperto, luce del giorno** (nel log: sportello aperto k 1.107; richiuso k 0.997).
  Con lo sportello aperto la luce ambiente NON e' trascurabile (+7-11% su k) -> scan sempre a sportello chiuso.
- `gauge_ref` nuovo a gola vuota e sportello chiuso (`vuota_rif_vecchio.json` / `vuota_rif_nuovo.json`): 97 us, picco
  2209, minimo 787 (36%), flat dopo 0.58%. Appena caricata la linea il flat e' gia' 9-13%.
- SCAN (08:55-09:10, cm 0-1583, 2.04 cm/s, `scan1/ws.txt` + `scan1/gauge.jsonl`, 3801 letture valide = 2.4 per cm).
  Analisi `analisi_scan1.py` (grafico `scan1.png`) e `analisi_scan1_b.py` (`scan1_centro.png`). FATTI:
  1. Rumore cm per cm: firmware (area + riferimento) 26.7 um, bordi 40% senza riferimento 29.2 um. Nessuno dei due
     metodi si avvicina a 10 um.
  2. Durante lo scan il flat salta fra DUE livelli, ~12.5% e ~18.7% (cm 85, 600, 720, 750, 1095, 1135), senza
     inserimenti e senza salti della posizione della linea (centro invariato ai salti). La differenza fra i due metodi
     salta negli stessi punti (+45 um -> -50 um): il "gradino" del firmware ai cm 600-1100 (1.22 -> 1.33) e' legato allo
     stato della luce; coi bordi senza riferimento quel tratto resta ~1.28.
  3. **Il diametro misurato dipende dalla posizione dell'ombra sul chip** (componente veloce, togliendo la media mobile):
     correlazione col centro firmware -0.85 (cm 0-530) / -0.71 (cm 530-1600), bordi40 -0.47 / -0.59. La linea si sposta
     lateralmente durante lo scan (centro 5-95%: +0.19..+0.55 mm) e il diametro cambia fino a 100-150 um su 0.3 mm di
     spostamento; la curva ha un tratto ripido fra centro 0.30 e 0.42 mm (~2 px) e la sua forma cambia con lo stato
     della luce. Togliendo la curva media per posizione resta 13-18 um (rms per lettura).
  4. Lettura -> lettura successiva (~0.4 cm, 0.2 s): 15 um (cm 0-530), 23-31 um (dopo).
- CONCLUSIONE (come deciso nel piano del 3/12: "se gli scalini restano -> il problema e' nella luce"): togliere il
  riferimento elimina solo la parte lenta legata al riferimento; l'errore dominante e' nella luce che arriva al chip
  (dipende da dove cade l'ombra e cambia stato da sola). Con questa illuminazione la strada solo software non porta a
  10 um. IPOTESI (non verificate): luce a grana fine/coerente non uniforme sulla scala di 1-2 px (macchie del laser);
  il cambio di stato a due livelli potrebbe essere un salto di modo del laser.
- Opzioni da decidere con Stefano: (a) LED + foro/diffusore al posto del laser (luce non coerente); (b) guida laterale
  che tenga ferma la linea sul chip (riduce il punto 3 ma non il 2); (c) mappa dell'errore in funzione della posizione
  (non regge: la mappa cambia con lo stato della luce).
- OSCILLAZIONE LATERALE (stesso scan1, `analisi_scan1_b.py`): il centro dell'ombra oscilla in modo regolare con periodo
  6.2-6.6 cm (= ~3.1 s a 2.04 cm/s), ampiezza ~50 um; il diametro letto oscilla con lo stesso periodo (12-28 um). Media su
  5-10 cm: differenze fra blocchi vicini 8.6 um (da 18). Dai disegni (build_profiler.py, STATO 7-8/10): rulli 2x625 Ø16
  = 5.03 cm/giro, ruota encoder Ø63.66 = 20 cm/giro -> nessun pezzo che gira ha ~6.3 cm. Di lato la linea e' tenuta solo
  dalle guide a J, gola 3.0 mm (gioco 1.7-1.9 mm con linee 1.1-1.3).
- SCAN 2 (stessa linea, stesso capo, stesso riferimento; 09:33-09:46, `scan2/`, cm 0-1537; scan1 ripulito dei dati
  registrati dopo la sua fine). Confronto `confronto_scan.py` (`confronto_scan.png`): allineamento scan2 cm 0 = scan1
  cm 20 (corr 0.90 sul profilo dei bordi).
  | metodo | livello (media 21 cm) scan2 - scan1 |
  | firmware area + riferimento | media **+103 um**, dev.std 55, da -28 a +201 |
  | bordi 40% senza riferimento | media **+6 um**, dev.std 21, da -47 a +70 |
  => il metodo del firmware non ripete il livello fra due scan (riferimento che invecchia/cambia stato); i bordi senza
  riferimento ripetono la forma del profilo e il livello medio.
  Oscillazione laterale: presente anche nello scan2 (periodo 6.3-6.5 cm, in tempo ~3.0-3.1 s, ampiezza meta': 20-30 um)
  ma NON negli stessi cm (correlazione centro scan1/scan2 0.14, nessun picco a +/-6 cm) -> NON e' una proprieta' della
  linea in quel punto; viene dalla macchina o dal moto. Velocita' dai tempi dei cm 1.77-2.31 cm/s (5-95%), la ricerca di
  periodicita' sui tempi dei messaggi non e' conclusiva (tempi WebSocket irregolari).
  Prossima prova proposta: scan a velocita' diversa (es. 1 cm/s): se il periodo resta ~3.1 s e' qualcosa nel tempo
  (regolazione del motore, bobina), se resta ~6.3 cm e' qualcosa che rotola con la linea.
- DESCRIZIONE DELLA MISURA ATTUALE (richiesta di Stefano, prima di toccare il firmware): `scheda_sensore/COME_MISURIAMO.md`.
  Fatto nuovo: la velocita' (messaggi speed, 1/s) oscilla con periodo **3.20 s**, +/-0.13 cm/s, in entrambi gli scan:
  stesso periodo dell'oscillazione laterale (3.0-3.3 s). La regolazione (`calculateSpeed`) corregge ogni secondo l'intera
  differenza in un colpo. IPOTESI: la regolazione fa oscillare il motore e la linea serpeggia. Prova proposta: scan a
  frequenza fissa (regolazione disattivata) invece che a velocita' diversa.
- Stefano: "la velocita' sembra costante" (a occhio; l'oscillazione misurata e' +/-6.5%, non visibile). Restano due
  ipotesi con lo stesso periodo: regolazione che oscilla / qualcosa di meccanico che gira ogni 3.2 s (bobina? non
  verificato che ci sia). **Master 1.0.5-alpha** (compilato, DA CARICARE): `scan_hz_fixed on` spegne la regolazione
  (niente SETHZ); il messaggio speed porta hz/fixed/sethz. Prova: scan a frequenza fissa col logger -> se l'oscillazione
  di 3.2 s sparisce e' la regolazione, se resta e' meccanica.
- SCAN 3 a frequenza fissa (master 1.0.5-alpha caricato da Stefano, verificato: PPC/buio/rif/cal intatti; `scan_hz_fixed on`,
  0 SETHZ; 10:26-10:39, cm 0-1586, `scan3/`). Velocita' (media / terzi / oscillazione):
  scan1 2.023 / 1.94-2.04-2.09 / 3.20 s +/-0.125; scan2 2.016 / 1.93-2.01-2.10 / 3.20 s +/-0.121;
  scan3 2.020 / 1.94-2.02-2.10 / 3.20 s +/-0.113.
  => **la regolazione negli scan 1-2 non ha avuto effetto** (stessa deriva +8% e stessa oscillazione a frequenza fissa):
  Stefano aveva ragione. Perche' i SETHZ non agiscano (UART? stato dello slave?) e' da capire, problema separato.
  => l'oscillazione e' **fissa nel tempo (3.20 s) con motore a frequenza costante**, mentre la velocita' della linea sale
  dell'8% man mano che la bobina si riempie -> e' un pezzo che gira col motore. Stefano: il supporto di avvolgimento
  e' ad espansione su 4 piedi, di fatto quadrato. Conto (IPOTESI): 4 cicli/giro -> un giro 12.8 s = ~26 cm di linea,
  lato ~6.5 cm; +8% di raggio = ~3.3 mm con 15.8 m di linea Ø1.2 -> larghezza della bobina ~2 cm. Da misurare il lato.
  Stefano: la velocita' non c'entra direttamente col diametro (giusto: il diametro dipende dalla posizione dell'ombra).
- Diametro scan3: rumore per cm 40 um (firmware) / 42 um (bordi40); contro scan1 i bordi40 danno +53 um di media
  (dev.std 31), forma corr 0.64 (scan1-scan2: +6 um, 0.90). Ombra in media su altri pixel: centro mediano +0.470 mm
  (scan1 +0.418, scan2 +0.364). Coerente con la grana della luce sotto i bordi.
- ERRORE PER POSIZIONE (scan1/2, `bordi_per_pixel.py`, `curva_centro.py`): la curva "errore di larghezza vs posizione
  dell'ombra" stimata su uno scan corregge l'altro da 36-40 a 26-29 um rms per lettura (circa 1/3 fisso, legato ai
  pixel); fase sub-pixel +/-7 um. Riferimento di stamattina a gola vuota, luce rispetto ai 7 vicini sui pixel dei bordi:
  px 60 -20%, 61 -21%, 63 +46%, 65 -22%, 66 -42%, 74 -11%, 79 -15%, 83-84 +10/12% (grana del fascio).
  Domanda di Stefano: lenti? Conto: granello/difetto su L2 (~22 mm dal chip) -> anelli ~sqrt(lambda z) = 0.12 mm = 2 px
  (la grana vista); L1 ~4 px; finestra del chip < 1 px. Le lenti ferme spiegherebbero la parte fissa, non quella che
  cambia. Prove proposte: pulizia L1/L2 con riferimento prima/dopo; L2 spostata di ~1 mm a gola vuota.
- LENTI PULITE + LASER RIALLINEATO (Stefano, 4/12 tarda mattinata). Gola vuota: col riferimento vecchio flat 26.5%,
  k 0.864; nuovo `gauge_ref` (97 us, picco 1999, minimo 379 = 19%, "bordi poco illuminati": la luce cala verso px 2,
  il fascio e' piu' spostato verso px ~80) -> flat 0.24%. GRANA (scarto dalla media dei 7 vicini, px 10-117):
  prima rms 10.7%, max 47% -> **dopo rms 6.3%, max 18%**; spariti i punti -20/-42/+46% ai px 60-66; il disegno della
  grana prima/dopo non si somiglia (corr -0.03) -> la grana grossa veniva dall'ottica (lenti/allineamento), non dai pixel
  del chip (che non cambiano). File `lenti_pulite_rif_vecchio.json`, `lenti_pulite_rif_nuovo.json`.
- L2 ALLONTANATA DA L1 (Stefano; di quanto: da annotare). Col riferimento precedente flat 8.4% (il disegno e' cambiato);
  nuovo `gauge_ref`: picco 1897 al px 84, minimo 328 (17%). Grana rms 7.1% (px 55-85: 5.5%), max 17%; con le lenti
  appena pulite 6.3% (6.0%), max 18%. Disegno della grana lenti pulite / L2 spostata: corr +0.50 (meta' resta uguale).
  => spostare L2 non migliora la grana; meta' della grana residua non dipende dalla posizione di L2.
  Ingrandimento: dal conto del 3/12 qualche mm di L2 cambia la misura di ~1-2 um (trascurabile).
- **SCAN 4 dopo pulizia lenti + laser riallineato + L2 spostata** (stessa linea, `scan4/`, cm 0-1588, riferimento fresco):
  | | scan 1-3 | scan 4 |
  | rumore per cm, bordi 40% senza riferimento | 27-42 um | **6.6 um** |
  | rumore per cm, firmware area + riferimento | 27-40 um | 22.3 um |
  | per lettura, bordi40 (togliendo la media mobile) | 19-46 um | 9.6-11.0 um |
  | pendenza bordi40 / posizione dell'ombra | -0.09 / -0.37 mm/mm | -0.03 / -0.007 |
  | flat durante lo scan | 9.6-19.2%, a due livelli | 10.1-12.4%, niente salti |
  => la dipendenza dalla posizione sul chip e' sparita per i bordi senza riferimento; la causa era la grana del fascio
  (ottica sporca/disallineata). Il firmware (area) resta a 22 um e segue k (corr +0.70/+0.84): metodo da sostituire.
  Tratto finale (ultimi 60 cm, fino al cm 1588): bordi40 **1.060** senza calibrazione (Stefano 3/12: tratto finale Ø 1.06;
  NB lo scan 4 arriva piu' vicino alla fine della linea dei precedenti, offset +57 cm rispetto allo scan1).
  Livello contro gli scan 1-3: -47/-54/-103 um (ottica diversa: non confrontabile, non si sa quale fosse giusto).
  Un cm col firmware a 0 (cm ~190, misura fallita). Profilo: ~1.25 fino al cm ~1100, poi conicita' fino a 1.05,
  rigonfiamento a cm ~1465 (visto anche nello scan 1).
  PROSSIMO: secondo scan nelle stesse condizioni per la ripetibilita' del livello; poi bordi 40% nel firmware (3 decimali,
  valore del cm dalle misure di quel cm invece della mediana delle ultime 7).
- **SCAN 5 di ripetibilita'** (stesse condizioni dello scan 4, nessun tocco all'ottica, `scan5/`; scan4 ripulito dei dati
  dello scan5 registrati in parallelo; escluse le letture dell'uscita della coda, centro |c| > 1.5 mm):
  rumore per cm bordi40 scan4 6.6 um / scan5 10.3 um (robusto 8.6, 7 salti > 50 um); forma scan5 vs scan4 corr 0.997;
  **livello scan5 - scan4 = -31 um** (dev.std 7 su medie di 21 cm) -> errore di LIVELLO fra caricamenti, fuori
  tolleranza; firmware +164 um. Flat durante lo scan stabile ma diverso: scan4 10.3%, scan5 13.3%; gola vuota fra i due
  scan 9.7% -> 12.3%, dopo lo scan5 16.8%: lo stato della luce si fissa al caricamento e resta. Centro +0.434 / +0.497
  (1 px: spiega <= 2 um con la pendenza attuale).
  IPOTESI (non provata): il laser cambia modo per la luce rimandata dalla linea all'ingresso/uscita (la prova di
  riaccensione del 3/12 non la esclude: alla stessa temperatura puo' tornare nello stesso modo).
  Proposto: 1) bordi 40% nel firmware (3 decimali, valore del cm dalle misure del cm); 2) prova da fermo: punta 1.57
  inserita/tolta ~10 volte, larghezza vs stato della luce.
- **PROVA SPORTELLO a gola vuota** (Stefano aveva messo una guarnizione fra sportellino e castello del laser PRIMA dello
  scan 5 -> scan 4 e 5 non erano nelle stesse condizioni). Log `sportello/` e `sportello_senza_guarnizione/`,
  analisi `analisi_sportello.py`, `sportello_segmenti.py` (periodi a sportello chiuso e fermi, disegno della luce
  confrontato col periodo precedente, rms del rapporto pixel per pixel, energia tolta):
  | | cambio del disegno fra due chiusure |
  | sportello chiuso, nessuno tocca (11:43-11:46) | 0.1% |
  | CON guarnizione, 5 aperture (20 s aperto) | 2.5-3.6% a chiusura, dopo la serie 4.5-5.5% dal punto di partenza |
  | togliere la guarnizione | 7.5% |
  | SENZA guarnizione, 5 aperture | 0.3-1.2% a chiusura |
  => aprire/chiudere lo sportello cambia in modo permanente la luce sul chip: con la guarnizione ~3 volte di piu'.
  Qualcosa nel percorso della luce si muove quando si tocca lo sportello / il castello (laser nella sede, L1, carrello
  L2 o il castello intero: non ancora individuato). Spiega lo "stato fissato al caricamento" (per caricare si apre).
  Fatto collaterale: circa un frame ogni pochi secondi ha k 1.15-1.33 (impulso laser piu' energico), anche a sportello
  chiuso; causa non nota.
- **SENZA L2** (Stefano l'ha tolta, gola vuota, `senza_L2.json`): picco 1586 al px 81, minimo 27%, grana 11.1% (max 43%);
  il calo di luce verso px 2 c'e' anche senza L2 (viene da laser/L1); la grana non nasce in L2.
- **DUE STATI DEL LASER** (senza L2, 1.5 min, 329 misure da 8 frame, `senza_L2_modi/`): k 0.81 nell'84% delle misure,
  ~1.00-1.02 (fino a 1.32) nel 16% -> energia +24%; valori intermedi = misure che mescolano frame dei due stati.
  Il DISEGNO e' diverso fra i due stati: 4.0% rms (normali fra loro 0.03%, energiche fra loro 0.7%), con un'inclinazione
  lungo il chip (+4..+6% a sinistra, -3..-9% a destra) -> nello stato energico cambia la forma del fascio, non solo la
  potenza. Intervalli fra misure energiche irregolari (0.2-7.7 s). Stefano: vede la luce del laser pulsare "anche da
  prima". IPOTESI: il laser salta fra due modi/regimi di emissione (impulso di 97 us; il driver interno potrebbe non
  stabilizzarsi). Possibile rimedio software: k per singolo frame e scarto dei frame nello stato minoritario.
- **Master 1.0.6-alpha** (compilato, DA CARICARE; Stefano ha detto si'): scarto frame per frame dei frame nel secondo stato
  del laser (+/-8% dalla mediana dell'energia degli 8), diametro = bordi 40% luce locale senza riferimento ne'
  calibrazione (default; `gauge_method area` per il vecchio), valore del cm = mediana delle misure di quel cm, 3 decimali.
  Dettagli in FIRMWARE.md. Prossimo: caricare, rimontare L2 se non fatto, gauge_ref, scan senza guarnizione col logger.
- **SCAN 6 col master 1.0.6-alpha** (caricato e verificato; L2 rimontata, sportello delle lenti chiuso senza guarnizione e
  non riaperto; nuovo `gauge_ref`: esposizione 82 us, picco 2149 al px 96, minimo 180 = 8% -> fascio fuori centro,
  bordi della linea su 1000-1300 mV; `scan6/`, cm 0-1589):
  | | scan 6 (valori del FIRMWARE per cm) |
  | rumore per cm | **6.2 um** (robusto 5.2), nessun salto > 50 um, 9 > 30 um |
  | cm a zero | 0 su 1590; misure per cm 4.3 in media (min 1) |
  | frame scartati (secondo stato del laser) | 1.8% (581 su 32232) |
  | livello contro scan 4 (bordi 40%, ottica diversa: L2 tolta e rimessa, riferimento nuovo) | **+8 um**, dev.std 4 |
  | forma contro scan 4 | corr 0.999 |
  Livelli (medie di 50 cm): 1.188 (cm 0) / 1.248-1.254 (cm 100-1100) / 1.190 / 1.136 / 1.129 / 1.096 (cm 1500).
  => PRIMO RISULTATO DENTRO LA TOLLERANZA: rumore 6 um per cm e ripetibilita' del livello 8 um fra due scan con
  ottica smontata e rimontata in mezzo. Restano da fare: altri scan di ripetibilita' (caricamento con sportello
  invariato), verifica assoluta con un diametro noto (punta 1.57 o spina), fascio da ricentrare, causa del secondo stato
  del laser, perche' SETHZ non agisce.
- **SPINA 1.57 da ferma col 1.0.6** (Stefano: micrometro 1.57; sportello lenti chiuso; `spina157_1..5.json`, `strumenti/ins.py`):
  1.5475 / 1.5408 / 1.5619 / 1.5547 / 1.5573 -> media **1.5525**, dev.std fra inserimenti **7.5 um** (escursione 21),
  dentro l'inserimento 0.2-0.8 um; legame col centro -0.036 mm/mm (posizioni -0.08..+0.25 mm). Scarto dal micrometro
  **-18 um** (+/-5 per la risoluzione 0.01 del micrometro). Area con la calibrazione degli aghi: 1.655-1.678 (+95 um).
  3/12 (ottica sporca, bordi 40% offline): media 1.576, dev.std 15.7 um. Al 50% la stessa spina leggeva ~23 um in piu'
  -> l'assoluto dipende dalla soglia: serve una correzione tarata su piu' diametri noti (aghi 0.85 / 0.90 / 1.88).
- AGO 0.85 da fermo (parte cilindrica; `ago085_1..3.json`): 0.8284 / 0.8330 / 0.8621 -> media 0.8412 (-9 um), escursione 34 um.
- **CONFRONTO COL MICROMETRO SULLA FLY LINE** (Stefano: punti segnati, micrometro nel punto, segno portato al sensore;
  `punti_linea.csv`, `strumenti/punto.py`; Stefano non ha pezzi rigidi e il riferimento d'uso e' il micrometro):
  10 punti 1.22-2.20 mm: scarto laser - micrometro medio **+4.7 um** (incertezza della media ~+/-7 -> nessun errore
  sistematico, NESSUNA correzione nel firmware), dev.std 20.7 um (da -21 a +48); ne' offset ne' scala la riducono.
  Stesso punto rimisurato col micrometro: 2.06 -> 2.04 (20 um) -> la dispersione e' dello stesso ordine della
  variabilita' del micrometro sulla linea (PVC, ovalita', posizione). Stefano: "stiamo facendo esattamente quello che
  farei in una lettura tradizionale". Il laser ripete meglio (6 um per cm, 8 um di livello fra scan, 7.5 um fra
  inserimenti della spina, < 1 um da fermo).
  DECISIONE: metodo 1.0.6 (bordi 40% senza riferimento e senza calibrazione) accettato come misura; la calibrazione
  degli aghi non si usa piu'.
- **FASCIO RICENTRATO E LASER INCOLLATO** (Stefano: laser mosso a mano, bloccato con resina UV; monitor
  `strumenti/centratura.py` -> `centratura.log`): baricentro della luce px 83 -> **64.5** (obiettivo 63.5), sinistra/destra
  0.35 -> **0.92**, invariato dopo l'incollaggio (64.6 / 0.92). Nuovo `gauge_ref` (`rif_centrato.json`): 97 us, picco 1900,
  **minimo 1091 = 57%** (prima 8%), grana rms **5.4%** (px 45-95 5.2%), max 15%; storia: sporca 10.7% / lenti pulite 6.3% /
  fuori centro 7.4% / centrato 5.4%. Il secondo stato del laser c'e' ancora (frame scartati in 5 misure su 20).
- **SCAN 7, LINEA NUOVA** (fascio centrato, firmware 1.0.6, `scan7_linea_nuova/`, grafico `scan7.png`): cm 0-1569, linea
  conica 1.04 -> 1.84 (cm 0-1250), 1.84 fino al cm ~1450, poi cala (1.40 / 1.07 negli ultimi 100 cm).
  Rumore per cm (firmware) 9.0 um (robusto 7.3), 3 salti > 50 um; PER DIAMETRO: 6.5 um (Ø 1.09) / 7.4 (1.19) / 7.1 (1.34) /
  9.5 (1.60) / 9.4 (1.76) / 11.0 (1.84) -> il rumore cresce col diametro (causa non nota: linea o misura).
  Frame scartati 2.6%; flat 9.2%; centro +0.28..+0.54.
  Due cm a 0: il 1569 (fine) e il **583**: misura fallita "energia laser anomala" (k fuori 0.5-1.5, controllo del
  metodo dell'area) -> buffer svuotato -> NAN. DA CORREGGERE nel firmware: in modo "edge" il controllo di k non deve
  invalidare la misura.

**Master 1.0.7-alpha (4/12, compilato, da caricare)**: corretto il cm a 0 dello scan 7. In modo "edge" i controlli del
metodo dell'area (k fuori 0.5-1.5, pochi pixel illuminati, area nulla) restano solo come annotazione: la misura coi
bordi vale lo stesso, il buffer non si svuota. Prossimo: ripetere lo scan della stessa linea nuova (scan8), sportello
chiuso, per capire se il rumore che cresce col diametro e' della linea o della misura (stessi cm rumorosi = linea).

**Scan 8 (4/12, master 1.0.7, stessa linea nuova dello scan 7, stesso capo, sportello chiuso)** — `scheda_sensore/prove_2026-12-04/scan8_linea_nuova`, analisi `confronto_7_8.py`:
- nessun cm a 0 (scan 7 ne aveva uno da "energia laser anomala"); frame scartati 1.6%.
- allineamento cm a cm senza spostamento (corr 0.999); livello scan8 - scan7: -7.6 um di media, dev.std 15 um.
- rumore cm-cm (scarto dalla media mobile di 21 cm), per fascia di diametro:
  | Ø mm | rumore 7 | rumore 8 | correlazione 7/8 | parte non ripetuta |
  |---|---|---|---|---|
  | 0.90-1.20 | 7.5 | 7.3 | +0.10 | 7.0 |
  | 1.20-1.45 | 9.3 | 7.9 | +0.21 | 7.7 |
  | 1.45-1.70 | 11.1 | 12.3 | +0.56 | 7.8 |
  | 1.70-1.90 | 13.2 | 14.7 | +0.65 | 8.3 |
- FATTO: la parte che NON si ripete fra i due scan (rumore della misura) e' 7-8 um per cm a tutti i diametri.
  Il rumore in piu' nella parte spessa si ripete negli stessi cm -> e' la linea (variazioni vere di ~10-12 um da cm a cm).
  Il "rumore che cresce col diametro" dello scan 7 e' quindi della linea, non della misura.
- Nota dati: il log dello scan 7 conteneva la coda di un passaggio precedente e l'inizio dello scan 8: rifilati per tempo
  (inizio scan 8, cm 0-34, spostato nella cartella dello scan 8; mancano ~10 cm fra i due logger).

**Micrometro ogni metro sulla linea degli scan 7/8 (4/12)** — `micrometro_ogni_metro.txt` (0 = punto sotto il sensore a
inizio scan, micrometro a 0.01 mm), analisi `confronto_micrometro_metro.py` (valore scan = media cm ±1, metro M = cm 100M-3;
lo scarto di posizione non si determina dai dati entro ±6 cm, sui tratti quasi costanti non conta).
- 1-14 m (14 punti): scan7 - mic **+1.5 um** di media, rms 13; scan8 - mic **-5.6 um**, rms 12; media dei due scan - mic
  -2.1 um, rms 10, max 25.
- **scan7 - scan8 negli stessi punti: rms 14 um, max 30 um (5 m: 1.247 vs 1.217)** -> il livello del laser non si ripete
  meglio di ~10 um per scan su tratti di 3 cm; e' il limite principale oggi (vs micrometro letto a 0.01, gia' visto
  variare 20 um su PVC).
- 15 m (1.52) e 15.58 m (1.09) sono in rastremazione posteriore (~14 um/cm): lo scan passa da 1.52 al cm ~1512 e da 1.09 al
  cm ~1557, cioe' 45 cm fra i due segni contro 58 misurati -> posizione di uno dei due segni (o del metro) da ricontrollare;
  esclusi dal confronto.
- 0 m fuori scan (primo cm valido dopo l'offset).

### PUNTO FERMO RazorSensor — 4/12/2026 (tag git `razorsensor-base-2026-12-04`, master 1.0.7-alpha)
Base di confronto per ogni modifica successiva.
- CHIUSO (metodo): bordi al 40% su raw-buio, senza riferimento ne' calibrazione; scarto frame per energia; media
  vs micrometro -2 um su 14 punti (1-14 m); rumore cm-cm 7-8 um a tutti i diametri; scan ripetuti allineati cm per cm;
  ottica pulita, fascio centrato (px ~64.3), laser incollato con resina UV; guarnizione sportello tolta.
- APERTO (precisione): **il livello si sposta ~10 um fra due passaggi (fino a 30 um in un punto)** -> prossimo problema.
  Poi: una sola linea provata (PVC); laser a due stati (filtrato, causa ignota); luce che cambia a ogni chiusura dello
  sportello; SETHZ senza effetto; supporto bobina quadrato (oscillazione velocita' 3.2 s); distanza fra i segni 15 e
  15.58 m da ricontrollare.
- Prossima domanda: perche' il livello cambia fra due passaggi della stessa linea.

**Correzione sull'offset 2.8 cm (4/12)**: dal codice, `reset` e l'avvio impostano l'encoder a 2.8 x PPC, quindi
cm = encoder/PPC - 2.8 parte da 0 esattamente col punto che e' sotto il sensore in quel momento. I 28 mm servono solo al
goto (riga ~1198), non spostano lo scan. Il cm N contiene la mediana delle misure fatte fra N-1 e N (centro N-0.5).
=> metro M = cm 100M (non 100M-3 come scritto sopra). Rifatto con offset 0, 1-14 m: scan7 - mic +2.0 um (rms 15),
scan8 - mic -1.5 um (rms 17), media dei due +0.2 um (rms 14, max 23), scan7 - scan8 rms 16 max 25. Conclusioni invariate.

**Prova del nastro a 2 m (4/12)** — `scheda_sensore/prove_2026-12-04/nastro_2m`: segno 0 sotto il laser, Reset Posizione,
nastro adesivo col centro a 2.00 m (metro). Domanda: lo scan e' spostato di 2.8 cm (offset ruota-sensore)?
- valori per cm del firmware: 200 = 1.109, **201 = 2.399, 202 = 2.600**, 203 = 1.311 (parziale), 204 = 1.108.
- misure singole posizionate nel tempo: nastro da ~200.1 a ~202.2 cm -> **centro ~201.1 cm** (incertezza ~0.3-0.4 cm:
  passo delle misure 0.35 cm + ritardo della lettura /gauge).
- FATTO: nessuno spostamento di 2.8 cm (sarebbe centro a 197.2 o 202.8 con inizio a ~201.8, i dati danno inizio a 200.1).
  Resta **~+1 cm** fra scan e metro a 2 m. Su 2 m sarebbe 0.5%, 5 volte l'incertezza del PPC (0.1%) -> piu' probabile
  uno scarto fisso all'inizio. IPOTESI: il punto dove il fascio incrocia la linea non e' esattamente dove e' stato
  messo il segno 0; o posizione del nastro/lettura del metro. Larghezza del nastro da chiedere (dai dati ~2.1 cm).
  Larghezza del nastro (Stefano): poco meno di 24 mm. Con i bordi visti (inizio fra 199.91 e 200.28, fine fra 202.10 e
  202.39) e larghezza 2.4 cm -> centro 201.1-201.2 cm (meno il ritardo della lettura /gauge, qualche mm) -> **scarto ~+1.0-1.1 cm** confermato.

**Cambio di paradigma dello zero (4/12, decisione di Stefano): master 1.0.8-alpha** — il segno 0 si mette sull'asse
della ruota encoder (visibile), non sotto il laser (dietro, poco visibile; prima allineato "a occhio sul centro del
sensore", probabile origine del +1 cm). Al reset l'encoder vale 0; posizione = encoder/PPC - 2.8 -> il segno della
ruota diventa cm 0 quando arriva al laser. ATTENZIONE: tutti gli scan fino al 4/12 (1.0.7 e prima) hanno lo zero sotto
il laser; uno zero messo sulla ruota con quei firmware sposta il profilo di +2.8 cm.
Verifica da fare dopo il caricamento: nastro a 2 m dal segno sull'asse della ruota -> deve cadere a cm 200 (se cade
altrove, e' MEAS_OFFSET_CM 2.8 da correggere: e' anche la sua misura).

**Prova pallina di colla a 3 m, zero sull'asse della ruota, master 1.0.8 (4/12)** — `prove_2026-12-04/colla_3m_zero_ruota`:
- per cm: 299 = 0.991 (basso), **301 = 1.567** (cm 300-301), resto 1.09-1.14.
- misure singole: ombra larga 2.03 mm (pallina, bordi px 49.6-81.6) a **~300.8 cm** (fra 300.35 e 301.18; una sola
  misura, quindi pallina < ~0.8 cm). Prima, a ~298.2-298.8, un "nessun cavo" e un'ombra stretta 0.62 mm: 2.4 cm prima
  della pallina. IPOTESI: la pallina che passa nella guida/rulli prima del laser fa saltare la linea.
- FATTO: lo zero sulla ruota funziona (nessuno spostamento di 2.8 cm). Resta **~+0.8 cm (±0.4)**, simile al +1.1 cm del
  nastro con lo zero sotto il laser. Da una sola prova non si separa errore dei 28 mm, posizione dello zero a occhio,
  ritardo di lettura. Se fosse tutto dei 28 mm, la distanza vera sarebbe ~3.6 cm: NON corretto finche' non si ripete.
- Ripetizione (scan 2, solo /export per cm, logger spento): eccesso al cm 301 +133 um e 302 +29 um -> pallina a **~300.9**
  (scan 1: ~300.7-300.8). Lo scarto **+0.8-0.9 cm si ripete**. Disturbo prima della pallina: cm 298 -595 um, 299 -98 um
  (scan 1: 298.2-298.8) -> ~2-3 cm prima della pallina. IPOTESI: e' la pallina che passa sotto la ruota/rullo (2.8 cm
  prima del laser) e fa sobbalzare la linea. Se cosi', la distanza ruota-laser NON e' 3.6 cm, quindi lo scarto non viene
  dai 28 mm: MEAS_OFFSET_CM NON corretto. Prossima prova: pallina a ~10 m (scarto fisso ~+0.8 -> zero/inizio; scarto
  che cresce a ~+2.7 -> scala, per es. linea allungata dal tiro rispetto al metro a riposo).

**Prova palline ogni 3 m, zero sulla ruota, master 1.0.8 (4/12)** — `prove_2026-12-04/palline_ogni_3m` (ws + gauge + export).
Le palline non si vedono nei valori per cm (mediana di ~5 misure, la pallina ne tocca 1): trovate nelle misure singole
(/gauge campiona ~1 misura su 2, alcune palline perse). Ogni pallina = un calo ~2 cm prima (IPOTESI: passaggio sotto
ruota/rullo) + un picco al laser.
| pallina (metro) | picco al laser | scarto |
|---|---|---|
| 3 m (prova precedente, 2 scan) | ~300.8 | +0.8 |
| 6 m | 603.5 | +3.5 |
| 9 m | 905.5 | +5.5 |
| 12 m | picco perso (calo a 1204.1) | (~+6?) |
| 15 m | 1507.7 | +7.7 |
- FATTO: lo scarto CRESCE con la lunghezza, ~0.5% (retta per l'origine 0.54%): lo scan legge la linea ~8 cm piu' lunga su
  15 m rispetto al metro. Non e' uno scarto fisso all'inizio ne' i 28 mm.
- Incompatibile con la taratura del PPC (27/11: 8 corse, media 30.017, dispersione +/-0.13%).
- IPOTESI: (a) la linea sotto tiro nella macchina e' allungata ~0.5% rispetto a quando e' misurata a riposo (questa linea
  nuova; il PPC fu tarato su un'altra); (b) le distanze fra palline non sono esattamente 3.00 m; (c) scorrimento ruota.
  Prova proposta: distanza fra due palline misurata a riposo e poi tirata a mano con forza simile a quella della macchina.
- DECISIONE (4/12, Stefano): 7.7 cm su 15 m sono troppi -> **PPC 30.02 -> 30.18** (setppc:30.18 via WebSocket, EEPROM,
  riletto 30.1800). Calcolo: retta dello scarto 0.55% (300/600/900/1500 cm) -> 30.02 x 1.0055 = 30.185. Vale anche per il
  goto. ATTENZIONE: la taratura del 27/11 (goto 1500 su un'altra linea) dava 30.02 +/-0.13%; se la causa e' l'allungamento
  di questa linea, su altre linee 30.18 puo' sbagliare nell'altro verso. Verifica: rifare lo scan delle palline (atteso
  300/600/900/1200/1500 entro ~1 cm), poi una linea diversa.

**Verifica PPC 30.18 (4/12)** — `prove_2026-12-04/palline_ppc3018`, stessa linea, stesse palline, zero sulla ruota:
- pallina 15 m: picco a **1505.3** (atteso ~1500; con 30.02 era 1507.7 -> riscalato sarebbe 1499.7). 6 m: calo a 598.3-598.7
  (run 30.02: 601.4 -> riscalato 598.2, coerente). 3 m: cali a 298.1-298.6 e 303.1-303.5, nessun picco. 9 e 12 m: niente.
- coda della linea: run 30.02 ultimo cm 1564 (46 953 impulsi), run 30.18 ultimo cm 1562 (47 141 impulsi) -> **lo stesso
  tratto di linea ha contato lo 0.4% di impulsi in piu' nel secondo passaggio** (6 cm su 15 m).
- FATTO: la lunghezza letta varia fra due passaggi consecutivi di ~0.4%, quanto la correzione fatta. Con due corse non si
  puo' dire se 30.18 sia giusto. Il 27/11 la dispersione era +/-0.13% (altra linea, goto).
- FATTO: le palline di colla non sono marcatori affidabili: a volte picco, a volte calo (colla trasparente?), il logger
  vede ~1 misura su 2 e le perde. Il nastro da 24 mm invece si vede bene anche nei valori per cm.
- PPC lasciato a 30.18 per ora (fra le due corse). Prossimo: marcatori di nastro (2-3 lungo la linea) e 3 corse di fila
  senza toccare niente -> dispersione vera e PPC medio.

### 5 dicembre 2026 — impulso del laser: stabile al sensore (master 1.0.8-alpha)
Stefano: profilo dello scan "troppo rumoroso"; vede il laser instabile a occhio nudo.
- Gola vuota (`prove_2026-12-05/rumore1`, `strumenti/piatto.py`): norm NON piatto, sd 15% (cali fissi px 28-29, 44, 51, 88,
  stessi valori lettura dopo lettura). Non e' nuovo: a vuoto il 4/12 sd 14%, scan3 24%, sportello 16%, con i cali in posti
  diversi ogni volta (55-57; 84-86; 19-25).
- **Scansione dell'impulso** a gola vuota (`impulso/`, `strumenti/impulso.py` + `impulso_analisi.py`), ~30 s per durata,
  senza gauge_ref, poi ripristinato 97 us. Energia per misura = media (raw-dark) px 16-125:
  | us | letture | energia mV | sd fra misure | frame scartati | saturi |
  | 20 | 142 | 348 | 1.1% | 4.9% | 0 |
  | 40 | 143 | 671 | 0.5% | 0.8% | 0 |
  | 60 | 144 | 995 | 0.5% | 1.0% | 0 |
  | 97 | 80 (*) | 1591 | 0.3% | 1.7% | 1 |
  | 150 | 145 | 2436 | 0.2% | 2.1% | fino a 92 |
  | 300 | 145 | 2884 | 0.2% | 0 | fino a 124 |
  (*) la prima corsa a 97 us e' stata sovrascritta dalla seconda (stesso nome file).
- FATTO: oggi nessuna misura oltre +/-8% dalla mediana a nessuna durata (k max 1.035 a 97 us); il secondo stato del laser
  del 3/12 (k +24% nel 16% delle misure) oggi non si vede. Energia lineare con la durata (~16.5 mV/us) fino alla saturazione.
- Deduzione: l'energia di ogni impulso e' stabile entro lo 0.3%, quindi lo sfarfallio visto a occhio (potenza media =
  energia x frequenza degli impulsi) dovrebbe venire dal RITMO degli impulsi (pose irregolari), non dall'impulso. Non misurato.

### 5 dicembre 2026 — scan a passi (stop and go): il rumore nasce fra una misura e l'altra, non dal moto
Idea di Stefano: avanzare 1 cm, misurare a linea FERMA, ripetere. `strumenti/passi.py` (goto N, 1 s di assestamento, ~10
letture /gauge in 2 s, monitor di stop), `passi_analisi.py`, `passi_confronto.py`. Linea da ~2.2 mm in testa (scende a ~1.96
a 200 cm), zero a occhio sul segno.
- `passi_A`: abortito al 2o passo, la linea si era sganciata dalla ruota (Stefano). Nello stesso momento l'app ha acceso lo
  scan per 1.2 s (conseguenza dello sgancio, non chiarito). Goto di 1 cm: ~2 s quando la linea e' agganciata.
**ERRORE CORRETTO (5/12 pomeriggio):** le prime analisi di oggi usavano il campo `diam` di /gauge, che in modo "edge" e' il
vecchio metodo dell'AREA non calibrato. Il valore del firmware (cm, export) e' `e40` (`master_razorgauge.ino` riga 696:
`v = gMethodEdge ? e40 : calA*d+calB`). Rifatto tutto con e40 = (xr-xl)*0.0635 (gli script ora usano e40). Numeri sotto = e40.
- `passi_B` (cm 1-200, 199 passi validi, ~18 min): misura ripetuta a linea ferma dev.std mediana **2.1 um**; da passo a passo
  **17.6 um** (dev.std salti/sqrt2), 16 salti > 50 um; diametro contro centro nella gola corr -0.15.
- `passi_C` (ripasso cm 1-60, linea riportata a mano al segno, Reset Posizione): contro B nessuno spostamento -3..+3 cm fa
  combaciare bene (dev.std differenza 25-28 um); correlazione profili +0.21; differenza media C-B **-5 um**; medie di 5 cm:
  dev.std differenza 15 um (corr +0.25), di 10 cm 11 um (corr +0.36). Differenza di diametro contro differenza di centro
  corr -0.28.
- FATTO: a linea ferma la misura ripete entro ~2 um, ma rimisurando lo stesso cm in un altro passaggio cambia di ~18 um
  (casuale); il livello medio dei due passaggi coincide entro 5 um. Il rumore da cm a cm non si ripete fra i passaggi
  (non e' la linea) e non nasce dal movimento durante la misura.
- IPOTESI (non verificate): appoggio/rotazione della linea nella gola (ovalita'). Lo scan continuo fa la mediana di misure in
  posizioni diverse dentro il cm -> dovrebbe mediarla.
- Prossimo: due scan CONTINUI consecutivi dei primi 2 m della stessa linea col logger, confronto cm per cm come B/C.

**Rullo a molla e recupero del PVC (5/12)** — la linea passa fra ruota encoder e rullo a molla e arriva al laser 28 mm dopo
(`COME_MISURIAMO.md`). Stefano: alzare il rullo a linea ferma non prova lo schiacciamento (il punto sotto il laser e' gia'
passato dal rullo) -> prova col tempo: goto di 1 cm e 2 min di letture a linea ferma, 4 punti (`recupero/`, `passi.py ... 1 0 120`,
`strumenti/recupero_analisi.py`).
| cm | primi 5 s | dopo 90-120 s | centro |
| 61 | 2.1789 | 2.1957 (+17 um) | fermo |
| 62 | 2.1834 | 2.1835 (0) | fermo |
| 63 | 2.2405 | 2.1948 (**-46 um**) | +0.034 mm |
| 64 | 2.1544 | 2.1485 (-6 um) | fermo |
(valori e40; la prima versione di questa tabella era sul campo `diam` = area, sbagliato)
- FATTO: nessun recupero sistematico (se il PVC recuperasse salirebbero tutti) -> schiacciamento del rullo non visto.
- FATTO: a linea ferma la lettura puo' DERIVARE di decine di um in 2 min, nei due versi (2 punti su 4). I ~2 um "da ferma"
  valevano per 2 s.
- Da separare: linea che si assesta dopo la fermata (torsione/tensione) oppure deriva del sensore (come il 3/12). Prova
  proposta: spina d'acciaio 1.57 nella gola 5-10 min (l'acciaio non si assesta).
- IPOTESI non provata (calcolo dai dati del 3/12: ingrandimento 1.081 col chip 2.5 mm sotto la linea -> sorgente ~33 mm):
  l'altezza della linea nella gola cambia la larghezza dell'ombra ~0.35%/0.1 mm (~8 um su 2.2 mm); il "centro" registrato
  e' solo laterale, l'altezza non si vede.

**Spina 1.57 ferma 10 min (5/12)** (`spina_10min/`, logger + `strumenti/deriva.py`, valore e40): 2765 letture, mediana per
minuto **1.5752-1.5757** (+0.5 um in 10 min), dev.std dentro i 2 min 0.8-0.9 um, centro +0.1726 -> +0.1748, bordi xl/xr fermi
entro 0.01 px, k 0.965-0.966, picco 2028-2032. Assoluto: **+5 um** dal micrometro (1.57, risoluzione 0.01) -> scala a posto
(la "-80 um" scritta prima era il campo `diam` = area, errore di lettura).
- FATTO: il sensore NON deriva in 10 min. La deriva a linea ferma viene dalla LINEA (assestamento/movimento nella gola a
  motore fermo), non dal sensore. La strada e' meccanica (guida, tensione, gola).

**Quote della gola dal modello (5/12, domanda di Stefano)** — `strumenti/quote_gola.py` su `integrazione_profiler/
FlylineProfiler_RazorGauge_assieme.glb` + `_pezzo_unico.stl` (5/11), asse linea X 22.22, fondo linea di progetto Y 66.91:
cima ruota encoder (Z 49.55) Y 66.83 (-0.08); guida J lato ruota (Z 31-37) Y 66.61 (**-0.30**); sotto il laser (Z 14-24) nessun
fondo (slitta a Y 58.11, -8.8); guida J lato rullo (Z 3-13) Y 66.61 (-0.30); cima rullo inferiore (Z -6.45) Y 66.91 (0).
- FATTO (modello): la linea e' tesa fra ruota e rullo inferiore (56 mm) e in mezzo non tocca niente: J solo laterali, fondo
  0.3 mm sotto, sopra il chip fondo assente. L'altezza al laser la decidono tensione e memoria/torsione della linea.
- IPOTESI: altezza variabile al laser (0.2-0.3 mm possibili) x ingrandimento del fascio divergente (~8 um/0.1 mm su 2.2 mm)
  -> spiegherebbe i ~18 um fra passaggi e la deriva a linea ferma. Da verificare: pezzo sul banco = modello del 5/11?;
  prova a linea ferma spingendo la linea giu'/su di poco sotto il laser.

**Prova pressione sulle guide (5/12)** — sportello aperto, linea ferma, logger (`pressione/`). Stefano: 3 pressioni per lato
con uno stecchino (prima lato rullo), poi sollevata in mezzo. Valori e40 per secondo:
- 0-38 s senza toccare (linea appena ricaricata): **2.175 -> 2.140 (-35 um in 25 s)**, poi fermo; centro +0.205 -> +0.30.
- 40-110 s pressioni: la linea si sposta soprattutto DI LATO (centro +0.5...+1.2 mm), e40 2.15-2.20 senza schema
  premo/lascio -> la prova "solo altezza" non e' riuscita (lo stecchino sposta in tutte le direzioni).
- 112-129 s a riposo dopo: **2.167-2.190**, centro +0.51...+0.60 -> 30-50 um sopra il valore prima dei tocchi, e anche a
  riposo e40 varia di 23 um in 15 s col centro quasi fermo.
- FATTO: lo stato in cui la linea si ferma nella gola cambia la lettura di decine di um anche SENZA spostamento laterale.
  Due spiegazioni compatibili: altezza sotto il laser (linea in aria, fascio divergente) oppure rotazione di una linea
  ovale. Prova proposta per separarle: rotazione a mano della linea ferma, 8 posizioni su mezzo giro.

**RITIRATA l'ipotesi "altezza della linea x fascio divergente" (5/12)**: era gia' smentita il 3/12 (conto L1+L2 dal CAD:
fascio collimato, 1 mm di altezza = < 0.7 um; il 1.081 era un effetto della soglia 50%, al 40% la spina legge 1.5755).
Stefano: la linea e' tonda (ovalita' esclusa).
- Luce nel fondo dell'ombra (`strumenti/fondo_ombra.py`, prova pressione): linea 4.3-7.3%, spina 3.6-4.7%; corr e40/fondo
  -0.23 (-6 um per 1%): nei primi 38 s e40 -34 um con fondo +1% -> la trasparenza del PVC non basta a spiegarlo.
- Nella prova pressione corr e40/centro +0.44. IPOTESI: il disegno fisso della luce sul chip (a vuoto sd 15%, cali di
  pixel) sposta il bordo al 40% (luce LOCALE) quando i bordi dell'ombra cadono su punti diversi del disegno; la spina ferma
  non lo mostra. Contro: il 4/12 su 5 inserimenti della spina -36 um/mm (debole, lineare). Prova proposta: spina spostata
  di lato a piccoli passi, e40 contro centro.
- Stefano: il laser NON attraversa il PVC -> ipotesi trasparenza esclusa (la luce nel fondo dell'ombra non viene dalla linea).

**SPINA SPOSTATA DI LATO (5/12)** — sportello aperto, spina 1.57 spostata a piccoli passi da parete a parete (`spina_laterale/`,
`strumenti/laterale.py`, `bordi_normalizzati.py`). Valori e40 per posizione (letture quasi ferme):
| centro | e40 | n |
| +0.25 | **1.528** | 40 |
| +0.35 | 1.549 | 66 |
| +0.375 | 1.564 | 71 |
| +0.975 | 1.575 | 27 |
| -0.35 | 1.592 | 5 |
- FATTO: lo STESSO oggetto rigido legge da 1.528 a 1.59 secondo la posizione laterale, cambi di 20-40 um su 0.1 mm, non
  lineare. => la variabilita' vista sulla linea (passaggi B/C, deriva a linea ferma) e' della MISURA, non della linea.
- Ricalcolo offline di gEdgesLocal: coincide col firmware (scarto mediano 0.04 um). Dividere per il riferimento in memoria
  prima dei bordi NON migliora (escursione 50 um contro 47).
- Non e' la fase sub-pixel (nessuno schema per fase dei bordi).
- FATTO: dove legge basso (+0.26: 1.528) i bordi dell'ombra sono SFUMATI (sinistro scende su ~6 px: 1606 1435 1355 1086 876
  616 391 300 mV; destro 170 340 505 748 1145); dove legge ~giusto (+0.365: 1.563; +0.964: 1.576) i bordi sono NETTI
  (1542 1198 517 / 122 390 1231). La soglia 40% su un bordo sfumato sottostima.
- IPOTESI (da verificare): sporco sul vetro del chip intorno ai px 44-57 (a vuoto stamattina cali fissi ai px 28-29, 44, 51,
  88, assenti nel riferimento -> arrivati dopo l'ultimo gauge_ref). Alternativa: la spina spostata di lato sale sul fondo
  tondo R1.5 e cambia altezza. Prossimo: pulire il vetro del chip, gauge_ref nuovo a sportello chiuso, rifare la prova.

**PULIZIA DEL CHIP + gauge_ref nuovo (5/12)** — Stefano ha pulito il vetro del chip. A vuoto, contro il vecchio riferimento:
sd 10.2% (prima 15%), spariti i cali ai px 44 e 51. `gauge_ref`: 97 us, picco 2090, minimo 1211 (58%); dopo, gola vuota
flat **1.2%**. Spina 1.57 tolta e rimessa 7 volte a caso, sportello aperto (`spina_inserimenti/`):
| centro | e40 |
| -0.180 | 1.5607 | -0.078 | 1.5752 | +0.079 | 1.5606 | +0.236 | 1.5675 | +0.273 | 1.5633 | +0.287 | 1.5663 | +0.316 | 1.5602 |
- FATTO: escursione fra posizioni **15 um** (dev.std 5.4), prima 47-72 um; nella zona +0.24...+0.32 ora 1.560-1.568, prima
  1.528-1.549. => lo SPORCO SUL VETRO DEL CHIP era la causa principale della dipendenza dalla posizione.
- FATTO (offline, `bordi_normalizzati.py`): bordi 40% sul segnale DIVISO per il riferimento fresco -> escursione **8.7 um**,
  dev.std **3.1 um** (prima della pulizia, col riferimento vecchio, non aiutava).
- Proposte: (1) pulizia del chip + gauge_ref come operazione regolare; (2) firmware: gEdgesLocal sul segnale normalizzato
  col riferimento; (3) poi due passaggi della stessa linea, confronto cm per cm.

**Master 1.0.9-alpha (5/12, compilato 84%, DA CARICARE)**: bordi al 40% sul segnale diviso per il riferimento (dettagli in
FIRMWARE.md). Dopo il caricamento: gola vuota a sportello chiuso -> gauge_ref; poi due passaggi della stessa linea (2 m),
confronto cm per cm; ogni tanto pulizia del vetro del chip + gauge_ref.

**1.0.9 caricata (5/12)**: fw 1.0.9-alpha, method edge (normalizzato). Prima del gauge_ref la gola vuota era al 7.5% dal
riferimento di un'ora prima (riavvio/sportello); dopo il gauge_ref nuovo (97 us, picco 2068, minimo 1186 = 57%) **0.8%**.
**Sportello aperto/chiuso a gola vuota** (dopo il riferimento fresco): flat 0.8 -> **1.8 -> 2.45 -> 3.5%** dopo 1, 2, 3 aperture
(CUMULATIVO, k ~0.95). Profilo dopo 3 aperture, medie di 8 px: 973 993 996 1001 1013 998 998 989 993 1000 1016 1007 1011 1005
1007 **741** (px 122-125) -> centro del chip entro +/-2-3%, il grosso all'estremo.
- FATTO: ogni apertura dello sportello sposta qualcosa nel percorso ottico, sempre un po' di piu' (come il 4/12). Causa
  meccanica da cercare (laser nella sede, carrello L2, castello).
- Procedura proposta: gauge_ref a gola vuota e sportello chiuso, poi una sola apertura per caricare la linea (~1%).
  Prova: due scan continui degli stessi 2 m, logger acceso (e40 normalizzato dal firmware + grezzo ricalcolato offline).

**DUE SCAN CONTINUI, master 1.0.9 (5/12)** — gauge_ref a gola vuota e sportello chiuso (flat 0.26%), una sola apertura per
caricare la linea, zero sulla ruota; scan A e B dall'app, 427 cm ciascuno, linea riportata a mano al segno fra i due, senza
rifare il riferimento (`continuo_A/`, `continuo_B/`, `strumenti/continuo_confronto.py`). Allineamento B[c] = A[c+1].
| metodo | diff. media B-A | dev.std diff. per cm | per singolo scan | medie 5 cm | medie 10 cm | corr profili | rumore cm-cm |
| FW 1.0.9 (normalizzato, tutti i frame) | +0.4 um | **13.4 um** | ~9.5 | 7.7 | **5.6** | 0.994 | 7.9 / 7.6 |
| NORM offline (letture /gauge) | +1.7 | 15.2 | ~10.8 | 8.6 | 6.0 | 0.992 | 9.2 |
| RAW offline (metodo 1.0.6-1.0.8) | +1.0 | 14.3 | ~10.1 | 8.2 | 5.7 | 0.993 | 8.7 |
Riferimento 4/12 (scan 7/8, master 1.0.7): livello -7.6 um, dev.std differenza 15 um.
- FATTO: lo scan CONTINUO ripete entro ~13 um per cm (~9.5 um per singolo scan) e ~5.6 um su medie di 10 cm, stesso livello
  (+0.4 um). Lo stop and go dava 25 um: la mediana dentro il cm media la variabilita' dell'appoggio.
- FATTO: nello scan continuo, a chip pulito e riferimento fresco, normalizzato e grezzo si equivalgono (differenze dentro il
  rumore). La 1.0.9 si tiene (aiuta con sporco fisso, prova della spina).
- Rispetto al 4/12: 15 -> 13.4 um, livello -7.6 -> +0.4 um.
- Il "rumore" del profilo e' ~8 um cm-cm: in parte linea vera (corr 0.994), ~9-10 um di misura per scan. Leve per scendere:
  piu' misure per cm (scan piu' lento / piu' frame), meccanica della guida; pulizia del chip + gauge_ref come routine.

**Scan C col metodo vecchio (5/12)** — `gauge_method edgeraw` (bordi sul segnale grezzo, metodo 1.0.6-1.0.8), stesso
riferimento, stessa linea; `continuo_C_edgeraw/` (logger partito a scan gia' avviato, cm 20-372). Lo zero di C era spostato
di ~55-59 cm (reset arrivato con la linea gia' avanti) -> allineamento largo (`strumenti/allinea.py`):
| coppia | spostamento | diff. media | dev.std diff per cm | corr |
| A-B (edge, edge) | +1 | +0.5 um | 13.5 um | 0.994 |
| A-C (edge, edgeraw) | +54 | -0.2 um | 14.7 um | 0.991 |
| B-C (edge, edgeraw) | +59 | +6 um | 13.6 um | 0.993 |
Luce uguale nei tre scan (flat ~11.6%, stesso riferimento, centro +0.21...+0.23).
- FATTO: il metodo vecchio ripete come il nuovo. Il miglioramento visto sul grafico viene dalla PULIZIA DEL CHIP + riferimento
  fresco, non dalla 1.0.9 (che si tiene: non peggiora, aiuta con sporco fisso). Rimesso `gauge_method edge`.
- Nota: nell'app il reset del master e' "Reset All" (ex "Clear Chart", rinominato 9/12; Clear Scan pulisce solo l'app).
- Stefano: lo scan C (metodo vecchio) sembra un po' piu' rumoroso. Verifica sugli STESSI cm di linea (`strumenti/rumore_comune.py`):
  salto mediano 6 um (edge, A/B) contro 7 um (edgeraw, C); salti > 20 um 17-28 contro **34-35**; rumore cm-cm 7.4-7.9 contro
  8.1-10.8 um. => CORREZIONE: la ripetibilita' fra passaggi viene dalla pulizia (metodi equivalenti), ma la scorrevolezza
  cm-cm la migliora anche la 1.0.9 (circa meta' dei salti > 20 um). Un solo scan per metodo: la differenza nei salti e'
  netta, quella del rumore medio piccola.

**Avviso sensore sporco (5/12, master 1.0.10-alpha + app)** — Soglie dai dati di `prove_2026-12-05/`
(`strumenti/sporco.py` sul profilo normalizzato a vuoto, `strumenti/sporco_grezzo.py` sul riferimento grezzo), su TUTTI i
pixel 2..125 (Stefano: lo sporco puo' cadere ovunque; agli estremi del chip i vicini solo dal lato interno):
| caso | indice calo stretto |
| normalizzato a vuoto, chip sporco (rumore1) | 54-70% |
| normalizzato, dopo aperture dello sportello | ~13% |
| normalizzato, riferimento vecchio | ~31% |
| riferimento grezzo, chip pulito | 17-41% (grana del fascio) |
| riferimento grezzo, chip sporco | 56-74% |
- Scelte: normalizzato on 25% / off 15%, persistenza 50 letture; riferimento grezzo 50%. Il caso "riferimento vecchio" (31%)
  fa scattare "Light changed": voluto, il rimedio (gauge_ref) e' lo stesso.
- Riferimento attuale (prima del caricamento): calo massimo 36.5% al px 65 -> sotto soglia, atteso "OK".
- App: card **Sensor** (OK / ⚠ Clean the sensor / ⚠ Light changed), tooltip col pixel, riga nel log. MANUALE aggiornato.
- DA FARE: caricare 1.0.10 dall'IDE (Erase All Flash = Disabled), poi gauge_ref a gola vuota e sportello chiuso, controllare
  /gauge (`dirt`, `refDirt`) e la card.
- Primo avvio 1.0.10 (5/12 sera, gola vuota, riferimento delle scansioni continue): **dirty = true, calo 56.6% al px 2**
  (`vuoto_1010_primo_avvio.json`). Profilo normalizzato px 0-3 = 441/331/427/676 (su 1000), px 9 = 638; il riferimento in
  quei pixel era regolare. Rifatto l'indice sui file di oggi (sporco.py, con gli estremi): vuoto dopo 3 aperture 13% (px 2
  normale) -> continuo_A 59% px 2, continuo_B 69% px 2, continuo_C 55% px 2 + 34% px 9. FATTO: il calo all'estremo del chip
  e' comparso fra la prova delle aperture e il primo scan continuo (caricamento della linea) e c'era gia' durante gli scan
  buoni. Non tocca la misura (ombra al centro, px ~50-75). Le soglie erano state tarate senza gli estremi: questo e' il
  primo caso visto agli estremi. Causa (sporco o luce spostata all'estremo) NON verificata.
- Dopo pulizia di Stefano + gauge_ref (gola vuota, sportello chiuso): **refDirty = true, 58.5% al px 2** -> card "Clean the
  sensor" (primo intervento reale dell'avviso sul riferimento). Riferimento grezzo px 0-3 = 467/364/552/930 mV contro
  ~1250-1400 dal px 6; il px 9 e' tornato normale (1327: il calo al px 9 era sporco, tolto). Flat 0.8%, dirty false.
  FATTO: l'estremo px 0-2 resta poco illuminato dopo la pulizia. Causa (sporco rimasto proprio sul bordo o luce
  che non arriva all'estremo) NON verificata.
- Seconda pulizia + gauge_ref: refDirty 70.5% al px 2. Riferimento grezzo px 0-5 = 583/357/372/407/665/1022 mV (prima
  467/364/552/930/1162/1100): il calo si e' ALLARGATO (px 1-4) invece di sparire. FATTO: la forma cambia a ogni pulizia ->
  e' qualcosa che la pulizia sposta (sporco/alone spostato verso il bordo), non un ostacolo fisso nel percorso ottico
  (deduzione, non verificata a vista). Lato opposto (px 112-127) regolare. Flat 0.18%, dirty false.
- Terza pulizia (dal centro verso l'esterno) + gauge_ref: refDirt 71.1% px 2, px 0-5 = 472/324/367/407/751/1056 mV, quasi
  uguale alla seconda (583/357/372/407/665/1022). FATTO: questa pulizia non ha cambiato l'estremo. Il riferimento di
  stamattina dopo la prima pulizia aveva px 0-3 regolari (~1110-1230 mV) -> qualcosa e' cambiato all'estremo fra quel
  riferimento e il primo scan continuo (caricamento linea). Non sappiamo se e' sul vetro (dove il bastoncino non arriva)
  o sopra il chip (residuo di linea/coating sulla fessura, guida). Prossimo: ispezione a vista con torcia dell'estremo del
  chip e di cosa gli sta sopra.
- Stefano: "inutile dare un warning se non inficia la qualita' della misura". -> **master 1.0.11-alpha**: il controllo guarda
  solo px 32..110. Dove cadono i bordi (xl/xr dei file di oggi, percentili 0.5-99.5): continuo A/B/C xl 42.7-57.2, xr
  75.6-92.5; spina laterale 42.9-91.3; pressione 48.9-98.3 (estremi isolati a px 14-22 = poche letture anomale; la spina
  messa a mano arriva a px 10, non e' una scansione). Sul riferimento attuale: zona 36% px 64 -> OK. Lo sporco del
  mattino (px 44, 51, 88) resta in zona. FIRMWARE_DATE 2026-10-10 -> 2026-12-05. Compila 84%, DA CARICARE.
- Estremo px 0-4 scuro: resta da capire cosa sia (ispezione a vista), ma non e' urgente.
- 1.0.11 caricata (Stefano): fw 1.0.11-alpha, dirty false (5.5% px 83), card OK. Ma refDirt 0 / px -1: il controllo del
  riferimento girava solo a gauge_ref, non sul riferimento ricaricato all'accensione -> **1.0.12-alpha** lo fa anche al boot.
  Compila 84%, DA CARICARE. Nota: flat a vuoto 2.06% dopo il riavvio contro 0.17% subito dopo il gauge_ref (sportello
  toccato? non verificato).
- Flat 2.1% dopo il riavvio (sportello NON toccato, Stefano): profilo normalizzato medio 997/1003/1003 (px 10-40 / 50-80 /
  90-120), stabile su 6 letture in 1 minuto; e' scarto pixel-pixel di +/-1-2%, nessuna deformazione larga. Lo 0.17% era la
  lettura subito dopo il gauge_ref. Nessun problema. Zona bordi: calo max 6% px 83.
- **1.0.12-alpha caricata e verificata** (5/12 sera): al boot refDirt 35.9% px 64 (= atteso 36% px 64, sotto 50%),
  refDirty false; a vuoto dirt 2.5%, dirty false; card Sensor OK. Avviso sensore sporco: FATTO.

**Scan D, linea diversa e lunga (5/12 sera, master 1.0.12, `continuo_D_1012/`)** — Stefano: "a 1.50 poco rumore, a 0.90
sale tantissimo". Dati (rumore cm-cm = dev.std seconda differenza / sqrt6, su blocchi di 100 cm):
| diametro | rumore cm-cm | salti > 50 um ogni 100 cm |
| ~1.5 mm | 5.5-8 um | 0 |
| ~1.06 mm | 9-10 um | 3-4 |
| ~0.90 mm | 15-21 um | 8-21 |
- FATTO: il riferimento ha un calo stretto ai px 62-64 (rif-buio 1387/1082/1041 mV contro ~1600 intorno, -35%; c'era gia'
  dopo ogni pulizia di oggi: 36.5% px 65, 35.9% px 64), sotto la soglia del 50% -> nessun avviso.
- FATTO: nel tratto 0.9 mm il bordo SINISTRO cade sul calo (xl mediana 61.9 px, xr 76.3); i salti di xl sono maggiori di
  quelli di xr (p90 75 contro 50 um), e le variazioni di e40 sono correlate a quelle del centro (-0.43; a 1.5 mm 0.01),
  segno che e' un bordo solo a saltare. A 1.5 mm i bordi stanno a px 56.7 e 79.9, fuori dal calo.
- IPOTESI (da verificare): il calo ai px 62-64 peggiora la misura del bordo che ci cade sopra. Che cosa sia (sporco non
  tolto dalle pulizie, difetto del chip o del fascio) non e' noto. Che la linea sottile vibri di piu' non e' escluso.
- Stefano: escludere a priori che sia la linea irregolare (la linea e' regolare). Restano: il calo ai px 62-64 sotto il
  bordo, oppure vibrazione della linea sottile. Prova proposta: tratto da 0.9 mm fermo, in posizione normale e spostato di
  lato nella gola.
- **Prova a linea ferma nel tratto 0.9 mm** (cm ~2130, 2 minuti, 352 letture, `continuo_D_1012/` dopo lo STOP): bordo
  sinistro xl 63.8-63.9 px (SUL calo px 62-64), destro xr 77.4 px (fuori).
  | finestra 10 s | sd xl | sd xr |
  | tutte (13 finestre) | 1.0-4.9 um | 0.1-0.7 um (0.1-0.2 dopo 20 s) |
  e40 sd 3.2 um, salto mediano 0.7 um, max 24.8 um. Assestamento nei primi 60 s: xr +0.05 px, xl +0.13 px -> e40
  0.8656 -> 0.8605 (-5 um).
- FATTO: a linea FERMA, nello stesso istante, il bordo sul calo e' 10-30 volte piu' rumoroso dell'altro, e allo stesso
  piccolo spostamento della linea risponde quasi il triplo. La vibrazione non serve a spiegarlo: il rumore del tratto
  sottile viene dalla lettura del bordo sopra il calo dei px 62-64.
- Il calo e' sotto la soglia dell'avviso (35.9% < 50%) ma rovina la misura: la soglia del riferimento va rivista nella
  zona dei bordi. Il calo e' rimasto dopo 3 pulizie: natura non nota (sporco non raggiunto, difetto del chip/finestra,
  fascio).
- Dopo la ripartenza (5/12 ~23:12): dati regolari fino a cm 3479, poi il master rallenta. Via WebSocket un messaggio ogni
  ~40 s, con `motor OFFLINE` e `cm` a salti (3479 -> 3500 -> 3606, n 32); /gauge in timeout o risposte in 6-8 s.
  Ping OK. Registratore fermato: /gauge resta lento (6-8 s), quindi il carico del registratore non basta a spiegarlo.
  Quadro come il guasto UART master-slave di ottobre (vedi memoria project_uart_fault). Causa NON verificata.
- Riavvio master+slave: master risponde (0.1 s), slave in STOP, PPC 30.18 e ref/buio salvati presenti. La linea era finita
  (uscita dalla gola, sportello non aperto). A vuoto: flat 11.2% (prima 2%), profilo inclinato (norm medio 1002/1028/968),
  e **calo nuovo al px 43**: grezzo 1153 mV contro 1507 del riferimento (-23%), un solo pixel; piccolo anche al px 38 (905).
  dirt 24.7% px 43, appena sotto la soglia 25% (`vuoto_dopo_scanD_fine_linea.json`). FATTO: il punto al px 43 e' comparso
  durante lo scan D (al passaggio della linea / della coda). Natura non verificata (probabile granello sul vetro).
- **Quarta pulizia (al centro) + gauge_ref**: prima del ref, col vecchio riferimento, norm px 62/63/64 = 1059/1390/1587 (il
  punto prima scuro ora e' PIU' chiaro del vecchio riferimento) e px 43 = 1018 (tornato). Nuovo riferimento: px 62-64 =
  1489/1526/1675 mV, px 43 = 1555, nessun calo; calo stretto max 19.9% al px 107; flat 0.19%. FATTO: il calo ai px 62-64
  che rovinava il bordo era SPORCO, tolto da questa pulizia (le tre di prima non l'avevano raggiunto). `ref_dopo_pulizia4.json`.
- Soglia del riferimento: un calo del 36% in zona ha rovinato la misura, il riferimento pulito di ora e' 20% -> proposta
  G_DIRT_REF 0.50 -> 0.30: DECISO (Stefano), master 1.0.13-alpha.

**Scan E, chip pulito (5/12 notte, master 1.0.12, riferimento dopo la 4a pulizia, `continuo_E_pulito/`)** — linea nuova con
la stessa running line dello scan D (tratto sottile ~0.98 mm invece di ~0.90). Bordi nel tratto sottile: xl 60.8, xr 76.3 px
(il sinistro accanto ai px 62-64, ora puliti). Rumore cm-cm per blocchi di 200 cm:
| | 1.5 mm | ~1.1 mm | tratto sottile | salti > 50 um nel tratto sottile |
| scan D (calo ai px 62-64) | 5.6-7.4 um | 9-10 | 13-20 (0.90 mm) | 13-35 ogni 200 cm |
| scan E (pulito) | 4.8-6.8 | 5.0-5.1 | 5.2-11 (0.98 mm), tipico 6-7 | 0 |
- FATTO: col chip pulito il tratto sottile e' rumoroso come quello da 1.5 mm, nessun salto > 50 um in 3.7 m. Il rumore alto
  dello scan D veniva dallo sporco ai px 62-64 sotto il bordo. (Diametro sottile non identico: 0.98 contro 0.90.)
- Nota: i messaggi `motor OFFLINE` alternati a `SCAN` ci sono in TUTTI gli scan di oggi (A 56, B 62, C 46, D 559, E 382):
  non sono legati al blocco dello scan D. Da capire a parte.
- DECISIONE da prendere: soglia del riferimento G_DIRT_REF 0.50 -> 0.30 (36% ha rovinato la misura, pulito = 20%).
- Stefano: si' alla soglia 30% -> **master 1.0.13-alpha** (G_DIRT_REF 0.30, FIRMWARE_DATE 2026-12-06). Compila 84%, DA CARICARE.
- 1.0.13 caricata (6/12 notte). Card "Light changed": dirty true, **calo nuovo al px 61**, grezzo 1194 mV contro 1660 del
  riferimento (-28%), un pixel solo; dirt 29.3%; flat 5.7%. refDirt 19.9% px 107 (riferimento OK).
  `vuoto_dopo_scanE.json`. FATTO: comparso dopo il gauge_ref della 4a pulizia, quindi durante lo scan E (nel log non ci
  sono letture a vuoto per datarlo meglio). E' il secondo granello in due scan (px 43 dopo lo scan D, px 61 dopo lo scan E),
  entrambi nella zona dei bordi. IPOTESI (da verificare): la linea che passa lascia residui sul vetro del chip. L'avviso ha
  funzionato come previsto.
- Quinta pulizia (6/12): prima del ref il px 61 era gia' tornato (norm 983, dirt 7.4% px 88). Nuovo gauge_ref: px 61 =
  1657 mV, calo max 18.9% px 107, flat 0.34%, card OK. `ref_dopo_pulizia5.json`. Granello tolto. Da capire se torna a
  ogni scan (vedi ipotesi residui della linea).
- Stefano (6/12): i granelli possono essere polvere che la linea porta con se'. Coerente coi dati (px 43 dopo lo scan D,
  px 61 dopo lo scan E, sempre a linea passata), non verificato. Idea da valutare: pulitore in feltro all'ingresso, prima
  dell'encoder, perche' la polvere si fermi prima del sensore. Verifica: card a fine scan, prima di aprire lo sportello, con e
  senza linea passata nel feltro.
- Stefano: feltro nella gola a sinistra (guardando dal fronte) = gola d'INGRESSO, lato ruota, sotto la piastrina girevole
  (vedi 03/11 terminologia). E' prima della ruota encoder e del laser: posto giusto. Luce della gola sotto la piastrina
  chiusa 3.6 x 4.6 mm (dalle note del 31/10, non rimisurata): con feltro da ~1 mm sul fondo resta spazio per linee fino a
  ~2 mm. Attenzione: il fondo sale verso la ruota; un feltro spesso alza la linea all'ingresso sulla ruota (effetto non
  verificato) e l'attrito aumenta la tensione sulla ruota (scorrimento linea-ruota gia' +/-0.1%).
- 6/12, card di nuovo "Light changed". /gauge: linea FERMA in gola (e40 0.9545, xl 64.8, xr 79.8 px), dirty true,
  dirt 26.4% al **px 80**, refDirt 18.9% px 107 (riferimento OK). FATTO: col firmware il dirt si aggiorna solo a gola
  vuota (nessuna ombra sotto 0.3), quindi il 26.4% e' l'ultimo valore a vuoto, poco sopra la soglia 25%; non si puo'
  ricontrollare finche' c'e' la linea. IPOTESI (non verificata): falso allarme durante il caricamento della linea (linea
  di lato o fuori fuoco: calo stretto meno profondo di 0.3 = "gola vuota" per il firmware, per > 50 letture), oppure terzo
  granello (px 43, 61, ora 80). Verifica: a gola vuota e sportello chiuso, se il dirt scende sotto il 15% l'avviso
  rientra da solo dopo 50 letture (= transitorio); se resta il calo al px 80 = granello.
- Riacceso (gola vuota -> card OK, poi coda caricata): /gauge n 790, linea in gola (e40 0.943), dirty false. L'ultimo
  dirt "a vuoto" e' 28.3% al px 70, cioe' sotto l'ombra della linea, rimasto sotto le 50 letture: e' la lettura del
  caricamento, che il firmware conta come gola vuota. Coerente con l'ipotesi del transitorio di caricamento per il px 80.
  Procedura: accendere a gola vuota, card OK, poi caricare; il controllo che conta e' a gola vuota a fine scan.

**6/12 sera — Bellaria Special Opt.2 0.50ips #7/#8: "dove e' piu' spessa affonda meno"** (Stefano: in realta' non e'
cosi'). File: compound 0.9963 (acqua 0.9982), core Polyester 12 lb 0.60 mm, densita' 1.026 STIMATA (nessun dato del
fornitore per il 12 lb). Modello core + coating, ricalcolato a mano (#8): rho_eff 1.0010 nel corpo da 1.50 mm, 1.0109 nella
running line da 0.85 mm -> 0.158 in/s nel corpo, 0.245 in/s nella running line, punta 0.238. FATTO: col modello, se il
core e' piu' denso del compound le parti sottili (piu' core in proporzione) sono piu' dense; col compound quasi uguale
all'acqua l'effetto della densita' prevale su quello del diametro. Il risultato discende dagli ingressi: compound 0.996
(ricavato dalla conversione a massa costante, non misurato) e core 12 lb stimato. Nota: velocita' 0.16-0.25 contro il
"0.50ips" del nome. Se la linea vera affonda piu' veloce dove e' spessa, il compound vero e' >= densita' del core
(rho_eff quasi costante, linea quasi omogenea: a 1.03 omogeneo 0.45 in/s a 0.85 mm, 0.74 a 1.5 mm). Niente modificato.
- Stefano: nel tratto piu' grosso la linea vera va a ~0.5 in/s. Origine del compound 0.9963 (backup
  `backup_prima_del_compound_2026-11-19.zip`): il file originale era omogeneo 1.0249, core 17 lb 0.72 mm, stessa geometria
  del #8, 31.96 g. FATTO: 0.9963 e' il compound che conserva 31.96 g col core 17 lb (1.06); la running line (21 m da 0.85
  mm) e' per il 72% core, quindi conservare la massa dell'intera linea abbassa il compound. Poi il core e' passato al 12 lb
  (0.60 mm, 1.026 stimato) col compound invariato: massa 31.37 g (-1.8%). Col core 12 lb, compound che da' 0.50 in/s al
  corpo da 1.50 mm = **1.0128**: punta 0.36, running line 0.34 in/s, massa 31.72 g. Sensibilita' al core (stesso 0.50 al
  corpo): core 0.90 -> running line galleggia; 1.10 -> 0.61; 1.20 -> 0.88. Il core vero della linea (12 o 17 lb) va
  confermato.
- Stefano (7/12): asole, core non tagliabile; nella prova in acqua del #8 la running line era PIU' LENTA del corpo.
  Col corpo a 0.5 in/s: core 12 lb -> running line 0.34, core 17 lb -> 0.54 (piu' veloce del corpo) => coerente col
  12 lb (dato qualitativo, densita' del 12 lb sempre stimata). Nota: il file usa acqua a 13 C, non 20 (i conti sopra a
  20 C). Creato `Bellaria Special Opt.2 0.50ips #8 - compound da prova in acqua.flp` (originale intatto): compound
  **1.0158**, stessa geometria, `flyline report`: corpo 0.500, punta 0.338, running line 0.326 in/s, massa 490.4 gr
  (originale 493.2 gr col core 17 lb).

**8/12 — card di nuovo "Light changed" (master 1.0.13-alpha, 192.168.1.239)** — /gauge n 1833-2083: linea IN GOLA e in
movimento (e40 1.14-1.22, xl 58.4-62.6, xr 77.0-80.4 px), dirty true, **dirt 64.8% al px 63**, refDirt 18.9% px 107
(riferimento OK). Il dirt resta fermo a 64.8/63 in tutte le letture: col firmware si aggiorna solo quando nessun pixel scende
sotto G_SHADOW_MIN 0.3 (= "nessun cavo"), quindi e' un valore preso PRIMA che l'ombra fosse piena.
- FATTO: terzo caso su tre in cui il pixel dell'avviso cade dove sta la linea: 6/12 px 80 (xr 79.8), 6/12 px 70 (sotto
  l'ombra), oggi px 63 (bordo sinistro, xl 58-63). Un calo del 65% al px 63 vuol dire norm ~0.35: sopra 0.3, quindi per il
  firmware "gola vuota", ma e' gia' l'ombra di una linea non ancora a fuoco/di lato.
- IPOTESI (forte, non verificata a gola vuota oggi): falso allarme del caricamento, non granello. Verifica: togliere la linea,
  sportello chiuso, ~5 s (50 letture): se dirt < 15% la card torna OK da sola.
- Proposta firmware (da decidere): contare come gola vuota solo se il minimo normalizzato e' > ~0.7 (un granello vero da' un
  calo stretto del 25-70% su 1-3 px, un'ombra di linea scende molto di piu' su 10+ px), oppure azzerare gDirtRun quando c'e'
  ombra, cosi' le letture del caricamento non si sommano.
- Sesta pulizia, gola vuota (8/12, prima del gauge_ref; `scheda_sensore/prove_2026-12-08/vuoto_dopo_pulizia6.json`): px 63
  normale (norm 1007, grezzo 1785 contro 1777 del riferimento). Card ancora "Light changed": dirt 30.6% al **px 96-97**
  (grezzo 1552/1376 contro 2130/1828 mV), flat 17.1% (0.34% subito dopo il gauge_ref del 6/12), scarto pixel-pixel
  +/-10-15% su tutto il chip. FATTO: dopo la pulizia la luce non e' piu' quella del riferimento. Non si puo' dire se il px 63
  fosse caricamento o granello: in mezzo c'e' stata la pulizia. Rimedio da procedura: gauge_ref a gola vuota, sportello chiuso.
- gauge_ref dopo la sesta pulizia (8/12, da /diag; `ref_dopo_pulizia6.json`): esposizione 97 us, picco 2038 mV, flat 0.27%,
  dirt 0.4%, dirty false -> **card OK**. Ma refDirt **27.2% al px 97** (grezzo px 95-98 = 1554/1369/1599/1974 mV), sotto la
  soglia 30% e piu' alto dei riferimenti puliti del 5-6/12 (19-20% al px 107). FATTO: il calo ai px 96-97 visto a gola vuota
  e' entrato nel riferimento, quindi e' fisso (probabile granello), non un cambio di luce. Coi bordi visti finora (xr 75-92 px,
  fino a 98 solo con la spina spostata) non tocca le linee centrate fino a ~1.5 mm; lo scan D ha mostrato che un calo del 36%
  sotto un bordo rovina la misura. Da pulire alla prossima occasione (punto al px 97, lato destro del chip).
- Stefano (8/12, durante uno scan): proteggere il sensore / rendere lo sporco meno frequente. Dati: granelli nuovi dopo lo
  scan D (px 43), E (px 61), e ora px 96-97; il chip guarda in ALTO, 8.8 mm sotto la linea, niente in mezzo (quote del 5/12):
  quello che cade dalla linea finisce sul vetro. Opzioni proposte, in ordine:
  1) feltro nella gola d'ingresso (gia' proposto il 6/12): toglie la polvere prima del sensore. Prova: card a gola vuota a
     fine scan, PRIMA di aprire lo sportello, con e senza feltro.
  2) vetrino sopra il chip, estraibile: NON elimina il problema (col fascio collimato un granello sul vetrino fa ombra come
     sul chip), lo rende solo piu' facile da pulire; con un laser un vetrino piano puo' dare frange (antiriflesso, leggermente
     inclinato). Da valutare dopo la 1.
  3) chip che guarda in basso (laser sotto): la polvere non ci si posa, ma e' una riprogettazione di mensola/slitta/laser.
  Procedura intanto: a fine scan, gola vuota e sportello chiuso, guardare la card prima di aprire (data il granello allo scan).
- Stefano (8/12): con luce UV visti **granelli di polvere microscopici sul vetro del chip**. FATTO (a vista): polvere sul
  sensore. Domanda: un flusso d'aria aiuta? Proposta:
  a) per PULIRE: pompetta a pera (quella per sensori fotografici) prima del bastoncino; il bastoncino ha gia' spostato lo
     sporco invece di toglierlo (5/12, calo allargato ai px 1-4). Bomboletta d'aria solo dritta (getto di propellente liquido).
  b) per PREVENIRE: velo d'aria radente sul vetro (ventolina piccola, ugello a 1-2 mm dal chip, aria filtrata). Rischi: fa
     vibrare la linea (8.8 mm sopra) -> piu' rumore, gia' visto quanto conta il bordo nel tratto sottile; una ventola senza
     filtro porta polvere. Prova: linea ferma, aria accesa/spenta, sd di xl/xr come nella prova del 5/12.
  IPOTESI (non verificata): la linea in PVC si carica strofinando (ruota, guide) e attira polvere; l'aria da sola stacca male
  i granelli carichi, aiuta uno ionizzatore. Prima resta il feltro all'ingresso (meno invasivo).

**8/12 — dati a rilento (stesso quadro del 5/12), master 1.0.13-alpha 192.168.1.239**
- Misure: ping 5-115 ms, 0 persi. HTTP: /gauge 10 s (timeout), anche una pagina INESISTENTE (/status, 404) risponde in 8-10 s
  -> e' il loop() del master a girare lento, non la rete. Poi /gauge 20.6 s; un handshake WebSocket non e' arrivato in 60 s.
- WebSocket ascoltato 75 s (motore fermo): i messaggi arrivano A COPPIE ogni ~10.0 s (motor OFFLINE/STOP alternati + speed).
  Lo speed viene trasmesso a ogni passata del loop se e' passato 1 s -> il loop fa UNA passata ogni ~10 s.
- FATTO (codice): libreria WebSockets 2.7.2, `WebSockets::write` aspetta fino a WEBSOCKETS_TCP_TIMEOUT = 5000 ms se il client
  non riceve, poi rinuncia SENZA disconnetterlo. Nel firmware nessun `enableHeartbeat`. 2 broadcast per passata x 5 s = 10 s.
- FATTO: `motor OFFLINE` e' una CONSEGUENZA: lo slave viene letto una volta ogni 10 s, MOTOR_STALE_MS e' 4 s -> OFFLINE.
  Non serve la UART per spiegarlo (vale anche per i `motor OFFLINE` di tutti gli scan del 5/12).
- IPOTESI (forte, da verificare): un client WebSocket "fantasma" (connessione morta che il master crede viva: app che si e'
  riconnessa dopo un buco del WiFi, telefono/tablet in standby) blocca ogni broadcast per 5 s. Su questo PC: app RazorGauge
  (1 WS, risponde) + Chrome sulla pagina /diag (porta 80). Il fantasma non si vede da qui.
- Correzione proposta (1.0.14): `webSocket.enableHeartbeat(...)` per staccare i client che non rispondono al ping; in /gauge
  numero di client WS, heap libero, durata massima del loop, per vedere il problema invece di dedurlo.
- Stefano: si' -> **master 1.0.14-alpha** (FIRMWARE_DATE 2026-12-08): `webSocket.enableHeartbeat(5000, 3000, 2)`, conteggio
  delle disconnessioni, e in /gauge `wsClients`, `wsDrops`, `heap`, `heapMin`, `loopMax`, `loopMaxAll`, `uptime`. Compila 84%,
  DA CARICARE (IDE, Erase All Flash = Disabled: ref/buio/PPC restano). Verifica dopo il caricamento: loopMax < ~100 ms, speed
  ogni 1 s sul WebSocket, wsClients = client veri (app + eventuale /diag non conta: e' HTTP). Se torna lento: wsDrops sale
  (heartbeat al lavoro) o no (la causa e' un'altra), heap/heapMin dicono se manca memoria.
- **1.0.14 caricata** (8/12): uptime 49-83 s, loopMax 4-9 ms (loopMaxAll 1002 = avvio), wsClients 1, wsDrops 0, heap 201 kB
  (min 196 kB). Loop normale. Card "Light changed": dirt 39.6% al px 101, flat 19.3%, peak 2400 mV (rif 2038), luce totale
  0.98 del riferimento (`vuoto_1014_dopo_caricamento.json`).
- FATTO: la grana fine della luce (scarto da mediana mobile +/-6 px, px 10-117) e' STABILE fra letture (corr 1.00 su 4 letture
  in 35 s, quindi non e' rumore) ma NON somiglia al riferimento di oggi (corr -0.06; con spostamenti -6..+6 px max 0.36).
  Prima del ref la luce dopo la pulizia aveva corr 1.00 col ref nuovo e 0.5 col ref del 6/12. Non e' un granello (sarebbe un
  calo isolato, il resto uguale): e' cambiata la figura del fascio sul chip, dopo il gauge_ref. Il px 97 (granello del ref)
  ora e' PIU' chiaro del riferimento (norm 1555). Causa non nota: chiesto a Stefano cosa e' stato toccato dopo il ref
  (pulizia con aria? slitta? sportello?). Il caricamento del firmware non tocca l'acquisizione.

**8/12 — app: finestra Sensor, tolta la card Expected / Δ** (richiesta di Stefano). Scelte di Stefano: finestra separata
aperta dal clic sulla card Sensor; tutti i comandi di /diag, con conferma. `app/Views/SensorWindow.xaml(.cs)`: HTTP /gauge
ogni 0.7 s solo a finestra aperta (nessun carico in piu' sul WebSocket), comandi su /gauge/cmd; marcatori del pixel
peggiore a gola vuota e nel riferimento; card loop/heap/client della 1.0.14; Reference/Dark rifiutati con linea in gola
(ok true) o motore SCAN/GOTO; Save snapshot JSON. /diag resta nel firmware. MANUALE aggiornato. Pubblicata sul Desktop
8/12 21:57, NON ancora provata col master.
- **gauge_ref dalla finestra Sensor dell'app** (8/12 sera, master 1.0.14, `ref_da_app_1014.json`): esposizione 82 us (prima
  97), picco 2019 mV, flat 0.38%, dirt 0.8%, card OK. Il granello del px 97 non c'e' piu' (rif-buio 1745). /gauge in 22 ms,
  loopMax 9 ms, wsClients 1 (l'app), wsDrops 1 (un client staccato dall'heartbeat: la vecchia app chiusa, probabile),
  heapMin 183 kB.
- FATTO: refDirt **24.6% al px 66**, sotto la soglia 30%: rif-buio px 64-66 = 1022/1096/983 mV contro ~1300-1370 intorno,
  e minore ai px 71-72 (1106/1077, ~-18%). E' al centro della zona dei bordi: i bordi del tratto sottile (0.9-1.0 mm, xl
  60.8-63.9 negli scan D/E) ci cadono vicino. Nello scan D un calo del 36% ai px 62-64 aveva rovinato quel bordo; l'effetto
  di un 25% non e' misurato. Da pulire al centro prima di misurare tratti sottili.
- Finestra Sensor corretta (8/12): la prima card mostrava `cal` (area x calibrazione degli aghi, non usata dal 1.0.6) -> ora
  **e40**, e la media/dev.std a finestra aperta e' su e40. FATTO (codice): anche `gauge_stat` del firmware fa media e
  dev.std di `calA*diamEdge+calB` (fronti 50% con la calibrazione degli aghi), NON di e40 -> da correggere nel firmware;
  intanto avviso nel tooltip e nel MANUALE.

**Verifica fili sottili per misurare il core (8/12 sera, master 1.0.14, riferimento dall'app con calo 24.6% px 66)**
- Ago 0.85 da fermo (`ago085_1.json`, 30 s): e40 **0.8352**, dev.std 0.4 um (52 letture), bordi xl 60.8 / xr 74.0 px (fuori
  dai cali 64-66 e 71-72 del riferimento). Flat 14.5% (sportello aperto? non verificato). Scarto dal nominale -15 um; il
  4/12 lo stesso ago dava 0.828-0.862 su 3 inserimenti (media 0.841). Dentro l'escursione fra inserimenti gia' vista.
- Stefano: lo 0.85 dell'ago e' MISURATO col micrometro (risoluzione 0.01). Scarto laser - micrometro **-15 um (+/-5)** su
  un inserimento. Confronti: spina 1.57 1.5755 (+5.5) il 5/12; fly line 10 punti +4.7 medio (dev.std 20.7). Un solo
  inserimento: non basta a dire se a 0.85 c'e' uno scarto sistematico (il 4/12 fra inserimenti 34 um).
- **Core, primo inserimento** (fermo, `core_1.json`, 30 s): e40 **0.4253**, dev.std 0.5 um, bordi xl 60.7 / xr 67.4 px.
  FATTO: l'ombra NON e' piena: dentro l'ombra passa il 22-39% della luce (norm 0.22-0.39; ago 0.85: 0.09). Larghezza dal
  singolo frame a soglie diverse: 40% 0.399, 50% 0.424, 70% 0.475 mm; area equivalente opaca 0.451 mm. Valori del file:
  core 12 lb 0.60, 17 lb 0.72. IPOTESI (non verificate): core traslucido (fibre di poliestere trasparenti che deviano poco
  la luce del fascio parallelo) -> la misura ottica vede solo la parte che blocca la luce e legge meno del diametro
  "meccanico"; oppure treccia schiacciata (vista di taglio); oppure il core e' davvero ~0.45. Prove: ruotare il core
  (45/90 gradi) e confrontare col micrometro sullo stesso punto.
- **Core mosso, ruotato e tirato** (22:27:54-22:29:10, 243 letture, `core_registrazione/core_mosso.csv`: e40, bordi, centro,
  minimo normalizzato nell'ombra): e40 da 0.307 a 0.521, p5 0.370, mediana **0.440**, p95 0.500. Tratto fermo iniziale
  0.4426 (sd 1.3 um). Per blocchi di 3 s le mediane vanno da 0.365 a 0.502. Luce nel punto piu' scuro dell'ombra sempre
  16-24% (mai sotto 0.15; ago 0.85: 0.09) in tutte le posizioni. FATTO: nessuna posizione arriva a 0.60 (core 12 lb del file);
  il core lascia passare luce in ogni orientamento. Variazione 0.37-0.50 con la rotazione: compatibile con treccia ovale,
  ma la parte traslucida puo' contribuire (non separabile da questi dati). Attenzione: con centro ~0 il bordo destro cade
  ai px 64-66, sul calo del riferimento (24.6%). Manca il confronto col micrometro sullo stesso core.
- Stefano: **micrometro sul core = 0.45 mm**. Il laser (mediana 0.44, fermo 0.443) concorda: per questo core la traslucenza
  non sposta la misura in modo visibile. FATTO: il core misura 0.45, non 0.60. Il catalogo dell'app ha "Polyester 12 lb"
  STIMATO 0.60 mm / 0.29 g/m (densita' 1.03, nessun dato del fornitore). Con 0.45 mm e 0.29 g/m la densita' sarebbe 1.82
  (piu' del poliestere pieno, 1.38): non possono essere veri tutti e due. Da decidere con Stefano: e' il 12 lb? massa al
  metro (pesata o stimata a densita' 1.03 -> 0.164 g/m); poi catalogo e compound del Bellaria #8 da ricalcolare.
- Stefano: il core da 0.45 NON e' quello del Bellaria (il Bellaria ha un core piu' spesso). Catalogo invariato. Prossimo:
  core del Bellaria, micrometro poi laser (registrazione `core_registrazione/core_bellaria.csv`).
- **Core del Bellaria** (`core_registrazione/core_bellaria.csv`, registrazione interrotta da Stefano): primo tratto fermo
  22:39:29-22:39:41 e40 **0.570** (sd 2.0 um), bordi 53.8 / 62.9 px, luce nel punto piu' scuro 13.5% (core 0.45: 16-24%,
  ago: 9%). Rotazioni e micrometro non fatti / non ancora riportati.
- Core del Bellaria, dettaglio della registrazione: tratto fermo **22:39:20-22:40:35** (75 s) e40 **0.570** (0.564-0.578),
  centro -0.37 mm, nelle guide (confermato da Stefano). Alle 22:41:05 il core e' uscito dalle guide (centro -2.47 mm, ombra
  verso px 25, fuori zona): letture dopo non usate. Rotazioni e micrometro ancora da fare.
- Stefano: **core del Bellaria = 0.57 mm** (va bene il valore del laser). Nella cartella `Projects/Razorblade/Bellaria
  Special/` i .flp hanno core "Polyester 17 lb — 0.72 mm" (Opt.2 C 0.60ips, Opt.2 1.00ips, Opt.2 1.00ips_C, Opt.2 Floating,
  #7 0.50 ips) o generico senza diametro (Opt.4, Floating*). Il catalogo ha 12 lb stimato 0.60 / 0.29 g/m. Niente cambiato:
  da decidere a quale voce del catalogo corrisponde il core e quali file aggiornare.
- Stefano (8/12): ha chiesto al fornitore di identificare i core. IPOTESI di Stefano (non confermata): 12 lb = core da 0.45,
  17 lb = core da 0.57. FATTO: nel Bellaria il core misura 0.57. Conflitto: 17 lb del fornitore 0.72 mm / 0.43 g/m
  (densita' 1.06); con 0.57 mm e 0.43 g/m la densita' sarebbe 1.69 (> poliestere pieno 1.38). DECISIONE: **catalogo
  invariato finche' il fornitore non risponde** (diametri e pesi insieme); file del Bellaria non toccati.
- Stefano: dubbi anche sulle MASSE del fornitore. Limite fisico (poliestere pieno 1.38 g/cm3, area pi*d^2/4): core 0.57 mm
  al massimo 0.352 g/m, core 0.45 al massimo 0.219 g/m. Con densita' apparente 0.96-1.08 (quella che danno le coppie del
  fornitore 17/20/25 lb) 0.57 -> 0.245-0.276 g/m, 0.45 -> 0.153-0.172 g/m. FATTO: se il core 0.57 e' il 17 lb, lo 0.43 g/m
  del fornitore e' sopra il massimo fisico -> sbagliato almeno uno fra diametro, massa e identificazione. Proposta: pesare
  i core noi (bilancia 0.001 g: 1 m basta; bilancia 0.01 g: servono 5-10 m).
- Stefano: nel compound il core e' probabilmente PRESSATO (diametro minore di quello misurato libero). Conseguenza per il
  modello: conta quanta fibra c'e' (massa al metro) e cosa c'e' fra le fibre. Volume delle fibre = massa / 1.38 (poliestere
  pieno), indipendente da quanto e' pressato. Se il compound riempie gli spazi della treccia, la linea = fibre + compound e
  il diametro del core non serve; se restano vuoti d'aria, l'aria alleggerisce e serve sapere quanta. Non verificato quale
  dei due: sezione della linea alla lente, o il confronto peso calcolato / peso vero di un pezzo di linea.
- Stefano: **il compound di sicuro non entra fra le fibre** -> dentro la linea il core resta treccia (fibre + aria), con un
  diametro "in linea" d_ci non noto: fra il volume delle sole fibre (massa/1.38, tutto pressato) e il diametro libero (0.57).
  L'aria del core alleggerisce: il modello deve usare massa del core + volume d_ci. Proposta per ricavare d_ci e la densita'
  del compound insieme: due pezzi della STESSA linea a diametro diverso (corpo e running line), volume dalla scansione laser,
  peso alla bilancia 0.001, massa del core pesata: m_i = m_core*L_i + rho_c*(V_i - A_ci*L_i) -> due equazioni, due incognite
  (rho_c, A_ci). Da fare dopo la pesata del core.
- **Sezione di una linea** (foto di Stefano, `sezione_linea/sezione_2.18mm.png`; cerchio esterno = 2.18 mm, cerchio interno
  disegnato da Stefano sul core compresso). Cerchi rossi ricostruiti dai pixel: esterno r 176.1 px (scala 6.2 um/px),
  interno r 39.0 px -> **core 0.48 mm** (rapporto 0.221). Macchia scura del core misurata a soglia di luminosita' (sfondo
  146, sd 12.8): diametro equivalente 0.48 (soglia -1.5 sd), 0.40 (-2 sd), 0.32 (-2.5 sd). FATTO: la foto e' sfocata, il
  bordo del core non e' netto: core in linea **~0.40-0.48 mm**. Se e' lo stesso core da 0.57 libero, compressione ~15-30%
  sul diametro (non verificato: quale linea/core e' la foto, da chiedere).
- Stefano (controlli): la linea della foto ha il core da **0.45** (libero). Core in linea dalla foto 0.40-0.48 -> compressione
  da nulla a ~11% sul diametro (0.48 > 0.45 = cerchio disegnato largo, dentro l'incertezza della sfocatura). FATTO: per
  questo core la compressione nel compound e' piccola; usare il diametro libero misurato e' un'approssimazione ragionevole
  (fino a ~20% di sezione in meno se 0.40). Non vale automaticamente per il core 0.57 del Bellaria.
- **Sezione del Bellaria** (foto di Stefano, `sezione_linea/sezione_bellaria_0.90mm.png`, esterno 0.90 mm): foto piccola
  (linea ~85 px, 10.5 um/px), cerchi rossi spessi ~5 px. Centri degli anelli: esterno r 42.8, interno r 25.0 px -> core
  **0.525 mm**; usando i bordi interni degli anelli 0.50-0.56. Stima **core in linea ~0.52 (0.50-0.56)** contro 0.57 libero:
  compressione ~2-12% sul diametro, come per il core 0.45. Nella running line da 0.90 il core e' ~33% della sezione
  (0.52) invece di 40% (0.57).
- Stefano: **ragionevolmente il core non si comprime** -> nel modello si usa il diametro LIBERO misurato. Motivo: core 0.45
  in linea 0.40-0.48 (comprende 0.45); Bellaria 0.50-0.56 contro 0.57, scarto dentro l'incertezza delle foto (cerchi a mano,
  sfocatura). Compressione eventuale <= ~10% sul diametro, non distinguibile da zero con queste foto.

## 10/12/2026 - NOTE DALLA CHAT (sessione Cowork)
- Stefano: le misure vanno riportate in mm al centesimo (0.01 mm), non in micron.
- Ottica documentata in un Claude Doc "RazorGauge - ottica: lenti, distanze e laser"
  (https://claude.ai/artifact/Gj63Avw9JDot8eJo5y6fi3), quote verificate sugli STL di stampa.
  Carrello di L2 a FINE CORSA IN BASSO (-5 mm, centro Z 19.5; Stefano 10/12): L2 faccia piana Z 20.63, vertice Z 17.31;
  centro L1 -> carrello 85.55 mm (collimato sarebbe 80.0). Fascio leggermente convergente (fuoco ~1.9 m sotto L2):
  effetto sull'ombra < 0.01 mm (0.00 mm al centesimo), costante e assorbito dalla calibrazione.
  Ricollimare (carrello 5.55 mm piu' in alto) e' facoltativo; se si sposta: riferimento e calibrazione da rifare.
  Fondo della coda di topo ~2.45 mm sopra il chip (cima ruota Y 66.83); asse = 2.45 + D/2.
- Filtro tra coda di topo e sensore: valutato, NON adottato per ora. Luce ambiente 0.3% (prova 3/12) -> passa-banda inutile;
  la luce parassita viene dal laser (stessa lunghezza d'onda). Un vetrino di protezione a facce parallele crea frange con
  luce coerente: solo se lo sporco diventa un problema, vetro sottile AR su due facce inclinato 2-3 gradi, poi riferimento.
  Diffusore tra coda di topo e chip sconsigliato (bordi meno netti).
