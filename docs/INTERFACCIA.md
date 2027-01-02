# Nuova interfaccia con IndustrialControls

**Schermate approvate dall'utente il 2 gennaio 2027.** Scelte: italiano, dieci schermate separate, SCRAM al primo clic. Gli scatti di turbina e generatore restano a un clic, come oggi, finché non si decide altrimenti.

**Stato:** pilota approvato il 2 gennaio 2027; costruite tutte e dieci le schermate. Manca la prova a mano dell'utente. Si apre con
`dotnet run --project src/NuclearReactorSimulator.App -- --nuova-interfaccia`; senza l'opzione parte l'interfaccia attuale.
Con una missione si aggiunge `--mission-pack=bounded-demand-following-5-6-5@1`.

![Impianto](interfaccia/f1-impianto.png)

![Reattore](interfaccia/f2-reattore.png)

![Primario](interfaccia/f3-primario.png)

![Primario con la pompa ferma](interfaccia/f3-primario-pompa-ferma.png)

![Turbina](interfaccia/f4-turbina.png)

![Condensato](interfaccia/f5-condensato.png)

![Rete, con la manopola su 5,5 MWe](interfaccia/f6-rete.png)

![Allarmi dopo SCRAM e scatti](interfaccia/f7-allarmi.png)

![Segnali durante lo scatto](interfaccia/f8-segnali.png)

![Missione 5→6→5](interfaccia/f9-missione.png)

![Computer, pagina Guida](interfaccia/f10-computer.png)

### Differenze dal disegno
- Targa e cartello stanno accanto ai comandi; in basso c'è una riga con l'esito dell'ultimo comando.
- Il cartello del Primario era sbagliato: sotto il 25% di livello c'è l'allarme, ma sotto il 10% scattano reattore, turbina e generatore.
- Allarmi, Missione e Computer: il terminale sta di fianco, non sotto, perché ha proporzioni fisse 4:3.
- "Primo scattato" è il più vecchio tra gli allarmi ancora accesi: la versione 10 non pubblica gruppi di primo evento.
- Segnali: si registra un valore ogni mezzo secondo simulato, per 15 minuti, anche da un'altra schermata.
- Computer: la catena di dipendenze di ogni comando è sostituita da una riga "effetto e cosa guardare". Un testo senza traduzione appare come lo scrive il simulatore.
- Il terminale non ha lettere accentate: "è" diventa "e'".

### Difetti visti nella libreria, da decidere a parte
- Scritte fisse in inglese: "STATE" e "STATE QUALITY" nell'Equipment Indicator, "DIAGNOSTIC TERMINAL" nel terminale.
- La lancetta dello strumento radiale può coprire un numero della scala.

### Prove automatiche
- I 27 tipi di comando dell'impianto hanno tutti un posto e mandano la stessa richiesta della vecchia finestra; aggiornare o cambiare schermata non manda comandi.
- CONFERMA del carico manda i passi esistenti da 0,1 MWe e si ferma al primo rifiuto.
- Provate da capo, registrazione, punto e ripresa. **Non provati:** i file di SALVA e CARICA dalla nuova finestra.
- Immagini controllate: tutte le schermate a 1440×870; alcune a 1100×640, a 1920×1017 e al 150%.
- Ridisegno: in media fino a 15 ms, al peggio 31 ms, con un aggiornamento ogni 50 ms. Misura fatta senza schermo reale.

## Da dove si riprende
**Prova a mano dell'utente, non ancora fatta:**
1. SALVA e CARICA nella pagina Sessione del Computer: unica parte mai provata dalla nuova finestra.
2. In Rete, scegliere 5,5 MWe con la manopola e premere CONFERMA.
3. SCRAM, poi tacitare e ripristinare gli allarmi.
4. Fluidità e leggibilità sullo schermo vero.

**Poi, solo dopo l'accettazione:** correggere ciò che emerge, rendere predefinita la nuova interfaccia, togliere i vecchi controlli, adeguare test e script di M10 che citano la vecchia finestra, rifare le figure del manuale e scrivere l'ADR 0222. Infine si riprende il contratto 128.

