# Contratto 83: VR3, iodio e xeno

**Esecuzione approvata dall'utente il 31 dicembre 2026.** Applica il [piano 82](vr3-iodine-xenon-planning82.md) con lo
stesso caso, le stesse soglie e gli stessi esiti. L'impianto non viene avviato; `src` e `tests` non cambiano.

## Dettagli fissati prima della misura

- **Scala:** produzione unitaria e flusso relativo 1 al funzionamento del caso, come prevede VR0.
- **Riferimenti:** soluzione chiusa con 28 cifre e integrazione Runge-Kutta con passi da 5 s, che non usa quella formula.
- **A:** passi da 60 s; picco cercato con passi da 1 s fra i due passi vicini al massimo.
- **B:** passi da 10 ms, 1 s e 1 h, accorciati solo per cadere sui tempi di confronto. Picco per 10 ms e 1 s.
- **C:** da zero a piena potenza, e dal 100% al 50% partendo dall'equilibrio. Tempi 1, 4, 8, 12, 24, 48, 72 e 120 h; passi
  da 1 s e 60 s.
- **D:** dall'equilibrio a piena potenza si passa al flusso, circa 5,9%, che eguaglia le due velocità. Tempi 1, 4 e 12 h;
  passi da 10 ms, 1 s e 60 s. Differenza fra le velocità in 1/s: 0, poi ±5e-13, ±9,9e-13, ±1,01e-12, ±1e-11, ±1e-10, ±1e-9,
  ±1e-8, ±1e-7 e ±1e-6. Il solutore cambia formula a 1e-12.
- **E, solo riportata:** la stessa prova con i parametri di addestramento M9.3, che hanno velocità uguali al 50% del flusso; 600 s.
- **F, solo riportata:** ricerca dello xeno nella costruzione di Exact-V9 e del candidato.
- **Errore dimostrato dipendente dal passo:** per ogni valore oltre 1e-5 lo stesso confronto con un altro passo deve stare
  entro 1e-5.

**Rischio dichiarato prima della misura:** in D, con passi da 10 ms, il solutore divide una differenza fra numeri quasi
uguali. L'arrotondamento può essere grande proprio vicino al cambio di formula. I punti restano comunque decisivi.

Prima di questo contratto il solutore non è stato confrontato con il riferimento. Un tentativo; ogni esito richiede una revisione.

```powershell
dotnet build eng/diagnostics/Vr3Xenon -c Release
$vr3 = "eng/diagnostics/Vr3Xenon/bin/Release/net10.0/Vr3Xenon.dll"
dotnet $vr3 fixtures
dotnet $vr3 execute     # una volta sola
dotnet $vr3 freeze
dotnet $vr3 review
```
