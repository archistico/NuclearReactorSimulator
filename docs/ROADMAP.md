# Roadmap del progetto

Questa pagina spiega la direzione del lavoro e le condizioni per avanzare. Lo stato
verificato, le evidenze e i comandi correnti sono mantenuti in [PROJECT.md](PROJECT.md).
I piani di dettaglio restano riferimenti per i rispettivi ambiti; le loro vecchie
diciture «current» o «next» non sostituiscono il checkpoint attuale.

## 1. Quale obiettivo stiamo perseguendo

Il percorso verso la chiusura M10 richiede di qualificare l'integrazione di una
chiusura termodinamica più coerente con il riferimento indipendente acqua-vapore.
Le attività successive prepareranno distribuzione, ampliamento della fisica e
nuove superfici operative.

La «chiusura termodinamica» è il calcolo che ricava pressione, temperatura e fase
del fluido da massa, energia e volume. Se quel calcolo cambia, il vecchio insieme
di inventari può non produrre più pressioni e portate compatibili fra loro.

L'integrazione della nuova chiusura richiede che massa, energia, pressioni,
portate e controlli descrivano un punto iniziale compatibile. Le verifiche locali
della funzione non sostituiscono la verifica integrata breve R3. Giri e potenza
elettrica quasi costanti non dimostrano che tutti gli inventari siano in equilibrio.

