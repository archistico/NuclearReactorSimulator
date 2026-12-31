# Rientro nel limite termico

La prova 46 misura un candidato con massimo 54.301, ma con 32 W termici contro il limite
di 20 W. I passi correttivi non potevano rimediare: da un punto oltre il limite il modello
vietava solo di peggiorare.

## Modello

Ogni passo certificato, compresi i passi corda, deve finire entro lo scarto termico lineare
di 15 W, anche se il punto da cui parte lo supera. Senza una soluzione nell'ampiezza data il
passo si scarta. Il limite misurato resta 20 W per i passi intermedi e 2 W per il finale.

## Partenza

Il punto accettato dalla prima iterazione della prova 46, massimo 59.689,657. Da qui è stato
misurato il candidato a 54.301. Il punto finale della prova 46, 58.774,934, non è la partenza
perché ha hotwell e feedwater-inventory al limite inferiore di pressione; resta il centro del
dominio di misura.

Un risultato della prova sotto 58.774,934 migliora il massimo più basso; uno sopra no.

## Tutto il resto è invariato

Legge delle pompe, ampiezze, scambio stop-expansion, chiusura delle pressioni, accettazione
dei passi, limiti, arresti e console sono quelli della prova 46. La fascia di ricerca del
governor resta 28,0–29,30%, solo diagnostica. La fascia ufficiale resta 29,27–29,30%: un
equilibrio fuori da essa non chiude R3.

Budget: 18 iterazioni e la chiusura, 95 batch, 12.048 ricette e 36.334 passi runtime.
Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial47 review
```
