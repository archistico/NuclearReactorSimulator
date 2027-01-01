# Punto di equilibrio 103: ricerca con C4 più preciso

Approvato dall'utente il 1° gennaio 2027 secondo la [revisione 102](c4-mixture-precision102-review.md). Scritto prima dell'esecuzione.

- **Partenza:** il punto 101. **Chiusura:** C4 con la precisione della [riparazione 102](c4-mixture-precision102.md).
- **Metodo, durata e criteri:** quelli del [contratto 101](r3-balanced-equilibrium101.md), invariati. Un solo tentativo, al massimo 30 minuti.
- **Test ordinari:** il controllo del punto 71 resta rosso durante la ricerca.

Se confermato: adozione nel candidato C4, suite ordinaria tutta verde, qualifica R3 104. Altrimenti `src` e `tests` tornano allo stato della
revisione 102 e si torna al progetto.

```powershell
$eq = "eng/diagnostics/R3BalancedEquilibrium/bin/Release/net10.0/NuclearReactorSimulator.Application.Tests.dll"
dotnet $eq resume          # scrive artifacts/r3-balanced-equilibrium103/point.json
dotnet $eq confirm 1       # anche 2 e 3, in processi separati
dotnet $eq judge
```
