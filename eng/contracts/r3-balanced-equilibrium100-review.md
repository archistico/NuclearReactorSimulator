# Revisione 100: punto quasi stazionario, non confermato

**Esito: `CANDIDATE-NOT-QUALIFIED`.** La ricerca unica prevista dal [contratto 100](r3-balanced-equilibrium100.md) è finita e il lavoro si è
fermato. R3 non è stato ripetuto. Proposta approvata dall'utente il 1° gennaio 2027. Dati in `eng/frozen-evidence/r3-balanced-equilibrium100`.

| Controllo | Prova 98 | Prova 100 | Limite |
| --- | ---: | ---: | ---: |
| Residuo massimo nei passi di controllo | 969,5 | 9,56 | 1 |
| Riscaldamento netto dei solidi | 26 W | 0,16 W | 2 W |
| Tre processi identici, impianto sano, intervalli ufficiali | sì | sì | sì |

## Che cosa dicono i dati

- **Lo scarto di 1 kPa funziona:** `suction` resta liquida, 1.000 Pa sopra il corpo cilindrico, e la portata è 100,050 kg/s come previsto.
- **Resta uno squilibrio piccolo e costante,** soprattutto nel nodo `steam`: al massimo circa 9 W e 0,000005 kg/s. Non è rumore: il segno della
  massa non cambia in 100 passi. Nel punto 71 era meno di 1 W.
- **La ricerca si è bloccata presto:** dalla seconda iterazione in poi non ha più migliorato con le derivate, poi ha guadagnato poco con i tentativi casuali.
  Accetta solo mosse che riducono il residuo peggiore, e può fermarsi anche se un punto migliore esiste.
- **Non provato:** che un punto entro il limite esista. Il punto 71, con la legge precedente, partiva da un residuo simile ed era arrivato a 0,95.

I limiti non cambiano. Valgono per il punto di partenza; la qualifica R3 usa limiti propri, che in questi 100 passi sono rispettati per
potenza, portata, livello e regolatore.

## Proposta: contratto 101

Riprendere la ricerca dal punto 100 con gli stessi limiti e un metodo migliore, deciso ora:

1. accettare mosse che riducono la somma dei quadrati dei residui, e solo alla fine il residuo peggiore;
2. ricalcolare le derivate con quattro ampiezze, da 1e-9 a 1e-6, e scegliere la mossa migliore misurata;
3. usare insieme i passi da 1 a 100 già nella parte con derivate, non solo in quella casuale;
4. durata massima 30 minuti, un solo tentativo.

Se il punto è confermato, il candidato adotta legge e punto e si esegue la qualifica R3 come contratto 102. Se fallisce ancora, propongo di
tornare al progetto invece di insistere con altre ricerche.

## Stato del codice

La nuova modalità, con lo scarto, è in `src` ma nessun impianto la usa. Candidato C4, Exact-V9 e desktop non cambiano.
