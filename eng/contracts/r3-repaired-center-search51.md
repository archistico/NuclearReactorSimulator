# Ricerca della prova 50 con la selezione corretta

La prova 50 misura un passo valido, da 11.630,658 a 10.305,810, ma si ferma. Una condizione nata
nella prova 42 per confrontare più partenze scarta quelle senza previsione certificata
all'ampiezza 300. Qui la partenza è una sola e il risolutore non certifica quell'ampiezza.
Il contratto della prova 50 dichiarava che il primo candidato accettato continua la discesa:
il codice non lo rispettava. L'evidenza della prova 50 resta congelata com'è.

## Correzione

Una partenza senza quella previsione passa in fondo all'ordine, ma resta selezionabile.
Nessun modello, limite o criterio di accettazione cambia.

## Partenza

Il punto finale della prova 49, massimo 11.630,658, centro del dominio di raggio 2%, come nella
prova 50. La prima iterazione ripete quindi le stesse misure.

## Budget

16 iterazioni e la chiusura, 85 batch, 10.780 ricette e 32.510 passi runtime: due iterazioni in
meno, così con le 710 ricette della prova 50 il totale resta entro il budget approvato per essa.
La fascia di ricerca del governor resta 28,0–29,30%, solo diagnostica. La fascia ufficiale resta
29,27–29,30%: un equilibrio fuori da essa non chiude R3. Nessun seed, conferma di 100 passi o
qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial51 review
```
