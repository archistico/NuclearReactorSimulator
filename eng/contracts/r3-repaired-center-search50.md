# Dominio centrato sul punto della prova 49

La prova 49 arriva al bordo del dominio di misura, 2% intorno al suo punto di partenza, sulla
coordinata di hotwell. I passi grandi escono dal dominio e non vengono misurati: nelle ultime due
iterazioni restano 9 e 8 candidati invece di circa 55.

## Partenza

Il punto finale della prova 49, massimo 11.630,658, che diventa anche il centro del dominio.
Il raggio resta 2%. Il risultato riporta anche lo spostamento totale rispetto al punto storico,
perché centrare di nuovo il dominio non lo limita.

## Tutto il resto è invariato

Modello, pressioni chiuse, scambio stop-expansion, rientro termico, legge delle pompe, ampiezze,
accettazione dei passi, limiti, arresti e console sono quelli della prova 49. La fascia di ricerca
del governor resta 28,0–29,30%, solo diagnostica. La fascia ufficiale resta 29,27–29,30%: un
equilibrio fuori da essa non chiude R3. A ogni iterazione si registra la previsione certificata
nella fascia ufficiale, senza usarla per scegliere i passi.

Budget: 18 iterazioni e la chiusura, 95 batch, 12.048 ricette e 36.334 passi runtime.
Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial50 review
```
