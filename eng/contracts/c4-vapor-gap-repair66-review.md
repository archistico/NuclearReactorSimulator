# Esito della riparazione 66

**Modifica non accettata con i limiti fissati; `src` è stato ripristinato.** La versione candidata e le misure
sono in [evidenze](../frozen-evidence/c4-vapor-gap-repair66/candidate-result.txt).

| Controllo | Risultato |
| --- | --- |
| Stati già risolti | nessuno cambiato su 8,6 milioni di confronti |
| Stati aggiunti | tutti nei due intervalli; nessuna energia senza risposta |
| Stato che ha fermato R4 | risolto: 6,403 MPa |
| Temperatura rispetto a IF97 | errore massimo 0,091 K, limite 0,1 K |
| Qualifica R3 ripetuta | cinque file di record identici a quelli della prova 61 |
| 1.679 osservazioni storiche | identiche |
| Suite ordinaria ed evidenze correnti | 1.411 superati, zero fallimenti; PASS |
| **Variazione di pressione per passo** | **non conforme:** 3,9e-4, limite 1e-5 |
| **Pressione mai decrescente** | **non conforme:** 88 passi |
| **Pressione rispetto a IF97** | **non conforme:** 0,43%, limite 0,1% |

Il primo tentativo partiva dal punto sbagliato dove, a bassa pressione, risponde un altro ramo di C4. È stato
corretto; i numeri sopra riguardano la seconda versione.

## Perché i tre limiti non sono raggiungibili

La riparazione deve lasciare identici gli stati esistenti, che hanno già piccoli salti ed errori propri.

- **Continuità:** nei 26 volumi oltre il limite, una linea retta fra i due valori esistenti lo supererebbe
  comunque. Tutti i 1.963.665 stati aggiunti hanno pressione e temperatura comprese fra quei due valori.
- **Accuratezza:** da 0,005 MPa in su l'errore massimo è 0,074%. Il limite è superato solo sotto 0,005 MPa,
  dove la tabella esistente arriva all'1,2%.

L'errore è nei criteri: chiedevano al raccordo più di quanto consentano i valori che deve unire.

## Criteri proposti, da approvare

Sono formulati dopo avere visto le misure e sostituirebbero soltanto i tre limiti non conformi:

1. pressione e temperatura aggiunte sempre comprese fra i due valori esistenti confinanti;
2. errore di pressione rispetto a IF97 ≤ 0,1% da 0,005 MPa in su;
3. sotto 0,005 MPa, errore non superiore a quello massimo della tabella esistente.

## Test storico R1

Il test esplicito R1 termina con un errore sull'impronta del modello, **anche con il codice originale**: deriva
da modifiche precedenti. Il confronto delle 1.679 osservazioni viene prima di quel controllo ed è conforme.
