# Contratto 92: P3-R1, causa della deriva a 6 MWe

Esegue il [piano 91](p3r1-drift-owner-planning91.md), approvato dall'utente il 31 dicembre 2026, sul candidato C4. `src` e `tests` non cambiano.
L'intervallo osservato va da 900 a 3.600 s dopo il comando di carico.

| Parte | Conferma se | Dati |
| --- | --- | --- |
| A | massa di `suction` identica in ogni stato registrato; masse dei nodi coerenti con quella dell'impianto entro 1e-6 kg | prova 74 |
| B | C4 ridà le pressioni registrate entro 1 Pa; la salita di pressione di `suction` in IF97 è entro il 5% di quella di C4 | prova 74 |
| C | la pressione di `suction` spiega almeno il 90% dell'aumento di portata; la spinta della pompa al massimo il 10% | prova 74 |
| D | i 61 minuti sono identici alla prova 74; energia di `suction` ricostruita entro l'1% | corsa `same` |
| E | con 5 kg in più o in meno in `suction` lo scarto resta entro 1e-6 kg a ogni minuto; portata finale più alta di almeno 2 kg/s con più acqua, più bassa di almeno 2 con meno | corse `more` e `less` |

- **Ampiezza:** 5 kg sono lo 0,07% della massa del nodo. L'energia per chilogrammo resta uguale; la massa totale dell'impianto cambia di 5 kg.
- **Arresto:** se A, B o C non conferma, l'impianto non parte. Una corsa si ferma per scatto, interruttore aperto o calcolo idraulico non riuscito.
- **Collaudo già ammesso:** prima del contratto il registratore viene provato per un secondo a 5 MWe, senza salita di carico.

## Regole scritte da controllare

1. **ADR 0082:** il liquido che torna a `suction` è uguale alla portata della pompa. Controllo: differenza entro 1e-9 kg/s a ogni passo.
2. **ADR 0029:** la separazione nel corpo cilindrico sposta massa senza crearla. Controllo: residuo entro 1e-9 kg/s.

Il piano generale M3.5 dice che la circolazione è guidata dalla pressione. Non è fra le regole decisive: ADR 0082, successiva e specifica, ha
scelto per questo tratto un flusso imposto. Nessun documento vieta che il liquido salga di pressione da solo.

## Esiti

| Esito | Condizione |
| --- | --- |
| `COHERENT-SLOW-REDISTRIBUTION` | A–E confermano e le due regole sono rispettate |
| `CANONICAL-CONTRACT-CONTRADICTION` | A–E confermano e una regola è violata |
| `INCONCLUSIVE` | una parte non conferma o una corsa non termina |

Il primo esito non significa che il comportamento sia fisicamente corretto. Significa che il programma fa ciò che i suoi documenti
prescrivono, e che la scelta se cambiarli spetta a P3-R2. Una sola esecuzione.

**Nota sulla preparazione.** Due avvii si sono fermati per difetti dello strumento, senza produrre un esito e senza avviare corse:

1. il programma cercava la traccia 74 con un nome di file errato;
2. non attivava la ricerca IF97 fino al confine di saturazione, approvata con il giudizio 76. Senza di essa lo stato a 900 s resta
   irrisolto e B non è calcolabile.

Corretti solo questi due punti e aggiunte prove dello strumento; criteri, ampiezze ed esiti invariati; contratto fissato di nuovo.
