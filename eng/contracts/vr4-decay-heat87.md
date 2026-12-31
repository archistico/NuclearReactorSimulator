# Contratto 87: VR4, calore di decadimento

Esegue le parti C e D del [piano 86](vr4-decay-heat-planning86.md), approvato dall'utente il 31 dicembre 2026. Domanda ed esiti sono
quelli del [contratto VR0, §6](m10/M10_FINAL_VR0_REFERENCE_PROVENANCE_CONTRACT.md).

## Che cosa si controlla

1. **Testo di tutto `src`:** chi usa i tipi del calore di decadimento fuori dalle loro cartelle, chi li costruisce e quale
   valore riceve ogni `IntegratedPrimaryCircuitInputs`. Sono ammessi solo zero o la copia del valore già presente.
2. **Impianti costruiti:** Exact-V9 e il candidato C4 usati in R4. Si percorrono tutti gli oggetti raggiungibili, compresi quelli
   privati, e si cercano modelli di calore residuo e potenze diverse da zero.
3. **In più rispetto al piano:** la stessa lettura su tutte le altre condizioni iniziali del programma. Un valore diverso da zero
   anche in una sola di queste ferma VR4.

La costruzione comprende i due passi di preparazione da 10 ms che il programma esegue sempre. Dopo la costruzione nessun impianto avanza.

## Esiti

| Esito | Condizione |
| --- | --- |
| `REFERENCE-GAP-NO-CANONICAL-PRODUCTION-CONFIG` | nessun uso, nessun modello e potenza zero ovunque; ripetizione identica |
| `VR4-STOP-ACTIVE-OWNER` | un uso, un modello o una potenza diversa da zero |
| `VR4-INVALID` | potenze non trovate, lettura incompleta o ripetizione diversa |

Una sola esecuzione. `src` e `tests` restano vincolati alle impronte del contratto 83. Le parti A, B ed E sono consultazioni e
letture: si riportano nella revisione, con le fonti.
