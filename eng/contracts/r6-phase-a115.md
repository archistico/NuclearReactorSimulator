# R6, documento 115: esito della fase A

**Approvato dall'utente il 1° gennaio 2027; l'esito delle proposte A2 e A3 è nel [documento 116](r6-phase-a116.md).** Esegue la fase A del [piano 114](r6-activation-planning114.md). `src` e `tests` cambiano solo per il condensatore del candidato C4.
Exact-V9 e desktop sono invariati. Sono studi di progetto, non qualifiche.

## Conclusione

- **A1, condensatore: riparato.** Dieci delle undici azioni provate arrivano alla fine dei 420 s senza errori. Prima sei si fermavano.
- **A2, pompa: causa trovata.** Serve una modifica del modello, da approvare. Da sola non basta: manca anche uno SCRAM automatico quando la portata crolla.
- **A3, comando di carico:** obiettivo unico per reattore e turbina, a 0,2 MWe al minuto, con massimo di 6 MWe.

## A1, condensatore

Con vapore surriscaldato la condensazione usa ora la temperatura di saturazione alla pressione dello scarico ([ADR 0218](../../docs/adr/0218-saturation-driven-condenser-in-the-c4-candidate.md)).

- Dopo lo scatto del generatore lo scarico scende a circa 2,7 kPa e poi risale: [traccia](../frozen-evidence/r6-phase-a115/trace.txt). Un test nuovo lo controlla per 60 s.
- Una rampa 5→6→5 MWe produce gli stessi stati, a ogni passo, con la legge vecchia e con la nuova. R3, R4 e P4 completi si rifanno nella fase B.
- Restano due comportamenti noti: dieci comandi ravvicinati o una richiesta di 10 MWe fanno perdere il sincronismo. Li evita A3. [Risultati](../frozen-evidence/r6-phase-a115/actions-after-condenser.txt).

## A2, arresto della pompa

**Causa: il calcolo diventa instabile quando la portata è vicina a zero.** La portata dipende dalla radice della differenza di pressione, e vicino a zero
basta una variazione minima per cambiarla molto. Senza pompa le portate oscillano tra circa −27 e +28 kg/s a ogni passo; il correttore idraulico lavora di continuo
e ogni passo richiede circa 200 ms invece di meno di 1.

Prove su una copia, fuori da `src` ([dati](../frozen-evidence/r6-phase-a115/pump-trials.txt), [modifiche provate](../frozen-evidence/r6-phase-a115/trial-src.patch)):

| Modifica provata | Calcolo per passo, dopo 1 s | Oscillazione |
| --- | --- | --- |
| Nessuna | 181 ms | sì |
| Valvola di ritegno sulla pompa | 86 ms | sì |
| Legge lineare sotto 10 kg/s | 132 ms | sì |
| Legge lineare sotto 20 kg/s | 55 ms | sì |
| Legge lineare sotto 30 kg/s | 13 ms | sì |
| **Legge lineare sotto 40 kg/s** | **0,9 ms** | **no** |

La rampa di confronto dà stati identici anche con la legge a 40 kg/s: in esercizio la portata resta vicina a 100 kg/s. È una scelta numerica, non un dato fisico.

**Con il calcolo stabile si vede un secondo problema** ([andamento](../frozen-evidence/r6-phase-a115/pump-long-40.txt)):

- senza SCRAM il reattore resta a 33,9 MW con quasi nessuna portata. Nessuna protezione interviene, il combustibile arriva a 798 °C e dopo 674 s il programma si ferma con un errore;
- con SCRAM dopo 5 s i 900 s provati finiscono senza errori e il combustibile non supera 306 °C nei valori registrati.

**Proposta A2:** nel solo candidato, legge lineare sotto 40 kg/s nel circuito principale e SCRAM automatico quando la pompa principale non gira. Un impianto reale ha protezioni
di questo tipo, ma qui la soglia è didattica. La circolazione naturale resta assente, perché il modello non contiene il dislivello: va dichiarata come limite.

## A3, comando di carico

Reattore e turbina seguono lo stesso obiettivo, aggiornato ogni secondo. [Dati](../frozen-evidence/r6-phase-a115/ramps.txt).

| Velocità | Anticipo del reattore | Angolo massimo in salita | Entro 0,05 MWe da 6 dopo |
| --- | --- | --- | --- |
| 0,2 MWe/min | 0 s | **0,38 rad** | 433 s |
| 0,3 MWe/min | 0 s | 0,47 rad | 355 s |
| 0,5 MWe/min | 0 s | 0,90 rad | 301 s |
| 0,5 MWe/min | 20 s | 0,89 rad | 277 s |
| 1 MWe/min | 0 s | sincronismo perso | 265 s |
| 1 MWe/min | 20 s | sincronismo perso | 246 s |

Anticipare il reattore non aiuta. **Proposta A3:** il pulsante sposta un obiettivo di 0,1 MWe, fino a 6 MWe; l'impianto lo raggiunge a 0,2 MWe al minuto. L'angolo
è simile a quello di P4 (0,365 rad), ma la salita dura cinque minuti invece di dieci.

Limiti dello studio: ogni salita è osservata per 300 s dopo l'ultimo comando e ogni discesa per 120 s. Una prima serie di dieci rampe più lunghe è stata interrotta dal limite di tempo
e non ha dato risultati. Il ritmo di P4, 0,1 MWe al minuto, non è stato riprovato qui. Scendere sotto 5 MWe a questa velocità non è stato provato.

## Controlli

Compilazione senza avvisi. Suite ordinaria: 1.449 superati, 0 falliti, 178 espliciti non eseguiti.

## Che cosa si chiede ora

1. Applicare in `src` e `tests` le proposte A2 e A3, solo nel candidato.
2. Rifare lo studio delle undici azioni e preparare il contratto della fase B, senza eseguirla.
