# Contratto 120: prova R4 con la rampa comune di carico e reattore

Terza prova del [contratto 117](r6-phase-b117.md), approvato dall'utente il 1° gennaio 2027 prima dell'esecuzione. Parte solo se la
[qualifica 119](r3-confirmed-candidate-qualification119.md) è positiva.

Ripete la [prova 110](r4-materiality-recheck110.md) con gli stessi limiti. Cambia solo la salita: dieci pressioni da 0,1 MWe insieme, poi la rampa comune a 0,2 MWe al minuto. L'ora
di osservazione parte quando il carico richiesto raggiunge 6 MWe. La pompa resta fra 95 e 105 kg/s e l'angolo sotto 1,571 rad anche durante la rampa.

Il programma deve prima ridare per intero l'analisi della prova 110.

```powershell
dotnet build eng/diagnostics/R4CommonRamp -c Release
$p = "eng/diagnostics/R4CommonRamp/bin/Release/net10.0/R4CommonRamp.dll"
dotnet $p fixtures
dotnet $p contract
dotnet $p ready      # controlla tutto senza avviare l'impianto
dotnet $p execute    # una volta sola
dotnet $p freeze
dotnet $p review
```
