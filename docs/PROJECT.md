# Progetto — stato corrente e handoff

Questa pagina mantiene risultato verificato e ripresa del lavoro. Il
[README](../README.md) descrive il simulatore, la [roadmap](ROADMAP.md) pianifica
le consegne e il [changelog](../CHANGELOG.md) conserva la cronologia.

## Stato corrente

Checkpoint del **1° gennaio 2027**.

- **Desktop:** usa la versione 10, l'impianto C4, con campo dichiarato 5–6 MWe ([ADR 0220](adr/0220-exact-v10-desktop-production-activation.md)). Exact-V9 resta selezionabile. Nelle prove qui sotto «candidato» indica lo stesso impianto prima dell'attivazione.
- **C4 riparata anche nel liquido:** il salto di pressione che aveva fermato la seconda prova R4 è chiuso
  ([riparazione 70](../eng/contracts/c4-liquid-seam-repair70.md)).
- **R3 superato di nuovo:** la riparazione sposta il punto di equilibrio. Il [nuovo punto](../eng/contracts/r3-seam-equilibrium71.md) ha
  superato la [qualifica 72](../eng/contracts/r3-confirmed-candidate-qualification72.md), 120 s a 5 MWe costanti. La
  [revisione 73](../eng/contracts/r3-confirmed-candidate-review73.md) è approvata.
- **R4 superato:** la terza prova ha completato la salita e un'ora di osservazione. Il
  [giudizio 76](../eng/contracts/r4-materiality-judgement76.md), con la ricerca IF97 corretta, è favorevole. La
  [revisione 77](../eng/contracts/r4-materiality-review77.md) è approvata.
- **R5 superato:** la C4 riparata supera il confronto con IF97 che Exact-V9 aveva fallito. La
  [revisione 81](../eng/contracts/r5-vr2-review81.md) è approvata.
- **VR3 accettato come non bloccante:** il solutore iodio-xeno riproduce il caso pubblicato. Ha un difetto numerico in una fascia
  strettissima di bassa potenza. La [revisione 85](../eng/contracts/vr3-iodine-xenon-review85.md) è approvata.
- **VR4 chiuso come mancanza non bloccante:** nessun impianto usa il modello di calore di decadimento. La
  [revisione 88](../eng/contracts/vr4-decay-heat-review88.md) è approvata.
- **VR5 deciso:** Exact-V9 non è adatto a cercare la causa della deriva; si usa il candidato C4 e R6 viene dopo. La
  [decisione 89](../eng/contracts/vr5-consolidated-decision89.md) è approvata. I numeri di VR1 sono ora archiviati e concordi.
- **P3-R1, causa della deriva:** causa confermata dalla prova integrativa 94, dopo un primo giudizio `INCONCLUSIVE` (92). Esito approvato:
  `COHERENT-SLOW-REDISTRIBUTION`, nella [revisione 95](../eng/contracts/p3r1-drift-confirm-review95.md).
- **R3 superato con il ricircolo riparato:** punto 103 confermato, residuo 0,0049 su un limite di 1; qualifica 104 senza violazioni in 12.000 passi. La [revisione 104](../eng/contracts/r3-confirmed-candidate-review104.md) è approvata.
- **R4 superato con il ricircolo riparato:** la deriva è sparita, 100,05 kg/s stabili dopo un'ora a 6 MWe invece di 195. La [revisione 105](../eng/contracts/r4-materiality-recheck105-review.md) è approvata.
- **R5 superato con il ricircolo riparato:** nessuna riga bloccante su 27.414; [revisione 106](../eng/contracts/r5-vr2-reentry106-review.md) approvata. **P3-R2 è concluso.**
- **Campo di potenza:** l'utente ha scelto di dichiarare 5–6 MWe ([documento 107](../eng/contracts/p4-power-range-planning107.md)).
- **Comando di carico riparato nel candidato:** la turbina segue la potenza richiesta e il sincronismo non si perde (angolo massimo 0,365 rad). R3 109, R4 110 e R5 111 conformi, revisioni approvate.
- **P4 superato:** manovra 5→6→5 MWe senza criteri mancati, due processi e ripresa identici (approvata la [revisione 113](../eng/contracts/p4-load-manoeuvre113-review.md)).
- **Condensatore riparato nel candidato:** dopo gli scatti e lo scarico a zero non si ferma più ([documento 115](../eng/contracts/r6-phase-a115.md)).
- **Pompa e comando di carico riparati nel candidato:** SCRAM automatico a pompa ferma; un solo obiettivo fino a 6 MWe per reattore e turbina ([documento 116](../eng/contracts/r6-phase-a116.md)).
- **Fase B di R6 eseguita:** comandi, R3, R4, P4 e R5 conformi, una esecuzione ciascuna ([revisione 123](../eng/contracts/r6-phase-b123-review.md)), approvata.
- **Fase C di R6 eseguita:** versione 10 predefinita, missione 5→6→5 completata in prova, interfaccia e manuale aggiornati; sessioni v4 e v9 precedenti rilette identiche.
- **Attivazione confermata** dall'utente il 1° gennaio 2027.
- **P5 eseguito:** sette tratte, circa 30 ore simulate, nessun criterio mancato ([revisione 125](../eng/contracts/m10-final-campaign125-review.md)), approvata. Ogni manovra lascia però un po' di vapore in più davanti alla turbina: provate quattro manovre consecutive.
- **P6 concluso:** interfaccia accettata, verifica cumulativa 23 su 23, CI verde e causa della prova settimanale trovata ([documento 126](../eng/contracts/m10-closure126.md)).
- **Candidato per la versione 11:** portata della turbina corretta, interno e non qualificato ([ADR 0221](adr/0221-cone-law-turbine-candidate.md)). Versioni 9 e 10 identiche a prima.
- **In pausa, non annullato:** il [contratto 128](../eng/contracts/turbine-candidate128.md) con le prove del candidato 11. Per scelta dell'utente viene prima l'interfaccia; si riprende dopo.
- **Nuova interfaccia:** tutte e dieci le schermate costruite, si aprono con `--nuova-interfaccia`; manca la prova a mano dell'utente ([stato e immagini](INTERFACCIA.md)).
- **Prossimo passo:** prova a mano della nuova interfaccia, con l'elenco in [Da dove si riprende](INTERFACCIA.md#da-dove-si-riprende).
- **M10 chiuso** il 2 gennaio 2027.

| Ambito | Stato verificato |
| --- | --- |
| Desktop ordinario | Versione 10 predefinita, missione `bounded-demand-following-5-6-5@1`; Exact-V9 e missione v3 invariati e selezionabili. |
| Candidato C4 | Metodo interno non predefinito, ricircolo riparato e punto 103: massimo dei residui **0,0049** su 100 passi, criterio ≤1; governor 29,285%. |
| Qualifica R3 | **PASS** revisionato (qualifica 72, revisione 73): 12.000 passi senza violazioni, solo a potenza costante. |
| Prova R4 64 | **Non superata**: 600 s a 5 MWe completi, salita interrotta. L'effetto dell'errore di pressione sulle portate non è stato valutato. |
| Prova R4 68 | **Non superata**: 600 s a 5 MWe completi, salita interrotta al passo 15.077. Effetto sulle portate non valutato. |
| Prova R4 74 | Percorso completo, 6,0046 MWe finali. Esito originale `R4-REFERENCE-GAP`: riferimento IF97 incompleto. |
| Giudizio R4 76 | **PASS** revisionato (revisione 77): rapporto massimo 0,0104, limite 0,1; impianto non rieseguito. |
| Confronto IF97 R5 | **PASS** revisionato (revisione 81): errore massimo 1,5% sugli stati visitati in R4; fino al 22,7% nel vapore molto surriscaldato, limite 25%. |
| Cinetica VR1 | `REFERENCE-CONCORDANT`: errore massimo 7,2e-9, limite 0,25%; numeri archiviati con il contratto 90. |
| Iodio e xeno VR3 | `VR3-BOUNDED-PENDING-REVIEW`: errore 1,3e-9 sul caso pubblicato; 0,024% vicino a velocità uguali, 0,29% nel punto peggiore trovato dopo. |
| Calore di decadimento VR4 | `REFERENCE-GAP-NO-CANONICAL-PRODUCTION-CONFIG`: potenza zero in Exact-V9, nel candidato e nelle altre 18 condizioni iniziali. |
| Chiusura C4 | Vapore riparato nella prova 67, liquido nella 70. Nel raccordo del liquido l'errore di pressione rispetto a IF97 è al massimo 9,7 kPa fino a 15 MPa. |
| Qualifica R3 con il nuovo ricircolo | **PASS** revisionato (qualifica 104, revisione 104): 12.000 passi senza violazioni. |
| Prova R4 105 | **PASS** revisionato (revisione 105): pompa fra 98,76 e 104,96 kg/s, 0,14 kg/s di variazione negli ultimi 30 minuti; effetto dell'errore di pressione fino allo 0,70%. |
| Confronto IF97 R5 106 | **PASS** revisionato (revisione 106): zero righe bloccanti su 27.414; stati visitati entro 1,45%. |
| Manovra P4 113 | **PASS** revisionato (revisione 113): angolo massimo 0,365 rad, 6,000 e 5,000 MWe finali, pressione ferma a entrambe le potenze. |
| Suite ordinaria | 1.483 superati, zero fallimenti, 184 espliciti non eseguiti. |

### Questioni aperte

- **Deriva durante la salita:** riparata nel candidato. A 6 MWe la portata resta a 100,05 kg/s dopo un'ora ([revisione 105](../eng/contracts/r4-materiality-recheck105-review.md)). Exact-V9 la conserva.
- **Vapore all'aspirazione:** nei primi 12 minuti dopo la salita c'è fino allo 0,08% di vapore in massa prima della pompa; il modello non simula la cavitazione.
- **Pozzo caldo nella discesa:** per undici minuti C4 dà fino a 3,5 kPa più di IF97, il 32%, oltre il 25% di R5. Effetto calcolato sulla portata sotto l'1%; accettato come limite dichiarato ([revisione 113](../eng/contracts/p4-load-manoeuvre113-review.md)).
- **Comando di carico in Exact-V9 e nel desktop:** il regolatore non insegue la potenza richiesta; una salita da 1 MWe fa perdere e riprendere il sincronismo ([documento 108](../eng/contracts/p4-load-control-design108.md)). Riparato solo nel candidato C4.
- **Potenza massima:** turbina e condensatore sembrano non permettere 10 MWe stabili, neanche con Exact-V9 ([documento 107](../eng/contracts/p4-power-range-planning107.md)). È un calcolo, non una misura.
- **Gradini di pressione di C4:** riparati con la [precisione 102](../eng/contracts/c4-mixture-precision102-review.md), da 0,003 a 0,000002 Pa.
- **Vapore molto surriscaldato:** oltre 30 K sopra la saturazione C4 sbaglia la pressione fino al 22,7%. L'impianto in R4 non ci arriva; per usarlo serve una tabella più fitta.
- **Xeno a bassa potenza:** quando xeno e iodio spariscono quasi alla stessa velocità il solutore perde cifre. Riguarda solo gli scenari sullo xeno; correzione rimandata alla prossima modifica di `src`.
- **Calore di decadimento:** assente in tutti gli impianti. Dopo uno spegnimento il calore è sottostimato; il modello va definito in M12.5.
- **Liquido vicino a 350 °C:** dove la tabella finisce restano salti di pressione fino a 1,5 MPa. L'impianto lavora a circa 280 °C.
- **Vapore sotto 0,005 MPa:** la tabella di C4 ha errori di pressione fino all'1,2%, anche fuori dal tratto riparato.
- **Test esplicito R1 di C4:** richiede stati identici alla vecchia chiusura. Dopo la riparazione 70 non è più un
  criterio applicabile al codice attuale; non fa parte della suite ordinaria.

