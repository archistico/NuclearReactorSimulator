# Contratto 110: prova R4 con il comando di carico riparato

Approvato dall'utente il 1° gennaio 2027 con il [documento 108](p4-load-control-design108.md), prima dell'esecuzione. Ripete la
[prova 105](r4-materiality-recheck105.md) con gli stessi limiti. Il programma verifica che le differenze siano solo queste.

## Che cosa cambia

- **Salita:** dieci comandi da 0,1 MWe, quello del candidato. Ciascuno attende la potenza termica corrispondente (al massimo 60 s); fra un comando e il
  successivo passano 60 s. L'ora di osservazione parte dall'ultimo.
- **Regola nuova, sincronismo:** l'angolo fra generatore e rete resta sotto 90° (1,571 rad) a ogni passo di entrambe le traiettorie. Oltre, l'esito
  è `R4-SYNCHRONISM-BLOCKING`.
- **Pompa durante la salita:** anche in quei minuti fra 95 e 105 kg/s. Prima la regola partiva dall'unico comando.

Restano tutte le altre regole della 105: limiti a ogni passo, effetto dell'errore di pressione, pompa fra 95 e 105 kg/s e variazione massima 0,5 kg/s
negli ultimi 1.800 s.

Un solo tentativo; nessuna soglia cambia dopo la misura. Se non è `R4-PASS-PENDING-REVIEW` ci si ferma e si riferisce.

Il giudizio è collaudato prima sulla prova 105: deve ridare tutti i suoi risultati e respingerla per il sincronismo.

```powershell
dotnet build eng/diagnostics/R4FineLoad -c Release
$r4 = "eng/diagnostics/R4FineLoad/bin/Release/net10.0/R4FineLoad.dll"
dotnet $r4 fixtures
dotnet $r4 ready      # controlla tutto senza avviare l'impianto
dotnet $r4 execute    # una volta sola
dotnet $r4 freeze
dotnet $r4 review
```
