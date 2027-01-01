# Revisione della prova R4 105

**Esito: `R4-PASS-PENDING-REVIEW`.** Eseguita una sola volta il 1° gennaio 2027 secondo il [contratto 105](r4-materiality-recheck105.md); rilettura
offline identica. Approvata dall'utente il 1° gennaio 2027, con i cinque punti da accettare: **R4 PASS** con il ricircolo riparato.

## La deriva è sparita

Portata della pompa principale dopo il comando, in kg/s:

| Tempo | Prova 74, prima | Prova 105, ora |
| ---: | ---: | ---: |
| 0 s | circa 99 | 99,29 |
| 900 s | 99 | 100,27 |
| 1.800 s | in salita | 100,19 |
| 2.700 s | in salita | 100,06 |
| 3.600 s | **195**, ancora in salita | **100,05**, stabile |

| Controllo | Misura | Limite |
| --- | ---: | ---: |
| Percorso e processi | completo; due processi identici | – |
| Limiti di conservazione e rollback | nessuna violazione | 0 |
| Variazione della pompa, ultimi 1.800 s | 0,14 kg/s | 0,5 |
| Portata minima e massima | 98,76 e **104,96** kg/s | 95 e 105 |
| Effetto dell'errore di pressione, canale | fino allo 0,70% della portata | 1% |
| Effetto dell'errore di pressione, pompa | fino allo 0,30% | 1% |
| Effetto dell'errore di pressione, ritorno e alimento | fino allo 0,01% | 1%; rapporto 0,1 |
| Potenza finale | 5,997 MWe | riportata |

Suite ordinaria tutta verde.

## Da accettare esplicitamente

1. **Il PASS dipende dalla regola approvata prima della prova.** Con la sola regola originale l'esito sarebbe `R4-MATERIALITY-BLOCKING`, con rapporti
   fino a 69: la variazione di portata è quasi zero, quindi il divisore è il minimo di 0,01 kg/s. L'effetto assoluto nel canale è 0,70 kg/s, simile a
   quello della prova 74 (0,5–0,8).
2. **Il picco è vicino al limite.** 104,96 su 105 kg/s, a 92 s dal comando. È un'onda regolare di circa due minuti nel transitorio iniziale. La lettura è
   ogni secondo; attorno al massimo varia di meno di 0,02 kg/s al secondo.
3. **Un po' di vapore all'aspirazione della pompa.** Da 60 a 720 s, nelle letture ogni minuto, fino allo 0,08% in massa, meno del 2% in volume. C'era già
   nella prova 74, da 60 a 1.080 s e fino allo 0,02%. Il modello della pompa non simula la cavitazione.
4. **L'impianto si assesta lentamente.** 19 grandezze su 25 hanno ancora una tendenza attiva secondo il criterio storico, come prima. Negli ultimi cinque
   minuti però la potenza cambia di 0,003 MWe e il livello di 0,00003.
5. **Ambito:** una sola salita da 5 a 6 MWe e un'ora. Discese e potenze maggiori spettano a P4.

## Proposta: R5 106

Ripetere il [confronto 79](r5-vr2-reentry79.md) con IF97 sulla chiusura attuale, usando gli stati visitati nella prova 105. Parti, soglie ed esiti
restano identici; l'impianto non viene avviato; un solo tentativo. Con il PASS, P3-R2 è concluso e si prepara il piano di P4.
