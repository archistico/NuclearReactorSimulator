# Punto di equilibrio 98 per il ricircolo riparato

La [riparazione 97](p3r2-recirculation-repair97.md) fa circolare fra corpo cilindrico e aspirazione un flusso legato alla pressione. Il
[punto 71](r3-seam-equilibrium71.md) va quindi ritrovato e confermato per 100 passi.

- **Partenza:** il punto 71, senza ritocchi.
- **Metodo, incognite, banco, scale e semi:** quelli del punto 71. Cambia solo la legge di ricircolo.
- **Criteri:** gli stessi del punto 71. Residui al massimo 1 nei passi di controllo, riscaldamento netto dei solidi al massimo 2 W, impianto sano
  e negli intervalli ufficiali a ogni passo, tre processi identici.

La ricerca vede i 100 passi: la conferma prova ripetibilità e limiti, non è una previsione alla cieca. Non è la qualifica R3.

```powershell
dotnet build eng/diagnostics/R3BalancedEquilibrium -c Release
$eq = "eng/diagnostics/R3BalancedEquilibrium/bin/Release/net10.0/NuclearReactorSimulator.Application.Tests.dll"
dotnet $eq search          # scrive artifacts/r3-balanced-equilibrium98/point.json
dotnet $eq confirm 1       # anche 2 e 3, in processi separati
dotnet $eq judge
```
