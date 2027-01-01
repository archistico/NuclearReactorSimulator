# Revisione di R3 con il ricircolo riparato

**Esito: `PASS-R3-QUALIFICATION-PENDING-REVIEW`.** Eseguita una sola volta il 1° gennaio 2027; rilettura offline identica. Approvata
dall'utente il 1° gennaio 2027: **R3 PASS** con il ricircolo riparato; approvate anche le regole della prova R4 105.

## Punto 103: confermato

Con C4 più preciso la ricerca scende a ogni giro e finisce in 6,5 minuti: i gradini erano davvero l'ostacolo.

| Grandezza, 100 passi, tre processi identici | Misura | Limite |
| --- | ---: | ---: |
| Residuo massimo nei passi di controllo | **0,0049** | 1 |
| Residuo massimo a ogni passo | 0,0096 | riportato |
| Riscaldamento netto dei solidi | 0,0002 W | 2 W |

Il punto 71 precedente arrivava a 0,953.

## Qualifica 104

| Controllo | Risultato |
| --- | --- |
| Identità con Exact-V9, composizione, determinismo | 128 passi su 128 per ciascuno |
| Tenuta a 5 MWe | 12.000 passi, **zero violazioni** |
| Portata della pompa | 100,049988 kg/s, costante fino all'ottava cifra decimale; limite 99,9–100,1 |
| Regolatore | 29,284736%; limite 29,27–29,30 |
| Controllo negativo | il vecchio candidato è respinto in 11.979 passi |
| Due processi | evidenze identiche |
| Suite ordinaria | tutta verde |

**Ora in `src`:** il candidato C4 usa il nuovo ricircolo e il punto 103. Exact-V9 e desktop non cambiano.

**Non provato:** che la deriva a 6 MWe sia scomparsa. R3 resta a potenza costante; lo misura R4.

## Un problema da risolvere prima di ripetere R4

Il giudizio di R4 divide l'effetto dell'errore di pressione per la *variazione* di portata, con un minimo di 0,01 kg/s
([piano 63](r4-materiality-calibration63.md)). Nella prova 74 la pompa variava di quasi 100 kg/s per la deriva. Con la riparazione il modello ridotto
prevede circa 0,03 kg/s. Nella prova 74 l'errore di pressione valeva 0,5–0,8 kg/s nel canale, lo 0,26–0,45% della portata:
diviso per 0,03 darebbe un rapporto oltre 10, contro un limite di 0,1. R4 fallirebbe **proprio perché la deriva è sparita**. Va deciso adesso, prima di
misurare.

## Proposta: prova R4 105

Percorso, limiti, arresti e due processi come nella [prova 74](r4-materiality-recheck74.md); ricerca IF97 corretta del
[giudizio 76](r4-materiality-judgement76.md). Regole per ogni percorso idraulico e finestra:

| Regola | Limite | Scopo |
| --- | --- | --- |
| Rapporto originale, dove la portata varia almeno dell'1% | < 0,1 | invariata |
| Effetto sulla portata, dove varia meno dell'1% | < 1% della portata media | sostituisce solo il divisore che si annulla |
| Verso della spinta | mai invertito | invariata |
| **Stabilità, nuova:** variazione della pompa negli ultimi 1.800 s | ≤ 0,5 kg/s | la deriva deve sparire |
| **Stabilità, nuova:** portata della pompa dopo il comando | fra 95 e 105 kg/s | la deriva deve sparire |

Il rapporto originale viene comunque calcolato e riportato per tutti. Le prime tre regole contano, come oggi, se violate in almeno tre finestre su
quattro. Un solo tentativo; se non passa, ci si ferma e si riferisce.

**Da sapere:** il limite dell'1% è scelto conoscendo i valori della prova 74, che lo rispetterebbero; non conosco quelli della nuova prova.

R5 si ripete dopo, con approvazione separata.
