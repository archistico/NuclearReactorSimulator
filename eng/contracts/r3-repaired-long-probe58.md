# Sonda diagnostica di 120 secondi

La prova 57 conferma il punto per 100 passi. Qui lo stesso punto percorre 12.000 passi da 10 ms,
cioè 120 s simulati, senza ingressi, correzioni o tarature. Serve a scoprire una deriva prima di
modificare il codice di produzione.

**Non è la prova ufficiale di R3.** Quella va eseguita sul candidato integrato, con equivalenza della
baseline e ripetizione deterministica. Questa sonda non la sostituisce e non chiude R3.

## Criteri, fissati prima della misura

Sono i limiti per passo della qualifica breve R3, invariati:

- potenza 4,99–5,01 MWe, pompe 99,9–100,1 kg/s, livello 0,49–0,51, governor 29,27–29,30%;
- valori finiti, nessuno scatto, interruttore chiuso, drenaggio dell'umidità sopra zero;
- nessun rollback, commit di ripiego o non sicuro, disaccordo di ramo non previsto;
- trasferimento 1e-8 kg/s, energia dello stadio 1e-3 W, massa 1e-6 kg, energia 1e-2 J,
  bilancio di massa 1e-8 kg/s, bilancio di potenza 1e-3 W.

I residui sono riportati a ogni passo rispetto a 1, ma non decidono: la qualifica R3 non li limita.
I primi 100 passi devono coincidere con la prova 57 per residui e impronta dello stato.

Esito `PROBE-MEETS-GATE-LIMITS-120-S` se ogni passo rispetta ogni limite, altrimenti
`PROBE-OUTSIDE-GATE-LIMITS`. La sonda continua fino in fondo anche dopo una violazione.

## Verifica prima della misura

Console e giudizio sono stati provati sulla ricetta storica in una cartella temporanea: 12.000 passi,
esce dalla fascia delle pompe al passo 22, del governor al 229 e della potenza al 562. Il punto
confermato non è stato eseguito oltre 100 passi prima di fissare i criteri.

## Decisione dell'utente per l'integrazione

L'utente ha ammesso che il futuro candidato integrato cambi anche popolazione neutronica,
temperature di combustibile e struttura, valvola di controllo e pompe di condensato e alimento, che
il vecchio piano teneva fisse. L'integrazione richiede comunque un contratto proprio.

## Comandi

```powershell
dotnet build eng/diagnostics/R3LongObservation -c Release
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial58 review
```
