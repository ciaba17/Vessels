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

## Fase 1 — Nave e movimento (2026-12-01)

### Giocatore a bordo (rischio tecnico principale)
- **Il marinaio è figlio del transform della nave** e usa un `CharacterController`. Il moto della nave lo trascina rigidamente; `CrewMotor` aggiunge solo la camminata relativa al ponte.
- **Ordine di esecuzione:** `ShipController` gira prima di tutto (`DefaultExecutionOrder(-100)`), sposta la nave e chiama `Physics.SyncTransforms()`; poi `CrewMotor` muove il controller contro il ponte del frame corrente. Nave, marinaio e camera si aggiornano tutti in `Update`, nello stesso frame: niente tremolio da disallineamento tra `FixedUpdate` e rendering.
- **Visuale relativa alla nave:** imbardata e beccheggio della camera sono rotazioni locali, quindi la vista ruota con la nave.
- Verificato da test PlayMode: un marinaio fermo durante 10 s di virata a tutta forza si sposta di meno di 2 cm sul ponte; il percorso plancia → sala macchine si completa con la nave in virata e accelerazione.
- **Per la fase 2:** la posizione da sincronizzare è quella locale alla nave (`NetworkObject` del marinaio figlio di quello della nave, `NetworkTransform` in spazio locale). Da verificare sulla documentazione di Netcode installato.

### Nave
- **Modello cinematico** (`ShipKinematics`, funzione pura): la velocità insegue la manetta con accelerazione/decelerazione limitate, la velocità di virata insegue il timone con un'accelerazione angolare limitata (inerzia), il timone ha effetto solo con la nave in moto (pieno effetto da `fullRudderEffectSpeed`). Retromarcia con velocità massima ridotta.
- **Manetta e timone restano dove li si lascia** (`HelmState`): si muovono tenendo premuto il comando, a velocità configurabile. Così il timoniere può lasciare il timone e la nave continua la manovra (necessario per il criterio di accettazione). Manetta continua da -1 a +1, non a scatti come un telegrafo vero: più semplice.
- **Moto sulle onde:** sollevamento, beccheggio e rollio calcolati campionando il mare a prua, poppa, dritta e sinistra, scalati da fattori di risposta. Sono applicati alla root della nave (non a un figlio), così il ponte su cui cammina il giocatore è lo stesso transform che verrà sincronizzato in rete.
- La simulazione avanza in `Update` con `deltaTime` variabile. In fase 2 lo step passerà al tick del server; la logica pura non cambia.
- **Dimensioni:** 62 m (scafo 56 m + prua) per 12 m, più piccola di una fregata reale, perché ogni postazione stia entro 15 s a piedi dal ponte (spec §5). Plancia → sala macchine: circa 9 s camminando.
- Valori iniziali in `Game/Assets/Config/` (`FrigateMovement`, `FrigateWaveMotion`, `SeaConfig`, `CrewMovement`): velocità massima 12 m/s (~23 nodi), virata massima 8°/s, camminata 4 m/s, corsa 6,5 m/s.

### Mare
- **Somma di onde sinusoidali** (`WaveField`, funzione pura della posizione e del tempo), condivisa dalla mesh del mare e dal moto della nave. Il tempo passa da un unico punto (`SeaConfig.CurrentTime`), da sostituire con il tempo di rete in fase 2 perché tutti vedano le stesse onde.
- **Mesh su CPU:** griglia 400 m × 400 m (161×161 vertici) che segue la camera agganciata al passo della griglia, con normali analitiche e onde che si smorzano verso il bordo; oltre, un piano piatto fino all'orizzonte, appena sotto il cavo più basso. Più semplice di uno shader; da spostare su GPU solo se la profilazione lo richiede.
- Nessun collider sul mare: le murate (1,1 m) impediscono di cadere fuori bordo.

