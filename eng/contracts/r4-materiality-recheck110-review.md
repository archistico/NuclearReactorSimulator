# Revisione 110: R4 con il comando di carico riparato

**In attesa di decisione dell'utente.** Il programma dà `R4-PASS-PENDING-REVIEW`: [contratto](r4-materiality-recheck110.md),
[evidenze](../frozen-evidence/r4-materiality-recheck110/). Una sola esecuzione, due processi identici, revisione non in linea identica.

| Regola | Limite | Prova 105 | **Prova 110** |
| --- | ---: | ---: | ---: |
| Angolo massimo fra generatore e rete | 1,571 rad | sincronismo perso | **0,365 rad** |
| Frequenza (solo riportata) | – | 49,46–50,05 Hz | **49,975–50,007 Hz** |
| Pompa principale, salita compresa | 95–105 kg/s | 98,76–104,96 | **98,60–102,59** |
| Variazione della pompa negli ultimi 1.800 s | 0,5 kg/s | 0,14 | **0,02** |
| Effetto dell'errore di pressione | 1% della portata | ≤0,70% | **≤0,57%** |
| Limiti di conservazione | invariati | rispettati | **rispettati** |

Potenza entro 0,05 MWe da 6 dopo 117 s dall'ultimo comando ed entro 0,01 MWe dopo 1.819 s; finale 6,004 MWe.

## Che cosa va dichiarato

- **La pressione non si ferma.** Negli ultimi 1.800 s il corpo cilindrico sale da 6,26 a 6,63 MPa in modo quasi lineare, la valvola si chiude dall'80 al 56%
  e il livello scende da 0,505 a 0,478. Nessuna regola R4 lo limita, ma non è uno stato stazionario. Nella prova 105 la pressione si fermava, perché la
  valvola restava ferma. Causa e rimedio nel [documento 112](p4-pressure-hold-design112.md).
- La valvola resta tutta aperta fra 111 e 983 s: a 6 MWe il margine è poco.
- Vapore all'aspirazione della pompa dal secondo minuto della salita fino a 1.020 s, al massimo 0,12% in massa (0,08% nella 105). La cavitazione non
  è modellata.
- La regola originale da sola darebbe ancora `R4-MATERIALITY-BLOCKING`; 19 andamenti lenti su 25 sono ancora attivi.
