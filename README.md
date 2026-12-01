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
    │   ├── Art/Materials/        materiali placeholder
    │   ├── Config/               valori di bilanciamento (ScriptableObject)
    │   ├── Editor/               Vessels.Editor: builder del prototipo (solo Editor)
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

In alternativa: Unity Hub → *Add* → cartella `Game/`. Avvio della scena: aprire `Assets/Scenes/Main.unity` e premere Play.

## Comandi

| Azione | Tasto |
|---|---|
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

Nave, giocatore, materiali e oggetti della scena `Main` sono generati dal menu **Vessels → Build Phase 1 Prototype** (codice in `Game/Assets/Editor/`). Le configurazioni in `Assets/Config/` vengono create solo se mancano, quindi la taratura non si perde. Da riga di comando, con l'Editor aperto:

```bash
unity command script eval "Vessels.Editor.PrototypeSceneBuilder.BuildAll();" --project-path Game
```

## Build (batchmode)

```bash
unity build Game --target StandaloneWindows64 --output Game/Build/Windows/Vessels.exe
```

Se l'Editor ha già il progetto aperto, la build passa da quell'Editor (e ne cambia la piattaforma attiva in Windows).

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

## Test manuale della fase 1

1. Aprire `Main` e premere Play: si parte in plancia, dietro la console del timone.
2. Guardare la console e premere E. Tenere W finché la leva rossa è tutta avanti, poi D per qualche secondo: la nave accelera e vira a dritta (vedere i quadranti e l'orizzonte).
3. Premere E per lasciare il timone. Uscire dalla porta a poppa della plancia, attraversare la sala radio (pavimento verde) e uscire sul ponte.
4. Andare a sinistra, scendere la rampa del boccaporto, seguire il corridoio verso poppa ed entrare nella sala macchine (pavimento arancione).
5. Durante tutto il percorso il giocatore non deve scivolare, tremare o attraversare pareti, anche fermo durante la virata.

## Host + client in locale

Non ancora disponibile: arriva con la fase 2 (multiplayer base).
