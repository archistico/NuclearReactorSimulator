# Riparazione 97: ricircolo richiamato dalla pressione

Approvata dall'utente il 31 dicembre 2026 secondo il [documento 96](p3r2-recirculation-design96.md). I criteri sono fissati prima di
modificare `src`. Codice precedente in `eng/baselines/src-tests-after-p3r1-94.zip`.

## Regola

Nuova modalità opzionale `PressureBalancedCirculation`:

`ricircolo = max(0, portata della pompa + 1e-5 × (pressione del corpo cilindrico − pressione di aspirazione))`, in kg/s e Pa

Resta il limite sull'acqua separabile (ADR 0093). La usa solo il candidato C4 confermato.

## Accettazione

| Controllo | Limite |
| --- | --- |
| Formula con aspirazione più bassa e più alta del corpo cilindrico | uguale entro 1e-9 kg/s |
| Aspirazione molto più alta | ricircolo zero, mai negativo |
| Liquido in arrivo superiore alla pompa | resta nel corpo cilindrico |
| Massa ed energia interne al trasferimento | somma zero |
| Corpo cilindrico senza liquido, o quasi vuoto | stesso limite di prima |
| Modalità esistenti, Exact-V9 e desktop | nessuna prova ordinaria cambia esito |

## Passi successivi

1. **98, punto di equilibrio a 5 MWe:** metodo e limiti del [punto 71](r3-seam-equilibrium71.md), dallo stesso punto.
2. **99, qualifica R3:** passi, limiti e controlli della [qualifica 72](r3-confirmed-candidate-qualification72.md).

Se 98 o 99 non passano, ci si ferma e si riferisce. R4 e R5 richiedono un'approvazione separata.
