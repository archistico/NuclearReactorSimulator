# Qualifica R3 del candidato integrato

È la qualifica breve R3 sul candidato delle prove 56–59. Passi, limiti
e impronte sono quelli della
[Requalification 2](m10/M10_FINAL_VR2_R3_SHORT_EXACT_V9_EQUIVALENT_SHADOW_COMPOSITION_REQUALIFICATION2.md),
letti dal suo contratto. Nessuna soglia cambia.

## Differenza dichiarata

La Requalification 2 cambiava **solo** la chiusura termodinamica. Il nuovo candidato cambia anche il
punto iniziale: 12 nodi, popolazione neutronica, temperature di combustibile e struttura, valvola di
controllo e pompe di condensato e alimento. L'utente lo ha approvato. Il controllo 2 dimostra che non
cambia altro.

## Controlli

1. **Baseline, 128 passi:** la composizione di prova con gli ingressi di Exact-V9 coincide con Exact-V9.
2. **Composizione, 128 passi:** la stessa composizione, con chiusura C4 e punto iniziale letto dalla prova
   57, coincide con il candidato integrato.
3. **Determinismo, 128 passi:** due candidati evolvono in modo identico.
4. **Tenuta, 12.000 passi:** 120 s con ogni limite rispettato a ogni passo.
5. **Controllo negativo, 12.000 passi:** gli stessi limiti respingono il candidato C4 precedente.
6. **Due processi:** le evidenze complete sono identiche byte per byte.

I controlli 1–3 confrontano l'impronta pubblicata e quella dello stato interno completo. I controlli 2, 5
e 6 si aggiungono a quelli ereditati. È richiesta anche la suite ordinaria completa.

## Esito

`PASS-R3-QUALIFICATION-PENDING-REVIEW` solo se tutto è conforme, altrimenti
`R3-QUALIFICATION-BLOCKING`. Il giudizio legge ogni passo registrato, non solo l'esito dei test. Un
tentativo; nessuna taratura. Il PASS non chiude da solo R3: serve la revisione dell'esito restituito.

I residui non sono limitati, come nella Requalification 2. La sonda 58 li ha già misurati fino a 6,89.

## Tentativo precedente

Il [tentativo 60](../frozen-evidence/r3-confirmed-candidate-qualification60/README.md) non è valido: il
controllo 2 si fermava nel test, prima di creare l'impianto, perché riusava un limite del 2% del banco di
ricerca. È corretta solo la lettura del punto iniziale. Candidato, limiti e passi non cambiano.

## Noto prima dell'esecuzione

La sonda 58 e il tentativo 60 hanno già percorso 120 s sul punto, e i controlli 1–3 e 5 sono già stati
provati. Questa esecuzione è quindi una conferma completa con regole fissate, non una previsione alla
cieca.

```powershell
dotnet build tests/NuclearReactorSimulator.Application.Tests -c Release
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll qualification61 review
```
