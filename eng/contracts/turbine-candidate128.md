# Contratto 128: prove del candidato con la nuova portata della turbina

**In pausa dal 2 gennaio 2027, non annullata:** l'utente dà priorità alla nuova interfaccia. **Proposta ancora da approvare.** Nulla è stato scritto o eseguito. Riguarda il candidato interno dell'[ADR 0221](../../docs/adr/0221-cone-law-turbine-candidate.md), nato dallo [studio 127](turbine-flow-law127.md).

## Prove, in quest'ordine

Le stesse del [contratto 117](r6-phase-b117.md), sul nuovo candidato: **comandi, R3, R4, P4, R5**. Una sola esecuzione ciascuna, in due processi; al primo esito negativo ci si ferma e si riferisce.
Prima si scrivono i programmi, si collaudano su casi inventati e si registrano le impronte di `src` e `tests`.

## Criteri

Tutti quelli del contratto 117, senza cambiare alcuna soglia. La composizione di controllo di R3 dichiara la nuova legge e i due volumi.

Se ne aggiungono tre, perché la P5 della versione 10 era passata nonostante l'accumulo di vapore:

| Criterio nuovo | Limite |
| --- | --- |
| P4, a fine prova: pressione all'ingresso della turbina rispetto all'inizio | entro 0,04 MPa |
| P4, a fine prova: apertura della valvola rispetto all'inizio | entro 3 punti percentuali |
| Comandi: con interruttore aperto o scatto del generatore | nessuno scatto della turbina |

Nello studio i primi due valgono 0,002 MPa e 1,0 punti; con la versione 10 sarebbero 1,3 MPa e 16 punti. I limiti sono scelti conoscendo lo studio: la prova verifica che il risultato sia completo e ripetibile, non è
una previsione alla cieca.

Le pressioni del pozzo caldo si confrontano con IF97 e si riferiscono, senza decidere: il limite già accettato riguarda la versione 10.

## Dopo

Con esito favorevole e revisione approvata si decide se attivare la versione 11. P5 si ripete allora con un contratto suo, che confronta valvola e pressione della turbina fra un ciclo e l'altro.
