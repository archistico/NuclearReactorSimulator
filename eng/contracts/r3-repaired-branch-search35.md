# Ricerca con suction sul ramo vicino al confine

La prova 34 si ferma a 347.812 accanto a un gradino di circa 758 Pa del risolutore
C4 in suction. Al suo punto finale suction parte da `C2LiquidTablePrefix` ma passa a
`C2NearBoundaryLiquidPrefix` al terzo checkpoint. Il controllo dei rami guardava solo
lo stato iniziale.

## Partenza

Si modifica soltanto la massa di suction, di 2–7 milionesimi, fino a entrare nel ramo
vicino al confine con una pressione scelta. Cinque punti: la pressione del riferimento
e scarti di −400, −200, +200 e +400 Pa. Le coordinate esatte sono nel contratto.

Il primo batch misura i cinque punti insieme alla baseline storica e al riferimento,
che devono riprodurre i record della prova 34. Parte la ricerca dal punto con il
massimo misurato più basso fra quelli che rispettano guardie, limiti termici,
inviluppo, pressioni e rami. Il massimo può essere più alto del riferimento. Se
nessuno è conforme, la prova termina senza ricerca.

## Controllo dei rami

Tutti i dodici nodi devono conservare il ramo dello stato iniziale nei tre
checkpoint. La regola vale per partenza, campioni della base, passi intermedi e punto
finale. È una regola più severa di quella della prova 34.

## Tutto il resto è invariato

Hotwell resta entro 30 kPa e feedwater-inventory entro 35 kPa. Calcolo del passo,
base, recupero, console, accettazione, regola del rotore, soglie finali e arresti
sono quelli della prova 34. Il dominio è fisso attorno al punto finale della 34.

Budget: un batch di partenza, al massimo 30 iterazioni più la chiusura, 94 batch,
18.862 ricette e 56.774 passi runtime.

## Lettura dell'esito

Un nuovo arresto sullo stesso gradino, visto dall'altro lato, indicherebbe che
l'equilibrio cade nella discontinuità: servirebbe allora rendere continuo il
risolutore C4, in un'attività separata su `src`. Altri arresti non dimostrano che un
equilibrio non esista.

Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial35 review
```
