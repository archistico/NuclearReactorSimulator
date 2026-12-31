# Contratto 68: seconda prova R4 del candidato

**Preparata il 30 dicembre 2026, non eseguita. L'avvio richiede un'approvazione separata.**

Ripete la [prova 64](r4-materiality-recheck64.md), fermata da un vuoto della chiusura C4, dopo la
[riparazione 67](c4-vapor-gap-repair67-review.md). Cambia soltanto la chiusura provata: percorso, fasce, limiti,
esiti e arresti sono quelli della prova 64, e il programma verifica che siano identici.

## Percorso ed esecuzione

1. 600 s a 5 MWe.
2. Preparazione termica, al massimo 60 s; comando di +1 MWe; 3.600 s di osservazione. Passo 10 ms.

Un solo tentativo, con due processi indipendenti per traiettoria: quattro in tutto. I file delle due ripetizioni
devono coincidere byte per byte. Al primo evento anomalo la traiettoria si ferma.

## Esiti

| Esito | Conseguenza |
| --- | --- |
| `R4-PASS-PENDING-REVIEW` | Revisione; solo dopo R4 può essere dichiarato superato. |
| `R4-NUMERICAL-FLOOR-REVIEW` | La fascia dipende dalla tolleranza di 0,01 kg/s; decide la revisione, non è un PASS. |
| `R4-MATERIALITY-BLOCKING` | L'errore di pressione altera ancora le portate: R4 non superato. |
| `R4-REFERENCE-GAP` | IF97 non risolve uno stato richiesto: R4 non superato. |
| `R4-TRAJECTORY-BLOCKING` | Arresto, limite superato o processi diversi: diagnosi dai dati registrati. |

Nessuna soglia cambia dopo la misura. Nessun esito cambia il modello predefinito.

## Registratore

Nella prova 64 la preparazione non lasciava dati. Ora ogni secondo di preparazione e l'ultimo stato accettato prima
di un arresto vengono salvati in righe separate, che il giudizio ignora.

La modifica non cambia la misura: su Exact-V9, con 120 s di riferimento, salita e 120 s di osservazione, tutte le 249
righe confrontabili coincidono byte per byte con quelle del [collaudo 63](r4-materiality-calibration63.md). Un arresto
simulato al passo 500 conserva l'ultimo stato. Entrambi i controlli sono stati fatti su una copia.

## Prova generale del giudizio

`fixtures` applica il giudizio completo all'ora archiviata di Exact-V9, come se fosse il candidato. Deve accettare la
traiettoria e dare `R4-MATERIALITY-BLOCKING`, l'esito noto.

## Comandi

```powershell
dotnet build NuclearReactorSimulator.sln -c Release
dotnet build eng/diagnostics/R4SecondRun -c Release
$r4 = "eng/diagnostics/R4SecondRun/bin/Release/net10.0/R4SecondRun.dll"
dotnet $r4 fixtures
dotnet $r4 ready      # controlla tutto senza avviare l'impianto
dotnet $r4 execute    # SOLO DOPO L'APPROVAZIONE: avvia il candidato, una volta sola
dotnet $r4 freeze
dotnet $r4 review
```
