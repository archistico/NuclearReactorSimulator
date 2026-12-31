# Contratto 74: terza prova R4 del candidato

**Preparata il 31 dicembre 2026, non eseguita. L'avvio richiede un'approvazione separata.**

Ripete la [prova 68](r4-materiality-recheck68.md), fermata da un salto di pressione della chiusura C4 nel liquido
([revisione](r4-materiality-recheck68-review.md)). Cambiano la chiusura, dopo la
[riparazione 70](c4-liquid-seam-repair70.md), e il punto iniziale, dopo la
[qualifica R3 72](r3-confirmed-candidate-qualification72.md). Percorso, fasce, limiti, esiti e arresti sono quelli della
prova 64, e il programma verifica che siano identici.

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

## Comandi

```powershell
dotnet build NuclearReactorSimulator.sln -c Release
dotnet build eng/diagnostics/R4ThirdRun -c Release
$r4 = "eng/diagnostics/R4ThirdRun/bin/Release/net10.0/R4ThirdRun.dll"
dotnet $r4 fixtures
dotnet $r4 ready      # controlla tutto senza avviare l'impianto
dotnet $r4 execute    # SOLO DOPO L'APPROVAZIONE: avvia il candidato, una volta sola
dotnet $r4 freeze
dotnet $r4 review
```
