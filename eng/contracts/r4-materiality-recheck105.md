# Contratto 105: prova R4 del candidato con il ricircolo riparato

Approvato dall'utente il 1° gennaio 2027 con la [revisione 104](r3-confirmed-candidate-review104.md), prima dell'esecuzione. Ripete la
[prova 74](r4-materiality-recheck74.md): stesso percorso, stessi limiti a ogni passo, stessi arresti, due processi per traiettoria. Il riferimento
IF97 usa la ricerca corretta del [giudizio 76](r4-materiality-judgement76.md).

## Percorso

1. 600 s a 5 MWe.
2. Preparazione termica, al massimo 60 s; comando di +1 MWe; 3.600 s di osservazione. Passo 10 ms.

## Regole

Per ogni percorso idraulico e per le ultime quattro finestre da 300 s, violate se accade in almeno tre finestre su quattro:

- **Portata variata almeno dell'1%:** rapporto originale effetto/variazione sotto 0,1.
- **Portata variata meno dell'1%:** effetto dell'errore di pressione sotto l'1% della portata media.
- **Verso della spinta:** mai invertito.

Stabilità della pompa principale, letta ogni secondo dal comando in poi:

- sempre fra 95 e 105 kg/s;
- variazione massima 0,5 kg/s negli ultimi 1.800 s.

Il rapporto originale e il suo esito sono riportati per tutte le finestre.

## Esiti

Quelli della prova 74, più `R4-STABILITY-BLOCKING` se la pompa non è stabile. Un solo tentativo; nessuna soglia cambia dopo la misura. Se non è
`R4-PASS-PENDING-REVIEW` ci si ferma e si riferisce. Nessun esito cambia il modello predefinito.

Il giudizio è collaudato prima sulla prova 74, che deve dare le stesse finestre del giudizio 76 e pompa instabile.

```powershell
dotnet build NuclearReactorSimulator.sln -c Release
dotnet build eng/diagnostics/R4FourthRun -c Release
$r4 = "eng/diagnostics/R4FourthRun/bin/Release/net10.0/R4FourthRun.dll"
dotnet $r4 fixtures
dotnet $r4 ready      # controlla tutto senza avviare l'impianto
dotnet $r4 execute    # una volta sola
dotnet $r4 freeze
dotnet $r4 review
```
