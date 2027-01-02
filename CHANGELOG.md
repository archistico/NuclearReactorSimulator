# Changelog

La cronologia registra le modifiche e gli esiti al momento della loro verifica.
Lo [stato corrente](docs/PROJECT.md), l'[handoff](docs/PROJECT.md#handoff) e la
[roadmap](docs/ROADMAP.md) mantengono rispettivamente checkpoint, ripresa e passi futuri.

## 2027-01-02

- **M10 chiuso** (documento 126): interfaccia della versione 10 accettata dall'utente, `LONG-SOAK-01` superato, controllo finale conforme. Simulatore e test invariati.
- Studio 127 della portata della turbina, su una copia separata: trovata la causa esatta dell'accumulo di vapore e proposta una correzione per una futura versione 11.
- **Candidato interno con la nuova portata della turbina** (ADR 0221): legge di Stodola, volumi ridotti e limite sulle valvole, tutto spento per impostazione predefinita. Versioni 9 e 10 identiche bit per bit.
- **Nuova interfaccia, pilota** (`--nuova-interfaccia`): cornice e schermata Primario con i controlli di IndustrialControls, da un pacchetto locale nel repository. L'interfaccia attuale resta predefinita; fisica e protezioni invariate. Contratto 128 in pausa.
- **Nuova interfaccia, tutte le schermate:** aggiunte Impianto, Reattore, Turbina, Condensato, Rete, Allarmi, Segnali, Missione e Computer, con sessioni registrate. Ogni comando della vecchia finestra ha un posto. Manca la prova a mano.

## 2027-01-01

### Riparazione del ricircolo

- Archiviati `src` e `tests` precedenti; aggiunta la modalità opzionale `PressureBalancedCirculation` con le sue prove.
- Punto 98 a 5 MWe: **non confermato**, residuo 969,5 contro 1. L'equilibrio cade sul confine di ebollizione. R3 non ripetuto.
- Scarto di 1 kPa aggiunto alla legge. Punto 100: **non confermato**, residuo 9,56 contro 1. R3 non ripetuto.
- Punto 101: **non confermato**, residuo 7,99. Un gradino di pressione di C4 nella miscela vale da solo 3–5 volte il limite.
- Precisione di C4 nella miscela affinata: gradini da 0,003 a 0,000002 Pa. Un test storico ammette ora una parte su un miliardo.
- Punto 103: **confermato**, residuo 0,0049. Il candidato C4 adotta il punto e il nuovo ricircolo.
- Prova R4 105: la deriva è sparita, 100,05 kg/s stabili dopo un'ora a 6 MWe invece di 195. Revisione approvata.
- Confronto R5 106 con IF97: nessuna riga bloccante su 27.414. Revisione approvata; P3-R2 concluso.
- Documento 107: secondo il calcolo la turbina attuale limita l'impianto a circa 6,3 MWe. L'utente sceglie il campo 5–6 MWe.
- Documento 108: il regolatore non insegue la potenza richiesta; nelle salite R4 il generatore ha perso e ripreso il sincronismo.
- Candidato C4: il regolatore segue la potenza richiesta (`RequestedPowerWhenParalleled`, ADR 0217) e il comando di carico è di 0,1 MWe. Exact-V9 e desktop invariati.
- R3 109, R4 110 (nuova regola sul sincronismo) e R5 111 conformi, revisioni approvate. Documento 112: la pressione a 6 MWe si ferma dopo circa 70 minuti; criteri di P4 approvati.
- P4 113, manovra 5→6→5: nessun criterio mancato, due processi e ripresa identici. Revisione approvata: P4 superato.
- Studio sugli stati della discesa: nel pozzo caldo C4 supera IF97 fino a 3,5 kPa (32%) per undici minuti. Effetto calcolato sotto l'1% della portata; accettato come limite dichiarato.
- Piano R6 114: il candidato si ferma con un errore dopo gli scatti e lo scarico a zero, per un difetto del condensatore presente anche in Exact-V9. Proposte tre riparazioni prima dell'attivazione.
- Fase A di R6, documento 115: condensatore di C4 riparato (ADR 0218), Exact-V9 invariato. Trovata la causa del blocco con la pompa ferma; proposti legge lineare, SCRAM automatico e obiettivo di carico a 0,2 MWe al minuto.
- Documento 116: applicate le due proposte al solo candidato C4 (ADR 0219). Le undici azioni del desktop finiscono senza errori. Preparato il contratto 117 della fase B, non eseguito.
- Fase B di R6, contratto 117: prova dei comandi 118, R3 119, R4 120, P4 121 e R5 122 eseguite una volta ciascuna sul candidato C4, nessun criterio mancato. Revisione 123 approvata, con le 15 pressioni del pozzo caldo.
- Fase C di R6: **la versione 10 (C4) è il nuovo impianto predefinito del desktop** (ADR 0220). `LOAD` sposta un obiettivo di 0,1 MWe, fino a 6 MWe. Exact-V9 e le sessioni precedenti restano leggibili.
- Nuova missione `bounded-demand-following-5-6-5@1`: si completa solo raggiungendo davvero 6 MWe. In prova completata a 1.180 s.
- Sala controllo: incrementi, limite e obiettivo di carico letti dall'impianto caricato; corretta la scritta dell'autorità, che non si aggiornava quando il carico passava in supervisione.
- Nuovo controllo `run-r6-v10-production-audit.cmd` nella CI; quello di Exact-V9 resta come storico.
- Attivazione confermata. Proposto il contratto 124 di P5: soste di 8 ore a 5 e 6 MWe, quattro manovre 5→6→5, missione, guasto, protezione e salvataggio.
- **P5 eseguito, nessun criterio mancato** (revisione 125, approvata). Nuovi limiti dichiarati: accumulo di vapore davanti alla turbina a ogni manovra e svuotamento del corpo cilindrico dopo lo SCRAM in manuale.
- **P6 avviato** (documento 126): verifica cumulativa superata, 23 parti su 23; aggiunto il controllo finale di chiusura. Trovata la causa dei fallimenti della prova settimanale di GitHub. Manca l'accettazione dell'interfaccia.
- Qualifica R3 104: 12.000 passi senza violazioni, revisione approvata. Exact-V9 e desktop invariati; R6 si deciderà dopo P4.

## 2026-12-31

### Seconda prova R4 e salto di C4 nel liquido

- Prova R4 68: **non superata**. 600 s a 5 MWe completi; salita fermata al passo 15.077, circa 123 s dopo il comando di
  carico, per mancata convergenza idraulica. Due processi identici; materialità non valutata.
- Diagnosi 69 sulla sola chiusura: vicino alla saturazione C4 cambia formula per il liquido con un salto di circa
  170 kPa al volume dell'arresto. L'errore è della formula semplificata.
- Fattibilità di un raccordo: errore massimo da 424,6 a 7,5 kPa, ma cambiano tre pressioni del punto R3. Non applicato.
- Con la prova e la diagnosi `src`, `tests`, Exact-V9 e desktop non cambiano.

### Riparazione del liquido e nuova qualifica R3

