# Revisione finale di R4

**Decisione: R4 PASS**, approvata dall'utente il 31 dicembre 2026, nei limiti indicati sotto.

| Controllo | Risultato |
| --- | --- |
| [Prova 74](r4-materiality-recheck74-review.md) | 600 s a 5 MWe, salita e 3.600 s completi; nessun limite violato; due processi identici |
| [Giudizio 76](r4-materiality-judgement76.md) | valido; `R4-PASS-PENDING-REVIEW`; impianto non avviato |
| Effetto dell'errore di pressione sulle portate | rapporto massimo 0,0104, limite 0,1, su 16 finestre |
| Stati già risolti | 715 su 715 identici in ogni cifra |
| Stati mancanti | 5 su 5 risolti, entro 1 Pa dalla soluzione indipendente |
| Collaudo su Exact-V9 | analisi identica a quella congelata: l'effetto resta `CONFIRMED` |
| Rilettura offline | stesso giudizio da contratto e dati congelati |

**Significato:** con Exact-V9 l'errore di pressione alterava le portate quanto il fenomeno osservato. Con C4 riparata il
suo effetto è circa un centesimo della variazione di portata.

## Accettato esplicitamente

1. **Giudizio corretto dopo la misura.** L'esito originale della 74 resta `R4-REFERENCE-GAP`. La correzione riguarda solo
   la ricerca IF97 ed era attesa favorevole dalla diagnosi 75.
2. **La deriva resta.** La portata della pompa principale passa da 99 a 195 kg/s fra 900 e 3.600 s e sta ancora salendo;
   19 grandezze lente su 25 hanno una deriva attiva. R4 esclude che la causa sia l'errore di pressione, non trova la causa.
3. **Ambito:** una sola salita da 5 a 6 MWe e un'ora. Non qualifica altre manovre, durate o potenze.
4. **Tratto non riparato di C4** vicino a 350 °C, fuori dal campo di lavoro.

Il PASS non attiva C4 nel desktop: la decisione appartiene a R6. La fase successiva è R5, che richiede un proprio piano.
