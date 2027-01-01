# Contratto 124: P5, campagna lunga finale di M10

**Approvato dall'utente il 1° gennaio 2027**, prima di scrivere i programmi e di eseguire la campagna. L'attivazione della versione 10 ([ADR 0220](../../docs/adr/0220-exact-v10-desktop-production-activation.md)) è stata
confermata dall'utente il 1° gennaio 2027.

La campagna chiude la riga `LONG-SOAK-01` della [matrice di M10](m10/M10_FINAL_VV_MATRIX.md): stabilità su tempi lunghi. Sostituisce il vecchio contratto da 1.920 s, scritto per Exact-V9 e per la
missione 5→10→5, mai rieseguito. Quel contratto resta come storico.

## Che cosa aggiunge alle prove già fatte

P4 ha provato una sola manovra, con 90 minuti a 6 MWe. Dopo il ritorno a 5 MWe l'impianto è stabile, ma diverso dalla partenza: 6,57 MPa invece di 6,41. Restano tre domande:

1. L'impianto resta fermo per ore, a 5 e a 6 MWe?
2. Ripetendo la manovra si arriva sempre allo stesso punto, o ci si sposta ogni volta?
3. Missione, guasti, protezioni e salvataggio funzionano anche nelle sessioni lunghe della versione 10?

## Tratte

Tutte partono dalla versione 10 del desktop, con passo di 10 ms. La rampa è quella ordinaria: dieci pressioni insieme, 300 s per verso.

| Tratta | Che cosa fa | Tempo simulato |
| --- | --- | ---: |
| A, missione | `bounded-demand-following-5-6-5@1`, seguendo la domanda, poi prosegue | 3.600 s |
| B, misura guasta | a 5 MWe la misura di potenza manca da 300 a 600 s | 900 s |
| C, protezione | SCRAM a 300 s, estrazione barre a 330 s, comando manuale a 600 s | 900 s |
| D, salvataggio | salita da 10 s, punto di ripresa a 60 s, a rampa in corso; salvataggio su file e rilettura | 120 s |
| E, sosta a 5 MWe | 8 ore senza comandi | 28.800 s |
| F, sosta a 6 MWe | salita, poi 8 ore | 29.100 s |
| G, manovre ripetute | 600 s a 5 MWe, poi quattro volte 5→6→5, con 5.400 s dopo ogni arrivo | 46.200 s |
| **Totale** | | **109.620 s, circa 30 ore** |

Tutto si esegue in due processi. Prima le tratte brevi A–D insieme; se sono conformi, le tre lunghe E–G insieme.

**Durata reale prevista:** circa un'ora. La tratta più lunga è G; in P4 il calcolo andava a circa 16 volte il tempo reale, quindi G richiede circa 50 minuti. La durata non decide l'esito.

## Criteri comuni

I limiti sono quelli di R3, di P4 e della prova dei comandi. Nessuno è nuovo o allargato.

| Criterio | Limite | Tratte |
| --- | --- | --- |
| Errori, valori non finiti, stati fuori dalle tabelle | nessuno | tutte |
| Calcolo idraulico | sempre convergente, nessun ritorno indietro o ripiego | tutte |
| Massa; energia | 10⁻⁶ kg; 10⁻² J | tutte |
| Bilancio di portata; di potenza | 10⁻⁸ kg/s; 10⁻³ W | tutte |
| Trasferimento allo stadio; energia dello stadio | 10⁻⁸ kg/s; 10⁻³ W | tutte |
| Scatti, interruttore aperto, guasti non previsti | nessuno | tutte; in C dopo lo SCRAM si ammettono SCRAM e distacco |
| Pressione allo scarico | almeno 2.315,9 Pa | tutte |
| Angolo; frequenza | sotto 1,571 rad; 49,9–50,1 Hz | tutte tranne C |
| Pompa principale; livello | 95–105 kg/s; 0,45–0,55 | tutte tranne C |
| Velocità di ogni tratta | più veloce del tempo reale | tutte |
| Ripetibilità | due processi identici, esclusi i tempi di calcolo | tutte |

## Criteri delle singole tratte

- **A, missione:** completata fra 1.080 e 1.500 s; lo stato resta completato fino alla fine. Nessuna riga doppia nella cronologia; al massimo 32 eventi di ciclo di vita e 100 operativi.
  Dopo la missione il programma non rallenta: il tempo di calcolo mediano degli ultimi tre intervalli da 300 s è al massimo il doppio di quello dei tre intervalli che partono da 1.500 s.
- **B, misura guasta:** l'autorità scende da `SUPERVISORY` ad `ASSISTED` entro un passo dal guasto e torna entro un passo dalla fine. Potenza elettrica entro 0,05 MWe da 5 negli ultimi 60 s.
- **C, protezione:** lo SCRAM agisce al passo richiesto e sospende la supervisione entro un passo. L'estrazione delle barre non lo annulla. Il comando manuale viene accettato e lo SCRAM resta attivo.
- **D, salvataggio:** la rilettura completa dal file e la ripresa dal punto intermedio danno registrazioni identiche all'originale, rampa compresa. Una registrazione per passo; il file intero è al
  massimo 2,25 volte quello fermato a metà.
