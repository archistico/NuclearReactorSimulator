# Contratto 121: prova P4 con la rampa comune di carico e reattore

Quarta prova del [contratto 117](r6-phase-b117.md), approvato dall'utente il 1° gennaio 2027 prima dell'esecuzione. Parte solo se la [prova 120](r4-materiality-recheck120.md) è positiva.

Ripete la [prova 113](p4-load-manoeuvre113.md) con gli stessi limiti: 600 s a 5 MWe, salita, 5.400 s a 6 MWe, discesa, 3.600 s a 5 MWe. Cambia solo il comando: dieci pressioni insieme
per verso, poi la rampa comune. Ogni rampa deve durare 300 s, con 2 s di tolleranza. Le durate partono quando il carico richiesto raggiunge l'obiettivo.

La ripresa parte 1.800 s dopo l'arrivo a 6 MWe e deve dare le stesse registrazioni, discesa compresa.

```powershell
dotnet build eng/diagnostics/R6PhaseB -c Release
$p = "eng/diagnostics/R6PhaseB/bin/Release/net10.0/R6PhaseB.dll"
dotnet $p p4 fixtures
dotnet $p p4 contract
dotnet $p p4 ready      # controlla tutto senza avviare l'impianto
dotnet $p p4 execute    # una volta sola
dotnet $p p4 freeze
dotnet $p p4 review
```
