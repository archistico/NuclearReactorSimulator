# Revisione 101: il limite è più fine della precisione di C4

**Esito: `CANDIDATE-NOT-QUALIFIED`.** Residuo massimo 7,99 contro 1, dopo 9,56 della prova 100. La ricerca è finita da sola in 3 minuti. Come
previsto dal [contratto 101](r3-balanced-equilibrium101.md) si torna al progetto; R3 non è stato ripetuto. Proposta approvata dall'utente il 1° gennaio 2027.
Dati in `eng/frozen-evidence/r3-balanced-equilibrium101`.

## Causa individuata

Nei nodi con vapore C4 cerca la temperatura per tentativi e si ferma quando l'energia torna entro una parte su dieci miliardi
(`IsMixtureEnergyRoot`). La pressione quindi non varia con continuità, ma a gradini. Misura con la sola chiusura, nel punto 101, variando
l'energia di ciascun nodo di due parti su dieci miliardi, in 4.001 valori:

| Nodo | Pressioni diverse trovate | Gradino massimo |
| --- | ---: | ---: |
| `drum`, miscela | 4 | 0,0029 Pa |
| `steam`, miscela | 4 | 0,0017 Pa |
| `suction`, liquido | 4.001 | 0,00005 Pa |

Un solo gradino di `drum`, convertito nelle unità dei residui (limite 1), vale:

- **3,1 unità** sulla portata di vapore verso `steam`;
- **4,9 unità** sulla massa di `suction`, attraverso il nuovo ricircolo.

Le derivate misurate su variazioni così piccole non descrivono bene l'impianto e la ricerca procede quasi a caso. Con la legge precedente la massa di
`suction` era bloccata e il suo residuo era sempre zero; il punto 71 era arrivato a 0,95 con una combinazione favorevole di gradini. Ora c'è un vincolo in
più, e la combinazione è molto più difficile da trovare.

**Non provato:** che i gradini siano l'unico ostacolo. Spiegano da 3 a 5 unità ciascuno, compatibili con il residuo rimasto.

## Strade

| Strada | Effetto | Giudizio |
| --- | --- | --- |
| Affinare la ricerca della temperatura in C4 | toglie i gradini; pressioni cambiate di millesimi di Pa | **raccomandata** |
| Allargare il limite dei residui | più semplice | sconsigliata: cambia una soglia dopo la misura |
| Altre ricerche con C4 com'è | dipende dalla fortuna | sconsigliata |

R3, R4 e R5 vanno comunque ripetuti per il nuovo ricircolo, quindi la modifica di C4 non aggiunge altre prove di impianto.

## Proposta: contratto 102

1. **Modifica:** nella miscela di C4 continuare la ricerca fino alla precisione del calcolatore. Exact-V9 e desktop non usano questo codice.
2. **Accettazione, fissata ora:**
   - gradino di pressione al massimo 0,00003 Pa in ogni nodo con miscela del punto 101, circa cento volte meno di oggi;
   - stati di liquido e vapore identici; fase identica ovunque;
   - pressione della miscela cambiata al massimo di una parte su un miliardo;
   - nessuna memoria allocata; tempo di calcolo della chiusura misurato e riportato;
   - suite ordinaria senza esiti cambiati.
3. **Ricerca del punto a 5 MWe** dal punto 101, con metodo e limiti del contratto 101. Un solo tentativo.
4. **Se confermato:** adozione nel candidato C4 e qualifica R3 con i limiti della 72.

Se la modifica non rispetta l'accettazione, o il punto non è confermato, ci si ferma.

## Stato del codice

La nuova modalità di ricircolo è in `src` ma nessun impianto la usa. Candidato C4, Exact-V9 e desktop non cambiano.
