# P4, documento 107: l'impianto può arrivare a 10 MWe?

**Scelta dell'utente, 1° gennaio 2027: strada A.** La misura 108 proposta sotto non è stata eseguita; il numero 108 è ora del
[documento sul comando di carico](p4-load-control-design108.md). Calcolo sui dati della [prova 105](r4-materiality-recheck105-review.md) e lettura del codice; nessuna nuova esecuzione.

P4 chiede una finestra stabile a 10 MWe e il ritorno a 5. **Secondo il calcolo la configurazione attuale non può tenerla.** Le stesse resistenze e
gli stessi limiti valgono per Exact-V9, quindi non è un difetto di C4.

## I tre limiti

| Componente | Limite nella configurazione | A 6 MWe, misurato | Per 10 MWe, stimato | Potenza massima stimata |
| --- | --- | ---: | ---: | ---: |
| **Turbina e linee vapore** | pressione proporzionale al quadrato della portata | 15,4 kg/s, 6,64 MPa | 25 kg/s, **circa 16 MPa** | **circa 6,3 MWe** a 6,64 MPa |
| Condensatore, calore | 40 MW | 34 MW | 55 MW | circa 7 MWe |
| Condensatore, portata | 20 kg/s | 15,4 kg/s | 25 kg/s | circa 8 MWe |

- **Turbina:** la resistenza di 21.400 Pa·s²/kg² assorbe quasi tutta la caduta di pressione. Con la valvola tutta aperta passano circa 16 kg/s. Anche con
  8 MPa nel corpo cilindrico si arriva a circa 6,9 MWe.
- **Ipotesi:** lavoro per chilogrammo costante, 430 kJ/kg, come misurato a 5 e a 6 MWe. Il valore esatto va misurato.

## Che cosa dicono le prove storiche

- Il comando di carico del desktop aggiunge 5 MWe in un colpo. Con Exact-V9 l'impianto scatta per perdita di sincronismo 1,36 s dopo.
- Le salite a piccoli passi non scattano, ma nessuna è mai arrivata a 10 MWe
  ([piano di chiusura](m10/M10_FINAL_REPLACEMENT_LONG_CLOSURE_PLAN.md), diagnosi 1–6). Il limite della turbina può spiegarlo.
- **Conseguenza per chi usa il programma:** la missione 5→10→5 del desktop propone un obiettivo che l'impianto, secondo il calcolo, non può mantenere.

## Proposta: misura 108, senza modificare `src`

Salita a gradini del candidato per misurare la potenza massima, in due processi identici:

1. da 5 MWe, gradini di 0,25 MWe fino a 7,5 richiesti, 300 s ciascuno; il reattore segue il carico come nella prova 105;
2. ritorno a 5 MWe con gli stessi gradini e 600 s di assestamento;
3. arresto al primo scatto, rollback o idraulica non convergente.

| Esito | Condizione |
| --- | --- |
| `RANGE-LIMIT-CONFIRMED` | la potenza media degli ultimi 60 s di un gradino resta almeno 0,1 MWe sotto la richiesta per due gradini di fila |
| `RANGE-LIMIT-NOT-FOUND` | tutti i gradini raggiunti: il calcolo è sbagliato e P4 può seguire il piano originale |
| `RANGE-STOPPED` | arresto: diagnosi dai dati |

È una misura, non una qualifica: non approva P4. Le 300 s servono a riconoscere il limite, non a dimostrare un equilibrio.

## Poi sceglierai tu

| Strada | Che cosa comporta | Risultato |
| --- | --- | --- |
| **A. Dichiarare il campo reale** | P4 su 5→6→5; comando di carico più fine; missione e manuale adattati | più breve; produzione fino a circa 6 MWe |
| **B. Ridimensionare turbina e condensatore** | nuovo progetto, nuovo punto, R3, R4 e R5 da ripetere, poi P4 a 10 MWe | più lunga; rispetta l'obiettivo originale |

Consiglio di decidere dopo la misura.
