# Riparazione 70: salto di C4 nel liquido

Approvata il 31 dicembre 2026 dopo la [prova R4 68](r4-materiality-recheck68-review.md). I criteri sono fissati prima di
modificare `src`, ma dopo avere misurato una versione candidata fuori dal progetto: non sono una previsione alla cieca.

## Regola

Tra il liquido saturo e la prima riga della tabella del liquido, pressione e temperatura sono interpolate in energia, a
volume costante. I due estremi sono le risposte dei rami confinanti. Il nuovo tentativo sta fra la tabella e la formula
semplificata, che resta solo dove il raccordo non è possibile:

- acqua fredda con volume inferiore a quello del primo nodo di saturazione, dove due stati saturi hanno lo stesso volume;
- vicino a 350 °C, dove la tabella finisce.

## Accettazione

| Controllo | Limite |
| --- | --- |
| Stati di altri rami | identici bit per bit |
| Stati sostituiti | sempre liquido sottoraffreddato; nessuno perde la risposta |
| Salto ai confini del raccordo | ≤ 0,01 kPa |
| Formula semplificata, entro 12 kJ/kg dalla saturazione | mai usata sotto 345 °C, per volumi da 0,00100025 m³/kg |
| Pressione rispetto a IF97, fino a 15 MPa | errore ≤ 10 kPa e non superiore a prima in ogni fascia |
| Temperatura rispetto a IF97, fino a 15 MPa | errore ≤ 0,01 K |
| Memoria allocata | zero |
| Exact-V9 e chiusura predefinita | nessun test ordinario cambia esito |

## Effetto atteso

A differenza della riparazione 67 cambiano stati già risolti. Il punto R3 non è più stazionario con la chiusura
riparata: va ritrovato, confermato, integrato e riqualificato. Fino ad allora la verifica ordinaria del candidato C4
non può passare e la riparazione non è completa.

```powershell
dotnet build src/NuclearReactorSimulator.Simulation -c Release
dotnet build eng/diagnostics/C4LiquidRepair -c Release
dotnet eng/diagnostics/C4LiquidRepair/bin/Release/net10.0/NuclearReactorSimulator.Simulation.Tests.dll
```
