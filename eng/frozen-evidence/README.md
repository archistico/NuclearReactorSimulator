# Evidenze congelate

Questa directory conserva gli input e i risultati immutabili necessari ai
validatori storici, ai test ordinari e ai replay delle indagini revisionate.
Lo [stato corrente e l'handoff](../../docs/PROJECT.md) indicano quali controlli
usare oggi; questo indice descrive come trovare e autenticare le evidenze.

## Raccolte

| Percorso | Contenuto e uso |
| --- | --- |
| `ordinary/` | File compatti congelati consumati direttamente dai test. |
| [large-payload-manifest.csv](large-payload-manifest.csv) | Identità SHA-256 canoniche delle tracce storiche di grandi dimensioni. |
| [archive/](archive/README.md) | Contenitori compressi e istruzioni per ripristinare i payload storici quando un validatore li richiede. |
| `r3-h-*/`, `r3-op-*/`, `r3-stage-*/` | Pacchetti delle indagini su inventari, punti operativi e trasporto: dati, esiti e manifest; le tracce dei batch sono compresse. |
| `r3-repaired-*/` | Diagnosi del punto riparato, modelli, bilanci e proposte fino al criterio originale e alle riserve iniziali. Il checkpoint collega i protocolli correnti; ogni pacchetto conserva ambito, risultati e rifiuti. Un PASS dell'evidenza non promuove le proposte non conformi né qualifica R3. |
| `r3-confirmed-candidate-*/` | Qualifica e revisione R3 del candidato integrato. Il pacchetto 60 conserva un tentativo non valido per un difetto del test. |
| `r4-materiality-*/` | Collaudo 63 su Exact-V9 e prove 64 e 68 del candidato, non superate. |
| `r4-liquid-seam69/` | Misura del salto di C4 nel liquido e fattibilità di un raccordo: solo risultato testuale. |
| `c4-liquid-seam-repair70/`, `r3-seam-equilibrium71/` | Riparazione del liquido di C4 e nuovo punto di equilibrio: risultati testuali, ricetta e passi della conferma, senza ricevuta JSON. |
| `vr1-point-kinetics-archive90/` | Numeri della prova VR1 rieseguita: dieci file originali, controllati da `eng/diagnostics/vr1_archive90.py`. |
| `p3r1-drift-owner92/` | P3-R1, causa della deriva: analisi `INCONCLUSIVE` e tre corse di un'ora a 6 MWe, uguale e con 5 kg in più o in meno. |
| `p3r1-drift-confirm94/` | Prova integrativa di P3-R1: causa confermata; un minuto con 5 kg in più e due corse di un'ora con 10 kg in più o in meno. |
| `r3-balanced-equilibrium98/` | Ricerca del punto a 5 MWe con il nuovo ricircolo: **non confermato**; punto, registro della ricerca e 100 passi. |
| `r3-balanced-equilibrium100/` | Seconda ricerca, con scarto di 1 kPa: **non confermato**, residuo 9,56. |
| `r3-balanced-equilibrium101/` | Terza ricerca, con metodo migliorato: **non confermato**, residuo 7,99. |
| `r3-balanced-equilibrium103/` | Ricerca con C4 più preciso: **confermato**, residuo 0,0049. Punto del candidato. |
| `r3-confirmed-candidate-qualification104/` | Qualifica R3 con il nuovo ricircolo: conforme, revisione 104 approvata. |
| `r4-materiality-recheck105/` | Quarta prova R4, con ricircolo riparato: conforme, revisione 105 approvata. |
| `r5-vr2-reentry106/` | Confronto R5 ripetuto sugli stati della prova 105: conforme, revisione 106 approvata. |
| `p4-load-step108/` | Studi di progetto su comando di carico, guadagno e pressione; non sono una qualifica. |
| `r3-confirmed-candidate-qualification109/` | Qualifica R3 con il regolatore di potenza: conforme, revisione 109 approvata. |
| `r4-materiality-recheck110/` | R4 con dieci comandi da 0,1 MWe e regola sul sincronismo: conforme, revisione 110 approvata. |
| `r5-vr2-reentry111/` | R5 sugli stati della prova 110: conforme, revisione 111 approvata. |
| `p4-load-manoeuvre113/` | P4, manovra 5→6→5 MWe con ripresa intermedia: conforme, revisione 113 approvata. |
| `p4-visited-states113/` | Studio degli stati di P4 contro IF97: solo risultato testuale. |
| `r6-operator-actions114/` | Studio dei comandi del desktop su C4 ed Exact-V9: solo risultato testuale. |
| `r6-phase-a115/` | Fase A di R6: condensatore riparato, arresto della pompa, rampe di carico; solo risultati testuali e modifiche di prova. |
| `r6-phase-a116/` | Pompa e comando di carico riparati: undici azioni, scarico a zero, nuova sincronizzazione; solo risultati testuali. |
| `r6-operator-commands118/` | Prova dei comandi del desktop su C4, 13 azioni: conforme, revisione 123 approvata. |
| `r3-confirmed-candidate-qualification119/` | R3 dopo la fase A di R6: conforme, revisione 123 approvata. |
| `r4-materiality-recheck120/` | R4 con la rampa comune: conforme, revisione 123 approvata. |
| `p4-load-manoeuvre121/` | P4 con la rampa comune e ripresa intermedia: conforme, revisione 123 approvata. |
| `p4-visited-states121/` | Studio degli stati di P4 121 contro IF97: solo risultato testuale. |
| `r5-vr2-reentry122/` | R5 sugli stati della prova 120: conforme, revisione 123 approvata. |
| `m10-final-campaign124/` | Campagna lunga finale P5 sulla versione 10: conforme, revisione 125 approvata. Le registrazioni identiche sono conservate una volta sola. |
| `m10-final-vv-matrix-pre-long.json` | Matrice di verifica prima della chiusura di M10; serve al controllo finale. |
| `turbine-flow-law127/` | Studio della portata della turbina su una copia modificata: risultati testuali, modifica e programma di prova. |
| `p5-visited-states124/` | Studio degli stati delle tratte lunghe di P5 contro IF97: solo risultato testuale. |
| `vr3-rate-gap-scan84/` | Scansione dopo VR3 delle velocità quasi uguali: solo risultato testuale. |
| `r5-vapor-scan80/` | Scansione densa del vapore dopo R5: solo risultato testuale. |
| `r4-reference-gap75/` | Diagnosi degli stati che il giudizio 74 non ha risolto: solo risultato testuale. |
| `r4-vapor-gap65/`, `c4-vapor-gap-repair66/`, `c4-vapor-gap-repair67/` | Misura del vuoto di C4, riparazione non accettata e riparazione applicata: risultati testuali, impronte SHA-256 e versione candidata, senza ricevuta JSON. |

Le grandi tracce storiche descritte dal manifest non sono incluse espanse
nei pacchetti sorgente del candidato. La vecchia directory di test
`tests/NuclearReactorSimulator.Application.Tests/Scenarios/Gameplay/Evidence`
non è una dipendenza del pacchetto sorgente.

## Identità dei protocolli di indagine

Per un protocollo `r3-…` o `r4-materiality-…` con ricevuta, il contratto macchina è `eng/<protocollo>-contract.json`
e la ricevuta è `eng/<protocollo>-returned.json`. La ricevuta autentica il
contratto e il manifest del pacchetto. Il manifest registra nome logico,
dimensione e hash dei byte originali, oltre al nome e all'hash del file conservato.
Il replay verifica anche i dati decompressi prima di ricostruire l'esito.

Le specifiche leggibili sono in `eng/contracts/`. Il
[checkpoint](../../docs/PROJECT.md#evidenze-e-verifiche) collega i protocolli
applicabili; i nomi e le baseline dei protocolli precedenti restano storici.
Un pacchetto integro o un replay PASS non qualificano da soli la fisica.

Gli output in lavorazione rimangono in `artifacts/`. Una nuova evidenza viene
conservata qui dopo una revisione esplicita del contratto e dell'esito;
manifest, ricevute e payload restituiti non si sovrascrivono.

## Riferimento storico RP1B

`M10FinalVR2EngineeringRepairPlanning1_RP1B_PerformanceReplanning1_UserReturnedAudit.txt`
è l'audit `PASS-AS-AUTHORED` del protocollo di misura fra processi Refinement 5;
il corrispondente `UserReturnedSummary.txt` ne conserva la sintesi di navigazione.
Quel risultato riguarda il proprio ambito originario e non è il checkpoint
corrente né un'attivazione produttiva della termodinamica C4.
