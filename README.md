# Vessels

Prototipo PvP navale multiplayer in prima persona 3D. Specifica completa: [`NAVAL_PVP_prototipo_spec.md`](NAVAL_PVP_prototipo_spec.md). Scelte tecniche: [`DECISIONS.md`](DECISIONS.md).

## Requisiti

- **Unity 6000.6.11f1** (Unity 6.6) con il modulo *Windows Build Support (Mono)*.
- **Unity CLI** (`unity`) per i comandi qui sotto. Installazione: `curl -fsSL https://unity.com/install.sh | bash` (Linux/macOS) oppure `irm https://unity.com/install.ps1 | iex` (Windows PowerShell).

## Struttura del repository

```
Vessels/
├── NAVAL_PVP_prototipo_spec.md   specifica (fonte di verità)
├── DECISIONS.md                  decisioni tecniche e di design
└── Game/                         progetto Unity
    ├── Assets/
    │   ├── Scenes/Main.unity     scena principale (unica in build)
    │   ├── Scripts/
    │   │   ├── Core/             Vessels.Core: non dipende da altre assembly del progetto
    │   │   ├── Ship/             Vessels.Ship
    │   │   ├── Roles/            Vessels.Roles
    │   │   ├── Combat/           Vessels.Combat
    │   │   ├── Networking/       Vessels.Networking
    │   │   └── UI/               Vessels.UI
    │   ├── AddressableAssetsData/ impostazioni Addressables (usate da Localization)
    │   ├── Art/Materials/        materiali placeholder
    │   ├── Config/               valori di bilanciamento e configurazione (ScriptableObject)
    │   ├── DefaultNetworkPrefabs.asset  prefab di rete (lista generata da Netcode)
    │   ├── Editor/               Vessels.Editor: builder del prototipo (solo Editor)
    │   ├── Localization/         impostazioni, lingue e tabella di stringhe "UI"
    │   ├── Prefabs/              Frigate (nave), CrewMember (giocatore)
    │   ├── Settings/             asset URP e volume profile
    │   └── Tests/
    │       ├── EditMode/         Vessels.Tests.EditMode
    │       └── PlayMode/         Vessels.Tests.PlayMode
    ├── Packages/
    └── ProjectSettings/
```

## Aprire il progetto

```bash
unity open Game
```

