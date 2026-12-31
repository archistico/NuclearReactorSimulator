# Riparazione 67: vuoto di C4 nel vapore

Approvata il 30 dicembre 2026. Applica la versione candidata della
[prova 66](c4-vapor-gap-repair66-review.md) con tre criteri sostitutivi, scelti dopo avere visto le sue misure
e approvati prima di modificare `src`.

## Regola

Un ultimo tentativo di `ReferenceConsistentTabulatedInverseResolver`, usato solo se tutti gli altri
falliscono:

1. entro ±0,05 J/kg dalla saturazione: pressione e temperatura di saturazione a quel volume;
2. più in alto: interpolazione lineare in energia, a volume costante, tra l'ultimo stato già risolto e la
   prima riga della tabella del vapore.

## Accettazione

| Controllo | Limite |
| --- | --- |
| Stati già risolti | identici bit per bit, stesso ramo |
| Stati aggiunti | solo nei due intervalli, fase corretta, nessuna energia senza risposta fino a 20.000 J/kg |
| **Continuità (sostituito)** | pressione e temperatura fra i due valori esistenti confinanti |
| **Pressione rispetto a IF97 da 0,005 MPa in su (sostituito)** | errore ≤ 0,1% |
| **Pressione rispetto a IF97 sotto 0,005 MPa (sostituito)** | errore non superiore al massimo della tabella esistente |
| Temperatura rispetto a IF97 | errore ≤ 0,1 K |
| Memoria allocata | zero |
| Qualifica R3 ripetuta | record identici alla prova 61 |
| 1.679 osservazioni storiche | identiche |
| Suite ordinaria ed evidenze correnti | nessun fallimento |

La prova R4 non fa parte di questo contratto. Il test registratore R4 accetterà il candidato solo con un
nuovo contratto 68.

```powershell
dotnet build src/NuclearReactorSimulator.Simulation -c Release
dotnet build eng/diagnostics/C4VaporAcceptance -c Release
dotnet eng/diagnostics/C4VaporAcceptance/bin/Release/net10.0/NuclearReactorSimulator.Simulation.Tests.dll
```
