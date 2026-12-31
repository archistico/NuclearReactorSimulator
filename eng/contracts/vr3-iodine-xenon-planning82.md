# Piano 82: VR3, iodio e xeno dopo lo spegnimento

**Piano preparato il 31 dicembre 2026. Il solutore non è stato misurato; l'esecuzione richiede un'approvazione separata.**

VR3 verifica se `IodineXenonSolver` riproduce le equazioni pubblicate di I-135 e Xe-135. Il caso e le soglie sono quelli
fissati dal [contratto VR0](m10/M10_FINAL_VR0_REFERENCE_PROVENANCE_CONTRACT.md), prima di qualsiasi risultato. Non avvia
l'impianto e non modifica `src` o `tests`.

## Caso di riferimento

Fonte indicata da VR0: Lamarsh e Baratta, *Introduction to Nuclear Engineering*, 3ª ed., §7.5. Lungo funzionamento a flusso
costante di 5,0e13 n/cm²s fino all'equilibrio, poi spegnimento istantaneo.

| Grandezza | Valore |
| --- | --- |
| Resa di I-135 e di Xe-135 | 0,0639 e 0,00237 atomi per fissione |
| Decadimento di I-135 e di Xe-135 | 2,87e-5 e 2,09e-5 1/s |
| Assorbimento dello xeno prima dello spegnimento | 1,325e-4 1/s |
| Tempi di confronto | 0, 15 min, 1, 4, 8, 9, 10, 12, 16, 24, 36, 48 h |

**Controllo preliminare già fatto, solo sulla formula di riferimento:** il picco cade a **9,46 h**, con xeno 2,66 volte quello
di equilibrio. VR0 richiede che sia fra 9 e 11 h.

## Perché servono controlli in più

1. **Stessa formula da entrambe le parti.** Il solutore integra il sistema in forma esatta, come la soluzione chiusa di VR0.
   Il confronto da solo potrebbe ripetere un errore comune. Si aggiunge un riferimento numerico indipendente, che integra
   le equazioni differenziali senza usare quella formula.
2. **Passo reale.** Il programma avanza di 10 ms: 48 ore sono 17,28 milioni di passi. A ogni passo il solutore sottrae numeri
   quasi uguali, quindi l'arrotondamento va misurato, non supposto.
3. **Velocità quasi uguali.** Quando lo xeno sparisce alla stessa velocità dello iodio, a circa il 5,9% del flusso del caso,
   il solutore cambia formula. Quel punto si attraversa davvero a bassa potenza.

## Misure

| Parte | Che cosa | Decide |
| --- | --- | --- |
| A | Caso VR0: passi da 60 s, poi 1 s attorno al picco | sì |
| B | Stesso caso con passi da 10 ms, 1 s, 1 h | sì |
| C | Da zero fino all'equilibrio e gradino di potenza dal 100% al 50% | sì |
| D | Flusso attorno al 5,9%, sotto, sopra e nel punto di cambio formula | sì |
| E | Configurazione M9.3 incorporata: tempi caratteristici confrontati con quelli reali | solo riportata |
| F | Presenza di xeno in Exact-V9 e nel candidato | solo riportata |

A, B, C e D usano due riferimenti: soluzione chiusa in alta precisione e integrazione numerica indipendente. I due devono
coincidere entro 1e-9, altrimenti lo strumento non è valido.

## Criteri di VR0, invariati

| Esito | Condizione |
| --- | --- |
| `VR3-CONCORDANT-PENDING-REVIEW` | traiettorie entro 1e-5; picco entro 60 s e 1e-5 in ampiezza; ripetizione identica |
| `VR3-BOUNDED-PENDING-REVIEW` | entro 0,1% e 300 s, con errore dimostrato dipendente dal passo |
| `VR3-MODEL-DISCREPANCY` | differenze maggiori |
| `VR3-REFERENCE-GAP` | riferimenti discordi, picco fuori da 9–11 h o fonte non sufficiente |

L'errore relativo si calcola sul valore di riferimento. In C, quando le quantità partono da zero, sul valore di equilibrio.

## Che cosa VR3 non dirà

- **I parametri del simulatore non sono fisici.** La configurazione M9.3 usa decadimenti di 0,02 e 0,01 1/s, circa 700 e 480
  volte più rapidi di quelli reali, per rendere l'effetto visibile in addestramento. VR3 valuta il solutore, non quei valori.
- **Lo xeno non è attivo in Exact-V9.** Secondo VR0 il percorso a generazione sostenuta non lo contiene. Una discrepanza limiterebbe
  quindi gli scenari sullo xeno, ma non bloccherebbe da sola P3-R1.
- **Le concentrazioni assolute e l'effetto sulla reattività** non sono valutati.

## Lavoro dopo l'approvazione

1. Programma in `eng/diagnostics/Vr3Xenon`, provato su dati noti.
2. Contratto con impronte dei file, una sola esecuzione, congelamento, rilettura e revisione.

Dopo VR3 il percorso prevede VR4, sul calore di decadimento, e VR5, la decisione complessiva. R6, l'attivazione di C4 nel
desktop, resta una decisione separata.
