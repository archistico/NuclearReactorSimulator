# Esito della riparazione 67

**`PASS-C4-VAPOR-REPAIR`. La riparazione è applicata a `src`; C4 resta opzionale e Exact-V9 predefinito.**

| Controllo | Risultato |
| --- | --- |
| Stati già risolti | nessuno cambiato su 10,3 milioni di confronti |
| Stati aggiunti | 1.964.531, solo nei due intervalli; nessuna energia senza risposta |
| Continuità | nessun valore fuori dai due esistenti confinanti |
| Pressione rispetto a IF97 | 0,074% da 0,005 MPa in su, limite 0,1%; sotto, 0,43% con limite 1,2% |
| Temperatura rispetto a IF97 | 0,091 K, limite 0,1 K |
| Qualifica R3 ripetuta | cinque file identici alla prova 61 |
| 1.679 osservazioni storiche | identiche |
| Suite ordinaria | 1.421 superati, zero fallimenti, 177 espliciti esclusi |
| Evidenze correnti | PASS |

- **Modifiche:** un file di `src`, il nuovo test `C4VaporGapTests` (10 casi) e il nome del contratto atteso dal
  registratore R4.
- **Limiti:** la riparazione riguarda solo il vapore accanto alla saturazione. Non dimostra che la salita di
  R4 arrivi in fondo.
- **Test R1:** resta fallito, come con il codice originale, per l'impronta di un altro file cambiata in
  passato; il confronto delle osservazioni lo precede ed è conforme.
- **Riletture:** i contratti 63 e 64 vincolano il codice precedente. Si rileggono in una cartella creata con
  `baseline-restore-r4`.
