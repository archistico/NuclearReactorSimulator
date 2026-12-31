# Confronto fra punti di partenza

Trial 42 confronta cinque partenze già congelate e prosegue da quella scelta con una
regola fissata prima delle misure. Il residuo iniziale può superare quello della prova 41.

## Partenze

| Origine | Massimo | Hotwell |
| --- | ---: | ---: |
| Prova 37, batch 10 | 71.831 | 29,4 kPa |
| Prova 38, batch 8 | 68.381 | 25,9 kPa |
| Prova 38, batch 12 | 67.536 | 22,3 kPa |
| Prova 38, batch 18 | 66.746 | 14,0 kPa |
| Prova 41, punto finale | 65.837 | 11,2 kPa |

Sono centri realmente misurati. Punti artificiali con la sola pressione spostata non
aggiungono nulla: il programma lineare li comprende già.

## Finestra di pressione

I tagli sui rami approssimavano male il limite di ebollizione: per feedwater-inventory
fermavano anche un cambio di formula fra liquidi. Per hotwell e feedwater-inventory si usa
ora un limite diretto: almeno 12,5 kPa, sopra la saturazione di circa 11,2 kPa, e al più
il 98% di 30 e 35 kPa. Gli altri nodi conservano il 50% della distanza dal cambio di ramo.

## Regola di scelta

Ogni partenza riceve base, candidati e passi corda. Fra quelle con almeno un candidato
misurato accettabile si sceglie la minore previsione certificata ad ampiezza 300, fra le
varianti held e switched. La discesa parte dal candidato accettato di quella partenza.

## Governor

Resta nella fascia ufficiale 29,27–29,30%. Per ogni partenza si registra anche la
previsione con governor da 28,0%, solo come calcolo: nessuna ricetta esce dalla fascia.

## Tutto il resto è invariato

Derivate da un solo lato, varianti, passi corda, surplus che non può crescere, 20 W
intermedi e 2 W finali, regola del rotore, metà del calo previsto, soglie finali, arresti
e console sono quelli della prova 41. Il centro del dominio è il suo punto finale.

Budget: cinque partenze, 13 iterazioni e la chiusura, 95 batch, 12.048 ricette e 36.334
passi runtime. Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial42 review
```
