# Ricerca con cambi di ramo e governor allargato

La prova 40 esaurisce la discesa locale: con rami del resolver e governor entrambi
vincolati un passo ideale riduce il massimo dello 0,3%. Rami e governor si aprono qui
insieme, per la sola ricerca diagnostica. La modifica è stata approvata prima della prova.

## Derivate da un solo lato

L'errore sul bilancio di hotwell nasce dal metodo di misura. Se il campione lontano cade
oltre un cambio di pendenza, la prova 40 usa la secante di un solo lato, sbagliata dello
0,1%; termini di 4 milioni che si compensano la trasformano in migliaia. Ora la colonna
si estrapola ad ampiezza nulla dai due campioni dello stesso lato. Sulle misure congelate
della prova 40 l'errore del passo più piccolo scende da 1.128–3.778 a 42–138.

## Rami del resolver

Un passo può portare un nodo su un altro ramo. In ogni candidato ciascun nodo conserva
poi il ramo dello stato iniziale nei tre checkpoint. I campioni della base restano sui
rami del centro e la base si rimisura dopo ogni passo.

## Elemento limitante

La variante **held** conserva gli elementi limitanti del centro. La variante **switched**
rende limitante il secondo e usa la derivata corretta, stimata dai campioni della base
che cambiano elemento. Sostituisce la variante free della prova 40, non valida.

## Passo corda

Dai dieci migliori candidati misurati riparte lo stesso programma lineare certificato,
con la base del centro e ampiezze 1 e 10, per due turni. Sostituisce la correzione
termica e recupera la curvatura e i salti fra rami.

## Governor

Fascia di ricerca 28,0–29,30%. Quella ufficiale resta 29,27–29,30% e ogni candidato
registra se vi rientra. Un equilibrio fuori dalla fascia ufficiale non chiude R3.

## Tutto il resto è invariato

Pressioni di hotwell e feedwater-inventory, surplus che non può crescere, 20 W intermedi
e 2 W finali, regola del rotore, metà del calo previsto, soglie finali, arresti e console
sono quelli della prova 40. Ampiezze 1, 3, 10, 30, 100 e 300. Partenza e centro del
dominio sono il suo punto finale.

Budget: 18 iterazioni più la chiusura, 95 batch, 12.048 ricette e 36.334 passi runtime.
Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Nota sulla prova 40

Il suo contratto non elenca `OpenSearchModel.cs`, da cui usa l'indice delle righe di
energia. Il file resta fissato dal contratto della prova 39 e non è cambiato.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial41 review
```
