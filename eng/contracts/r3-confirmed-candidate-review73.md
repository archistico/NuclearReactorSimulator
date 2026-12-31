# Revisione della qualifica R3 72

**Decisione: R3 PASS**, approvata dall'utente il 31 dicembre 2026. Vale per 120 s a 5 MWe costanti.

| Controllo | Risultato |
| --- | --- |
| Qualifica 72 | 128 + 128 + 128 passi senza differenze; 12.000 passi senza violazioni; due processi identici |
| Rilettura offline | contratto, alberi ed evidenze autentici; stesso giudizio |
| Controllo negativo | il vecchio candidato C4 è respinto dagli stessi limiti dal passo 22 |
| Exact-V9 | 128 impronte su 128 identiche a quelle della qualifica 61 |
| [Riparazione 70](c4-liquid-seam-repair70.md) | [PASS](../frozen-evidence/c4-liquid-seam-repair70/result.txt): salto ≤ 0,005 kPa; nessuno stato di altri rami cambiato |
| [Punto 71](r3-seam-equilibrium71.md) | [confermato](../frozen-evidence/r3-seam-equilibrium71/result.txt): massimo 0,953, criterio ≤ 1; solidi entro 0,02 W |
| Suite ordinaria | 1.428 superati, zero fallimenti, 177 espliciti esclusi; evidenze correnti PASS |

## Accettato esplicitamente

1. **Chiusura e punto cambiano insieme**, come nella qualifica 61.
2. **Margine sui residui più stretto:** 0,953 contro 0,378 del punto precedente. È ripetibile bit per bit e i limiti
   della qualifica R3 non dipendono dai residui.
3. **Un test storico aggiornato:** `BaselineRecipe_RepeatsAndPreservesPreRepairEvidence` confrontava anche le pressioni
   ricavate dalla vecchia formula. Ora, per `suction`, `hotwell` e `feedwater-inventory`, vincola massa, energia e fase;
   per gli altri nove nodi tutto resta identico. Il file storico non è cambiato.
4. **Resta un tratto non riparato** vicino a 350 °C, dove la tabella finisce: salti fino a 1,5 MPa. L'impianto lavora a
   circa 280 °C.
5. **Test esplicito R1:** non rieseguito in modo valido. Richiede stati identici alla vecchia chiusura, quindi dopo la
   riparazione 70 non può più essere usato come criterio sul codice attuale.
