# Contratto 90: archiviazione dei numeri di VR1

Riesegue una sola volta la prova VR1 originale, approvata dall'utente il 31 dicembre 2026 con la [decisione 89](vr5-consolidated-decision89.md).
L'archivio conteneva solo un riassunto con `PASS`.

- **Prova:** `M10FinalPhysicalReferenceVr1PointKineticsBenchmarkTests`, esplicita, già presente in `tests`. L'impianto non viene avviato.
- **Criteri:** quelli del [contratto originale](m10/M10_FINAL_VR1_POINT_KINETICS_INDEPENDENT_BENCHMARK.md), invariati. A 10 ms: concorde entro
  0,25% sui neutroni e 0,50% sui precursori; limitato entro 1% e 2% con errore che diminuisce col passo.
- **Conseguenza:** un esito diverso da concorde o limitato riapre la decisione VR5.
- **Conservazione:** i dieci file prodotti vengono congelati qualunque sia l'esito.
- **Eccezione dichiarata:** lo script storico non viene usato. Il suo validatore richiede una frase che descriveva VR1 come fase attiva, non più
  presente nella documentazione. Le impronte dei file sostituiscono quel controllo.
