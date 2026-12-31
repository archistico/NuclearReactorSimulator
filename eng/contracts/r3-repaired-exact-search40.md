# Ricerca con passo esatto certificato

La prova 39 si ferma a 66.173 perché il calcolo approssimato del passo propone aumenti
del massimo dove una riduzione esiste. Offline, il freno principale risulta l'obbligo
che expansion sia la portata in serie minore.

## Passo

Ogni passo è la soluzione di un programma lineare: il più piccolo massimo previsto dei
75 residui e del surplus globale scalato, con tutti i limiti lineari. Le temperature dei
solidi sono eliminate con la chiusura esatta. Si usa solo una soluzione con certificato
primale e duale; se manca, l'ampiezza si riduce al 90%, 80% e 70%, poi il passo si
scarta. Sei ampiezze: 0,3, 1, 3, 10, 30 e 100 volte l'unità di ciascuna direzione.
Per ciascuna due varianti:

- **held** conserva l'elemento limitante del centro, con almeno il 10% dei margini;
- **free** non pone vincoli sull'ordine delle portate.

Ogni passo si misura intero, al 40% e al 10%.

## Elemento limitante

Per questa sola ricerca diagnostica qualunque elemento in serie può essere limitante, in
ogni checkpoint, nei passi intermedi e nel punto finale. A residuo zero le quattro
portate coincidono. Un campione della base si usa solo se ha gli stessi elementi
limitanti del centro: così nessuna derivata mescola i due lati di un cambio. La base si
rimisura dopo ogni passo. La modifica è stata approvata prima della prova.

## Governor

Torna alla fascia ufficiale 29,27–29,30%, con la stessa distanza di sicurezza.

## Tutto il resto è invariato

Surplus che non può crescere, 20 W intermedi e 2 W finali, correzione termica, pressioni
di hotwell e feedwater-inventory, rami nei checkpoint, 50% della distanza dai rami,
regola del rotore, soglie sugli errori di previsione del punto finale, arresti e console
sono quelli della prova 39. Partenza e centro del dominio sono il suo punto finale.

Budget: 18 iterazioni più la chiusura, 95 batch, 12.048 ricette e 36.334 passi runtime.
Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial40 review
```

## Tentativo interrotto

Una prima esecuzione si è fermata dopo due batch, prima di giudicare i candidati: nella
policy mancava un valore letto dal giudizio comune. Contratto, codice e misure di quel
tentativo restano in `artifacts/r3-repaired-exact-search40-aborted1/` e non sono usati.
La correzione ripristina il valore, che qui non decide nulla, e aggiunge una fixture sul
giudizio completo. Regole, soglie e passi non cambiano.
