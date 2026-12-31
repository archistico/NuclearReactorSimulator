# Ricerca con passo orientato al massimo

La prova 32 si ferma a 775.717 perché i minimi quadrati riducono la somma dei
residui, mentre il criterio guarda il massimo. Questa prova riprende da quel punto
finale e cambia **solo il calcolo del passo e la misura della base**. Limiti
fisici, accettazione dei passi intermedi, regola del rotore e soglie del punto
finale restano quelli della prova 32.

## Calcolo del passo

- **Ripesatura di Lawson.** Il peso di ogni residuo è moltiplicato a ogni giro per
  il suo valore previsto: il passo si sposta dalla minima somma dei quadrati verso
  il minimo massimo. Si usano 0, 8 e 40 giri.
- **Vincoli rilasciabili.** Un limite superato diventa un'uguaglianza di peso 10.000
  e viene rilasciato, al massimo quattro volte, se il passo se ne allontana. Nelle
  prove 31 e 32 restava attivo anche quando non serviva più.
- Si usa il giro con il minore massimo previsto fra quelli che rispettano tutti i
  limiti. Se nessuno li rispetta, il passo non viene misurato.

Sette smorzamenti, da 1 a 0,01, e tre frazioni, 1, 0,4 e 0,1, danno al massimo 63
candidati per iterazione. Il calcolo è stato provato offline sulla base congelata
nella chiusura della prova 32, senza nuove misure.

## Base e recupero

La base ordinaria usa ancora 0,1 e 0,3 volte l'ampiezza della prova 28. Le sole
direzioni senza una colonna accettata sono rimisurate in un batch aggiuntivo a
0,01 e 0,03 volte, con lo stesso criterio di concordanza del 10%.

## Console

`R3WideSearchObservation` esegue la stessa fisica della precedente. Il centro
ammette comandi iniziali fino a 0,5 invece di 0,05, perché la partenza è già a
0,066; le frazioni fluide restano entro 0,05. Un primo avvio è stato respinto per
questo motivo prima di ogni misura e il contratto è stato rigenerato.

## Budget e arresti

- Al massimo 30 iterazioni più quella di chiusura: 93 batch, 18.850 ricette e
  56.736 passi runtime. È un limite superiore, non una previsione.
- Dominio fisso attorno alla nuova partenza: 0,02 sui fluidi, 0,5 sui comandi.
- Arresti della prova 32: massimo ≤1, nessun candidato accettabile, tre riduzioni
  consecutive sotto lo 0,5% o esaurimento delle iterazioni.

Richieste e previsioni di ogni batch precedono la misura. La rilettura ripercorre
l'intera ricerca. Il risultato non è un equilibrio qualificato, un seed o una
conferma di 100 passi.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial33 review
```
