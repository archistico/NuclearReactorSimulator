# Integrazione del candidato confermato

Il punto delle prove 56, 57 e 58 diventa un candidato interno, separato e non predefinito. L'utente
ha approvato la modifica a `src` e le variazioni non fluide.

## Che cosa cambia

- **Un file di `src`:** `DesktopSustainedGenerationInitialConditionFactory.cs` riceve il metodo interno
  `CreateReferenceConsistentConfirmedEquilibriumCandidateRuntimeEngine`. Sono solo righe aggiunte.
- **Un file di test:** `M10R3ConfirmedEquilibriumCandidateIntegrationTests.cs`.

I 12 nodi e i sei valori operativi sono generati dalla ricetta congelata della prova 57, non trascritti.
Il [contratto](../r3-confirmed-candidate-integration59-contract.json) riporta valori e impronte.

Rispetto al candidato precedente cambiano anche popolazione neutronica, temperature di combustibile e
struttura, valvola di controllo e pompe di condensato e alimento. Il vecchio piano li teneva fissi:
questo contratto lo sostituisce solo per il nuovo candidato.

## Che cosa non cambia

Exact-V9, il candidato C4 precedente, la chiusura predefinita, il desktop, soglie e politiche
idrauliche. I due passi preparatori da 10 ms sono gli stessi.

## Controlli

- **Ordinario:** 100 passi sani e negli intervalli ufficiali; residui non oltre 1 ai passi 1, 2, 5,
  10, 20, 50 e 100.
- **Esplicito:** le impronte dello stato dopo la preparazione e a ogni passo coincidono con la prova 57.
  È separato perché l'uguaglianza bit per bit vale sul computer che ha misurato la prova.
- **Suite ordinaria:** nessun nuovo errore rispetto al codice precedente.

## Riletture precedenti

I contratti delle prove 25–58 vincolano `src` e `tests` com'erano prima. La copia è in
`eng/baselines/src-tests-before-integration59.zip`. Per rileggerle:

```powershell
$dll = (Resolve-Path eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll).Path
dotnet $dll baseline-restore C:\percorso\nuova-cartella
cd C:\percorso\nuova-cartella
dotnet $dll trial58 review
```

L'integrazione non è la qualifica di R3 né attiva il candidato in produzione.
