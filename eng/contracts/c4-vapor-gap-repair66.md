# Riparazione 66: vuoto di C4 nel vapore

Approvata il 30 dicembre 2026 dopo la [revisione della prova R4](r4-materiality-recheck64-review.md).
Criteri fissati prima di modificare `src`.

## Regola

`ReferenceConsistentTabulatedInverseResolver` riceve un ultimo tentativo, usato **solo se tutti quelli
esistenti falliscono**:

1. entro ±0,05 J/kg dalla saturazione: pressione e temperatura di saturazione a quel volume;
2. oltre 100 J/kg e fino alla prima riga della tabella del vapore: interpolazione lineare in energia, a
   volume costante, tra il bordo della fascia esistente e quella riga.

Tabella incorporata, altri rami e Exact-V9 non cambiano. Fuori dai due intervalli gli stati non supportati
restano rifiutati.

## Accettazione

| Controllo | Limite |
| --- | --- |
| Stati già risolti | identici bit per bit, stesso ramo |
| Stati aggiunti | soltanto nei due intervalli |
| Energie senza risposta da −100 a +6.000 J/kg, 1.200 volumi | zero |
| Pressione nei tratti aggiunti | mai decrescente; variazione relativa ≤ 1e-5 per passo di 1 J/kg, bordi compresi |
| Errore rispetto a IAPWS-IF97 nei tratti aggiunti | pressione ≤ 0,1%, temperatura ≤ 0,1 K |
| Memoria allocata durante la risoluzione | zero |
| Qualifica R3 ripetuta | record identici a quelli congelati nella prova 61 |
| Osservazioni storiche di C4 (1.679) | test R1 conforme |
| Suite ordinaria ed evidenze correnti | nessun fallimento |

Se un controllo fallisce, la modifica non viene accettata. La prova R4 non fa parte di questo contratto.

```powershell
dotnet build src/NuclearReactorSimulator.Simulation -c Release
dotnet build eng/diagnostics/C4VaporRepair -c Release
dotnet eng/diagnostics/C4VaporRepair/bin/Release/net10.0/NuclearReactorSimulator.Simulation.Tests.dll
```
