# Ricerca con chiusura termica esatta

La prova 36 non trova candidati accettabili: accanto a un nodo della tabella di outlet
le derivate termiche sono imprecise e il limite di circa 2–3 W respinge ogni passo.

## Chiusura esatta

Al primo checkpoint la potenza netta di ciascun corpo solido è il calore nucleare meno
conduttanza per differenza fra la sua temperatura e quella di outlet data dal
risolutore. Per ogni candidato, anche corretto, le temperature di combustibile e
struttura si scelgono così che le due potenze siano zero. La formula riproduce i 4.928
record delle prove 35 e 36 entro 0,0001 W. Agli altri due checkpoint si prevede solo la
variazione rispetto al primo.

Resta la correzione della prova 36: fino a 20 candidati respinti solo per il limite
termico, al massimo due giri, ora per compensare la variazione fra checkpoint.

## Limiti termici

| Uso | Limite per ogni corpo e checkpoint |
| --- | --- |
| Passi intermedi | **20 W**, fisso |
| Punto finale | **2 W**, in aggiunta al limite relativo al centro delle prove precedenti |

Il limite dei passi intermedi era il valore del centro, almeno 1 W, più 1 W. Il cambio è
stato approvato prima della prova: 20 W sono circa lo 0,0001% del calore nel
combustibile. Nell'iterazione di chiusura si correggono i candidati oltre 2 W.

## Tutto il resto è invariato

Pressioni di hotwell e feedwater-inventory, rami nei checkpoint, inviluppo, margini
delle capacità, base, calcolo del passo, regola del rotore, soglie di previsione del
punto finale, arresti e console sono quelli della prova 36. Partenza e centro del
dominio sono il suo punto finale, uguale a quello della prova 35.

Budget: 18 iterazioni più la chiusura, 95 batch, 13.074 ricette e 39.412 passi runtime.
Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial37 review
```
