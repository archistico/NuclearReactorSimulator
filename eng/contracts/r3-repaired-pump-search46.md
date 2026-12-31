# Legge delle pompe nel calcolo del passo

Le prove 44 e 45 si fermano perché il modello lineare ignora la curvatura delle portate
delle pompe di condensato e alimento. L'errore cresce con il quadrato del passo.

## Modello

La portata di ogni pompa segue la legge già presente nel runtime: radice di (pressione in
ingresso − pressione in uscita + spinta × velocità²) / resistenza. Al modello lineare si
aggiunge la differenza fra questa legge e la sua tangente nel centro.

- L'effetto di 1 kg/s su ogni residuo è la derivata già misurata della velocità della pompa,
  divisa per la derivata della portata rispetto alla stessa velocità. Nessun coefficiente è
  stimato.
- Il passo si ricalcola quattro volte, con la legge linearizzata nel passo precedente. Si
  tiene il passo con la previsione migliore secondo la legge completa.
- La prova 45 aveva escluso l'effetto della velocità perché leggevo la colonna della valvola
  di controllo al posto di quella della pompa di condensato. Con la colonna corretta la
  velocità migliora l'accordo ed è inclusa.

## Verifica prima della prova

Sui candidati già misurati, esclusi i passi corda, l'errore mediano sul massimo previsto passa
da 4.129 a 20 nella prova 44 (123 candidati) e da 5.559 a 36 nella prova 45 (66 candidati).

## Ampiezze

La compensazione della curvatura vale a passo intero. Le frazioni 0,4 e 0,1 non si usano più.
Le ampiezze diventano 18, da 0,1 a 1000. Il numero massimo di candidati resta uguale.

## Accettazione dei passi intermedi

Si accetta il candidato con il massimo misurato più basso che soddisfa almeno una regola:
calo misurato di almeno lo 0,5%, oppure almeno metà del calo previsto. L'utente ha approvato
la regola prima della prova. Tutti i limiti fisici e le soglie finali restano invariati.

## Partenza, governor e resto

Il punto finale della prova 44, massimo 59.819,938, è l'unica partenza e il centro del
dominio. La fascia di ricerca del governor resta 28,0–29,30%, solo diagnostica. La fascia
ufficiale resta 29,27–29,30%: un equilibrio fuori da essa non chiude R3. Scambio
stop-expansion, chiusura delle pressioni, passi corda, limiti, arresti e console sono quelli
della prova 45.

Budget: 18 iterazioni e la chiusura, 95 batch, 12.048 ricette e 36.334 passi runtime.
Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial46 review
```
