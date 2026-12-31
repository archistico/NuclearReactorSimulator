# Revisione 95: chiusura di P3-R1

**Causa della deriva confermata. Esito proposto per P3-R1: `COHERENT-SLOW-REDISTRIBUTION`.** Approvato dall'utente il 31 dicembre 2026.
Il giudizio 92 resta `INCONCLUSIVE` nella sua registrazione; lo completa una prova nuova con limiti fissati prima.

Dati: [contratto 94](p3r1-drift-confirm94.md), `eng/frozen-evidence/p3r1-drift-confirm94`.

## Risultati

| Parte | Esito | Misura |
| --- | --- | --- |
| 1, origine della variazione | conferma | 4 passi corretti su 6.000 spiegano tutta la variazione di 3,4e-5 kg; negli altri la massa non cambia |
| 2, prova causale | conferma | scarto conservato fra il 100% e il 100,016% per un'ora |

| Scarto nominale in `suction` | Portata a un'ora | Differenza |
| ---: | ---: | ---: |
| −10 kg | 178,0 kg/s | −17,0 |
| −5 kg (contratto 92) | 186,8 kg/s | −8,2 |
| 0 (contratto 92) | 195,0 kg/s | 0 |
| +5 kg (contratto 92) | 202,6 kg/s | +7,6 |
| +10 kg | 209,4 kg/s | +14,4 |

## Causa

Il ricircolo rimette in `suction` la stessa acqua che la pompa preleva, quindi la massa del nodo resta bloccata. Il volume è fisso e pieno di
liquido: quando si scalda, la pressione sale e la pompa spinge più acqua. Nulla riporta quella pressione verso quella del corpo cilindrico.
Più massa bloccata significa più pressione e più portata, in modo ordinato su cinque valori.

## Perché `COHERENT-SLOW-REDISTRIBUTION`

- **ADR 0082** prescrive un ricircolo uguale alla portata della pompa a inizio passo, e il programma lo rispetta a ogni passo registrato.
- **Differenza numerica:** nei pochi passi corretti la portata applicata si scosta da quella di inizio passo al massimo di 0,005 kg/s su oltre
  100. Sposta al più 0,3 grammi nell'ora: non è la causa.
- **ADR 0029** è rispettato: la separazione non crea massa.
- Non ho trovato una regola scritta che vieti alla pressione del liquido di salire da sola.

Coerente con i documenti non significa realistico. In un impianto l'aspirazione è collegata al corpo cilindrico e ne segue la pressione; qui se
ne stacca di 2,8 MPa in un'ora, senza stabilizzarsi. È un limite della legge scelta in ADR 0082.

**Limiti:** un solo livello di potenza, 6 MWe; solo il candidato C4. Exact-V9 mostra la stessa massa bloccata nei dati della prova 63, ma non ha
avuto la prova causale.

## Raccomandazione per P3-R2

**Riparare**, perché la portata non si stabilizza e P4 dovrà valutare manovre che partono da quel circuito. La riparazione non è decisa qui:
propongo prima un documento di progetto, senza modifiche a `src`, che confronti almeno queste strade:

1. **Ricircolo guidato dalla pressione:** l'acqua passa dal corpo cilindrico a `suction` secondo la differenza di pressione. È la strada che
   preferisco, perché dà al nodo il richiamo che manca.
2. **Ricircolo attuale più una correzione** proporzionale alla differenza di pressione. Cambia meno, ma aggiunge un parametro senza origine fisica.
3. **Nessuna riparazione,** con il limite dichiarato e P4 ristretto.

Il documento deve verificare con calcoli che la strada scelta non riporti l'accumulo d'acqua nel corpo cilindrico risolto da ADR 0082 e che resti
stabile con passi di 10 ms. Una riparazione richiederà un'approvazione separata e nuove prove R3, R4 e R5.
