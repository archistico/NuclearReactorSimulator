# Revisione di VR4

**Esito registrato: `REFERENCE-GAP-NO-CANONICAL-PRODUCTION-CONFIG`. Proposta: accettarlo come mancanza dichiarata, non bloccante
per P3-R1. Serve l'approvazione dell'utente.**

Il [contratto 87](vr4-decay-heat87.md) è stato eseguito una sola volta il 31 dicembre 2026. Rilettura identica; `src` e `tests` invariati.

## Le cinque risposte richieste da VR0

**1. Edizione e ambito.** ANSI/ANS-5.1-2014, riconfermata nel 2023, risulta l'edizione corrente nel
[negozio ANSI](https://webstore.ansi.org/standards/ansi/ansians2014r2023-2513577). Riguarda reattori ad acqua leggera con combustibile
inizialmente a U-235 e U-238. Il sito ha rifiutato la lettura automatica: edizione e ambito vengono dal riassunto del motore di
ricerca e coincidono con quanto registrato in VR0. Consultazione del 31 dicembre 2026.

**2. Tabella numerica.** Non trovata una copia pubblica e autorevole dei coefficienti.

- [ORNL/TM-2014/154](https://www.osti.gov/servlets/purl/1163576) applica l'edizione 2005 e ne mostra la forma, una somma di 23
  esponenziali per nuclide. Per i parametri rimanda allo standard.
- Due rapporti ORNL confrontano ORIGEN con edizioni precedenti: [la libreria di Croff](https://www.osti.gov/servlets/purl/6463680) e
  [ORNL/TM-2003/118](https://info.ornl.gov/sites/publications/Files/Pub57380.pdf). La ricerca nei testi non ha mostrato una tabella utilizzabile.
- I documenti NRC trovati non erano leggibili automaticamente e **non sono stati esaminati**. Restano la prima pista gratuita.

**3. Collegamento nel programma.** In 953 file di `src` nessuno usa i tipi del calore di decadimento fuori dalle loro cartelle. Il
circuito primario riceve zero nella condizione iniziale; tre solutori di controllo ricopiano quel valore.

**4. Definizione da valutare.** Non esiste. Exact-V9, il candidato C4 e le altre 18 condizioni iniziali hanno potenza di
decadimento zero e nessun modello collegato. Per confronto, la potenza di fissione è 33,0 MW in Exact-V9 e 33,9 MW nel candidato.

**5. Conseguenze.**

- **M10 e P3-R1 non sono bloccati.** Riguardano il funzionamento in potenza, dove il contributo è assente e non sbagliato.
- **Dopo uno spegnimento il calore da smaltire è sottostimato** in tutti gli scenari. Resta solo quello già immagazzinato.
- **Nessuna conformità ad ANS-5.1** può essere dichiarata.
- **M12.5 deve prima definire il modello.** Servono una tabella utilizzabile e una scelta: ANS-5.1 riguarda reattori ad acqua leggera,
  mentre l'impianto simulato si ispira a un RBMK moderato a grafite. L'applicabilità andrà motivata.

## Documentazione

Il manuale utente e la pagina sulla perdita di alimentazione dichiaravano già il limite. Corretti `README.md`, che elencava il calore
di decadimento fra le funzioni attive, e `docs/KNOWN_MODEL_LIMITATIONS.md`, che non diceva che è assente.

## Da accettare esplicitamente

1. VR4 si chiude senza un confronto numerico: non c'è nulla da confrontare.
2. La fonte dei coefficienti resta un requisito aperto di M12.5, insieme ai tempi già fissati da 1 s a 1 giorno.

Dopo l'approvazione si può preparare VR5, la decisione complessiva su VR1–VR4. È un documento, senza nuove misure.
