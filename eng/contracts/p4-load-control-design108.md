# P4, documento 108: il comando di carico non governa la turbina

**Proposta da approvare.** L'utente ha scelto la strada A del [documento 107](p4-power-range-planning107.md): campo dichiarato fino a 6 MWe. La misura fino a
7,5 MWe non è stata eseguita, quindi il limite di circa 6,3 MWe resta un calcolo. Preparando il comando di carico più fine è emerso un difetto che va
risolto prima di P4. Studio di progetto sul candidato, senza toccare `src`: [risultati](../frozen-evidence/p4-load-step108/result.txt).

## Il difetto

| Comando | Attesa | Valvola della turbina | Potenza ottenuta | Sincronismo |
| --- | ---: | ---: | ---: | --- |
| +0,25 MWe, richiesta 5,25 | 1.800 s | da 29,28 a **29,37%** | **5,13** | mantenuto |
| altri +0,25, richiesta 5,50 | 900 s | 29,52% | **5,14** | mantenuto, angolo 0,8–1,0 rad |
| +0,1 ogni 60 s, richiesta 6 | 600 s in tutto | 46% | 5,64 | **perso**: 14 inversioni dell'angolo |
| +0,5 ogni 300 s, richiesta 6 | 600 s in tutto | 54% | 5,81 | **perso**: 20 inversioni |
| +1 MWe, come nella prova R4 | 600 s | 57% | 5,82 | **perso**: 23 inversioni, 49,45 Hz |

**Causa, letta nel codice.** Con il generatore in parallelo il regolatore sposta il riferimento di velocità di soli 1,5 giri/min per 10 MWe, cioè apre la
valvola dello 0,15% per ogni MWe. La parte che accumula l'errore insegue la velocità di sincronismo, che la rete già impone: a frequenza giusta
resta ferma. Nessuna parte confronta la potenza richiesta con quella prodotta. La valvola si apre davvero solo mentre la frequenza è bassa, cioè quando
il generatore è già uscito di sincronismo.

**Conseguenze:**

- rimpicciolire il comando da solo non basta: sotto circa 0,5 MWe di differenza la potenza non arriva, sopra si perde il sincronismo;
- anche la discesa è incompleta: dopo la salita da 1 MWe la valvola resta al 54% a 5 MWe, invece del 29%;
- Exact-V9 usa lo stesso regolatore e mostra lo stesso effetto nel collaudo 63: sincronismo perso fino a 72 s, 49,41 Hz, valvola al 59%. Può spiegare anche
  gli scatti storici a 10 MWe.

## Correzione a quanto riferito su R4

Nelle prove 74 e 105 la salita da 1 MWe ha fatto **perdere e poi riprendere il sincronismo** nei primi 76 secondi, fino a 49,46 Hz, senza scatto delle
protezioni. La [revisione 105](r4-materiality-recheck105-review.md) non lo dichiarava: è una mia omissione. Gli esiti R4 restano validi per ciò che misurano, cioè
errore di pressione e deriva della pompa: nessuna regola riguardava l'angolo. Ma quella salita non dimostra una manovra corretta.

## Riparazione proposta, solo per il candidato C4

Nuova modalità opzionale del regolatore: con il generatore in parallelo la parte che accumula insegue la **differenza fra potenza richiesta e potenza
elettrica prodotta**. Fuori parallelo resta il controllo di velocità attuale. Exact-V9 e le vecchie sessioni non cambiano.

1. **Progetto:** scegliere il guadagno con lo studio su questo programma, prima di fissare i limiti. Il punto a 5 MWe dovrebbe restare lo stesso, perché lì
   richiesta e produzione coincidono; lo verifica R3.
2. **Comando di carico:** incremento più piccolo di 1 MWe, scelto nello stesso studio e legato alla sola composizione C4. Cambiare il valore comune
   altererebbe la rilettura delle vecchie sessioni, che registrano il comando e non i MWe.
3. **Prove:** R3 e R4 da ripetere, poi P4 sulla manovra 5→6→5. R5 riguarda solo l'acqua: si ripetono gli stati visitati.
4. **Criteri di P4**, da confermare nel suo contratto prima di eseguirla:
   - sincronismo mai perso, angolo sempre sotto 1,57 rad, frequenza fra 49,9 e 50,1 Hz;
   - 6 MWe e poi di nuovo 5 MWe, entro 0,05 MWe per gli ultimi 600 s;
   - valvola che torna vicino al valore iniziale;
   - pompa fra 95 e 105 kg/s, nessuno scatto, limiti di conservazione di R3;
   - due processi identici e ripresa identica da uno stato intermedio.
5. **Missione e manuale:** nuova missione 5→6→5 per la composizione C4. La missione 5→10→5 resta come identità storica. Si attivano con R6.

Il guadagno è una scelta di modello educativo, non il dato di un regolatore reale.
