# Documento 126: P6, chiusura di M10

**M10 chiuso il 2 gennaio 2027** (`m10-closed=True`, `next=M11.1`), su decisione dell'utente. P6 è seguito all'approvazione della [revisione 125](m10-final-campaign125-review.md). Non cambia il simulatore: `src` e `tests` restano quelli provati in P5.

## Che cosa M10 garantisce

- La versione 10 del desktop è qualificata nel campo **5–6 MWe**, con rampe di 0,2 MWe al minuto e fino a quattro manovre complete consecutive.
- Missione, guasti, SCRAM, salvataggio e ripresa funzionano e danno risultati ripetibili. Exact-V9 e le vecchie sessioni restano leggibili.
- È un simulatore didattico: le semplificazioni sono nei [limiti noti](../../docs/KNOWN_MODEL_LIMITATIONS.md).

Lavori rimandati a dopo M10: legge di portata della turbina, protezione per livello basso, solutore iodio-xeno, tabella del vapore più densa, calore di decadimento, circolazione naturale.

## Condizioni per chiudere

| Condizione | Stato |
| --- | --- |
| P5 superato e revisionato | fatto |
| Verifica cumulativa ripetuta sul programma attuale | fatto: 23 parti su 23 |
| CI ordinaria verde su GitHub | fatto sul commit `e55fb19`, con `src` e `tests` attuali |
| Prova settimanale `scheduled-long-gates` chiarita | fatto: causa riprodotta |
| Interfaccia della versione 10 accettata dall'utente | fatto il 2 gennaio 2027 |

Con tutte le condizioni soddisfatte, `LONG-SOAK-01` è passato a superato nella matrice di verifica; nessun'altra riga è cambiata. `scripts/run-m10-final-closure-audit.cmd` lo controlla e confronta `src` e
`tests` con quelli di P5: vale per lo stato di chiusura e smetterà di passare quando M11 cambierà il codice. La verifica cumulativa di M10 richiede la matrice precedente alla chiusura e non si ripete più così com'è.

## Verifica cumulativa

Serviva ripeterla perché `src` è cambiato dopo l'ultima esecuzione. Le parti di `scripts/run-m10-final-validation.cmd` e le quattro prove settimanali sono state eseguite separatamente, in parallelo; le due che
misurano i tempi da sole. Tutte passate; esiti in `eng/m10-final-closure-record.json`.

Un controllo pretendeva file identici a quelli di M10.9.8.4, di agosto, e non poteva più passare. Ora nella verifica cumulativa usa `-HistoricalReuse`, come già altri controlli storici: salta solo quel confronto.
L'uso diretto resta com'era.

## Prova settimanale di GitHub

I fallimenti riguardano commit di novembre o precedenti, mai la versione attuale. Una delle quattro prove simula 300 s e deve finire entro 300 s reali. Ripetuta due volte in locale sul commit `e546007` dura
**369 e 375 s e fallisce** con quel limite; con la versione 10 dura **31 s**. Il vecchio impianto predefinito era, in Debug, più lento del tempo reale: l'esito dipendeva dalla velocità della macchina assegnata.
Il testo dell'errore di GitHub non è stato letto, perché richiede l'accesso; la spiegazione si basa sulla riproduzione. La prossima prova settimanale deve confermarla. Nessuna soglia è cambiata.

## Prova dell'interfaccia

Le 12 verifiche di M10.9.8.5 sono già state accettate il 22 agosto 2026. Da allora l'interfaccia è cambiata solo nel comando di carico, quindi si è provato quello e ciò che gli sta intorno. Esito dell'utente: **interfaccia della versione 10 accettata**.

Avvio, dalla cartella del progetto:

```
dotnet run -c Release --project src\NuclearReactorSimulator.App -- --mission-pack=bounded-demand-following-5-6-5@1
```

1. **Avvio:** il programma parte a circa 5 MWe senza allarmi. Nella missione compare `bounded-demand-following-5-6-5@1`.
2. **Salita:** premi `LOAD RAISE` più volte. `LOAD TARGET` cambia subito e si ferma a 6,0 MWe; `REQUESTED LOAD` sale piano e l'uscita reale lo segue. L'autorità diventa automatica.
3. **Discesa:** `LOAD LOWER` riporta l'obiettivo verso 5 MWe, senza scatti.
4. **Manuale:** scegli `MANUAL`. Il passaggio è evidente e subito visibile.
5. **Salvataggio:** in F8 salva durante una salita, continua, poi ricarica. Obiettivo di carico e missione tornano quelli salvati.
6. **Arresto:** premi SCRAM. È la segnalazione più evidente, non si annulla da sola e il programma continua.
7. **Leggibilità:** apri le pagine da F1 a F8, anche con la finestra piccola. Nessun testo tagliato o sovrapposto, nessuna lista che lampeggia.
