# R6, documento 116: pompa e comando di carico riparati

Esegue le proposte A2 e A3 del [documento 115](r6-phase-a115.md), approvate dall'utente il 1° gennaio 2027. Cambia solo il candidato C4
([ADR 0219](../../docs/adr/0219-pump-stop-and-common-load-ramp-in-the-c4-candidate.md)). Sono studi di progetto, non qualifiche.

## Conclusione

**Tutte le undici azioni arrivano alla fine dei 420 s senza errori**, compreso l'arresto della pompa. Si può passare alla fase B: [contratto 117](r6-phase-b117.md).

## Risultati

| Prova | Esito |
| --- | --- |
| [Comandi ravvicinati fino a 10 MWe](../frozen-evidence/r6-phase-a116/actions.txt) | L'obiettivo si ferma a 6 MWe. Angolo massimo 0,38 rad, sincronismo mai perso. |
| [Arresto della pompa](../frozen-evidence/r6-phase-a116/pump-long.txt), 900 s | SCRAM automatico; circa 1,2 ms per passo dopo 10 s invece di circa 200. Combustibile mai oltre 306 °C nei valori registrati. |
| [Scarico da 5 MWe a zero](../frozen-evidence/r6-phase-a116/unload.txt), 1.800 s | Nessun errore e sincronismo mantenuto durante la discesa. |
| [Scatto, riarmo, nuova sincronizzazione, +1 MWe](../frozen-evidence/r6-phase-a116/resync.txt), 900 s | Nessun errore. Angolo massimo 1,16 rad alla chiusura dell'interruttore, poi il carico raggiunge 1 MWe. |
| [Rampa di confronto 5→6→5](../frozen-evidence/r6-phase-a116/identity-ramp.txt) | Stati identici a ogni passo a quelli ottenuti prima delle due modifiche. |

## Comportamenti da conoscere

- **Con la pompa ferma il corpo cilindrico si riempie del tutto** (livello 1,000 nello studio di 420 s). Non ferma il programma, ma i valori non sono qualificati.
- **A carico zero anche il reattore scende quasi a zero.** Circa cinque minuti dopo, il generatore assorbe potenza dalla rete e la sua protezione lo stacca. È coerente con il comando unico.
- **Dopo una nuova sincronizzazione a carico basso** la prima pressione fa scendere il reattore, in circa cinque minuti, alla potenza che corrisponde al carico.
- **Premere il carico passa il reattore in automatico**, tranne in modalità manuale, dove resta all'operatore.
- **Margine della pompa:** nella salita a 0,2 MWe al minuto la portata arriva a 104,4 kg/s ([documento 115](r6-phase-a115.md)). Il limite di R4 è 105. Con il ritmo di P4 era 102,6.

## Controlli

Compilazione senza avvisi. Suite ordinaria: 1.459 superati, 0 falliti, 178 espliciti non eseguiti.
