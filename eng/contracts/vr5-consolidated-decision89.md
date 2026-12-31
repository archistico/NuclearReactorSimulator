# Decisione 89: VR5, valutazione complessiva dei riferimenti fisici

**Decisione: `BLOCK-P3R1-MODEL-REPAIR` per Exact-V9, con riparazione già eseguita; P3-R1 si apre sul candidato C4.** Approvata
dall'utente il 31 dicembre 2026. Nessuna nuova misura; `src`, `tests` e desktop invariati.

VR5 risponde a una domanda: i confronti con i riferimenti esterni permettono di cercare la causa della deriva lenta a 6 MWe? Le
uscite ammesse sono tre, fissate dal [contratto VR0, §7](m10/M10_FINAL_VR0_REFERENCE_PROVENANCE_CONTRACT.md) e dal
[piano di dettaglio, §8](m10/M10_FINAL_NEXT_STEPS_DETAILED_EXECUTION_PLAN.md).

## Risultati a confronto

| Valutazione | Esito | Attivo da 5 a 6 MWe? | Effetto sulla decisione |
| --- | --- | --- | --- |
| VR1, cinetica neutronica | validato, `PASS` | sì | nessun blocco |
| VR2, acqua e vapore, **Exact-V9** | `MODEL-DISCREPANCY-BLOCKING`, effetto sulle portate `CONFIRMED` | sì | **blocca** |
| VR2, acqua e vapore, **candidato C4** | R4 e R5 superati: effetto sulle portate 0,0104, limite 0,1 | sì | non blocca |
| [VR3](vr3-iodine-xenon-review85.md), iodio e xeno | limitato, accettato | no, assente | non blocca |
| [VR4](vr4-decay-heat-review88.md), calore di decadimento | mancanza dichiarata, accettata | no, potenza zero | non blocca |

## Perché non `PROCEED-P3R1-EXACTV9`

VR0 ammette quell'uscita solo se VR2 non mostra una discrepanza bloccante in un componente attivo. In Exact-V9 la mostra: l'errore di
pressione sposta le portate quanto la deriva da spiegare. Cercare la causa della deriva su Exact-V9 rischierebbe di attribuirla al
componente sbagliato. Le prove R4 e R5 riguardano il candidato e non cambiano questo giudizio su Exact-V9.

## Perché non `PLAN-STOP-REFERENCE-GAP`

Serve una lacuna nei riferimenti che pesi sulla deriva. L'unica lacuna è quella di VR4, e il calore di decadimento è assente nel
percorso osservato.

## Che cosa segue

`BLOCK-P3R1-MODEL-REPAIR` richiede una riparazione, ed è quella già svolta da R1 a R5. Il piano di dettaglio, §9, apre P3-R1 anche quando
il percorso di riparazione e riqualifica torna a uno stato equivalente validato. La decisione riconosce questa condizione:

1. **P3-R1 si esegue sul candidato C4**, non su Exact-V9. Resta una diagnosi: nessuna modifica di `src` e nessuna attivazione.
2. **R6 dopo P3-R1 e P3-R2.** R6 creerebbe una nuova versione produttiva. Se P3 trovasse un difetto da riparare, ne servirebbe subito
   un'altra. È un cambio rispetto all'ordine della roadmap, che elenca R6 prima.
3. **Exact-V9 resta immutato** e resta il desktop, con il suo limite già dichiarato.

**Limite di questa equivalenza:** R4 ripete la salita di P1B, non le prove P1 e P1A a potenze intermedie. Per il candidato quelle
restano mancanti; il piano di P3-R1 dovrà dire se servono.

## Numeri di VR1, archiviati dopo l'approvazione

L'archivio conteneva solo un riassunto con `PASS`. Il [contratto 90](vr1-point-kinetics-archive90.md) ha rieseguito una volta la prova originale:
`REFERENCE-CONCORDANT`. Errore massimo 7,2e-9 sui neutroni (limite 0,25%) e 2,9e-10 sui precursori (limite 0,50%); ripetizione
identica. I dieci file sono in `eng/frozen-evidence/vr1-point-kinetics-archive90/`. La decisione resta valida.

## Che cosa si può affermare

| Riga della matrice | Affermazione sostenuta | Non sostenuta |
| --- | --- | --- |
| `PHY-NK-01` cinetica | il solutore riproduce equazioni a sei gruppi pubblicate | parametri dell'impianto o RBMK |
| `TH-WSP-01` acqua e vapore | C4 confrontata con IF97 nel campo 200–300 °C; vapore oltre 30 K di surriscaldamento solo qualitativo | Exact-V9; campo completo |
| `PHY-XE-01` xeno | il solutore riproduce il caso pubblicato; difetto numerico noto a velocità quasi uguali | parametri di addestramento, concentrazioni assolute |
| `PHY-DH-01` calore di decadimento | nessuna promozione | qualunque conformità ad ANS-5.1 |

La matrice `eng/m10-final-vv-matrix.json` non viene modificata ora: descrive la versione produttiva, e la riga sull'acqua cambierebbe solo
con R6. Le promozioni si propongono allora.

## Debiti riportati

- correggere il solutore iodio-xeno alla prossima modifica di `src`;
- tabella più fitta per il vapore molto surriscaldato, se una manovra lo richiede;
- modello e fonte per il calore di decadimento, M12.5;
- causa della deriva: portata della pompa principale da 99 a 195 kg/s in 45 minuti, ancora in salita. È la domanda di P3-R1.
