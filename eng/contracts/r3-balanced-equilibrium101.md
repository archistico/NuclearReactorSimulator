# Punto di equilibrio 101: ricerca ripresa dal punto 100

Approvato dall'utente il 1° gennaio 2027 secondo la [revisione 100](r3-balanced-equilibrium100-review.md). Legge di ricircolo, incognite, banco e
scale non cambiano.

- **Partenza:** il punto 100.
- **Metodo:** minimi quadrati sui passi 1, 2, 5, 10, 20, 50 e 100 insieme, con derivate misurate a quattro ampiezze (1e-9, 1e-8, 1e-7, 1e-6). A
  ogni giro si accetta la mossa misurata che riduce di più la somma dei quadrati. Poi le piccole variazioni con semi fissi della ricerca 71,
  sul residuo peggiore.
- **Durata:** al massimo 30 minuti; un solo tentativo.
- **Criteri, invariati:** residui al massimo 1 nei passi di controllo, riscaldamento netto dei solidi al massimo 2 W, impianto sano e negli
  intervalli ufficiali a ogni passo, tre processi identici.

Se confermato, il candidato adotta legge e punto e si esegue la qualifica R3 102. Altrimenti si torna al progetto.

```powershell
$eq = "eng/diagnostics/R3BalancedEquilibrium/bin/Release/net10.0/NuclearReactorSimulator.Application.Tests.dll"
dotnet $eq resume          # scrive artifacts/r3-balanced-equilibrium101/point.json
dotnet $eq confirm 1       # anche 2 e 3, in processi separati
dotnet $eq judge
```
