# Ricerca con surplus globale di energia

La prova 37 arriva a 69.628, ma il circuito accumula circa 205 kW netti e il surplus è
cresciuto mentre il massimo calava. Inoltre feedwater-inventory è a circa 3 miliardesimi
da un gradino di circa 800 Pa del risolutore e cambia ramo al terzo checkpoint.

## Partenza

Si modificano solo energia e massa di feedwater-inventory, a pressione invariata, con
cinque scarti relativi di energia: −3e-5, −2e-5 e −1e-5 sul ramo attuale, +1e-5 e +3e-5
sull'altro ramo. Le coordinate esatte sono nel contratto. Il primo batch li misura con
la baseline e con il punto finale della prova 37, che devono riprodurre i record noti.
Si parte dal massimo più basso fra quelli conformi a guardie, 20 W termici, inviluppo,
pressioni e rami. Può essere più alto del riferimento.

## Surplus

Il surplus è la somma dei residui di energia dei dodici nodi. Con le potenze dei due
corpi solidi coincide con il bilancio globale del runtime.

- **Nel calcolo del passo** è un settantaseiesimo residuo, scalato in modo che il suo
  valore al centro equivalga al massimo dei residui: i due scendono insieme.
- **Nel giudizio** il maggiore surplus assoluto fra i tre checkpoint non può superare
  quello del centro di oltre 1 W. Vale per i passi intermedi e per il punto finale.

## Altri cambi

Un passo può percorrere al massimo il 50% della distanza da un confine di ramo, non più
il 90%, perché la deriva fra checkpoint non lo attraversi. È un limite più severo.

Restano invariati chiusura termica, 20 W intermedi e 2 W finali, correzione termica,
pressioni di hotwell e feedwater-inventory, inviluppo, margini delle capacità, base,
regola del rotore, soglie finali, arresti e console. Il dominio è fisso attorno al
punto finale della prova 37.

Budget: un batch di partenza, 18 iterazioni più la chiusura, 96 batch, 13.086 ricette e
39.450 passi runtime.

## Limiti noti prima della misura

Le stime offline sui dati della prova 37 prevedono che, vicino al riferimento, ridurre
il surplus di decine di kW faccia salire il massimo e che la riduzione comune sia
piccola. L'effetto della nuova partenza non è stimabile offline. Nessun seed, conferma
di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial38 review
```