**Da decidere:** se correggere in IndustrialControls i due difetti elencati sopra. La libreria non è stata toccata.

**Ultimi controlli, 2 gennaio 2027:** Domain 288, Infrastructure 33, Simulation 544, Application 475 e App 169 prove superate, nessuna fallita; 184 prove ad avvio esplicito non eseguite. Release e Debug senza avvisi; `eng/ci-current-evidence.cmd` superato.

## Parere iniziale
L'idea è buona. Oggi la finestra ripete gli stessi dati in più punti, li spiega con lunghi testi e mescola comandi e diagnostica. Propongo di rifare solo la parte grafica (`NuclearReactorSimulator.App`), lasciando intatti fisica, protezioni e comandi.

## Regole comuni
- Ogni schermata risponde a una domanda e sta in 1440×900 senza scorrimento; un Flat Panel per funzione.
- Comandi sempre in basso, misure sopra. Un valore principale compare una volta per schermata.
- Spie e strumenti mostrano la risposta dell'impianto, mai il clic. Un comando bloccato dice il motivo.
- Dato assente: `--`, mai zero. Colori: verde in servizio, ambra attenzione, rosso scatto, grigio non disponibile.
- Testi in italiano, con sigle tecniche usuali. Ogni schermata ha una targa "Cosa guardo" e al massimo un cartello.
- Si disegna solo ciò che il modello calcola: una zona del nocciolo, un gruppo di barre, una pompa principale.

Legenda: `[8.8]` sette segmenti, `(o)` strumento radiale, `{X}` pulsante luminoso, `<X>` pulsante compatto, `(@)` manopola, `*` spia.

## 0. Cornice fissa
SCRAM è sempre visibile e agisce al primo clic. F1–F10 cambiano schermata.
```text
+------------------------------------------------------------------------------------------------+
| NRS UNITA 1 | TERMICA [33.9] MW | RETE [5.00] MWe | GIRI [3000] | TEMPO [00:12:40] |  {SCRAM}  |
| <MARCIA> <PAUSA> <PASSO>        | *REATTORE  *TURBINA  *GENERATORE | ALLARMI [0]   |  <TACITA> |
+------------------------------------------------------------------------------------------------+
|                                     SCHERMATA SELEZIONATA                                      |
+------------------------------------------------------------------------------------------------+
| <F1 IMPIANTO> <F2 REATTORE> <F3 PRIMARIO> <F4 TURBINA> <F5 CONDENSATO>                         |
| <F6 RETE>     <F7 ALLARMI>  <F8 SEGNALI>  <F9 MISSIONE> <F10 COMPUTER>                         |
+------------------------------------------------------------------------------------------------+
```

## 1. Impianto: "sta funzionando tutto?"
Live Plant Diagram a tutta larghezza, con flussi animati. Un clic su un componente lo descrive; un doppio clic apre la sua schermata.
```text
+- SCHEMA VIVO ----------------------------------------------------------------------------------+
|                          vapore 13.2 kg/s                albero                                |
|  +----------+    +-------------+    +---------+    +-----------+    +------------+    +------+ |
|  | REATTORE |===>| CORPO CIL.  |===>| VALVOLE |===>|  TURBINA  |----| GENERATORE |===>| RETE | |
|  | 33.9 MW  |    | 6.41 MPa 50%|    |  29 %   |    | 3000 rpm  |    |  5.0 MWe   |    |50 Hz | |
|  +----------+    +-------------+    +---------+    +-----------+    +------------+    +------+ |
|       ^             |       ^                            | scarico                             |
|       |             v       |                            v                                     |
|       |        +---------+  |    +-----------+    +-------------+                              |
|       +--------|  POMPA  |  +----| P.ALIMENTO|<---| CONDENSATORE|                              |
|                | 100 kg/s|       | 13.2 kg/s |    |  8.78 kPa   |                              |
|                +---------+       +-----------+    +-------------+                              |
+- COMPONENTE SELEZIONATO ----------------------+- COSA GUARDO ----------------------------------+
| Turbina: in servizio, 5.6 MW all'albero <APRI>| Calore -> vapore -> rotazione -> elettricita   |
+-----------------------------------------------+------------------------------------------------+
```