### Interni e postazioni
- La nave è costruita con primitive da un builder Editor (`Vessels > Build Phase 1 Prototype`, assembly `Vessels.Editor`, solo Editor, in `Game/Assets/Editor/`). Il builder rigenera materiali, prefab (`Frigate`, `CrewMember`) e gli oggetti della scena `Main`; le configurazioni le crea solo se mancano, così la taratura non si perde.
- Layout: plancia e sala radio nella sovrastruttura sul ponte principale; rampa a sinistra verso il ponte inferiore (corridoio centrale), sala macchine a poppa, deposito munizioni a prua, cannone sul ponte di prua. Pavimenti colorati per riconoscere le stanze (plancia blu, radio verde, sala macchine arancione, deposito giallo).
- Punti di ancoraggio per stanza (`Rooms/...`) e punto di spawn (`SpawnPoints/Bridge`) nel prefab, utili per spawn, compartimenti e zone di danno nelle fasi successive.
- **Postazione minima:** classe base `Station` (una persona alla volta) e `HelmStation`. Si prende e si lascia con *Interact* guardando la console; mentre si è al timone la camminata è bloccata e la vista resta libera. Il sistema completo di postazioni e ruoli è della fase 3.
- Il raycast di interazione ignora i collider del giocatore stesso (il raggio parte dentro il suo `CharacterController`, che altrimenti viene colpito per primo).

