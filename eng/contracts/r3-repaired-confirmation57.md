# Conferma di 100 passi del punto della prova 56

La prova 56 osserva una radice nella fascia ufficiale: massimo 0,366, governor 29,285%, tre
checkpoint. Qui lo stesso punto, senza alcuna modifica, percorre 100 passi Running da 10 ms.

## Esecuzione

Tre esecuzioni in tre processi separati, ciascuna con una ricetta nuova. Nessun ingresso, correzione
o assestamento aggiunto. La console è quella della ricerca, con i passi da 2 a 100 aggiunti in coda.

## Criteri, fissati prima della misura

- **Identità:** i primi tre checkpoint sono quelli della prova 56; le tre esecuzioni coincidono in
  ogni valore registrato e nell'impronta dello stato.
- **Residui:** massimo assoluto non oltre 1 ai checkpoint preparatori e ai passi 1, 2, 5, 10, 20,
  50 e 100. È il campionamento del piano di ricostruzione.
- **Ogni passo:** impianto sano, senza scatti, interruttore chiuso, nessun rollback, massa ed energia
  chiuse; potenza, portata pompe, livello e governor negli intervalli ufficiali.

Il massimo dei residui è riportato a tutti i passi, anche dove non decide. I bilanci sono
ricalcolati offline a ogni passo.

Esito `CANDIDATE-CONFIRMED-100-STEPS` se tutto è rispettato, altrimenti `CANDIDATE-NOT-QUALIFIED`.
Un esito negativo si conserva: non autorizza tarature, soglie diverse o assestamenti più lunghi.

## Verifica prima della misura

Console e giudizio sono stati provati sulla ricetta storica in una cartella temporanea: 100 passi,
102 checkpoint con bilanci verificati, esito negativo come atteso. Il punto della 56 non è stato
eseguito oltre i suoi tre checkpoint prima di fissare i criteri.

## Limiti

Un secondo simulato, non i 120 s di R3. La ricetta cambia anche popolazione neutronica, temperature
dei solidi e tre bias: il vecchio piano ammetteva solo variazioni dei fluidi. Un esito positivo non
autorizza l'integrazione, che richiede un contratto proprio. Nessun seed viene installato.

## Comandi

```powershell
dotnet build eng/diagnostics/R3ConfirmationObservation -c Release
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial57 review
```
