# Revisione di VR3

**Decisione: VR3 accettato come non bloccante**, approvata dall'utente il 31 dicembre 2026, con il limite numerico descritto
sotto. Esito registrato: `VR3-BOUNDED-PENDING-REVIEW`.

Il [contratto 83](vr3-iodine-xenon83.md) è stato eseguito una sola volta il 31 dicembre 2026. Rilettura offline identica;
impianto non avviato; `src` e `tests` invariati.

| Parte | Errore massimo | Soglia |
| --- | --- | --- |
| A, B. Spegnimento pubblicato, 48 h | 1,3e-9 con passi da 10 ms; meno di 1e-10 con gli altri | 1e-5 |
| Istante del picco | 0,5 s su 9,46 h | 60 s |
| Altezza del picco | meno di 1,4e-9 | 1e-5 |
| C. Accumulo e dimezzamento di potenza, 120 h | meno di 1e-12 | 1e-5 |
| **D. Velocità quasi uguali, passi da 10 ms** | **0,024%** in 16 confronti su 660 | 1e-5, oppure 0,1% se dipende dal passo |
| D. Stessi casi con passi da 1 s e 60 s | entro 1e-5 | 1e-5 |

I due riferimenti indipendenti coincidono entro 2e-14. Il solutore riproduce quindi le equazioni pubblicate.

## Il difetto numerico

Quando xeno e iodio spariscono quasi alla stessa velocità, `CoupledIodineContribution` divide una differenza fra numeri
quasi uguali. Con passi da 10 ms restano poche cifre utili. Il contratto lo aveva dichiarato come rischio.

I punti scelti non contenevano il caso peggiore. Dopo la misura una
[scansione](../frozen-evidence/vr3-rate-gap-scan84/result.txt) ha trovato una differenza di velocità per cui l'errore, simulato per 12 ore,
è **0,29%**: oltre la fascia dello 0,1%. Con quel punto nel contratto l'esito sarebbe stato `VR3-MODEL-DISCREPANCY`.

**Perché non è bloccante:**

- serve un flusso fermo per ore entro circa un decimilionesimo del valore di piena potenza;
- con un'oscillazione relativa di un milionesimo l'errore scende allo 0,0006%, con una di un decimillesimo sparisce;
- lo xeno non è presente in Exact-V9 né nel candidato, come verificato nella loro costruzione. Secondo la regola di VR0, un
  componente non attivo non blocca M10.

## Accettato esplicitamente

1. **Esito limitato, non concorde.** Le ampiezze del difetto sono quelle sopra, compreso lo 0,29% fuori dai punti del contratto.
2. **Correzione rimandata.** È piccola: calcolare il termine con una serie quando le velocità sono vicine. Tocca però `src`,
   vincolato dai contratti da 72 a 83. Conviene farla alla prossima modifica approvata di `src`, e comunque prima di usare lo xeno in
   una qualifica.
3. **Parametri di addestramento non fisici.** Gli scenari M9.3 usano decadimenti 697 e 478 volte più rapidi. VR3 non li convalida.
   Nelle prove riportate con quei parametri l'errore resta entro lo 0,013%.
4. **Ambito:** concentrazioni relative. Restano escluse le concentrazioni assolute e l'effetto sulla reattività.

Si può ora preparare VR4, sul calore di decadimento.
