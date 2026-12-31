# Ricerca diagnostica con margini e governor aperti

La prova 38 si ferma a 66.445 con un surplus di 157,6 kW. Due limiti della ricerca
frenano la discesa stimata. Entrambe le modifiche sono state approvate prima della
prova e valgono **solo per questa ricerca diagnostica**.

## Margini delle portate in serie

La differenza fra le portate di stop, control, admission ed expansion coincide con il
residuo di massa dei nodi che le separano. A residuo zero le quattro portate sono
uguali. La regola precedente, conservare almeno metà del margine a ogni passo, è
quindi incompatibile con la radice.

Un passo può ora usare fino al 90% di ciascun margine misurato. Per i passi intermedi e
per il punto finale expansion deve restare l'elemento limitante in tutti i checkpoint.

## Fascia del governor

| Uso | Fascia |
| --- | --- |
| Ricerca di questa prova | **28,0–29,30%** |
| Ufficiale, usata da test e qualificazione | 29,27–29,30%, invariata |

Le guardie ammettono un governor fuori dalla fascia ufficiale solo entro quella di
ricerca. Salute del runtime, scatti e interruttore restano obbligatori. Ogni candidato
registra se rispetta la fascia ufficiale. Le altre grandezze dell'inviluppo, la
distanza di sicurezza dai bordi e l'unità dell'errore di previsione non cambiano.

## Tutto il resto è invariato

Surplus nel passo e suo divieto di crescita, chiusura termica, 20 W intermedi e 2 W
finali, pressioni di hotwell e feedwater-inventory, rami nei checkpoint, 50% della
distanza dai rami, base, regola del rotore, soglie di previsione finali, arresti e
console sono quelli della prova 38. Partenza e centro del dominio sono il suo punto
finale.

Budget: 18 iterazioni più la chiusura, 95 batch, 13.074 ricette e 39.412 passi runtime.

## Lettura dell'esito

Un punto con governor sotto 29,27% **non è qualificabile per R3** con i criteri attuali:
richiederebbe una decisione separata sulla fascia per C4. Se la ricerca si ferma
comunque, il governor non era l'ostacolo principale. Nessun seed, conferma di 100 passi
o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial39 review
```
