# Decisioni di progetto

Registro delle scelte prese durante lo sviluppo, con il motivo. Le voci più recenti stanno in fondo a ogni fase.

## Fase 0 — Setup progetto (2026-12-01)

### Editor e progetto
- **Unity 6000.6.11f1** (ultima release 6.6 disponibile al 2026-12-01), architettura x86_64. Versione fissata in `Game/ProjectSettings/ProjectVersion.txt`.
- **Progetto Unity nella sottocartella `Game/`** (scelta dell'utente): la root del repository resta per spec e documentazione. Nome prodotto (`productName`): `Vessels`.
- **Template URP 3D** creato con la Unity CLI (`unity projects create --template 3d --bare`). `--bare` evita lo scaffolding extra della CLI (Cinemachine, autenticazione, Remote Config, Cloud Save), non richiesto in fase 0.
- **Nessun collegamento a Unity Cloud per ora** (scelta dell'utente). Va fatto con `unity projects link cloud` quando servono Relay/Lobby (fase 2, se si sceglie Relay) o Vivox (fase 8).
- **Modulo Windows Build Support (Mono)** installato sull'Editor Linux di sviluppo, per produrre build Windows (piattaforma della spec). Scripting backend: Mono (default); IL2CPP non serve per il prototipo.
- Rimossi i file tutorial del template (`Assets/TutorialInfo/`, `Assets/Readme.asset`). `SampleScene` rinominata `Main` (unica scena in build); il suo volume profile rinominato `MainSceneProfile`.
- **Active Input Handling: solo Input System** (impostazione già data dal template). Il file di azioni di default del template (`InputSystem_Actions.inputactions`) resta come base per la fase 1.
- **`Run In Background` attivo**: serve per avviare più istanze sulla stessa macchina (spec §13) senza che quelle non in primo piano si fermino.

### Pacchetti (versioni risolte dal Package Manager di Unity 6000.6.11f1)
La compatibilità con Unity 6.6 è garantita dal fatto che le versioni sono quelle fornite dal template o integrate (`BuiltIn`) nell'Editor 6000.6.11f1, e il progetto compila senza errori.

| Pacchetto | Versione | Origine / motivo |
|---|---|---|
| `com.unity.render-pipelines.universal` | 17.6.0 | Template URP (spec §3) |
| `com.unity.inputsystem` | 1.20.1 | Template (spec §3) |
| `com.unity.test-framework` | 1.8.0 | Aggiunto come dipendenza diretta per i test automatici (spec §15) |
| `com.unity.ugui` | 2.6.0 | Template |
| `com.unity.ide.rider` | 3.1.0 | Template (integrazione IDE) |
| `com.unity.ide.visualstudio` | 2.0.28 | Template (integrazione IDE) |
| `com.unity.collab-proxy` | 2.14.0 | Template (Unity Version Control); non usato, il progetto usa git |
| `com.unity.pipeline` | 1.0.1 | Strumento di sviluppo: permette di pilotare l'Editor da riga di comando (compilazione, test, Play Mode). Non è usato dal codice di gioco |

Netcode for GameObjects e Unity Transport **non** sono installati in fase 0: si installano in fase 2, dopo aver verificato la versione compatibile con 6000.6.11f1 e letto la relativa documentazione.

### Assembly e cartelle
- Assembly con prefisso `Vessels.` per evitare collisioni con assembly di terze parti dal nome generico: `Vessels.Core`, `Vessels.Ship`, `Vessels.Roles`, `Vessels.Combat`, `Vessels.Networking`, `Vessels.UI` (corrispondono ai moduli `Core`…`UI` di CLAUDE.md), ognuna in `Game/Assets/Scripts/<Modulo>/`.
- **Grafo attuale:** `Vessels.Core` non dipende da nulla; tutte le altre dipendono solo da `Vessels.Core`. Le dipendenze tra moduli si aggiungono quando servono davvero.
- **Grafo proposto (da confermare fase per fase):** `Ship → Core`; `Roles → Core, Ship`; `Combat → Core, Ship`; `Networking → Core, Ship, Roles, Combat`; `UI → Core, Ship, Roles, Combat`. I moduli comunicano tramite eventi definiti in `Core` dove possibile.
- Il test `AssemblyGraphTests` (EditMode, `Game/Assets/Tests/EditMode/`) verifica che le 6 assembly esistano, che `Vessels.Core` non dipenda da altre assembly del progetto e che il grafo resti aciclico.
- Finché le assembly non contengono script, Unity mostra un warning "will not be compiled, because it has no scripts associated with it" per ciascuna. È atteso in fase 0 e sparisce con il codice della fase 1.

### Build e test
- Build e test si lanciano con la Unity CLI (`unity build`, `unity test`): sono comandi batchmode e non serve uno script di build personalizzato. Comandi esatti in `README.md`.
- Output delle build in `Game/Build/<Piattaforma>/` (ignorato da git).
