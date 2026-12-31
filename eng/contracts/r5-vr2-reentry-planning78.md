# Piano 78: R5, rientro nella valutazione fisica VR2

**Piano preparato il 31 dicembre 2026. Nessuna misura eseguita; l'esecuzione richiede un'approvazione separata.**

VR2 confronta la chiusura acqua–vapore con IAPWS-IF97. Exact-V9 lo ha fallito (`MODEL-DISCREPANCY-BLOCKING`): in acqua
compressa dava 9,8, 40,9 e 84,7 MPa invece di 2, 7 e 10. R5 ripete la valutazione con la C4 riparata del candidato che ha
superato [R3](r3-confirmed-candidate-review73.md) e [R4](r4-materiality-review77.md). Non avvia l'impianto.

## Perché non basta ripetere VR2

1. **I punti di VR2 sono nodi della tabella di C4.** In [R2](m10/M10_FINAL_VR2_R2_FOCUSED_THERMODYNAMIC_REFERENCE_TOPOLOGY_QUALIFICATION1.md)
   l'errore risultava quasi ovunque zero: conferma la tabella, non l'interpolazione fra i nodi.
2. **Restano formule vecchie nel candidato.** Con C4 lo stato dei nodi e il trasporto usano la tabella, ma
   `GetSaturationProperties` usa ancora le correlazioni di Exact-V9. Da lì vengono il livello del corpo cilindrico
   (`SteamDrumSeparationSolver`) e la frazione di vuoto (`WaterSteamVoidFractionSolver`, usata anche dal nocciolo).
   R2, R3 e R4 non hanno misurato questo effetto.
3. **C4 è cambiata dopo R2**, con le riparazioni 67 e 70.

## Misure

| Parte | Che cosa | Punti |
| --- | --- | --- |
| A | Matrice VR2 originale, invariata, in modalità C4 | 10 temperature di saturazione, 360 °C solo pressione, 5 stati liquidi, 4 di vapore |
| B | Proprietà di saturazione usate per il trasporto | le stesse 10 temperature |
| C | Stati fuori dai nodi della tabella | griglia fissata nel contratto prima della misura, da 20 a 340 °C: liquido fino a 15 MPa, miscela, vapore da 0,005 a 10 MPa; almeno 10.000 stati |
| D | Stati realmente visitati in R4 | 864 stati dei 12 nodi, dai dati congelati della prova 74 |
| E | Livello del corpo cilindrico e frazione di vuoto | miscele di D, formule attuali contro IF97 |

IF97 è usato con la ricerca corretta nel [giudizio 76](r4-materiality-judgement76.md). Exact-V9 percorre la parte A come
controllo: deve ridare l'esito bloccante e i tre valori già archiviati.

## Criteri

Fasce e blocchi sono quelli di VR2, senza modifiche: ≤2% quantitativo, ≤10% limitato, ≤25% solo qualitativo, oltre 25%
bloccante. Il campo decisivo di VR2 è fra 200 e 300 °C.

| Parte | Blocca se |
| --- | --- |
| Tutte | autocontrollo IF97 oltre 1e-8, valore non finito, ripetizione diversa |
| A, B | stato non risolto, fase sbagliata o errore oltre 25% nel campo decisivo |
| C | come sopra; fuori dal campo decisivo si riporta soltanto |
| D | stato non risolto o errore di pressione oltre 25%, su tutti i nodi |
| E | errore oltre 25% nella frazione di vuoto o nel livello |

Le fasi si confrontano fuori da una fascia attorno alla saturazione, che il contratto fissa prima della misura: sul
confine un arrotondamento può cambiare fase senza cambiare la pressione.

C, D ed E sono più severe di VR2. Sono dichiarate ora perché i dati finora noti non le rendano una formalità.

## Esiti

| Esito | Conseguenza |
| --- | --- |
| `R5-PASS-PENDING-REVIEW` | Revisione; dopo l'approvazione si può preparare VR3. R6 resta una decisione separata. |
| `R5-MODEL-DISCREPANCY-BLOCKING` | Diagnosi e proposta. Nessuna formula o soglia cambia nella stessa prova. |
| `R5-REFERENCE-HARNESS-FAIL` | Strumento non valido: nessuna conclusione sul modello. |

Anche con un PASS la revisione deve riportare la parte E. Se l'errore è rilevante, usare la tabella anche per livello e
vuoto è una modifica di `src`: sposterebbe il punto di equilibrio e richiederebbe di ripetere R3 e R4.

## Limiti già noti da riportare

- Vapore sotto 0,005 MPa: errore di pressione fino all'1,2%.
- Liquido vicino a 350 °C: salti fino a 1,5 MPa dove la tabella finisce.
- La deriva della portata durante la salita non è termodinamica secondo R4. La sua causa appartiene a P3-R1.

## Lavoro dopo l'approvazione

1. Programma in `eng/diagnostics/R5Reentry`, senza modificare `src` o `tests`.
2. Prove del giudizio su dati sintetici, poi contratto con impronte dei file.
3. Una sola esecuzione, congelamento, rilettura offline e revisione.
