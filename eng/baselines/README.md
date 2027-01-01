# Codice precedente per le riletture

Ogni contratto di prova vincola gli alberi `src` e `tests` per cui è stato scritto. Prima di una modifica successiva
quegli alberi vengono archiviati qui, così le prove restano rileggibili. Gli archivi non si sovrascrivono.

| Archivio | Prove | Comando |
| --- | --- | --- |
| `src-tests-before-integration59.zip` | 25–58 | `baseline-restore` |
| `src-tests-after-r3-review62.zip` | qualifica 61, revisione 62 | `baseline-restore-r3` |
| `src-tests-after-r4-recheck64.zip` | collaudo 63, prova 64 | `baseline-restore-r4` |
| `src-tests-after-r4-recheck68.zip` | riparazione 67, prova 68 | `baseline-restore-68` |
| `src-tests-after-p3r1-94.zip` | contratti 72, 74, 76, 79, 83, 87, 92 e 94 | `baseline-restore-94` |
| `src-tests-after-r3-104.zip` | qualifica 104 | `baseline-restore-104` |
| `src-tests-after-r5-106.zip` | contratti 105 e 106 | `baseline-restore-106` |
| `src-tests-after-r5-111.zip` | contratti 109, 110 e 111 | `baseline-restore-111` |
| `src-tests-after-p4-113.zip` | contratto 113 | `baseline-restore-113` |
| `src-tests-after-r5-122.zip` | contratti da 118 a 122 | `baseline-restore-122` |
| `src-tests-after-p5-124.zip` | contratto 124 | `baseline-restore-124` |

I comandi appartengono a `R3Protocol` e ricostruiscono una cartella nuova, fuori dal progetto, verificandone le
impronte. Le istruzioni complete sono nell'[handoff](../../docs/PROJECT.md#handoff).
