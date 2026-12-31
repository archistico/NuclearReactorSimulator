# Passo composto dalla base della prova 28

La prova 28 ha previsto, senza eseguirlo, un passo da 6.578.744 a 5.948.661 sul
massimo dei 75 residui originali. Il controllo offline preliminare di questa prova
lo respinge: massa ed energia di `steam`, ammesse separatamente, insieme portano
il nodo oltre la saturazione, fuori dal ramo del centro. Il passo respinto e il
suo attraversamento sono registrati nelle previsioni; non viene misurato.

## Correzione

Direzioni, ampiezze, obiettivo e vincoli restano quelli della prova 28. Per ogni
nodo che cambierebbe ramo si aggiunge un vincolo congiunto su massa ed energia:

- due raggi a ±0,01 rad dal passo individuano la retta locale del confine;
- è ammesso il 90% della distanza fra il centro e quella retta;
- il programma si ripete finché nessuno dei dodici nodi iniziali cambia ramo.

Ogni coordinata fluida composta resta inoltre entro 0,000999 dal centro: due
direzioni che condividono una coordinata potrebbero sommarsi oltre il dominio
della console, 0,001. Un primo preflight ha respinto questo caso prima di ogni
misura; il contratto è stato rigenerato con il vincolo.

Il confine è calcolato dal solo risolutore C4, senza passi runtime. È un vincolo
sullo stato iniziale; i checkpoint successivi restano coperti dai controlli di
fase e regime.

## Misura e giudizio

Si misurano un quarto, metà e intero passo, con baseline storica e centro, tutto
ripetuto due volte: **10 ricette**, un batch, al massimo **32 passi runtime**.
Le soglie di giudizio sono quelle delle prove 25 e 27, senza modifiche, compresa
l'uguaglianza esatta fra pressioni iniziali misurate e risolte offline.

Un esito non conforme viene conservato. Il passo resta dentro ampiezze misurate:
non è una ricerca a più passi, non installa un seed e non qualifica R3.

## Comandi

```powershell
dotnet build eng/diagnostics/R3Protocol -c Release
dotnet eng/diagnostics/R3Protocol/bin/Release/net10.0/R3Protocol.dll trial29 review
```
