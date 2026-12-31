# Ricerca con correzione dell'errore termico misurato

La prova 35 si ferma a 149.557 perché il limite termico respinge tutti i candidati.
Per 30 di essi è l'unico controllo fallito. I residui seguono la previsione, ma le
potenze termiche nette, differenze fra flussi fino a circa 24 MW, sbagliano di decine
o centinaia di watt.

## Correzione

Si parte dal punto finale della prova 35. Dopo la misura dei candidati, si scelgono
quelli respinti soltanto dal limite termico, al massimo 20, dal massimo misurato più
basso. Per ciascuno un piccolo passo aggiuntivo, calcolato nella stessa base misurata,
porta a zero le sei potenze osservate mantenendo residui e inviluppo. Il candidato
corretto viene rimisurato. Se fallisce ancora solo per il limite termico, si corregge
una seconda volta; i giri sono al massimo due.

La nuova previsione è scritta prima della misura. È quella lineare originale più la
correzione; solo le sei voci termiche comprendono l'errore già osservato. Le soglie
sui residui giudicano quindi ancora la previsione lineare completa dal centro.

## Tutto il resto è invariato

Il limite termico non cambia: massimo fra valore del centro e 1 W, più 1 W. Restano
invariati anche pressioni di hotwell e feedwater-inventory, controllo dei rami nei
checkpoint, base, calcolo del passo, accettazione, regola del rotore, soglie finali,
arresti e console. Il dominio è fisso attorno al punto finale della prova 35.

La console ammette 99 batch. Con due batch in più per iterazione, il budget è di 18
iterazioni più la chiusura: 95 batch, 13.074 ricette e 39.412 passi runtime.

## Lettura dell'esito

La prova misura quanto dell'arresto dipendeva dalla previsione termica. Un nuovo
arresto non dimostra che un equilibrio non esista. Nessun seed, conferma di 100 passi
o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial36 review
```
