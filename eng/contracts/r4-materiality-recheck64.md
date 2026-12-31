# Contratto 64: prova R4 del candidato

Approvato il 30 dicembre 2026, prima di qualsiasi esecuzione R4 del candidato.

Applica il [piano R4](r4-materiality-calibration63.md) al candidato qualificato in R3, con la sola
[correzione del drenaggio](r4-materiality-recheck64-proposal.md): sopra zero nel riferimento a 5 MWe;
finito e non negativo nella salita e nell'ora di osservazione. Percorso, fasce, esiti, arresti e altri
limiti non cambiano.

- **Esecuzione:** un tentativo, due processi indipendenti per traiettoria; i file devono coincidere byte
  per byte.
- **Esito favorevole:** `R4-PASS-PENDING-REVIEW`, da revisionare. Non cambia il modello predefinito.
- **Altri esiti:** si conservano e si analizzano; nessuna soglia viene corretta dopo la misura.

```powershell
dotnet build tests/NuclearReactorSimulator.Application.Tests -c Release
dotnet build eng/diagnostics/R4Recheck -c Release
dotnet eng/diagnostics/R4Recheck/bin/Release/net10.0/R4Recheck.dll review
```
