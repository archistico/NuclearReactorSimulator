# Qualifica R3 72 del candidato con C4 riparata

Ripete la [qualifica 61](r3-confirmed-candidate-qualification61.md) dopo la [riparazione 70](c4-liquid-seam-repair70.md)
della chiusura, sul [punto 71](r3-seam-equilibrium71.md). Passi, limiti, controlli ed esiti sono identici: il giudizio è una
copia di quello della 61, con altri ingressi. Nessuna soglia cambia.

1. **Baseline, 128 passi:** la composizione con gli ingressi di Exact-V9 coincide con Exact-V9.
2. **Composizione, 128 passi:** con chiusura C4 e punto 71 coincide con il candidato integrato.
3. **Determinismo, 128 passi:** due candidati evolvono in modo identico.
4. **Tenuta, 12.000 passi:** ogni limite rispettato a ogni passo.
5. **Controllo negativo, 12.000 passi:** gli stessi limiti respingono il vecchio candidato C4.
6. **Due processi:** evidenze identiche byte per byte.

Un tentativo; nessuna taratura. È richiesta la suite ordinaria completa. Il PASS non chiude da solo R3: serve la
revisione. Prima di questo contratto il punto 71 è stato eseguito solo per 100 passi.

```powershell
dotnet build tests/NuclearReactorSimulator.Application.Tests -c Release
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll qualification72 review
```
