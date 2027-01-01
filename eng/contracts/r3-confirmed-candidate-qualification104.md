# Qualifica R3 104 del candidato con il ricircolo riparato

Ripete la [qualifica 72](r3-confirmed-candidate-qualification72.md) sul [punto 103](r3-balanced-equilibrium103.md), con il ricircolo
riparato (`PressureBalancedCirculation`) e la [precisione 102](c4-mixture-precision102.md) di C4. Passi, limiti, controlli ed esiti sono identici: il
giudizio è una copia di quello della 72, con altri ingressi. Nessuna soglia cambia.

1. **Baseline, 128 passi:** la composizione con gli ingressi di Exact-V9 coincide con Exact-V9.
2. **Composizione, 128 passi:** con chiusura C4, nuovo ricircolo e punto 103 coincide con il candidato integrato.
3. **Determinismo, 128 passi:** due candidati evolvono in modo identico.
4. **Tenuta, 12.000 passi:** ogni limite rispettato a ogni passo.
5. **Controllo negativo, 12.000 passi:** gli stessi limiti respingono il vecchio candidato C4.
6. **Due processi:** evidenze identiche byte per byte.

Un tentativo; nessuna taratura. È richiesta la suite ordinaria completa. Il PASS non chiude da solo R3: serve la revisione. Prima di questo
contratto il punto 103 è stato eseguito solo per 100 passi. R3 resta a potenza costante: non prova che la deriva a 6 MWe sia scomparsa.

```powershell
dotnet build tests/NuclearReactorSimulator.Application.Tests -c Release
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll qualification104 review
```
