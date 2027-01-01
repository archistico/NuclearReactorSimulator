# P4, documento 112: la pressione si ferma da sola; criteri della manovra 5→6→5

**Proposta da approvare.** Chiude il dubbio lasciato aperto dalla [revisione 110](r4-materiality-recheck110-review.md) e fissa i criteri di P4 prima di eseguirla.

## La pressione

La revisione 110 dice che a fine prova la pressione saliva ancora e rimanda qui per causa e rimedio. Lo [studio lungo](../frozen-evidence/p4-load-step108/long-hold.txt)
mostra che **non serve un rimedio**: è un assestamento lento, che finisce poco dopo l'ora osservata da R4.

| Candidato a 6 MWe, tempo dall'inizio | Pressione | Livello | Valvola | Potenza |
| --- | ---: | ---: | ---: | ---: |
| 1.880 s | 6,163 MPa | 0,512 | 92,7% | 6,014 MWe |
| 3.080 s | 6,401 | 0,495 | 68,2% | 6,007 |
| 4.280 s | 6,642 | 0,477 | 56,2% | 6,000 |
| 5.480 s | 6,644 | 0,477 | 57,2% | 6,000 |
| 11.480 s | **6,645** | **0,478** | **57,4%** | **6,000** |

A 5 MWe costanti il candidato resta fermo per tre ore. È stata provata anche una correzione della potenza del reattore in base alla pressione: non serve e non si adotta.

Lo studio non è una qualifica. La discesa a 5 MWe è stata provata a lungo solo con quella correzione, quindi senza resta da misurare in P4.

## Un limite da dichiarare

Tornando a 5 MWe la valvola resta verso il 45–70% invece del 29%. La portata della turbina nel modello è il minimo fra la sua legge e la portata delle
valvole: quando il carico scende, il vapore fra valvola e turbina resta a circa 5,2 MPa. È così anche in Exact-V9. Per questo il criterio «la valvola torna vicino al
valore iniziale» del [documento 108](p4-load-control-design108.md) va tolto. Cambiare quella legge sposterebbe anche il punto a 5 MWe.

## Manovra di P4

1. 600 s a 5 MWe.
2. Dieci comandi da +0,1 MWe, uno al minuto, ciascuno dopo la potenza termica corrispondente; 5.400 s a 6 MWe.
3. Dieci comandi da −0,1 MWe allo stesso ritmo; 3.600 s a 5 MWe.

## Criteri

| Criterio | Limite |
| --- | ---: |
| Scatti, apertura dell'interruttore, idraulica non convergente | nessuno |
| Angolo generatore-rete, ogni passo | < 1,571 rad |
| Frequenza, ogni passo | 49,9–50,1 Hz |
| Pompa principale, ogni secondo | 95–105 kg/s |
| Livello nel corpo cilindrico, ogni secondo | 0,45–0,55 |
| Conservazione di massa ed energia | limiti di R3, ogni passo |
| Ultimi 1.200 s a 6 e a 5 MWe: potenza | entro 0,05 MWe |
| Ultimi 1.200 s: variazione di pressione | ≤ 0,05 MPa |
| Ultimi 1.200 s: variazione di livello | ≤ 0,005 |
| Due processi | identici |
| Ripresa da uno stato intermedio a 6 MWe | prosecuzione identica |

Un solo tentativo; nessuna soglia cambia dopo la misura. I limiti nuovi sono scelti conoscendo lo studio, con margine: P4 verifica che il comportamento sia ripetibile e completo,
non è una previsione alla cieca. Dopo P4 resta la decisione R6, con la missione 5→6→5 e il manuale.