## 2. Reattore: "quanto calore produco e come lo controllo?"
Lo xeno non è disponibile nella versione 10: la targa lo dichiara.
```text
+- POTENZA ----------------+- REATTIVITA -------------+- NOCCIOLO (1 ZONA) ----------------------+
|          (o)             |          (o)             | combustibile [306.3] C                   |
|    0 .. MW termici       |     -  0  +  cent        | refrigerante [282.5] C                   |
|        [33.9] MW         | periodo [--] s           | vuoto        [85.5] % ####### level meter|
+--------------------------+--------------------------+------------------------------------------+
+- BARRE, GRUPPO REGOLANTE ---------------------------+- PROTEZIONE REATTORE --------------------+
| level meter    estratte [50.0] %   moto: FERME      | *SCRAM  *ESTRAZIONE CONSENTITA           |
| |#####-----|   {INSERISCI}  {FERMA}  {ESTRAI}       | {RIPRISTINA}  motivo se bloccato         |
+-----------------------------------------------------+------------------------------------------+
+- COSA GUARDO: barre dentro = meno reazioni --+- CARTELLO: con il carico in automatico il       |
|  XENO: NON DISPONIBILE IN QUESTA VERSIONE    |  reattore segue la richiesta elettrica          |
+----------------------------------------------+-------------------------------------------------+
```

## 3. Primario: "l'acqua circola e il corpo cilindrico è pieno?"
```text
+- CIRCOLAZIONE ------------------------+- CORPO CILINDRICO -------------------------------------+
|  EQUIPMENT: POMPA PRINCIPALE          |   +--------------+ 100     pressione (o) [6.413] MPa   |
|      (motore e pompa, IN MARCIA)      |   |              |  75     temperatura  [280.0] C      |
|  velocita [100.0] %                   |   |~~~~~~~~~~~~~~|  50     vapore       [13.2] kg/s    |
|  portata (o) [100.0] kg/s             |   |##############|  25     ricircolo    [100.0] kg/s   |
|  prevalenza [1.000] MPa               |   +--------------+   0     livello      [50.0] %       |
+---------------------------------------+--------------------------------------------------------+
+- COMANDO POMPA -----------------------+- CANALI (100 EQUIVALENTI) -----------------------------+
|  {AVVIA}   {ARRESTA}                  | portata [100.0] kg/s   caduta [0.250] MPa   vuoto 85 % |
+---------------------------------------+--------------------------------------------------------+
| CARTELLO: fermare la pompa provoca lo SCRAM. Livello: L allarme, LL scatto generale.           |
+------------------------------------------------------------------------------------------------+
```

## 4. Turbina: "quanto vapore entra e quanta potenza ne ricavo?"
La manopola della valvola funziona solo in MANUALE e invia il valore solo con CONFERMA.
```text
+- PERCORSO DEL VAPORE (schema vivo) ------------------------------------------------------------+
| COLLETTORE ==> [ARRESTO 100%] ==> [REGOLAZIONE 29%] ==> [AMMISSIONE 100%] ==> TURBINA          |
+- TURBINA -----------------------------+- VAPORE ALL'INGRESSO ----------------------------------+
|  velocita (o) [3000] rpm              |  pressione   (o) [3.870] MPa                           |
|  potenza albero  [5.6] MW             |  temperatura [248.4] C     portata [13.2] kg/s         |
+- VALVOLA DI REGOLAZIONE --------------+- ARRESTO / AMMISSIONE -------+- PROTEZIONE ------------+
|  <AUTO> <MANUALE>  (@) 0-100 %        |  {APRI} {CHIUDI} arresto     |  {SCATTO TURBINA}       |
|  richiesta [29.3]  reale [29.3] %     |  {APRI} {CHIUDI} ammissione  |  *SCATTO  *SOVRAVELOCITA|
|  <CONFERMA>                           |                              |                         |
+---------------------------------------+------------------------------+-------------------------+
```