- Archiviati `src` e `tests` precedenti in `eng/baselines/`; il giudizio 68 si rilegge dalla copia.
- Riparazione 70 di C4: **PASS**, applicata a `src`. Salto ai confini del raccordo sotto 0,005 kPa; stati degli altri
  rami identici. Nuovo test permanente `C4LiquidSeamTests`.
- Punto 71: nuovo equilibrio del candidato, massimo 0,953 su 100 passi in tre processi identici. Sostituisce il punto
  precedente nel metodo interno, non predefinito.
- Qualifica R3 72: **conforme** per 120 s a 5 MWe; Exact-V9 identico alla qualifica 61. Revisione 73 approvata: **R3 PASS**.
- Un test storico non confronta più le pressioni di tre nodi ricavate dalla formula sostituita.
- Terza prova R4 74: **percorso completo ma non superata**, `R4-REFERENCE-GAP`. La ricerca IF97 del giudizio salta 5 stati
  quasi saturi; la diagnosi 75 li risolve e trova un rapporto massimo di 0,0104, limite 0,1. Esito non modificato.
- Giudizio R4 76 sugli stessi dati, con la sola ricerca IF97 corretta: **conforme**. 715 stati già risolti e collaudo su
  Exact-V9 identici. Revisione 77 approvata: **R4 PASS**.
- Piano 78 di R5 preparato, nessuna misura eseguita. Rileva che con C4 livello e frazione di vuoto usano ancora le formule
  di saturazione di Exact-V9.
- R5, contratto 79: **conforme**, nessuna discrepanza bloccante rispetto a IF97. Livello e vuoto entro lo 0,022%; vapore molto
  surriscaldato fino al 22,7%, limite 25%. Revisione 81 approvata: **R5 PASS**.
- Piano 82 di VR3 preparato: iodio e xeno dopo lo spegnimento. Solutore non ancora misurato.
- VR3, contratto 83: `VR3-BOUNDED-PENDING-REVIEW`. Caso pubblicato riprodotto entro 1,3e-9; perdita di cifre a velocità quasi
  uguali, 0,024% nel contratto e 0,29% in una scansione successiva. Revisione 85 approvata: non bloccante.
- Piano 86 per VR4, calore di decadimento: verifica di ciò che manca, senza misure eseguite.
- VR4, contratto 87: `REFERENCE-GAP-NO-CANONICAL-PRODUCTION-CONFIG`. Nessun impianto usa il calore di decadimento; corretti
  `README.md` e i limiti del modello. Revisione 88 approvata.
- VR5, decisione 89 approvata: `BLOCK-P3R1-MODEL-REPAIR` per Exact-V9; causa della deriva da cercare sul candidato C4, R6 dopo P3-R2.
- VR1 rieseguito una volta per archiviarne i numeri (contratto 90): `REFERENCE-CONCORDANT`.
- Piano 91 per P3-R1: ipotesi della massa bloccata nel nodo di aspirazione, da verificare.
- P3-R1 92: `INCONCLUSIVE`. Dati della prova 74 e ripetizione confermano; nella prova causale lo scarto di massa resta entro
  3,4e-5 kg invece di 1e-6. Limite non modificato; la revisione 93 propone una prova integrativa.
- Prova integrativa 94: **causa confermata**. Con ±10 kg lo scarto resta per un'ora e la portata cambia di +14,4 e −17,0 kg/s.
  Revisione 95 approvata: `COHERENT-SLOW-REDISTRIBUTION`.
- Documento 96 per P3-R2: con un modello ridotto propone una correzione del ricircolo legata alla pressione; nessuna modifica a `src`.
- CI `ordinary-ci`: riprodotto in locale il fallimento presente dall'11 novembre. La conversione dei fine riga cambiava
  l'impronta di un file verificato da un test; `.gitattributes` ora la disattiva per tutto il repository.
- Suite ordinaria: 1.428 superati, zero fallimenti.

## 2026-12-30

### R3 superato, prima prova R4 e riparazione di C4

- Revisione 62: **R3 PASS** per 120 s a 5 MWe costanti. Exact-V9 identico alle impronte storiche e
  ancora predefinito. R4 pianificabile.
- Piano R4 e collaudo 63: il nuovo test ritrova tutti i risultati lunghi archiviati di Exact-V9.
  Il limite sul drenaggio è stato corretto prima di eseguire il candidato.
- Prova R4 64: **non superata**. 600 s a 5 MWe completi; salita fermata dopo 16,33 s da un vuoto della
  chiusura C4 nel vapore appena surriscaldato. Materialità non valutata, produzione invariata.
- Riparazione 66 di C4: la versione candidata chiude il vuoto e riproduce R3, ma tre limiti non sono
  conformi. `src` ripristinato in attesa di una decisione sui criteri.
- Riparazione 67 di C4: **PASS** con criteri sostitutivi approvati e applicata a `src`. Stati già risolti e
  record R3 identici; nuovo test permanente. Suite ordinaria: 1.421 superati, zero fallimenti.
- Seconda prova R4 68 preparata, **non eseguita**: giudizio e limiti della prova 64. Il registratore conserva anche
  la preparazione e l'ultimo stato prima di un arresto; le righe già calibrate restano identiche.
- Exact-V9 e desktop invariati. Archiviati in `eng/baselines/` i codici precedenti a R4 e alla riparazione.
- Documentazione: stato corrente riscritto in forma breve, cronologia della ricerca spostata nella
  ricostruzione tecnica, roadmap centrata su R4, aggiornati validazione, decisioni, limiti e manuale.

## 2026-12-29

### Console C# dei protocolli R3 e coppia di suction

- Nuova console `eng/diagnostics/R3Protocol`: i nuovi protocolli sono in C#.
  Gli script Python esistenti restano archivio, non modificati.
- Prova 25 ricalcolata dalle misure congelate con uguaglianza esatta.
- Prova 26: 14 ricette e 44 passi runtime sulla sola coppia massa/energia di
  suction, con due previsioni congelate prima della misura. La somma delle
  colonne separate non è conforme (errore operativo fino al 13,38%); il modello
  per ramo resta entro lo 0,044%.
- Quattro sonde su cinque sono conformi al modello per ramo. La coppia a +2e-6
  supera 100,1 kg/s ed è respinta: l'esito complessivo dichiarato resta non
  conforme ed è conservato.
- Causa dello scarto della prova 25: le due colonne di suction appartengono a
  rami diversi del risolutore C4. Fra i rami c'è un salto di circa 195 Pa,
  valutato offline.
- Ottimizzatore lineare certificato portato in C#: ricostruisce esattamente il
  passo congelato della prova 25, con gli stessi certificati e pivot.
- Prova 27: 8 ricette e 26 passi runtime con la coppia di suction misurata. Le
  due proposte, −10,69% e −21,36% sul massimo originale, sono interamente
  conformi; errore operativo massimo 0,136% contro 1%.
- Prova 28: base rimisurata attorno al punto della prova 27 con 724 ricette e
  2.174 passi runtime. Trenta direzioni su trenta disponibili; il passo
  successivo, previsto a −9,58%, non è stato eseguito.
