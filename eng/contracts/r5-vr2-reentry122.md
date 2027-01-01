# Contratto 122: prova R5 sugli stati della nuova R4

Ultima prova del [contratto 117](r6-phase-b117.md), approvato dall'utente il 1° gennaio 2027 prima dell'esecuzione. Parte solo se la [prova 121](p4-load-manoeuvre121.md) è positiva.

Ripete la [prova 111](r5-vr2-reentry111.md) con le stesse regole, sugli stati visitati dalla [prova 120](r4-materiality-recheck120.md). Non avvia l'impianto.

```powershell
dotnet build eng/diagnostics/R5FourthRun -c Release
$p = "eng/diagnostics/R5FourthRun/bin/Release/net10.0/NuclearReactorSimulator.Simulation.Tests.dll"
dotnet $p fixtures
dotnet $p contract
dotnet $p execute    # una volta sola
dotnet $p freeze
dotnet $p review
```
