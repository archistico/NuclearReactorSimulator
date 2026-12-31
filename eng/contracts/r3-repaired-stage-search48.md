# Effetto dello scambio nei soli bilanci che ne dipendono

La prova 47 si ferma con previsioni sbagliate anche per passi piccoli. Il modello dello scambio
fra valvola di stop ed espansione, introdotto nella prova 45, stimava una pendenza per tutti i
residui, compresi steam e drum che non dipendono dalla portata dello stadio.

## Modello

| Bilanci | Dipendono dallo scambio |
|---|---|
| Ingresso turbina, scarico, hotwell, coppia del rotore | dello stesso checkpoint |
| Stop-out e control-out | del checkpoint precedente, attraverso coppia, velocità e regolatore |
| Tutti gli altri | mai: valgono le derivate semplici |

Le pendenze restano misurate dai campioni di ogni base. Non c'è alcun coefficiente scelto.

## Verifica prima della misura

Il confronto usa i candidati già misurati nelle prove 45–47, senza nuove ricette. La prima ipotesi,
limitata a ingresso turbina, scarico e coppia, era incompleta: nel primo centro della prova 47
l'errore mediano saliva da 237 a 12.449, su control-out. Da lì viene la seconda riga della tabella.

Errore mediano sulla riga peggiore, passi con ampiezza fino a 3:

| Centro | Modello della prova 47 | Modello di questa prova |
|---|---:|---:|
| Prova 46, primo | 361 | 129 |
| Prova 47, primo | 237 | 125 |
| Prova 46, finale | 1.397 | 27 |
| Prova 47, finale | 1.675 | 94 |

Nel punto finale della prova 47 l'errore mediano sul massimo scende da 1.617 a 58. Per le ampiezze
maggiori scende da 2.771 a 1.521 e lì prevalgono altre non linearità. I centri usati per scegliere
i bilanci sono gli stessi della verifica: la conferma indipendente viene dalle misure di questa prova.

## Partenza

Il punto finale della prova 47, massimo 54.614,663, che è anche il centro del dominio di misura.

## Tutto il resto è invariato

Rientro termico, legge delle pompe, ampiezze, chiusura delle pressioni, accettazione dei passi,
limiti, arresti e console sono quelli della prova 47. La fascia di ricerca del governor resta
28,0–29,30%, solo diagnostica. La fascia ufficiale resta 29,27–29,30%: un equilibrio fuori da
essa non chiude R3.

Budget: 18 iterazioni e la chiusura, 95 batch, 12.048 ricette e 36.334 passi runtime.
Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial48 review
```
