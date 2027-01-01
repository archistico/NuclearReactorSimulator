# Contratto 113: P4, manovra 5→6→5 MWe

Approvato dall'utente il 1° gennaio 2027 con il [documento 112](p4-pressure-hold-design112.md), prima dell'esecuzione. Con la stessa approvazione sono
superate le revisioni [R3 109](r3-confirmed-candidate-review109.md), [R4 110](r4-materiality-recheck110-review.md) e [R5 111](r5-vr2-reentry111-review.md).

## Manovra

1. 600 s a 5 MWe.
2. Dieci comandi da +0,1 MWe. Prima di ciascuno il reattore raggiunge la potenza termica corrispondente, entro 0,25 MW e al massimo in 60 s; dopo
   ciascuno passano 60 s. Seguono 5.400 s a 6 MWe dall'ultimo comando.
3. Dieci comandi da −0,1 MWe con la stessa regola, poi 3.600 s a 5 MWe.

**Ripresa:** 1.800 s dopo l'ultimo comando di salita, mentre la pressione si muove ancora, un secondo motore con un risolutore nuovo parte dallo stato
raggiunto e completa da solo la manovra. Le sue registrazioni devono essere identiche. Autorità e obiettivo della supervisione vengono richiesti di nuovo. Lo
stato passa in memoria: la prova non riguarda il salvataggio su file.

## Criteri

Sono quelli del documento 112, senza il ritorno della valvola al valore iniziale. Precisazioni fissate qui:

- la variazione di pressione e di livello è il massimo meno il minimo negli ultimi 1.200 s, non solo la differenza fra inizio e fine;
- la pressione è quella del corpo cilindrico;
- sono zero anche i contatori idraulici di R3 (ritorni indietro e ripieghi);
- posizione della valvola, vapore all'aspirazione della pompa e drenaggio dell'umidità si riferiscono, ma non decidono.

Un solo tentativo in due processi; nessuna soglia cambia dopo la misura. L'esito è `P4-PASS-PENDING-REVIEW` oppure `P4-BLOCKING` con l'elenco dei criteri mancati.
In questo secondo caso ci si ferma e si riferisce.

## Collaudo prima della prova

Il giudizio respinge un difetto alla volta su una manovra inventata. Il registratore è provato su Exact-V9 in versione breve, che non dice nulla sul candidato:
deve risultare fuori sincronismo, ma con una ripresa identica.

```powershell
dotnet build NuclearReactorSimulator.sln -c Release
dotnet build eng/diagnostics/P4Manoeuvre -c Release
$p4 = "eng/diagnostics/P4Manoeuvre/bin/Release/net10.0/P4Manoeuvre.dll"
dotnet $p4 fixtures
dotnet $p4 ready      # controlla tutto senza avviare l'impianto
dotnet $p4 execute    # una volta sola
dotnet $p4 freeze
dotnet $p4 review
```
