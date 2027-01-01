# Contratto 117: prove della fase B di R6

**Approvato dall'utente il 1° gennaio 2027**, prima di scrivere i programmi e di eseguire le prove. Riguardano il candidato C4 del [documento 116](r6-phase-a116.md).

## Prima delle prove

Dopo l'approvazione si scrivono i registratori e i giudizi, si collaudano su casi inventati e si registrano le impronte di `src` e `tests`. Le prove partono solo se il collaudo riesce.
I registratori di R4 e P4 vanno adattati: dieci pressioni insieme al posto dei dieci comandi distanziati, e nessun comando separato per il reattore.

## Prove, in quest'ordine

1. **Comandi.** Le undici azioni del [piano 114](r6-activation-planning114.md) per 600 s, lo scarico completo a zero per 1.800 s e lo scatto con riarmo e nuova
   sincronizzazione per 900 s.
2. **R3**, come la [qualifica 109](r3-confirmed-candidate-qualification109.md), con le opzioni nuove dichiarate nella composizione di controllo.
3. **R4**, come la [prova 110](r4-materiality-recheck110.md), con il comando nuovo.
4. **P4**, come la [prova 113](p4-load-manoeuvre113.md), con il comando nuovo e la ripresa intermedia.
5. **R5**, come la [prova 111](r5-vr2-reentry111.md), sugli stati della nuova R4, perché la salita più rapida li cambia.

## Criteri della prova dei comandi

| Criterio | Limite |
| --- | --- |
| Errori del programma | nessuno |
| Calcolo idraulico | sempre convergente, nessun ritorno indietro |
| Conservazione di massa ed energia | limiti di R3, a ogni passo |
| Pressione allo scarico | mai più dell'1% sotto quella di saturazione dell'acqua di raffreddamento a 20 °C |
| Comandi di carico | richiesta mai oltre 6 MWe; angolo sotto 1,571 rad, quando non c'è scatto e l'interruttore è chiuso |
| Arresto della pompa | SCRAM entro 1 s; combustibile mai oltre 350 °C |
| Velocità | ogni azione, nel suo insieme, più veloce del tempo reale |
| Ripetibilità | due processi identici, esclusi i tempi di calcolo |

L'angolo non si giudica nello SCRAM e negli scatti, dove il generatore si stacca. Il livello del corpo cilindrico con la pompa ferma si riferisce, ma non decide.
I limiti di 350 °C, 1% e 1 s sono scelte didattiche fissate qui, dopo lo studio 116 e prima della prova.

## Criteri di R3, R4, P4 e R5

Restano quelli dei contratti citati, senza cambiare alcuna soglia. In R4 e P4 le durate che partivano dall'ultimo comando partono dal momento in cui il carico richiesto
raggiunge l'obiettivo. Le attese fra un comando e il successivo non servono più.

**Rischio noto:** nello studio la pompa arriva a 104,4 kg/s durante la salita e il limite di R4 è 105. Se lo supera, la prova è fallita e si riferisce; il limite non si sposta.

## Regole

Una sola esecuzione per prova, in due processi. Al primo esito negativo ci si ferma e si riferisce. La prova dei comandi dice che il programma regge, non che i valori sotto 5 MWe o dopo
uno scatto siano accurati. L'attivazione nel desktop (fase C) richiede un'approvazione separata.
