# Documento di progetto 96: riparazione del ricircolo (P3-R2)

**Raccomandazione:** aggiungere al ricircolo attuale una correzione proporzionale alla differenza di pressione fra corpo cilindrico e
aspirazione. I calcoli hanno smentito la preferenza della [revisione 95](p3r1-drift-confirm-review95.md) per un ricircolo guidato solo dalla
pressione. Revisione 95 ed esito `COHERENT-SLOW-REDISTRIBUTION` approvati dall'utente. Scelta approvata dall'utente, poi
non confermata a 5 MWe: vedi la [revisione 98](r3-balanced-equilibrium98-review.md).

Nessuna modifica a `src` o `tests`; nessuna corsa dell'impianto.

## Il calcolo

Modello ridotto in `eng/diagnostics/P3RecirculationDesign`: nodi `suction` e `pressure` con chiusura C4 e passi di 10 ms. Pressione del corpo
cilindrico ed energia dell'acqua ricircolata sono quelle registrate nella corsa `same` del contratto 92. Risultati in
`eng/p3r2-recirculation-design96.json`; il comando `check` li ricalcola.

**Controllo:** con la legge attuale il modello dà 98,9 kg/s a 15 minuti, 134,3 a 30 e 194,8 a 60. L'impianto aveva dato 99,0, 134,8 e 195,0.

**Portata attesa:** a regime la spinta di 1 MPa si divide sulle resistenze del giro, che sommano 100. Con aspirazione e corpo cilindrico alla
stessa pressione la portata è √(1.000.000/100) = 100 kg/s.

## Confronto

| Strada | Portata a un'ora | Aspirazione meno corpo cilindrico | Problema |
| --- | ---: | ---: | --- |
| Legge attuale | 194,8 kg/s | +2.794 kPa | la deriva |
| Solo resistenza 2 | 99,0 | −20 kPa | instabile con aspirazione tutta liquida: cresce di 1,56 volte a passo |
| Solo resistenza 10 | 95,3 | −91 kPa | vapore nell'aspirazione, fino allo 0,30% in massa |
| Solo resistenza 20 | 91,3 | −167 kPa | vapore fino allo 0,56% |
| Resistenza 10 e dislivello | 100,0 | 0 kPa | 30 kg/s anche a pompe ferme |
| Resistenza 20 e dislivello | 100,0 | 0 kPa | 41 kg/s anche a pompe ferme |
| Correzione 1e-6 | 100,4 | +9 kPa | richiamo lento, circa 18 s |
| **Correzione 1e-5** | **100,0** | **+0,8 kPa** | nessuno trovato nel modello |
| Correzione 1e-4 | 100,0 | +0,1 kPa | margine numerico dieci volte minore |

- **Sola resistenza:** l'acqua del corpo cilindrico è già al punto di ebollizione. Perdendo pressione nel tubo diventa in parte vapore prima
  della pompa.
- **Dislivello:** compenserebbe la perdita, ma il programma non ha quote in nessun altro tratto. Aggiungerne uno solo crea una circolazione che
  non si ferma.

## Legge proposta

`ricircolo = max(0, portata della pompa + k × (pressione del corpo cilindrico − pressione di aspirazione))`, con `k = 1e-5 kg/(s·Pa)`

Resta il limite sull'acqua separabile del corpo cilindrico (ADR 0093).

- **Accumulo nel corpo cilindrico:** rispetto ad ADR 0082 il bilancio cambia solo dell'acqua scambiata con `suction`, al massimo 102 kg nell'ora
  calcolata su circa 7.500. L'accumulo continuo non ritorna.
- **Stabilità:** nella prova 94 10 kg in più spostano la pressione di circa 0,57 MPa. Il richiamo dura quindi circa 2 s, contro passi di 10 ms.
  Il limite teorico per un ritorno senza oscillazioni è circa 170 volte più alto di `k`.
- **`k` non è una misura fisica:** rappresenta in modo semplificato la comunicazione fra i due volumi. Va dichiarato fra i limiti del modello.

## Un secondo difetto da correggere insieme

Oggi il ricircolo è il maggiore fra portata della pompa e liquido in arrivo dai canali. Se la pompa rallenta sotto quel valore, `suction` riceve più
acqua di quanta ne perde e non può restituirla. Nelle corse registrate non è successo; l'ho visto nel codice. La nuova legge usa solo la portata
della pompa e lascia l'eccesso nel corpo cilindrico.

## Limiti

- Il modello ridotto prende dalla registrazione il corpo cilindrico, che nell'impianto risponderebbe alla nuova portata. Non prova la stabilità
  dell'impianto intero: spetta a R3 e R4.
- A pompe ferme l'acqua non può risalire da `suction` al corpo cilindrico.
- Portata quasi costante con la potenza: è la conseguenza di resistenze fisse. Le perdite aggiuntive del vapore nei canali restano non modellate.

## Lavoro proposto, contratto 97

1. Archiviare `src` e `tests` attuali.
2. Aggiungere la legge come nuova modalità, usata solo dal candidato C4 opzionale. Exact-V9, desktop e modalità esistenti restano identici.
3. Prove permanenti: formula, limite a zero, conservazione di massa ed energia, limite sull'acqua disponibile, identità delle modalità esistenti.
4. ADR nuovo che spiega la differenza da ADR 0082, e aggiornamento dei limiti noti.
5. Ricerca del nuovo punto di equilibrio a 5 MWe e qualifica R3 con gli stessi limiti del contratto 72. Se fallisce ci si ferma e si riferisce.

R4 e R5 si ripetono dopo, con approvazione separata. R6 resta successiva.
