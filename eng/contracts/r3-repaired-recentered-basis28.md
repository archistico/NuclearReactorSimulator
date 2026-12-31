# Base locale attorno al punto della prova 27

La prova 27 ha una proposta interamente conforme, ma il passo è fermato dalle
ampiezze campionate attorno al punto 19. Questa osservazione sposta il centro sul
punto misurato `proposal/1/repeat/1` della prova 27 e rimisura le trenta direzioni.
Baseline storica e centro devono coincidere integralmente con i record precedenti.

## Dominio e budget

Si riprendono vettori e ampiezze delle direzioni della prova 21, non le derivate.
Ogni direzione è misurata nei due segni a 0,03, 0,1, 0,3, 1, 3 e 10 volte
l'ampiezza precedente: **724 ricette** ripetute due volte, un batch, al massimo
**2.174 passi runtime**. Nessuna richiesta è adattiva.

La console `R3RecenteredObservation` esegue la stessa fisica e scrive gli stessi
record della precedente. Cambiano solo il controllo del dominio e il limite di
ricette: centro e raggio sono dichiarati nel contratto. Il raggio è 0,001, quanto
richiede la massima ampiezza misurata; la console rifiuta raggi maggiori e centri
con frazioni oltre 0,05. È un dominio diagnostico, non quello di una ricerca.

## Campioni e colonne

Un campione è disponibile se conserva salute, inviluppo, fasi, regimi, expansion
limitante a ogni checkpoint e il ramo del risolutore di tutti i nodi iniziali del
centro. I campioni che cambiano ramo sono elencati prima della misura.

- La colonna usa la maggiore coppia adiacente di ampiezze centrali concorde entro
  il 10% su 81 righe pesate, 15 capacità e 12 valori operativi. Se manca, si
  confrontano le secanti unilaterali, prima dal lato positivo.
- L'ampiezza ammessa è stabilita per ciascun segno: ultimo campione contiguo la cui
  secante concorda con la colonna entro il 10%. Una direzione può quindi avere
  limiti diversi nei due versi.

Per un vettore di capacità nullo il denominatore minimo è 1e-12; per i valori
operativi, normalizzati sull'intervallo, è 1.

## Valutazione offline

Lo stesso obiettivo e gli stessi vincoli della prova 25 sono risolti con le nuove
colonne. Moltiplicando le ampiezze fino a 1.000 volte, con e senza i vincoli termici
e operativi, si distingue il limite delle ampiezze da quello dei vincoli. Sono
programmi lineari estrapolati: orientano la prova successiva, non prevedono
l'impianto e non eseguono passi. Il margine delle capacità resta in ogni caso.

Il rango è diagnostico. La composizione delle direzioni non è verificata qui.
Nessun seed, conferma di 100 passi o qualifica R3 è oggetto del protocollo.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial28 review
```