- Nuova console `eng/diagnostics/R3RecenteredObservation`: stessa fisica della
  precedente, centro e raggio del dominio dichiarati nel contratto.
- Prova 29: 10 ricette e 32 passi runtime. Il passo previsto dalla 28 è respinto
  offline perché porta steam oltre la saturazione; con il vincolo congiunto di
  ramo le tre frazioni misurate sono conformi, fino a 5.950.373,787 (−9,55%).
- Prova 30: 124 ricette e 374 passi runtime su sessanta passi accoppiati. Migliore
  punto ammissibile 5.574.005,728 (−6,33%); i passi più ampi falliscono e sono
  conservati. Nuova console `eng/diagnostics/R3CoupledObservation`, stessa fisica.
- Prova 31: prima ricerca a più passi con base rimisurata, 872 ricette e 2.628 passi
  runtime. Tre iterazioni accettate fino a 4.077.591,67 (−26,85%), poi arresto per
  stallo. Nuova console `eng/diagnostics/R3SearchObservation`, stessa fisica.
- Prova 32: passi intermedi accettati sulla riduzione misurata, con limiti fisici e
  termici invariati. 4.412 ricette, 13.296 passi runtime e tredici passi fino a
  775.717,45 (−80,98%); la chiusura con tutte le soglie non riesce.
- Prova 33: passo orientato al massimo, 5.352 ricette e 16.146 passi runtime. Massimo
  77.463,347 (−90,01%) con tutte le soglie dichiarate rispettate. Hotwell però sale a
  931 kPa, non plausibile: il punto non è un candidato. Nuova console
  `eng/diagnostics/R3WideSearchObservation`, stessa fisica.
- Prova 34: ricerca con hotwell entro 30 kPa e feedwater-inventory entro 35 kPa, 3.762
  ricette e 11.338 passi runtime. Massimo 347.811,972 (−93,76%), punto plausibile. La
  ricerca si ferma su un gradino di circa 758 Pa del risolutore C4 in suction.
- Prova 35: suction sul ramo vicino al confine a pressione invariata e controllo dei
  rami nei checkpoint, 4.062 ricette e 12.232 passi runtime. Massimo 149.556,562
  (−57,00%). La ricerca si ferma sul limite termico.
- Prova 36: correzione con le potenze termiche misurate, 866 ricette e 2.614 passi
  runtime. Nessun miglioramento: un nodo della tabella di outlet accanto al centro rende
  imprecise le derivate termiche.
- Prova 37: chiusura termica esatta e limite di 20 W per i passi intermedi, 2 W per il
  punto finale; 3.102 ricette e 9.350 passi runtime. Massimo 69.628,164 (−53,44%);
  70.382,510 con tutte le soglie finali. Resta un surplus globale di circa 205 kW.
- Prova 38: surplus globale nel calcolo del passo e feedwater-inventory lontana dal
  gradino, 3.682 ricette e 11.090 passi runtime. Massimo 66.445,267 (−4,57%), surplus
  157,6 kW, hotwell a 13,4 kPa. La regola sui margini delle valvole risulta
  incompatibile con un residuo nullo.
- Prova 39: margini delle valvole e fascia del governor allargati solo nella ricerca,
  1.426 ricette e 4.294 passi runtime. Massimo 66.173,174 (−0,41%): il calcolo
  approssimato del passo non trova riduzioni che la programmazione lineare dimostra.
- Prova 40: passo da programmazione lineare certificata, 1.252 ricette e 3.772 passi
  runtime. Massimo 65.869,355 (−0,46%). Corretta la conclusione della prova 39 su
  expansion: il freno sono insieme i rami del resolver e la fascia del governor.
- Prova 41: cambi di ramo e governor allargato nella sola ricerca, 940 ricette e 2.834
  passi runtime. Massimo 65.837,468 (−0,05%). Corrette le derivate da un solo lato. I rami
  di hotwell e feedwater-inventory sono il limite di ebollizione: la stima della prova 40
  che li toglieva non era realizzabile.
- Prova 42: cinque partenze confrontate con una regola dichiarata, 2.686 ricette e 8.114
  passi runtime. Finale 66.013,843, sopra la prova 41. Corretta la conclusione sul minimo
  locale; individuato un salto di 500–800 Pa fra due formule del liquido.
- Prova 43: chiusura esatta delle pressioni di hotwell e feedwater-inventory e governor da
  28% nella sola ricerca, 3.412 ricette e 10.306 passi runtime. Massimo 61.197,845
  (−7,0%), surplus 130,6 kW, governor 29,176%, fuori dalla fascia ufficiale.
- Prova 44: chiusura delle pressioni estesa alla linea vapore, 1.938 ricette e 5.860 passi
  runtime. Massimo 59.819,938 (−2,3%), surplus 121,5 kW, governor 29,152%, fuori dalla
  fascia ufficiale.
- Prova 45: base completa anche allo scambio fra stop ed expansion, 778 ricette e 2.350
  passi runtime. Nessun passo accettato, massimo invariato; individuata la curvatura delle
  portate delle pompe di condensato e alimento.
- Prova 46: legge delle pompe nel calcolo del passo, 1.568 ricette e 4.736 passi runtime.
  Massimo 58.774,934 (−1,7%), surplus 116,3 kW, governor 29,128%, fuori dalla fascia
  ufficiale. Corretta la colonna della velocità della pompa di condensato.
- Prova 47: rientro obbligatorio nel limite termico, 1.184 ricette e 3.576 passi runtime.
  Massimo 54.614,663 (−7,1%), surplus 100,4 kW, governor 29,057%, fuori dalla fascia
  ufficiale. Individuato un errore nel modello dello scambio stop-expansion.
- Prova 48: scambio stop-expansion nei soli bilanci che ne dipendono, 3.514 ricette e 10.616
  passi runtime. Massimo 45.040,596 (−17,5%), surplus 71,3 kW, governor 28,924%, fuori dalla
  fascia ufficiale. Arresto dovuto alla pressione di outlet.
- Prova 49: pressione di outlet chiusa, 6.642 ricette e 20.080 passi runtime. Massimo
  11.630,658 (−74,2%), surplus 7,3 kW, governor 28,579%, fuori dalla fascia ufficiale.
  Raggiunto il bordo del dominio di misura.
- Prove 50 e 51: dominio centrato sul punto della prova 49. La 50 si ferma per un difetto della
  selezione, corretto nella 51: massimo 41,488, surplus circa 4 W, governor 28,550%, fuori dalla
  fascia ufficiale. Corretto il significato delle previsioni nella fascia ufficiale.
- Prove 52 e 53: rifinitura sui gradini di pressione e tolleranza del rotore di 1e-6 rad/s.
  Primo punto sotto il criterio: massimo 0,483, governor 28,550%, fuori dalla fascia ufficiale.
  La 52 si interrompe nella chiusura; la 53 la ripete e la completa. R3 resta RED.
- Prove 54 e 55: aumento imposto del governor con modello valido per ogni elemento in serie.
  Governor da 28,550% a 29,285%, nella fascia ufficiale, con massimo 936. R3 resta RED.