In alternativa: Unity Hub → *Add* → cartella `Game/`. Avvio della scena: aprire `Assets/Scenes/Main.unity` e premere Play; compare il menu di connessione (vedi [Giocare in rete](#giocare-in-rete)).

## Comandi

| Azione | Tasto |
|---|---|
| Menu: ospitare una partita / unirsi a una partita | pulsanti *Host game* / *Join game* |
| Camminare | W A S D |
| Correre | Shift sinistro |
| Guardarsi intorno | mouse |
| Prendere / lasciare il timone (guardando la console in plancia) | E |
| Al timone: manetta avanti / indietro | W / S (tenere premuto) |
| Al timone: barra a sinistra / a dritta | A / D (tenere premuto) |
| Al timone: barra al centro | X |
| Riagganciare il cursore | clic sinistro |

Manetta e barra restano dove le lasci: puoi impostare una manovra, lasciare il timone e camminare per la nave. Sulla console: leva rossa = manetta, quadrante sinistro = barra, quadrante destro = velocità.

## Rigenerare nave e scena

Nave, giocatore, materiali e oggetti della scena `Main` (mare, nave, camera di attesa, NetworkManager, menu) sono generati dal menu **Vessels → Build Prototype** (codice in `Game/Assets/Editor/`). Le configurazioni in `Assets/Config/` vengono create solo se mancano, quindi la taratura non si perde; nella tabella di stringhe `UI` vengono aggiunte solo le voci mancanti. Da riga di comando, con l'Editor aperto:

```bash
unity command script eval "Vessels.Editor.PrototypeSceneBuilder.BuildAll();" --project-path Game
```

## Build (batchmode)

```bash
unity build Game --target StandaloneWindows64 --output Game/Build/Windows/Vessels.exe
```

Se l'Editor ha già il progetto aperto, la build passa da quell'Editor (e ne cambia la piattaforma attiva in Windows).

Le tabelle di stringhe viaggiano come contenuto Addressables, costruito a ogni build per la **piattaforma attiva** dell'Editor. Per una build di un'altra piattaforma (per esempio Linux, utile per avviare istanze di prova su Linux) cambiare prima la piattaforma attiva (*File → Build Profiles*), altrimenti il menu della build resta senza testi.

## Test

Con l'Editor **chiuso** (avvia un Editor batchmode proprio):

```bash
unity test Game --mode EditMode --output /percorso/fuori/dal/repo/editmode.xml
```

Con l'Editor **aperto** sul progetto:

```bash
unity command test run --mode editor --project-path Game
```

Test PlayMode (con l'Editor aperto; entrano in Play Mode, quindi vanno lanciati in modo asincrono):

```bash
unity command test run --mode playmode --async-tests true --project-path Game
unity command test status --project-path Game    # ripetere finché status è completed
```

Con l'Editor chiuso: `unity test Game --mode PlayMode --output /percorso/fuori/dal/repo/playmode.xml`.

In alternativa dall'Editor: *Window → General → Test Runner → EditMode / PlayMode → Run All*.

## Giocare in rete

All'avvio compare il menu di connessione:

- **Host game:** avvia una partita su questa macchina (server + giocatore) in ascolto sulla porta indicata.
- **Join game:** si collega all'host all'indirizzo e porta indicati (predefiniti `127.0.0.1` e `7777`, in `Assets/Config/Session.asset`).

Ogni giocatore compare a bordo della fregata su uno dei 4 posti in plancia. Il quinto giocatore viene respinto ("The server is full."). Se l'host chiude, i client tornano al menu ("Disconnected from the server.").

### Più istanze sulla stessa macchina

Gli argomenti da riga di comando avviano la sessione senza passare dal menu:

| Argomento | Valori | Predefinito |
|---|---|---|
| `-mode` | `host`, `client`, `server` (server dedicato, senza giocatore) | nessuno: si apre il menu |
| `-address` | indirizzo dell'host, per `client` | `127.0.0.1` |
| `-port` | porta UDP | `7777` |

Esempio su Windows, dalla cartella della build (`Game/Build/Windows/`):

```bash
Vessels.exe -mode host -port 7777
Vessels.exe -mode client -address 127.0.0.1 -port 7777
Vessels.exe -mode client -address 127.0.0.1 -port 7777
```

Si può anche usare l'Editor come uno dei giocatori: premere Play e scegliere *Host game* o *Join game*. Con `-screen-fullscreen 0 -screen-width 960 -screen-height 540` le finestre stanno affiancate.

## Test manuale della fase 1

1. Aprire `Main`, premere Play e scegliere *Host game*: si parte in plancia, dietro la console del timone.
2. Guardare la console e premere E. Tenere W finché la leva rossa è tutta avanti, poi D per qualche secondo: la nave accelera e vira a dritta (vedere i quadranti e l'orizzonte).
3. Premere E per lasciare il timone. Uscire dalla porta a poppa della plancia, attraversare la sala radio (pavimento verde) e uscire sul ponte.
4. Andare a sinistra, scendere la rampa del boccaporto, seguire il corridoio verso poppa ed entrare nella sala macchine (pavimento arancione).
5. Durante tutto il percorso il giocatore non deve scivolare, tremare o attraversare pareti, anche fermo durante la virata.

## Test manuale della fase 2

Servono 2-4 istanze (vedi [Più istanze sulla stessa macchina](#più-istanze-sulla-stessa-macchina)), anche su PC diversi in rete locale.

1. Avviare un host e 1-3 client. Ognuno compare in plancia su un posto diverso e vede gli altri marinai (capsula blu, la visiera gialla indica dove guardano).
2. Un giocatore (host o client) prende il timone (E guardando la console), porta la manetta avanti tutta (W) e la barra a dritta (D), poi lascia il timone.
3. Mentre la nave accelera e vira, gli altri camminano insieme fino alla sala macchine (percorso del test della fase 1).
4. Su ogni istanza: nessun marinaio scivola, trema o attraversa le pareti; la posizione di ciascuno rispetto alla nave è la stessa su tutte le istanze (per esempio due giocatori fermi uno accanto all'altro lo sono per tutti); la rotta della nave è la stessa per tutti.
5. Il timone può essere preso da un solo giocatore alla volta. Se chi è al timone si disconnette, il timone torna libero.
6. Chiudere un client e avviarne un altro: occupa il posto lasciato libero.
