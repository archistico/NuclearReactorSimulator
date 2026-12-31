# Scambio fra valvola di stop ed expansion

La prova 44 si ferma dove valvola di stop ed expansion hanno quasi la stessa portata. La
regola della base scarta i campioni in cui cambia l'elemento limitante, e quattro
direzioni su 30 restano senza derivata.

## Modello

La portata dello stadio è la minore fra le due. A ogni checkpoint il residuo è una parte
regolare più una pendenza misurata per min(0, portata stop − portata expansion).

- La pendenza si stima dai campioni di base, che stanno sui due lati, in due passaggi
  successivi con le derivate regolari.
- I campioni con lo scambio si usano come gli altri. Dove nessun campione scambia, resta il
  lato del centro.
- Altri elementi limitanti nella base, guardie e percorsi del resolver restano esclusi come prima.
- Il passo si calcola per ogni combinazione dei due elementi nei tre checkpoint, al più
  otto. Per ogni ampiezza si misurano le due con la previsione migliore.

## Accettazione dei passi intermedi

Si accetta il candidato con il massimo misurato più basso, se scende di almeno lo 0,5%
rispetto al centro. Sostituisce la regola della metà del calo previsto. L'utente ha
approvato il cambiamento prima della prova. Il calo previsto non decide più nulla.

Guardie, stato esatto, limiti di pressione, percorsi persistenti, 20 W termici e surplus
che non può crescere restano obbligatori. Le soglie del punto finale non cambiano.

## Partenza e governor

Il punto finale della prova 44, massimo 59.819,938, è l'unica partenza e il centro del
dominio. La fascia di ricerca del governor resta 28,0–29,30%, solo diagnostica. La fascia
ufficiale resta 29,27–29,30%: un equilibrio fuori da essa non chiude R3.

## Tutto il resto è invariato

Ampiezze, chiusura delle pressioni su sette nodi, finestra di pressione, passi corda,
regola del rotore, 2 W finali, arresti e console sono quelli della prova 44.

Budget: 18 iterazioni e la chiusura, 95 batch, 12.048 ricette e 36.334 passi runtime.
Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial45 review
```