Specifiche e ricevute sono raccolte nelle [evidenze](#evidenze-e-verifiche).

<a id="che-cosa-manca-per-chiudere-r3"></a>

## Come è stato chiuso R3

R3 verifica se la nuova chiusura acqua–vapore può essere composta nel runtime
senza perdere i contratti di salute, conservazione, controllo e identità.
L'accuratezza locale della proprietà e un punto sano per tre checkpoint
non bastavano a rispondere. La sequenza completata è questa:

| Passaggio | Risultato necessario | Situazione attuale |
| --- | --- | --- |
| 1. Rendere predittivo il modello accoppiato | Isolare la direzione massa/energia di suction e verificare nuove proposte con tutte le soglie dichiarate. | Completato per un passo attorno al punto 19: prova 26 spiega lo scarto, prova 27 conforme. |
| 2. Dichiarare la ricerca e trovare una radice | Motivare famiglia, incognite, limiti, budget e arresti; ottenere massimo assoluto dei **75 residui originali ≤1**, senza compensazioni fra nodi o checkpoint. | Radice osservata nella prova 56: massimo 0,366, nella fascia ufficiale, su tre checkpoint. |
| 3. Confermare la ricetta congelata | Tre ricette fresche indipendenti, identità ripetibile e **100 passi Running** ciascuna, cioè 1 s a 10 ms; residui e inviluppo verificati lungo la traiettoria prevista dal contratto. | Superato nella prova 57: tre esecuzioni identiche, massimo 0,378 ai passi campionati, ogni passo negli intervalli ufficiali. |
| 4. Integrare un candidato esplicito | Contratto d'integrazione coerente con la famiglia scelta, vettore congelato, 12 nodi risolti con fasi previste, due passi preparatori invariati da 10 ms, controllo breve di 100 passi e regressioni ordinarie. | Completato: metodo interno separato, 100 passi identici alla prova 57, suite ordinaria senza errori. Allora il desktop usava Exact-V9. |
| 5. Eseguire la qualifica R3 completa | Equivalenza canonical Exact-V9/baseline di confronto per **128 passi**, ripetizione deterministica del candidato per **128 passi**, poi **120 s / 12.000 passi** con inviluppo, ownership e conservazione conformi a ogni passo. | Conforme nella qualifica 61: 128/128, 128/128 e 12.000 passi senza violazioni. |
| 6. Revisionare l'esito restituito | Provenienza e artefatti completi, classificazione e revisione esplicita del PASS R3. | Completato nella revisione 62: R3 PASS. Non attiva C4 e non chiude M10. |

Il vecchio
[piano di seed](../eng/contracts/m10/M10_FINAL_VR2_R3_REFERENCE_CONSISTENT_SEED_INTEGRATION_PLANNING1.md)
manteneva fisse le condizioni non fluide di Exact-V9. Il nuovo candidato le cambia, con l'approvazione
dell'utente, sotto un [contratto proprio](../eng/contracts/r3-confirmed-candidate-integration59.md).
Il vecchio piano e il vecchio candidato C4 restano invariati.

Il [contratto della ricostruzione](../eng/contracts/m10/M10_FINAL_VR2_R3_EQUILIBRIUM_RECONSTRUCTION_PLANNING1.md)
esplicita residui e conferme; il
[contratto della qualifica breve](../eng/contracts/m10/M10_FINAL_VR2_R3_SHORT_EXACT_V9_EQUIVALENT_SHADOW_COMPOSITION_REQUALIFICATION_PLANNING1.md)
definisce i controlli ereditati del gate completo. Questi documenti conservano
i propri ambiti storici: la tabella riassume come sono stati soddisfatti,
senza riaprire un vecchio protocollo di esecuzione.

### Il problema da risolvere

Il trasporto di fase è stato corretto e serviva un punto in cui i bilanci dei singoli inventari
fossero insieme stazionari. La prova 56 lo ha trovato e R3 lo ha qualificato. Le prove seguenti
conservano il percorso e i rifiuti.

<details>
<summary>Ricostruzione tecnica delle prove, delle decisioni e dei rifiuti conservati</summary>

Le sezioni seguenti usano il presente del momento in cui furono scritte. Lo stato attuale è in apertura della
pagina.

### La ricerca in sintesi

Le percentuali misurano riduzioni del massimo dei residui, non l'avanzamento di R3. I risultati H9
appartengono alla legge di trasporto precedente. Le proposte
minimizzano direttamente il massimo dei 75 residui originali, con vincoli
termici e operativi separati. La prova 23 ottiene una riduzione del **5,35%**
con tutti i controlli conformi. La prova 25 misura una riduzione del **21,36%**,
con salute, fase e inviluppo conservati, ma manca la soglia di previsione
operativa. La prova 26 ne individua la causa: le due colonne separate di
suction appartengono a rami diversi del risolutore C4 e non si possono sommare.
La prova 27 usa la coppia misurata: riduzione del **21,36%** con tutti i
controlli e tutte le previsioni conformi. La prova 28 sposta il centro su quel
punto e rimisura la base: **30 direzioni su 30** disponibili. La prova 29 misura
il passo successivo: **−9,55%**, tutto conforme. La prova 30 mappa passi accoppiati più
ampi: il migliore ammissibile dà **−6,33%** in più; uno non ammissibile **−37,3%**.
La prova 31 è la prima ricerca a più passi: **−26,85%** in tre iterazioni, poi stallo.
La prova 32 accetta i passi intermedi sulla riduzione misurata: **−80,98%** in tredici
passi, fino a **775.717**. La prova 33 orienta il passo al massimo e arriva a
**77.463**, ma porta hotwell a **931 kPa**: il punto non è fisicamente plausibile.
La prova 34 riparte dalla 30 con hotwell limitato a 30 kPa: **347.812**, −93,76%.
La prova 35 porta suction oltre il gradino del risolutore: **149.557**, −57,00%.
La prova 36 corregge il passo con l'errore termico misurato ma non trova miglioramenti.
La prova 37 calcola esattamente le temperature dei solidi e scende a **69.628**.
La prova 38 riduce insieme residuo e surplus di energia: **66.445** e 157,6 kW.
La prova 39 allarga margini e governor ma si ferma a **66.173**: il limite è nel calcolo del passo.
La prova 40 usa il passo esatto e arriva a **65.869**: con i limiti attuali la discesa locale è quasi esaurita.
La prova 41 raggiunge **65.837**.
La prova 42 confronta cinque partenze e si ferma a 66.014: l'ostacolo è un salto di pressione fra due formule del liquido.
La prova 43 compensa quel salto e scende a **61.198**, con governor a 29,176%: sotto la fascia ufficiale.
La prova 44 chiude le pressioni anche sulla linea vapore e scende a **59.820**, governor a 29,152%.
La prova 45 recupera la base completa ma non accetta alcun passo: il massimo resta 59.820.
La prova 46 usa la legge delle pompe e scende a **58.775**, governor a 29,128%.
La prova 47 impone il rientro termico e scende a **54.615**, governor a 29,057%.
La prova 48 corregge il modello dello scambio e scende a **45.041**, governor a 28,924%.
La prova 49 chiude la pressione di outlet e scende a **11.631**, governor a 28,579%.
La prova 51 riparte da lì con il dominio centrato e scende a **41,5**, governor a 28,550%.
La prova 53 scende sotto il criterio: massimo **0,483**, governor a 28,550%, ancora fuori fascia.
La prova 55 riporta il governor nella fascia ufficiale, **29,285%**, con massimo **936**.
La prova 56 trova la radice nella fascia ufficiale: massimo **0,366**, governor **29,285%**.
La prova 57 la conferma per **100 passi** in tre esecuzioni identiche, massimo **0,388**.
La sonda 58 lo tiene per **120 s** senza violare alcun limite della qualifica breve R3.

| Riferimento della ricerca | Risultato |
| --- | --- |
| Base diagnostica | Prova 28, attorno al punto della prova 27: trenta direzioni, tutte centrali, con ampiezze ammesse distinte per segno. |
| Punto con il massimo più basso | Prova 56: massimo originale **0,366492**, sotto il criterio di 1 su tutti e tre i checkpoint, governor **29,285%**, surplus 0,04 W, tutte le soglie della ricerca rispettate. |
| Migliore punto interamente conforme | Prova 42, seconda partenza, candidato `held/b10/0.4`: massimo **67.879,896**, potenze termiche entro 0,7 W. Con governor fuori fascia la prova 43 arriva a 66.876,125. |
| Punti esclusi | Finali delle prove 31–33: hotwell sale fino a **931 kPa**, con exhaust a 8,8 kPa. Il massimo di 77.463 della prova 33 non è un riferimento. |
| Punto 25 con fasi conservate | Prova 25, passo completo: massimo originale **6.578.689,455**, riduzione del 21,36%, con salute, fase, inviluppo e limiti termici conservati. Previsione operativa non conforme: 6,71% dell'intervallo contro 1%. |
| Risposta di suction | Prova 26: previsione per ramo conforme in quattro sonde su cinque; la quinta, a +2e-6, esce dall'inviluppo ed è respinta. Previsione additiva non conforme in tutte. |

### Dal trasporto riparato alle prime diagnosi

Lo stadio usava energie di vapore e condensa storiche mentre il fluido era
risolto da C4. Ora le ricava dal provider della chiusura attiva, indicizzato
dalla pressione. Le modalità storiche conservano le proprietà bit per bit;
lo stesso principio viene applicato alla condensa del condensatore.

La misura reale conferma la correzione locale. L'accumulo di turbine-inlet è
18,963 kW al primo passo preparatorio, 19,224 kW al post-seed e **19,465 kW**
al primo Running, rispetto ai precedenti 1.006,560 kW. Tutti e tre rispettano
il limite dichiarato del 10%. Le energie registrate coincidono con quelle C4.

L'energia viene trasferita a valle: al primo Running `exhaust` accumula circa
955,9 kW e `outlet` perde circa 1.037,0 kW. La nuova diagnosi ne ricostruisce
i bilanci, ma il punto resta fuori equilibrio. Tre checkpoint nell'inviluppo
non sostituiscono le conferme di 100 passi o la qualificazione R3.

```mermaid
flowchart LR
    A["Trasporto C4 coerente"] --> B["Accumulo ingresso turbina ridotto"]
    B --> C["Energia trasferita a valle"]
    C --> D["Bilanci ricostruiti: punto ancora non stazionario"]
```

La figura spiega il significato della riparazione: correggere la proprietà
del trasporto rimuove lo scarto strutturale all'ingresso, mentre gli altri
inventari devono ancora trovare un punto stazionario con la nuova legge.

### Che cosa spiega la nuova diagnosi

La console diagnostica separata ha acquisito due volte la stessa ricetta:
due passi preparatori e un Running per ripetizione, sei passi complessivi.
Gli hash dello stato completo prima e dopo Running coincidono con la misura
precedente; coincidono anche i dodici inventari e le due ripetizioni.
Nessun file produttivo o di test è cambiato durante questa diagnosi.

| Nodo | Bilancio al primo Running | Significato |
| --- | --- | --- |
| `outlet` | Calore ricevuto 32,974 MW; trasporto energetico netto uscente 34,011 MW; accumulo −1,037 MW. | Il calore comprende 6,594 MW diretti e 26,380 MW ceduti da combustibile e struttura. |
| `exhaust` | Energia entrante 30,899 MW; uscente 29,943 MW; accumulo +0,956 MW. | Lo stadio e il condensatore trasportano energie specifiche diverse. |
| `exhaust`, massa | Ingresso 13,0280 kg/s; condensazione 13,1707 kg/s; accumulo −0,1427 kg/s. | L'energia cresce mentre la massa diminuisce: entrambi i bilanci devono essere soddisfatti. |

Il calore di `outlet` è ricostruito dalle sorgenti dei canali e dagli scambi
fra corpi termici e fluido. I bilanci indipendenti di combustibile e struttura
chiudono entro 0,01 W; i loro accumuli sono circa −2,04 e −1,02 kW.
L'analisi congelata ricava il trasporto netto di `outlet` per differenza dal
suo accumulo. In questo specifico passo la correzione idraulica non è scattata:
anche il calcolo con le portate registrate, 100,0477 e 99,9646 kg/s, e le
entalpie iniziali ricostruisce lo stesso trasporto entro 0,01 W. Questo
controllo non si estende automaticamente ai passi con correzione attiva.

Sul condensatore il limite effettivo è **27,597 MW**, imposto dalla superficie
di scambio UA, mentre la capacità installata è 40 MW. I bilanci di `exhaust`
chiudono entro 1e-6 kg/s e 0,01 W. Il fluido entrante porta 2,372 MJ/kg;
il condensatore preleva dal nodo 2,273 MJ/kg. Questa differenza descrive
un nodo non stazionario e non dimostra da sola un altro difetto di modello.

```mermaid
flowchart LR
    S["Sorgenti e corpi termici"] -->|"32,974 MW"| O["outlet: -1,037 MW"]
    O -->|"34,011 MW netti"| P["Trasporto del primario"]
    T["Scarico turbina"] -->|"30,899 MW; 13,0280 kg/s"| E["exhaust: +0,956 MW; -0,1427 kg/s"]
    E -->|"29,943 MW; 13,1707 kg/s"| C["Condensatore: limite UA"]
```

Il diagramma mostra due bilanci locali, non un collegamento diretto fra
`outlet` e lo scarico turbina. Le differenze fra entrate e uscite spiegano
gli accumuli. A stato e ingresso della turbina fissi, il solo raffreddamento
non può annullare insieme i due accumuli di `exhaust`: bilanciare la massa
lascerebbe +1,280 MW, mentre bilanciare l'energia darebbe −0,563 kg/s.
Sono confronti algebrici, non nuovi punti operativi o una prova di impossibilità
nel box di ricerca. Anche aumentare soltanto la temperatura del combustibile
sposterebbe il deficit da `outlet` al corpo termico: il prossimo confronto
deve osservare insieme inventari, sorgente nucleare e scambi termici.

### La base attuale e la sua verifica

Le prove precedenti hanno distinto sorgente nucleare e trasferimenti termici,
recuperato le sensibilità di pressure ed exhaust e selezionato 19 colonne
cartesiane su 30. Il confronto dei rami ha poi eseguito 394 ricette ripetibili,
tutte sane, 384 nell'inviluppo, portando le direzioni disponibili a 28.
Altre 114 ricette ripetibili, tutte sane e 110 nell'inviluppo, hanno misurato
le direzioni accoppiate che completano la base direzionale.

| Tipo di direzione | Contenuto e vincoli |
| --- | --- |
| 24 direzioni centrali isolate | Inventari e tutte le sei grandezze non fluide, ammesse ai due segni alle scale selezionate. |
| Quattro direzioni unilaterali | Massa ed energia di hotwell e suction, nel verso positivo. I coefficienti restano non negativi. |
| Due direzioni accoppiate | Control-out con massa ed energia compensate nella pressione grezza; turbine-inlet a energia interna specifica costante. Non validano le due derivate cartesiane precedentemente mancanti. |

Il rango numerico diagnostico è 30, con soglia 1e-8 dopo normalizzazione.
Questo non dimostra fattibilità del cono, accuratezza di una somma di direzioni
o sufficienza della famiglia. La sonda nucleare-termica iniziale, conforme
entro lo 0,037%, rimane una verifica della propria direzione alla scala misurata.

### Perché non parte ancora la ricerca

La prima prova combinata ha ottimizzato il modello lineare delle 81 righe
diagnostiche entro le ampiezze campionate, mantenendo non negativi i quattro
coefficienti unilaterali. Il passo intero non è stato eseguito: si sono misurate
solo le frazioni 0,25 e 0,50, ripetute due volte, più due baseline.

Entrambe le proposte restano sane, nell'inviluppo e negli stessi regimi
registrati. **Entrambe falliscono la previsione**: errore relativo 14,734 e
15,011, contro il limite 0,10. Il denominatore è la variazione prevista di
tutte le 81 righe, non il residuo iniziale. La riduzione del massimo originale
da 8.582.400,421 a circa 8.464.496,729 nel secondo passo non qualifica una radice.

| Primo passo preparatorio | Variazione di coppia prevista | Variazione osservata |
| --- | --- | --- |
| Frazione 0,25 | −0,239 N·m | −3,397 N·m |
| Frazione 0,50 | −0,478 N·m | −6,795 N·m |

La revisione offline ricostruisce questa differenza già al primo passo.
La legge produttiva sceglie la portata minima fra le capacità di stop,
control, admission, espansione e inventario. Nella baseline vince stop,
con un margine di circa 9,65e-8 kg/s rispetto alla capacità successiva;
nelle due proposte vince admission. Le secanti usate dal modello possono
quindi attraversare vincitori diversi e la loro somma affine non conserva
la legge del minimo. Questo confine non era incluso nei regimi registrati.

```mermaid
flowchart LR
    S["Capacità stop"] --> M["Minimo delle capacità"]
    C["Capacità control"] --> M
    A["Capacità admission"] --> M
    E["Espansione e inventario"] --> M
    M --> V["Portata effettiva e frazione di vapore"]
    V --> T["Lavoro dello stadio e coppia"]
```

Il diagramma mostra il tratto della legge che manca al modello affine:
variare un ingresso può cambiare quale capacità determina l'uscita.
La ricostruzione del minimo e della coppia riproduce le misure entro
1e-9 kg/s e 1e-6 N·m. L'attribuzione offline riguardava solo il primo passo
preparatorio; non dimostra un nuovo difetto fisico e non qualifica ancora
un modello a tratti.

### Le capacità lungo tutta la ricetta

La prova 8 ha ripetuto le 38 richieste di origine con una console che legge
dagli snapshot dello stesso passo le posizioni effettive e le portate delle
tre valvole, oltre alla portata comandata dello stadio. Resolver e rete del
vapore valutano lo stesso stato comandato. Ogni record coincide con quello
congelato, tolto il blocco aggiunto; il minimo delle cinque capacità riproduce
**esattamente** la portata comandata in tutte le 57 ricostruzioni.

| Ricetta | Primo passo | Post-seed | Primo Running |
| --- | --- | --- | --- |
| Baseline | stop, margine 9,65e-8 kg/s; quattro capacità entro 1e-6 | control, 5,93e-6 kg/s | control, 4,49e-6 kg/s |
| Proposta 0,25 | admission, 2,62e-3 kg/s | admission, 2,76e-3 kg/s | admission, 2,67e-3 kg/s |
| Proposta 0,50 | admission, 5,24e-3 kg/s | admission, 5,60e-3 kg/s | admission, 5,51e-3 kg/s |

In queste ricette la posizione effettiva della control coincide con l'uscita
del governor: il limite di corsa non interviene. Le due proposte restano in un
solo ramo, distinto da quello della baseline. Fra i due segni delle sonde
attive, cinque direzioni su otto cambiano vincitore a tutti i checkpoint, due
soltanto al primo e `outlet:energy` mai. L'inventario non vince in alcun caso.

Il bilancio di massa dei nodi intermedi spiega perché il pareggio non è
accidentale. Con il drenaggio dell'umidità lo stadio preleva da turbine-inlet
l'intera portata comandata. In un punto stazionario, senza altri flussi su
quei nodi, le tre valvole portano quindi la stessa portata dello stadio:
le loro capacità coincidono con il minimo. Una radice si troverebbe sul
pareggio. È una deduzione dalle equazioni, non una misura di una radice.

### Un modello che conserva il minimo

La revisione 9, offline e senza passi runtime, linearizza separatamente ogni
capacità ai tre checkpoint e prende il minimo in ordine dal primo passo. Ogni
riga risponde alle direzioni e alle portate comandate fino al proprio
checkpoint: la sua derivata dipende quindi dalla capacità che vince. I
coefficienti di portata si stimano dalle somme delle sonde opposte, che
contengono il salto del minimo; quelli di direzione dalla loro differenza.
Le proposte non entrano nella stima.

| Confronto | Modello affine della prova 6 | Modello del minimo |
| --- | --- | --- |
| Proposta 0,25 | Errore 14,734 | Errore 1,78e-4; ramo admission previsto a tutti i checkpoint |
| Proposta 0,50 | Errore 15,011 | Errore 1,50e-4; ramo admission previsto a tutti i checkpoint |
| 16 sonde delle direzioni attive | Secanti fra vincitori diversi | Vincitori corretti in tutte; errore massimo 1,65e-3 |
| Stima senza una direzione alla volta | — | Errore massimo sulle proposte 2,27e-4 |

La portata prevista dista al massimo 9,5e-7 kg/s da quella osservata nelle
proposte. Due controlli strutturali sono indipendenti dalla stima. Il
coefficiente fra coppia e portata coincide entro 3,3e-4 relativo con
`qualità × lavoro ideale × efficienza / ω`. La capacità di inventario risponde
alle portate precedenti con −0,5 entro 2,1e-3, come impone la legge di metà
inventario per passo. Il rapporto di cancellazione è circa 0,93: i contributi
delle direzioni quasi non si elidono.

Il risultato spiega il fallimento della prova 6 senza riscriverlo. Restano
limiti precisi:
- il confronto è retrospettivo, perché la forma del modello è stata provata
  sugli stessi record prima del contratto;
- sono modellate solo le otto direzioni attive;
- le somme di portata dei tre checkpoint sono quasi collineari (rapporto fra i
  valori singolari 0,0065), quindi i singoli coefficienti incrociati non sono
  affermazioni fisiche.

Il primo replay è fallito per le chiavi intere di un dizionario serializzato in
JSON. Quel tentativo resta congelato nel pacchetto.

### La prima verifica prospettica

La prova 10 usa il modello per scegliere proposte nuove e ne congela le
previsioni prima di misurarle. Dentro una sequenza di vincitori fissata il
modello è affine: per ciascuna delle 125 sequenze un programma lineare cerca
il passo che minimizza il massimo delle 81 righe pesate, con ogni coefficiente
entro l'ampiezza campionata e il vincitore in vantaggio di almeno 1e-3 kg/s.
Tre sequenze sono realizzabili, con vincitore costante stop, admission ed
expansion. Di ciascun passo si misurano le frazioni 0,25 e 0,50, ripetute:
14 ricette con le baseline, al massimo 44 passi runtime.

| Ramo | Frazione | Errore relativo | Massimo pesato previsto | Massimo pesato osservato |
| --- | ---: | ---: | ---: | ---: |
| stop | 0,25 | 4,2e-4 | 1,10626 | 1,10626 |
| stop | 0,50 | 3,5e-4 | 1,05590 | 1,05589 |
| admission | 0,25 | 3,6e-4 | 1,10626 | 1,10626 |
| admission | 0,50 | 4,7e-4 | 1,05590 | 1,05589 |
| expansion | 0,25 | 1,0e-4 | 1,15662 | 1,15662 |
| expansion | 0,50 | 1,1e-4 | 1,15662 | 1,15662 |

Tutte e sei le previsioni sono conformi: vincitori osservati uguali ai
previsti a ogni checkpoint, nessun cambio di fase o di regime, errore di
portata entro 1e-7 kg/s. Il criterio era severo, perché la variazione prevista
è solo l'8–13% della somma dei contributi delle singole direzioni. La baseline
coincide con il record congelato della prova 8 e le ripetizioni sono identiche.

Per la prima volta un passo previsto migliora la misura: il massimo delle
righe pesate scende da 1,157 a 1,056 nei rami stop e admission. Il massimo dei
75 residui originali resta però circa 8,56 milioni, contro 8,58: non è una
radice né un avvicinamento sufficiente. Limiti:
- otto direzioni su 30; con queste il modello prevede al più circa 0,955;
- il ramo control e le sequenze miste non hanno un passo con il margine
  richiesto e non sono verificati;
- sono misurate solo frazioni del passo, entro le ampiezze campionate.

### Le capacità nelle altre 22 direzioni

L'[osservazione 11](../eng/contracts/r3-repaired-capacity-observation11.md)
ripete, con la stessa console, le sonde congelate delle 22 direzioni che la
prova 8 non copriva: 90 ricette, al massimo 272 passi runtime. Per le quattro
direzioni unilaterali ripete solo il lato positivo, alla scala selezionata e a
scala doppia; le sonde negative cambiano la fase di hotwell o suction. Non
stima alcun coefficiente.

Ogni record coincide con la propria origine congelata, tolto il blocco
aggiunto; la baseline coincide con quella della prova 8. Il minimo delle
capacità riproduce la portata comandata esattamente in 135 ricostruzioni su
135. Tutte le sonde restano sane, nell'inviluppo, nelle stesse fasi e regimi.

| Gruppo | Direzioni | Effetto sulla portata dello stadio |
| --- | --- | --- |
| Non cambiano la portata | 17: pompe, drum, feedwater, hotwell, suction, pressure, neutroni, temperature, massa di outlet e di steam | Variazione esattamente zero ai tre checkpoint; stesso vincitore della baseline. Capacità variate al più di 3,8e-6 kg/s. |
| Cambiano portata e vincitore ovunque | control-valve, header:mass, stop-out:mass | Fino a 1,3–1,8e-3 kg/s. |
| Cambiano portata e vincitore a un checkpoint | control-out:raw-isobaric (primo), steam:energy (ultimo) | 1,5e-6 e 3,4e-6 kg/s. |

Le quattro direzioni unilaterali stanno tutte nel primo gruppo, e la loro
differenza seconda delle capacità è zero: entro tre checkpoint non toccano il
limite di portata. Il loro trattamento a parte si riduce quindi alla risposta
diretta sul lato ammesso. Alla baseline il margine fra stop e control è circa
9,7e-8 kg/s al primo checkpoint e 4–6e-6 kg/s ai successivi: per questo sonde
piccole bastano a cambiare vincitore.

Sono differenze descrittive, non derivate. Il modello resta quello delle otto
direzioni finché non viene ristimato e verificato con proposte nuove.

### Il modello sulle 30 direzioni e la sua verifica

La [revisione 12](../eng/contracts/r3-repaired-capacity-minimum-model12.md)
ristima offline il modello, con la stessa forma, su tutte le direzioni. Le 13
che cambiano la portata stimano insieme i termini di portata. Le altre 17
entrano con la sola risposta diretta: differenza centrale per 13, differenza
in avanti per le quattro unilaterali. Nessuna proposta entra nella stima.

| Confronto retrospettivo | Esito |
| --- | --- |
| Vincitori nelle 26 sonde che stimano i termini di portata | 26 su 26 |
| Sonda a scala doppia delle quattro unilaterali, non usata nella stima | Errore massimo 2,4e-3 |
| Due proposte della prova 6 | Errori 1,5e-4 e 1,2e-4 |
| Sei proposte della prova 10 | Errore massimo 6,4e-4 |
| Parte non lineare delle 13 direzioni centrali senza termine di portata | Al più 1,9e-3 della parte lineare |

La [prova 13](../eng/contracts/r3-repaired-minimum-proposals13.md) lo verifica
con proposte nuove. Usa la regola della prova 10, ma prende il vertice del
programma primario senza ridurre il numero di direzioni: ogni passo muove 26
direzioni, 18 delle quali fra le 22 aggiunte, quasi tutte al limite
dell'ampiezza. Le sequenze ammesse sono quattro. Tre hanno vincitore costante
(stop, admission, expansion). La quarta, control–expansion–control, peggiora
il massimo previsto: è stata misurata lo stesso, perché è il primo passo
ammesso con il ramo control e con una sequenza mista.

| Sequenza | Frazione | Errore relativo (soglia 0,10) | Massimo pesato previsto | Osservato |
| --- | ---: | ---: | ---: | ---: |
| stop | 0,25 | 3,3e-4 | 1,10626 | 1,10624 |
| stop | 0,50 | 4,6e-4 | 1,05590 | 1,05581 |
| admission | 0,25 | 1,8e-3 | 1,10626 | 1,10624 |
| admission | 0,50 | 1,8e-3 | 1,05590 | 1,05581 |
| expansion | 0,25 | 2,0e-4 | 1,10626 | 1,10624 |
| expansion | 0,50 | 4,1e-4 | 1,05590 | 1,05582 |
| control–expansion–control | 0,25 | 1,2e-4 | 1,20505 | 1,20506 |
| control–expansion–control | 0,50 | 1,9e-4 | 1,48977 | 1,48965 |

Tutte e otto le previsioni sono conformi: vincitori osservati uguali ai
previsti, nessun cambio di fase o regime, errore di portata entro 8e-7 kg/s,
ripetizioni identiche. Limiti:
- le 22 direzioni aggiunte non migliorano l'ottimo previsto, che resta circa
  0,955: il massimo dei 75 residui originali osservato resta circa 8,56
  milioni, nessuna radice;
- i coefficienti unilaterali sono zero in tutti i passi: quelle direzioni non
  sono verificate in combinazione;
- un solo passo per sequenza, solo frazioni, entro le ampiezze campionate.

### Che cosa limita il passo

La [revisione 14](../eng/contracts/r3-repaired-step-limit14.md) cerca offline
la causa del limite a 0,955. Nelle righe pesate le energie sono in MW e la
coppia in N·m. Alla baseline il nodo exhaust accumula circa 0,96 MW e la
coppia del rotore è quasi in equilibrio.

La portata dello stadio muove le due righe insieme, in proporzione fissa:
2,32 MW e 1.337 N·m per kg/s. Ridurre l'accumulo di exhaust con la portata
sbilancia quindi la coppia, in qualunque ramo. La combinazione «energia di
exhaust meno 0,00173 volte la coppia» non dipende dalla portata né dalla
sequenza di vincitori. La muove quasi soltanto la direzione `exhaust:energy`
(99% dell'effetto disponibile), con circa −28 MW per unità di coordinata:
2,8 kW alla sua ampiezza campionata di 1e-4.

| Limiti sui coefficienti | Ottimo certificato | Limite inferiore dalla combinazione |
| --- | ---: | ---: |
| Ampiezze campionate | 0,9552 | 0,9552 |
| 0,1% uniforme | 0,930 | 0,929 |
| 0,5% uniforme | 0,817 | 0,815 |
| 1% uniforme | 0,676 | 0,673 |
| 2% uniforme, limite ereditato | 0,394 | 0,388 |

Il limite è lo stesso nei tre rami verificati e senza vincoli di ramo; i
moltiplicatori duali indicano sempre le stesse due righe. Nelle ampiezze
campionate il limite calcolato a mano coincide con l'ottimo entro 4e-9. Per
annullare la combinazione servirebbe, per estrapolazione lineare, una
coordinata di exhaust:energy del 3,4%: oltre il limite ereditato del 2% e 342
volte la più grande ampiezza misurata. Le sei sonde congelate di quella
direzione danno secanti fra −28,06 e −28,02: lineare, ma solo fino a 1e-4.

Lettura prudente:
- dentro le ampiezze campionate il limite è una proprietà del modello
  verificato; oltre è un'estrapolazione lineare, non una previsione;
- allargare soltanto le ampiezze non basta, in estrapolazione, entro il 2%;
- la diagnosi riguarda le 30 direzioni della famiglia attuale. Il lato di
  raffreddamento del condensatore, dove il limite attivo è la superficie UA,
  non ne fa parte e non è stato esaminato.

### La leva misurata e il suo dominio

La prova 15 misura soltanto l'energia interna di exhaust, ai due segni fino
al limite precedente del 2%: 22 ricette, tutte sane, nell'inviluppo e identiche
nelle ripetizioni. La secante della combinazione del primo checkpoint resta
entro il 2,22% del riferimento della revisione 14. A +2% la combinazione
vale ancora +0,4116 MW: quella singola leva non la annulla nel punto misurato.

La prova 16 dichiara quindi una **eccezione diagnostica per il solo inventario
energetico positivo di exhaust**, fino al 4%, con tutte le altre variabili
alla baseline. Non cambia i vecchi box o i parametri fisici. Una console
separata rifiuta variazioni di qualunque altra coordinata; le fixture
verificano questo vincolo prima di ogni passo runtime. Le dodici ricette
sono tutte sane, nell'inviluppo e ripetibili, con fasi e regimi conservati.
Il punto +2% e la baseline coincidono con la prova 15. Restano attivi il
limite termico di condensazione e lo scambio UA.

| Variazione di energia di exhaust | Combinazione del primo checkpoint | Accumulo energetico del nodo | Accumulo di massa del nodo |
| --- | ---: | ---: | ---: |
| +2% | +0,4116 MW | +410,8 kW | −0,1198 kg/s |
| +3% | +0,1400 MW | +138,8 kW | −0,1073 kg/s |
| +3,5% | +0,0055 MW | +4,14 kW | −0,1005 kg/s |
| +4% | −0,1275 MW | −129,0 kW | −0,0933 kg/s |

Il cambio di segno fra +3,5% e +4% è osservato, ma riguarda una sola
combinazione di energia e coppia. Non è una radice dei 75 residui: la massa
di exhaust continua a diminuire e outlet mantiene −1,157 MW al primo passo.
La somma dei tassi di energia dei dodici inventari fluidi passa da circa
+0,0005 MW nella baseline a −0,920 MW al punto +3,5%. La sorgente nucleare
iniziale resta 32,971 MW; il condensatore rigetta circa 0,921 MW in più.
Correggere il solo ricevitore sposta quindi il bilancio del ciclo e non
autorizza a installare il punto o ad allargare automaticamente la ricerca.

La decisione è continuare la ricostruzione degli inventari, esaminando
insieme massa ed energia di exhaust e il bilancio energetico complessivo.
Non si introduce una compensazione del raffreddamento o dei controllori.
Un eventuale nuovo dominio di ricerca richiederà una motivazione distinta
e un modello rimisurato nel nuovo punto.

### Dal bilancio di exhaust alla potenza dell'intero ciclo

La [prova 17](../eng/contracts/r3-repaired-exhaust-balance17.md) tenta di
annullare insieme i due tassi di exhaust al primo checkpoint, variandone
massa ed energia. Si ferma già alla verifica del punto iniziale: hotwell
passa a miscela satura. Le quattro ricette e il rifiuto restano congelati.
La [prova 18](../eng/contracts/r3-repaired-exhaust-branch18.md) dichiara prima
della misura una riserva iniziale fissa di massa in hotwell, pari a 1e-6
del valore di riferimento, circa 10 g. Non è una correzione durante il runtime.

Con questa sola aggiunta, due aggiornamenti del metodo di Newton portano
exhaust a −0,757042% di massa e +3,518927% di energia rispetto alla baseline.
Le 24 ricette sono ripetibili e mantengono fase e inviluppo. Al primo checkpoint
i tassi sono −8,37e-10 kg/s e −0,00212 W, entro le tolleranze dichiarate.
Al primo Running tornano +2,56e-6 kg/s e +6,33 W: il risultato riguarda il
primo checkpoint e non dimostra una traiettoria stazionaria. Il ciclo perde
ancora circa 0,942 MW netti e outlet continua a cedere energia immagazzinata.

La [prova 19](../eng/contracts/r3-repaired-cycle-power19.md) usa quel deficit
per congelare una previsione prima dell'acquisizione. Dichiara un dominio
diagnostico distinto: popolazione neutronica fino a +3%, con temperature
iniziali di combustibile e struttura accoppiate e limitate a +0,3% ciascuna.
Il punto intero richiede +2,855786% di popolazione neutronica, circa +0,659 K
al combustibile e +0,188 K alla struttura. Le temperature mantengono il
piccolo accumulo iniziale dei corpi termici, mentre aumenta la potenza ceduta.
La console separata applica questi limiti senza modificare quelli storici.

Le otto ricette ripetono baseline, punto della prova 18 e due proposte nuove.
Entrambe confermano la previsione sulla variazione di potenza globale entro
l'1% richiesto; al punto intero la sorgente vale 33,913 MW e la potenza netta
iniziale è numericamente nulla. Dopo il seed e al primo Running restano
rispettivamente +266 W e +284 W. La ricostruzione indipendente del bilancio
energetico globale chiude entro 0,01 W in tutte le tre prove.

```mermaid
flowchart LR
    E["Exhaust bilanciato al primo checkpoint"] --> G["Deficit globale misurato: 0,942 MW"]
    G --> N["Incremento nucleare e temperature: previsione confermata"]
    N --> H["Potenza netta nulla; inventari ancora in deriva"]
    H --> M["Base locale rimisurata; ora ridurre i residui originali"]
```

Il diagramma distingue un bilancio locale da quello complessivo. La somma
degli accumuli può annullarsi mentre alcuni nodi acquistano energia e altri
la perdono. Nel nuovo punto domina hotwell: al primo checkpoint accumula
40,3 kW e perde 0,0619 kg/s; al primo Running perde 0,0838 kg/s. Il massimo
dei 75 residui originali è **8.365.513,134**. Queste misure motivano la nuova
base locale, senza qualificare una radice, un box di ricerca o un seed.

### La nuova base locale e le prime previsioni

La [prova 20](../eng/contracts/r3-repaired-local-basis20.md) ripete i vettori
delle trenta direzioni nel nuovo centro, senza importare le vecchie derivate.
Su 260 ricette recupera 22 direzioni. Le otto mancanti falliscono il confronto
fra ampiezze; molte sonde cambiano il limite attivo della portata. Il centro
è invece limitato dall'espansione della turbina a tutti e tre i checkpoint.
La [prova 21](../eng/contracts/r3-repaired-local-refinement21.md) riduce le
ampiezze soltanto su quelle otto: 196 ricette e recupero completo, mantenendo
anche il vincitore expansion. La base ha rango numerico diagnostico 30;
hotwell diventa osservabile ai due segni, mentre le due direzioni di suction
restano unilaterali. Il rango non dimostra sufficienza della famiglia.

La [prova 22](../eng/contracts/r3-repaired-local-proposals22.md) congela poi
un modello affine e due proposte prima di misurarle. Un limite calcolato
sulle capacità mantiene margine rispetto ai concorrenti di expansion:
i passi effettivi sono l'11,38% e il 22,76% del passo lineare completo.
Le otto ricette, comprese le ripetizioni del centro e della baseline storica,
confermano entrambe le previsioni. L'errore massimo sulle variazioni delle
81 righe pesate è circa 0,0330%; quello sulle capacità è inferiore a 8e-7.
Fasi, inviluppo e regimi sono conservati; limita ancora expansion.

Il risultato convalida due piccoli passi che muovono a scala utile soltanto
quattro direzioni, tutte nel percorso del vapore. Non verifica la composizione
delle altre 26 né qualifica una ricerca. Il massimo pesato diagnostico scende
da 0,81043 a 0,79454, mentre il massimo originale cresce da 8.365.513,134
a 8.369.112,639. La previsione è affidabile su questi passi, ma l'obiettivo
diagnostico favorisce la coppia e non riduce il residuo dominante di hotwell.
Il passo successivo deve affrontare direttamente i 75 residui originali,
affiancando i controlli termici senza cambiarne scale o tolleranze.

### Ridurre il criterio originale senza spostare i limiti

La [prova 23](../eng/contracts/r3-repaired-root-objective23.md) minimizza
direttamente il massimo dei 75 residui, mantenendo scale e soglia originali.
I sei tassi termici e i margini delle capacità sono vincoli separati, che
evitano di trasferire lo squilibrio ai corpi solidi o attraversare il limite
di expansion. Il passo al 25% porta il massimo da 8.365.513,134 a
7.917.982,871: −5,35%, con previsioni e controlli conformi. Il passo al 50%
riduce di più, ma supera 100,1 kg/s nella pompa primaria e il margine termico
dichiarato; resta escluso.

La [prova 24](../eng/contracts/r3-repaired-envelope-objective24.md) ricava
dagli stencil congelati anche le derivate dei quattro valori operativi
ai tre checkpoint. Tutte le trenta direzioni passano il confronto tra
ampiezze. La proposta prevede un margine interno del 10% rispetto agli
estremi operativi e 10 W di margine sui corpi termici. I due punti misurati
rispettano inviluppo e limiti termici, ma suction diventa miscela satura
al primo Running. I rifiuti sono conservati, senza modificare le soglie.

La [prova 25](../eng/contracts/r3-repaired-suction-reserve25.md) dichiara
una riserva iniziale accoppiata: massa ed energia di suction aumentano
entrambe dello 0,5e-6 o di 1e-6 rispetto alla baseline, senza cambiare
l'energia interna specifica. La massa aggiunta è circa 3,75 o 7,50 g;
non avvengono reintegri durante il runtime. Il passo completo porta il
massimo a **6.578.689,455**, −21,36%, mantenendo salute, fase, inviluppo,
vincoli termici e oltre il 97% dei margini iniziali delle capacità.

Questo punto resta diagnostico: la previsione della portata manca la soglia
operativa dell'1% dell'intervallo, con errore massimo circa 0,0134 kg/s,
pari al 6,71%. I residui originali sono previsti entro il 2,08%, ma il
giudizio richiede anche le altre condizioni. Domina ancora l'energia di
hotwell al primo Running, +31,68 kW, seguita dalla sua perdita di massa
al primo checkpoint, −0,1243 kg/s. La composizione delle due variazioni di
suction deve essere osservata separatamente prima di attribuire lo scarto
o rimisurare un modello per la ricerca.

### Perché le due colonne di suction non si sommano

La [prova 26](../eng/contracts/r3-repaired-suction-pair26.md) misura solo massa
ed energia iniziali di suction: 14 ricette e 44 passi runtime, con contratto e
due previsioni congelati prima della misura. Il centro si trova sul confine
fra due rami del risolutore C4:

| Variazione, +1e-6 | Ramo | Pressione di suction |
| --- | --- | ---: |
| Solo massa | `C2NearBoundaryLiquidPrefix` | +170,16 Pa |
| Solo energia | `C2LiquidTablePrefix` | +465,30 Pa |
| Entrambe | `C2LiquidTablePrefix` | +769,75 Pa, contro 635,46 Pa della somma |

I 134 Pa mancanti alzano la portata primaria di circa 0,0134 kg/s, cioè lo
scarto della prova 25. Il modello per ramo corregge la somma con la pressione
risolta, senza coefficienti stimati sulla prova 25.

| Sonda | Errore operativo additivo | Errore operativo per ramo | Esito per ramo |
| --- | ---: | ---: | --- |
| Coppia +5e-7 | 3,359% | 0,003% | conforme |
| Coppia +1e-6 | 6,706% | 0,007% | conforme |
| Coppia +2e-6 | 13,379% | 0,044% | respinta: portata oltre 100,1 kg/s |
| Mista, ramo tabella | 6,713% | 0,004% | conforme |
| Mista, vicino al confine | 2,314% | meno di 0,001% | conforme |

Sostituendo a posteriori la coppia misurata nella previsione della prova 25,
l'errore operativo passa da 6,71% a 0,13%. Il suo rifiuto resta congelato.

Le valutazioni offline mostrano anche un **salto** di circa 195 Pa fra i due
rami, per massa +1e-6 ed energia +3,01e-7. È piccolo rispetto a 6,4 MPa, ma
vale circa 0,019 kg/s di portata, un decimo dell'intervallo operativo. Una
ricerca deve quindi restare su un solo ramo oppure trattare il confine in modo
esplicito. Il salto non è stato misurato nell'impianto.

### Le proposte con il modello corretto

La [prova 27](../eng/contracts/r3-repaired-suction-branch27.md) sostituisce la
somma delle colonne di suction con la coppia misurata. Obiettivo, vincoli,
ampiezze e soglie restano quelli della prova 25. L'ottimizzatore è in C# e
ricostruisce esattamente il passo congelato della prova 25, certificati compresi.

| Passo | Massimo previsto | Massimo osservato | Variazione | Errore operativo |
| ---: | ---: | ---: | ---: | ---: |
| 50% | 7.470.183,575 | 7.471.161,050 | −10,69% | 0,036% |
| 100% | 6.574.854,016 | 6.578.744,252 | −21,36% | 0,136% |

Entrambe le proposte sono conformi e ammissibili alla revisione. Tutti i dodici
nodi iniziali restano sul ramo del centro e le loro pressioni coincidono con
quelle risolte offline. La riduzione è uguale a quella della prova 25: è
migliorata l'affidabilità della previsione, non la distanza dalla radice.

Il passo è fermato dalle ampiezze campionate, raggiunte da 18 coefficienti su 30
compresa la coppia fissata, da due limiti termici e dal margine interno della
portata al primo Running, 100,08 kg/s. Dominano l'energia di hotwell al primo
Running, +31,68 kW, e le perdite di massa al primo checkpoint di hotwell,
−0,1243 kg/s, e pressure, −0,5922 kg/s.

### La base attorno al nuovo punto

La [prova 28](../eng/contracts/r3-repaired-recentered-basis28.md) misura ogni
direzione nei due segni, da 0,03 a 10 volte l'ampiezza precedente: 724 ricette e
2.174 passi runtime. Baseline e centro coincidono con i record della prova 27.
Tutte le trenta direzioni hanno una colonna centrale lineare entro il 10%; il
rango numerico diagnostico è 30.

Il programma lineare con le nuove colonne prevede 5.948.660,967, −9,58% dal
centro. **Il passo non è stato eseguito.** Senza i vincoli termici e operativi il
valore cambia solo a 5.947.882: a questo punto limitano le ampiezze misurate, non
quei vincoli. Con ampiezze estrapolate di 3 e 10 volte si ottengono 5.561.881 e
4.224.463; oltre, i programmi lineari non superano il certificato.

Pressure, outlet e suction sono le direzioni più corte: piccole variazioni
portano la portata fuori inviluppo oppure cambiano il ramo o la fase di suction.
Dodici direzioni raggiungono invece in entrambi i versi il limite della
scala misurata e potrebbero ammettere ampiezze maggiori.

Un controllo esplorativo ai minimi quadrati, non congelato, su 72 righe riduce
i residui lineari a circa 10.000. Richiede però variazioni irrealistiche, come
+240% sulla pompa condensato. L'analisi successiva alla prova 29, qui sotto,
mostra che correzioni accoppiate molto più piccole spiegano quasi tutto il calo.

### Il passo della nuova base e l'origine degli squilibri

La [prova 29](../eng/contracts/r3-repaired-recentered-step29.md) ha prima
respinto offline il passo previsto dalla 28: massa ed energia di steam, ammesse
singolarmente, insieme superano la saturazione. Un vincolo congiunto sul confine
del risolutore corregge il passo; la previsione cambia solo a 5.949.301,668.

| Passo | Massimo previsto | Massimo osservato | Variazione | Errore operativo |
| ---: | ---: | ---: | ---: | ---: |
| 25% | 6.416.151,172 | 6.416.193,317 | −2,47% | 0,001% |
| 50% | 6.260.534,671 | 6.260.698,490 | −4,83% | 0,003% |
| 100% | 5.949.301,668 | 5.950.373,787 | −9,55% | 0,014% |

Tutte e tre le proposte sono conformi. Le portate ricostruite al primo Running
mostrano gli squilibri da chiudere:

- hotwell e feedwater-inventory perdono 0,112 e 0,106 kg/s;
- pressure riceve 100,008 kg/s e ne cede 100,286; outlet ne cede 99,881;
- drum fornisce 12,966 kg/s di vapore, contro 13,339 richiesti dalla turbina.

Una stima esplorativa, non congelata, risolve insieme i 75 residui, l'inviluppo e
i limiti termici con minimi quadrati regolarizzati. Nel modello lineare il massimo
scende a circa 100.000–170.000, con frazioni fluide sotto l'1% e la pompa
feedwater ridotta del 20–30%. Il grosso della correzione è accoppiato: per esempio
massa di hotwell e feedwater-inventory insieme, circa +0,1%.

Non emerge quindi una variabile mancante. Le ampiezze ammesse per singola
direzione impediscono movimenti in cui gli squilibri si compensano. La stima
estrapola però centinaia di volte oltre le ampiezze misurate, usa la base della
prova 28 e ignora rami del risolutore e margini delle capacità: va misurata.

### Fin dove regge un passo accoppiato

La [prova 30](../eng/contracts/r3-repaired-coupled-ladder30.md) misura dodici passi
accoppiati a cinque frazioni: 124 ricette e 374 passi runtime. Diciotto punti
su sessanta sono conformi; il migliore ammissibile arriva a 5.574.005,728. I passi
ampi stimati a −97% falliscono: arrivano fino a 58 volte il massimo iniziale.

Le cause dei fallimenti sono distinte:

- **Hotwell e feedwater-inventory** dominano l'errore con smorzamento 0,03 o minore.
  La risposta non è lineare e, ai passi più ampi, i due nodi cambiano anche ramo.
- **Margine delle capacità**: i passi completi a 0,3 e 0,1 lo esauriscono nella
  previsione offline e mostrano errori sul governor del 14% e 44% dell'intervallo.
- **Riferimento di coppia del rotore**: il controllo di regime cambia quando la
  velocità supera quella nominale. All'equilibrio le due coincidono, quindi il
  controllo può scattare vicino alla soluzione anche con scarti minimi.

Il passo completo a 0,1 con suction fermo misura 3.732.355, −37,3%, con salute,
inviluppo, fasi, rami e termica conservati. **Non è ammissibile**: fallisce la
previsione del governor e cambia il regime del rotore. Mostra però che il calo è
possibile entro l'inviluppo. Tenere fermo suction cambia poco le riduzioni.

### La prima ricerca a più passi

La [prova 31](../eng/contracts/r3-repaired-recentering-search31.md) rimisura la base
a ogni centro e accetta solo candidati interamente conformi: 872 ricette e 2.628
passi runtime.

| Iterazione | Massimo iniziale | Massimo accettato | Variazione | Ammissibili |
| ---: | ---: | ---: | ---: | ---: |
| 1 | 5.574.006 | 4.137.599 | −25,8% | 7 su 24 |
| 2 | 4.137.599 | 4.117.947 | −0,5% | 4 su 24 |
| 3 | 4.117.947 | 4.077.592 | −1,0% | 10 su 24 |

La ricerca si ferma per la regola di stallo dichiarata. I vincoli introdotti
funzionano: nessun candidato misurato perde salute, inviluppo, fasi, rami, regimi
o il margine minimo di capacità. La regola del rotore non è mai servita.

I passi maggiori sono respinti per l'errore di previsione sui 75 residui, oltre il
10%, e in alcuni casi per il limite termico, ormai di circa 2 W. Diversi riducono
comunque il massimo: alla prima iterazione uno arriva a 3.609.669 (−35,2%) e alla
terza uno a 3.306.811 (−19,7%), entrambi con tutti gli altri controlli conformi.
Restano dominanti hotwell ed exhaust: +19,6 kW e +425 kW al primo Running.

### Passi accettati sulla riduzione misurata

La [prova 32](../eng/contracts/r3-repaired-decrease-search32.md) mantiene tutti i
limiti fisici e termici, ma accetta un passo intermedio se ottiene almeno metà
della riduzione prevista. Sono 4.412 ricette e 13.296 passi runtime. Il massimo
scende da 4.077.592 a 775.717 in tredici passi; al quattordicesimo nessun candidato
è accettabile e l'iterazione di chiusura non trova un punto interamente conforme.

Al punto finale gli squilibri maggiori sono quasi alla pari, vicino a 0,77 milioni:

- hotwell: +3,7 kW e −0,012 kg/s;
- exhaust: +86 kW;
- suction: −9,3 kW.

I minimi quadrati riducono la somma dei residui, ma all'ultima iterazione ogni
passo calcolato farebbe crescere il massimo previsto. Non è quindi dimostrato un
limite fisico. Contribuiscono tre direzioni non più utilizzabili alle ampiezze
misurate, massa ed energia di suction e massa di control-out, il bordo inferiore
del governor e i margini di capacità. Il cambio di riferimento del rotore compare
spesso; la regola severa ha escluso alcuni candidati, ma non spiega l'arresto.

### Passo orientato al massimo e pressione di hotwell

La [prova 33](../eng/contracts/r3-repaired-peak-search33.md) cambia solo il calcolo
del passo: ripesatura di Lawson, vincoli rilasciabili e ampiezze minori per le
direzioni perse. In 5.352 ricette e 16.146 passi runtime il massimo scende da
775.717 a 77.463 e il punto di chiusura rispetta tutte le soglie dichiarate.

**La riduzione non va letta come avvicinamento a un equilibrio plausibile.** La
pressione iniziale di hotwell cresce a ogni ricerca:

| Punto | Massimo | Hotwell | Feedwater-inventory |
| --- | ---: | ---: | ---: |
| Baseline storica | — | 10,8 kPa | 17,5 kPa |
| Fine prova 30 | 5.574.006 | 25 kPa | 29 kPa |
| Fine prova 31 | 4.077.592 | 105 kPa | 108 kPa |
| Fine prova 32 | 775.717 | 822 kPa | 850 kPa |
| Prova 33, ultimo centro | 77.573 | 931 kPa | 952 kPa |

Exhaust resta a circa 8,8 kPa. `CondenserSystemSolver` versa la condensa in hotwell
senza confrontare le due pressioni, quindi il modello non si oppone. I controlli su
fase, inviluppo, rami e capacità non coprono questa grandezza. Le prove 31–33
restano valide come misure, ma i loro punti finali non sono candidati per un seed.

Al punto finale oltre venti residui sono vicini a 76.000. Una stima lineare
esplorativa, non congelata, indica come limite principale l'inviluppo, con il
governor al bordo inferiore interno: senza quel vincolo si scenderebbe a circa
50.500, senza inviluppo, capacità e rami a circa 11.400. Suction è a 553,15 K, su
un salto del risolutore: le sue due direzioni non hanno una derivata utilizzabile.

### Ricerca con pressioni limitate

La [prova 34](../eng/contracts/r3-repaired-pressure-search34.md) riparte dal punto
della prova 30 con limiti di 30 kPa per hotwell e 35 kPa per feedwater-inventory,
sullo stato iniziale e sui tre checkpoint. In 3.762 ricette e 11.338 passi runtime
il massimo scende da 5.574.006 a 347.812 in nove passi. L'ultimo passo rispetta
tutte le soglie; l'iterazione di chiusura non trova un miglioramento ulteriore.

**La pressione alta delle prove 31–33 non era quindi necessaria.** Gli altri dieci
nodi restano vicini alla baseline: exhaust +4,0%, tutti gli altri entro lo 0,4%. I
limiti approvati sono però quasi raggiunti e hotwell resta a 2,7 volte la baseline.

L'arresto dipende da una discontinuità. All'ultima iterazione i passi che
prevedono una riduzione misurano un salto fino a circa 1,15 milioni, anche alla
frazione più piccola. Il salto è sui residui di pressure e nasce in suction:

| Ramo del risolutore | Pressione | Temperatura |
| --- | ---: | ---: |
| `C2LiquidTablePrefix`, centro | 6.418.226,57 Pa | 553,15000 K |
| `C2NearBoundaryLiquidPrefix`, energia −7,5e-9 | circa 6.417.468 Pa | 553,14934 K |

Il controllo dei rami guardava solo lo stato iniziale, mentre suction attraversa il
gradino nei passi successivi. Il fenomeno appartiene alla chiusura C4 diagnostica,
non attivata in produzione. Suction riceve liquido saturo dal drum, a circa
553,148 K: è plausibile, ma non dimostrato, che l'equilibrio stia sul ramo vicino al
confine e non su quello usato dalla prova 19 in poi.

### Suction oltre il gradino

La [prova 35](../eng/contracts/r3-repaired-branch-search35.md) aumenta la sola massa
di suction di 4,4 milionesimi e passa a `C2NearBoundaryLiquidPrefix` alla stessa
pressione. Il massimo resta 347.812. Tutti i nodi devono ora conservare il ramo anche
nei tre checkpoint: nessun candidato è stato respinto per questo e tutte le 30
direzioni sono disponibili a ogni iterazione.

In 4.062 ricette e 12.232 passi runtime il massimo scende a 149.557 in nove passi,
tutti conformi a tutte le soglie. L'iterazione di chiusura non migliora oltre. Exhaust
è a +4,1% dalla baseline; gli altri nodi, esclusi hotwell e feedwater-inventory,
restano entro lo 0,2%.

**L'arresto dipende dal limite termico.** Nell'ultima iterazione tutti i 63 candidati
lo superano. Per 30 è l'unico controllo fallito; il migliore misura 97.711. Le
previsioni dei residui sono spesso accurate, per esempio 119.527 misurato contro
119.546, ma le potenze termiche previste entro pochi watt arrivano a decine o
centinaia. Sono bilanci di flussi fino a circa 24 MW: 10 W corrispondono a circa
0,00001 K in outlet. L'errore cresce circa in
proporzione al passo: la causa è identificata nella prova 36.

### Correzione termica e nodo della tabella

La [prova 36](../eng/contracts/r3-repaired-thermal-search36.md) corregge fino a 20
candidati per giro, al massimo due volte, usando le potenze misurate. In 866 ricette
e 2.614 passi runtime **nessun candidato diventa accettabile** e il punto resta quello
della prova 35. La correzione riduce gli errori maggiori, ma lascia quasi sempre 4–8 W
sul combustibile; il miglior candidato corretto misura 105.936 con −5,1 W.

La causa è nella temperatura di outlet, che il risolutore interpola a tratti. Un nodo
cade a 8,5 milionesimi di energia sotto il centro e lì la pendenza cambia di circa lo
0,5%. I passi spostano massa ed energia di outlet con effetti opposti e quasi uguali:
il piccolo errore di pendenza diventa decine o centinaia di watt. La potenza al primo
checkpoint si calcola però esattamente da potenza nucleare, conduttanza e temperatura
risolta di outlet, senza derivate.

**Significato del limite.** La regola nasce nella prova 23, quando gli squilibri erano
di circa 2 kW, per impedire che un passo trasferisse lo squilibrio dai fluidi ai
solidi. Segue il valore del centro e ora vale circa 2–3 W, su 23,8 MW nel combustibile.
Uno squilibrio di 283 W, il maggiore osservato fra i candidati migliori, scalderebbe il
combustibile di circa 0,00003 K/s e si riassorbirebbe con una costante di tempo di
circa 10 s. Nello stesso punto i residui fluidi ancora accettati arrivano a 65 kW.
Una precisione dell'ordine del watt serve al punto finale, dove il criterio ≤1 sui
fluidi equivale a circa 0,005–1,4 W, non ai passi intermedi.

### Chiusura termica esatta e surplus globale

La [prova 37](../eng/contracts/r3-repaired-closed-thermal-search37.md) ricava le
temperature di combustibile e struttura dalla temperatura risolta di outlet. La
formula riproduce 4.928 record precedenti entro 0,0001 W. I passi intermedi ammettono
20 W per corpo, il punto finale 2 W. In 3.102 ricette e 9.350 passi runtime il massimo
scende da 149.557 a 69.628 in sette passi. Il quinto, 70.382,510, rispetta tutte le
soglie finali; i due successivi solo quelle intermedie. La chiusura non riesce.

Il limite termico non determina più l'arresto: dal quinto passo non respinge nessun
candidato. Nell'ultima iterazione 25 candidati su 36 cambiano ramo, tutti quelli
esaminati per feedwater-inventory al terzo checkpoint.

**Resta un surplus globale di energia.** Al primo checkpoint entrano 34.112 kW nucleari
e 224 kW di pompaggio; escono 28.529 kW dal condensatore e 5.602 kW all'albero. Il
fluido accumula quindi 204,9 kW. Le portate interne si annullano nella somma: solo
potenza nucleare, condensatore, pompe o albero possono chiudere questa differenza. Il
massimo dei residui non la misura direttamente: durante la prova è salita da 86 a
255 kW, poi è scesa a 205, mentre il massimo calava sempre. Nella baseline storica era
0,4 kW. Quasi 50 dei 75 residui sono ormai entro il 10% dal massimo.

Stime lineari esplorative, non congelate: con tutti e tre i checkpoint il massimo
non scende sotto circa 44.000 neppure senza limiti; con il solo primo checkpoint
arriva a circa 570. Il motivo della differenza non è ancora dimostrato; le derivate di
outlet:mass e feedwater-inventory:mass mancano in questo punto.

### Surplus nel passo e limiti in conflitto

La [prova 38](../eng/contracts/r3-repaired-surplus-search38.md) sposta
feedwater-inventory di 1e-5 in energia sull'altro ramo, a pressione e massimo
invariati, e tratta il surplus globale come settantaseiesimo residuo. In 3.682 ricette e
11.090 passi runtime il massimo scende da 69.628 a 66.445 e il surplus da 204,9 a
157,6 kW, senza mai risalire. Nessun candidato cambia ramo. Hotwell torna da 29,4 a
13,4 kPa, contro 10,8 nella baseline. L'arresto è per tre riduzioni consecutive sotto
lo 0,5%.

**I margini delle valvole non possono sopravvivere all'equilibrio.** La differenza fra
le portate di due elementi in serie è il residuo di massa del nodo che li separa. Al
punto finale stop meno control vale −0,011246 kg/s, come la massa di stop-out; control
meno admission 0,008322, come control-out; admission meno expansion 0,003107, come
turbine-inlet. A residuo zero le quattro portate coincidono, come nella baseline
storica. La regola che conserva almeno metà del margine a ogni passo, scelta nella
prova 23, impedisce quindi di arrivare a zero in un numero finito di passi.

**La fascia del governor sembra il secondo ostacolo.** Stime lineari esplorative dal
punto finale, non congelate:

| Limiti tolti nel solo calcolo | Massimo stimato | Surplus | Governor |
| --- | ---: | ---: | ---: |
| Nessuno | 66.560 | 156 kW | 29,273% |
| Tutti tranne il governor | 52.409 | 119 kW | 29,273% |
| Governor e margini | 51.240 | 121 kW | 29,216% |
| Governor, margini e rami | 12.415 | 23 kW | 28,569% |
| Tutti | 6.495 | 7 kW | 28,479% |

La fascia 29,27–29,30% è verificata dai test di Exact-V9, che non usa la chiusura C4. È
plausibile, ma non dimostrato, che con C4 l'equilibrio a 5 MWe richieda un'apertura
diversa. Gli spostamenti stimati arrivano al 2,7%, oltre il campo verificato.

### Margini e governor aperti nella ricerca

La [prova 39](../eng/contracts/r3-repaired-open-search39.md) permette di usare il 90%
di ogni margine e un governor fra 28,0 e 29,30%, solo nella ricerca. La fascia
ufficiale non cambia. In 1.426 ricette e 4.294 passi runtime il massimo scende soltanto
da 66.445 a 66.173 in due passi e il governor resta a 29,272%. **L'ipotesi che bastasse
allargare questi due limiti non è confermata.**

All'ultima iterazione tutti i 51 candidati aumentano il massimo misurato, e per 50 lo
prevedeva già il calcolo. Il problema linearizzato è convesso e il passo nullo è
ammesso: un calcolo corretto non può prevedere un aumento. Il metodo a pesi iterati non
converge quando molti residui sono quasi uguali e più limiti sono attivi.

Una verifica offline, non congelata, usa la programmazione lineare con certificato del
progetto sulla stessa base misurata. Riduzione massima prevista del massimo:

| Vincolo su expansion | Governor ≥ 29,27% | Governor ≥ 28,0% |
| --- | ---: | ---: |
| Limitante, 10% del margine conservato | −0,5% | −1,4% |
| Libero | **−8,2%** | −6,7%, con passo tre volte minore |

Alcuni casi con passi maggiori non ottengono il certificato e non sono usati.

**Correzione dopo la prova 40:** la riga "Libero" non è valida. Quei passi portano stop
sotto expansion, ma usano le derivate misurate con expansion limitante. La conclusione
che expansion fosse il freno principale era quindi sbagliata.

### Passo esatto certificato

La [prova 40](../eng/contracts/r3-repaired-exact-search40.md) calcola ogni passo con la
programmazione lineare certificata, ammette qualunque elemento limitante e riporta il
governor nella fascia ufficiale. In 1.252 ricette e 3.772 passi runtime il massimo scende
da 66.173 a **65.869** (−0,46%) in due passi, poi nessun candidato è accettabile.

Una prima esecuzione si è fermata prima di giudicare i candidati per un valore mancante
nella policy. È conservata in `artifacts/r3-repaired-exact-search40-aborted1/` e non è usata.

- Il calcolo del passo è risolto: nessun passo certificato prevede un aumento.
- Quando stop scende sotto expansion i residui crescono in proporzione allo scarto. Con
  questa derivata aggiunta, i due lati del cambio danno lo stesso guadagno: il punto è
  sul fondo di una valle e l'ordine delle portate non è il freno.
- Con expansion limitante resta un errore proporzionale al passo sul bilancio di hotwell:
  termini di circa ±4 milioni si compensano fino a poche migliaia. Le pressioni iniziali
  sono previste bene; l'origine nel passo runtime non è ancora identificata.

Stima offline, non congelata, della massima riduzione per un passo dal secondo centro:

| Limiti tolti | Ampiezza 30 | Ampiezza 100 | Ampiezza 300 |
| --- | ---: | ---: | ---: |
| Nessuno | −0,3% | −0,3% | −0,3% |
| Solo rami del resolver e pressioni | −1,0% | −1,7% | −3,8% |
| Solo fascia operativa e pressioni | −0,4% | −0,6% | −0,9% |
| Rami e governor da 28%, pressioni conservate | **−2,2%** | **−4,6%** | **−10,8%** |

Sono previsioni lineari, non misure.

**Correzione dopo la prova 41:** le righe che tolgono i rami non sono realizzabili.
Estrapolano le pressioni di hotwell e feedwater-inventory sotto la saturazione, fino a
valori negativi. L'errore sul bilancio di hotwell è invece spiegato e corretto.

### Cambi di ramo e limite di ebollizione

La [prova 41](../eng/contracts/r3-repaired-wide-search41.md) ammette insieme cambi di ramo
e governor da 28,0%, solo nella ricerca. In 940 ricette e 2.834 passi runtime il massimo
scende da 65.869 a **65.837** (−0,05%) in un solo passo.

- **Errore di hotwell risolto.** Nasceva dalle secanti di un solo lato, sbagliate dello
  0,1%. Con l'estrapolazione ad ampiezza nulla l'errore del passo più piccolo della
  prova 40 scende da 1.128–3.778 a 42–138.
- **Il cambio di ramo è l'inizio dell'ebollizione.** I passi chiedono riduzioni di pressione
  fino a circa 300 kPa partendo da 12 e 20 kPa. La pressione risolta si ferma invece a
  circa 11 kPa in entrambi i nodi, e i residui misurati salgono da 65 mila a milioni.
- **Il passo corda non aiuta**, perché anche i suoi passi attraversano la saturazione.

Stima offline, non congelata, dal punto finale con il confine di ebollizione rispettato e
l'ordine delle portate conservato: −0,3% con i limiti ufficiali, −0,4% con governor da
28%. Allargare anche potenza elettrica, portata delle pompe e livello non cambia nulla.
Oltre l'ampiezza 100 alcuni casi non hanno certificato. È un minimo locale del massimo
dei residui nel modello lineare; non dimostra che manchi un equilibrio altrove.

**Correzione dopo la prova 42:** questo minimo locale dipendeva in buona parte dai tagli
sui rami, che per feedwater-inventory fermavano anche un cambio di formula fra liquidi.
Con un limite diretto di 12,5 kPa la stessa stima dà −3,5% nella fascia ufficiale.

### Confronto fra punti di partenza

La [prova 42](../eng/contracts/r3-repaired-start-search42.md) misura cinque partenze con
governor ufficiale e prosegue da quella scelta. Usa 2.686 ricette e 8.114 passi runtime.

| Partenza | Massimo iniziale | Dopo un passo misurato | Previsione ufficiale | Previsione governor da 28% |
| --- | ---: | ---: | ---: | ---: |
| Prova 37, batch 10 | 71.831 | nessuno | −5,9% | −29,8% |
| Prova 38, batch 8 | 68.381 | 66.852 | −4,3% | −24,8% |
| Prova 38, batch 12 | 67.536 | 66.861 | −5,2% | −18,9% |
| Prova 38, batch 18 | 66.746 | **66.014** | −4,3% | −7,3% |
| Prova 41, finale | 65.837 | nessuno | −3,5% | −14,6% |

Le previsioni sono lineari: ampiezza 300 per la fascia ufficiale, 1000 per quella ampia
(300 per il batch 18, dove 1000 non ha certificato). La regola sceglie il batch 18; al passo
seguente nessun candidato è accettabile e il finale, 66.014, supera dello 0,3% la prova 41.

- **Il metodo è migliorato:** la seconda partenza dà 25 candidati accettabili, di cui quattro
  rispettano tutte le soglie finali. Il migliore è a 67.879,896.
- **Causa degli arresti:** gli errori maggiori sono sui bilanci di hotwell e
  feedwater-inventory. Quando quest'ultimo cambia formula la pressione salta di 500–800 Pa.
  Il salto spiega oltre il 99% di errori di circa un milione, secondo una verifica offline.
- **Linea vapore:** il vapore lascia il separatore a circa 2.779 kJ/kg e arriva alla turbina
  a 2.764. I moltiplicatori del programma lineare indicano questo accumulo di energia fra i
  bilanci che fissano il massimo; ridurlo richiede spostamenti ampi e coordinati.

### Chiusura delle pressioni e governor allargato

La [prova 43](../eng/contracts/r3-repaired-pressure-closed43.md) corregge la massa di hotwell e
feedwater-inventory di meno di cinque milionesimi, così la pressione iniziale coincide con
quella prevista. Il governor può scendere a 28,0% nella sola ricerca. In 3.412 ricette e
10.306 passi runtime:

| Partenza | Massimo iniziale | Dopo un passo misurato |
| --- | ---: | ---: |
| Prova 37, batch 10 | 71.831 | 65.350 (−9,0%) |
| Prova 38, batch 8, scelta | 68.381 | **62.763** (−8,2%) |
| Prova 38, batch 12 | 67.536 | 65.552 (−2,9%) |
| Prova 38, batch 18 | 66.746 | 66.314 (−0,6%) |
| Prova 41, finale | 65.837 | nessuno |

Dalla partenza scelta altri due passi portano a 61.227 e **61.198**, −7,0% rispetto alla prova
41, con surplus da 153,0 a 130,6 kW. Poi nessun candidato è accettabile.

- **Il salto fra formule è compensato:** i candidati che lo attraversano ora sono utilizzabili.
- **Nuovo arresto:** la pendenza della pressione di control-out cambia dell'1,5% proprio nel
  punto finale. Nei passi held delle ultime tre iterazioni scarti da 0,2 a 15 Pa spiegano in
  mediana il 98,5% dell'errore sul bilancio di ingresso turbina, in una verifica offline.
- **Governor:** il finale è a 29,176%. Dal punto finale la previsione lineare ad ampiezza 300
  è −9,5% con governor da 28% e −3,9% tornando nella fascia ufficiale.

### Chiusura delle pressioni sulla linea vapore

La [prova 44](../eng/contracts/r3-repaired-steam-closed44.md) estende la chiusura a steam,
header, stop-out, control-out e turbine-inlet. Parte dal punto della prova 43. In 1.938
ricette e 5.860 passi runtime il massimo scende in tre passi da 61.198 a 60.948, 60.100 e
**59.820** (−2,3%), con surplus da 130,6 a 121,5 kW e governor a 29,152%.

- **L'errore sulla linea vapore è eliminato** come causa principale degli arresti: gli errori
  maggiori tornano sui bilanci di hotwell, con l'ampiezza attesa dalla curvatura.
- **Nuovo arresto:** nel punto finale expansion limita i primi due checkpoint e stop il
  terzo, con uno scarto di 3e-7 kg/s. Quasi ogni campione inverte qualche checkpoint e la
  regola della base lo scarta. Restano senza derivata massa ed energia di header e stop-out.
- **Effetto misurabile:** al secondo passo, con 30 direzioni, la previsione certificata ad
  ampiezza 300 è 55.468 (−9,0%); al terzo, con 26, è 59.579 (−0,9%).
- **Candidato escluso dalla regola:** `switched/b1000/0.4` misura 59.255, meno del punto finale,
  ma ottiene il 32% del calo previsto contro il 50% richiesto. Non è stato accettato.

### Scambio fra valvola di stop ed expansion

La [prova 45](../eng/contracts/r3-repaired-switch-search45.md) modella la portata dello stadio come
la minore fra stop ed expansion. Accetta i passi intermedi sul calo misurato, almeno 0,5%.
Parte dal punto della prova 44. In 778 ricette e 2.350 passi runtime **nessun candidato è
accettabile** e il punto finale non cambia.

- **Base completa:** tutte le 30 direzioni hanno una derivata. La previsione certificata ad
  ampiezza 300 è 55.129 (−7,8%), 57.074 (−4,6%) nella fascia ufficiale del governor. I passi
  misurati però non la seguono.
- **Causa:** l'errore sul bilancio di hotwell cresce con il quadrato del passo. In una
  verifica offline la legge della pompa, con le sole pressioni e un coefficiente stimato per
  riga, toglie il 91% dell'errore quadratico medio sui candidati della prova 44, non usati
  per la stima. Il coefficiente differisce dell'1,6% da quello fisico.
- **Ipotesi scartata:** una correzione quadratica generica peggiora i candidati non usati per
  la stima.
- **Correzione:** l'effetto della velocità sembrava peggiorare l'accordo perché era letta la
  colonna della valvola di controllo. Con quella della pompa di condensato la legge completa
  toglie il 97% dell'errore di hotwell, con un coefficiente entro lo 0,2% di quello fisico.
- **Effetto della nuova soglia:** `ess/b3/0.1` misura 59.758,885 (−0,10%) entro tutti i limiti
  intermedi. La regola precedente lo avrebbe accettato; la soglia dello 0,5% lo esclude.

### Legge delle pompe nel calcolo del passo

La [prova 46](../eng/contracts/r3-repaired-pump-search46.md) aggiunge al modello la legge delle pompe
di condensato e alimento, senza coefficienti stimati. Accetta un passo se scende di almeno
0,5% oppure ottiene almeno metà del calo previsto. Dal punto della prova 44, in 1.568 ricette
e 4.736 passi runtime, il massimo scende da 59.820 a 59.690 e **58.775** (−1,7%), con surplus
da 121,5 a 116,3 kW e governor a 29,128%.

- **Previsione verificata prima della prova:** l'errore mediano sul massimo passa da 4.129 a 20
  sui 123 candidati della prova 44 e da 5.559 a 36 sui 66 della prova 45, passi corda esclusi.
- **Occasione persa al secondo passo:** `sss/b300/1/c1-10/c2-1` misura 54.301 contro 54.149
  previsti, −9,0% dal centro. È scartato perché la potenza termica arriva a 32 W, oltre i 20 W.
- **Difetto del metodo:** se il punto di partenza di un passo correttivo supera già il limite
  termico, il modello impedisce solo di peggiorare. Chiedendo il rientro, una verifica offline
  prevede 54.239–54.410 con 15 W, per ampiezze fra 1 e 10. Non è ancora misurato.
- **Arresto:** il punto finale ha hotwell e feedwater-inventory al limite inferiore di 12,5 kPa.
  Restano errori non spiegati di circa 900–2.000 sui bilanci di steam e drum al terzo checkpoint.

### Rientro nel limite termico

La [prova 47](../eng/contracts/r3-repaired-return-search47.md) chiede a ogni passo di finire entro
15 W termici lineari, anche quando parte oltre il limite. Riparte dal secondo centro della
prova 46. In 1.184 ricette e 3.576 passi runtime un solo passo porta da 59.690 a **54.615**
(−8,5%), entro 15,2 W, con surplus a 100,4 kW e governor a 29,057%. Rispetto al punto finale
della prova 46 il calo è del 7,1%. Poi nessun candidato è accettabile.

- **Causa dell'arresto:** un errore del modello dello scambio introdotto nella prova 45. La
  pendenza è stimata su tutti i residui e al terzo checkpoint assegna allo scambio effetti su
  steam, drum e control-out, che sono a monte dello stadio.
- **Verifica offline:** per `ees/b0.1/1` la massa di steam cambia di −445. Le derivate centrali
  semplici prevedono −443, il modello +442. Le pressioni dei passi piccoli restano invece
  lineari in tutti e tre i checkpoint, entro 0,2 Pa.
- **Effetto sulle prove precedenti:** lo stesso errore può aver contribuito agli arresti delle
  prove 45 e 46. Le misure restano valide; cambia solo la scelta dei passi.

### Scambio nei soli bilanci che ne dipendono

La [prova 48](../eng/contracts/r3-repaired-stage-search48.md) assegna l'effetto dello scambio
stop-expansion a ingresso turbina, scarico, hotwell e coppia dello stesso checkpoint, e a
stop-out e control-out del checkpoint successivo, attraverso il regolatore. In 3.514 ricette e
10.616 passi runtime sette passi portano da 54.615 a **45.041** (−17,5%), con surplus a 71,3 kW
e governor a 28,924%. Poi nessun candidato è accettabile.

- **Ipotesi iniziale corretta prima della misura:** limitare lo scambio ai soli nodi dello stadio
  peggiorava le previsioni nel primo centro della prova 47, da 237 a 12.449. Mancava il ritardo
  del regolatore.
- **Causa dell'arresto:** la pressione di outlet. La derivata usa campioni che superano un cambio
  di pendenza vicino al centro. Uno scarto di 1 Pa vale circa 2.300 unità sul nodo pressure.
- **Verifica offline:** tolto quello scarto, l'errore mediano sul circuito primario nel punto
  finale scende da 10.348 a 867. Derivate estrapolate a zero lo riducono solo di circa il 5%.

### Pressione di outlet chiusa

La [prova 49](../eng/contracts/r3-repaired-outlet-search49.md) aggiunge outlet ai nodi con
pressione chiusa. In 6.642 ricette e 20.080 passi runtime diciotto passi portano da 45.041 a
**11.631** (−74,2%), con surplus a 7,3 kW e governor a 28,579%. L'arresto è per budget di
iterazioni; nessun passo utile nella chiusura.

- **Causa del rallentamento finale:** il dominio di misura, 2% intorno al punto di partenza.
  Nelle ultime due iterazioni la coordinata di hotwell è a 0,01998 e i passi grandi escono dal
  dominio: restano 9 e 8 candidati misurati invece di circa 55.
- **Previsioni:** dal centro a 12.750, nei passi corretti controllati a campione, il massimo
  misurato differisce da quello previsto di meno di 160.
- **Hotwell:** lo spostamento reale è piccolo: dall'inizio della prova la temperatura scende di
  circa 1 K e la massa cresce dello 0,04%.
- **Fascia ufficiale:** la previsione registrata non è utilizzabile; vedi la correzione nella
  sezione della prova 51.

### Discesa vicino al criterio

La [prova 50](../eng/contracts/r3-repaired-center-search50.md) riparte dal punto della prova 49 e
misura un passo valido, ma lo scarta per un difetto del codice di selezione fra più partenze:
710 ricette, nessun punto nuovo. La [prova 51](../eng/contracts/r3-repaired-center-search51.md)
corregge solo quella selezione. In 2.808 ricette e 8.506 passi runtime sette passi portano da
11.631 a **41,5**, con surplus di circa 4 W e governor a 28,550%.

- **Causa dell'arresto:** nell'ultima iterazione tutti i 14 candidati cambiano
  `TorqueReferenceAboveRated` e la regola del rotore li respinge. Il migliore misura 4,7.
  Lo scarto massimo dalla velocità nominale è 5,2e-9 rad/s.
- **Precisione numerica:** la pressione di outlet calcolata dal simulatore avanza a gradini di circa
  0,003 Pa, cioè circa 7 unità sul nodo pressure. La chiusura attuale tollera 0,01 Pa. Scendere
  sotto 1 richiede una chiusura più precisa; non è ancora dimostrato che basti.
- **Correzione sulla fascia ufficiale:** dalla prova 43 in poi le previsioni "nella fascia ufficiale"
  non imponevano il rientro. Con il centro fuori fascia vietavano solo di allontanarsi ancora,
  quindi quei numeri non misurano il costo del rientro. Con il rientro imposto, nello stesso
  modello lineare e dal centro a 12.750, il massimo previsto è circa 1,29 milioni all'ampiezza
  200; ad ampiezze maggiori il risolutore non dà una soluzione certificata. Il costo reale
  resta sconosciuto. Le misure e i punti accettati non cambiano.

### Primo punto sotto il criterio

La [prova 52](../eng/contracts/r3-repaired-polish-search52.md) aggiunge la rifinitura sui gradini di
pressione e la tolleranza del rotore approvata, 1e-6 rad/s. Misura un punto a 0,483, poi il programma
si interrompe nella chiusura: i suoi 11 batch restano in `artifacts`, senza ricevuta. La
[prova 53](../eng/contracts/r3-repaired-polish-search53.md) ripete la stessa ricerca e la completa:
1.348 ricette, 4.070 passi runtime. Le misure dei primi 11 batch sono identiche.

- **Punto:** massimo 0,433, 0,483 e 0,424 ai tre checkpoint; potenza 5,000 MWe; portata pompe
  100,08 kg/s; livello drum 0,500; potenze termiche nette dei solidi nulle entro l'arrotondamento.
- **Conferma nella stessa iterazione:** otto candidati misurati sono sotto 1. Uno, a 0,864, rispetta
  anche tutte le soglie di previsione. Il punto finale a 0,483 ne manca una: errore di previsione
  sugli 81 residui pesati 11,2% contro il 10%.
- **Chiusura:** nessun punto finale stretto. All'equilibrio le portate in serie coincidono, la base
  perde molte direzioni e la chiusura non può produrre candidati. `integrated_root_observed` resta falso.
- **Governor, analisi lineare con il rientro imposto:** dal centro a 5.140 della prova 51, +0,1 punti
  a potenza e livello fissi lasciano i residui quasi invariati. Una famiglia di equilibri verso la
  fascia ufficiale è quindi plausibile, non dimostrata: servono circa +0,72 punti e i limiti di
  portata e pressione possono intervenire prima.

### Governor nella fascia ufficiale

Il massimo può salire fino a 5.000 durante il percorso, per decisione dell'utente; il criterio finale resta 1.

- [Prova 54](../eng/contracts/r3-repaired-governor-search54.md): 950 ricette, 2.868 passi runtime.
  Governor da 28,577% a 28,680%, massimo da 5.140 a 2.007. Poi nessun candidato: il modello
  accettava solo campioni limitati da valvola di stop o espansione, il nuovo centro è limitato
  dall'ammissione. L'adattamento della base era approvato ma mancava.
- [Prova 55](../eng/contracts/r3-repaired-governor-search55.md): 958 ricette, 2.898 passi runtime,
  dal punto a 0,483. La pendenza misurata vale per la portata minima della linea, qualunque elemento
  la limiti, e agisce anche su governor e valvola di controllo del checkpoint seguente. In tre passi
  il governor va da 28,550% a **29,285%**; massimo finale 936, 638 e 440 ai tre checkpoint,
  5,000 MWe, 100,05 kg/s, livello 0,500, surplus 0,2 kW, hotwell e feedwater-inventory a 20 kPa.
- **Equilibri vicini:** lungo il percorso il massimo misurato è 4 a 28,650%, 11 a 28,700% e 26 a
  28,750%. Il residuo finale segue la frazione che il passo conserva apposta, 0,3 per 3.106; la
  discesa da lì non è ancora stata provata.
- Nel registro della 55 la voce `start` riporta 41,488, il punto finale della prova 51 usato come
  riferimento; la partenza effettiva è 0,483.

### Radice nella fascia ufficiale

La [prova 56](../eng/contracts/r3-repaired-final-search56.md) riparte dal punto a 936 e torna alle regole
severe, senza il tetto di 5.000: 474 ricette, 1.438 passi runtime, una sola iterazione.

- **Discesa:** 42 dopo il primo passo, 1,89 e 0,78 dopo i due giri di correzione, **0,366** dopo la
  rifinitura sui gradini di pressione. Gli 11 candidati sotto 1 rispettano tutti ogni soglia.
- **Punto finale:** 0,366, 0,365 e 0,363 ai tre checkpoint; 5,000 MWe; 100,049 kg/s; livello 0,500;
  governor 29,285%; hotwell e feedwater-inventory a 20,00 kPa; potenze termiche nette nulle entro
  l'arrotondamento. Errore di previsione 0,04% contro il limite del 10%.
- **Chiusura:** `integrated_root_observed` è vero per la prima volta. La regola, dichiarata prima
  della misura, accetta come finale un candidato che rispetta già tutte le soglie, senza un'altra
  iterazione. Le soglie non cambiano.
- **Limite:** tre checkpoint, cioè tre passi da 10 ms. Non dimostra stabilità su 100 passi o 120 s.

### Conferma di 100 passi

La [prova 57](../eng/contracts/r3-repaired-confirmation57.md) esegue il punto della 56 senza modifiche, in
tre processi separati. Esito `CANDIDATE-CONFIRMED-100-STEPS`.

- **Identità:** le tre esecuzioni coincidono in ogni valore e i primi tre checkpoint sono quelli della 56.
- **Residui:** massimo 0,378 ai passi campionati e 0,388 su tutti, ai passi 79 e 80.
  Prima cala da 0,366 a circa 0,32, poi risale con il bilancio di energia di control-out, poi cala di nuovo.
- **Impianto:** sano e negli intervalli ufficiali a ogni passo; 5,000000 MWe, 100,04851 kg/s,
  livello 0,5000000 e governor 29,285000% invariati alle cifre riportate.
- **Bilanci:** ricalcolati offline a tutti i 102 checkpoint di ogni esecuzione, energia entro 0,0027 W.
- **Confronto:** la ricetta storica con C4, provata per collaudare la console, parte da un massimo di
  8,58 milioni ed esce dall'intervallo della portata pompe entro il passo 25.
- **Limite:** un secondo simulato. Non è la prova di 120 s né autorizza l'integrazione.

### Sonda di 120 secondi

La [prova 58](../eng/contracts/r3-repaired-long-probe58.md) porta lo stesso punto a 12.000 passi senza
correzioni. Esito `PROBE-MEETS-GATE-LIMITS-120-S`: zero passi fuori dai limiti della qualifica breve.

- **Impianto:** potenza entro 0,00000003 MWe da 5, pompe 100,048507–100,048508 kg/s, livello
  entro 0,0000000013 e governor entro 0,0000004 punti dai valori iniziali. Fasi invariate, pressioni spostate al più di 0,015 Pa.
- **Residui:** superano 1 dal passo 257 e oscillano fino a 6,89 al passo 10.237, senza crescere
  stabilmente; all'ultimo passo sono a 1,28. La qualifica breve non li limita. Il criterio di 1 vale per la
  radice e per la conferma di 100 passi.
- **Identità:** i primi 100 passi coincidono con la prova 57.
- **Limite:** è una diagnosi, non la qualifica ufficiale: il candidato non è integrato, equivalenza
  della baseline e ripetizione deterministica mancano.

Decisione dell'utente: il candidato integrato può cambiare anche popolazione neutronica,
temperature di combustibile e struttura, valvola di controllo e pompe di condensato e alimento.

### Integrazione del candidato

Il [contratto d'integrazione](../eng/contracts/r3-confirmed-candidate-integration59.md) porta in `src` il punto
delle prove 56–58, come metodo interno non predefinito
`CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine`.

- **Modifiche:** un file di `src`, solo righe aggiunte, e un nuovo file di test. Exact-V9, il
  vecchio candidato C4, il desktop e la chiusura predefinita non cambiano.
- **Identità:** stato dopo la preparazione e 100 passi coincidono bit per bit con la prova 57.
- **Suite ordinaria:** 1.411 superati, 168 espliciti esclusi, zero fallimenti; evidenze correnti PASS.
- **Riletture:** i contratti 25–58 vincolano il codice precedente, conservato in
  `eng/baselines/src-tests-before-integration59.zip`. Si rileggono in una cartella ricostruita.

### Qualifica R3 del candidato

La [qualifica 61](../eng/contracts/r3-confirmed-candidate-qualification61.md) usa passi e limiti della
Requalification 2. Esito `PASS-R3-QUALIFICATION-PENDING-REVIEW`.

- **Baseline:** 128 passi su 128 identici a Exact-V9.
- **Composizione:** 128 su 128; rispetto a Exact-V9 cambiano solo chiusura e punto iniziale dichiarato.
- **Determinismo:** 128 su 128, e due processi producono evidenze identiche byte per byte.
- **Tenuta:** 12.000 passi, zero violazioni. Il candidato C4 precedente è respinto dagli stessi limiti.
- **Suite ordinaria:** 1.411 superati, 173 espliciti esclusi, zero fallimenti; evidenze correnti PASS.
- **Tentativo 60:** non valido per un difetto del test, prima di creare l'impianto; conservato.
- **Accettato nella revisione:** la Requalification 2 cambiava solo la chiusura, questa anche il punto
  iniziale. I residui, non limitati da questa prova, arrivano a 6,89 nella sonda 58.

### Revisione di R3

La [revisione 62](../eng/contracts/r3-confirmed-candidate-review62.md) registra **R3 PASS**. Dieci controlli
conformi, fra cui 128 impronte di Exact-V9 identiche a quelle storiche, precedenti alle riparazioni di
`src`. Il PASS vale per 120 s a potenza costante.

### Conservazione, portata e revisione della verifica

Nel condensatore resta la stessa legge di limite termico, inventario e portata
massima. La portata viene ricalcolata dalle nuove energie: al primo Running
è circa 13,170705 kg/s, con limite termico attivo. Non è un invariante numerico.

Il primo protocollo di misura richiedeva erroneamente portate uguali all'ingresso
turbina. La loro differenza, 0,000172517 kg/s, coincide invece con l'accumulo
di massa. Il suo esito **non conforme resta congelato**. L'adjudication 2,
successiva alla misura e senza nuove chiamate fisiche, confronta accumulo e
trasferimenti: errore circa 3,5e-12 kg/s, entro la tolleranza originale 1e-6.
Anche i bilanci energetici rispettano 0,01 W. Il criterio di radice resta ≤1.

### Come leggere il confronto numerico precedente

I 335–357 kW della revisione vincolata erano massimi delle soluzioni ai minimi
quadrati, non limiti inferiori del massimo energetico. La nuova revisione
ottimizza direttamente quel massimo e trova 125,0 kW con i soli inventari e
74,8 kW con le sei grandezze aggiuntive, nei medesimi box. Il rapporto è 59,8%,
oltre la soglia diagnostica del 50%; i residui di massa restano importanti.
Sono previsioni lineari storiche, non ricette o prove di impossibilità fisica.
L'esito congelato precedente non viene riscritto.

</details>

## R4: ricontrollo lungo con la salita di carico

R4 ripete con il candidato R3 il percorso lungo di P1B: 600 s a 5 MWe, poi la salita a 6 MWe e un'ora di
osservazione. La domanda è se l'errore di pressione della chiusura altera ancora le portate in modo
rilevante. Con Exact-V9 la risposta fu sì.

| Passaggio | Esito |
| --- | --- |
| [Piano e collaudo 63](../eng/contracts/r4-materiality-calibration63.md) | PASS: il nuovo test ritrova tutti i risultati lunghi archiviati di Exact-V9. |
| [Prova 64 del candidato](../eng/contracts/r4-materiality-recheck64-review.md) | **Non superata**: salita ferma dopo 16,33 s, prima del comando di carico. |
| [Riparazione 66 di C4](../eng/contracts/c4-vapor-gap-repair66-review.md) | Non accettata: tre limiti incompatibili con i valori già presenti nella tabella. |
| [Riparazione 67 di C4](../eng/contracts/c4-vapor-gap-repair67-review.md) | PASS con criteri sostitutivi approvati; applicata a `src`. |
| [Seconda prova, contratto 68](../eng/contracts/r4-materiality-recheck68.md) | **Non superata**: salita ferma al passo 15.077. [Revisione](../eng/contracts/r4-materiality-recheck68-review.md). |

### Piano e collaudo

- **Collaudo:** ritrovati il comando al passo 2.785, 3 punti di controllo su 3, 360 stati, 288 portate,
  16 finestre, 25 tendenze e la classificazione CONFIRMED.
- **Correzione prima della prova:** durante la salita il drenaggio dell'umidità può essere zero, perché con vapore
  secco lo è correttamente anche in Exact-V9. La [correzione](../eng/contracts/r4-materiality-recheck64-proposal.md)
  fu approvata prima di eseguire il candidato.

### Prova 64 del candidato

**Esito: `R4-TRAJECTORY-BLOCKING`.** I 600 s a 5 MWe sono completi e stabili. La salita si ferma dopo
16,33 s, in modo identico in due processi. La materialità non è stata valutata.

C4 copriva il vapore appena surriscaldato fino a 100 J/kg oltre la saturazione, poi non rispondeva fino alla
prima riga della tabella. Lo stato rifiutato era a 100,05 J/kg. R3 non lo incontrava perché resta a potenza
costante.

### Riparazione della chiusura C4

Un ultimo tentativo, usato solo quando tutti gli altri rami falliscono, raccorda l'ultimo stato già risolto con la
prima riga della tabella del vapore.

- **Stati già risolti:** nessuno cambiato su 10,3 milioni di confronti; i record di R3 sono identici.
- **Stati aggiunti:** sempre compresi fra i due valori esistenti confinanti.
- **Criteri:** tre limiti della prova 66 sono stati sostituiti dopo avere visto le misure, con approvazione
  dell'utente. La prova 66 resta conservata come non accettata.
- **Ambito:** C4 resta opzionale. La riparazione non dimostra che la salita di R4 arrivi in fondo.

### Seconda prova 68 e salto nel liquido

**Esito: `R4-TRAJECTORY-BLOCKING`.** I 600 s a 5 MWe sono completi. La salita riceve il comando al passo 2.788 e si
ferma al passo 15.077, in modo identico in due processi. La materialità non è stata valutata.

Il nodo `pressure` si è avvicinato al punto in cui C4 cambia formula per il liquido: da 903 a 57 J/kg. Lì la pressione
salta da 6,641 a 6,812 MPa, mentre le portate ne richiedono circa 6,78. Il lato errato è la formula semplificata; la
tabella concorda con IF97 entro 0,5 kPa in quel punto.

Un raccordo lineare a volume costante, provato solo come calcolo, riduce l'errore massimo da 424,6 a 7,5 kPa. Cambia
però stati già risolti, compresi tre nodi del punto R3.

### Riparazione del liquido e nuovo punto R3

- **[Riparazione 70](../eng/contracts/c4-liquid-seam-repair70.md):** fra il liquido saturo e la prima riga della tabella pressione e
  temperatura sono interpolate a volume costante. Il salto scende da oltre 1.500 kPa a meno di 0,005 kPa ai confini del raccordo.
- **[Punto 71](../eng/contracts/r3-seam-equilibrium71.md):** ritrovato con minimi quadrati sui residui misurati, aggiungendo il bilancio termico di
  combustibile e struttura. Massimo 0,953 su 100 passi, in tre processi identici.
- **[Qualifica 72](../eng/contracts/r3-confirmed-candidate-qualification72.md):** stessi limiti della 61, nessuna violazione. Exact-V9
  identico alle impronte della 61.

## Handoff

La causa della deriva è confermata; la riparazione del ricircolo è confermata a 5 MWe e nella manovra 5→6→5. La versione 10 è attiva. La nuova interfaccia ha tutte e dieci le schermate, ma non è ancora predefinita. La prossima attività è
la prova a mano dell'utente ([da dove si riprende](INTERFACCIA.md#da-dove-si-riprende)); dopo la chiusura dell'interfaccia si riprende il [contratto 128](../eng/contracts/turbine-candidate128.md), in pausa dopo la [chiusura di M10](../eng/contracts/m10-closure126.md). Il contratto 124 si rilegge, ora che `src` e `tests` sono cambiati, dalla cartella ricostruita con `baseline-restore-124`. Con l'attivazione `src` e `tests` sono cambiati: le prove da 118 a 122 si rileggono
dalla cartella ricostruita con `baseline-restore-122`. La prova P4 113 si
rilegge dalla cartella ricostruita con `baseline-restore-113`. P3-R1, VR4, VR3, R5 e R4 si
rileggono dalla cartella ricostruita con `baseline-restore-94`, perché `src` e `tests` sono cambiati,
senza avviare l'impianto:

```powershell
dotnet build eng/diagnostics/P3DriftConfirm -c Release
dotnet eng/diagnostics/P3DriftConfirm/bin/Release/net10.0/NuclearReactorSimulator.Application.Tests.dll review
dotnet build eng/diagnostics/P3DriftOwner -c Release
dotnet eng/diagnostics/P3DriftOwner/bin/Release/net10.0/NuclearReactorSimulator.Application.Tests.dll review
dotnet build eng/diagnostics/Vr4DecayHeat -c Release
dotnet eng/diagnostics/Vr4DecayHeat/bin/Release/net10.0/Vr4DecayHeat.dll review
dotnet build eng/diagnostics/Vr3Xenon -c Release
dotnet eng/diagnostics/Vr3Xenon/bin/Release/net10.0/Vr3Xenon.dll review
dotnet build eng/diagnostics/R5Reentry -c Release
dotnet eng/diagnostics/R5Reentry/bin/Release/net10.0/NuclearReactorSimulator.Simulation.Tests.dll review
dotnet build eng/diagnostics/R4Judgement76 -c Release
dotnet eng/diagnostics/R4Judgement76/bin/Release/net10.0/R4Judgement76.dll review
dotnet eng/diagnostics/R4ThirdRun/bin/Release/net10.0/R4ThirdRun.dll review
dotnet build eng/diagnostics/R4ReferenceGap -c Release
dotnet eng/diagnostics/R4ReferenceGap/bin/Release/net10.0/R4ReferenceGap.dll
```

Prima di modificare `src` o `tests` occorre archiviarli: ogni nuovo contratto li vincola. Lo stato precedente alla riparazione 97 è già archiviato.

I protocolli sono in C#. Ogni contratto vincola il codice per cui è stato scritto, quindi le riletture usano una
cartella nuova, fuori dal progetto, ricostruita da un archivio:

| Prove da rileggere | Comando per creare la cartella | Archivio in `eng/baselines/` |
| --- | --- | --- |
| 25–58 | `baseline-restore` | `src-tests-before-integration59.zip` |
| Qualifica 61 e revisione 62 | `baseline-restore-r3` | `src-tests-after-r3-review62.zip` |
| R4: collaudo 63 e prova 64 | `baseline-restore-r4` | `src-tests-after-r4-recheck64.zip` |
| Riparazione 67 e prova 68 | `baseline-restore-68` | `src-tests-after-r4-recheck68.zip` |
| 72, 74, 76, 79, 83, 87, 92 e 94 | `baseline-restore-94` | `src-tests-after-p3r1-94.zip` |

La riparazione 70 e la qualifica 72 si verificano invece sul codice attuale:

```powershell
dotnet build src/NuclearReactorSimulator.Simulation -c Release
dotnet build eng/diagnostics/C4LiquidRepair -c Release
dotnet eng/diagnostics/C4LiquidRepair/bin/Release/net10.0/NuclearReactorSimulator.Simulation.Tests.dll
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll qualification72 review
```

Esempio per una prova 25–58, dalla radice del progetto:

```powershell
$dll = "$PWD\eng\diagnostics\R3Protocol\bin\Release\net10.0\R3Protocol.dll"
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet $dll baseline-restore C:\percorso\nuova-cartella
cd C:\percorso\nuova-cartella
dotnet $dll trial58 review
```

Elenco completo; nella copia usare `dotnet $dll` al posto del percorso relativo:

```powershell
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll self-test
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll replay25
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial26 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial27 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial28 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial29 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial30 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial31 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial32 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial33 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial34 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial35 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial36 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial37 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial38 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial39 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial40 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial41 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial42 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial43 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial44 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial45 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial46 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial47 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial48 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial49 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial50 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial51 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial53 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial55 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial56 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial57 review
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial58 review
```

Gli script Python delle prove 1–25 restano archivio fissato dai contratti e non
servono per proseguire. `replay25` ricalcola giudizio e passo ottimo dalle misure
congelate. I replay devono confermare l'evidenza congelata,
compresi i rifiuti delle prove 23–26; non chiamano l'impianto. PASS dell'evidenza non equivale a
PASS dell'equilibrio. R3 è PASS nella revisione 62; M10 resta aperto.

1. Leggere gli esiti della [prova 26](../eng/frozen-evidence/r3-repaired-suction-pair26/04-analysis.json)
   e della [prova 27](../eng/frozen-evidence/r3-repaired-suction-branch27/04-analysis.json).
2. Non usare come partenza i punti finali delle prove 31–33: hotwell è già in
   pressione. Il calcolo del passo della prova 33 è riutilizzabile.
3. Ricavare le temperature dei solidi dalla temperatura risolta di outlet, non dalle
   derivate. Mantenere il controllo dei rami nei checkpoint. Se la
   radice cade nel gradino di suction, correggere la continuità del risolutore C4 in un'attività separata:
   modifica `src` e richiede nuove identità di riferimento. Conservare obiettivo sui 75 residui,
   scale, vincoli termici e operativi, margini delle capacità e soglie di
   previsione: non promuovere il punto 25 rilassando il controllo operativo.
4. Riesaminare la famiglia di variabili solo se i passi accoppiati non seguono la
   previsione. Le riserve iniziali di hotwell e
   suction non dimostrano permanenza di fase per 100 passi. Nessun seed
   o nuovo guadagno dei controllori è implicato.

Una radice osservata richiede ancora revisione, conferme indipendenti di 100
passi, R3 e la [sequenza di chiusura](ROADMAP.md#3-che-cosa-manca-dopo-r3-per-chiudere-m10).
Nessuna nuova ricerca o prova lunga è attualmente in corso.

## Evidenze e verifiche

| Riferimento | Ambito |
| --- | --- |
| [Piano revisionato](../eng/contracts/r3-stage-transport-ownership-repair-planning1.md) | Quattro file produttivi, identità storiche e portata del condensatore. |
| [Misura 1](../eng/contracts/r3-stage-transport-ownership-repair1.md) e [ricevuta](../eng/r3-stage-transport-ownership-repair1-returned.json) | Due ricette, verifiche preliminari e primo esito non conforme conservato. |
| [Adjudication 2](../eng/contracts/r3-stage-transport-repair-adjudication2.md) e [ricevuta](../eng/r3-stage-transport-repair-adjudication2-returned.json) | Verifica corretta del bilancio con accumulo, senza nuove misure. |
| [Obiettivo energetico](../eng/contracts/r3-op-energy-objective-review2.md) | Confronto coerente del massimo nel modello lineare storico. |
| [Diagnosi del punto riparato](../eng/contracts/r3-repaired-raw-owner-diagnostic1.md) e [ricevuta](../eng/r3-repaired-raw-owner-diagnostic1-returned.json) | Due ripetizioni identiche, scambi termici e bilanci di exhaust; nessuna perturbazione o ricerca. |
| [Sensibilità accoppiate](../eng/contracts/r3-repaired-coupled-sensitivity1.md) e [ricevuta](../eng/r3-repaired-coupled-sensitivity1-returned.json) | 82 ricette, sei direzioni indipendenti validate e confronto della sonda combinata; nessuna proposta o ricerca. |
| [Raffinamento delle direzioni](../eng/contracts/r3-repaired-missing-directions2.md) e [ricevuta](../eng/r3-repaired-missing-directions2-returned.json) | 70 ricette; tre colonne iniziali recuperate e decomposizione della coppia. |
| [Misura delle trenta direzioni](../eng/contracts/r3-repaired-complete-basis3.md) e [ricevuta](../eng/r3-repaired-complete-basis3-returned.json) | 362 ricette; 19 colonne selezionate e rango numerico diagnostico 19. Base incompleta, nessuna proposta o ricerca. |
| [Direzioni nei rami](../eng/contracts/r3-repaired-branch-basis4.md) e [ricevuta](../eng/r3-repaired-branch-basis4-returned.json) | 394 ricette; 28 direzioni, quattro unilaterali. |
| [Direzioni vapore accoppiate](../eng/contracts/r3-repaired-steam-directions5.md) e [ricevuta](../eng/r3-repaired-steam-directions5-returned.json) | 114 ricette; base direzionale di rango numerico 30. |
| [Proposte 6](../eng/contracts/r3-repaired-proposal-trial6.md) e [ricevuta](../eng/r3-repaired-proposal-trial6-returned.json) | Sei ricette; previsioni fallite, nessuna ricerca. |
| [Attribuzione del minimo](../eng/contracts/r3-repaired-flow-minimum7.md) e [ricevuta](../eng/r3-repaired-flow-minimum7-returned.json) | Ricostruzione del primo passo senza nuove simulazioni; prima guardia errata conservata. |
| [Capacità a tutti i checkpoint](../eng/contracts/r3-repaired-capacity-observation8.md) e [ricevuta](../eng/r3-repaired-capacity-observation8-returned.json) | 38 ricette ripetute; minimo riprodotto esattamente, vincitori e margini osservati. Nessun modello o proposta. |
| [Modello del minimo](../eng/contracts/r3-repaired-capacity-minimum-model9.md) e [ricevuta](../eng/r3-repaired-capacity-minimum-model9-returned.json) | Zero passi runtime; proposte della prova 6 previste entro 1,8e-4, confronto retrospettivo. Primo replay fallito conservato. |
| [Proposte prospettiche](../eng/contracts/r3-repaired-minimum-proposals10.md) e [ricevuta](../eng/r3-repaired-minimum-proposals10-returned.json) | 14 ricette ripetute; sei previsioni su tre rami tutte conformi, errore massimo 4,7e-4. Nessuna ricerca. |
| [Capacità nelle altre 22 direzioni](../eng/contracts/r3-repaired-capacity-observation11.md) e [ricevuta](../eng/r3-repaired-capacity-observation11-returned.json) | 90 ricette ripetute; 17 direzioni senza effetto sulla portata, cinque con cambio di vincitore. Nessun modello o proposta. |
| [Modello sulle 30 direzioni](../eng/contracts/r3-repaired-capacity-minimum-model12.md) e [ricevuta](../eng/r3-repaired-capacity-minimum-model12-returned.json) | Zero passi runtime; 12 confronti con record non usati nella stima entro 2,4e-3. Retrospettivo. |
| [Proposte sulle 30 direzioni](../eng/contracts/r3-repaired-minimum-proposals13.md) e [ricevuta](../eng/r3-repaired-minimum-proposals13-returned.json) | 18 ricette ripetute; otto previsioni su quattro sequenze tutte conformi, errore massimo 1,8e-3. Nessuna ricerca. |
| [Limite del passo](../eng/contracts/r3-repaired-step-limit14.md) e [ricevuta](../eng/r3-repaired-step-limit14-returned.json) | Zero passi runtime; 30 programmi lineari certificati e limite inferiore calcolato a mano. Oltre le ampiezze campionate è estrapolazione. |
| [Leva di exhaust](../eng/contracts/r3-repaired-exhaust-lever15.md) e [ricevuta](../eng/r3-repaired-exhaust-lever15-returned.json) | 22 ricette entro ±2%, nessun annullamento della combinazione al limite positivo. |
| [Dominio positivo di exhaust](../eng/contracts/r3-repaired-exhaust-domain16.md) e [ricevuta](../eng/r3-repaired-exhaust-domain16-returned.json) | 12 ricette fino a +4%; cambio di segno fra +3,5% e +4%, massa e ciclo non in equilibrio. |
| [Bilanci accoppiati](../eng/contracts/r3-repaired-exhaust-balance17.md) e [ricevuta](../eng/r3-repaired-exhaust-balance17-returned.json) | Quattro ricette; arresto iniziale per cambio di fase di hotwell, conservato. |
| [Riserva iniziale e bilanci locali](../eng/contracts/r3-repaired-exhaust-branch18.md) e [ricevuta](../eng/r3-repaired-exhaust-branch18-returned.json) | 24 ricette, due aggiornamenti: exhaust bilanciato solo al primo checkpoint. |
| [Potenza globale](../eng/contracts/r3-repaired-cycle-power19.md) e [ricevuta](../eng/r3-repaired-cycle-power19-returned.json) | Otto ricette; due previsioni conformi, potenza netta iniziale annullata al punto intero. Nessuna radice integrata. |
| [Nuova base locale](../eng/contracts/r3-repaired-local-basis20.md) e [ricevuta](../eng/r3-repaired-local-basis20-returned.json) | 260 ricette, 22 direzioni; 390 minimi ricostruiti esattamente. |
| [Raffinamento locale](../eng/contracts/r3-repaired-local-refinement21.md) e [ricevuta](../eng/r3-repaired-local-refinement21-returned.json) | 196 ricette, recuperate le otto direzioni mancanti: 28 centrali e due unilaterali; rango diagnostico 30. |
| [Nuove proposte](../eng/contracts/r3-repaired-local-proposals22.md) e [ricevuta](../eng/r3-repaired-local-proposals22-returned.json) | Otto ricette; due previsioni conformi, quattro direzioni effettive. Metrica diagnostica ridotta, massimo originale in lieve aumento. |
| [Obiettivo originale](../eng/contracts/r3-repaired-root-objective23.md) e [ricevuta](../eng/r3-repaired-root-objective23-returned.json) | Otto ricette; −5,35% con giudizio completo conforme, passo al 50% escluso per inviluppo e termica. |
| [Vincoli operativi](../eng/contracts/r3-repaired-envelope-objective24.md) e [ricevuta](../eng/r3-repaired-envelope-objective24-returned.json) | Otto ricette; inviluppo e termica conformi, cambio di fase di suction al primo Running. |
| [Riserva accoppiata](../eng/contracts/r3-repaired-suction-reserve25.md) e [ricevuta](../eng/r3-repaired-suction-reserve25-returned.json) | Otto ricette; −21,36% con fasi e inviluppo conservati, previsione operativa non conforme. Nessun aggiornamento di ricerca. |
| [Coppia di suction](../eng/contracts/r3-repaired-suction-pair26.md) e [ricevuta](../eng/r3-repaired-suction-pair26-returned.json) | 14 ricette in C#; modello per ramo conforme in quattro sonde su cinque, una fuori inviluppo. Modello additivo non conforme. |
| [Proposte per ramo](../eng/contracts/r3-repaired-suction-branch27.md) e [ricevuta](../eng/r3-repaired-suction-branch27-returned.json) | Otto ricette in C#; −10,69% e −21,36%, entrambe conformi e ammissibili alla revisione. Nessun aggiornamento di ricerca. |
| [Base ricentrata](../eng/contracts/r3-repaired-recentered-basis28.md) e [ricevuta](../eng/r3-repaired-recentered-basis28-returned.json) | 724 ricette in C#; trenta direzioni centrali attorno al punto 27. Passo successivo solo previsto. |
| [Passo ricentrato](../eng/contracts/r3-repaired-recentered-step29.md) e [ricevuta](../eng/r3-repaired-recentered-step29-returned.json) | Dieci ricette in C#; tre frazioni conformi fino a −9,55%. Il passo originale della prova 28 è respinto offline. |
| [Passi accoppiati](../eng/contracts/r3-repaired-coupled-ladder30.md) e [ricevuta](../eng/r3-repaired-coupled-ladder30-returned.json) | 124 ricette in C#; sessanta punti, migliore ammissibile a −6,33%. Fallimenti dei passi ampi conservati. |
| [Ricerca con base rimisurata](../eng/contracts/r3-repaired-recentering-search31.md) e [ricevuta](../eng/r3-repaired-recentering-search31-returned.json) | 872 ricette in C#; tre iterazioni accettate, −26,85%, poi stallo dichiarato. |
| [Ricerca sulla riduzione misurata](../eng/contracts/r3-repaired-decrease-search32.md) e [ricevuta](../eng/r3-repaired-decrease-search32-returned.json) | 4.412 ricette in C#; tredici passi, −80,98%. Chiusura con tutte le soglie non riuscita. |
| [Ricerca orientata al massimo](../eng/contracts/r3-repaired-peak-search33.md) e [ricevuta](../eng/r3-repaired-peak-search33-returned.json) | 5.352 ricette in C#; massimo 77.463 e soglie rispettate, con hotwell a 931 kPa. |
| [Ricerca con pressioni limitate](../eng/contracts/r3-repaired-pressure-search34.md) e [ricevuta](../eng/r3-repaired-pressure-search34-returned.json) | 3.762 ricette in C#; massimo 347.812 con hotwell a 29,4 kPa. Arresto sul gradino del risolutore. |
| [Suction oltre il gradino](../eng/contracts/r3-repaired-branch-search35.md) e [ricevuta](../eng/r3-repaired-branch-search35-returned.json) | 4.062 ricette in C#; massimo 149.557 con rami stabili. Arresto sul limite termico. |
| [Correzione termica](../eng/contracts/r3-repaired-thermal-search36.md) e [ricevuta](../eng/r3-repaired-thermal-search36-returned.json) | 866 ricette in C#; nessun miglioramento. Causa individuata nella tabella di outlet. |
| [Chiusura termica esatta](../eng/contracts/r3-repaired-closed-thermal-search37.md) e [ricevuta](../eng/r3-repaired-closed-thermal-search37-returned.json) | 3.102 ricette in C#; massimo 69.628. Surplus globale di circa 205 kW. |
| [Surplus nel passo](../eng/contracts/r3-repaired-surplus-search38.md) e [ricevuta](../eng/r3-repaired-surplus-search38-returned.json) | 3.682 ricette in C#; massimo 66.445 e surplus 157,6 kW. Limiti in conflitto con l'equilibrio. |
| [Margini e governor aperti](../eng/contracts/r3-repaired-open-search39.md) e [ricevuta](../eng/r3-repaired-open-search39-returned.json) | 1.426 ricette in C#; massimo 66.173. Calcolo del passo da correggere. |
| [Passo esatto certificato](../eng/contracts/r3-repaired-exact-search40.md) e [ricevuta](../eng/r3-repaired-exact-search40-returned.json) | 1.252 ricette in C#; massimo 65.869. Discesa locale quasi esaurita con i limiti attuali. |
| [Cambi di ramo e governor](../eng/contracts/r3-repaired-wide-search41.md) e [ricevuta](../eng/r3-repaired-wide-search41-returned.json) | 940 ricette in C#; massimo 65.837. Discesa bloccata dal limite di ebollizione. |
| [Confronto fra partenze](../eng/contracts/r3-repaired-start-search42.md) e [ricevuta](../eng/r3-repaired-start-search42-returned.json) | 2.686 ricette in C#; cinque partenze, finale 66.014. Salto di pressione fra formule del liquido. |
| [Chiusura delle pressioni](../eng/contracts/r3-repaired-pressure-closed43.md) e [ricevuta](../eng/r3-repaired-pressure-closed43-returned.json) | 3.412 ricette in C#; massimo 61.198 con governor a 29,176%, fuori dalla fascia ufficiale. |
| [Linea vapore](../eng/contracts/r3-repaired-steam-closed44.md) e [ricevuta](../eng/r3-repaired-steam-closed44-returned.json) | 1.938 ricette in C#; massimo 59.820 con governor a 29,152%, fuori dalla fascia ufficiale. |
| [Scambio stop-expansion](../eng/contracts/r3-repaired-switch-search45.md) e [ricevuta](../eng/r3-repaired-switch-search45-returned.json) | 778 ricette in C#; base completa, nessun passo accettato. |
| [Legge delle pompe](../eng/contracts/r3-repaired-pump-search46.md) e [ricevuta](../eng/r3-repaired-pump-search46-returned.json) | 1.568 ricette in C#; massimo 58.775 con governor a 29,128%, fuori dalla fascia ufficiale. |
| [Rientro termico](../eng/contracts/r3-repaired-return-search47.md) e [ricevuta](../eng/r3-repaired-return-search47-returned.json) | 1.184 ricette in C#; massimo 54.615 con governor a 29,057%, fuori dalla fascia ufficiale. |
| [Scambio nei bilanci dipendenti](../eng/contracts/r3-repaired-stage-search48.md) e [ricevuta](../eng/r3-repaired-stage-search48-returned.json) | 3.514 ricette in C#; massimo 45.041 con governor a 28,924%, fuori dalla fascia ufficiale. |
| [Pressione di outlet chiusa](../eng/contracts/r3-repaired-outlet-search49.md) e [ricevuta](../eng/r3-repaired-outlet-search49-returned.json) | 6.642 ricette in C#; massimo 11.631 con governor a 28,579%, fuori dalla fascia ufficiale. |
| [Dominio centrato](../eng/contracts/r3-repaired-center-search50.md) e [ricevuta](../eng/r3-repaired-center-search50-returned.json) | 710 ricette in C#; fermata da un difetto della selezione, nessun punto nuovo. |
| [Dominio centrato, selezione corretta](../eng/contracts/r3-repaired-center-search51.md) e [ricevuta](../eng/r3-repaired-center-search51-returned.json) | 2.808 ricette in C#; massimo 41,5 con governor a 28,550%, fuori dalla fascia ufficiale. |
| [Sotto il criterio](../eng/contracts/r3-repaired-polish-search53.md) e [ricevuta](../eng/r3-repaired-polish-search53-returned.json) | 1.348 ricette in C#; massimo 0,483 con governor a 28,550%, fuori dalla fascia ufficiale. |
| [Governor nella fascia ufficiale](../eng/contracts/r3-repaired-governor-search55.md) e [ricevuta](../eng/r3-repaired-governor-search55-returned.json) | 958 ricette in C#; governor 29,285%, massimo 936. |
| [Radice nella fascia ufficiale](../eng/contracts/r3-repaired-final-search56.md) e [ricevuta](../eng/r3-repaired-final-search56-returned.json) | 474 ricette in C#; massimo 0,366, governor 29,285%, tutte le soglie rispettate. |
| [Conferma di 100 passi](../eng/contracts/r3-repaired-confirmation57.md) e [ricevuta](../eng/r3-repaired-confirmation57-returned.json) | Tre esecuzioni identiche in C#; massimo 0,388, ogni passo negli intervalli ufficiali. |
| [Sonda di 120 s](../eng/contracts/r3-repaired-long-probe58.md) e [ricevuta](../eng/r3-repaired-long-probe58-returned.json) | 12.000 passi in C#, zero violazioni dei limiti della qualifica breve; diagnosi, non qualifica. |
| [Integrazione del candidato](../eng/contracts/r3-confirmed-candidate-integration59.md) e [contratto](../eng/r3-confirmed-candidate-integration59-contract.json) | Metodo interno separato; 100 passi identici alla prova 57; Exact-V9 invariato. |
| [Qualifica R3](../eng/contracts/r3-confirmed-candidate-qualification61.md) e [ricevuta](../eng/r3-confirmed-candidate-qualification61-returned.json) | Equivalenza, determinismo e 120 s conformi. |
| [Revisione R3](../eng/contracts/r3-confirmed-candidate-review62.md) e [decisione](../eng/r3-confirmed-candidate-review62-decision.json) | R3 PASS; R4 pianificabile, produzione invariata. |
| [Piano e collaudo R4](../eng/contracts/r4-materiality-calibration63.md) e [ricevuta](../eng/r4-materiality-calibration63-returned.json) | Risultati storici di Exact-V9 riprodotti. |
| [Prova R4](../eng/contracts/r4-materiality-recheck64.md) e [revisione](../eng/contracts/r4-materiality-recheck64-review.md) | R4 non superato: vuoto nella chiusura C4 dopo 16,33 s di salita. |
| [Riparazione C4](../eng/contracts/c4-vapor-gap-repair66.md) ed [esito](../eng/contracts/c4-vapor-gap-repair66-review.md) | Prova 66 non accettata: tre criteri incompatibili con la tabella esistente. |
| [Riparazione applicata](../eng/contracts/c4-vapor-gap-repair67.md) ed [esito](../eng/contracts/c4-vapor-gap-repair67-review.md) | PASS; stati esistenti e record R3 identici. |
| [Seconda prova R4](../eng/contracts/r4-materiality-recheck68.md) e [contratto](../eng/r4-materiality-recheck68-contract.json) | [Revisione](../eng/contracts/r4-materiality-recheck68-review.md) e [ricevuta](../eng/r4-materiality-recheck68-returned.json): R4 non superato, salto di pressione di C4 nel liquido. |
| [Riparazione del liquido](../eng/contracts/c4-liquid-seam-repair70.md) ed [esito](../eng/frozen-evidence/c4-liquid-seam-repair70/result.txt) | PASS; salto chiuso, tre pressioni del punto R3 cambiate. |
| [Punto 71](../eng/contracts/r3-seam-equilibrium71.md) ed [esito](../eng/frozen-evidence/r3-seam-equilibrium71/result.txt) | Confermato per 100 passi in tre processi identici. |
| [Qualifica R3 72](../eng/contracts/r3-confirmed-candidate-qualification72.md) e [revisione](../eng/contracts/r3-confirmed-candidate-review73.md) | R3 PASS, approvato. |
| [Terza prova R4](../eng/contracts/r4-materiality-recheck74.md) e [ricevuta](../eng/r4-materiality-recheck74-returned.json) | `R4-REFERENCE-GAP`. [Revisione](../eng/contracts/r4-materiality-recheck74-review.md) e [diagnosi](../eng/frozen-evidence/r4-reference-gap75/result.txt). |
| [Giudizio R4 76](../eng/contracts/r4-materiality-judgement76.md) e [ricevuta](../eng/r4-materiality-judgement76-returned.json) | `R4-PASS-PENDING-REVIEW`; [revisione 77](../eng/contracts/r4-materiality-review77.md): R4 PASS. |
| [R5, contratto 79](../eng/contracts/r5-vr2-reentry79.md) e [ricevuta](../eng/r5-vr2-reentry79-returned.json) | `R5-PASS-PENDING-REVIEW`; [revisione 81](../eng/contracts/r5-vr2-review81.md): R5 PASS. [Scansione del vapore](../eng/frozen-evidence/r5-vapor-scan80/result.txt). |
| [VR3, contratto 83](../eng/contracts/vr3-iodine-xenon83.md) e [ricevuta](../eng/vr3-iodine-xenon83-returned.json) | `VR3-BOUNDED-PENDING-REVIEW`; [revisione 85](../eng/contracts/vr3-iodine-xenon-review85.md) approvata. [Scansione successiva](../eng/frozen-evidence/vr3-rate-gap-scan84/result.txt). |
| [VR4, contratto 87](../eng/contracts/vr4-decay-heat87.md) e [ricevuta](../eng/vr4-decay-heat87-returned.json) | `REFERENCE-GAP-NO-CANONICAL-PRODUCTION-CONFIG`; [revisione 88](../eng/contracts/vr4-decay-heat-review88.md) approvata. |
| [VR1, contratto 90](../eng/contracts/vr1-point-kinetics-archive90.md) e [ricevuta](../eng/vr1-point-kinetics-archive90-returned.json) | `REFERENCE-CONCORDANT`. Controllo: `python eng/diagnostics/vr1_archive90.py check`. |
| [Sintesi](validation/README.md) e [decisioni](validation/MODEL_DECISIONS.md) | Ambito delle conclusioni e vincoli durevoli. |

Verifiche del 31 dicembre 2026, dopo la riparazione 70 di C4. Compilazione Release: **zero avvisi e zero errori**.
Suite ordinaria completa:
**1.428 superati, 177 espliciti esclusi, zero fallimenti**.
PASS anche le evidenze correnti, incluso Exact-V9.

### Note di esecuzione delle prove precedenti

Queste note valgono per il codice del momento: «invariato» si riferisce agli alberi `src` e `tests` di allora.

Il controllo ordinario del vecchio CSV C4 è stato separato dalla regressione
attiva: dati e valori attesi storici restano intatti, nessun controllo ordinario
è stato spostato fra gli espliciti.
Il pacchetto conserva i log dei fallimenti iniziali e il successivo PASS completo.
Le console separate di diagnosi e sensibilità e il runner riutilizzabile compilano senza avvisi o errori;
preflight, fixture e replay PASS. Gli alberi `src` e `tests` coincidono con
quelli della suite completa appena citata, che non è stata rieseguita per
queste sole aggiunte diagnostiche.
La revisione del minimo conserva il primo rifiuto del controllo sulle frazioni
esattamente zero. Le frazioni circa 5,55e-21 e 1,11e-20 producono invece
esattamente gli stessi ingressi in `baseline * (1 + frazione)` in binary64.
La correzione del controllo, dichiarata dopo quel rifiuto, non ha aggiunto
chiamate fisiche; codice, specifica, contratto e log originali restano congelati.
La console `R3CapacityObservation` compila senza avvisi o errori; fixture,
preflight, acquisizione e replay della prova 8 PASS, con alberi `src` e `tests`
identici a quelli della prova 6. Fixture, analisi e replay della revisione 9
PASS, senza compilazione né passi runtime; i replay 6–8 restano PASS.
Per la prova 10 la console è stata ricompilata senza avvisi o errori: gli hash
degli assembly differiscono da quelli della prova 8, ma la baseline misurata
coincide esattamente con il suo record congelato. Fixture, preflight,
acquisizione e replay PASS, con alberi `src` e `tests` invariati; i replay 6–9
restano PASS.

Le prove 15–16 usano gli stessi alberi produttivi e di test. Compilazione
delle console senza avvisi o errori; fixture, preflight, bilanci e replay
PASS nei rispettivi ambiti. La nuova console modifica solo la convalida
del dominio diagnostico delle richieste; la suite ordinaria citata sopra
non è stata rieseguita per queste sole aggiunte a `eng/`.

Anche le prove 17–19 mantengono identici gli alberi `src` e `tests`: solo
console e protocolli in `eng/`, compilati senza avvisi o errori. Fixture,
bilanci e replay PASS; 36 ricette complessive e 122 passi runtime effettivi.
La suite ordinaria completa non è stata rieseguita per queste aggiunte.
Il rifiuto della prova 17 è conservato; le prove successive dichiarano prima
della misura le proprie eccezioni, senza alterarne il risultato.

Le prove 20–22 aggiungono 464 ricette e 1.398 passi runtime. Compilazione
della nuova console senza avvisi o errori, riusata senza modifiche nelle
prove 21–22; fixture, replay e bilanci PASS. Errore energetico globale
massimo inferiore a 0,0035 W, contro 0,01 W. Gli alberi `src` e `tests`,
il payload C4 e le vecchie evidenze rimangono invariati; la suite ordinaria
non è stata rieseguita per queste sole aggiunte diagnostiche.

Le prove 23–25 usano senza modifiche la console già compilata e gli stessi
alberi produttivi e di test: 24 ricette e 78 passi runtime, con fixture,
preflight e replay PASS. I bilanci energetici chiudono entro 0,00224 W,
contro 0,01 W. I giudizi negativi delle singole proposte restano congelati;
la suite ordinaria non è stata rieseguita per queste aggiunte Python.

La prova 26 usa la console C# `R3Protocol` e la console di misura della prova 20,
ricompilate senza avvisi o errori: 14 ricette e 44 passi runtime. Autotest,
preflight e replay PASS; bilanci energetici entro 0,00245 W, contro 0,01 W.
Alberi `src` e `tests` invariati; suite ordinaria non rieseguita.

La prova 27 aggiunge 8 ricette e 26 passi runtime con la stessa console di misura.
Fixture, preflight e replay PASS; bilanci energetici entro 0,0037 W, contro 0,01 W.

La prova 28 aggiunge 724 ricette e 2.174 passi runtime con una nuova console di
misura: stessa fisica, dominio letto dal contratto. Baseline e centro identici ai
record precedenti; fixture, preflight e replay PASS; energia entro 0,0034 W.

La prova 29 aggiunge 10 ricette e 32 passi runtime. Un primo preflight ha respinto
una coordinata composta fuori dal dominio, prima di ogni misura; il contratto è
stato rigenerato con il vincolo. Fixture, preflight finale e replay PASS.

La prova 30 aggiunge 124 ricette e 374 passi runtime con la console
`R3CoupledObservation`: stessa fisica, dominio più ampio. Fixture, preflight e
replay PASS.

La prova 31 aggiunge 872 ricette e 2.628 passi runtime in sei batch, con la console
`R3SearchObservation`. La rilettura ripercorre tutta la ricerca e ritrova le stesse
richieste, previsioni e scelte. Fixture e replay PASS; energia entro 0,0042 W.

La prova 32 aggiunge 4.412 ricette e 13.296 passi runtime in trenta batch con la
stessa console. Fixture e replay PASS; energia entro 0,0042 W.

La prova 33 aggiunge 5.352 ricette e 16.146 passi runtime in 45 batch, con la
console `R3WideSearchObservation`: stessa fisica, comandi iniziali fino a 0,5. Un
primo avvio è stato respinto prima di ogni misura e il contratto rigenerato.
Fixture e replay PASS; energia entro 0,0047 W.

La prova 34 aggiunge 3.762 ricette e 11.338 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0042 W.

La prova 35 aggiunge 4.062 ricette e 12.232 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0036 W.

La prova 36 aggiunge 866 ricette e 2.614 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0035 W.

La prova 37 aggiunge 3.102 ricette e 9.350 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0039 W.

La prova 38 aggiunge 3.682 ricette e 11.090 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0044 W.

La prova 39 aggiunge 1.426 ricette e 4.294 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0036 W.

La prova 40 aggiunge 1.252 ricette e 3.772 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0039 W. Il tentativo interrotto non è contato.

La prova 41 aggiunge 940 ricette e 2.834 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0039 W.

La prova 42 aggiunge 2.686 ricette e 8.114 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0044 W.

La prova 43 aggiunge 3.412 ricette e 10.306 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0044 W.

La prova 44 aggiunge 1.938 ricette e 5.860 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0041 W.

La prova 45 aggiunge 778 ricette e 2.350 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0033 W.

La prova 46 aggiunge 1.568 ricette e 4.736 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0036 W.

La prova 47 aggiunge 1.184 ricette e 3.576 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0036 W.

La prova 48 aggiunge 3.514 ricette e 10.616 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0041 W.

La prova 49 aggiunge 6.642 ricette e 20.080 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0041 W.

Le prove 50 e 51 aggiungono 3.518 ricette e 10.652 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0043 W.

La prova 53 aggiunge 1.348 ricette e 4.070 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0035 W.

Le prove 54 e 55 aggiungono 1.908 ricette e 5.766 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0038 W.

La prova 56 aggiunge 474 ricette e 1.438 passi runtime con la stessa console.
Fixture e replay PASS; energia entro 0,0035 W.

I vecchi replay richiedono i propri commit: H4–H9 e revisione di sufficienza
`72b0910`; diagnostiche non fluide e revisione vincolata `ed35d9e`;
ricostruzione dello stadio 2 `35acc9a`. Su questo tree valgono i nuovi comandi.
I marcatori seguenti conservano riferimenti delle revisioni precedenti:

NRS-MARKER:R3-H-LOCAL-MODEL-DESIGN1-CURRENT

NRS-MARKER:R3-H-NUMERICAL-STOP-REVIEW1-CURRENT
