# CLAUDE.md

Guida operativa per Claude Code in questo repository.

## Progetto

- Prototipo PvP navale 3D in prima persona, multiplayer. Unity 6.6, PC (Windows), URP, Input System, Netcode for GameObjects + Unity Transport.
- **Fonte di verità:** `NAVAL_PVP_prototipo_spec.md` (in italiano). Leggila prima di iniziare qualsiasi lavoro. Questo file contiene solo regole operative: i dettagli di gioco stanno nella spec (§4-§10 regole, ruoli, sistemi, danni, stallo; §13 architettura; §14 fasi). Se spec e questo file si contraddicono, segnalalo all'utente invece di scegliere da solo.
- **Stato attuale:** fase 2 completata (multiplayer base: host/client, lobby minima, nave e marinai sincronizzati). Prossima: fase 3 (postazioni e ruoli). Aggiorna questa riga a ogni fase completata.

## Workflow

- Lavora **una fase alla volta** (spec §14). Non iniziare la fase N+1 finché i criteri di accettazione della fase N non sono soddisfatti.
- Ogni fase deve lasciare il progetto compilabile e avviabile.
- A fine fase scrivi un riepilogo breve: cosa è stato fatto, cosa no, come testarlo (spec §15).
- Requisito ambiguo: scegli il comportamento più semplice, annotalo in `DECISIONS.md` e vai avanti. Non bloccarti. Se una parte è troppo costosa o rischiosa, proponi una semplificazione in `DECISIONS.md` e procedi con quella.
- Funzionalità marcate "fuori scope" (spec §2, §16): non implementarle, ma mantieni l'architettura aperta a esse.
- Idee non richieste vanno in `IDEAS.md`. Problemi noti vanno in `KNOWN_ISSUES.md` (fase 10).
- Non fare commit né push se l'utente non lo chiede.
- **Fail-closed:** se non puoi eseguire un'operazione o rispettarne i requisiti, fermati, spiega il problema e chiedi indicazioni. Non inventare workaround, sostituzioni o alternative che alterino lo scopo, i requisiti o il risultato richiesto. Procedi con un'alternativa solo dopo l'approvazione dell'utente.

## Lingua

- **Italiano:** documentazione di progetto (spec, design doc, `DECISIONS.md`, `IDEAS.md`, `KNOWN_ISSUES.md`, riepiloghi di fase, questo file).
- **Inglese:** tutto ciò che riguarda la programmazione e il gioco: codice, identificatori, commenti, messaggi di commit, nomi di asset e scene, testo di gioco e UI.
- Le stringhe UI sono sempre localizzabili, mai hardcoded nel codice.

## Bilanciamento e configurazione

- Nessun valore di bilanciamento hardcoded (danni, tempi, vita, cooldown, respawn, pesi del punteggio): va in ScriptableObject o file di config. I numeri della spec sono valori iniziali da tarare.
- In generale niente numeri magici: usa costanti con nome o configurazione.

## Architettura

- Assembly definitions previste: `Core`, `Ship`, `Roles`, `Combat`, `Networking`, `UI`. Creale in fase 0. Proposta: `Core` non dipende da nulla, il grafo delle dipendenze resta aciclico.
- **Server autoritativo** su posizione e velocità delle navi, stato dei sistemi, danni, salute dei giocatori ed esito dei minigiochi. Il client esegue l'interazione, il server ne convalida l'esito.
- Damage, incendi, ordini del capitano e messaggi radio sono messaggi di rete **affidabili**.
- I giocatori a bordo sono salvati **relativi alla nave** (parent o equivalente), sia in locale sia in rete. È il rischio tecnico principale delle fasi 1 e 2: nessuno scivolamento o tremolio durante virate e accelerazioni.
- Interpolazione per navi e giocatori. Target di gioco: fino a ~150 ms di latenza.
- Movimento nave: cinematico semplificato (velocità, accelerazione, virata con inerzia). Niente fluidodinamica.
- Il codice deve funzionare anche con un server dedicato futuro. Deve essere possibile avviare più istanze sulla stessa macchina.
- Preferisci eventi a riferimenti incrociati tra componenti. Classi piccole.
- Mantieni generici `ShipClass`, `Role`, `Weapon` ed `Era` (spec §16).
- Voce: Vivox o altra soluzione con posizionamento 3D. Fino alla fase 8 va bene la chat testuale come sostituto. Il canale radio di flotta permette di trasmettere solo all'addetto alle comunicazioni.

