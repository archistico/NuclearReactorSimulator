# Chiusura esatta della pressione di outlet

La prova 48 si ferma perché la pressione di outlet non segue la previsione lineare. La sua
pendenza rispetto alla massa cambia di circa lo 0,8% vicino al centro e i campioni della base
cadono da entrambe le parti. Uno scarto di 1 Pa sposta di circa 2.300 unità il nodo pressure.

## Modello

Outlet si aggiunge ai sette nodi con pressione chiusa. Massa ed energia si muovono insieme,
con lo stesso fattore fino a 5e-5, così l'energia specifica resta quella del passo. La pressione
risolta coincide con la previsione lineare entro 0,01 Pa, cioè circa 23 unità sul nodo pressure.
Le temperature dei solidi si chiudono dopo, con la temperatura di outlet già corretta.

## Verifica prima della misura

Sui candidati già misurati nella prova 48, tolto lo scarto della pressione di outlet, l'errore
mediano sul circuito primario scende da 4.297 a 1.076 nel sesto centro, da 4.735 a 391 nel
settimo e da 10.348 a 867 nel punto finale. È un calcolo sulle misure esistenti: l'effetto dei
candidati corretti si vede solo misurandoli.

## Partenza

Il punto finale della prova 48, massimo 45.040,596, che è anche il centro del dominio di misura.

## Tutto il resto è invariato

Scambio stop-expansion, rientro termico, legge delle pompe, ampiezze, accettazione dei passi,
limiti, arresti e console sono quelli della prova 48. La fascia di ricerca del governor resta
28,0–29,30%, solo diagnostica. La fascia ufficiale resta 29,27–29,30%: un equilibrio fuori da
essa non chiude R3.

Budget: 18 iterazioni e la chiusura, 95 batch, 12.048 ricette e 36.334 passi runtime.
Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial49 review
```
