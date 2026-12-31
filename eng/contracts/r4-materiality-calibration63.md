# Piano R4 e collaudo su Exact-V9

R4 ripete con il candidato qualificato in R3 il percorso lungo di P1B e l'analisi della
[Materiality Diagnostic 1](m10/M10_FINAL_VR2_REPLANNING_MATERIALITY_DIAGNOSTIC1.md). La domanda è:
**l'errore di pressione della chiusura termodinamica altera ancora le portate in modo paragonabile al
fenomeno osservato?** Con Exact-V9 la risposta fu sì.

Questo documento fissa il piano e il collaudo. Il candidato non viene eseguito: il test lo rifiuta
finché non esiste il contratto 64, che richiede un'approvazione separata.

## Percorso

1. **Riferimento:** 600 s a 5 MWe.
2. **Salita:** preparazione termica per 6 MWe, al massimo 60 s; comando di +1 MWe; 3.600 s di
   osservazione. Passo 10 ms, supervisione automatica, nessun altro intervento.

Ogni secondo si registrano le 25 grandezze lente di P1B; ogni 60 s i nodi e quattro percorsi idraulici:
pompa principale, canale, ritorno e pompa di alimento. Ogni passo è controllato.

## Giudizio

Il programma rilegge massa ed energia dei nodi con IAPWS-IF97 e ricalcola le portate cambiando solo le
pressioni. Per ogni percorso e per ognuna delle ultime quattro finestre da 300 s:

`rapporto = scarto medio di portata / max(variazione rispetto a 5 MWe, deriva nella finestra, 0,01 kg/s)`

- **CONFIRMED:** rapporto ≥ 1 o verso della spinta invertito.
- **NOT-EXCLUDED:** rapporto da 0,1 a 1.
- **NOT-DEMONSTRATED:** rapporto sotto 0,1.

Conta una condizione presente in almeno tre finestre su quattro dello stesso percorso. Fasce, finestre e
soglie sono quelle originali.

## Esiti del candidato

| Esito | Condizione |
| --- | --- |
| `R4-PASS-PENDING-REVIEW` | Percorso completo e NOT-DEMONSTRATED, anche aggiungendo 0,01 kg/s allo scarto. |
| `R4-MATERIALITY-BLOCKING` | CONFIRMED o NOT-EXCLUDED. |
| `R4-NUMERICAL-FLOOR-REVIEW` | La fascia dipende solo dalla tolleranza idraulica di 0,01 kg/s: decide la revisione, non è un PASS. |
| `R4-REFERENCE-GAP` | IF97 non risolve uno stato richiesto. |
| `R4-TRAJECTORY-BLOCKING` | Arresto, limite superato o due processi diversi. |

La tolleranza di 0,01 kg/s è quella già riconosciuta nella
[revisione originale](m10/M10_FINAL_VR2_MATERIALITY_DIAGNOSTIC1_RETURNED_EVIDENCE_ADJUDICATION.md). Là
veniva sottratta per confermare un effetto; qui si aggiunge, perché si deve escluderlo.

**Arresto al primo evento:** scatto, interruttore aperto, idraulica non convergente, rollback, stato
rifiutato o preparazione scaduta. A ogni passo valgono i limiti di conservazione di R3. Le fasce
operative di R3 non valgono: sono definite a 5 MWe costanti.

**Solo riportati:** passo del comando, portata delle pompe, deriva delle 25 grandezze e confronto con
Exact-V9. Una deriva lenta non decide R4 ma va dichiarata. Il PASS richiede una revisione e non cambia il
modello predefinito.

## Collaudo

Exact-V9 percorre le stesse traiettorie con il nuovo registratore. Deve ritrovare i risultati archiviati:
comando al passo 2.785, 3 punti di controllo, 360 stati, 288 portate, 16 finestre, 25 tendenze e la
classificazione CONFIRMED. Tolleranza relativa 1e-9, 1e-6 sulle pendenze attive. Se non coincide, il piano
non è utilizzabile.

Prima di questo contratto sono state eseguite solo prove sintetiche del giudizio.

```powershell
dotnet build tests/NuclearReactorSimulator.Application.Tests -c Release
dotnet build eng/diagnostics/R4Materiality -c Release
dotnet eng/diagnostics/R4Materiality/bin/Release/net10.0/R4Materiality.dll calibration review
```
