# Revisione di R5

**Decisione: R5 PASS**, approvata dall'utente il 31 dicembre 2026, nei limiti indicati sotto.

Il [contratto 79](r5-vr2-reentry79.md) è stato eseguito una sola volta il 31 dicembre 2026: `R5-PASS-PENDING-REVIEW`,
27.419 righe di confronto, nessuna bloccante. Rilettura offline identica; impianto non avviato; `src` e `tests` invariati.

| Parte | Errore massimo decisivo | Fascia |
| --- | --- | --- |
| A. Matrice VR2, liquido e vapore | meno di 0,001% | quantitativa |
| A. Matrice VR2, saturazione con le formule vecchie | 5,5% sulle energie | limitata |
| B. Proprietà di trasporto | meno di 0,001% | quantitativa |
| C. Fuori dai nodi: liquido, 200–300 °C | 0,41% in pressione | quantitativa |
| C. Fuori dai nodi: miscela, 200–300 °C | 0,002% in pressione | quantitativa |
| **C. Fuori dai nodi: vapore, 200–300 °C** | **22,7% in pressione**, mediana 7,4% | **solo qualitativa** |
| D. 864 stati visitati in R4 | 1,5% in pressione | quantitativa |
| E. Vuoto e livello | 0,022% | quantitativa |

- **Controllo:** Exact-V9 ridà l'esito VR2 archiviato, con errore massimo del 747% nell'acqua compressa.
- **Dubbio sul livello chiuso:** le formule vecchie di densità sono quasi esatte. Usarle ancora per livello e vuoto non ha
  effetto rilevante e non serve modificare `src`.

## Il punto debole: vapore molto surriscaldato

Il 22,7% è vicino al limite del 25%. Per escludere che dipendesse dai punti scelti, la
[scansione 80](../frozen-evidence/r5-vapor-scan80/result.txt) ha provato 1.501.000 stati fra 40 e 340 °C dopo la misura:

- massimo ancora 22,7%, nessuno stato oltre il 25%, nessuno irrisolto;
- l'errore dipende dal surriscaldamento: sotto 0,05% entro 1 K, sotto 1% entro 10 K, sotto 5% entro 30 K, poi cresce;
- i 66 stati di vapore secco visitati in R4 sono vicini alla saturazione; sui loro nodi l'errore massimo è 0,05%.

La causa probabile è la distanza fra i nodi della tabella nel vapore a bassa densità; non è stata isolata.

## Accettato esplicitamente

1. **Vapore surriscaldato oltre 30 K:** solo uso qualitativo. Una manovra che portasse l'impianto lì richiede prima una
   tabella più fitta, quindi una modifica di `src` e nuove prove R3 e R4.
2. **Fuori dal campo 200–300 °C:** liquido freddo a pressioni di pochi kPa con errori fino al 24%, solo riportati.
3. **Limiti già noti:** vapore sotto 0,005 MPa e liquido vicino a 350 °C.
4. **Ambito:** R5 valuta le proprietà dell'acqua, non il comportamento dell'impianto. Non attiva C4 nel desktop.

Si può ora preparare VR3, il confronto su iodio e xeno dopo lo spegnimento.
