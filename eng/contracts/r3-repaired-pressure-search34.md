# Ricerca con pressione limitata in hotwell e feedwater-inventory

La prova 33 raggiunge 77.463, ma con hotwell a 931 kPa ed exhaust a 8,8 kPa. Il
condensatore versa la condensa senza confrontare le due pressioni e nessun
controllo limitava questa grandezza. Questa prova riparte dal miglior punto
ammissibile della prova 30, prima della deriva, e dichiara due limiti.

## Limiti di pressione

| Nodo | Baseline storica | Partenza | Limite |
| --- | ---: | ---: | ---: |
| hotwell | 10,8 kPa | 25,1 kPa | **30 kPa** |
| feedwater-inventory | 17,5 kPa | 28,7 kPa | **35 kPa** |

Sono limiti prudenziali approvati prima della prova, non dati di progetto. Valgono:

- nel calcolo del passo, come vincolo fino al 98% del limite;
- prima della misura: un candidato che li supera non viene misurato;
- nel giudizio, sullo stato iniziale e su tutti e tre i checkpoint, sia per i passi
  intermedi sia per il punto finale.

A ogni passo accettato si registrano le pressioni di tutti i dodici nodi, per
rendere visibile una deriva anche dove non è dichiarato un limite.

## Tutto il resto è invariato

Calcolo del passo, base, recupero, console, accettazione dei passi intermedi, regola
del rotore, soglie del punto finale, budget e arresti sono quelli della prova 33:
al massimo 30 iterazioni più la chiusura, 93 batch, 18.850 ricette e 56.736 passi
runtime. Il dominio è fisso attorno alla nuova partenza.

## Lettura dell'esito

Se i residui scendono entro i limiti, esiste un percorso più credibile verso R3. Se
la ricerca si blocca, il passo successivo è riesaminare nel modello il collegamento
fra exhaust, hotwell e pompa condensato, non allargare i limiti. Una ricerca locale
bloccata non dimostra da sola che un equilibrio non esista.

Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial34 review
```
