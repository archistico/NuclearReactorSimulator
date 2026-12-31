# Revisione 98: il punto di equilibrio non è confermato

**Esito: `CANDIDATE-NOT-QUALIFIED`.** Come previsto dal [contratto 97](p3r2-recirculation-repair97.md) il lavoro si è fermato: la qualifica R3 99
non è stata eseguita. Rimedio approvato dall'utente il 1° gennaio 2027.

Dati in `eng/frozen-evidence/r3-balanced-equilibrium98`. La ricerca è durata circa 19 minuti.

| Controllo | Misura | Limite |
| --- | --- | --- |
| Residuo massimo nei passi di controllo | 969,5 | 1 |
| Riscaldamento netto dei solidi | 26 W | 2 W |
| Tre processi identici, impianto sano, intervalli ufficiali | sì | sì |

In 100 passi l'impianto resta nei limiti ufficiali: 5,000 MWe, 100,000 kg/s, livello 0,500. Lo squilibrio è piccolo in valore assoluto, al
massimo circa 770 W in un nodo, ma il punto non è fermo quanto richiesto.

## Causa

La nuova legge è in equilibrio solo se aspirazione e corpo cilindrico hanno la **stessa pressione**. L'acqua ricircolata è già al punto di
ebollizione a quella pressione: l'equilibrio cade quindi esattamente sul confine fra liquido e miscela con vapore.

Sul confine la pressione risponde in modo molto diverso nei due versi, a parità di energia:

| Variazione di massa in `suction` | Variazione di pressione |
| ---: | ---: |
| −1 kg | −164 Pa |
| +1 kg | +101.500 Pa |

La ricerca usa derivate misurate ai due lati del punto, che qui non valgono. Il risultato è rimasto bloccato con `suction` a vapore quasi nullo
(6e-8). Il vecchio punto 71 era fuori dal confine: `suction` stava 973 Pa sopra il corpo cilindrico.

**Errore del progetto 96:** il documento non aveva controllato dove cade l'equilibrio rispetto all'ebollizione. Il modello ridotto dava l'aspirazione
appena sopra il corpo cilindrico perché quest'ultimo stava salendo di pressione; a 5 MWe stabili questo margine scompare.

## Rimedio proposto

Aggiungere alla legge uno scarto fisso di 1.000 Pa:

`ricircolo = max(0, portata della pompa + 1e-5 × (pressione del corpo cilindrico + 1.000 − pressione di aspirazione))`

- **Effetto:** l'aspirazione sta 1 kPa sopra il corpo cilindrico, liquida, quasi come nel punto 71. Lì la ricerca aveva funzionato.
- **Portata attesa:** √(1.001.000/100) = 100,05 kg/s, entro il limite ufficiale di 100,1.
- **Modello ridotto a 6 MWe:** 100,08 kg/s dopo un'ora, nessun vapore, stabilità invariata.
- **Prezzo:** a pompe ferme resta una circolazione di circa 3 kg/s, √(1.000/100), se il ramo della pompa la lascia passare. È lo stesso difetto
  del dislivello scartato nel progetto 96, ma dieci volte più piccolo. Va dichiarato fra i limiti.
- **Incertezza:** 1 kPa dista circa 0,01 kg dal confine. Se una manovra riporta `suction` alla miscela, il passaggio va verificato in R4.

L'alternativa è allargare il limite dei residui. **Non la propongo:** cambierebbe una soglia dopo la misura.

## Stato del codice

- `src` contiene la nuova modalità, provata e **non usata da alcun impianto**.
- Il candidato C4 usa ancora la legge ADR 0082 e il punto 71, quindi conserva la deriva.
- `src` e `tests` sono cambiati: le prove 72–94 si rileggono dall'archivio con `baseline-restore-94`.

## Se approvato

Correggere la legge, aggiornare prove e ADR, ripetere la ricerca come punto 100 con gli stessi limiti e, solo se confermato, eseguire la
qualifica R3 come contratto 101. Un solo tentativo per ciascuna.
