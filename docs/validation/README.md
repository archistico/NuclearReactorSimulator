# Sintesi della validazione

M10 riunisce integrazione dell'impianto, operatività, replay deterministico e
confronto con riferimenti indipendenti. Il [checkpoint](../PROJECT.md#stato-corrente)
mantiene risultati e stato verificato; l'[handoff](../PROJECT.md#handoff) contiene
i comandi di ripresa e la [roadmap](../ROADMAP.md) definisce il percorso futuro.

I [passaggi con cui è stato chiuso R3](../PROJECT.md#che-cosa-manca-per-chiudere-r3)
separano modello predittivo, radice, conferme indipendenti, integrazione e
qualifica di 120 secondi. Le percentuali di riduzione dei residui non misurano
la percentuale di completamento di questa sequenza.

## Che cosa dimostrano le verifiche

| Ambito | Evidenza acquisita | Limite della conclusione |
| --- | --- | --- |
| Operatività e replay | Regressioni dedicate a flussi operatore, missioni, salvataggi, checkpoint e replay deterministico. | I test non sostituiscono l'accettazione manuale HMI applicabile. |
| Identità esatte | Baseline produttive e archivi conservano la propria versione. | Un esperimento non modifica automaticamente il desktop o il significato di un replay. |
| Termodinamica C4 | Implementazione R1 e verifiche locali R2 dell'opzione esplicita. | Non avevano rivelato il vuoto nel vapore appena surriscaldato, trovato da R4 e poi riparato. |
| Trasporto di fase | Identità storiche, test locali e due misure ripetute con la legge riparata; adjudication 2 del bilancio con accumulo. | Tre checkpoint sani non dimostrano equilibrio o qualificazione R3. Il primo esito non conforme resta conservato. |
| Ricerche di equilibrio | Proposte fisiche, confronti delle derivate e ricerche con criteri e budget congelati. | Un residuo ridotto non equivale a una radice o a un seed qualificato. |
| Confine di fase | Osservazioni lungo tutta la ricetta e ricostruzione locale del margine energetico. | L'accordo sui campioni non prova equivalenza con l'intero resolver. |
| Bilanci | Accumuli ricostruiti da inventari e trasferimenti registrati. | Conservazione e stazionarietà sono condizioni distinte. |
| Diagnosi del punto riparato | Due ripetizioni con stato completo identico alla misura precedente; scambi termici e bilanci di exhaust ricostruiti. | Il trasporto netto di outlet è inferito nel pacchetto; il confronto sul raffreddamento mantiene fissi stato e ingresso. Nessuna sensibilità o ricerca eseguita. |
| Sensibilità accoppiate riparate | Prima sonda combinata verificata entro lo 0,037%; raffinamento di 70 ricette e misura estesa di 362, tutti ripetibili. Selezionate 19 colonne su 30. | Undici colonne restano non selezionate per fase, scale non ammesse o disaccordo fra ampiezze. Il rango numerico 19 è diagnostico; nessuna base completa o proposta di equilibrio. |
| Base direzionale | 394 ricette recuperano nove direzioni; altre 114 aggiungono due direzioni accoppiate. Rango numerico diagnostico 30. | Quattro coefficienti unilaterali; due derivate cartesiane non sono validate. La somma delle direzioni richiede verifica. |
| Prime proposte riparate | Sei ricette ripetibili, sane e nell'inviluppo; due passi combinati confrontati con il modello. | Entrambe le previsioni falliscono: errori 14,734 e 15,011 contro 0,10. Il PASS dell'evidenza conserva questo fallimento. |
| Limite di portata dello stadio | Minimo delle capacità e coppia ricostruiti offline entro 1e-9 kg/s e 1e-6 N·m; cambia il vincitore fra baseline e proposte. | Attribuzione del solo primo passo. Confine non incluso nei regimi precedenti; nessun nuovo difetto fisico o modello a tratti qualificato. |
| Capacità a tutti i checkpoint | 38 ricette ripetute, identiche alle origini; minimo delle capacità esatto in binary64 in 57 ricostruzioni. Proposte nel ramo admission ovunque. | Osservazione descrittiva: secanti delle capacità non validate, nessun modello o proposta nuova. |
| Modello del minimo | Errori delle proposte 1,78e-4 e 1,50e-4 contro 14,7 e 15,0; vincitori corretti nelle 16 sonde; controlli strutturali di coppia e inventario. | Retrospettivo e limitato alle otto direzioni attive; nessuna proposta nuova o ricerca. |
| Proposte prospettiche | Sei previsioni su tre rami congelate prima della misura: tutte conformi, errore massimo 4,7e-4 contro 0,10, vincitori corretti. Massimo pesato da 1,157 a 1,056. | Otto direzioni su 30; ramo control e sequenze miste non verificati; solo frazioni del passo. Nessuna radice o ricerca. |
| Capacità nelle altre 22 direzioni | 90 ricette ripetute, identiche alle origini; minimo esatto in 135 ricostruzioni. 17 direzioni non cambiano la portata dello stadio, cinque cambiano portata e vincitore. | Osservazione descrittiva: nessun coefficiente stimato; unilaterali osservate solo sul lato positivo; modello ancora su otto direzioni. |
| Modello sulle 30 direzioni | Ristima offline; proposte congelate delle prove 6 e 10 e sonde doppie unilaterali previste entro 2,4e-3. Otto previsioni nuove su quattro sequenze, 26 direzioni mosse insieme: tutte conformi, errore massimo 1,8e-3, vincitori corretti. | Un passo per sequenza, solo frazioni, entro le ampiezze campionate; unilaterali non verificate in combinazione. Ottimo previsto circa 0,955: nessuna radice o ricerca. |
| Limite del passo | Nelle ampiezze campionate il massimo previsto non scende sotto 0,9552: lo fissano energia di exhaust e coppia, mosse insieme dalla portata. Stesso limite in ogni ramo. | Oltre le ampiezze campionate (0,39 MW al 2%, 3,4% per annullare) è estrapolazione lineare, non previsione; leva misurata solo fino a 1e-4; lato condensatore non esaminato. |
| Leva di exhaust al percento | Prova 15: 22 ricette sane, nell'inviluppo e ripetibili fino a ±2%; secanti entro il 2,22% del riferimento. | A +2% la combinazione vale ancora +0,4116 MW. È una misura della sola coordinata, non impossibilità dell'intera famiglia. |
| Sonda di dominio di exhaust | Prova 16: 12 ricette sane, nell'inviluppo e ripetibili, solo energia positiva fino al 4%; cambio di segno fra +3,5% e +4%. | Quasi stazionarietà energetica del nodo al +3,5%, massa ancora in calo e squilibrio degli altri inventari. Il 4% è diagnostico, non un nuovo box o un equilibrio. |
| Replay delle evidenze | Richieste, risposte, selezioni, rifiuti e arresti ricostruiti dai pacchetti congelati. | PASS attesta la coerenza dell'esperimento, non la qualificazione fisica. |
| Bilanci accoppiati di exhaust | Prova 17 arrestata per fase di hotwell; prova 18 con riserva iniziale esplicita di circa 10 g: 24 ricette, due aggiornamenti, tassi entro 1e-6 kg/s e 0,01 W al primo checkpoint. | Rifiuto originale conservato; al primo Running energia +6,33 W e massa +2,56e-6 kg/s. Nessuna conferma di 100 passi. |
| Potenza dell'intero ciclo | Prova 19: otto ricette; due previsioni conformi entro l'1% della variazione. Al punto intero la potenza netta iniziale è numericamente nulla; bilancio energetico ricostruito entro 0,01 W. | Eccezione diagnostica per neutroni e temperature; al primo Running potenza netta +284 W. Massimo originale 8.365.513,134, dominato da hotwell: nessuna radice integrata. |
| Base nel nuovo punto | Prove 20–21: 456 ricette ripetibili; trenta direzioni e rango diagnostico 30, 28 centrali e due unilaterali. 684 minimi di portata ricostruiti esattamente. | Le otto direzioni inizialmente mancanti sono recuperate a scale inferiori nel ramo expansion. Le altre mantengono il proprio ambito; rango e confronto fra ampiezze non validano una proposta composta. |
| Previsioni nel nuovo punto | Prova 22: otto ricette; due previsioni conformi, errore massimo circa 0,0330% sulle variazioni, expansion limitante ai tre checkpoint. | Quattro direzioni mosse a scala utile. Massimo pesato 0,81043→0,79454, ma massimo originale 8.365.513,134→8.369.112,639. Capacità predette e ripetibilità non qualificano un equilibrio. |
| Proposte sul criterio originale | Prova 23: otto ricette, vincoli termici e di capacità separati. Passo al 25%: massimo 7.917.982,871, −5,35%, con tutti i controlli conformi. | Passo al 50% escluso per inviluppo della pompa primaria e margine termico. Nessun aggiornamento di ricerca o conferma lunga. |
| Inviluppo e fase nella composizione | Prova 24: otto ricette con vincoli operativi previsti e margine termico; inviluppo e termica rispettati. | Entrambe cambiano fase in suction al primo Running: errori numerici sotto soglia non rendono conforme la proposta. |
| Riserva iniziale di suction | Prova 25: otto ricette; massa ed energia accoppiate fino a +1e-6. Massimo 6.578.689,455, −21,36%; salute, fasi, inviluppo e limiti termici conservati. | Errore operativo massimo 6,71% dell'intervallo contro 1%: previsione non conforme. La direzione accoppiata va osservata separatamente; nessuna nuova radice o seed. |
| Coppia di suction isolata | Prova 26: 14 ricette, due previsioni congelate prima della misura. Il modello per ramo prevede i valori operativi entro lo 0,044% dell'intervallo e spiega lo scarto della prova 25. | Una sonda su cinque esce dall'inviluppo ed è respinta; risposta locale su tre checkpoint. Il salto fra i rami è valutato solo offline. |
| Proposte con la coppia misurata | Prova 27: due previsioni congelate, entrambe conformi. Massimo 6.578.744,252, −21,36%; errore operativo 0,136% contro 1%. | Un solo passo entro ampiezze campionate; vincoli termici e portata già attivi. Nessuna radice, seed o ricerca a più passi. |
| Base attorno al punto 27 | Prova 28: trenta direzioni centrali, lineari entro il 10%, con ampiezze per segno; rango diagnostico 30. | Risposte singole: la composizione prevista a −9,58% è respinta offline e corretta nella prova 29. Nessuna radice, seed o ricerca a più passi. |
| Passo dalla nuova base | Prova 29: tre frazioni conformi; massimo 5.950.373,787, −9,55%. Vincolo congiunto massa/energia sul ramo di steam. | Un solo passo entro ampiezze misurate. Nessuna radice, seed o ricerca a più passi. |
| Passi accoppiati | Prova 30: sessanta punti a frazioni crescenti; migliore ammissibile 5.574.005,728. | Modello valido solo per passi parziali; i passi ampi falliscono su hotwell, feedwater, capacità o regime del rotore. Nessuna radice o ricerca. |
| Ricerca con base rimisurata | Prova 31: tre passi interamente conformi, massimo 4.077.591,67, −26,85%; arresto per stallo. | Ricerca diagnostica su tre checkpoint. Nessuna radice, seed o conferma di 100 passi. |
| Ricerca sulla riduzione misurata | Prova 32: massimo 775.717,45, −80,98%, entro tutti i limiti fisici e termici. | Punto finale non interamente conforme: errore di previsione 11% contro 10%. Tre checkpoint; nessuna radice, seed o conferma di 100 passi. |
| Ricerca orientata al massimo | Prova 33: massimo 77.463,347, −90,01%, tutte le soglie dichiarate rispettate. | Hotwell a 931 kPa con exhaust a 8,8 kPa: punto non plausibile, non utilizzabile come candidato. Nessuna radice o seed. |
| Ricerca con pressioni limitate | Prova 34: massimo 347.811,972, −93,76%, hotwell a 29,4 kPa; ultimo passo conforme a tutte le soglie. | Arresto su una discontinuità del risolutore in suction. Nessuna radice, seed o conferma di 100 passi. |
| Suction oltre il gradino | Prova 35: massimo 149.556,562, −57,00%; nove passi conformi a tutte le soglie, rami stabili nei checkpoint. | Arresto sul limite termico: previsione lineare non abbastanza accurata. Nessuna radice, seed o conferma di 100 passi. |
| Correzione termica misurata | Prova 36: nessun candidato accettabile; massimo invariato a 149.556,562. | Derivate termiche imprecise accanto a un nodo della tabella di outlet; limite attuale di circa 2–3 W. |
| Chiusura termica esatta | Prova 37: massimo 69.628,164, −53,44%; passo 5 a 70.382,510 conforme a tutte le soglie. | Surplus globale di circa 205 kW e cambio di ramo in feedwater-inventory. Nessuna radice, seed o conferma di 100 passi. |
| Surplus nel passo | Prova 38: massimo 66.445,267, −4,57%; surplus da 204,9 a 157,6 kW; hotwell a 13,4 kPa; rami stabili. | Margini delle valvole incompatibili con residuo nullo; fascia del governor da decidere. Nessuna radice, seed o conferma di 100 passi. |
| Margini e governor aperti | Prova 39: massimo 66.173,174, −0,41%; surplus 153,8 kW; governor ancora nella fascia ufficiale. | Il calcolo del passo non converge; serve il passo esatto con certificato. Nessuna radice, seed o conferma di 100 passi. |
| Passo esatto certificato | Prova 40: massimo 65.869,355, −0,46%; surplus 153,1 kW; governor nella fascia ufficiale. | Discesa locale quasi esaurita con i limiti attuali. Nessuna radice, seed o conferma di 100 passi. |
| Cambi di ramo e governor | Prova 41: massimo 65.837,468, −0,05%; surplus 153,0 kW; derivate da un solo lato corrette. | Discesa locale esaurita al limite di ebollizione. Nessuna radice, seed o conferma di 100 passi. |
| Confronto fra partenze | Prova 42: finale 66.013,843, sopra i 65.837,468 della prova 41; nuovo miglior punto conforme 67.879,896. | Salto di pressione fra formule del liquido. Nessuna radice, seed o conferma di 100 passi. |
| Chiusura delle pressioni | Prova 43: massimo 61.197,845, −7,0%; surplus 130,6 kW; governor 29,176%. | Punto fuori dalla fascia ufficiale; cambio di pendenza su control-out. Nessuna radice, seed o conferma di 100 passi. |
| Linea vapore | Prova 44: massimo 59.819,938, −2,3%; surplus 121,5 kW; governor 29,152%. | Punto fuori dalla fascia ufficiale; base incompleta allo scambio fra stop ed expansion. Nessuna radice, seed o conferma di 100 passi. |
| Scambio stop-expansion | Prova 45: 30 direzioni su 30, nessun passo accettato; massimo invariato a 59.819,938. | Curvatura delle pompe non ancora nel modello del passo. Nessuna radice, seed o conferma di 100 passi. |
| Legge delle pompe | Prova 46: massimo 58.774,934, −1,7%; surplus 116,3 kW; governor 29,128%. | Punto fuori dalla fascia ufficiale; candidato a 54.301 scartato per 32 W termici. Nessuna radice, seed o conferma di 100 passi. |
| Rientro termico | Prova 47: massimo 54.614,663, −7,1%; surplus 100,4 kW; governor 29,057%. | Punto fuori dalla fascia ufficiale; errore nel modello dello scambio da correggere. Nessuna radice, seed o conferma di 100 passi. |
| Scambio nei bilanci dipendenti | Prova 48: massimo 45.040,596, −17,5%; surplus 71,3 kW; governor 28,924%. | Punto fuori dalla fascia ufficiale; pressione di outlet da chiudere. Nessuna radice, seed o conferma di 100 passi. |
| Pressione di outlet chiusa | Prova 49: massimo 11.630,658, −74,2%; surplus 7,3 kW; governor 28,579%. | Punto fuori dalla fascia ufficiale; dominio di misura da centrare di nuovo. Nessuna radice, seed o conferma di 100 passi. |
| Dominio centrato | Prove 50 e 51: massimo 41,488; surplus circa 4 W; governor 28,550%. | Punto fuori dalla fascia ufficiale; ultimi candidati respinti dalla regola del rotore. Nessuna radice, seed o conferma di 100 passi. |
| Sotto il criterio | Prova 53: massimo 0,483; surplus 0,09 W; governor 28,550%. | Punto fuori dalla fascia ufficiale, nessun punto finale stretto. Nessun seed o conferma di 100 passi. |
| Governor nella fascia ufficiale | Prova 55: governor 29,285%; massimo 936; surplus 0,2 kW. | Massimo ancora sopra 1. Nessun seed o conferma di 100 passi. |
| Radice nella fascia ufficiale | Prova 56: massimo 0,366; governor 29,285%; surplus 0,04 W; tutte le soglie rispettate. | Tre checkpoint soltanto. Nessun seed o conferma di 100 passi. |
| Conferma di 100 passi | Prova 57: tre esecuzioni identiche; massimo 0,388; impianto sano e negli intervalli ufficiali. | Un secondo simulato. Nessun seed installato, nessuna prova di 120 s. |
| Sonda di 120 s | Prova 58: 12.000 passi, nessun limite della qualifica breve violato; residui fino a 6,89. | Diagnosi, non qualifica R3: candidato non integrato. |
| Candidato integrato | Metodo interno separato; stato dopo la preparazione e 100 passi identici alla prova 57; suite ordinaria senza errori. | Non predefinito. |
| Qualifica R3 | Qualifica 61: equivalenza, determinismo e 120 s conformi; vecchio candidato respinto dagli stessi limiti. | Il punto iniziale cambia insieme alla chiusura. |
| Revisione R3 | Revisione 62: dieci controlli conformi, R3 PASS. | 120 s a 5 MWe costanti; nessuna manovra, produzione invariata. |
| Collaudo R4 | Collaudo 63: risultati lunghi storici di Exact-V9 riprodotti. | Verifica solo lo strumento di misura, non il candidato. |
| Prova R4 | Prova 64: 600 s a 5 MWe completi; salita fermata dopo 16,33 s dalla chiusura C4. | R4 non superato; effetto dell'errore di pressione sulle portate non valutato. |
| Riparazione C4 | Prova 66: vuoto chiuso, stati esistenti e record R3 identici. | Tre limiti non conformi; modifica non applicata. |
| Riparazione C4 applicata | Prova 67: PASS; stati già risolti e record R3 identici. | Tre criteri sostituiti dopo le misure della prova 66, con approvazione. Riguarda solo il vapore vicino alla saturazione; R4 da ripetere. |
| Seconda prova R4 | Prova 68: 600 s a 5 MWe completi; salita fermata circa 123 s dopo il comando di carico. | R4 non superato; materialità non valutata. Causa: salto di pressione di C4 nel liquido. |
| Riparazione del liquido | Prova 70: PASS; salto ai confini sotto 0,005 kPa, altri rami identici. | Cambia tre pressioni del punto R3. Vicino a 350 °C resta la vecchia formula. |
| Nuovo punto e qualifica R3 | Punto 71 e qualifica 72 conformi; Exact-V9 identico. | 120 s a 5 MWe costanti; residui fino a 0,953 su 100 passi. Revisione 73 approvata: R3 PASS. |
| R3 con ricircolo riparato | Punto 103 e qualifica 104 conformi; Exact-V9 identico. | 120 s a 5 MWe costanti; residui fino a 0,0049. Revisione 104 approvata: R3 PASS. |
| R4 con ricircolo riparato | Prova 105: pompa stabile a 100,05 kg/s dopo un'ora a 6 MWe. | Una sola salita 5→6 MWe; regola per portate quasi costanti approvata prima della prova. Revisione 105 approvata: R4 PASS. |
| R5 con ricircolo riparato | Confronto 106: nessuna riga bloccante su 27.414. | Stessi limiti d'uso della revisione 81. Revisione 106 approvata: R5 PASS. |
| Terza prova R4 | Prova 74: percorso completo, nessun limite violato, due processi identici. | `R4-REFERENCE-GAP`: 5 portate su 288 senza riferimento IF97. |
| Giudizio R4 76 | Stessi dati, ricerca IF97 estesa al confine di saturazione: rapporto massimo 0,0104, limite 0,1. | Correzione decisa dopo la misura. La deriva della portata resta senza causa. Revisione 77 approvata: R4 PASS. |
| Confronto IF97 R5 | Contratto 79: VR2 ripetuto con C4, 12.000 stati fuori dai nodi e 864 visitati in R4. Nessun blocco. | Vapore oltre 30 K di surriscaldamento solo qualitativo, errore fino al 22,7%. Revisione 81 approvata: R5 PASS. |
| Cinetica neutronica VR1 | Contratto 90: equazioni a sei gruppi riprodotte entro 7,2e-9. | Valuta il solutore, non i parametri dell'impianto. |
| Iodio e xeno VR3 | Contratto 83: caso pubblicato riprodotto entro 1,3e-9, picco entro 0,5 s. | Esito limitato: perdita di cifre a velocità quasi uguali, fino allo 0,29% fuori dai punti del contratto. Revisione 85 approvata: non bloccante. |
| Calore di decadimento VR4 | Contratto 87: nessun modello collegato, potenza zero in tutti gli impianti. | Nessun confronto con ANS-5.1. Revisione 88 approvata: non bloccante. |
| R3, R4 e R5 con il comando di carico riparato | Qualifica 109, prove 110 e 111 conformi; sincronismo mai perso. | 5–6 MWe, comandi da 0,1 MWe. Nell'ora osservata la pressione non è ancora ferma; si ferma dopo circa 70 minuti. Revisioni approvate. |
| Manovra P4 | Prova 113: 5→6→5 MWe, nessun criterio mancato, ripresa identica. | Il ritorno a 5 MWe è stabile ma diverso dalla partenza; 11 pressioni del pozzo caldo oltre il 25% da IF97, accettate. Revisione 113 approvata. |
| Fase B di R6 | Prove da 118 a 122: comandi, R3, R4, P4 e R5 conformi con la rampa comune. | 5–6 MWe, 0,2 MWe al minuto. Sotto 5 MWe e dopo gli scatti solo tenuta del programma. 15 pressioni del pozzo caldo oltre il 25% da IF97. Revisione 123 approvata, stati compresi. |
| Campagna lunga 124 (P5) | Soste di 8 ore a 5 e 6 MWe, quattro manovre, missione, guasto, SCRAM e salvataggio; nessun criterio mancato, due esecuzioni identiche. Revisione 125 approvata. | Fino a quattro manovre consecutive; non prova accuratezza fuori da 5–6 MWe. |
| Attivazione della versione 10 | Nuova partenza del desktop sana per 120 s e identica all'impianto qualificato; missione 5→6→5 completata a 1.180 s; archivi v4 e v9 creati prima dell'attivazione riletti identici. | Verifica il passaggio nel desktop, non nuova fisica. |

## Che cosa insegnano le prove R4

Il candidato era rimasto stabile per 120 secondi in R3 e per 600 secondi nel riferimento di R4, sempre a 5 MWe. A
potenza costante il vapore resta sotto la saturazione e non raggiunge mai la zona difettosa della tabella. È
bastato iniziare la salita per incontrarla.

Una prova di stabilità dice quindi qualcosa solo sugli stati che visita. Per questo R4 richiede la salita di carico e
un'ora di osservazione, e per questo la riparazione è stata verificata su 1.200 volumi, distribuiti su tutta la tabella, non
soltanto sullo stato che aveva fermato la prova.

La seconda prova ha confermato la lezione. La verifica 67 riguardava solo il vapore; proseguendo, la salita ha portato
un nodo di liquido vicino a un salto della stessa chiusura, noto dalla prova 42 ma aggirato durante la ricerca.

## Come leggere l'indagine di equilibrio

La superficie H storica mantiene 24 inventari fluidi, box ±2%, 75 residui e criterio
massimo assoluto ≤1. I confronti separano la correttezza del programma lineare,
la qualità della previsione e la risposta reale dell'impianto. Una derivata
non disponibile nel ramo viene dichiarata tale; un passo che cambia fase resta
un'osservazione fisica, con la sua classificazione conservata.

Le [evidenze correnti](../PROJECT.md#evidenze-e-verifiche) collegano specifiche,
risultati e ricevute. La [ricostruzione tecnica](../PROJECT.md#il-problema-da-risolvere)
spiega gli accumuli osservati durante la ricerca e il limite della previsione affine.
La diagnosi attribuisce il limite del condensatore alla superficie UA e distingue
gli accumuli di massa ed energia. Le vecchie derivate non si riusano dopo la
riparazione del trasporto. Queste conclusioni non dimostrano
l'impossibilità di una radice né un difetto indipendente dei controllori.

Le nuove sonde mostrano perché osservare soltanto i fluidi può rendere quasi
collineari sorgente nucleare e temperature. Includere i tassi di energia dei
corpi termici distingue l'energia aggiunta da quella trasferita. Queste righe
diagnostiche non modificano i 75 residui o il criterio di radice originali.
Una ricetta sana ma fuori inviluppo non rende disponibile la colonna prevista;
un PASS dell'evidenza non promuove una colonna che manca il limite di linearità.

La disponibilità deve includere tutti i nodi: una sonda di drum può cambiare
la fase di suction soltanto al primo Running. Anche una coppia di scale
conforme resta locale: per l'energia di exhaust, il raffinamento trova un
accordo del 6,15% fra 3e-5 e 1e-4, mentre altre coppie falliscono. Tutti i
confronti e la regola di selezione restano conservati, senza reinterpretare
come conforme il fallimento della prima prova.

La legge della portata prende il minimo fra più capacità. Vicino a capacità
quasi coincidenti, due secanti centrali possono attraversare vincitori diversi:
anche se concordano fra scale, la loro somma può fallire. La ricostruzione del
primo passo delle proposte mostra questo caso. I vecchi controlli registrati
rimangono conformi nel proprio ambito; non si aggiunge retroattivamente un
nuovo rifiuto del ramo. Il modello che conserva il minimo riproduce ora quel
passo composto, ma soltanto in modo retrospettivo: la verifica prospettica
richiede proposte nuove.

La revisione offline conserva anche il fallimento del primo controllo sulle
frazioni esattamente zero: quelle residue dell'ottimizzatore producono ingressi
identici in binary64. La correzione dichiara il nuovo controllo di identità
effettiva e conserva codice, contratto e log originali, senza nuove simulazioni.

La radice della prova 56 è stata confermata e qualificata in R3, a potenza costante.
R4 è superato per una salita da 5 a 6 MWe e un'ora, R5 per le proprietà dell'acqua. VR3–VR5, R6 e le prove finali mantengono i propri criteri di ingresso: la chiusura
dei singoli fogli M10.1–M10.9 non equivale alla chiusura finale M10.

## Riferimenti

Le [decisioni ingegneristiche](MODEL_DECISIONS.md) raccolgono i vincoli durevoli.
Gli [input storici esatti](../../eng/contracts/m10/README.md) sono separati dalle
guide leggibili. Le [evidenze congelate](../../eng/frozen-evidence/README.md)
conservano manifest e tracce; il [registro storico](../history/README.md)
documenta le migrazioni. I [limiti del modello](../KNOWN_MODEL_LIMITATIONS.md)
definiscono il campo educativo: queste verifiche non costituiscono una
qualificazione industriale o autorizzativa.
