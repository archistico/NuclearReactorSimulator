# Ricerca con passi accettati sulla riduzione misurata

La prova 31 si ferma perché la soglia di previsione del 10% respinge passi che
riducono davvero i residui entro tutti i limiti fisici. Questa prova riprende dal
suo punto finale e distingue i passi intermedi dal punto finale. Il criterio è
stato approvato prima della prova; i giudizi precedenti non cambiano.

## Passi intermedi

Si accetta il candidato con il minore massimo osservato fra quelli che rispettano
tutte le condizioni seguenti:

- pressioni iniziali identiche a quelle risolte offline e rami del centro;
- salute, inviluppo, fasi e regimi conservati;
- limiti termici della prova 25: non oltre il centro, o 1 W, più 1 W di tolleranza;
- expansion limitante e almeno metà di ogni margine di capacità;
- riduzione del massimo pari ad almeno metà di quella prevista.

Gli errori di previsione sono registrati ma non respingono il passo, perché la base
viene rimisurata subito dopo. Il cambio di riferimento del rotore resta ammesso
solo se tutte le soglie di previsione sono rispettate, anche nei passi intermedi.

## Punto finale

Dopo l'arresto si esegue una sola iterazione di chiusura, con base e candidati
nuovi. Diventa punto finale solo un candidato conforme a **tutte** le soglie delle
prove 25–31. Se manca, l'esito dichiara che il punto finale non le soddisfa.

## Ciclo, budget e arresti

Base, vincoli del passo, dominio e console sono quelli della prova 31. Le frazioni
sono 1, 0,5, 0,25 e 0,1, con gli stessi otto smorzamenti.

- Al massimo 25 iterazioni più quella di chiusura: 52 batch, 7.958 ricette e
  23.978 passi runtime.
- Dominio fisso attorno alla nuova partenza: 0,02 sui fluidi, 0,5 sui comandi.
- Arresto per massimo ≤1, nessun candidato accettabile, tre riduzioni consecutive
  sotto lo 0,5% o esaurimento delle iterazioni.

Richieste e previsioni di ogni batch precedono la misura. La rilettura ripercorre
l'intera ricerca dai record congelati. Il risultato non è un equilibrio
qualificato, un seed o una conferma di 100 passi.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial32 review
```
