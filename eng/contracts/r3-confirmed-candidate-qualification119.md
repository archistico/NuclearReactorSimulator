# Contratto 119: qualifica R3 del candidato dopo la fase A di R6

Seconda prova del [contratto 117](r6-phase-b117.md), approvato dall'utente il 1° gennaio 2027 prima dell'esecuzione. Parte solo se la [prova 118](r6-operator-commands118.md) è positiva.

Ripete la [qualifica 109](r3-confirmed-candidate-qualification109.md) con lo stesso giudizio e gli stessi limiti. Cambia solo la composizione di controllo, che dichiara anche
condensatore guidato dalla saturazione, perdite lineari sotto 40 kg/s e SCRAM a pompa ferma.

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
$p = "eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll"
dotnet $p qualification119 fixtures
dotnet $p qualification119 contract
dotnet $p qualification119 execute    # una volta sola
dotnet $p qualification119 freeze
dotnet $p qualification119 review
```
