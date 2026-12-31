# Proposte con la coppia di suction misurata

La prova 26 spiega lo scarto operativo della prova 25: le colonne separate di
massa ed energia di suction appartengono a rami diversi del risolutore C4. Questa
prova sostituisce la loro somma con la coppia misurata e verifica nuove proposte.

## Che cosa cambia rispetto alla prova 25

- La colonna `suction:mass`, misurata sul ramo vicino al confine, esce dal modello.
- Entra `suction:pair`, massa ed energia con la stessa frazione, dalle risposte
  della prova 26 a +5e-7 e +1e-6. La sonda respinta a +2e-6 non è usata.
- La riserva iniziale resta la stessa: coppia fissata a +1e-6 nel passo completo.
  `suction:energy` è libera fra 0 e +1e-6 e resta sul ramo tabella.
- I dodici nodi iniziali di ogni proposta devono restare sul ramo del risolutore
  occupato dal centro. Il controllo è offline e precede la misura.

Obiettivo sui 75 residui originali, ampiezze, vincoli termici, margini delle
capacità, inviluppo con margine interno del 10% e soglie di giudizio sono quelli
della prova 25, senza modifiche.

## Ottimizzatore in C#

Il programma lineare certificato e la costruzione del modello sono stati portati
in C#. Prima di questa prova, `replay25` ricostruisce dalle osservazioni 20–21 il
passo della prova 25: coefficienti, certificati, numero di pivot e previsioni
coincidono esattamente con quelli congelati.

## Misura

Si misurano metà e intero passo, con baseline storica e centro, tutto ripetuto
due volte: **8 ricette**, un batch, al massimo **26 passi runtime**. Contratto,
previsioni, richieste e identità degli assembly precedono la misura.

Una proposta è conforme se rispetta tutte le condizioni seguenti:

- 75 residui, 81 righe pesate e capacità previsti entro il 10%;
- valori operativi previsti entro l'1% dell'ampiezza dell'intervallo;
- salute, inviluppo, fasi e regimi conservati, expansion limitante e almeno metà
  del margine delle capacità;
- pressioni iniziali misurate uguali a quelle risolte offline nei dodici nodi.

Per la revisione successiva servono anche riduzione del massimo originale e
limiti termici misurati rispettati. Un esito non conforme viene conservato.

Il passo è composto dentro ampiezze già campionate: non è una ricerca a più
passi, non installa un seed e non è una conferma di 100 passi o una qualifica R3.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial27 review
```
