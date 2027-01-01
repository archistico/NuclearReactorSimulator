# Contratto 118: prova dei comandi del desktop

Prima prova del [contratto 117](r6-phase-b117.md), approvato dall'utente il 1° gennaio 2027 prima dell'esecuzione. I criteri sono quelli scritti lì.

Ogni azione parte da un impianto nuovo a 5 MWe. Le undici del [piano 114](r6-activation-planning114.md) durano 600 s:

- carico su a comandi distanziati, lo stesso dopo la tenuta del punto, carico e reattore insieme, carico su verso 10 MWe, carico giù verso zero;
- SCRAM, scatto turbina, scatto generatore, apertura dell'interruttore, scarico con apertura e SCRAM, arresto della pompa.

Si aggiungono lo scarico completo a zero (1.800 s) e lo scatto con riarmo e nuova sincronizzazione (900 s).

Precisazioni, fissate prima della misura:

- pressione allo scarico: almeno 2.315,9 Pa, cioè 2.339,3 Pa (saturazione a 20 °C) meno l'1%;
- SCRAM: entro 100 passi dal primo passo con la pompa ferma;
- per ogni azione si controlla anche che il comando sia davvero arrivato all'impianto, per esempio che la richiesta finisca a 6 MWe o che lo scatto si veda;
- la velocità si misura con sette azioni insieme in ciascuno dei due processi.

Il giudizio è collaudato su casi inventati e sulle registrazioni ridotte di Exact-V9, dove deve ritrovare i difetti già noti.

```powershell
dotnet build eng/diagnostics/R6PhaseB -c Release
$p = "eng/diagnostics/R6PhaseB/bin/Release/net10.0/R6PhaseB.dll"
dotnet $p commands fixtures
dotnet $p commands contract
dotnet $p commands ready      # controlla tutto senza avviare l'impianto
dotnet $p commands execute    # una volta sola
dotnet $p commands freeze
dotnet $p commands review
```