Il [checkpoint e l'handoff](PROJECT.md) mantengono risultati, blocco osservato
e comandi di ripresa. La [sintesi della validazione](validation/README.md) spiega
il significato delle verifiche; questa roadmap definisce le consegne future.

## 2. La prossima finestra di lavoro

NRS-MARKER:R3-H-BOUNDED-SCALED-LOCAL-MODEL-DESIGN1-NEXT

R3 e R4 sono superati con la chiusura C4 riparata: il candidato è stabile per 120 secondi a 5 MWe e completa una salita a
6 MWe con un'ora di osservazione. È superato anche **R5**, il confronto della chiusura con lo standard IF97 che Exact-V9
aveva fallito. VR3, su iodio e xeno, è accettato come non bloccante; VR4, sul calore di decadimento,
è chiuso come mancanza dichiarata. I dettagli sono nel [checkpoint](PROJECT.md#r4-ricontrollo-lungo-con-la-salita-di-carico).

| Ordine | Consegna da ottenere | Condizione per avanzare |
| --- | --- | --- |
| Adesso | [Nuova interfaccia](INTERFACCIA.md): prova a mano delle dieci schermate, poi diventa predefinita e si tolgono i vecchi controlli. | Interfaccia accettata dall'utente; manuale e prove aggiornati. |
| In pausa | Approvare il [contratto 128](../eng/contracts/turbine-candidate128.md): prove del candidato con la nuova portata della turbina. | Criteri approvati prima delle prove. |
| Poi | Comandi, R3, R4, P4 e R5 sul candidato; poi attivazione della versione 11 e P5. | Ogni prova conforme e revisionata. |
| Dopo | M11: adottare i piani e definire che cosa si supporta e come si distribuisce. | Criteri approvati prima di ogni modifica. |

```mermaid
flowchart TD
    R3["R3 superato: 120 s a 5 MWe"] --> R4["R4 superato: salita a 6 MWe e un'ora"]
    R4 --> R5["R5 superato: confronto con IF97"]
    R5 --> Q{"Nessuna discrepanza bloccante?"}
    Q -->|"no"| D["Diagnosi e proposta; R3 e R4 da ripetere se cambia src"]
    D --> R5
    Q -->|"sì"| V["Revisione di R5"]
    V --> N["VR3 e VR4 non bloccanti"]
    N --> F["VR5: Exact-V9 bloccato, si prosegue con C4"]
    F --> T["P3-R1: causa della deriva"]
    T --> U["P3-R2, R4 e R5 ripetuti, P4"]
    U --> R6["R6: versione 10 nel desktop"]
    R6 --> P5["P5: superato"]
    P5 --> P6["P6: M10 chiuso"]
```

Un punto stabile a potenza costante non dimostra che regga una manovra: le prime due prove R4 si erano fermate per due
difetti di C4, poi riparati. La salita continua della portata della pompa principale a 6 MWe ha una causa confermata; la riparazione è nel candidato e nella prova 105 la portata resta stabile.

Rispetto a Exact-V9 il candidato cambia la chiusura termodinamica e il punto iniziale, comprese le condizioni
non fluide ammesse dall'utente. I [passaggi di R3](PROJECT.md#che-cosa-manca-per-chiudere-r3) e la cronologia della
ricerca sono nel checkpoint. Non è ancora giustificata una data di chiusura di M10.

## 3. Che cosa manca dopo R3 per chiudere M10

R3 non è la chiusura finale del progetto né della campagna M10. La catena seguente
mantiene distinti i controlli con scopi diversi, così «abbiamo passato un test»
non diventa «abbiamo qualificato tutto».

| Fase | Domanda alla quale deve rispondere | Uscita necessaria |
| --- | --- | --- |
| R4 | La nuova composizione regge il ricontrollo lungo di materialità equivalente a P1B? | Confronto lungo completo e revisionato. **Superato** ([revisione 77](../eng/contracts/r4-materiality-review77.md)). Non è ancora la campagna finale di chiusura. |
| R5 | Il candidato soddisfa il rientro nella valutazione fisica acqua-vapore VR2? | Risultato non bloccante nel dominio e nei criteri dichiarati. **Superato** ([revisione 81](../eng/contracts/r5-vr2-review81.md)). |
| R6 | È giustificato attivare una nuova versione produttiva? | **Attivata** la versione 10 ([ADR 0220](adr/0220-exact-v10-desktop-production-activation.md)); Exact-V9 e vecchi archivi mantengono il proprio significato. |
| VR3–VR5 | Quali conclusioni sono sostenute dai riferimenti di xeno, calore di decadimento e dalla valutazione consolidata? | Benchmark e applicabilità espliciti; non introduzione automatica di nuovi modelli nel desktop. |
| P3-R1/P3-R2 e P4 | Quali componenti richiedono interventi e il ciclo sostiene una manovra breve? Campo scelto: 5→6→5. | Localizzazione dei responsabili, decisione di riparazione e verifica breve qualificata, prima di una nuova campagna lunga. |
| P5 | Il candidato supera la campagna lunga finale sul carico congelato? | **Superato** ([revisione 125](../eng/contracts/m10-final-campaign125-review.md)). Baseline della prova, artefatti completi e risultati conformi. |
| P6 | Tutte le evidenze richieste consentono di chiudere M10? | **M10 chiuso** il 2 gennaio 2027. Chiusura esplicita, matrice di verifica aggiornata e accettazione HMI applicabile. |

Questa sequenza deriva dal
[percorso di riparazione e qualifica](../eng/contracts/m10/M10_FINAL_VR2_ENGINEERING_REPAIR_PLANNING1.md)
e dal [piano di chiusura](../eng/contracts/m10/M10_FINAL_CLOSURE_AND_M11_BOOTSTRAP_PLAN.md).
Ogni fase richiede il proprio piano aggiornato al risultato precedente; i documenti
storici conservano la sequenza e i vincoli, non una nuova autorizzazione di esecuzione.

## 4. La direzione successiva: M11–M15

L'ordine di fondo resta quello già pianificato. Cambia la natura della consegna:
prima un prodotto distribuibile, poi basi fisiche più estese, quindi nuove superfici
operative e modelli spaziali e di conseguenza.

```mermaid
flowchart TD
    M10["M10: qualificare e chiudere il ciclo attuale"] --> M11["M11: rendere il prodotto distribuibile"]
    M11 --> M12["M12: consolidare fisica ed estremi operativi"]
    M12 --> M13["M13: migliorare l'esperienza di sala controllo"]
    M13 --> M14["M14: rendere il nocciolo multizona"]
    M14 --> M15["M15: modellare conseguenze persistenti"]
```

Le frecce indicano prerequisiti di implementazione. Possiamo chiarire prima una
scelta o migliorare una guida, ma questo non promuove una milestone successiva.
La parte di danno richiede in particolare sia basi fisiche adeguate sia uno stato
spaziale che sostenga le conseguenze locali rappresentate.

| Milestone | Risultato concreto da ottenere | Prime attività e criterio di uscita |
| --- | --- | --- |
| [M11 — Preparazione della release](milestones/M11.md) | Un pacchetto riproducibile, supportato e utilizzabile su una macchina pulita. | Decidere piattaforme e formato; verificare vecchie sessioni, prestazioni, memoria, avvio e salvataggi. Chiusura con prove sul pacchetto effettivamente distribuito. M11 resta senza nuove funzioni di prodotto. |
| [M12 — Fondamenti fisici](milestones/M12.md) | Equilibri e limiti operativi classificati, flussi e bilanci più completi, basi esplicite del raffreddamento dopo uno scatto. | Partire dall'ispezione dell'equilibrio; poi direzionalità, condizioni estreme, energia delle pompe, calore residuo e integrità. Nessun correttore nascosto dello stato. |
| [M13 — Sala controllo](milestones/M13.md) | Comandi e procedure più chiari, accesso agli esercizi e modalità istruttore distinguibile. | Bersagli stabili, selettori, mimic navigabile, procedure, scelta di scenari/missioni e guasti supportati. Verificare anche qualità dei segnali e trasparenza dell'automazione. |
| [M14 — Reattore spaziale](milestones/M14.md) | Un nocciolo educativo con più zone realmente appartenenti al modello. | Definire zone, gruppi di canali e barre; poi mappa 2D e approfondimenti. Chiusura su coerenza delle somme, determinismo, replay e costo di calcolo. |
| [M15 — Evoluzione degli incidenti](milestones/M15.md) | Degrado, perdite e danni con cause fisiche e memoria persistente. | Introdurre un meccanismo alla volta con bilanci e transizioni verificabili. Un allarme o il nome di uno scenario non creano da soli un danno. |

M12.0, l'ispezione generale dell'equilibrio, resta lavoro successivo a M11: la ricerca
H attuale non diventa per estensione un correttore automatico utilizzabile durante
qualsiasi simulazione. Riutilizzeremo soltanto strumenti e risultati che abbiano
superato una verifica adatta al nuovo scopo.

## 5. Ulteriori passi che rendono il percorso più utile

Tre esigenze emerse dalla revisione del manuale vengono rese esplicite nei piani,
senza anticipare l'implementazione delle milestone successive.

**Accesso agli esercizi.** In M13.8 pianifichiamo un ingresso grafico agli scenari e
alle missioni supportati: descrizione dell'obiettivo, condizioni iniziali, scelta
esplicita e passaggio controllato alla nuova sessione. La normale scelta di un
esercizio rimane distinta dall'autorità dell'istruttore che inietta guasti.

**Documentazione verificabile.** In M11.5 colleghiamo manuale, etichette, incrementi
dei comandi e identità produttive alla release effettiva. I vecchi controlli
continuano a leggere i propri input storici; la guida attuale viene verificata
per il comportamento attuale e per i collegamenti ai contenuti supportati.

**Dimostrazioni ripetibili.** Prepariamo pochi percorsi rappresentativi per
accettazione e didattica: lettura del punto iniziale, manovra di carico nel dominio
qualificato, arresto normale, lettura di un intervento e ripristino di una sessione.
Saranno verificati sulla versione e sul pacchetto scelti; non daremo per sostenibile
una manovra soltanto perché è descritta dal manuale o richiesta da una missione.

### Proposte nate dalle schede tecniche dei componenti

Scrivere le schede del capitolo 5 del manuale ha fatto emergere sei comportamenti
del profilo Exact-V9. Sono tutti coerenti con il modello e già documentati per
l'operatore; alcuni meritano un miglioramento. Le proposte non sono impegni e non
entrano nel lavoro di R3 o di M10. Ognuna che tocchi protezioni, allarmi o stato
iniziale richiederà una nuova identità versionata, con la rivalidazione prevista
dalla [politica di impatto delle modifiche](CHANGE_IMPACT_REVALIDATION_POLICY.md).

| Comportamento osservato | Proposta | Utilità | Collocazione possibile |
| --- | --- | --- | --- |
| Senza pompa di circolazione nessuna protezione interviene: lo SCRAM spetta all'operatore. | Protezione di bassa portata principale, con consenso che la escluda a reattore spento e durante l'avviamento a pompe ferme. | Alta: chiude la lacuna più rilevante e insegna il legame fra produzione e rimozione del calore. | M12, insieme agli stati estremi di M12.3 |
| Regolatore di livello e protezione di livello molto basso leggono lo stesso canale `level`: un guasto della misura li inganna entrambi. | Canale di misura separato per la protezione, con guasti indipendenti; in seguito eventuale voto fra più canali. | Alta per la didattica: mostra perché protezione e controllo vanno separati. Nessuna pretesa di ridondanza qualificata. | M13.9 o successivo, con DIC-B04 |
| Senza alimentazione il livello passa dal 50% allo scatto in circa 225 s, e lo squilibrio non ha un annuncio proprio. | Allarme di squilibrio fra portata di vapore esportata e portata di alimentazione, con un ritardo. | Media-alta: anticipa di minuti la diagnosi; costo contenuto. | M13 |
| Lo scarico in atmosfera porta acqua fuori dal ciclo e non esiste un reintegro. | Reintegro verso la vasca del condensato, regolato sulla massa; almeno un annuncio di inventario totale in calo. | Media: rende sostenibili sessioni lunghe dopo un intervento dello scarico. | M12, con l'inventario dei percorsi di M12.1 |
| Dopo una perdita del carico il rotore raggiunge 3300 giri/min in circa 2 s senza regolatore; la valvola CONTROL chiude in circa 0,6 s. | Prima una prova ripetibile di rigetto del carico. Se lo scatto per sovravelocità non viene evitato, valutare una chiusura rapida anticipata delle valvole. | Media: oggi il margine è dedotto dai parametri, non osservato. | Prova in M12.3; eventuale funzione in M12 |
| L'alimentazione arriva a circa 47 °C: circa 14 MW del nocciolo servono solo a riscaldarla (rendimento del ciclo circa 15%). | Preriscaldo rigenerativo con uno spillamento equivalente dalla turbina. | Bassa nel breve periodo: cambia tutto il bilancio e il punto di riferimento. Da valutare dopo M12.0. | Dopo M12.0, solo con un nuovo punto qualificato |

L'ordine della tabella è anche l'ordine di priorità suggerito. Le prime due
proposte migliorano la sicurezza didattica dell'impianto con modifiche locali. La
terza e la quarta rendono più leggibili e sostenibili i transitori lunghi. Le ultime
due vanno precedute da prove o da un nuovo equilibrio qualificato.

## 6. Come tenere il piano leggibile

Per ciascun intervento registriamo domanda, ingresso, consegna, prova di uscita ed
esito se la prova non riesce. Aggiorniamo il checkpoint e questa roadmap, mantenendo
i dettagli eseguibili con i contratti di ingegneria. Non serve una nuova catena di
documenti di stato per ogni tentativo.

Non fissiamo ora date per i passaggi che dipendono dall'esito di R4.
Le priorità e le condizioni di avanzamento sono definite; il calendario potrà
essere stimato quando il percorso fisico sarà sufficientemente prevedibile.
