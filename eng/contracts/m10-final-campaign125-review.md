# Revisione 125: campagna lunga finale P5

**Approvata dall'utente: P5 superato**, con le 96 pressioni nuove del pozzo caldo e i limiti qui sotto accettati come dichiarati e non bloccanti. La campagna del [contratto 124](m10-final-campaign124.md) è stata eseguita una sola volta il 1° gennaio 2027. Il programma dà `P5-PASS-PENDING-REVIEW`: nessun
criterio mancato e nessuna soglia cambiata. Le due esecuzioni sono identiche e la [revisione non in linea](../frozen-evidence/m10-final-campaign124/) dà lo stesso risultato. Durata reale: 45 minuti.

## Esito

| Tratta | Risultato |
| --- | --- |
| A, missione | completata a 1.180 s, picco 5,962 MWe, 99,9 punti; stato invariato fino a 3.600 s |
| B, misura guasta | l'autorità scende ad `ASSISTED` e torna un passo dopo; potenza ferma a 5 MWe |
| C, protezione | SCRAM al passo richiesto e mai annullato; supervisione sospesa un passo dopo; comando manuale accettato |
| D, salvataggio | 12.001 fotogrammi identici dopo rilettura del file e dopo ripresa a metà rampa; file intero 2,00 volte la metà |
| E, 8 ore a 5 MWe | nessuna variazione visibile: 0,00000006 MPa, 0,00000001 di livello |
| F, 8 ore a 6 MWe | potenza entro 0,0001 MWe; pressione 0,0008 MPa; **livello 0,0047** |
| G, quattro manovre | tutte le soste conformi; arrivi dei cicli 2–4 entro 0,00001 MPa e **0,0032** di livello |

| Criterio comune | Limite | Caso peggiore |
| --- | ---: | ---: |
| Errori, idraulica non convergente, ritorni indietro, valori non finiti | nessuno | **nessuno** |
| Conservazione | limiti di R3 | **0,6% del limite** |
| Angolo (tranne C) | 1,571 rad | **0,377** |
| Pompa principale (tranne C) | 95–105 kg/s | **98,38–104,38** |
| Livello (tranne C) | 0,45–0,55 | **0,477–0,533** |
| Pressione allo scarico | ≥ 2.315,9 Pa | **2.339,2 Pa** |
| Rallentamento dopo la missione | 2 volte | **1,14** |
| Velocità | oltre il tempo reale | **almeno 5 volte; 18 nelle tratte lunghe** |

Il rischio della pompa non si è avverato: la prima salita resta la più impegnativa; nelle successive il massimo è 100,16 kg/s e la valvola non arriva mai tutta aperta.

## Che cosa la campagna ha fatto emergere

Pressione e potenza tornano ogni volta allo stesso valore, ma altre due grandezze no.

**1. Il livello torna molto lentamente a 0,5.** L'acqua passa dal volume di alimentazione al corpo cilindrico, circa 1,5 g al secondo; la massa totale non cambia. Il movimento rallenta e, a mano, ha un tempo
caratteristico di circa 28 ore. Spiega il livello in F, arrivato al 95% del limite: con una sosta più lunga quel criterio non sarebbe passato. Il livello si sta però riavvicinando al suo valore di regolazione.

**2. Ogni manovra lascia un po' di vapore in più fra la valvola e la turbina.** È il fenomeno già dichiarato con P4, ma ora si vede che si accumula.

| A 5 MWe, fine ciclo | 1 | 2 | 3 | 4 |
| --- | ---: | ---: | ---: | ---: |
| Pressione all'ingresso turbina (MPa) | 5,222 | 5,260 | 5,298 | 5,336 |
| Apertura della valvola | 45,5% | 46,6% | 47,7% | 49,0% |

L'aumento è di 0,038 MPa per ciclo e non rallenta. Durante le soste si ferma: dipende dal numero di manovre, non dal tempo. A 6 MWe la valvola passa da 57,3% a 62,2%. **Prolungando questi numeri a mano, dopo
circa 14 manovre complete consecutive la valvola sarebbe tutta aperta a 6 MWe** e la potenza non sarebbe più garantita. È una stima, non una prova. Una sessione nuova riparte dal punto iniziale.

Il contratto confrontava pressione del corpo cilindrico e livello, quindi questo accumulo non viola un criterio. La causa è la legge che calcola la portata della turbina: non tiene conto della
pressione all'ingresso. Anche Exact-V9 usa la stessa legge.

**3. Dopo lo SCRAM con passaggio a manuale il corpo cilindrico si svuota.** Le bolle di vapore nei canali si richiudono e l'acqua del corpo cilindrico le sostituisce: il livello va da 0,67 a zero fra 600 e
840 s. La pompa continua a girare. Nessuna protezione sorveglia il livello basso. Il contratto escludeva il livello dai criteri di questa tratta. Non c'è stato alcun errore di calcolo.

## Pozzo caldo: serve una scelta

Gli stati di E, F e G, uno al minuto, sono stati confrontati con IF97 ([risultato](../frozen-evidence/p5-visited-states124/result.txt)):

- a potenza costante (E e F) nessuno stato supera i limiti di R5;
- in G li superano **111 pressioni su 26.195 righe**, tutte del pozzo caldo nelle discese. I 15 del primo ciclo sono quelli già accettati con la revisione 123; **96 sono nuovi**;
- i casi aumentano a ogni ciclo: 15, 16, 30, 50. Il massimo passa da 32,3% a **36,3%**; in assoluto da 3,56 a **3,65 kPa**;
- con lo stesso calcolo della [revisione 113](p4-load-manoeuvre113-review.md) l'effetto sulla portata del condensato è circa lo 0,99%: ancora sotto l'1%, ma senza margine.

## Proposta

1. Approvare P5.
2. Accettare le 96 pressioni nuove come limite dichiarato e non bloccante, come le precedenti.
3. Dichiarare fra i limiti l'accumulo per manovra, **provato fino a quattro cicli consecutivi**, e lo svuotamento del corpo cilindrico dopo lo SCRAM.
4. Mettere la legge di portata della turbina fra i primi lavori dopo M10. Cambiarla ora sposterebbe il punto iniziale e obbligherebbe a rifare R3, R4, P4, R5 e P5.

Con l'approvazione si passa a P6, la chiusura di M10. Servono la matrice di verifica aggiornata, la CI verde, l'accettazione dell'interfaccia da parte dell'utente e la causa del fallimento saltuario di
`scheduled-long-gates`.
