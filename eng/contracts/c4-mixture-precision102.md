# Riparazione 102: precisione di C4 nella miscela

Approvata dall'utente il 1° gennaio 2027 secondo la [revisione 101](r3-balanced-equilibrium101-review.md). Criteri fissati prima di modificare `src`.
Esito nella [revisione 102](c4-mixture-precision102-review.md).

**Regola:** nella miscela la bisezione della temperatura non si ferma più quando l'energia torna entro una parte su dieci miliardi; esegue sempre
le 48 divisioni già previste. Le soglie che riconoscono il confine fra le fasi restano uguali, così la fase non cambia.

| Controllo | Limite |
| --- | --- |
| Gradino di pressione nei nodi con miscela del punto 101, su 4.001 energie entro due parti su dieci miliardi | ≤ 0,00003 Pa |
| Stati fuori dalla miscela | identici bit per bit |
| Fase e ramo di risposta | identici ovunque |
| Pressione della miscela | cambiata al massimo di una parte su un miliardo |
| Memoria allocata | zero |
| Tempo di calcolo | misurato e riportato |
| Suite ordinaria | nessun esito cambiato |

Poi una sola ricerca del punto a 5 MWe dal punto 101, come **punto 103**, con metodo e limiti del [contratto 101](r3-balanced-equilibrium101.md).
Se confermato: adozione nel candidato C4 e qualifica R3 **104** con i limiti della [72](r3-confirmed-candidate-qualification72.md). Altrimenti ci
si ferma.

L'utente ha inoltre deciso che l'attivazione produttiva (R6) si valuterà solo dopo P4.

```powershell
dotnet build src/NuclearReactorSimulator.Simulation -c Release
dotnet run --project eng/diagnostics/C4MixturePrecision -c Release
```
