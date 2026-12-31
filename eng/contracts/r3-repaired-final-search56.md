# Discesa sotto il criterio nella fascia ufficiale

La prova 55 porta il governor a 29,285% con massimo 936. L'utente ha approvato la discesa sotto 1
restando nella fascia ufficiale, con le regole severe.

## Passo

Parte dal punto finale della prova 55. Ogni passo tiene il governor su un valore fra 29,275% e
29,295% e riduce i residui a zero, al 10% o al 30% di quelli del centro. Modello, pesi e due giri di
passi corda sono quelli della 55.

## Rifinitura

Sotto 50 si rifinisce sui gradini di pressione del risolutore, come nella prova 53, con tre modifiche:

- la portata minima della linea segue il modello della 55, anche per l'effetto dei gradini;
- la pendenza delle pompe è calcolata nel punto di partenza della rifinitura;
- hotwell e feedwater-inventory sono chiusi sulla pressione prevista, perché la loro risposta
  cambia già in pochi kPa.

Provata offline su punti della 55 misurati fra 2,9 e 3,8: previsione fra 0,50 e 0,94.

## Accettazione

- **Passi intermedi:** regole della prova 53, senza il tetto temporaneo di 5.000. Il massimo deve
  scendere, l'energia in eccesso non può superare quella del centro più 1 W, e i tre checkpoint
  devono stare negli intervalli ufficiali, governor compreso.
- **Punto finale:** tutte le soglie della chiusura, invariate: previsione 10%, potenze termiche 2 W,
  pressioni, rami, energia in eccesso, intervalli ufficiali, massimo non oltre 1.
- **Quando:** un candidato che le rispetta tutte è accettato per primo e chiude la prova. Prima serviva
  un'altra iterazione, che dal criterio in giù non ha quasi più nulla da ridurre. Se manca, si esegue
  l'iterazione di chiusura precedente.

Un esito positivo è una radice osservata su tre checkpoint, non la conferma di 100 passi né la
qualifica R3. Nessun seed viene installato.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial56 review
```
