# Contratto 79: R5, confronto della C4 riparata con IF97

**Esecuzione approvata dall'utente il 31 dicembre 2026.** Applica il [piano 78](r5-vr2-reentry-planning78.md), con le
stesse parti, soglie ed esiti. L'impianto non viene avviato; `src` e `tests` non cambiano.

## Dettagli fissati prima della misura

- **Griglia C:** 113 temperature da 20,37 °C a passi di 2,83 °C, fino a 337,33 °C, scelte irregolari per non cadere sui nodi.
  - Liquido: 40 pressioni fra la saturazione e 15 MPa, più fitte vicino alla saturazione.
  - Miscela: 30 titoli da 1e-6 a 0,999999, più fitti agli estremi.
  - Vapore: 40 pressioni da 0,005 MPa fino a 10 MPa o alla saturazione, se minore. Nessun punto alle temperature con
    saturazione sotto 0,005 MPa.
  - Alle stesse temperature, le quattro proprietà di trasporto.
- **Fascia di fase:** la fase non si confronta se lo stato dista meno di 0,05 K dalla saturazione, o se il titolo è sotto
  1e-4 o sopra 0,9999. Pressione e temperatura si confrontano sempre.
- **Vapore sotto 0,005 MPa:** escluso da C, come nel piano.
- **Stati non risolti:** in A bloccano ovunque, come in VR2; in C solo fra 200 e 300 °C.
- **Autenticità di D:** la C4 attuale deve ridare esattamente la pressione registrata in R4 per ogni stato.
- **Parte E:** l'errore è `|differenza| / max(valore IF97, 0,01)`. Senza questo minimo un vuoto quasi nullo darebbe
  rapporti enormi senza significato.
- **Nodi di E:** vuoto su tutte le miscele di D; livello solo sul corpo cilindrico.
- **Controllo Exact-V9:** deve ridare 79 confronti, 42 decisivi, massimo 7,472383651819435 e le tre pressioni archiviate.
  Se non coincide l'esito è `R5-REFERENCE-HARNESS-FAIL`.

Per D ogni stato è risolto da IF97 a partire da massa, energia e volume registrati, senza usare la fase dell'impianto.

Prima di questo contratto sono state eseguite solo prove dello strumento su dati noti. Un tentativo; il PASS richiede
una revisione approvata.

```powershell
dotnet build eng/diagnostics/R5Reentry -c Release
$r5 = "eng/diagnostics/R5Reentry/bin/Release/net10.0/NuclearReactorSimulator.Simulation.Tests.dll"
dotnet $r5 fixtures
dotnet $r5 execute     # una volta sola
dotnet $r5 freeze
dotnet $r5 review
```
