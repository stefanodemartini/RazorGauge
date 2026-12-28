# RazorGauge - istruzioni per ogni sessione Claude
Piu' sessioni lavorano su questo repository (Claude Code in VS Code e una chat Claude Cowork). GitHub e' l'unica fonte
di verita': cio' che non e' qui non esiste per l'altra sessione.
## All'inizio di ogni sessione
1. git pull.
2. Leggi in STATO_PROGETTO.md il "PUNTO DI RIPRESA" in cima e la sezione "NOTE DALLA CHAT" piu' recente se presente.
## Durante
- Prima di modificare un file condiviso (STATO_PROGETTO.md, MANUALE.md, FIRMWARE.md, .gitignore, CoreCatalog...):
  git pull e rileggi il file dal disco subito prima. Solo modifiche puntuali, mai riscrivere un file intero.
- Prima di ogni commit: git diff --stat e git diff; righe tolte non volute -> fermati, ricostruisci, avvisa Stefano.
- Dopo ogni commit: git push.
## Alla fine di ogni sessione (o quando Stefano dice "allinea")
- Aggiorna il PUNTO DI RIPRESA in cima a STATO_PROGETTO.md: stato macchina, fatto, decisioni, da fare.
- Commit e push.
## Regole di progetto fisse
- Terminologia: in italiano sempre "coda di topo", in inglese "flyline".
- Linea compensata: si chiama sempre "IsoSink" (file, app, PDF, documenti), mai piu' "C" (Stefano, 28/12/2026).
- Nomi dei file linea: `<nome commerciale> <affondamento>ips [IsoSink] #<AFTMA>`, es. `Bellaria Special Opt.2 1.00ips
  IsoSink #7.flp`. Ogni pezzo una volta sola; un file derivato sostituisce il pezzo che cambia, non lo accoda. Le ST27 non hanno il `#`.
- Misure: riportarle a Stefano in millimetri al centesimo (0.01 mm), mai in micron.
- Nessun ordine PCB/PCBA senza scheda_sensore/verifica_elettrica_scheda.py tutto OK e revisione indipendente delle piedinature.
