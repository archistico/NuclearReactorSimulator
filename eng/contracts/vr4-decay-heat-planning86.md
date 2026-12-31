# Piano 86: VR4, calore di decadimento

**Piano preparato il 31 dicembre 2026. Nessuna verifica eseguita; l'esecuzione richiede un'approvazione separata.**

Dopo lo spegnimento un reattore continua a produrre calore. VR4 stabilisce se il simulatore ha un modello di questo calore
confrontabile con lo standard ANSI/ANS-5.1. Domanda, uscite ed esito atteso sono quelli del
[contratto VR0, §6](m10/M10_FINAL_VR0_REFERENCE_PROVENANCE_CONTRACT.md). VR4 non modifica `src` o `tests`.

## Punto di partenza

Una lettura preliminare del codice conferma quanto scritto in VR0:

- `DecayHeatSolver` esiste, ma in `src` nessuno costruisce una `DecayHeatDefinition` né crea il solutore;
- la condizione iniziale fornisce calore di decadimento zero, e i tre solutori di controllo ricopiano quel valore;
- le sole configurazioni sono nei test e contengono numeri di prova.

Non c'è quindi una curva del simulatore da confrontare. Il precedente piano di dettaglio chiedeva errori a 1 s, 10 s, 100 s,
1 h, 10 h e 1 giorno. VR0, successivo, lo restringe a una verifica di ciò che manca. Quei tempi restano fissati per il futuro.

## Verifiche

| Parte | Che cosa | Come |
| --- | --- | --- |
| A | Edizione e ambito dello standard | pagine ufficiali ANS, con data di consultazione |
| B | Tabella numerica utilizzabile | fonte autorevole, accessibile e citabile senza copiare lo standard |
| C | Collegamento nel programma | ricerca in tutto `src` di definizioni, solutore e valori assegnati |
| D | Valore effettivo in Exact-V9 e nel candidato C4 | costruzione dei due impianti senza avanzare; lettura del calore di decadimento |
| E | Affermazioni nella documentazione | ricerca di frasi che facciano credere attivo o validato il calore residuo |

Il solutore non viene misurato: sarebbe una prova matematica su parametri inventati, non un confronto con ANS-5.1.

## Esiti

| Esito | Condizione |
| --- | --- |
| `REFERENCE-GAP-NO-CANONICAL-PRODUCTION-CONFIG` | nessuna definizione in produzione e valore zero in C e D |
| `VR4-STOP-ACTIVE-OWNER` | definizione trovata o valore diverso da zero: VR0 non descrive più il programma, serve un nuovo piano |
| `VR4-INVALID` | impianti non costruiti o ricerca incompleta |

Se in B non si trova una tabella utilizzabile, l'esito non cambia: la mancanza si registra come requisito per M12.5.

## Conseguenze del primo esito

- **P3-R1 non è bloccato.** Riguarda il funzionamento in potenza e il calore di decadimento vi è assente, non sbagliato.
- **Dopo uno scatto il simulatore sottostima il calore da smaltire.** Nessuno scenario può essere presentato come
  rappresentazione quantitativa del raffreddamento dopo lo spegnimento.
- **M12.5 deve prima definire un modello.** Nessun coefficiente ricavato da ANS si introduce dentro VR4.

## Lavoro dopo l'approvazione

1. Programma in `eng/diagnostics/Vr4DecayHeat` per C e D, con contratto e impronte; una sola esecuzione e rilettura.
2. Consultazione delle fonti per A e B; nessun dato del progetto viene inviato all'esterno.
3. Revisione, con le eventuali frasi da correggere in E.

Dopo VR4 resta VR5, la decisione complessiva su VR1–VR4, che non richiede nuove misure. R6 resta una decisione separata.
