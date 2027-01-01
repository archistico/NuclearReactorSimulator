# Revisione 102: la modifica funziona, ma un criterio non è rispettato

**Esito: accettazione non superata.** Tutti i controlli sulla chiusura passano, ma due test della suite ordinaria cambiano esito. Il
[contratto 102](c4-mixture-precision102.md) chiedeva "nessun esito cambiato": la ricerca 103 non è partita e `src` e `tests` sono tornati come
prima. Proposta approvata dall'utente il 1° gennaio 2027.

| Controllo | Limite | Misura |
| --- | --- | --- |
| Gradino di pressione massimo, nodi con miscela | 0,00003 Pa | da 0,0030 a **0,0000022 Pa** |
| Stati fuori dalla miscela cambiati | 0 | **0** su 4.828.000 confrontati |
| Ramo o fase cambiati | 0 | **0** |
| Pressione della miscela | una parte su un miliardo | **0,4** parti su un miliardo |
| Memoria allocata | 0 | **0** |
| Tempo medio per stato | da riportare | da 2.817 a 2.946 ns (+5%) |
| Suite ordinaria | nessun esito cambiato | **2 test cambiati** |

## I due test

Il criterio era sbagliato nella mia proposta: questi test dipendono proprio dai millesimi di Pa che la modifica voleva cambiare.

1. **`BaselineRecipe_RepeatsAndPreservesPreRepairEvidence`** confronta cifra per cifra le pressioni di una prova storica. La prima differenza è di
   0,0003 Pa su 4 MPa. Con una tolleranza di una parte su un miliardo sui soli valori derivati della miscela (pressione, temperatura, titolo) il
   test passa; masse, energie, fase e nodi liquidi restano identici.
2. **`Candidate_KeepsHundredRunningStepsHealthyStationaryAndInsideOfficialRanges`** controlla i residui del punto 71. Con la chiusura più fine
   arrivano a 2,90 contro 1: il punto 71 stava nel limite anche grazie ai gradini. Impianto sano e intervalli ufficiali restano rispettati fino al
   primo controllo fallito. Il punto 71 verrebbe comunque sostituito dal nuovo.

## Proposta

1. Riapplicare la modifica, conservata in `eng/diagnostics/C4MixturePrecision/repair102.patch`, con la tolleranza del primo test.
2. Lasciare invariato il secondo test: resta rosso solo durante la ricerca e viene riferito al nuovo punto se questo è confermato.
3. Una sola ricerca 103, con i limiti già approvati.
4. **Se confermato:** adozione nel candidato C4, suite ordinaria tutta verde, poi qualifica R3 104.
5. **Se non confermato:** `src` e `tests` tornano come ora e si torna al progetto.

Per ripetere la misura senza toccare `src`: `dotnet run --project eng/diagnostics/C4MixturePrecision -c Release`.