## 5. Condensato e alimento: "il vapore torna acqua?"
Solo misure: queste pompe sono automatiche e non hanno comandi operatore.
```text
+- CONDENSATORE --------------------------------+- POZZO CALDO (tank display) -------------------+
|  pressione (o) [8.78] kPa assoluti            |   |          |   massa [9898] kg               |
|  calore ceduto  [28.5] MW                     |   |~~~~~~~~~~|   temperatura [46.0] C          |
|  condensazione  [13.0] kg/s                   |   |##########|   (scala in kg)                 |
+- POMPA CONDENSATO (equipment) ----------------+- POMPA ALIMENTO (equipment) -------------------+
|  *IN MARCIA   [41.7] %   [13.2] kg/s          |  *IN MARCIA   [96.9] %   [13.2] kg/s           |
+-----------------------------------------------+------------------------------------------------+
| COSA GUARDO: piu bassa e la pressione allo scarico, piu lavoro rende il vapore                 |
+------------------------------------------------------------------------------------------------+
```

## 6. Generatore e rete: "sono agganciato e quanto consegno?"
La manopola sceglie il carico a passi di 0,1 MWe; CONFERMA lo traduce nei comandi Aumenta/Riduci già esistenti. I limiti restano quelli del simulatore.
```text
+- POTENZA -----------------------------+- SINCRONISMO ------------------------------------------+
|  consegnata (o) [5.00] MWe            |  frequenza gen. [50.000] Hz   rete [50.000] Hz         |
|  richiesta      [5.0] MWe             |  angolo (o)     [0.00] gradi                           |
|  obiettivo      [--]  MWe             |  permissivi: *FREQUENZA  *ANGOLO  *TENSIONE            |
+- CARICO ------------------------------+- INTERRUTTORE ---------------+- PROTEZIONE ------------+
|      (@) fino a 6.0 MWe               |  *CHIUSO                     |  {SCATTO GENERATORE}    |
|  <-0.1>  <+0.1>  <CONFERMA>           |  {CHIUDI}   {APRI}           |                         |
|  rampa 0.2 MWe/min                    |  giri <->  <+> (se staccato) |                         |
+---------------------------------------+------------------------------+-------------------------+
| TARGA: 400 kV, 50 Hz, campo dichiarato 5-6 MWe | CARTELLO: fuori campo i valori sono indicativi|
+------------------------------------------------------------------------------------------------+
```

## 7. Allarmi: "che cosa è successo per primo?"
Le sei finestre sono gli allarmi realmente presenti; lo stato arriva sempre dal simulatore.
```text
+- PRIMARY PLANT ALARM INDICATORS ---------------------------------------------------------------+
| [ PRESSIONE CORPO CIL. ALTA ] [ LIVELLO CORPO CIL. BASSO ] [ PRESSIONE CONDENSATORE ALTA ]     |
| [ SCRAM ATTIVO              ] [ SCATTO TURBINA           ] [ SCATTO GENERATORE           ]     |
+- COMANDI --------------------------------------------+- PRIMO EVENTO --------------------------+
| <TACITA> <TACITA TUTTI> <RIPRISTINA> <RIPR. TUTTI>   | nessuno                                 |
| {RIPRISTINA PROTEZIONI}  motivo se bloccato          |                                         |
+- CRONOLOGIA (terminale CRT) -------------------------------------------------------------------+
| 00:12:40  LIVELLO CORPO CIL. BASSO   ATTIVATO                                                  |
+------------------------------------------------------------------------------------------------+
```

