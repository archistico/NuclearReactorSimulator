# Passi accoppiati di ampiezza crescente

La prova 29 riduce il massimo dei 75 residui originali a 5.950.374, ma ogni passo
è limitato dalle ampiezze misurate per singola direzione. Le portate ricostruite
indicano squilibri che si correggono muovendo più grandezze insieme. Questa prova
misura fin dove un passo accoppiato resta predittivo.

## Passi

Il centro è il punto misurato `proposal/1/repeat/1` della prova 29. Le colonne sono
quelle della prova 28, misurate attorno al centro precedente e qui estrapolate.

Un unico problema ai minimi quadrati contiene i 75 residui, la distanza
dell'inviluppo dal centro degli intervalli e le sei potenze termiche. Lo
smorzamento penalizza ogni coefficiente in multipli dell'ampiezza misurata:
0,3, 0,1, 0,03, 0,01, 0,003 e 0,001, dal passo più prudente al più ampio.

Due famiglie separano l'effetto del ramo di suction:

- `free`: tutte le trenta direzioni;
- `suction-held`: senza le due direzioni di suction.

Ogni passo è misurato all'1%, 3%, 10%, 30% e 100%. Con baseline storica e centro,
tutto ripetuto due volte, sono **124 ricette**, un batch, al massimo **374 passi
runtime**. Nessuna richiesta è adattiva.

## Dominio

La console `R3CoupledObservation` esegue la stessa fisica e scrive gli stessi
record delle precedenti. Il raggio è 0,02 per le frazioni fluide e 0,5 per i sei
comandi iniziali, quanto richiedono i passi calcolati, con margine. È un dominio
diagnostico e non autorizza una ricerca.

## Giudizio

Le soglie sono quelle delle prove 25, 27 e 29. I punti che cambiano ramo in uno dei
dodici nodi iniziali sono dichiarati prima della misura; vengono misurati per
mappare il comportamento, ma non sono mai conformi o ammissibili. Molti punti
ampi possono fallire: anche questo è il risultato cercato e viene conservato.

Il migliore punto ammissibile non aggiorna una ricerca, non installa un seed e non
qualifica R3.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial30 review
```