### Input e UI
- Si usa il file azioni del template (`InputSystem_Actions`) già impostato come azioni project-wide. Tolta l'interazione *Hold* da `Player/Interact` (serve un tasto a pressione). Aggiunta la mappa `Helm`: `Throttle` (W/S, frecce su/giù), `Rudder` (A/D, frecce sinistra/destra), `CenterRudder` (X), più le associazioni per gamepad.
- **Nessun testo UI in fase 1:** lo stato della nave si legge dagli strumenti fisici sulla console (leva della manetta, ago del timone, ago della velocità) e l'HUD è solo un mirino. Il pacchetto Localization si installa quando serve il primo testo UI (fase 3), dopo averne verificato la versione.
- Clic sinistro riaggancia il cursore se è stato liberato (Esc nell'Editor).

### Assembly
- Codice del giocatore (`Crew/`) e postazioni (`Stations/`) in `Vessels.Roles`, che ora dipende da `Vessels.Core`, `Vessels.Ship` e `Unity.InputSystem`, come da grafo proposto. Mare in `Vessels.Core` (serve sia alla nave sia all'ambiente). Strumenti della console in `Vessels.Ship`.
- Nuova assembly di test `Vessels.Tests.PlayMode` (`Game/Assets/Tests/PlayMode/`), che carica i prefab con `AssetDatabase` e quindi gira solo nell'Editor.

## Fase 2 — Multiplayer base (2026-12-01)

### Pacchetti (versioni risolte dal Package Manager di Unity 6000.6.11f1)
| Pacchetto | Versione | Origine / motivo |
|---|---|---|
| `com.unity.netcode.gameobjects` | 2.14.0 | Ultima versione compatibile nel registro per 6000.6.11f1 (richiede Unity 6000.0+). Spec §3 |
| `com.unity.transport` | 6.6.0 | Integrato (`BuiltIn`) in Unity 6.6, dipendenza di Netcode (che chiede ≥ 2.6.0) |
| `com.unity.localization` | 1.5.14 | Primo testo UI (menu di connessione): le stringhe UI devono essere localizzabili |
| `com.unity.addressables` | 2.11.2 | Dipendenza di Localization (le tabelle di stringhe si caricano tramite Addressables) |

Il codice di rete è scritto sulla documentazione del pacchetto installato (`Library/PackageCache/com.unity.netcode.gameobjects@*/Documentation~` e sorgenti), non a memoria.

### Topologia e connessione
- **Host + client** come modalità principale di test; **server dedicato** già supportato (`-mode server`, nessun marinaio locale). Join tramite **indirizzo IP e porta** (spec §3 lo consente nella fase iniziale): niente Lobby/Relay di Unity Multiplayer Services per ora, quindi nessun collegamento a Unity Cloud.
- **Lobby minima:** un menu con indirizzo, porta, *Host game* e *Join game*, più una riga di stato. Entrando si compare subito a bordo. La scelta di squadra, nave e ruolo del flusso completo (spec §4) arriva con le fasi 3 e 9.
- **Avvio da riga di comando** (per più istanze sulla stessa macchina): `-mode host|client|server`, `-address`, `-port`. Non si usa `-ip` del trasporto: Netcode 2.14 lo rilegge per errore come porta in `UnityTransport.Initialize` e logga un errore. I dati di connessione sono sempre forzati (`SetConnectionData(true, ...)`), così vince anche ciò che il giocatore scrive nel menu.
- **Capienza:** l'approvazione delle connessioni accetta un giocatore solo se c'è un posto libero a bordo (4 per fregata, uno per ogni `Berth` della nave). Chi trova la nave piena riceve il motivo `server_full` e vede "The server is full.".
- Porta predefinita 7777, in `Assets/Config/Session.asset`. Tick rate di Netcode: 30 Hz (predefinito).

### Nave (server autoritativo)
- Il **server simula** la nave (`ShipController`, come in fase 1) e pubblica a ogni frame lo stato planare (posizione, rotta, velocità, velocità di virata, manetta, barra) con il tempo di rete, in una `NetworkVariable` che Netcode invia una volta per tick (`ShipNetworkSync`).
- I **client interpolano** gli snapshot (`ShipSnapshotBuffer`, logica pura testata in EditMode): mostrano la nave 0,1 s indietro rispetto a `ServerTime`; se gli snapshot si interrompono estrapolano col modello cinematico per al massimo 0,5 s (valori in `Assets/Config/ShipNetwork.asset`).
- **Le onde non viaggiano in rete:** il mare usa il tempo di rete (`SeaConfig.TimeSource = ServerTime`) e ogni peer calcola da sé sollevamento, beccheggio e rollio dello scafo dallo stato planare interpolato. Banda minima e scafo sempre coerente con le onde disegnate.
- **Cambia la nota della fase 1:** la simulazione resta in `Update` con `deltaTime` invece di passare al tick del server, così l'host vede la nave fluida senza interpolarsi da solo; gli snapshot portano il proprio timestamp, quindi il client non dipende dal passo del server.
- Ordine di esecuzione sui client: `ShipNetworkSync` (−101) applica il campione, poi `ShipController` (−100) posiziona lo scafo e sincronizza la fisica, poi il marinaio locale cammina: lo stesso schema anti-tremolio della fase 1.
- Semplificazione: lo stato passa in una `NetworkVariable` (affidabile) invece che in messaggi inaffidabili. Basta fino a ~150 ms; se la perdita di pacchetti crea scatti si passa a un RPC inaffidabile con lo stesso buffer.

### Giocatori a bordo
- La nave è un `NetworkObject` piazzato nella scena. Il server crea il marinaio di ogni giocatore quando quel client ha finito di sincronizzare la scena (`SynchronizeComplete`, come raccomandato dalla documentazione per il parenting a oggetti di scena), lo assegna al primo posto libero (`CrewRoster`, testato in EditMode) e lo rende **figlio della nave in spazio locale** (`TrySetParent(..., worldPositionStays: false)`).
- **Posizione del marinaio: autorità del proprietario** (`NetworkTransform` in modalità *Owner*, *In Local Space*, solo posizione e imbardata). La spec §13 elenca ciò su cui il server è autoritativo (navi, sistemi, danni, salute, minigiochi) e non include la posizione a piedi; il proprietario muove sé stesso senza latenza, gli altri lo vedono interpolato in coordinate della nave, quindi le virate non creano scarti. Semplificazione: nessun controllo anti-cheat sul movimento a piedi.
- Sul proprietario girano input, camminata, camera, audio listener e mirino; altrove il marinaio è un corpo visibile (capsula con visiera che indica la direzione) mosso dal `NetworkTransform` (`CrewNetworkPresence`). Senza un marinaio locale (menu, server dedicato) è attiva una camera di attesa sulla nave (`StandbyCamera`).
- **Correzione dalla fase 1:** il centro del `CharacterController` è alzato di `skinWidth`. Prima l'origine del marinaio a riposo stava 4 cm sotto il punto di equilibrio e il controller lo risollevava a un istante casuale (causa dell'instabilità del test "fermo durante la virata"). Ora un marinaio posato su un ponte è già a riposo.

### Postazioni (server autoritativo)
- `Station` diventa un `NetworkBehaviour`: chi occupa la postazione è una `NetworkVariable` scritta solo dal server. Il client chiede di occupare o lasciare con un RPC; il server controlla che sia libera e che il marinaio sia a portata (raggio di interazione + tolleranza di 1 m per il ritardo con cui il server vede la sua posizione, in `CrewMovement.asset`). Se il giocatore si disconnette la postazione si libera.
- Al timone il client invia l'input delle leve solo quando cambia (RPC affidabile); il server lo applica a ogni frame finché la postazione è occupata e scarta valori non finiti. Leve e strumenti sui client seguono lo stato della nave ricevuto dal server.
- Netcode in client-server permette ai client di risalire solo al proprio player object: ogni client conosce quindi l'occupante solo se è sé stesso, gli altri sanno soltanto che la postazione è occupata. Basta per la fase 2; la fase 3 aggiungerà ciò che serve all'interfaccia delle postazioni.
- Fuori da una sessione (test PlayMode della fase 1) le postazioni funzionano in locale come prima.

### Assembly
- `Vessels.Ship` e `Vessels.Roles` referenziano `Unity.Netcode.Runtime`: il gioco è server autoritativo in ogni sistema (nave, postazioni, e poi danni, incendi, minigiochi), e duplicare ogni sistema in un adattatore di rete separato non giustificherebbe il costo. La logica pura (modello della nave, buffer di snapshot, assegnazione dei posti) resta senza dipendenze da Netcode.
- `Vessels.Networking` contiene l'infrastruttura di sessione: avvio host/client/server, approvazione e spawn dei marinai, clock del mare. `Vessels.UI` dipende da `Networking` e `Localization`. Il grafo resta aciclico e `Vessels.Core` non dipende da nulla (verificato da `AssemblyGraphTests`).
- La lista dei prefab di rete è quella generata e mantenuta da Netcode (`Assets/DefaultNetworkPrefabs.asset`).

### UI e localizzazione
- Tabella di stringhe `UI` (inglese, `Assets/Localization/`). Il builder aggiunge solo le voci mancanti con il testo sorgente inglese: il testo modificato nella tabella e le traduzioni non vengono mai sovrascritti. I testi del menu sono legati alla tabella con `LocalizeStringEvent`; i messaggi di stato sono `LocalizedString` scelti dal codice.
- uGUI con `Text` legacy e font integrato: evita di importare le *TMP Essential Resources* nel progetto. Si potrà passare a TextMeshPro quando serviranno font più curati.
- Addressables è impostato per costruire il proprio contenuto a ogni build del player (impostazione di progetto, non preferenza locale), altrimenti le tabelle di stringhe mancano nella build. Il contenuto è costruito per il **target attivo**: per una build di un'altra piattaforma bisogna prima cambiare il target attivo.

### Test
- EditMode: buffer di snapshot (interpolazione, rotta attraverso il nord, estrapolazione limitata) e assegnazione dei posti.
- PlayMode: un host nella vera scena `Main` riceve il marinaio sul primo posto, figlio della nave, con camera e input attivi; occupa il timone tramite il flusso validato dal server e la manetta si muove con la tastiera di test. Il test isola l'input (disattiva i dispositivi reali e ignora il focus dell'Editor) e ripristina tutto alla fine.
- Più processi (build Linux headless + Editor in Play Mode), verificato il 2026-12-01: con host e 3 client la nave ha virato di circa 77° accelerando fino a 12 m/s, e nessun marinaio si è spostato sul ponte di più di 0,01 cm, sia visto dal client che guida sia visto dal server per i marinai dei client. Un client ha camminato 12 m in linea retta durante la virata, ad altezza costante. Il quinto giocatore è respinto con "server pieno"; il posto lasciato da un client che esce va al successivo.
