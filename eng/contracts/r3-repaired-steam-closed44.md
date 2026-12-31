# Chiusura delle pressioni sulla linea vapore

La prova 43 si ferma dove la pendenza della pressione di control-out cambia dell'1,5%.
Scarti da 0,2 a 15 Pa fra pressione prevista e risolta spiegano in mediana il 98,5%
dell'errore sul bilancio di ingresso turbina.

## Chiusura

Per ogni candidato, anche corda, la pressione iniziale risolta coincide entro 0,01 Pa con
quella prevista in sette nodi: hotwell, feedwater-inventory, steam, header, stop-out,
control-out e turbine-inlet.

- La pressione prevista usa, per ogni direzione, le pressioni iniziali degli stessi
  campioni e con lo stesso schema della colonna dei residui. Previsione e chiusura restano
  così coerenti anche dove le pendenze dei due lati differiscono.
- Nei liquidi si corregge la sola massa relativa, al più di 5e-6.
- Nel vapore massa ed energia cambiano dello stesso fattore, al più di 5e-5: l'energia
  specifica resta invariata e l'entalpia trasportata non cambia in modo apprezzabile.
- Un candidato che non si può chiudere non si misura.

## Partenza

Il punto finale della prova 43, massimo 61.197,845, è l'unica partenza e il centro del
dominio. Il suo primo candidato accettato prosegue la discesa.

## Governor

Fascia di ricerca 28,0–29,30%, approvata prima della prova e solo diagnostica. La fascia
ufficiale resta 29,27–29,30%. Un equilibrio fuori dalla fascia ufficiale non chiude R3.

## Tutto il resto è invariato

Ampiezze, finestra di pressione da 12,5 kPa, derivate, varianti held e switched, passi
corda, surplus che non può crescere, 20 W intermedi e 2 W finali, regola del rotore, metà
del calo previsto, soglie finali, arresti e console sono quelli della prova 43.

Budget: 18 iterazioni e la chiusura, 95 batch, 12.048 ricette e 36.334 passi runtime.
Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial44 review
```
