# Governor verso la fascia ufficiale, base valida per ogni elemento in serie

La prova 54 alza il governor da 28,577% a 28,680%, poi si ferma: il nuovo centro è limitato
dall'ammissione e il modello accettava solo campioni limitati da valvola di stop o espansione.
L'adattamento della base ai punti in cui le portate coincidono era approvato, ma la 54 non lo conteneva.

## Che cosa cambia

- **Portata minima.** La parte liscia vale finché limita l'elemento del centro. A essa si somma una
  pendenza misurata per quanto la minima fra stop, controllo, ammissione ed espansione scende sotto
  quell'elemento. La pendenza è della portata, non dell'elemento.
- **Governor e valvola di controllo.** Hanno lo stesso termine, con la portata minima del checkpoint
  precedente. Senza, la risposta alla valvola di controllo risultava circa dimezzata.
- **Passo.** È risolto per gli elementi limitanti dell'origine, per ogni singolo elemento e per quelli
  che la previsione stessa indica; si misura la soluzione con il massimo previsto più basso.
- **Partenza.** Il punto della prova 53: massimo 0,483, governor 28,550%. Con questo modello la sua
  base conserva 30 direzioni su 30, prima 4.

## Che cosa non cambia

Passo ai minimi quadrati, aumenti imposti, tetto approvato di 5.000, aumento minimo di 0,02 punti,
limiti fisici, arresti e raggio del dominio sono quelli della prova 54. Il limite sull'energia in
eccesso resta quello della 54, riferito alla sua partenza.

## Verifica prima della misura

Sui campioni già misurati di cinque centri la base è completa. Dal punto a 0,483 il massimo previsto
è 339 per +0,1 punti e 2.541 per +0,73. Il modello non contiene la curvatura della valvola di
controllo: i passi ampi saranno peggiori del previsto, decide la misura. Imporre la coincidenza
delle portate in serie è stato provato offline e scartato: peggiora i passi.

Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial55 review
```
