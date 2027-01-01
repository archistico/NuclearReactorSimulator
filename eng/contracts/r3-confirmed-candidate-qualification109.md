# Qualifica R3 109 del candidato con il regolatore di potenza

Approvata dall'utente il 1° gennaio 2027 con il [documento 108](p4-load-control-design108.md). Ripete la
[qualifica 104](r3-confirmed-candidate-qualification104.md): passi, limiti, controlli ed esiti sono identici. Cambia solo il regolatore del candidato
(`RequestedPowerWhenParalleled`), dichiarato anche nella composizione di controllo.

1. **Baseline, 128 passi:** la composizione con gli ingressi di Exact-V9 coincide con Exact-V9.
2. **Composizione, 128 passi:** con chiusura C4, ricircolo, regolatore e punto 103 coincide con il candidato integrato.
3. **Determinismo, 128 passi:** due candidati evolvono in modo identico.
4. **Tenuta, 12.000 passi:** ogni limite rispettato a ogni passo.
5. **Controllo negativo, 12.000 passi:** gli stessi limiti respingono il vecchio candidato C4.
6. **Due processi:** evidenze identiche byte per byte.

Un tentativo; è richiesta la suite ordinaria completa. Nello studio 108 il candidato è già stato osservato per 120 s a 5 MWe. R3 resta a potenza costante.

```powershell
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll qualification109 review
```
