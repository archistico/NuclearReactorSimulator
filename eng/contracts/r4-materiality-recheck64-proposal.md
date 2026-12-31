# Proposta di contratto 64: prova R4 del candidato

**Stato: proposta, non approvata.** Il contratto non esiste e il candidato non è stato eseguito in R4.

Percorso, giudizio, esiti e arresti sono quelli del [piano R4](r4-materiality-calibration63.md), con una
sola correzione.

## Correzione del drenaggio dell'umidità

Il piano applica a ogni passo il limite di R3 "drenaggio sopra zero". Il collaudo mostra che per la salita
è sbagliato: Exact-V9 parte con vapore al 97,7% e durante il percorso il drenaggio tocca zero.
`TurbineExpansionSolver` lo calcola dalla parte liquida del vapore in ingresso; con vapore secco vale zero.
Non è un guasto. Con quel limite anche Exact-V9 risulterebbe `R4-TRAJECTORY-BLOCKING`.

| | Piano 63 | Proposta 64 |
| --- | --- | --- |
| Riferimento a 5 MWe | sopra zero | sopra zero, invariato |
| Salita e osservazione | sopra zero | finito e non negativo; minimo riportato |

La correzione nasce dai dati di Exact-V9, prima di conoscere quelli del candidato. Nessun'altra soglia
cambia. Va realizzata in file nuovi: quelli del collaudo sono vincolati dal contratto 63.

## Esecuzione proposta

Due processi indipendenti per ciascuna traiettoria, un solo tentativo. Un esito favorevole resta
`R4-PASS-PENDING-REVIEW` fino alla revisione; Exact-V9 resta predefinito.
