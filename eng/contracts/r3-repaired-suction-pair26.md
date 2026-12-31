# Coppia massa/energia di suction misurata isolatamente

La prova 25 conserva salute, fasi, inviluppo e limiti termici, ma manca la
previsione operativa: 6,71% dell'intervallo contro 1%. L'errore riguarda la
portata primaria e raddoppia con il passo. L'handoff chiede di misurare la sola
coppia `suction:mass`/`suction:energy` e di confrontarla con la somma delle
colonne separate.

## Che cosa si sa prima della misura

Valutazioni offline del risolutore C4, senza passi runtime e precedenti a questo
contratto, mostrano che le due colonne separate appartengono a rami diversi:

| Variazione iniziale di suction | Ramo del risolutore | Pressione |
| --- | --- | ---: |
| Centro | `C2LiquidTablePrefix` | riferimento |
| Solo massa, +1e-6 | `C2NearBoundaryLiquidPrefix` | +170,16 Pa |
| Solo energia, +1e-6 | `C2LiquidTablePrefix` | +465,30 Pa |
| Somma delle due colonne | — | +635,46 Pa |
| Massa ed energia insieme, +1e-6 | `C2LiquidTablePrefix` | +769,75 Pa |

L'ipotesi è quindi formulata conoscendo la prova 25 e queste valutazioni. Le
risposte dell'impianto alle cinque sonde nuove non sono invece ancora misurate.

## Due previsioni congelate

1. **Additiva:** somma delle due colonne separate, dalle risposte a +1e-6
   dell'osservazione 20, scalate linearmente. È l'assunzione usata dalla prova 25.
2. **Per ramo:** la stessa somma, corretta per lo scarto fra pressione risolta e
   pressione additiva. Lo scarto è tradotto in risposta dell'impianto con la
   colonna dell'energia per pascal. Nessun coefficiente è stimato sulla prova 25.

## Misura

Attorno al punto 19 si variano solo massa ed energia iniziali di suction:

| Sonda | Massa | Energia | Ramo previsto |
| --- | ---: | ---: | --- |
| `pair/5e-07` | +5e-7 | +5e-7 | tabella |
| `pair/1e-06` | +1e-6 | +1e-6 | tabella |
| `pair/2e-06` | +2e-6 | +2e-6 | tabella |
| `mixed/table-branch` | +1e-6 | +5e-7 | tabella |
| `mixed/near-boundary-branch` | +1e-6 | +2,5e-7 | vicino al confine |

Le due sonde miste discriminano il modello: la correzione prevista ha segno
opposto nei due rami. Con baseline storica e centro, tutto ripetuto due volte,
il budget è **14 ricette**, un batch e al massimo **44 passi runtime**. Si riusa
senza modifiche la console di misura della prova 20.

## Giudizio

Per ciascuna previsione, separatamente, valgono le soglie esistenti:

- 75 residui originali e 81 righe pesate entro il 10%;
- valori operativi entro l'1% dell'ampiezza dell'intervallo;
- salute, inviluppo, fasi e regimi conservati.

Le capacità non devono cambiare rispetto alla previsione per più di 1e-9 kg/s.
La previsione per ramo richiede inoltre che la pressione iniziale misurata
coincida esattamente con quella risolta offline. Una previsione non conforme è
conservata come tale. Il confronto con la prova 25 è solo retrospettivo: il suo
rifiuto resta congelato.

Non ci sono proposte, ricerche, nuovi seed o modifiche produttive. Tre
checkpoint non sono conferme di 100 passi né qualifica R3.

## Esecuzione

Protocollo interamente in C#, dalla radice del repository:

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial26 review
```

`Program.cs` della console contiene solo lo smistamento dei comandi e non è
fissato nel contratto; analisi, controlli e lettura delle evidenze lo sono.
