# Punto di equilibrio 100 per il ricircolo con scarto di 1 kPa

Approvato dall'utente il 1° gennaio 2027 secondo la [revisione 98](r3-balanced-equilibrium98-review.md). La legge della
[riparazione 97](p3r2-recirculation-repair97.md) diventa:

`ricircolo = max(0, portata della pompa + 1e-5 × (pressione del corpo cilindrico + 1.000 − pressione di aspirazione))`

- **Partenza:** il [punto 71](r3-seam-equilibrium71.md), senza ritocchi.
- **Metodo, incognite, banco, scale e semi:** quelli della ricerca 98.
- **Criteri, invariati:** residui al massimo 1 nei passi di controllo, riscaldamento netto dei solidi al massimo 2 W, impianto sano e negli
  intervalli ufficiali a ogni passo, tre processi identici.
- **Una sola ricerca.** Se non è confermato ci si ferma e il candidato resta sulla legge precedente. Se è confermato, il candidato adotta legge e
  punto e si esegue la qualifica R3.

La ricerca vede i 100 passi: la conferma prova ripetibilità e limiti, non è una previsione alla cieca.

```powershell
dotnet build eng/diagnostics/R3BalancedEquilibrium -c Release
$eq = "eng/diagnostics/R3BalancedEquilibrium/bin/Release/net10.0/NuclearReactorSimulator.Application.Tests.dll"
dotnet $eq search          # scrive artifacts/r3-balanced-equilibrium100/point.json
dotnet $eq confirm 1       # anche 2 e 3, in processi separati
dotnet $eq judge
```
