# Revisione della prova R4 64

**Esito: `R4-TRAJECTORY-BLOCKING`. R4 non è superato e M10 resta aperto.** Il giudizio sulla materialità non
è stato possibile: `NOT-EVALUATED`.

| Traiettoria | Risultato |
| --- | --- |
| 600 s a 5 MWe | Completa, 60.000 passi, nessun limite superato; pompe e livello stabili. |
| Salita | Arresto dopo 1.633 passi (16,33 s), in preparazione termica, prima del comando di carico. |
| Ripetizione | Due processi identici byte per byte. |

## Causa

Il nodo `steam` contiene vapore appena surriscaldato e la chiusura C4 non lo risolve. C4 accetta il vapore
fino a 100 J/kg sopra la saturazione; oltre usa le righe della tabella, che iniziano più in alto. Tra le due
parti c'è un intervallo senza risposta. Lo stato rifiutato è a **100,05 J/kg**.

La [misura](../frozen-evidence/r4-vapor-gap65/result.txt) sulla sola chiusura, senza impianto, trova:

- l'intervallo scoperto in tutti i 21 volumi specifici provati, fino a circa 4.600 J/kg;
- una seconda fessura entro ±0,05 J/kg dalla saturazione, vista al volume dell'arresto.

A 5 MWe il nodo parte a circa 180 J/kg sotto la saturazione e resta fermo: per questo R3 non poteva
incontrare il difetto. La sua conclusione vale per 5 MWe costanti e non cambia.

## Conseguenze

- Nessuna soglia R4 va modificata e la prova 64 non si ripete.
- Va riparata la continuità della chiusura C4, che è opzionale e non usata dal desktop. La riparazione deve
  rispondere solo dove oggi non c'è risposta, così gli stati già risolti restano identici.
- Colmare la fessura non garantisce il superamento di R4: resta ignoto ciò che accade dopo 16,33 s.

```powershell
dotnet build src/NuclearReactorSimulator.Simulation -c Release
dotnet build eng/diagnostics/R4VaporGap -c Release
dotnet eng/diagnostics/R4VaporGap/bin/Release/net10.0/NuclearReactorSimulator.Simulation.Tests.dll
```