- **E, sosta a 5 MWe:** per tutte le 8 ore potenza entro 0,05 MWe; massimo meno minimo al più 0,05 MPa di pressione e 0,005 di livello.
- **F, sosta a 6 MWe:** gli stessi limiti di E, a partire da 5.400 s dopo l'arrivo a 6 MWe.
- **G, manovre ripetute:**
  - negli ultimi 1.200 s di ognuna delle otto soste valgono i limiti di P4: 0,05 MWe, 0,05 MPa e 0,005 di livello;
  - i punti di arrivo dei cicli 2, 3 e 4 differiscono fra loro al più di 0,05 MPa e 0,005 di livello, separatamente a 5 e a 6 MWe. La differenza fra il primo ciclo e i successivi si riferisce, ma
    non decide.

**Rischio noto:** la pompa. In P4 è arrivata a 104,38 kg/s su 105. Le salite successive partono da uno stato diverso, mai provato. Se il limite viene superato, la campagna è fallita.

## Precisazioni, fissate prima della misura

- Ogni tratta gira in un processo proprio; le «due esecuzioni» sono quindi due processi per tratta, avviati insieme.
- Angolo, frequenza, pompa, livello, pressione allo scarico, conservazione e contatori idraulici si controllano a ogni passo. Potenza, pressione e livello delle soste si controllano ogni secondo.
- Ogni rampa deve durare 300 s, con 2 s di tolleranza, come in P4. Le soste partono quando il carico richiesto raggiunge l'obiettivo.
- Uno scatto o l'interruttore aperto fermano la tratta, tranne in C.
- Lo SCRAM e il comando manuale arrivano al passo successivo alla pressione: «entro un passo» si conta da lì. In B si conta dal passo del guasto.
- In D il file è scritto con il formato di salvataggio del desktop. Si confrontano fotogrammi, comandi, richieste all'automazione, eventi e punti di ripresa. Alla ripresa la rampa deve essere ancora in
  corso verso 6 MWe. Il tempo di calcolo comprende rilettura e ripresa.
- In E non si dà alcun comando, nemmeno all'automazione.
- Nelle evidenze le registrazioni identiche si conservano una volta sola; l'elenco le nomina tutte.

## Che cosa si riferisce senza decidere

Apertura della valvola, vapore all'aspirazione della pompa, punteggio, memoria usata e tempi di calcolo.

Gli stati di F e G, uno al minuto, si confrontano anche con IF97 dopo la campagna, come per P4. Nelle discese sono probabili altre pressioni del pozzo caldo oltre il 25%. Il confronto non cambia l'esito di
P5, ma prima di P6 serve una decisione dell'utente su ogni stato nuovo sopra i limiti di R5.

## Regole

1. Dopo l'approvazione si scrivono registratori e giudizio, e si collaudano su casi inventati e su versioni brevi con Exact-V9. Nessuna prova preliminare usa le tratte sulla versione 10.
2. Si fissano le impronte di `src`, `tests` e di questo contratto. Da lì alla revisione non cambiano.
3. Una sola esecuzione. Nessuna soglia cambia dopo la misura e tutte le registrazioni si conservano, anche se l'esito è negativo.
4. Una interruzione esterna, per esempio la corrente, non è un esito: si riferisce e si chiede come procedere.
5. L'esito è `P5-PASS-PENDING-REVIEW` oppure `P5-BLOCKING` con l'elenco dei criteri mancati. In questo secondo caso non si ripete: si individua la prova precedente da rifare e si chiede se riportare il
   desktop a Exact-V9, con la riga prevista dal [piano 114](r6-activation-planning114.md).

P5 non prova che i valori siano accurati fuori da 5–6 MWe, né dopo uno SCRAM. Non chiude M10: serve P6, che richiede anche la CI verde.

## Controllo settimanale di GitHub

`scheduled-long-gates` a volte fallisce. Il 1° gennaio 2027 i suoi quattro controlli sono passati in locale. I tre più lunghi sono passati anche senza le istruzioni FMA; quello da 300 s anche senza AVX2 e senza
istruzioni vettoriali, con traiettorie identiche. Questo rende improbabile una differenza di arrotondamento del codice .NET, ma non spiega i fallimenti. Non blocca P5; va chiarito prima di P6, e serve il testo
dell'errore di un run fallito.

## Esecuzione

```powershell
dotnet build NuclearReactorSimulator.sln -c Release
dotnet build eng/diagnostics/P5Campaign -c Release
$p5 = "eng/diagnostics/P5Campaign/bin/Release/net10.0/P5Campaign.dll"
dotnet $p5 fixtures
dotnet $p5 contract
dotnet $p5 ready      # controlla tutto senza avviare l'impianto
dotnet $p5 execute    # una volta sola
dotnet $p5 freeze
dotnet $p5 review
```