- Prova 56: prima radice osservata nella fascia ufficiale, massimo 0,366, governor 29,285%.
  Tre checkpoint soltanto; conferma di 100 passi non eseguita. R3 resta RED.
- Prova 57: conferma di 100 passi in tre esecuzioni identiche, massimo 0,388, ogni passo negli
  intervalli ufficiali. Candidato non integrato. R3 resta RED.
- Prova 58: sonda diagnostica di 120 s, 12.000 passi, zero violazioni dei limiti della qualifica
  breve. Residui fino a 6,89 dopo il passo 257. Candidato non integrato. R3 resta RED.
- Integrazione: nuovo candidato interno, non predefinito, con il punto delle prove 56–58; 100 passi
  identici alla prova 57. Suite ordinaria: 1.411 superati, zero fallimenti.
- Qualifica R3 61: baseline, composizione e determinismo 128/128; 12.000 passi senza violazioni.
  Il tentativo 60 non è valido per un difetto del test ed è conservato.
- Exact-V9, desktop e vecchie evidenze invariati; codice precedente archiviato per le riletture.
  M10 aperto.

## 2026-11-13

### Chiarezza del percorso R3 e revisione del manuale

- Esplicitati nel checkpoint i passaggi ancora necessari: modello accoppiato,
  radice dei 75 residui, conferme indipendenti, contratto d'integrazione coerente,
  qualifica di 120 secondi e revisione delle evidenze. Le riduzioni percentuali
  non sono percentuali di completamento di R3.
- Compattata la roadmap attorno alle consegne future; ricostruzione tecnica
  conservata in una sezione espandibile del checkpoint. Chiarito che i punti
  con condizioni non fluide modificate non rientrano implicitamente nel vecchio
  piano di seed che le manteneva fisse.
- Corretto il registro dei limiti che indicava ancora Exact @4 come desktop
  attuale e la riparazione come non ancora avviata: Exact-V9 resta produttivo,
  C4 è un'opzione distinta e R3 rimane aperto.
- Manuale italiano: chiariti il legame massa/energia/volume e il cambio di fase,
  le riserve separate del ritorno dell'acqua e la differenza fra conservazione
  globale e stazionarietà dei singoli nodi. Aggiornata la descrizione delle
  prove brevi senza promuoverle a equilibrio o nuovo stato iniziale.
- Aggiunte tre figure SVG accessibili, spiegate nel testo: inventari e stato
  del fluido, accumuli interni con bilancio globale nullo e riserve del ritorno
  dell'acqua. Revisione del rendering e controlli documentali; nessuna nuova
  simulazione, modifica produttiva o attivazione di C4.

## 2026-11-12

### Misura della leva energetica e sonda del dominio di exhaust

- Eseguita la prova 15 prevista dall'handoff: 22 ricette sane, nell'inviluppo
  e ripetibili entro ±2%, con capacità e limiti del condensatore registrati.
  Secanti entro il 2,22% del riferimento; al +2% la combinazione energia-coppia
  resta positiva, circa 0,412 MW.
- Dichiarata prima dell'acquisizione la sonda 16, limitata alla sola energia
  positiva di exhaust fino al 4%, con tutte le altre variabili fisse. Console
  separata con fixture del dominio; nessuna modifica a sorgenti produttive o test.
- Dodici ricette sane, nell'inviluppo e ripetibili: cambio di segno della
  combinazione fra +3,5% e +4%. Al +3,5% l'accumulo energetico del nodo è circa
  4,14 kW, ma la massa scende ancora di 0,1005 kg/s al primo checkpoint.
- La perdita di outlet resta −1,157 MW; la somma degli accumuli energetici
  fluidi diventa circa −0,920 MW. Il risultato non è un equilibrio né un nuovo
  box di ricerca. Handoff verso bilanci accoppiati e verifica dell'intero ciclo.
- Compilazione senza avvisi o errori; fixture, preflight, bilanci e replay
  PASS. Evidenze congelate, baseline e punto +2% riprodotti esattamente.
  R3 resta RED e M10 aperto.

### Bilanci accoppiati di exhaust e previsione della potenza globale

- Eseguita la prova 17 su massa ed energia di exhaust: quattro ricette,
  arresto iniziale per cambio di fase di hotwell. Il rifiuto è conservato.
- Dichiarata prima della prova 18 una riserva iniziale fissa di circa 10 g
  in hotwell. Su 24 ricette ripetibili, due aggiornamenti bilanciano exhaust
  al primo checkpoint: −8,37e-10 kg/s e −0,00212 W. Al primo Running restano
  +2,56e-6 kg/s e +6,33 W; nessuna conferma di 100 passi.
- Prova 19: dichiarato un dominio diagnostico per popolazione neutronica e
  temperature accoppiate. Otto ricette verificano due previsioni nuove entro
  l'1% della variazione richiesta. Il punto intero, +2,855786% di neutroni,
  annulla la potenza netta globale iniziale; al primo Running restano +284 W.
- Ricostruiti indipendentemente i bilanci energetici globali entro 0,01 W.
  Il massimo dei 75 residui originali resta 8.365.513,134, dominato da hotwell:
  il risultato locale e globale iniziale non è un equilibrio integrato.
- Console diagnostiche compilate senza avvisi o errori, fixture e replay
  PASS; 36 ricette e 122 passi runtime complessivi. Alberi produttivi e test
  invariati, suite ordinaria non rieseguita. Evidenze e rifiuti congelati.
- Aggiornati checkpoint, roadmap, handoff e decisioni: prossima attività,
  rimisurare il modello e le capacità attorno al nuovo punto diagnostico,
  prima di dichiarare la ricerca integrata. R3 RED, M10 aperto.

### Nuova base locale e prime previsioni attorno al punto diagnostico 19

- Prova 20: 260 ricette ripetibili, osservazione di tutte le capacità e
  recupero di 22 direzioni su 30. Il centro è limitato da expansion ai tre
  checkpoint; otto direzioni falliscono il confronto fra ampiezze.
- Prova 21: 196 ricette sulle otto direzioni mancanti, con ampiezze ridotte
  e vincolo del medesimo vincitore del centro. Recuperata la base di rango
  diagnostico 30: 28 direzioni centrali, incluse quelle di hotwell, e due
  unilaterali in suction. Le vecchie derivate non sono riutilizzate.
- Prova 22: otto ricette; due previsioni congelate prima della misura e
  conformi. Errore massimo circa 0,0330% sulle variazioni delle 81 righe
  pesate; capacità previste entro 8e-7 e expansion ancora limitante.
  Le proposte muovono a scala utile quattro direzioni del vapore.
- Il massimo diagnostico scende da 0,81043 a 0,79454, ma il massimo dei
  75 residui originali cresce da 8.365.513,134 a 8.369.112,639. Nessuna
  proposta accettata come aggiornamento di una ricerca integrata.
- Compilazione della console senza avvisi o errori, riusata senza modifiche
  nelle prove successive; fixture e replay PASS. Complessivamente 464
  ricette e 1.398 passi runtime; errore energetico globale sotto 0,0035 W.
  Produzione, test, payload C4 e vecchie evidenze invariati; suite ordinaria
  non rieseguita per queste aggiunte diagnostiche.
