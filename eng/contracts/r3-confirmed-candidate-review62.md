# Revisione della qualifica R3

**Decisione: R3 PASS**, approvata dall'utente il 30 dicembre 2026 a condizione che i controlli fossero
conformi. Il [registro](../r3-confirmed-candidate-review62-decision.json) riporta ogni osservazione.

## Controlli

- **Provenienza:** contratto, alberi, ingressi ed evidenze della
  [qualifica 61](r3-confirmed-candidate-qualification61.md) autentici; giudizio riprodotto.
- **Limiti:** riletti da un secondo programma su 12.000 passi; zero violazioni.
- **Sonda 58:** dieci grandezze identiche in 11.999 passi comuni; la potenza entro un'unità sull'ultima
  cifra binaria, perché i due programmi la leggono in unità diverse.
- **Exact-V9:** 128 impronte su 128 identiche a quelle di Requalification 1 e 2. Serve perché da allora
  erano cambiati altri file di `src` e il confronto della qualifica 61 usa lo stesso codice da entrambe
  le parti.
- **Codice:** un solo file di `src` cambiato rispetto all'archivio; tolto il nuovo metodo, coincide.
  Nessun altro file del prodotto usa il candidato.
- **Regressioni:** 1.411 test superati, zero falliti; evidenze correnti conformi.

Alla prima esecuzione il confronto con la sonda 58 chiedeva l'identità anche per la potenza e ha bloccato
la revisione. La differenza massima è 8,9e-16 MWe. Il controllo è stato precisato dopo averla spiegata.

## Accettato esplicitamente

1. Il punto iniziale cambia insieme alla chiusura; Requalification 2 cambiava solo la chiusura.
2. I 75 residui diagnostici non sono limitati da questa prova. Nella sonda 58 arrivano a 6,89.
3. L'esito era già atteso dalla sonda 58: è una conferma, non una previsione alla cieca.

## Che cosa autorizza

Il PASS vale per 120 s a 5 MWe costanti. Consente di pianificare R4, non di eseguirlo. Exact-V9 resta il
modello del desktop e M10 resta aperto.

```powershell
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll review62 review
```
