# Piano 91: P3-R1, chi causa la deriva a 6 MWe

**Piano preparato il 31 dicembre 2026. L'esecuzione richiede un'approvazione separata.** Si applica al candidato C4, come stabilito dalla
[decisione 89](vr5-consolidated-decision89.md). Non modifica `src` o `tests` e non propone ancora una riparazione.

## Domanda

Dopo la salita da 5 a 6 MWe potenza e frequenza sono quasi ferme. La portata della pompa principale invece sale da 99 a 195 kg/s in 45 minuti,
e l'acqua si sposta fra i nodi. Quale legge già presente nel programma produce questo movimento?

## Che cosa dicono i dati già congelati

Lettura esplorativa della prova 74 e del collaudo 63, fatta per scrivere il piano. Orienta l'ipotesi, non è l'esito di P3-R1.

| Osservazione | C4 | Exact-V9 |
| --- | --- | --- |
| Massa del nodo `suction` in 61 rilevazioni | sempre 7.503,397 kg | sempre 7.504,377 kg |
| Pressione di `suction`, da 15 a 60 min | da 6,36 a 9,44 MPa | da 6,37 a 11,11 MPa |
| Pressione del corpo cilindrico a 60 min | 6,64 MPa | 6,64 MPa |
| Portata ricostruita da pressioni e resistenza | entro 0,004 kg/s | entro 0,01 kg/s |

**Ipotesi.** La decisione [ADR 0082](../../docs/adr/0082-steam-drum-liquid-recirculation-closes-on-circulation-demand.md) fa entrare in `suction` esattamente
ciò che la pompa ne toglie. La massa del nodo non può quindi cambiare. Il volume è fisso e pieno di liquido: se l'acqua si scalda di
poco, la pressione sale molto. Più pressione in aspirazione significa più portata. Niente riporta la pressione verso quella del corpo
cilindrico, che cede acqua a un nodo quasi 3 MPa più in alto senza una pompa in mezzo.

ADR 0082 aveva corretto un altro difetto, l'accumulo continuo di acqua nel corpo cilindrico. Una futura riparazione non dovrà riportarlo.

## Verifiche

| Parte | Che cosa | Impianto |
| --- | --- | --- |
| A | Bilancio di massa di ogni nodo; massa di `suction` identica in ogni cifra | no, dati 74 |
| B | Pressione di `suction` e `pressure` ricalcolata da volume, massa ed energia, con C4 e con IF97 | no, dati 74 |
| C | Variazione di portata divisa fra spinta della pompa, pressione di `suction` e pressione di `pressure` | no, dati 74 |
| D | Origine dell'energia che scalda il circuito e dell'acqua che lascia `feedwater-inventory` | sì, una registrazione |
| E | Prova causale: stessa salita con una piccola massa in più o in meno nel solo nodo `suction` iniziale | sì, due corse |

- **D** ripete la salita 74 registrando anche i flussi di massa e di energia di ogni collegamento. Le grandezze già note devono risultare identiche.
- **E** cambia solo lo stato iniziale, non una legge. Se la massa è davvero bloccata, lo scarto iniziale resta invariato fino alla fine e
  sposta la pressione. Se invece esiste un richiamo, lo scarto si riassorbe e l'ipotesi è falsa. L'ampiezza si fissa nel contratto, prima di misurare.
- A, B e C possono già smentire l'ipotesi: in quel caso ci si ferma prima di D ed E.

## Esiti, fissati dal piano di dettaglio

| Esito | Condizione |
| --- | --- |
| `CANONICAL-CONTRACT-CONTRADICTION` | A, B, C, D ed E confermano la causa e il comportamento contraddice un contratto identificato del programma |
| `COHERENT-SLOW-REDISTRIBUTION` | causa confermata, ma nessun contratto è contraddetto |
| `INCONCLUSIVE` | una parte non conferma, o la causa spiega meno del 90% della variazione di portata |

Il caso è al confine: il programma applica ADR 0082 alla lettera, ma il risultato è acqua che sale di pressione da sola. Prima di misurare,
il contratto dovrà elencare le regole scritte da controllare. Se nessuna vieta questo comportamento, l'esito sarà il secondo
e la scelta se riparare passerà a P3-R2.

## Che cosa P3-R1 non farà

- **Non ripara.** Un cambio di legge richiede P3-R2, poi nuove prove R3, R4 e R5.
- **Non ripete P1 e P1A.** Riguardano potenze intermedie e non servono a trovare la causa a 6 MWe. P4 dovrà valutarle.
- **Non decide R6.**

## Lavoro dopo l'approvazione

1. Programma in `eng/diagnostics/P3DriftOwner`, provato su dati noti, e contratto con ampiezze e limiti.
2. A, B e C; solo se confermano, D ed E in processi separati e simultanei.
3. Congelamento, rilettura e revisione.
