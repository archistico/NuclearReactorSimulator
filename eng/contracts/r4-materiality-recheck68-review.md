# Revisione della prova R4 68

**Esito: `R4-TRAJECTORY-BLOCKING`. R4 non è superato e M10 resta aperto.** Il giudizio sulla materialità non è stato
possibile: `NOT-EVALUATED`. Eseguita una volta il 31 dicembre 2026, dopo l'approvazione dell'utente.

| Traiettoria | Risultato |
| --- | --- |
| 600 s a 5 MWe | Completa, 60.000 passi, nessun limite superato. |
| Salita | Comando di carico al passo 2.788; arresto al passo 15.077, circa 123 s dopo il comando, a 5,68 MWe. |
| Motivo registrato | `hydraulics not converged`, con un ritorno al calcolo esplicito (`RollbackSteps` = 1, limite 0). |
| Ripetizione | Due processi identici byte per byte. |

Il vuoto nel vapore riparato nella prova 67 non ha più fermato la salita.

## Causa

C4 calcola il liquido con due formule: una tabella e, vicino alla saturazione, una formula semplificata. Dove si passa
dall'una all'altra la pressione salta. La [misura](../frozen-evidence/r4-liquid-seam69/result.txt), sulla sola chiusura
e senza impianto, trova al volume del nodo `pressure` all'arresto:

| | Pressione | Errore rispetto a IF97 |
| --- | --- | --- |
| Formula vicino alla saturazione | 6,641 MPa | −170 kPa |
| Tabella | 6,812 MPa | +0,4 kPa |

- **Avvicinamento:** il nodo distava dal salto 903 J/kg al comando, 75 a 120 s e 57 all'arresto.
- **Pressione richiesta:** le portate di circa 104,7 kg/s registrate prima dell'arresto chiedono al nodo circa
  6,78 MPa. È un valore interno al salto, che C4 non può dare a quel volume.
- **Traccia nelle portate:** all'arresto pompa (118,6 kg/s) e canale (68,3 kg/s) non corrispondono alla pressione
  registrata, 6,833 MPa. Corrispondono entrambe a circa 6,624 MPa, cioè al lato della formula semplificata.

Le iterazioni interne del correttore non sono registrate: il legame fra salto e mancata convergenza è dedotto da questi
tre riscontri concordi, non osservato direttamente.

Il difetto non è locale: agli altri volumi provati il salto va da 23 a 366 kPa, sempre con l'errore sul lato della
formula semplificata. Era già emerso nella prova 42 come ostacolo alla ricerca.

## Fattibilità di una riparazione

Prova di calcolo, non applicata a `src`: pressione lineare in energia, a volume costante, dal liquido saturo alla prima
risposta della tabella.

| Misura su 699 stati | Oggi | Con il raccordo |
| --- | --- | --- |
| Errore massimo di pressione | 424,6 kPa | 7,5 kPa |
| Errore relativo massimo | 13,48% | 3,43% |

A differenza della riparazione 67, questa **cambia stati già risolti**. Nel punto R3 cambierebbero tre pressioni:

| Nodo | Oggi | Con il raccordo | IF97 |
| --- | --- | --- | --- |
| `suction` | 6.413.956 Pa | 6.414.650 Pa | 6.414.511 Pa |
| `hotwell` | 20.001 Pa | 20.329 Pa | 20.260 Pa |
| `feedwater-inventory` | 20.002 Pa | 20.394 Pa | 20.226 Pa |

## Conseguenze

- La prova 68 non si ripete e nessuna soglia R4 va modificata.
- La riparazione richiede un'approvazione separata, perché il punto della prova 56 e la qualifica R3 andrebbero rifatti.
- Togliere il salto non garantisce R4: dopo 123 s dal comando il comportamento resta ignoto.

```powershell
dotnet build src/NuclearReactorSimulator.Simulation -c Release
dotnet build eng/diagnostics/R4LiquidSeam -c Release
dotnet eng/diagnostics/R4LiquidSeam/bin/Release/net10.0/NuclearReactorSimulator.Simulation.Tests.dll
```
