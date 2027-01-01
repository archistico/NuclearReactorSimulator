# Contratto 106: R5 ripetuto sul candidato con il ricircolo riparato

Approvato dall'utente il 1° gennaio 2027 con la [revisione 105](r4-materiality-recheck105-review.md). Ripete il [contratto 79](r5-vr2-reentry79.md):
parti, griglia, soglie, controllo su Exact-V9 ed esiti sono identici, e il programma lo verifica. Le misure sono nello stesso codice.

Cambiano solo due ingressi:

- la chiusura C4, dopo la [precisione 102](c4-mixture-precision102-review.md);
- gli stati visitati della parte D, presi dalla [prova 105](r4-materiality-recheck105.md).

L'impianto non viene avviato. Un solo tentativo; il PASS richiede una revisione approvata.

```powershell
dotnet build eng/diagnostics/R5Repeat -c Release
$r5 = "eng/diagnostics/R5Repeat/bin/Release/net10.0/NuclearReactorSimulator.Simulation.Tests.dll"
dotnet $r5 fixtures
dotnet $r5 execute     # una volta sola
dotnet $r5 freeze
dotnet $r5 review
```
