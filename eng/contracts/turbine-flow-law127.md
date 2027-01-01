# Documento 127: studio della portata della turbina

**Studio, non qualifica. Proposta approvata dall'utente il 2 gennaio 2027.** Le tre modifiche sono ora un candidato interno ([ADR 0221](../../docs/adr/0221-cone-law-turbine-candidate.md)): riproduce lo studio
nelle cifre riportate, e le versioni 9 e 10 restano identiche bit per bit in cinque prove ciascuna. Le prove dello studio sono state fatte su una copia separata, con la modifica archiviata insieme ai
[risultati](../frozen-evidence/turbine-flow-law127/).

## La causa, corretta

La [revisione 125](m10-final-campaign125-review.md) dice che la legge della turbina non tiene conto della pressione all'ingresso. **Non è esatto.** La legge ne tiene conto, ma la portata usata è la più piccola fra
quella legge e la portata delle valvole. Quando il carico scende vince la valvola: dalla turbina esce esattamente quanto entra e il vapore in più non può andarsene. Così ogni pressione abbastanza alta è un equilibrio.
Vale anche per il punto iniziale a 5 MWe: lì comanda la valvola, e la legge darebbe circa il 2% in più.

## Proposta

Tre modifiche, solo per una nuova versione 11:

1. **Legge di Stodola** al posto di quella per liquidi: portata proporzionale a √(p·ρ·(1−(p scarico/p ingresso)²)). È la forma comune per una turbina a vapore con grande caduta di pressione. Si tara perché nel punto
   a 5 MWe dia la portata attuale: **quel punto resta fermo** nella prova di 120 s, senza cercarne uno nuovo.
2. **Da 100 a 10 m³** ciascuno dei due volumi fra valvola e turbina, con pressione ed energia per chilogrammo invariate. Con 100 m³ la turbina risponde lentamente.
3. **Limite di sicurezza:** portata non oltre il **doppio** di quella delle valvole. In manovra non interviene mai; a valvola chiusa la portata va a zero come oggi. È una scelta numerica, non una legge fisica.

## Risultati

Due manovre 5→6→5 consecutive, soste di 30 minuti:

| | Oggi | Proposta |
| --- | ---: | ---: |
| Valvola a 6 MWe, primo e secondo ciclo | 82% e 57%, non assestata | **42,3% e 42,4%** |
| Valvola tutta aperta nel primo ciclo | 1.120 s | **mai** |
| Valvola tornando a 5 MWe | 55% e 45% | **28,3% e 28,3%** |
| Pressione all'ingresso turbina tornando a 5 MWe | 5,19 e 5,21 MPa | **3,87 e 3,87 MPa** |
| Ritardo per stare entro 0,05 MWe da 6 MWe | 571 s | **0 s** |
| Pompa principale | 98,4–104,4 kg/s | **99,7–100,9 kg/s** |
| Angolo massimo | 0,377 rad | **0,084 rad** |

L'accumulo sparisce e il margine della pompa, oggi molto stretto, torna ampio. I valori della proposta in manovra vengono dalla prova con limite a 1,2 volte: senza alcun limite i risultati sono identici, quindi
lo sono anche a 2.

Comandi del desktop, 300 s:

| | Oggi | Proposta |
| --- | --- | --- |
| Interruttore aperto o scatto del generatore | 3.042 giri/min, turbina pronta | 3.066 giri/min, turbina pronta |
| SCRAM | il generatore perde il sincronismo | resta sincronizzato |
| Arresto della pompa principale | il generatore perde il sincronismo | resta sincronizzato |
| Scatto turbina, scarico verso zero | regolari | regolari |

## Alternative scartate

| Variante | Perché no |
| --- | --- |
| Togliere solo il minimo, senza nuova legge | funziona, ma la valvola a 6 MWe sta al 66% e lascia meno margine |
| Nessun limite sulla portata delle valvole | con l'interruttore aperto il vapore rimasto porta la turbina a 3.301 giri/min: scatta la protezione e non si risincronizza |
| Volumi da 100 m³ | fino a 500 s per assestare la potenza |
| Volumi da 0,5 m³ | il programma si ferma: vapore fuori dal campo della tabella |
| Limite a 1,1 volte | dopo lo SCRAM il generatore scatta a 255 s |

Con limite a 1,5, 2 e 3 volte il comportamento è lo stesso: la scelta di 2 non è critica.

## Che cosa lo studio non dice

- Le soste sono di 30 minuti e i cicli due: non prova le 8 ore né i quattro cicli di P5.
- Non ha controllato i limiti di conservazione passo per passo, che spettano a R3.
- Non risolve lo svuotamento del corpo cilindrico dopo SCRAM e comando manuale, né le pressioni del pozzo caldo in discesa. Vanno rimisurati.
- Il campo resta **5–6 MWe**. Potenze maggiori richiederebbero anche un condensatore più grande e prove proprie.

## Lavoro necessario

La versione 10 e le sessioni salvate restano invariate e rileggibili. La versione 11 nasce come candidato interno:

1. modifica opzionale in `src`, con test propri e prova che versione 9 e 10 non cambiano di un bit;
2. ripetizione della prova dei comandi, R3, R4, P4 e R5, ciascuna con un contratto e una sola esecuzione;
3. revisione e decisione di attivarla come predefinita;
4. P5 ripetuta: la versione 10 aveva impiegato 45 minuti;
5. nuova prova breve dell'interfaccia, poi M11.

Nei contratti propongo di aggiungere il criterio che mancava in P5: **valvola e pressione all'ingresso della turbina devono tornare agli stessi valori a ogni ciclo**. Il controllo di chiusura di M10 confronta
`src` con quello di P5 e smetterà di passare con la prima modifica, come già dichiarato nel [documento 126](m10-closure126.md).