- Checkpoint, roadmap e handoff puntano ora a proposte sul massimo originale,
  con vincoli termici separati e verifica delle combinazioni di hotwell e
  feedwater. Nessun nuovo seed, R3 RED e M10 aperto.

### Proposte sul criterio originale, inviluppo e riserva di suction

- Prova 23: obiettivo sul massimo dei 75 residui originali, con vincoli
  termici e margini delle capacità separati. Passo al 25%: massimo
  7.917.982,871, −5,35%, con previsioni e controlli conformi. Il passo
  al 50% resta escluso per portata primaria e margine termico.
- Prova 24: ricavate e confrontate le derivate dei valori operativi sulle
  trenta direzioni; previsione interna del 10% all'inviluppo e margine
  termico di 10 W. Le due proposte rispettano inviluppo e limiti termici,
  ma cambiano fase in suction al primo Running: rifiuti conservati.
- Prova 25: dichiarata una riserva iniziale accoppiata di massa ed energia
  di suction, fino a +1e-6 ciascuna, entro le ampiezze già misurate. Nessun
  reintegro durante il runtime. Il passo completo riduce il massimo a
  6.578.689,455, −21,36%, con salute, fasi, inviluppo e limiti termici conservati.
- La previsione operativa della prova 25 manca però la soglia: errore massimo
  circa 0,0134 kg/s, pari al 6,71% dell'intervallo contro 1%. Il punto rimane
  diagnostico. Prossima attività: misura isolata della direzione accoppiata
  di suction e revisione del modello prima di altre proposte.
- Fixture, preflight, bilanci e replay PASS: 24 ricette e 78 passi runtime.
  Console riusata senza modifiche; produzione, test, payload C4 e vecchie
  evidenze invariati. Suite ordinaria non rieseguita. R3 RED, M10 aperto.

## 2026-11-11

### Indagine sull'equilibrio integrato R3

- Consolidati i confronti fisici ripetuti e gli esiti delle ricerche H2–H9, con contratti,
  budget, identità degli input e replay delle evidenze congelate. L'esecutore
  di batch è riutilizzato dai nuovi protocolli; la produzione resta Exact-V9.
- Confrontati minimo dei quadrati e minimo del massimo residuo; separati i
  certificati numerici dalla validità delle previsioni fisiche. Le scelte
  numeriche mantengono invariati box, scale e criteri di equilibrio.
- Ricostruiti i cambi di fase dell'hotwell lungo i quattro checkpoint. H8 ha
  portato il massimo residuo accettato a 3.337.270,068; la successiva diagnosi
  distingue qualità troncata, margine di volume e criterio energetico C4.
- Verificato il margine energetico locale sui 120 campioni dei Trial 6–8.
  Trial 9 ha confrontato sei ampiezze con 554 ricette ripetute. Trial 10 ha
  verificato una proposta favorevole al raggio 1e-5, poi usata come ingresso H9.
- H9 ha eseguito 476 ricette e accettato due aggiornamenti, arrivando a
  3.334.923,856. L'arresto conserva la colonna indisponibile della massa di
  control-out: le sonde ammesse cambiano fase all'ultimo checkpoint.
- Ricostruiti gli accumuli di energia dai trasferimenti registrati. I replay
  passano, ma nessuna radice o nuovo seed è qualificato: R3 resta RED e M10 aperto.

