# Ultimo tratto sotto il criterio, esecuzione completa

La prova 52 ha misurato un punto con massimo 0,483, poi il programma si è interrotto nella
chiusura: vicino all'equilibrio le portate in serie coincidono, molte direzioni della base si
perdono e la rifinitura richiedeva le temperature dei solidi. I suoi 11 batch restano in
`artifacts/r3-repaired-polish-search52`, senza ricevuta. Qui la rifinitura si salta quando manca
una di quelle direzioni. Nessun'altra regola cambia, quindi i primi 11 batch devono ripetersi
identici.

La prova 51 arriva a 41,488. Nell'ultima iterazione tutti i candidati cambiano
`TorqueReferenceAboveRated` e la regola del rotore li respinge, compreso uno misurato a 4,7.

## Regola del rotore

Tolleranza approvata dall'utente per la prova 52 e qui invariata: nei passi intermedi il cambio del segnale si
ignora se in entrambi i punti, a tutti i checkpoint, il rotore è entro 1e-6 rad/s dalla velocità
nominale. Oltre la tolleranza vale la regola precedente. Le soglie del punto finale non cambiano.

## Gradini di pressione

Il simulatore calcola la pressione dei nodi bifase su una griglia fissa, con passi fra circa 0,001 e
0,003 Pa. Un gradino vale fino a circa 7 unità di residuo. La previsione aggiunge lo scarto fra
pressione risolta e pressione lineare, noto senza misurare, moltiplicato per l'effetto misurato di
1 Pa. L'effetto viene dalla base completa del batch 5 della prova 51; nessun coefficiente è scelto.

Dopo i passi corda, quattro giri di rifinitura partono dai due record misurati con il massimo più
basso, centro compreso, se non supera 50. Una ricerca locale con seme fisso sposta i sette nodi
bifase sulla griglia e le altre direzioni compensano ai minimi quadrati. Si misurano le dieci
previsioni migliori per origine, giudicate come ogni altro candidato.

## Verifica prima della misura

Sui candidati della prova 51 vicini al centro, l'errore sul primo checkpoint scende da 3–7 a circa
0,4–2 per i passi più piccoli. Partendo dai due candidati misurati a 4,7 e 9,2 la rifinitura prevede
1,0 e 0,6. Il secondo e il terzo checkpoint restano meno precisi: decide la misura.

## Partenza e regole invariate

Il punto finale della prova 51, che è anche il centro del dominio con raggio 2%. Modello, pressioni
chiuse, limiti, accettazione, arresti e console sono quelli della prova 51. La fascia di ricerca
del governor resta 28,0–29,30%, solo diagnostica. La fascia ufficiale resta 29,27–29,30%: un
equilibrio fuori da essa non chiude R3. La previsione registrata per la fascia ufficiale non impone
il rientro e non va usata.

Budget: 9 iterazioni e la chiusura, 90 batch, 7.942 ricette e 24.006 passi runtime.
Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial53 review
```
