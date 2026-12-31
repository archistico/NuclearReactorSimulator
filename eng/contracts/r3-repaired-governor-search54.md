# Governor verso la fascia ufficiale

La prova 53 trova un punto con massimo 0,483 e governor a 28,550%. La fascia ufficiale è
29,27–29,30%. Qui il governor sale a passi imposti; la discesa finale è oggetto di una prova successiva.

## Autorizzazione

L'utente ha approvato che il massimo salga temporaneamente fino a 5.000 durante il percorso.
Il criterio finale resta 1 dentro la fascia ufficiale.

## Partenza diversa dalla proposta

La proposta indicava il punto a 0,483. Lì le portate in serie coincidono e la base conserva solo 4
direzioni su 30. La partenza è quindi il terzo centro della prova 51, massimo 5.139,652 e governor
28,577%, sulla stessa discesa, dove le direzioni sono 30. La base di misura non cambia.

## Passo

Ogni passo impone il governor richiesto, fino a 29,285%, e risolve ai minimi quadrati pesati:
residui ridotti a una frazione di quelli del centro, 5 MWe, livello 0,5, portata pompe fra 99,95 e
100,05 kg/s, potenze termiche nulle, pressioni di hotwell e feedwater-inventory verso 20 kPa.
Una frazione dei residui resta apposta: tiene separate le portate in serie e utilizzabile la base.
Legge delle pompe, chiusura delle pressioni e chiusura termica sono quelle precedenti; la
correzione massima della chiusura è dieci volte più ampia. Due giri di passi corda ripetono il
passo dal miglior candidato misurato di ogni valore di governor.

## Accettazione

Valgono tutti i limiti fisici della prova 53. In più: massimo non oltre 5.000, governor più alto di
almeno 0,02 punti a tutti i checkpoint, energia in eccesso non oltre quella della partenza più 1 W.
Quest'ultima era confrontata con ogni centro; qui segue lo stesso tetto del massimo. Si accetta il
governor più alto, poi il massimo più basso.

Arresti: governor arrivato ad almeno 29,2725% a tutti i checkpoint, nessun candidato accettabile, budget.

## Dominio

Il raggio resta 2%, limite fisso della console. Il centro del dominio è la partenza con massa ed
energia di control-out e ingresso turbina spostate di +0,012, metà del percorso previsto.

## Verifica prima della misura

È solo lineare: per +0,1 punti il massimo previsto resta circa 4.300, con pressione di ingresso
turbina +13 kPa. Per passi più ampi la previsione peggiora: decide la misura.

Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial54 review
```