## Pacchetti e networking

- Prima di installare un pacchetto, verifica la versione esatta compatibile con Unity 6.6 e registrala in `DECISIONS.md`.
- Prima di scrivere codice di rete, leggi la documentazione della versione installata di Netcode e Unity Transport. Non fidarti delle API che ricordi: cambiano tra versioni.

## Unity

- Aggiungi un `.gitignore` per Unity in fase 0 (almeno `Library/`, `Temp/`, `Logs/`, `Obj/`, `Build/`, `UserSettings/`). Non versionare file generati.
- Versiona i file `.meta` insieme agli asset. Sposta o rinomina asset solo dall'Editor o con `git mv` insieme al rispettivo `.meta`.

## Build, avvio e test

Progetto Unity in `Game/` (Unity 6000.6.11f1). Comandi dalla root del repository, con la Unity CLI (`unity`):
- **Build batchmode (Windows):** `unity build Game --target StandaloneWindows64 --output Game/Build/Windows/Vessels.exe`
- **Test con Editor chiuso:** `unity test Game --mode EditMode --output <cartella fuori dal repo>/editmode.xml` (exit 0 = tutti passati, 8 = test falliti).
- **Test con Editor aperto:** `unity command test run --mode editor --project-path Game` (`unity test` rifiuta un progetto già aperto). PlayMode: `unity command test run --mode playmode --async-tests true --project-path Game`, poi `unity command test status` fino a `completed`.
- **Rigenerare nave, giocatore e scena:** menu `Vessels > Build Prototype` oppure `unity command script eval "Vessels.Editor.PrototypeSceneBuilder.BuildAll();" --project-path Game`. Non modificare a mano prefab e oggetti generati: cambia il builder.
- **Aprire il progetto:** `unity open Game`; attendere con `unity status --until-ready --project-path Game`. Il pacchetto `com.unity.pipeline` permette di pilotare l'Editor aperto (`unity command ...`).
- **Host + client in locale:** menu *Host game* / *Join game* all'avvio, oppure argomenti `-mode host|client|server`, `-address`, `-port` sulla build (non `-ip`: vedi `DECISIONS.md`). Dettagli e test manuale multiplayer in `README.md`.
- **Build per un'altra piattaforma** (es. Linux per istanze di prova): cambiare prima la piattaforma attiva, perché il contenuto Addressables (tabelle di stringhe) si costruisce per quella.

Layout:
- `Game/Assets/Scenes/Main.unity`: unica scena in build.
- `Game/Assets/Scripts/<Modulo>/`: un'assembly per modulo, `Vessels.Core`, `Vessels.Ship`, `Vessels.Roles`, `Vessels.Combat`, `Vessels.Networking`, `Vessels.UI`. `Vessels.Core` non dipende da nulla; grafo proposto in `DECISIONS.md`.
- `Game/Assets/Tests/EditMode/`: assembly `Vessels.Tests.EditMode`. `AssemblyGraphTests` verifica che il grafo delle assembly resti aciclico e che Core non dipenda da altro.
- `Game/Assets/Tests/PlayMode/`: assembly `Vessels.Tests.PlayMode` (solo Editor), test di accettazione con i prefab reali.
- `Game/Assets/Editor/`: assembly `Vessels.Editor` (solo Editor), builder del prototipo. `Game/Assets/Config/`: valori di bilanciamento e configurazione. `Game/Assets/Prefabs/`: `Ships/Frigate`, `Crew/CrewMember`. `Game/Assets/Localization/`: tabella di stringhe `UI`.
- `Game/Build/`: output delle build, ignorato da git.

## Filosofia di ingegneria

- Preferisci soluzioni semplici. Ogni astrazione deve giustificare la propria esistenza.
- Riusa il codice esistente prima di introdurre un nuovo sistema. Evita dipendenze e framework non necessari.
- Non fare refactor di codice non correlato.
- Profila prima di ottimizzare.
- Correttezza, sicurezza e prestazioni non si sacrificano per avere meno righe.

