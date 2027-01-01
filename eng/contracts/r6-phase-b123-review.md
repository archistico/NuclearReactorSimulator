# Revisione 123: prove della fase B di R6

**Approvata dall'utente il 1° gennaio 2027**, compresa l'estensione dell'eccezione alle 15 pressioni del pozzo caldo e l'avvio della fase C. Le cinque prove del [contratto 117](r6-phase-b117.md) sono state eseguite una sola volta ciascuna, nell'ordine previsto, in due processi identici (R5: due calcoli identici).
Nessun criterio mancato e nessuna soglia cambiata. Le revisioni non in linea danno gli stessi risultati.

| Prova | Esito | Evidenze |
| --- | --- | --- |
| [118, comandi](r6-operator-commands118.md) | `R6-COMMANDS-PASS-PENDING-REVIEW` | [cartella](../frozen-evidence/r6-operator-commands118/) |
| [119, R3](r3-confirmed-candidate-qualification119.md) | `PASS-R3-QUALIFICATION-PENDING-REVIEW`, 12.000 passi senza violazioni | [cartella](../frozen-evidence/r3-confirmed-candidate-qualification119/) |
| [120, R4](r4-materiality-recheck120.md) | `R4-PASS-PENDING-REVIEW` | [cartella](../frozen-evidence/r4-materiality-recheck120/) |
| [121, P4](p4-load-manoeuvre121.md) | `P4-PASS-PENDING-REVIEW`, 1.020.200 passi per processo | [cartella](../frozen-evidence/p4-load-manoeuvre121/) |
| [122, R5](r5-vr2-reentry122.md) | `R5-PASS-PENDING-REVIEW`, nessuna riga bloccante su 27.398 | [cartella](../frozen-evidence/r5-vr2-reentry122/) |

## Comandi

| Criterio | Limite | Caso peggiore |
| --- | ---: | ---: |
| Errori, idraulica non convergente, ritorni indietro | nessuno | **nessuno** in 13 azioni |
| Conservazione | limiti di R3 | **0,5% del limite** |
| Pressione allo scarico | ≥ 2.315,9 Pa | **2.339,2 Pa** |
| Richiesta di carico | ≤ 6 MWe | **6 MWe**, anche premendo verso 10 |
| Angolo | < 1,571 rad | **1,160 rad**, alla nuova chiusura dell'interruttore; 0,377 nelle salite |
| SCRAM dopo l'arresto della pompa | 1 s | **0,01 s** |
| Combustibile con la pompa ferma | 350 °C | **306,3 °C** |
| Tempo di calcolo | meno del tempo simulato | **al massimo il 17%** |

## R4 e P4 con la rampa nuova

| Grandezza | Limite | R4 110 / P4 113 | **R4 120** | **P4 121** |
| --- | ---: | ---: | ---: | ---: |
| Angolo massimo | 1,571 rad | 0,365 | **0,377** | **0,377** |
| Pompa principale | 95–105 kg/s | 98,60–102,59 | **98,38–104,38** | **98,38–104,38** |
| Variazione della pompa, ultimi 1.800 s | 0,5 kg/s | 0,02 | **0,02** | – |
| Effetto dell'errore di pressione | 1% della portata | ≤ 0,57% | **≤ 0,60%** | – |
| Livello | 0,45–0,55 | 0,477–0,522 | – | **0,477–0,522** |
| Ultimi 1.200 s a 6 MWe: pressione, livello | 0,05 MPa; 0,005 | 0,0012; 0,0002 | – | **0,0012; 0,0002** |
| Ultimi 1.200 s a 5 MWe: pressione, livello | 0,05 MPa; 0,005 | 0,0003; 0,0002 | – | **0,0003; 0,0002** |
| Ripresa intermedia | identica | identica | – | **7.628 registrazioni identiche** |

## Che cosa va dichiarato

- **Il margine della pompa è sottile:** mancano 0,62 kg/s al limite di 105, contro 2,41 della salita precedente. Una rampa più rapida di 0,2 MWe al minuto non è qualificata.
- **La potenza arriva in ritardo:** entra stabilmente entro 0,05 MWe da 6 solo 570 s dopo che la richiesta è arrivata a 6 MWe; prima erano 117 s. La valvola resta tutta aperta per circa 1.120 s. La
  missione 5→6→5 deve tenerne conto.
- **Il ritorno a 5 MWe resta diverso dalla partenza**, come nella prova 113: 6,566 MPa, valvola al 45,5%, livello 0,489.
- **Vapore all'aspirazione della pompa:** 2.999 s, al massimo 0,14% in massa. La cavitazione non è modellata.
- **Pompa ferma:** il corpo cilindrico si riempie del tutto (livello 1,0). Era solo da riferire; la circolazione naturale non è modellata.
- **Carico a zero:** il generatore scatta 265 s dopo che la richiesta è arrivata a zero, senza errori.
- Sotto 5 MWe e dopo uno scatto si è provato che il programma regge, non che i valori siano accurati.

## Pozzo caldo nella discesa: serve una scelta

Come per la 113, gli stati della discesa sono stati confrontati con IF97 [fuori dal contratto](../frozen-evidence/p4-visited-states121/result.txt), perché R5 giudica solo quelli di R4.

- **15 pressioni del pozzo caldo su 5.747 righe superano il 25% di R5**; nella 113 erano 11. Il massimo è lo stesso, 32,3%; in assoluto 3,56 kPa invece di 3,49.
- Sono fra 0 e 1.200 s circa dopo l'arrivo a 5 MWe. La causa è quella già nota: acqua sul confine dell'ebollizione.
- L'eccezione approvata con la [revisione 113](p4-load-manoeuvre113-review.md) riguardava quegli 11 stati. Questi sono nuovi, quindi l'eccezione va confermata.

**Proposta:** approvare le cinque prove ed estendere l'eccezione a questi stati. L'errore ha la stessa grandezza di quello già accettato, per il quale l'effetto calcolato sulla portata era sotto l'1%; quel calcolo
non è stato ripetuto.

## Passo successivo

Con l'approvazione si passa alla fase C del [piano 114](r6-activation-planning114.md): versione 10 nel desktop, missione 5→6→5, interfaccia, manuale e audit. Exact-V9 resta selezionabile e una sola riga
riporta a esso. Al momento della revisione il desktop non era cambiato.
