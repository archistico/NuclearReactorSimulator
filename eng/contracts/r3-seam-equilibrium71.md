# Punto di equilibrio 71 per la C4 riparata

La [riparazione 70](c4-liquid-seam-repair70.md) cambia la pressione di tre nodi: il punto delle prove 56–61 non è più
stazionario. Qui si cerca il nuovo punto e lo si conferma per 100 passi.

## Ricerca

- **Partenza:** il punto della prova 56, con l'energia di `suction`, `hotwell` e `feedwater-inventory` spostata per
  ritrovare le pressioni di prima.
- **Metodo:** minimi quadrati smorzati sui residui originali, con derivate misurate sull'impianto; poi piccole
  variazioni con semi fissi, perché la chiusura risponde a gradini finissimi. Il risultato è riproducibile.
- **Incognite:** le stesse 30 delle prove precedenti. Banco, scale e passi preparatori sono invariati.
- **Aggiunta:** il riscaldamento netto di combustibile e struttura entra nei residui, in watt. I 75 residui non lo
  vedono, ma se non è nullo il punto deriva: nelle prove lo squilibrio di circa 500 W portava il massimo a 94 in 100 passi.

## Criteri

| Controllo | Limite |
| --- | --- |
| Residui a preparazione e passi 1, 2, 5, 10, 20, 50, 100 | massimo assoluto ≤ 1 |
| Riscaldamento netto di combustibile e struttura | ≤ 2 W a ogni passo dopo il primo di preparazione |
| Ogni passo | impianto sano e negli intervalli ufficiali, governor compreso |
| Tre processi separati | identici in ogni valore e nell'impronta dello stato |

I limiti sono quelli delle prove 56 e 57. A differenza della 57, la ricerca ha già visto i 100 passi: la conferma prova
ripetibilità e limiti a ogni passo, non è una previsione alla cieca. Il nuovo punto sostituisce il precedente nel
metodo interno del candidato; non è la qualifica R3 e non cambia il desktop.

```powershell
dotnet build eng/diagnostics/R3SeamEquilibrium -c Release
$eq = "eng/diagnostics/R3SeamEquilibrium/bin/Release/net10.0/NuclearReactorSimulator.Application.Tests.dll"
dotnet $eq search          # scrive artifacts/r3-seam-equilibrium71/point.json
dotnet $eq confirm 1       # anche 2 e 3, in processi separati
dotnet $eq judge
```
