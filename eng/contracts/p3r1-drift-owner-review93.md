# Revisione 93: P3-R1, causa della deriva a 6 MWe

**Esito formale: `INCONCLUSIVE`.** Quattro parti su cinque confermano l'ipotesi. E non supera uno dei suoi limiti, quindi P3-R1 non è chiuso.
Il limite era stato fissato prima della misura e non viene cambiato. In attesa di approvazione dell'utente.

Dati: [contratto 92](p3r1-drift-owner92.md), `eng/frozen-evidence/p3r1-drift-owner92`. Candidato C4, da 900 a 3.600 s dopo il comando di carico.

| Parte | Esito | Misura |
| --- | --- | --- |
| A, massa di `suction` | conferma | 7.503,40 kg, identica in 88 stati registrati |
| B, pressione da massa ed energia | conferma | C4 ridà i valori registrati; salita di 3,083 MPa con C4 e 3,081 con IF97 |
| C, origine della portata | conferma | portata +96,0 kg/s: +210,9 dalla pressione di `suction`, −114,9 da quella di `pressure`, 0 dalla spinta della pompa |
| D, ripetizione | conferma | 61 minuti su 61 identici alla prova 74; energia di `suction` ricostruita entro 2e-10 |
| E, massa diversa | **non conferma** | scarto conservato entro 3,4e-5 kg invece di 1e-6; portata finale entro i limiti |

## Che cosa mostra E

| Corsa | Scarto iniziale | Scarto finale | Portata finale | Pressione finale di `suction` |
| --- | ---: | ---: | ---: | ---: |
| uguale | 0 | 0 | 195,0 kg/s | 9,44 MPa |
| più acqua | +5 kg | +4,999966 kg | 202,6 kg/s | 9,74 MPa |
| meno acqua | −5 kg | −5 kg | 186,8 kg/s | 9,13 MPa |

- **La variazione è unica:** avviene nel primo minuto della corsa con più acqua, poi la massa resta identica fino alla fine.
- **Non si vede un richiamo:** dopo un'ora resta il 99,9993% dello scarto, e la portata si sposta nel verso previsto. Il piano 91 riteneva falsa
  l'ipotesi se lo scarto si fosse riassorbito, e questo non è accaduto.
- **Origine della variazione: non provata.** Spiegazione possibile dal codice: in alcuni passi il programma applica una portata della pompa
  corretta, mentre il ricircolo usa quella precedente alla correzione. Le corse non registrano quale passo sia stato corretto.
- **Il mio limite era troppo stretto** per distinguere una massa bloccata da un piccolo scambio numerico. Lo dico dopo aver visto i dati, quindi
  non basta a promuovere l'esito: serve una prova nuova.

## Che cosa si può già dire

- **Energia:** nell'intervallo entrano 109,88 GJ dal reattore e 0,91 dalle pompe; escono 89,44 al condensatore e 17,75 alla turbina. Restano
  3,60 GJ, di cui 3,32 nel fluido. Gli altri 0,28 non sono attribuiti, perché i corpi solidi non sono stati registrati.
- **Riscaldamento di `suction`:** l'acqua che arriva porta in media 202 J/kg più di quella che esce. In 45 minuti sono 82 MJ e 3,2 °C.
- **Acqua:** `feedwater-inventory` perde 1.863 kg; `outlet` ne guadagna 1.349 e il resto va quasi tutto nei nodi del vapore.
- **Regole scritte:** ricircolo e portata della pompa mostrati dal programma sono uguali a ogni passo e la separazione non crea massa. Il controllo
  riguarda le portate mostrate, non quelle eventualmente corrette: per ADR 0082 va completato.
- **Limiti:** un solo punto, 6 MWe, e il solo candidato C4.

Due avvii precedenti si erano fermati per difetti dello strumento, prima di produrre un esito; sono descritti nel contratto.

## Proposta: contratto 94

1. **Origine della variazione:** ripetere la corsa con 5 kg in più fino al primo minuto, registrando a ogni passo la portata applicata e se è
   stata corretta. Conferma se i passi corretti spiegano i 3,4e-5 kg entro l'1%.
2. **Nuova prova causale:** due corse complete con un'ampiezza mai usata, 10 kg in più e 10 in meno. Limiti fissati ora: scarto conservato
   almeno al 99,9% a ogni minuto e portata finale spostata di almeno 4 kg/s nel verso previsto.
3. **Regola ADR 0082:** confronto fra ricircolo e portata applicata a ogni passo. Una differenza va riportata come violazione numerica, con la
   sua dimensione, distinta dal comportamento generale.

Se 1 e 2 confermano, la causa è provata e la revisione successiva assegna l'esito. Altrimenti P3-R1 resta inconcludente. `src` e `tests` non
cambiano. La decisione se riparare resta a P3-R2.