## 8. Segnali: "come sta cambiando?"
Live Signals: curve sul tempo simulato, interrotte dove il dato manca. Riavvio o cambio sessione le azzera.
```text
+- REGISTRATORE ---------------------------------------------------+- QUALITA SEGNALI -----------+
| MW   ~~~~~~~~~~\______/~~~~~~~   termica / elettrica             | *POTENZA TERMICA   BUONA    |
| MPa  ------------------------   corpo cilindrico / turbina       | *PRESSIONE CORPO   BUONA    |
| %    ________________________   livello / valvola                | *FREQUENZA         BUONA    |
| <1 MIN> <5 MIN> <15 MIN>         cursore [5.00] MWe              | validi [20] su [20]         |
+------------------------------------------------------------------+-----------------------------+
```

## 9. Missione: "che cosa mi chiede l'esercizio?"
```text
+- OBIETTIVO --------------------------+- CARICO -----------------------+- PUNTEGGIO ------------+
| titolo, stato, tempo rimasto         | domanda   [5.5] MWe            | counter [099.9]        |
| descrizione breve                    | richiesta [5.5]  reale [5.4]   | voto e penalita        |
+--------------------------------------+--------------------------------+------------------------+
| CRONOLOGIA (CRT): evento, passo, collegamento alla schermata interessata                       |
+------------------------------------------------------------------------------------------------+
```

## 10. Computer: "mi serve aiuto o voglio salvare"
Terminale CRT a fosfori verdi con le otto pagine attuali. Liste e salvataggio restano usabili con mouse e tastiera.
```text
+- CRT TEXT TERMINAL ------------------------------------------------------+- PAGINE ------------+
| NRS OPERATOR COMPUTER                                        STEP 76000  | <GUIDA>    <INFO>   |
| GUIDA                                                                    | <ALLARMI>  <COMANDI>|
| > 1. VERIFICA CARICO 5.0 MWE                              [COMPLETATO]   | <MODI>    <DIAGNOSI>|
|   2. AUMENTA A 6.0 MWE                                    [ORA]         | <REGISTRO> <SESSIONE>|
|   3. ATTENDI STABILITA                                    [DOPO]         +- AZIONE ------------+
| _                                                                        | <SU> <GIU> {ESEGUI} |
+--------------------------------------------------------------------------+---------------------+
```

## Piano approvato
1. **Contratto 128 in pausa:** resta in `eng/contracts/turbine-candidate128.md`; lo segno "in pausa, non annullato" in `docs/PROJECT.md` e `docs/ROADMAP.md`, come ripresa dopo l'interfaccia. Il desktop resta sulla versione 10.
2. **Libreria:** pacchetto di IndustrialControls dalla revisione `f836050`, salvato nel repository, così funziona anche la CI di GitHub. La libreria usa Avalonia 12.0.5 e il simulatore 12.1.0: provo prima tema, avvio e cambio schermata.
3. **Pilota:** cornice e schermata Primario. Ti mando le immagini reali e mi fermo per il tuo giudizio.
4. **Resto:** Impianto, Reattore, Turbina, Condensato, Rete, poi Allarmi, Segnali, Missione e Computer. La vecchia interfaccia resta finché la nuova non la copre tutta.
5. **Prove:** ogni comando attuale ha un posto nella nuova interfaccia e invia la stessa richiesta; nessun comando parte da un aggiornamento. Prove di tastiera, ridimensionamento, 100% e 150%, prestazioni e prova tua a mano.
6. **Chiusura:** rimozione dei vecchi controlli, manuale con nuove figure, ADR.

## Conseguenze da conoscere
- Diciotto file di test e cinque script di M10 fanno riferimento ai file della vecchia finestra: vanno riscritti o dichiarati storici, senza perdere le garanzie sui comandi.
- I totali "portata alimento" e "vapore esportato" oggi segnano 0 anche con 13,2 kg/s reali: userò le portate delle pompe e della linea vapore.
- Le pompe danno la velocità in %, non in giri: l'Equipment Indicator mostrerà lo stato, la velocità starà accanto.
- IndustrialControls non va modificata, per quanto visto finora. Se il pilota mostrasse un difetto, te lo propongo a parte.
