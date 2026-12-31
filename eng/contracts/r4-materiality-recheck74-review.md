# Revisione della terza prova R4 74

**Esito registrato: `R4-REFERENCE-GAP`. R4 non è superato.** Eseguita una sola volta il 31 dicembre 2026, con
approvazione dell'utente; congelata e riletta offline con lo stesso giudizio.

## Che cosa è successo

- **Percorso completo per la prima volta:** 600 s a 5 MWe, comando di carico al passo 2.788 e 3.600 s di osservazione.
  Nessun rollback, nessun limite violato, due processi identici.
- **Potenza finale:** 6,0046 MWe.
- **Giudizio incompleto:** IF97, il riferimento esterno, non ha risolto 5 portate della pompa principale su 288, a 60,
  900, 960, 1.020 e 1.080 s dal comando. Il contratto prevede in questo caso `R4-REFERENCE-GAP`.

## Causa

Il difetto è nella ricerca usata dal giudizio, non nell'impianto. I cinque stati sono del nodo `suction`: acqua quasi
satura, con vapore fra 0,0003% e 0,006% in massa. La ricerca prova una temperatura ogni 0,7 K e riconosce una soluzione
solo se cade fra due prove valide. Qui la soluzione è a 0,03–0,59 K dal confine con il liquido, oltre l'ultima prova valida.

La [diagnosi 75](../diagnostics/R4ReferenceGap/Program.cs) cerca invece fino al confine, con le stesse equazioni IF97:

| Verifica | Risultato |
| --- | --- |
| Cinque stati mancanti | tutti risolti; la pressione dell'impianto differisce di 7–26 Pa |
| Controllo sui 355 stati già risolti | stessa pressione entro 0,15 Pa |
| Portate mancanti | differenza massima 0,30 kg/s su circa 100; verso mai invertito |
| Finestre decisive, ultimi 1.200 s | non toccate: erano già tutte risolte |
| Rapporto massimo | **0,0104**; 0,0105 aggiungendo 0,01 kg/s. Limite 0,1 |
| Giudizio invariato sui dati completati | `HYDRAULIC-MATERIALITY-NOT-DEMONSTRATED` |

[Risultato congelato](../frozen-evidence/r4-reference-gap75/result.txt). È una diagnosi successiva alla misura e non
sostituisce l'esito.

## Da dichiarare comunque

La portata della pompa principale passa da 99 a 195 kg/s fra 900 e 3.600 s e sta ancora salendo alla fine; 19 grandezze
lente su 25 hanno una deriva attiva. Con Exact-V9 la portata arrivava a 234 kg/s. Il contratto riporta queste derive senza
usarle per decidere. L'errore di pressione non le spiega: la causa resta da cercare in R5 e nelle fasi successive.

## Proposta: giudizio 76, senza rieseguire l'impianto

IF97 non entra nell'impianto, quindi i dati della prova 74 restano validi. Il nuovo contratto:

1. corregge solo la ricerca del riferimento, estendendola fino al confine di saturazione;
2. mantiene fasce, finestre, soglie ed esiti;
3. richiede che gli stati già risolti restino uguali e che il collaudo 63 su Exact-V9 resti `CONFIRMED`;
4. rilegge i dati congelati 74 una volta sola.

Il risultato atteso è già noto dalla diagnosi: approvare la proposta significa accettare una correzione del giudizio
decisa dopo la misura. L'alternativa è una quarta prova, che ripeterebbe gli stessi dati perché l'impianto è deterministico.
