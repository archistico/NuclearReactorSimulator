# Giudizio 76: riferimento IF97 fino al confine di saturazione

**Approvato dall'utente il 31 dicembre 2026.** Rigiudica una sola volta i dati congelati della
[prova 74](r4-materiality-recheck74-review.md). L'impianto non viene avviato.

È una correzione decisa dopo la misura. La [diagnosi 75](../frozen-evidence/r4-reference-gap75/result.txt) ne ha già
mostrato il risultato atteso: questo giudizio lo rende formale e verificabile, non è una previsione alla cieca.

## Unica modifica

La ricerca della miscela satura prova temperature a passi di 0,7 K. Quando una prova esce dal campo della miscela, ora
cerca anche fra l'ultima prova valida e il confine. Equazioni, tolleranze e ordine di ricerca restano gli stessi.

La modifica sta in una copia del riferimento, in `eng/diagnostics/R4Judgement76`. Il programma verifica che la copia,
tolte le righe aggiunte, sia identica all'originale. `src`, `tests` e il codice del giudizio 74 non cambiano.

## Condizioni di validità

Se una sola non è rispettata l'esito è `R4-JUDGEMENT-INVALID`.

| Controllo | Requisito |
| --- | --- |
| Ricerca originale | ridà esattamente l'esito e i numeri registrati nella 74 |
| Stati già risolti | stessa fase e stessa pressione, identiche in ogni cifra, per 74 ed Exact-V9 |
| Collaudo 63 su Exact-V9 | analisi identica a quella congelata, `CONFIRMED` compreso |
| Stati mancanti | tutti risolti, entro 1 Pa dalla soluzione indipendente 75 |

## Esito

Fasce, finestre, soglie ed esiti sono quelli della prova 64. `R4-PASS-PENDING-REVIEW` richiede comunque una revisione
approvata prima di dichiarare R4 superato. Nessun esito cambia il modello predefinito.

```powershell
dotnet build eng/diagnostics/R4Judgement76 -c Release
$j = "eng/diagnostics/R4Judgement76/bin/Release/net10.0/R4Judgement76.dll"
dotnet $j fixtures
dotnet $j execute     # una volta sola
dotnet $j freeze
dotnet $j review
```
