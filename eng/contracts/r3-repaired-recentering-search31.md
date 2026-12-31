# Ricerca a più passi con base rimisurata

La prova 30 mostra che un passo accoppiato riduce i residui, ma resta predittivo
solo in parte. Questa ricerca avanza a passi verificati: rimisura la base nel
centro, calcola passi accoppiati, li misura e si sposta sul migliore ammissibile.

## Ciclo

Si parte dal miglior punto ammissibile della prova 30. A ogni iterazione:

1. **Base.** Le trenta direzioni sono misurate nei due segni a 0,1 e 0,3 volte la
   maggiore ampiezza ammessa nella prova 28. La colonna usa l'ampiezza minore,
   centrale o altrimenti unilaterale, se concorda entro il 10% con la maggiore.
2. **Passi.** Otto smorzamenti, da 3 a 0,001, e tre frazioni: 1, 0,3 e 0,1. I
   minimi quadrati contengono i 75 residui e le sei potenze termiche. Se un passo
   supera il 90% interno dell'inviluppo, lascia meno del 60% di un margine di
   capacità o attraversa un confine di ramo, quel limite diventa un'uguaglianza.
3. **Previsioni.** Sono scritte prima della misura. Non si misurano candidati fuori
   dominio, su un altro ramo o senza limiti assestati.
4. **Scelta.** Si accetta il candidato ammissibile con il minore massimo osservato.

Baseline storica e centro iniziale devono coincidere con i record precedenti; ogni
nuovo centro deve ripetere integralmente il record del candidato accettato.

## Regola del rotore

`TorqueReferenceAboveRated` indica se il rotore supera la velocità nominale.
All'equilibrio le due velocità coincidono, quindi il segnale può cambiare anche
vicino alla soluzione. Da questa prova il cambio è accettato **solo** se tutti gli
altri controlli e tutte le soglie di previsione sono rispettati. La regola è stata
approvata prima della prova e non cambia i giudizi precedenti. Ogni uso è registrato.

Le altre soglie sono quelle delle prove 25, 27, 29 e 30, senza modifiche.

## Budget, dominio e arresti

- Al massimo 20 iterazioni, 40 batch, 5.802 ricette e 17.486 passi runtime.
- Dominio fisso attorno alla partenza: 0,02 sulle frazioni fluide, 0,5 sui sei
  comandi. Non si sposta con il centro.
- Arresto per radice osservata (massimo ≤1), nessun candidato ammissibile, due
  riduzioni consecutive sotto l'1% o esaurimento delle iterazioni.

La console `R3SearchObservation` esegue la stessa fisica della precedente; cambia
solo il numero di batch ammessi. La rilettura ripercorre l'intera ricerca dai
record congelati e richiede richieste, previsioni e scelte identiche.

Il punto finale non è un equilibrio qualificato: restano revisione, conferme di
100 passi e R3. Nessun seed è installato.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial31 review
```
