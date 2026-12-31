# Contratto 94: prova integrativa di P3-R1

Esegue la proposta della [revisione 93](p3r1-drift-owner-review93.md), approvata dall'utente il 31 dicembre 2026 insieme all'esito
`INCONCLUSIVE` del contratto 92. Candidato C4; `src` e `tests` non cambiano.

| Parte | Corsa | Conferma se |
| --- | --- | --- |
| 1, origine della variazione | 5 kg in più, primo minuto | i due minuti sono identici alla corsa 92 e i passi sostituiti dalla soluzione corretta spiegano la variazione di massa entro l'1% |
| 2, prova causale | 10 kg in più e 10 in meno, un'ora | a ogni minuto lo scarto è fra il 99,9% e il 100,1% di quello iniziale; portata finale spostata di almeno 4 kg/s nel verso previsto |

- **Confronto:** corsa `same` del contratto 92, senza scarto.
- **Regola ADR 0082:** riportata e non decisiva. In ogni passo la variazione di massa di `suction` è il ricircolo meno la portata applicata,
  perché il nodo non ha altri scambi di massa. La portata applicata si ricava così: il programma non la pubblica quando corregge un passo.
- **Collaudo:** il registratore è provato per un secondo a 5 MWe, senza salita di carico.
- **Arresto:** scatto, interruttore aperto o calcolo idraulico non riuscito.

Esito `CAUSE-CONFIRMED-PENDING-REVIEW` se 1 e 2 confermano, altrimenti `INCONCLUSIVE`. La revisione assegna poi l'esito finale di P3-R1.
Una sola esecuzione.
