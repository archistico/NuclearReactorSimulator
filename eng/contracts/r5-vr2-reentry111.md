# Contratto 111: R5 sugli stati visitati con il comando di carico riparato

Approvato dall'utente il 1° gennaio 2027 con il [documento 108](p4-load-control-design108.md). Ripete il [contratto 106](r5-vr2-reentry106.md): parti,
griglia, soglie, controllo su Exact-V9 ed esiti sono identici. La chiusura C4 non è cambiata.

Cambiano solo gli stati visitati della parte D, presi dalla [prova 110](r4-materiality-recheck110.md). Si esegue solo se la 110 è conforme.

L'impianto non viene avviato. Un solo tentativo; il PASS richiede una revisione approvata.

```powershell
dotnet build eng/diagnostics/R5ThirdRun -c Release
$r5 = "eng/diagnostics/R5ThirdRun/bin/Release/net10.0/NuclearReactorSimulator.Simulation.Tests.dll"
dotnet $r5 execute     # una volta sola
dotnet $r5 freeze
dotnet $r5 review
```
