# Revisione 113: P4, manovra 5→6→5 MWe

**Approvata dall'utente il 1° gennaio 2027: P4 superato**, con il limite del pozzo caldo accettato come dichiarato e non bloccante. Il programma dà `P4-PASS-PENDING-REVIEW`, nessun criterio mancato: [contratto](p4-load-manoeuvre113.md),
[evidenze](../frozen-evidence/p4-load-manoeuvre113/). Una sola esecuzione, 1.074.800 passi per processo, revisione non in linea identica.

| Criterio | Limite | **Misura** |
| --- | ---: | ---: |
| Scatti, interruttore aperto, idraulica non convergente | nessuno | **nessuno** |
| Angolo generatore-rete | < 1,571 rad | **0,365 rad** |
| Frequenza | 49,9–50,1 Hz | **49,975–50,009 Hz** |
| Pompa principale | 95–105 kg/s | **98,60–102,59** |
| Livello nel corpo cilindrico | 0,45–0,55 | **0,477–0,522** |
| Conservazione di massa ed energia | limiti di R3 | **rispettati** |
| Ultimi 1.200 s a 6 MWe: potenza, pressione, livello | 0,05 MWe; 0,05 MPa; 0,005 | **0,0008; 0,0012; 0,0002** |
| Ultimi 1.200 s a 5 MWe: potenza, pressione, livello | 0,05 MWe; 0,05 MPa; 0,005 | **0,00001; 0,0003; 0,0002** |
| Due processi | identici | **identici** |
| Ripresa 1.800 s dopo l'ultima salita | identica | **7.915 registrazioni identiche** |

La potenza resta entro 0,05 MWe da 6 dopo 117 s dall'ultimo comando, e da 5 dopo 5 s. La discesa è più facile della salita: angolo massimo 0,13 rad.

## Che cosa va dichiarato

- **Il ritorno a 5 MWe non riporta l'impianto allo stato di partenza.** È stabile, ma diverso: pressione 6,566 MPa invece di 6,416, valvola al 45,5% invece del
  29,3%, livello 0,489 invece di 0,500. È il limite già dichiarato nel [documento 112](p4-pressure-hold-design112.md).
- **A 6 MWe il margine è poco:** la valvola resta tutta aperta per 953 s durante la salita di pressione, poi si ferma al 57,4%.
- **Vapore all'aspirazione della pompa:** 3.321 secondi in tutto, al massimo 0,12% in massa. Torna anche nella discesa e nei primi 22 minuti a 5 MWe, fino
  allo 0,02%. La cavitazione non è modellata.
- **La ripresa è in memoria**, non da un file salvato.

## Controllo in più: gli stati della discesa e IF97

R5 111 ha giudicato gli stati della salita. Gli stati nuovi sono stati confrontati con IF97 senza avviare l'impianto:
[studio](../frozen-evidence/p4-visited-states113/result.txt), fuori dal contratto. Su 6.064 righe, 6.053 sono entro il 25% di R5; **11 lo superano**.

- **Dove:** solo la pressione del pozzo caldo del condensatore, fra 412 e 1.072 s dopo l'ultimo comando di discesa. C4 dà al massimo 14,3 kPa invece di 10,8: 3,5 kPa
  in più, il 32%. A fine prova la differenza è ancora circa 1 kPa.
- **Perché:** l'acqua a 47 °C è sul confine dell'ebollizione. IF97 la dà satura, C4 ancora appena compressa. In assoluto è un errore entro quello già noto
  nel raccordo del liquido, al massimo 9,7 kPa; pesa in percentuale perché la pressione è bassissima.
- **Quanto conta:** la pompa del condensato spinge con circa 185 kPa, calcolati dalla sua velocità iniziale. L'errore sposta la portata al massimo di circa lo
  0,9%, sotto l'1% ammesso in R4 per gli altri percorsi. È un calcolo: R4 non valuta questa pompa. Il regolatore del pozzo caldo la corregge.
- **Che cosa significa:** con la regola di R5 applicata alla lettera questi stati sarebbero bloccanti. L'esito di P4 non dipende da questo confronto e quello di R5 111 resta
  valido per i suoi stati, ma R6 non va deciso senza una scelta esplicita.

**Decisione approvata:** accettarlo come limite dichiarato e non bloccante. Una riparazione cambierebbe la chiusura e obbligherebbe a ripetere punto a 5 MWe, R3, R4, R5 e P4 per
un effetto inferiore all'1%. È un'eccezione alla soglia di R5 decisa dopo la misura, approvata dall'utente.
