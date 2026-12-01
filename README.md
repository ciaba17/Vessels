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
    │   ├── Settings/             asset URP e volume profile
    │   └── Tests/EditMode/       Vessels.Tests.EditMode
    ├── Packages/
    └── ProjectSettings/
```

## Aprire il progetto

```bash
unity open Game
```

In alternativa: Unity Hub → *Add* → cartella `Game/`. Avvio della scena: aprire `Assets/Scenes/Main.unity` e premere Play.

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

In alternativa dall'Editor: *Window → General → Test Runner → EditMode → Run All*.

## Host + client in locale

Non ancora disponibile: arriva con la fase 2 (multiplayer base).
