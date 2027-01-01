# R6, documento 114: piano di attivazione del candidato C4

**Proposta da approvare.** L'utente ha approvato il 1° gennaio 2027 la [revisione 113](p4-load-manoeuvre113-review.md) di P4, l'errore di pressione nel pozzo caldo come
limite dichiarato e la preparazione di questo piano. Qui non si attiva nulla e `src` non cambia.

## Conclusione

**Il candidato non è ancora pronto per il desktop.** P4 ha qualificato una manovra ordinata. Nel desktop si possono premere anche gli altri comandi, e con
alcuni il candidato si ferma con un errore. Prima servono tre riparazioni, poi l'attivazione.

## Che cosa succede con i comandi del desktop

Studio di progetto, 420 s simulati al massimo, non una qualifica: [risultati](../frozen-evidence/r6-operator-actions114/result.txt),
[dettaglio](../frozen-evidence/r6-operator-actions114/trace.txt). Le prove «interrotte» hanno raggiunto il limite di tempo del programma.

| Azione | Candidato C4 | Exact-V9 |
| --- | --- | --- |
| Scatto della turbina | **errore dopo 16 s dal comando** | prosegue |
| Scatto del generatore o interruttore aperto | **errore dopo 31 s** | prosegue |
| Carico a zero | **errore a 59 s** | sincronismo perso, scatto del generatore a 165 s |
| Carico fino a 10 MWe | sincronismo perso, scatto a 27 s, **errore a 89 s** | scatto a 1 s |
| Arresto della pompa principale | **circa 20 s di calcolo per ogni secondo simulato** | circa 2 secondi simulati per ogni secondo di calcolo |
| SCRAM | prosegue fino alla fine | prosegue |
| +1 MWe in dieci comandi al secondo, reattore già a 6 | **sincronismo perso**, poi ripreso | non provato: il suo comando vale 5 MWe |
| +1 MWe, un comando ogni 30 s, reattore fermo a 5 | 5,59 MWe; pressione scesa a 5,66 MPa, angolo 0,97 rad | come sopra |

## Cause

1. **Condensatore (individuata).** La condensazione si calcola dalla temperatura del vapore, non da quella di saturazione. Quando il vapore allo scarico diventa
   surriscaldato continua a condensare anche sotto la pressione minima possibile con acqua a 20 °C, circa 2,3 kPa. C4 esce dalla sua tabella vicino a
   1 kPa e si ferma. Exact-V9 ha lo stesso difetto e non si ferma: scende a **41 Pa**, un valore non fisico.
2. **Arresto della pompa principale (da diagnosticare).** In C4 la portata crolla e si inverte in due secondi; il calcolo idraulico diventa lentissimo. In Exact-V9
   resta a 75–85 kg/s senza pompa, che non è un riferimento credibile.
3. **Comando di carico senza limiti.** Da 5 a 6 MWe la manovra è sicura solo se il reattore sale prima e i comandi sono distanziati. L'interfaccia non
   impedisce comandi ravvicinati né richieste fino a 10 MWe, e **non offre un comando per la potenza del reattore**: `HOLD CURRENT OPERATING POINT` conserva quella attuale.

## Fase A: riparazioni, solo nel candidato

- **A1, condensatore.** Modalità opzionale che usa la temperatura di saturazione alla pressione del vapore. Per una miscela satura le due temperature
  coincidono. In R4 e P4 gli stati registrati ogni minuto allo scarico sono sempre saturi, quindi le traiettorie già qualificate dovrebbero restare identiche: si verifica.
- **A2, arresto della pompa.** Prima la diagnosi, poi una proposta separata se serve cambiare il modello. Nessuna correzione è decisa ora.
- **A3, comandi.** Due scelte da confermare con uno studio:
  - carico richiesto al massimo 6 MWe nella composizione C4;
  - il pulsante sposta un obiettivo a passi di 0,1 MWe; reattore e turbina lo raggiungono insieme con il ritmo di P4. È l'opzione consigliata: l'utente fa una
    cosa sola e non può perdere il sincronismo premendo in fretta. L'alternativa è un comando separato per il reattore, più semplice ma lascia l'errore possibile.

## Fase B: prove

1. **Prova dei comandi**, con contratto proprio: le azioni della tabella, più riarmo e nuova sincronizzazione, per 600 s. Criteri proposti: nessun errore; conservazione nei limiti di R3; pressione allo
   scarico mai sotto quella di saturazione dell'acqua di raffreddamento; calcolo sempre più veloce del tempo reale; due processi identici.
2. **R3, R4 e P4 rieseguiti.** Se gli stati sono identici ai precedenti, R5 resta valido. Se non lo sono, si ripete anche R5 e ci si ferma per decidere. Con A3 P4 usa il
   nuovo comando, quindi i suoi stati possono cambiare legittimamente.

Lo scarico sotto 5 MWe non è mai stato qualificato: la prova dei comandi dice che il programma regge, non che i valori siano accurati.

## Fase C: attivazione, con approvazione separata

| Parte | Modifica |
| --- | --- |
| Identità | Condizione iniziale `integrated-operations-desktop-stable` versione 10, che costruisce il candidato; nuova voce della politica di produzione e nuovo scenario. |
| Vecchie sessioni | Le versioni da 2 a 9 e le missioni 5→10→5 `@1`, `@2`, `@3` restano leggibili e immutate. Exact-V9 resta selezionabile; il ripiego di emergenza resta la versione 2. |
| Missione | Nuova `bounded-demand-following-5-6-5@1`. Serve una condizione che richieda davvero i 6 MWe, perché quella attuale accetta 4,5–5,5. Tempi da riscrivere: il profilo attuale sale dopo 5 s e la finestra va da 40 a 80 s, P4 impiega circa 10 minuti per ogni verso. |
| Interfaccia | Testo dell'incremento letto dalla composizione attiva, non dal valore comune di 5 MWe; comando di A3; limite di 6 MWe visibile. |
| Manuale | Punto iniziale, comandi, figura 20, missione, limiti: circa 15 passi. `OPERATIONAL_CHALLENGE_PACKS.md` e i limiti noti. |
| Controlli | Nuovo audit della produzione in `ci-current-evidence`; quello di Exact-V9 diventa storico. Prova di salvataggio e rilettura di una sessione nuova e di una vecchia. |

**Ritorno indietro:** una sola riga, la politica predefinita, riporta a Exact-V9.

## Dopo R6

P5, la campagna lunga finale, sulla versione attivata; P6, chiusura di M10; poi M11. Se P5 fallisce si torna a Exact-V9 con la stessa riga.

## Che cosa si chiede ora

Solo la fase A: A1 con il suo test, la diagnosi A2 e lo studio A3, lavorando su una copia archiviata di `src` e `tests`. La fase B parte dopo il suo contratto; la fase C dopo l'esito di B.