Specifiche, esiti e comandi sono raggiungibili dalle
[evidenze del checkpoint](docs/PROJECT.md#evidenze-e-verifiche).

### Revisione di sufficienza della famiglia H

- Riletti in unità fisiche i residui del punto iniziale e dei finali H4–H9: il
  massimo scalato scende da 7,85 a 3,33 milioni mentre la somma assoluta dei
  tassi di energia sale da 2,69 a 12,87 MW e la coppia netta da −0,9 a −166 N·m.
- Attribuiti i due squilibri iniziali allo spostamento di energia specifica di
  C4 a parità di stato bersaglio, entro lo 0,07% dei valori osservati.
- Risolto il modello lineare 75×24 senza vincoli di box: passi fino al 4,6%,
  sei coordinate oltre ±2% e 300–460 kW residui sulla linea vapore.
- Esito offline PASS, replay identico su Windows e Linux. Nessuna radice,
  famiglia o allargamento del box è qualificato: R3 resta RED e M10 aperto.
  La prossima attività è la diagnostica di sensibilità ai punti operativi non fluidi.

### Diagnostica della valvola di regolazione (preparata)

- Aggiunto l'esecutore di test per i punti operativi non fluidi e reso
  parametrico l'harness su sei grandezze, con valori predefiniti invariati.
  `tests/` passa da 410 a 411 file; i replay H4–H9 restano legati al commit precedente.
- Congelati specifica, contratto e runner della diagnostica: 22 ricette, colonna
  primaria a 1e-4, tre modelli lineari e soglie di classificazione dichiarate.
  Revisione statica PASS; compilazione, suite ordinaria ed esecuzione sono da fare.

### Diagnostica della valvola di regolazione (eseguita)

- CI ordinaria PASS con i 411 file di test: 1.560 test, 1.395 superati,
  165 espliciti esclusi, zero fallimenti; baseline delle evidenze correnti PASS.
- Eseguite le 22 ricette in un batch: tutte valide, ripetizioni identiche con
  gli hash di stato, baseline del modo 2 riprodotta, fasi invariate a ogni ampiezza.
  Da ±1e-3 l'uscita del regolatore lascia l'inviluppo 29,27–29,30%.
- La valvola sposta energia fra `stop-out` e `control-out`, circa 3,7 kW per
  1e-4, e la coppia del rotore; non agisce sui 1,157 MW di `outlet`. Colonna
  primaria utilizzabile, con deviazione dell'8,6% da quella a 1e-5.
- Con i pesi fisici il modello congiunto porta il massimo tasso di energia da
  302 a 209 kW, il 69%: esito `CONTROL-VALVE-NOT-MATERIAL-IN-LINEAR-MODEL`. La
  previsione richiede +2,9% di valvola e sette coordinate oltre ±2%, e sposta il
  massimo sull'hotwell; con le scale del contratto peggiora da 464 a 526 kW.
- Congelato il pacchetto con ricevuta; replay PASS. Nessuna famiglia, radice o
  seed è qualificato: R3 resta RED e M10 aperto.

### Sensibilità alle altre grandezze non fluide

- Preparati e committati prima dell'esecuzione specifica, contratto e runner
  per pompe di condensato e alimento, popolazione neutronica e temperature
  iniziali, senza modifiche a `src/` o `tests/`. Revisione statica PASS.
- Eseguite 102 ricette in tre batch: tutte valide e nell'inviluppo, ripetizioni
  identiche, baseline uguale a quella congelata della valvola. Un solo cambio di
  fase: pompa di alimento a +1e-2, su `feedwater-inventory` e hotwell.
- Le pompe spostano massa fra hotwell, `feedwater-inventory` e drum; popolazione
  e temperature agiscono solo sull'energia di `outlet`, con colonne pesate
  collineari (coseno 1,0000). Con gli inventari nessuna grandezza scende sotto il
  98% del massimo dei soli inventari; il residuo resta su `stop-out`, 295–314 kW.
- Esito congelato `NONFLUID-COMBINATION-MATERIAL-IN-LINEAR-MODEL`: il modello
  con tutte le colonne prevede 18 kW, il 6%, ma con passi fino a −6.077% sulla
  pompa di condensato e +2.136% sulla popolazione. È un artefatto della
  collinearità, non una motivazione fisica; replay PASS. R3 resta RED.
- Registrata la decisione di classificare i modelli lineari entro i limiti
  delle sonde, raggruppando le direzioni collineari.

### Revisione vincolata della combinazione non fluida

- Aggiunto un solutore ai minimi quadrati con limiti, a insieme attivo, con
  certificato KKT e sei casi analitici; confrontato fuori dal repository con
  il gradiente proiettato su 60 problemi casuali (eccesso massimo 1,4e-14).
- Committati specifica e contratto prima del calcolo: inventari entro ±2%,
  grandezze non fluide entro ±1e-2, nocciolo raggruppato e controllo separato.
- Con i soli inventari vincolati il massimo è 335 kW su `turbine-inlet`; con le
  grandezze non fluide sale a 357 kW, il 107%, in tutti i modelli. Certificati
  soddisfatti, raggruppamento ininfluente, nessuna chiamata all'impianto.
- Lungo la linea vapore restano 190–210 kW su `stop-out` e `control-out` e
  circa 350 kW su `turbine-inlet` qualunque sia la combinazione. Esito
  `NO-BOUNDED-NONFLUID-COMBINATION-MATERIAL-IN-LINEAR-MODEL`, congelato con
  replay PASS: la prossima attività è la revisione della legge di energia dello stadio.

### Ricostruzione della legge di energia dello stadio

- Individuata nel codice l'ipotesi: con il drenaggio della condensa lo stadio
  assegna a vapore e condensa le energie di `GetSaturationProperties`, sempre
  storiche, mentre il separatore del drum usa già il trasporto di fase della
  chiusura attiva. Lo stesso vale per la condensa del condensatore.
- Aggiunto un esecutore solo di test (`tests/` a 412 file) e committati
  protocollo e soglie prima dell'esecuzione; nessuna modifica a `src/`.
- La prima esecuzione è tecnicamente non valida: i provider sono stati valutati
  sullo stato di fine passo invece che su quello letto dallo stadio, e
  l'identità è fallita a 5e-8 contro 1e-9. Congelata come evidenza del difetto,
  con la relativa decisione ingegneristica; nessuna soglia è stata cambiata.
- La revisione 2 valuta i provider sugli ingressi registrati negli snapshot:
  esito `STAGE-ADMISSION-CLOSURE-INCOHERENCE-DEMONSTRATED`. Vapore e condensa
  coincidono esattamente con la saturazione storica (2.726,6 e 1.044,6 kJ/kg)
  invece che con la chiusura attiva (2.801,7 e 1.074,0 kJ/kg).
- Con le energie della chiusura attiva, a parità di stato, l'accumulo su
  `turbine-inlet` scende da 1,007 MW a 18,8 kW, l'1,9%. La miscela C4 del nodo
  coincide con le proprie proprietà di trasporto entro 1,7 J/kg; il condensatore,
  solo riportato, vale circa 6,3 kW. Replay PASS; R3 resta RED.
- CI ordinaria PASS con 412 file di test: 1.563 test, 1.397 superati, 166
  espliciti esclusi, zero fallimenti; baseline delle evidenze correnti PASS.

### Riparazione del trasporto di fase e verifica revisionata

- Corretto il piano del condensatore: invarianti legge e limiti termici, con
  portata ricalcolata dalle energie attive. Aggiunta la lettura di trasporto
  indicizzata dalla pressione e applicata a stadio e condensatore, nei quattro
  file produttivi previsti. Modalità storiche bit per bit e payload C4 preservati.
- Verificati fallback, ripartizione di massa, lavoro dello stadio, tre limiti
  di condensazione, conservazione, lookup C4 e assenza di allocazioni marginali.
- Migrato il controllo ordinario del CSV C4 pre-riparazione: dati storici
  autenticati e confrontati, raw e ripetibilità correnti preservati, nuova
  regressione della legge attiva. Nessun valore atteso storico aggiornato.
- Compilazione Release senza avvisi; suite completa PASS, 1.409 superati e
  167 espliciti esclusi. PASS anche contratto CI e baseline correnti Exact-V9.
  I log dei primi fallimenti sono conservati nel pacchetto della misura.
- Due ricette C4 identiche: accumulo turbine-inlet 18,963–19,465 kW, circa il
  2% del precedente MW. L'energia passa a valle; il punto grezzo non è una radice.
- Il primo protocollo richiedeva erroneamente stazionarietà della massa: il
  suo esito non conforme resta congelato. Adjudication 2 PASS sui medesimi dati,
  senza nuove chiamate, verificando accumulo contro ingressi meno uscite.
- Congelata la revisione coerente dell'obiettivo energetico: 125,0 e 74,8 kW
  nei due modelli lineari, rapporto 59,8%, con residui di massa non conformi.
  I precedenti massimi dei fit L2 non erano limiti inferiori del massimo.
- Riallineati handoff e diagramma alla nuova misura e alla prossima diagnosi.
  R3 resta RED, M10 aperto; nessuna attivazione produttiva C4 o installazione di seed.

### Diagnosi dei bilanci dopo la riparazione

- Aggiunta una console separata sotto `eng/diagnostics`, senza modificare
  `src` o `tests`: due ricette identiche, sei passi runtime totali. Gli hash
  degli stati completi coincidono con la precedente misura riparata.
- Ricostruiti 32,974 MW di calore verso outlet e il trasporto netto di
  34,011 MW, coerenti con −1,037 MW di accumulo. Verificati indipendentemente
  i bilanci di combustibile e struttura; il pacchetto distingue il trasporto
  netto inferito dalle singole portate corrette non osservate.
- Chiusi i bilanci di exhaust entro 1e-6 kg/s e 0,01 W: +0,956 MW e
  −0,1427 kg/s di accumulo. Limite del condensatore attribuito a UA,
  27,597 MW effettivi rispetto a 40 MW installati.
- Il confronto algebrico a stato fisso mostra che variare solo il raffreddamento
  non annulla insieme massa ed energia; non è una prova di impossibilità nel
  box. Compilazione, fixture e replay PASS. Prossimo passo: sonde accoppiate
  con la legge riparata; R3 resta RED e M10 aperto.

### Prime sensibilità accoppiate sul punto riparato

- Eseguite 82 ricette, entro 248 passi runtime, mediante console separata e
  senza modificare gli alberi produttivi o di test. Ripetizioni identiche;
  baseline e hash completi coincidono con la misura della riparazione.
- Tutte le ricette sono valide, 66 nell'inviluppo. Validate sei direzioni
  indipendenti; le sonde di pressure escono dall'inviluppo, l'energia di
  exhaust manca il limite di linearità, con scarto pesato del 25,1%.
- Inclusi i bilanci dei corpi termici: sorgente nucleare e temperature,
  quasi collineari osservando i fluidi, diventano distinguibili. La sonda
  nucleare-termica combinata coincide con la somma delle colonne entro lo
  0,037%, alla scala misurata. Nessuna proposta o ricerca eseguita.
- Compilazione, preflight, fixture e replay PASS; evidenza congelata. La
  prossima prova deve completare le direzioni mancanti mantenendo invariati
  inviluppo, scale e criterio di radice. R3 resta RED, M10 aperto.

### Raffinamento e misura estesa della base riparata

- Aggiunto un esecutore separato riutilizzabile per le sonde, con richieste,
  assembly e budget autenticati prima dell'istanziazione fisica. Alberi
  produttivi e di test invariati rispetto alla suite già verificata.
- Eseguite 70 ricette ripetibili, tutte sane e nell'inviluppo: recuperate le
  colonne di pressure con ampiezze ridotte e quella energetica di exhaust
  con accordo locale del 6,15% fra 3e-5 e 1e-4. Conservati tutti i confronti.
- Verificati i bilanci meccanici entro 1e-6 N·m; lo scarto delle sonde di
  exhaust proviene soprattutto dalla portata dello stadio, con lavoro ideale
  invariato. Misurata anche una direzione compensata di massa ed energia.
- Eseguite altre 362 ricette sulle trenta coordinate: tutte sane e ripetibili,
  334 nell'inviluppo, 43 punti sovrapposti con identici hash e residui.
  Selezionate 19 colonne, comprese tutte le sei grandezze non fluide.
- Restano sette colonne senza due scale nel ramo ammesso e quattro con
  disaccordo fra ampiezze. Il rango numerico 19 sulle colonne selezionate è
  diagnostico; nessuna famiglia, proposta o radice qualificata. Compilazione,
  fixture, preflight e replay PASS; entrambi i pacchetti congelati.
- Riallineati checkpoint, roadmap e handoff alle direzioni da costruire nei
  rami ammessi. R3 resta RED e M10 aperto.

### Base direzionale, prime proposte e limite di portata

- Eseguite 394 ricette ripetibili, tutte sane e 384 nell'inviluppo: recuperate
  nove direzioni, quattro mediante stencil unilaterali di secondo ordine.
  Coefficienti e vincoli del verso conservati, senza promuoverli a coordinate libere.
- Eseguite altre 114 ricette ripetibili, tutte sane e 110 nell'inviluppo:
  due direzioni accoppiate portano il rango numerico diagnostico a 30.
  Le due derivate cartesiane mancanti mantengono il proprio esito precedente.
- Eseguita la prima prova combinata, sei ricette: passi 0,25 e 0,50 di una
  proposta lineare vincolata, con ripetizioni identiche e controlli registrati
  rispettati. Entrambe le previsioni falliscono: errore relativo 14,734 e
  15,011 contro 0,10. Nessuna ricerca avviata o seed installato.
- Ricostruiti offline portata e coppia al primo passo: la legge sceglie il
  minimo fra capacità delle valvole, espansione e inventario. La baseline
  è quasi sul pareggio e le proposte cambiano vincitore. Le secanti miste
  non predicono la direzione composta; nessun nuovo difetto fisico dimostrato.
- Conservato il primo rifiuto della revisione, che richiedeva frazioni
  esattamente zero; il controllo corretto verifica ingressi effettivi identici
  in binary64. Codice, specifica, contratto e log originali congelati; nessuna
  nuova chiamata fisica per la revisione.
- Compilazione, fixture e replay PASS nei rispettivi ambiti. Handoff aggiornato
  verso l'osservazione di tutte le capacità e un modello del minimo lungo
  la ricetta. Alberi produttivi e di test invariati; R3 RED e M10 aperto.

### Capacità di portata a tutti i checkpoint

- Aggiunta la console diagnostica `R3CapacityObservation`, copia del runner
  riutilizzabile con il solo blocco `StageFlow`: posizioni effettive, portate
  delle valvole, portata comandata dello stadio e pressioni dello stesso passo.
  Il runner precedente e i suoi hash restano invariati.
- Ripetute le 38 richieste di origine, al massimo 116 passi runtime: le sei
  della prova 6 e le sonde centrali delle otto direzioni attive. Tutti i record,
  tolto il blocco aggiunto, coincidono con quelli congelati; ripetizioni identiche.
- Il minimo delle cinque capacità riproduce **esattamente in binary64** la
  portata comandata in tutte le 57 ricostruzioni; pressioni e leggi delle
  valvole senza scarti. Al primo passo è riprodotta l'attribuzione 7.
- La posizione effettiva della control coincide con l'uscita del governor
  ai tre checkpoint. Nella baseline vince stop al primo passo, poi control
  con margini di circa 5,9e-6 e 4,5e-6 kg/s; le due proposte restano nel ramo
  admission a tutti i checkpoint, con margini da 2,6e-3 a 5,6e-3 kg/s.
- Cinque delle otto direzioni attive cambiano vincitore fra i due segni a tutti
  i checkpoint, due solo al primo, una mai. Le secanti delle capacità sono
  descrittive; nessun modello, proposta o ricerca. R3 RED e M10 aperto.

### Modello offline del minimo delle capacità

- Aggiunta la revisione `r3-repaired-capacity-minimum-model9`, senza passi
  runtime. Ogni capacità è lineare nelle direzioni attive e nelle portate dei
  checkpoint precedenti; la portata è il loro minimo; le 81 righe rispondono
  alle direzioni e alle portate fino al proprio checkpoint.
- Stima dai soli 38 record congelati dell'osservazione 8, senza le proposte:
  somme delle sonde opposte per i termini di portata, differenze per quelli di
  direzione. Rapporto minimo fra valori singolari 0,0065.
- Proposte della prova 6 previste con errori relativi 1,78e-4 e 1,50e-4, contro
  14,734 e 15,011 del modello affine conservato; ramo admission previsto a tutti
  i checkpoint. Vincitori corretti nelle 16 sonde, errore massimo 1,65e-3;
  massimo 2,27e-4 escludendo una direzione alla volta.
- Coppia per unità di portata entro 3,3e-4 dalla relazione meccanica; risposta
  dell'inventario −0,5 entro 2,1e-3. Confronto dichiarato retrospettivo.
- Il primo replay è fallito per chiavi intere diventate stringhe nel JSON; il
  tentativo resta congelato come `00-original-*` e il contratto dichiara la
  correzione. Handoff verso proposte prospettiche. R3 RED e M10 aperto.

### Verifica prospettica del modello del minimo

- Aggiunta la prova `r3-repaired-minimum-proposals10`: 14 ricette ripetute, al
  massimo 44 passi runtime, con la console `R3CapacityObservation` invariata.
- Per ogni sequenza di vincitori un programma lineare sceglie il passo che
  minimizza il massimo delle 81 righe pesate, entro le ampiezze campionate e
  con margine di 1e-3 kg/s. Tre rami realizzabili: stop, admission, expansion.
  Previsioni, vincitori, margini e rapporti di cancellazione congelati prima
  della prima chiamata fisica.
- Sei previsioni su sei conformi alle frazioni 0,25 e 0,50: errore relativo
  massimo 4,7e-4 contro 0,10, vincitori corretti, errore di portata entro
  1e-7 kg/s, nessun cambio di fase o regime. Rapporti di cancellazione 0,08–0,13.
- Massimo delle righe pesate osservato da 1,157 a 1,056 nei rami stop e
  admission, come previsto. Massimo dei 75 residui originali circa 8,56
  milioni: nessuna radice, nessun seed, nessuna ricerca.
- Limiti: otto direzioni su 30; ramo control e sequenze miste non verificati.
  Handoff verso l'osservazione delle altre 22 direzioni. R3 RED e M10 aperto.

### Capacità di portata nelle altre 22 direzioni

- Aggiunta l'osservazione `r3-repaired-capacity-observation11`: 90 ricette
  ripetute, al massimo 272 passi runtime, console `R3CapacityObservation`
  invariata. Ripete le sonde congelate delle 18 direzioni centrali mancanti e
  il lato positivo, a scala selezionata e doppia, delle quattro unilaterali.
- Record identici alle origini tolto il blocco aggiunto; baseline uguale alla
  prova 8; minimo delle capacità esatto in 135 ricostruzioni su 135; guardie
  disponibili per tutte le sonde.
- 17 direzioni, incluse le quattro unilaterali, non cambiano la portata dello
  stadio né il vincitore. Cinque cambiano entrambi: control-valve, header:mass
  e stop-out:mass a tutti i checkpoint (fino a 1,8e-3 kg/s),
  control-out:raw-isobaric e steam:energy a un solo checkpoint.
- Nessun coefficiente stimato, nessuna proposta o ricerca. Handoff verso la
  ristima del modello sulle 30 direzioni. R3 RED e M10 aperto.

### Modello del minimo sulle 30 direzioni

- Aggiunta la revisione offline `r3-repaired-capacity-minimum-model12`, zero
  passi runtime: termini di portata stimati sulle 13 direzioni che la cambiano,
  risposta diretta per le altre 17, differenza in avanti per le unilaterali.
- Confronti con record non usati nella stima: proposte delle prove 6 e 10 e
  sonde doppie unilaterali, 12 su 12 conformi con errore massimo 2,4e-3;
  vincitori corretti in 26 sonde su 26.
- Aggiunta la prova `r3-repaired-minimum-proposals13`: 18 ricette ripetute, al
  massimo 56 passi runtime. Quattro sequenze ammesse (stop, admission, expansion
  e control–expansion–control); ogni passo muove 26 direzioni, 18 fra le 22
  aggiunte. Previsioni congelate prima della misura.
- Otto previsioni su otto conformi: errore relativo massimo 1,8e-3 contro
  0,10, vincitori corretti, nessun cambio di fase o regime. Primo ramo control
  e prima sequenza mista verificati.
- L'ottimo previsto entro le ampiezze campionate resta circa 0,955 anche con
  30 direzioni; residuo originale circa 8,56 milioni. Nessuna radice o ricerca.
  Handoff verso la dichiarazione di una ricerca a più passi. R3 RED e M10 aperto.

### Diagnosi del limite del passo

- Aggiunta la revisione offline `r3-repaired-step-limit14`, zero passi
  runtime: 30 programmi lineari certificati sul modello 12, in tre rami, con e
  senza vincoli di ramo, nelle ampiezze campionate e con limiti uniformi fino
  al 2%.
- Il limite a 0,955 viene da due righe del primo checkpoint: energia di
  exhaust (0,96 MW di accumulo) e coppia del rotore. La portata dello stadio le
  muove in proporzione fissa; la loro combinazione senza portata risponde
  quasi solo a exhaust:energy, 2,8 kW per ampiezza campionata.
- Limite inferiore calcolato a mano uguale all'ottimo certificato entro 4e-9
  nelle ampiezze campionate. In estrapolazione lineare: 0,39 MW al limite
  ereditato del 2%; 3,4% di exhaust:energy per annullare la combinazione.
- Nessuna ricerca dichiarata: la famiglia attuale non la giustifica finché la
  leva non è misurata alla scala del percento. Handoff verso quella misura.
  R3 RED e M10 aperto.

### Documentazione

- Riscritto il README intorno al simulatore e alle istruzioni d'uso; riscritto
  il manuale italiano con spiegazioni dei componenti, delle interazioni e dei diagrammi.
- Aggiunte al manuale dodici figure SVG in `docs/usermanual/figure/`: panoramica
  dell'impianto, criticità, periodo, barre, titolo e vuoto, pompa e circuito,
  coppie, sincronizzazione, xeno, treno di valvole, condensatore e soglie. Ogni
  figura ha introduzione, legenda e spiegazione; le curve qualitative sono dichiarate tali.
- Aggiunte altre sedici figure SVG per lettori di ogni livello: itinerari di
  lettura, dal clic alla risposta, accumuli, saturazione, calore dopo l'arresto,
  volume di controllo, corpo cilindrico, portate della turbina, lettura di uno
  strumento, passo dei comandi, memoria e reset, protezioni temporizzate,
  percorso di avviamento, mappa della schermata, assistenza e autorità, ordine
  della diagnosi. Valori e soglie verificati sul manuale e sul codice.
- Aggiunte al capitolo 5 del manuale 22 schede tecniche dei componenti: com'è
  fatto il componente reale e nel modello, volume e litri, contenuto e masse al
  punto iniziale, campo di funzionamento, semplificazioni e conseguenze di guasti
  e blocchi. Nuova introduzione con i mattoni del modello, la tabella dei volumi
  e il catalogo dei guasti; sette figure SVG (volumi in scala, mattoni, scala
  delle pressioni, calore nel nocciolo, riserva del corpo cilindrico, inerzia del
  rotore, condensatore in sezione). Valori dai parametri del profilo Exact-V9.
- Aggiunte alla roadmap sei proposte di miglioramento emerse dalle schede, in
  ordine di priorità: protezione di bassa portata principale, canale di livello
  separato per la protezione, allarme di squilibrio vapore-alimentazione,
  reintegro dell'inventario, prova di rigetto del carico, preriscaldo
  rigenerativo. Nessun impegno né modifica fisica; R3 e M10 invariati.
- Archiviati 74 documenti conclusi o superati, preservandone byte e SHA-256;
  separati 174 input esatti dei validatori dalla documentazione leggibile.
- Consolidati risultati e ripresa in `docs/PROJECT.md`, con handoff operativo.
  La roadmap mantiene consegne e condizioni future; gli indici collegano
  manuale, validazione, decisioni, evidenze e cronologia senza un nuovo file di stato.

## 2026-11-10 — Revisione numerica offline

- Ricostruito l'arresto della ricerca H limitata, usando traccia e Jacobiano congelati.
- Implementato il confronto locale scalato con casi numerici indipendenti.
  La discesa prevista dal modello non costituiva una prova di miglioramento
  fisico o di qualificazione del seed; R3 rimaneva RED.

Il [changelog precedente](docs/history/archives/README.md#snapshot-changelog-md)
è conservato integralmente nell'archivio documentale.
