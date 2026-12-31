# Chiusura esatta delle pressioni e governor allargato

La prova 42 si arresta perché feedwater-inventory passa fra due formule del liquido che
differiscono di 500–800 Pa. Il passo lineare non vede il salto; da solo spiega oltre il
99% di errori di circa un milione sui bilanci di hotwell e feedwater-inventory.

## Chiusura delle pressioni

Per ogni candidato, anche corda, la pressione iniziale risolta di hotwell e
feedwater-inventory deve coincidere entro 0,01 Pa con quella prevista linearmente
dall'origine del passo. Si corregge la sola massa relativa del nodo, al più di 5e-6. Le
pendenze usano le ampiezze della base misurata, sul ramo del centro. Se la pressione
prevista cade nel vuoto fra le due formule, il candidato non si misura.

## Governor

Fascia di ricerca 28,0–29,30%, approvata prima della prova e solo diagnostica. La fascia
ufficiale resta 29,27–29,30%; ogni candidato registra se vi rientra e ogni iterazione la
previsione corrispondente. Un equilibrio fuori dalla fascia ufficiale non chiude R3.

## Partenze e regola

Le stesse cinque della prova 42, con la stessa regola: fra le partenze con almeno un
candidato misurato accettabile, la minore previsione certificata ad ampiezza 300. Le
ampiezze dei passi sono 3, 10, 30, 100, 300 e 1000.

## Tutto il resto è invariato

Finestra di pressione da 12,5 kPa, derivate, varianti held e switched, passi corda,
surplus che non può crescere, 20 W intermedi e 2 W finali, regola del rotore, metà del
calo previsto, soglie finali, arresti e console sono quelli della prova 42. Il centro del
dominio è il punto finale della prova 41.

Budget: cinque partenze, 13 iterazioni e la chiusura, 95 batch, 12.048 ricette e 36.334
passi runtime. Nessun seed, conferma di 100 passi o qualifica R3 è oggetto della prova.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial43 review
```
