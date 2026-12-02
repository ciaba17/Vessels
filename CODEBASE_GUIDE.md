# Guida al codice — Vessels (per chi parte da zero con Unity)

Questa guida spiega come funziona il prototipo **Vessels**, partendo dal presupposto che tu conosca i fondamenti della programmazione (variabili, funzioni, classi, cicli, array) ma **non** Unity e non il networking. I concetti nuovi vengono introdotti nel momento in cui servono per capire il codice.

**Stato descritto:** fase 2 completata (multiplayer base), come indicato in `CLAUDE.md`. Le regole di gioco complete sono in `NAVAL_PVP_prototipo_spec.md`, le scelte tecniche motivate in `DECISIONS.md`.

**Convenzioni di questa guida**

- Salvo diversa indicazione, i percorsi sono relativi a `Game/Assets/` (es. `Scripts/Ship/ShipController.cs`).
- Il codice è in inglese (identificatori, commenti), la documentazione in italiano. In questa guida i nomi di classi, metodi e file restano in inglese, scritti `così`.
- Le sezioni sono pensate per essere lette in ordine. Se hai fretta, la sezione 12 («Dove si trova cosa») ti porta direttamente al file giusto.
- Dove il codice non permette di essere certi di qualcosa, lo dico esplicitamente (sezione 13) invece di dedurlo.

## Indice

1. Cos'è Vessels e cosa fa oggi
2. Unity in 15 minuti
3. Come è organizzata la cartella del progetto
4. Il filo conduttore: logica pura + componenti sottili
5. I sistemi del gioco, uno alla volta (mare, nave, marinaio, postazioni)
6. Nozioni di rete (multiplayer) da sapere prima di leggere il networking
7. Il networking di Vessels
8. Percorsi di esecuzione: cosa succede, passo per passo
9. Come comunicano tra loro gli script
10. Configurazione, Editor builder e test
11. Pacchetti e tecnologie usate
12. Dove si trova cosa
13. Stato attuale, limiti e punti da verificare
14. Come orientarsi da soli (esercizi)
15. Glossario

---

## 1. Cos'è Vessels e cosa fa oggi

**Vessels** è un prototipo di gioco PvP navale in prima persona (cioè vedi il mondo dagli occhi del tuo personaggio), pensato per più giocatori online. Ogni giocatore è un **marinaio** che cammina sul ponte di una nave e, in futuro, occuperà ruoli diversi (timoniere, artigliere, ecc.). Il gioco finale prevede combattimento tra navi; oggi esiste solo la parte di base.

Il lavoro è diviso in **fasi** (definite nella spec). Ciò che esiste ora:

| Fase | Contenuto | Stato |
|---|---|---|
| 0 | Struttura del progetto, assembly, test di base | fatta |
| 1 | Una nave che si muove sul mare e un marinaio che ci cammina sopra senza scivolare | fatta |
| 2 | Multiplayer: host/client, menu minimo, nave e marinai sincronizzati | fatta |
| 3 | Postazioni e ruoli | **prossima**, non iniziata |

In concreto, oggi puoi:

- avviare il gioco e vedere una fregata su un mare con onde;
- creare una partita (**Host**) o unirti a una (**Join**) tramite indirizzo e porta;
- camminare sul ponte della nave in prima persona;
- avvicinarti alla console del timone, «occuparla» e governare nave (manetta e timone);
- vedere gli altri giocatori muoversi a bordo, mentre la nave si muove, senza scivolamenti.

Non esistono ancora: armi, danni, incendi, ruoli oltre al timoniere, voce, squadre. L'assembly `Vessels.Combat` è presente ma vuota (serve a mantenere l'architettura pronta).

### Perché il progetto è fatto così

Tre vincoli guidano quasi ogni scelta di codice. Tienili a mente, torneranno spesso:

1. **Il server decide.** In un gioco online, se ogni giocatore decidesse da solo dove si trova la nave, i giocatori vedrebbero cose diverse (e potrebbero barare). Quindi un solo programma, il **server**, calcola la verità sulla nave; gli altri (i **client**) ricevono e mostrano.
2. **I giocatori sono «attaccati» alla nave.** Il marinaio è un oggetto figlio della nave: quando la nave si muove, lui si muove con lei automaticamente, come un passeggero su un treno. Il suo cammino è calcolato *rispetto alla nave*. È il principale rischio tecnico del progetto: se fatto male, i giocatori scivolerebbero o tremerebbero durante le virate.
3. **Niente numeri scritti nel codice.** I valori di bilanciamento (velocità, accelerazioni, ecc.) stanno in file di configurazione, non nel codice, per poterli tarare senza ricompilare.

---

## 2. Unity in 15 minuti

Unity è un **motore di gioco**: un programma (l'*Editor*) con cui costruisci mondi, e una libreria (in C#) che, mentre il gioco gira, chiama il *tuo* codice al momento giusto. In questa sezione trovi tutto il lessico di Unity usato nel progetto.

### 2.1 Scena, GameObject, componenti

- **Scena** (*Scene*): un «livello», cioè un contenitore di oggetti. Questo progetto ne ha una sola: `Scenes/Main.unity`.
- **GameObject**: qualsiasi cosa presente in scena (una nave, una lampada, la camera, il mare). Da solo è un oggetto vuoto: ha un nome e una posizione, niente di più.
- **Componente** (*Component*): un «pezzo di comportamento» che si attacca a un GameObject. Un GameObject è una **bacheca**, i componenti sono i **fogli** appuntati sopra: un componente mostra una forma (`MeshRenderer`), uno fa da collisione (`Collider`), uno è il tuo script. Il comportamento di un oggetto è la somma dei suoi componenti.
- **Transform**: il componente che ha *ogni* GameObject; contiene posizione, rotazione e scala. È anche ciò che crea la **gerarchia**: un GameObject può essere *figlio* di un altro. La posizione di un figlio è espressa rispetto al padre (**posizione locale**); sposti il padre e i figli lo seguono. **Questa è la base di tutto il progetto**: il marinaio è figlio della nave.
- **Prefab**: un GameObject (con i suoi figli e componenti) salvato come file, riutilizzabile come «stampino». In `Prefabs/` ce ne sono due: la fregata (`Ships/Frigate.prefab`) e il marinaio (`Crew/CrewMember.prefab`). Creare un oggetto da un prefab si dice *istanziare* (`Instantiate`).

Esempio di gerarchia (semplificata) della fregata:

```
Frigate                      <- GameObject radice (NetworkObject, ShipController, ShipNetworkSync)
 ├─ Scafo, ponti, stanze     <- forme geometriche
 ├─ Console del timone       <- ha il componente HelmStation
 ├─ Strumenti                <- ha il componente HelmIndicators
 └─ Posti                    <- ha il componente ShipCrewBerths
```

### 2.2 MonoBehaviour: i tuoi script

Uno **script** Unity è una classe C# che estende `MonoBehaviour`. Se la trascini su un GameObject diventa un componente. Unity chiama alcuni metodi *per nome* se li definisci; i più importanti sono i **messaggi del ciclo di vita**:

| Metodo | Quando viene chiamato |
|---|---|
| `Awake()` | Una sola volta, quando l'oggetto viene creato/caricato. Usato per prendere riferimenti ad altri componenti (`GetComponent<…>()`). |
| `OnEnable()` / `OnDisable()` | Quando il componente viene attivato/disattivato. Tipico per iscriversi/disiscriversi da eventi. |
| `Start()` | Una volta, prima del primo `Update`. |
| `Update()` | **Ogni frame** (un frame = una «fotografia» disegnata; a 60 fps sono 60 volte al secondo). |
| `LateUpdate()` | Ogni frame, ma *dopo* tutti gli `Update` di tutti gli script. |

**Delta time.** I frame non durano tutti uguale. Per muovere qualcosa a velocità costante si moltiplica per `Time.deltaTime` (la durata dell'ultimo frame in secondi): `posizione += velocità * Time.deltaTime`. Lo vedrai ovunque.

**Ordine di esecuzione.** Se due script hanno entrambi `Update`, quale va per primo? Di solito non è definito, ma con l'attributo `[DefaultExecutionOrder(n)]` lo decidi tu: numeri più bassi girano prima. Il progetto lo usa in modo importante: `ShipController` ha ordine `-100`, quindi la nave si muove *prima* di tutti gli altri script (che hanno ordine 0). Così il marinaio, che gira dopo, cammina sul ponte già spostato per quel frame. Il suo vicino `ShipNetworkSync` ha `-101`, quindi gira ancora prima.

### 2.3 Inspector e `[SerializeField]`

Nell'Editor, selezionando un oggetto, l'**Inspector** mostra i suoi componenti con i campi modificabili. Un campo `private` marcato `[SerializeField]` compare nell'Inspector e viene salvato nella scena/prefab, pur restando privato per il codice. Esempio da `ShipController`:

```csharp
[SerializeField] private ShipMovementConfig movement;
```

Nessuno scrive `movement = ...` nel codice: il riferimento è collegato «a mano» nell'Inspector (in questo progetto, dal builder, vedi §10.2). Se un campo serializzato non è collegato, a runtime avrai un errore di riferimento nullo: è un classico.

### 2.4 ScriptableObject: file di configurazione

Un **ScriptableObject** è una classe i cui dati vivono in un file (un *asset*) invece che dentro un GameObject. Il progetto lo usa per tutti i valori di bilanciamento. Schema ricorrente:

```csharp
public sealed class ShipMovementConfig : ScriptableObject
{
    [SerializeField] private ShipMovementSettings settings = ShipMovementSettings.Default;
    public ShipMovementSettings Settings => settings;
}
```

- `ShipMovementSettings` è una **struct** (un piccolo pacchetto di valori: velocità massima, accelerazione, …) con un valore iniziale `Default`.
- `ShipMovementConfig` è il file che la contiene; l'istanza è salvata in `Config/FrigateMovement.asset`.
- Lo script che serve i valori (es. `ShipController`) ha un campo `[SerializeField] ShipMovementConfig movement` e legge `movement.Settings`.

Vantaggio: per cambiare l'accelerazione della nave modifichi un file di configurazione, non il codice. Altri esempi: `SeaConfig` (onde), `CrewMovementConfig`, `SessionConfig`, `ShipNetworkConfig`, `ShipWaveMotionConfig`.

### 2.5 Altri strumenti Unity che incontrerai

- **CharacterController**: un componente di Unity che muove un personaggio che cammina, gestendo collisioni con pavimenti e muri (`controller.Move(spostamento)`). Lo usa `CrewMotor`.
- **Collider / Raycast**: un `Collider` è la forma «fisica» di un oggetto. Un *raycast* è un raggio invisibile lanciato da un punto in una direzione, che dice cosa colpisce. `CrewInteractor` lo usa per capire quale console stai guardando.
- **Camera / AudioListener**: la camera è «l'occhio», l'AudioListener «l'orecchio». In una scena deve esisterne uno attivo per volta.
- **Input System**: il pacchetto di Unity che traduce tasti/mouse/gamepad in **azioni** con nome (es. `Player/Move`). Il codice legge le azioni, non i tasti: puoi cambiare i tasti senza toccare il codice. Le azioni sono definite nell'asset `InputSystem_Actions` (il file standard del template di Unity).
- **Mesh**: la forma 3D di un oggetto (vertici + triangoli). Il mare è una mesh generata e aggiornata dal codice (`SeaSurface`).
- **URP** (Universal Render Pipeline): il sistema che disegna la grafica. Per te conta poco: determina i materiali usati.
- **Assembly definition** (`.asmdef`): una cartella con un file `.asmdef` diventa una **libreria** compilata a parte. Si dichiara da quali altre librerie dipende. Serve a tenere ordine e a ridurre i tempi di compilazione; qui è usata per imporre che, ad esempio, `Core` non dipenda da nulla (vedi §3).
- **Editor vs. gioco**: il codice sotto `Editor/` esiste solo nell'Editor (non entra nelle build) e può fare cose che il gioco non può, come creare prefab. Il progetto lo usa per *generare* nave, marinaio e scena (§10.2).
- **EditMode e PlayMode**: due tipi di test. EditMode: test senza avviare la scena (veloci, per logica pura). PlayMode: avviano davvero il gioco e controllano il comportamento.

---

## 3. Come è organizzato il progetto

### 3.1 La cartella `Game/Assets/`

```
Game/                        <- progetto Unity (Unity 6000.6.11f1)
 └─ Assets/
     ├─ Scenes/Main.unity    <- l'unica scena
     ├─ Prefabs/             <- Ships/Frigate, Crew/CrewMember (GENERATI dal builder)
     ├─ Config/              <- gli asset di configurazione (ScriptableObject)
     ├─ Localization/        <- tabelle di testi per l'interfaccia
     ├─ Scripts/             <- il codice di gioco, una cartella per modulo
     │    ├─ Core/           <- il mare (non dipende da nulla)
     │    ├─ Ship/           <- la nave
     │    ├─ Roles/          <- marinaio e postazioni
     │    ├─ Combat/         <- vuota (futuro)
     │    ├─ Networking/     <- sessione, spawn dei marinai, clock del mare
     │    └─ UI/             <- menu di connessione
     ├─ Editor/              <- builder (solo Editor)
     └─ Tests/               <- test EditMode e PlayMode
```

Accanto a quasi ogni file c'è un file `.meta`: lo crea Unity e contiene l'identificativo dell'asset. **Non cancellarlo né rinominarlo a mano**: sposta/rinomina i file solo dall'Editor o con `git mv` insieme al suo `.meta`.

### 3.2 I moduli (assembly) e chi dipende da chi

Ogni cartella sotto `Scripts/` è una assembly. Una assembly può usare solo il codice delle assembly da cui dichiara di dipendere. Le frecce non devono mai formare un cerchio.

| Assembly | Cartella | Dipende da | A cosa serve |
|---|---|---|---|
| `Vessels.Core` | `Scripts/Core/` | nulla | Il mare: onde, altezza, mesh |
| `Vessels.Ship` | `Scripts/Ship/` | Core, Netcode | Modello della nave, controller, sincronizzazione in rete, posti letto, strumenti |
| `Vessels.Roles` | `Scripts/Roles/` | Core, Ship, Input System, Netcode | Il marinaio (camminata, sguardo, interazione) e le postazioni |
| `Vessels.Combat` | `Scripts/Combat/` | Core | **Vuota** (solo l'`.asmdef`) |
| `Vessels.Networking` | `Scripts/Networking/` | Core, Ship, Roles, Netcode, Unity Transport | Avvio sessione, approvazione connessioni, spawn dei marinai, clock di rete |
| `Vessels.UI` | `Scripts/UI/` | Core, Networking, Localization, uGUI | Menu di connessione |
| `Vessels.Editor` | `Editor/` | tutte + strumenti Editor | Builder che generano prefab e scena |
| `Vessels.Tests.EditMode` | `Tests/EditMode/` | Core, Ship, Networking | Test senza scena |
| `Vessels.Tests.PlayMode` | `Tests/PlayMode/` | Core, Ship, Roles, Networking, Netcode, Input System | Test con la scena reale |

Il grafo (semplificato):

```
        Core  ◄───────── Ship ◄──── Roles
         ▲                 ▲           ▲
         │                 └─────┬─────┘
         │                       │
         └────────────────── Networking ◄──── UI
```

Cosa significa in pratica: dentro `Ship` **non puoi** scrivere codice che usa `Roles` (per esempio, la nave non può «conoscere» il marinaio); invece `Roles` può usare `Ship`. Il test `Tests/EditMode/AssemblyGraphTests.cs` controlla che il grafo resti senza cicli e che `Core` non dipenda da nulla.

`Ship` e `Roles` dipendono da Netcode (la libreria di rete) perché alcuni loro componenti sono `NetworkBehaviour` (§6). La logica pura, come vedrai subito, non usa Netcode.

---

## 4. Il filo conduttore: logica pura + componenti sottili

Se leggi il codice senza questo principio, ti sembrerà frammentato. Con questo, ha senso.

Il progetto separa due tipi di classi:

1. **Logica pura**: classi `static` o `struct` che non conoscono la scena, i GameObject né la rete. Prendono dei numeri in ingresso e restituiscono dei numeri. Esempio: «dato lo stato della nave, i comandi e il tempo trascorso, dammi il nuovo stato della nave». Si possono testare senza avviare Unity.
2. **Componenti sottili** (`MonoBehaviour`/`NetworkBehaviour`): leggono input, chiamano la logica pura, scrivono il risultato sul `Transform`. Sono il «collante» con Unity.

Mappa della logica pura:

| Logica pura | Cosa calcola |
|---|---|
| `WaveField` | Altezza del mare in un punto e in un istante |
| `ShipKinematics` | Come cambia il moto della nave (velocità, virata) in un passo di tempo |
| `HelmState` | Posizione di manetta e timone |
| `ShipWaveMotion` | Come la nave si solleva e inclina sulle onde |
| `ShipSnapshotBuffer` | Memorizza gli stati ricevuti dalla rete e li interpola |
| `CrewRoster` | Assegnazione dei posti ai giocatori |

Altre scelte ricorrenti:

- **Stato immutabile.** `ShipMotionState` è una `readonly struct`: non la modifichi, ne crei una nuova. `ShipKinematics.Step(stato, comandi, impostazioni, dt)` restituisce un *nuovo* stato. Questo stile (funzione «pura») rende il codice prevedibile e testabile.
- **Struct vs classe.** Una `struct` è un piccolo valore copiato (come un `int` composto). Una `class` è un oggetto condiviso per riferimento. Tutti i dati numerici piccoli qui sono struct.
- **Le configurazioni sono dati, non codice** (§2.4).

---

## 5. I sistemi del gioco, uno alla volta

### 5.1 Il mare (`Scripts/Core/Sea/`)

**Idea.** Il mare è una somma di onde sinusoidali. L'altezza in un punto (x, z) al tempo *t* è una funzione matematica pura: non serve fisica dei fluidi (che il progetto evita deliberatamente). Questo ha un vantaggio enorme in multiplayer: se tutti conoscono la funzione e lo stesso valore di *t*, tutti calcolano le stesse onde senza scambiarsele via rete.

| File | Cosa fa |
|---|---|
| `Wave.cs` | Una singola onda: direzione, ampiezza, lunghezza d'onda, velocità. |
| `SeaConfig.cs` | Asset (ScriptableObject) con la lista di onde (tre di default). Contiene anche `SeaConfig.CurrentTime`: il «tempo del mare». Per default è il tempo della scena (`Time.timeSinceLevelLoad`); in partita multiplayer viene sostituito con il tempo di rete (vedi §7.6). |
| `WaveField.cs` | Classe statica. `SampleHeight` calcola l'altezza in un punto, anche con la pendenza (derivate), usata per le normali. |
| `SeaSurface.cs` | Componente (`MonoBehaviour`) che costruisce la mesh del mare: una griglia (400 m di lato, 161×161 vertici) che segue la camera. In `LateUpdate` aggiorna altezza e normali di ogni vertice leggendo `WaveField`. Lo fa su CPU, senza shader: soluzione semplice (vedi `DECISIONS.md`). |

Dettaglio utile: la griglia si aggancia a multipli del passo dei vertici mentre segue la camera. Così i vertici cadono sempre sugli stessi punti del mondo e le onde non «scivolano».

### 5.2 La nave (`Scripts/Ship/`)

La nave ha due metà: il **modello del moto** (dove va) e il **moto sulle onde** (come si inclina).

#### Il modello del moto (`Ship/Movement/`)

Il movimento è **cinematico** semplificato: nessuna fisica reale, solo regole: la velocità insegue il valore ordinato dalla manetta con una certa accelerazione; la velocità di virata insegue quella ordinata dal timone con una certa inerzia.

- `HelmState`: posizione delle due leve, manetta (`Throttle`) e timone (`Rudder`), entrambe tra -1 e 1. Le leve **restano dove le lasci**: se il timoniere si allontana, la nave mantiene gli ordini. `Adjust` sposta le leve a velocità costante finché l'input è tenuto premuto.
- `ShipMotionState`: stato planare (vista dall'alto): posizione (X/Z), rotta in gradi (0-360), velocità (con segno: negativa = retromarcia) e velocità di virata.
- `ShipKinematics.Step(...)`: il cuore. In ordine:
  1. la velocità si avvicina a `TargetSpeed` (manetta × velocità massima) con accelerazione o decelerazione;
  2. la virata ordinata è `rudder × maxTurnRate × effetto del timone`. L'effetto del timone cresce con la velocità (da fermi il timone non fa nulla, in retromarcia si inverte);
  3. la velocità di virata si avvicina al valore ordinato con `turnAcceleration` (è l'**inerzia**: la nave non gira di scatto);
  4. rotta e posizione si aggiornano moltiplicando per `dt`.
- `ShipMovementSettings` + `ShipMovementConfig`: i valori (velocità massima avanti 12, indietro 4, ecc. — valori iniziali, da tarare), come descritto in §2.4.

Un estratto del cuore di `ShipKinematics.Step`, per vedere quanto è piccolo:

```csharp
var speed = StepSpeed(state.Speed, TargetSpeed(helm, settings), settings, deltaTime);
var turnRate = Mathf.MoveTowards(
    state.TurnRate, TargetTurnRate(helm, speed, settings), settings.turnAcceleration * deltaTime);
var heading = Mathf.Repeat(state.HeadingDegrees + turnRate * deltaTime, 360f);
```

`Mathf.MoveTowards(a, b, massimo)` avvicina `a` a `b` di *al più* `massimo`: è lo strumento con cui il codice realizza «insegue con accelerazione limitata».

#### Il moto sulle onde (`ShipWaveMotion`)

`ShipWaveMotion.ComputePose` prende lo stato planare e calcola la posa 3D: campiona il mare in quattro punti (prua, poppa, dritta, sinistra); la media dà l'altezza (*heave*), la pendenza prua-poppa dà il beccheggio (*pitch*), la pendenza dritta-sinistra il rollio (*roll*). Poiché le onde sono funzioni pure, ogni peer lo calcola da sé.

#### Il controllore (`ShipController.cs`)

È il componente che mette tutto insieme. In ogni frame (`Update`):

```csharp
if (IsSimulating) Simulate(Time.deltaTime);        // aggiorna HelmState e ShipMotionState
helmInput = Vector2.zero;                           // l'input vale un solo frame
var pose = ShipWaveMotion.ComputePose(...);         // posa 3D sulle onde
transform.SetPositionAndRotation(pose.position, pose.rotation);
Physics.SyncTransforms();                           // avvisa la fisica che la nave si è spostata
```

Punti da capire:

- **`IsSimulating`**: dice se *questo* programma esegue il modello. Sul server (e in modalità offline) è `true`. Sui client è `false`: lo stato arriva dalla rete tramite `ApplyRemoteState` e il controller si limita a posizionare lo scafo.
- **`SetHelmInput`**: chi vuole governare la nave (la postazione del timone) gli dice «in questo frame sto spingendo la manetta di +1». Dopo `Update`, l'input viene azzerato.
- **`Physics.SyncTransforms()`**: la fisica di Unity tiene una copia delle posizioni; dopo aver spostato la nave a mano, la si aggiorna subito perché il `CharacterController` del marinaio, che gira dopo, trovi il ponte già nella nuova posizione.

#### Altri file della nave

- `ShipCrewBerths`: elenco dei «posti letto» (punti sulla nave dove compaiono i marinai). La *capienza* della nave è il numero di posti (la fregata ne ha quattro). `GetLocalPose(i)` restituisce posizione/rotazione del posto *i* nello spazio della nave.
- `HelmIndicators`: strumenti fisici sulla console (leva della manetta, ago del timone, ago della velocità) che leggono lo stato di `ShipController` in `LateUpdate`. È l'unica «interfaccia» di gioco: nessun HUD con testo.
- `Ship/Networking/`: sincronizzazione in rete, spiegata in §7.3.

### 5.3 Il marinaio (`Scripts/Roles/Crew/`)

Il **marinaio** è il personaggio del giocatore. Il prefab `CrewMember` ha diversi componenti, ciascuno con una sola responsabilità (classi piccole):

| Componente | Responsabilità |
|---|---|
| `CrewInput` | Legge l'Input System: movimento, sguardo, corsa, interazione, leve del timone. Passa i dati agli altri componenti. |
| `CrewMotor` | Camminata: converte l'input in movimento del `CharacterController`, con gravità semplice. |
| `CrewLook` | Sguardo: ruota il corpo a sinistra/destra (*yaw*) e inclina la camera su/giù (*pitch*, limitato). |
| `CrewInteractor` | Interazione: lancia il raycast per trovare la console guardata, chiede di occuparla o lasciarla. |
| `CrewNetworkPresence` | Rete: decide cosa è attivo sul computer del proprietario e cosa sugli altri (§7.4). |
| `StandbyCamera` | (fuori dal prefab) Camera di attesa della scena, attiva finché non esiste un marinaio locale. |

**Come il marinaio resta sul ponte.** Il marinaio è un **figlio** della nave. `CrewMotor` muove il `CharacterController` usando `transform.right` e `transform.forward`: direzioni *locali*, quindi già relative alla nave. Se la nave vira, l'intero sistema di riferimento del marinaio ruota con lei; il motore aggiunge solo il piccolo spostamento della camminata. Questo, insieme all'ordine di esecuzione (§2.2), è il segreto per cui non si scivola.

`CrewInput` ha una particolarità: se il cursore è sbloccato, un click lo riaggancia e il movimento viene fermato; solo con il cursore bloccato l'input viene inoltrato. Inoltre è abilitato solo sul marinaio del giocatore locale (vedi §7.4).

### 5.4 Le postazioni (`Scripts/Roles/Stations/`)

Una **postazione** (*station*) è una console a bordo che un marinaio alla volta può occupare. Oggi esiste solo il timone.

- `Station` (classe astratta, base comune): tiene traccia di chi occupa la postazione (`occupantClientId`), gestisce le richieste di occupare/lasciare e avvisa il marinaio. È una `NetworkBehaviour`. Sotto trovi i dettagli di rete (§7.5).
- `HelmStation` (estende `Station`): il timone. Se l'occupante è il giocatore locale, legge le leve da `CrewInput` e invia l'input al server; il server lo passa a `ShipController.SetHelmInput` a ogni frame finché la postazione è occupata.

Ereditarietà in pratica: `Station` gestisce «chi sta usando la console» e offre due *hook* (`OnOccupied`, `OnReleased`) che le sottoclassi sovrascrivono. Per aggiungere un'altra postazione (cannone, radio) si scrive una nuova sottoclasse di `Station`. Questo è il punto di estensione per la fase 3.

### 5.5 Il menu (`Scripts/UI/ConnectMenu.cs`)

Un pannello con indirizzo, porta e due pulsanti: *Host game* e *Join game*. Non contiene logica di rete: legge i campi e chiama `SessionLauncher` (§7.1). Mostra una riga di stato e si nasconde quando sei in partita. I testi sono **localizzabili** (mai scritti nel codice): si usano `LocalizedString`, risolte dalla tabella `UI` del pacchetto Localization.

---

## 6. Nozioni di rete (multiplayer) da sapere prima di leggere il networking

Non serve sapere nulla di reti: bastano pochi concetti.

### 6.1 Ruoli: server, client, host

- **Server**: il programma che detiene la verità sulla partita.
- **Client**: un programma che si collega al server, invia le intenzioni del giocatore («sto premendo avanti») e mostra lo stato che riceve.
- **Host**: un solo programma che fa da server *e* da giocatore. È come ospitare una partita sul proprio PC. Nel progetto `host` = server + client nello stesso processo.
- **Server dedicato**: un server senza giocatore (`-mode server`), previsto per il futuro. Il codice lo supporta già.

Tutti i programmi in partita si chiamano **peer**.

### 6.2 Autorità

L'**autorità** su un dato è il peer che ha l'ultima parola: gli altri ricevono il valore. Nel progetto:

- Nave, postazioni, assegnazione dei posti: **autorità del server**.
- Posizione a piedi del marinaio: **autorità del proprietario** (il giocatore che lo controlla). È una scelta documentata in `DECISIONS.md`: più semplice e senza scarti durante le virate. Compromesso: il server non verifica la camminata (nessun anti-cheat sul movimento).

### 6.3 Netcode for GameObjects

Il progetto usa **Netcode for GameObjects** (versione 2.14.0), il pacchetto ufficiale Unity per il multiplayer. Dà questi strumenti:

- **`NetworkManager`**: l'oggetto «centrale» che avvia host/client/server, gestisce connessioni e oggetti di rete. Ce n'è uno in scena.
- **`NetworkObject`**: componente da mettere su un GameObject perché esista «in rete» (che venga creato sugli altri peer e identificato in modo univoco). Nave e marinaio ne hanno uno.
- **`NetworkBehaviour`**: come `MonoBehaviour`, ma con accesso alla rete: proprietà `IsServer`, `IsOwner`, `IsSpawned`, e metodi `OnNetworkSpawn()` / `OnNetworkDespawn()` chiamati quando l'oggetto compare/scompare in rete.
- **Spawn / despawn**: creare/distruggere un oggetto di rete su tutti i peer. Lo *spawn* lo ordina il server.
- **`NetworkVariable<T>`**: una variabile il cui valore è **replicato automaticamente** dal server a tutti i client. Per default solo il server la può scrivere. Si può reagire ai cambi con l'evento `OnValueChanged`.
- **RPC** (*Remote Procedure Call*): una funzione che «chiami qui» ma viene **eseguita su un altro peer**. Nel progetto sono tutte `[Rpc(SendTo.Server)]`: un client chiede al server di fare qualcosa. Il server riceve anche l'identità del mittente (`rpcParams.Receive.SenderClientId`), e il codice **convalida** sempre che la richiesta sia legittima (principio «il client esegue l'interazione, il server ne convalida l'esito»).
- **`NetworkTransform`**: componente che sincronizza posizione/rotazione di un oggetto. Il marinaio ne ha uno configurato per posizione locale (rispetto alla nave).
- **Owner**: il client che «possiede» un oggetto (il proprio marinaio). `IsOwner` è vero solo lì.
- **Unity Transport**: il livello che trasporta i dati in rete (UDP). Lo usa Netcode.

### 6.4 Latenza, interpolazione ed estrapolazione

I dati in rete arrivano con ritardo e a scatti. Se il client mostrasse la nave nell'ultima posizione ricevuta, la vedresti muoversi a scatti. Soluzione (usata qui):

- **Snapshot**: «fotografie» dello stato della nave, ciascuna con il suo tempo.
- **Interpolazione**: il client mostra la nave leggermente *nel passato* (0,1 s di ritardo, `interpolationDelay`) e traccia un percorso fluido *tra* due snapshot noti.
- **Estrapolazione**: se gli snapshot ritardano, il client prosegue per un po' (al massimo 0,5 s, `maxExtrapolation`) usando lo stesso modello `ShipKinematics`, così la nave non si ferma di colpo.

Il target del progetto è giocare bene fino a circa 150 ms di latenza.

---

## 7. Il networking di Vessels

### 7.1 Avvio della sessione: `SessionLauncher`

`Scripts/Networking/SessionLauncher.cs` è l'unico punto da cui si avvia o ferma una partita:

- `StartHost(port)`, `StartServer(port)`, `StartClient(address, port)`: impostano indirizzo e porta nel trasporto (`SetConnectionData`) e poi chiamano `NetworkManager.StartHost/StartServer/StartClient`.
- Espone `Status` (enum `SessionStatus`: `Offline`, `Connecting`, `Hosting`, `Serving`, `Connected`, `ConnectionFailed`, `ServerFull`, `Disconnected`) e l'evento `StatusChanged`: il menu lo ascolta per aggiornarsi.
- In `Start` legge la riga di comando (`-mode host|client|server`, `-address`, `-port`), utile per avviare più istanze sulla stessa macchina.

I valori predefiniti (127.0.0.1, porta 7777, ascolto su 0.0.0.0) sono nell'asset `Config/Session.asset` (`SessionConfig`).

### 7.2 Entrata dei giocatori: approvazione e spawn

Due classi lavorano insieme sul server:

- **`CrewRoster`** (logica pura): tiene la tabella dei posti. `TryAssign(clientId)` dà il primo posto libero (nave per nave) o quello già assegnato; `Release` lo libera. Ha test EditMode.
- **`CrewSpawner`** (componente): la parte che parla con Netcode.

Il flusso:

1. **Approvazione della connessione** (`Approve`). Il server accetta solo se c'è ancora un posto libero (`Roster.FreeCount > 0`); altrimenti il client viene rifiutato con il motivo `server_full`. In più imposta `CreatePlayerObject = false`: **non** si lascia a Netcode la creazione automatica del giocatore, perché va creato dopo e attaccato alla nave.
2. **Spawn del marinaio** (`Spawn`). Per l'host, appena parte il server; per un client, quando riceve da Netcode l'evento `SynchronizeComplete` (il client ha finito di caricare la scena, quindi la nave esiste già anche da lui). Il server:
   - chiede un posto a `CrewRoster`;
   - istanzia il prefab del marinaio alla posizione locale di quel posto;
   - lo spawna come *player object* del client (`SpawnAsPlayerObject`);
   - lo fa figlio della nave (`TrySetParent(..., worldPositionStays: false)`: mantiene le coordinate locali, quindi su ogni peer finisce sul posto giusto, ovunque sia la nave in quel momento).
3. **Disconnessione.** `OnClientDisconnected` libera il posto.

### 7.3 Sincronizzazione della nave: `ShipNetworkSync`

`Scripts/Ship/Networking/`. Il componente `ShipNetworkSync` (una `NetworkBehaviour` sulla fregata) ha una `NetworkVariable<ShipNetworkState>`. Cosa viaggia: tempo, posizione, rotta, velocità, velocità di virata, manetta, timone (`ShipNetworkState`, formato compatto). **Le onde non viaggiano**: ogni peer le calcola.

**Sul server:**

- all'avvio (`OnNetworkSpawn`) `ship.IsSimulating = true`;
- `ShipController` fa girare il modello;
- in `LateUpdate` (dopo `ShipController`) `Publish()` scrive lo stato nella `NetworkVariable`, con il tempo di `NetworkManager.ServerTime`.

**Sui client:**

- `ship.IsSimulating = false`;
- ogni volta che la `NetworkVariable` cambia, `OnStateChanged` aggiunge lo snapshot a `ShipSnapshotBuffer`;
- in `Update` si calcola il tempo di rendering (`ServerTime - interpolationDelay`), il buffer restituisce lo stato interpolato (o estrapolato) e lo si passa a `ShipController.ApplyRemoteState`;
- subito dopo gira `ShipController.Update`, che posiziona lo scafo con `ShipWaveMotion`.

Per questo l'ordine di esecuzione è così: `ShipNetworkSync` (`-101`) → `ShipController` (`-100`) → tutto il resto.

**`ShipSnapshotBuffer`** (logica pura): buffer circolare di 32 snapshot ordinati per tempo. `TrySample(tempo, …)`: prima del più vecchio restituisce il più vecchio; tra due snapshot interpola (la rotta con `LerpAngle`, per gestire il passaggio 359°→1°); oltre il più recente estrapola a passi di al massimo 1/30 s, per al massimo `maxExtrapolation` secondi.

### 7.4 Marinaio in rete: `CrewNetworkPresence` e `NetworkTransform`

Sullo stesso prefab ci sono funzioni da attivare solo per il proprietario (input, camera, movimento) e funzioni per tutti (il corpo visibile). `CrewNetworkPresence.OnNetworkSpawn` lo risolve così:

```csharp
var isLocal = IsOwner;
foreach (var behaviour in ownerOnly)  behaviour.enabled = isLocal;   // input, motore, camera, listener, mirino
foreach (var part in body)  part.shadowCastingMode = isLocal ? ShadowsOnly : On;
if (isLocal) LocalCrewSpawned?.Invoke(this);
```

- Il tuo marinaio: input, camera e movimento attivi; il corpo non si vede (solo l'ombra) perché sei «dentro».
- Il marinaio degli altri: componenti di controllo spenti; vedi il corpo e la sua posizione arriva dal **`NetworkTransform`** (modalità *Owner*, *In Local Space*): è il proprietario a inviare la posizione, e le coordinate sono rispetto alla nave.
- `LocalCrewSpawned/Despawned` sono eventi che `StandbyCamera` ascolta: la camera di attesa si spegne quando nasce il tuo marinaio e si riaccende quando sparisce.

### 7.5 Postazioni in rete: come si occupa il timone

Nella classe `Station`:

- **`occupantClientId`**: `NetworkVariable<ulong>` scritta solo dal server (`ulong.MaxValue` = libera). Quando cambia, tutti i peer ricevono `OnOccupantChanged`.
- **`RequestOccupy`**: il client chiama l'RPC `OccupyRpc` al server. Il server controlla (a) che la postazione sia libera e (b) che il marinaio sia a portata (`CanReach`: distanza dal punto più vicino della console ≤ portata + tolleranza). Se tutto va bene scrive `occupantClientId`.
- **`ReleaseRpc`**: solo l'occupante può liberare (`IsSentByOccupant`).
- Se l'occupante si disconnette, il server libera la postazione.
- **`ChangeOccupant`**: informa il marinaio (`OnStationTaken` / `OnStationLeft`, che bloccano o sbloccano `CrewMotor`) e chiama gli hook `OnOccupied`/`OnReleased`.

Dettaglio: ogni client conosce l'occupante solo se è sé stesso (`FindCrew`): non serve di più e riduce ciò che si replica.

`HelmStation` aggiunge due RPC: `SetHelmInputRpc` (invia le leve solo quando cambiano; scarta mittenti non occupanti e valori non finiti) e `CenterRudderRpc`.

Se la postazione è usata **fuori sessione** (nessun `NetworkManager` attivo, per esempio nei test), `Station` e `HelmStation` agiscono localmente senza RPC: è il significato dei rami `IsSpawned` / `IsAuthority`.

### 7.6 Il mare sul tempo di rete: `NetworkSeaClock`

Perché i peer calcolino le stesse onde servono lo stesso istante *t*. `NetworkSeaClock` (in sessione) imposta `SeaConfig.TimeSource` a `NetworkManager.ServerTime.Time`: da quel momento `SeaConfig.CurrentTime` restituisce il tempo condiviso. Alla fine della sessione ripristina il tempo locale.

### 7.7 Elenco completo dei dati di rete

| Elemento | Tipo | Direzione | Scopo |
|---|---|---|---|
| `ShipNetworkSync.state` | `NetworkVariable<ShipNetworkState>` | server → client | Stato planare di nave e leve |
| `Station.occupantClientId` | `NetworkVariable<ulong>` | server → client | Chi occupa la postazione |
| `Station.OccupyRpc` | RPC al server | client → server | Chiede di occupare |
| `Station.ReleaseRpc` | RPC al server | client → server | Chiede di lasciare |
| `HelmStation.SetHelmInputRpc` | RPC al server | client → server | Invia le leve (solo se cambiano) |
| `HelmStation.CenterRudderRpc` | RPC al server | client → server | Centra il timone |
| `NetworkTransform` del marinaio | `NetworkTransform` (Owner) | proprietario → altri | Posizione e rotta a piedi, in coordinate della nave |

Non esistono altri messaggi: niente danni, incendi, ordini o radio (previsti da `CLAUDE.md` come messaggi affidabili, non ancora implementati).

---

## 8. Percorsi di esecuzione: cosa succede, passo per passo

Questa sezione «srotola» il codice nel tempo. Leggila con i file aperti.

### 8.1 Avvio e menu

1. Si apre la scena `Main`. Unity crea gli oggetti e chiama `Awake` / `OnEnable` sui componenti.
2. `SeaSurface.Awake` costruisce la mesh del mare. `ConnectMenu` mostra il pannello (stato `Offline`).
3. `CrewSpawner` e `NetworkSeaClock` si iscrivono agli eventi del `NetworkManager` in `OnEnable`.
4. La nave esiste già in scena ma non è ancora in rete. `ShipController.IsSimulating` vale `true` per default, quindi **nel menu la nave già si muove** nel modello (e il mare ondeggia).
5. `SessionLauncher.Start` controlla la riga di comando: senza `-mode` non fa nulla e aspetta il menu.

### 8.2 «Host game»

1. Click su *Host game* → `ConnectMenu.Host` legge la porta → `SessionLauncher.StartHost(port)`.
2. `SetConnectionData` imposta l'indirizzo, poi `NetworkManager.StartHost()`.
3. Netcode chiama `CrewSpawner.Approve` (anche per l'host stesso): approvato, `CreatePlayerObject = false`.
4. Parte il server → `OnServerStarted`: `NetworkSeaClock` passa il mare al tempo di rete e `CrewSpawner` esegue `Spawn` per l'host (assegna il posto 1, crea il marinaio, lo parenta alla nave).
5. `ShipNetworkSync.OnNetworkSpawn` (server): `IsSimulating = true`, pubblica lo stato iniziale.
6. `CrewNetworkPresence.OnNetworkSpawn` abilita input e camera; `LocalCrewSpawned` fa spegnere la `StandbyCamera`.
7. `SessionLauncher` imposta `Hosting`, `ConnectMenu` si nasconde.

### 8.3 «Join game»

1. `SessionLauncher.StartClient(address, port)` → `NetworkManager.StartClient()`.
2. Il server esegue `Approve`: se non ci sono posti, rifiuta con `server_full` (il client mostra lo stato `ServerFull`).
3. Il client è connesso (`Connected`, menu nascosto) e Netcode sincronizza la scena.
4. Il server riceve `SynchronizeComplete` → `CrewSpawner.Spawn(clientId)`: posto assegnato, marinaio creato e parentato alla nave.
5. Sul client `ShipNetworkSync.OnNetworkSpawn` imposta `IsSimulating = false`, svuota il buffer e si iscrive a `state.OnValueChanged`.
6. Il marinaio compare: se è il tuo, `CrewNetworkPresence` abilita input, camera e movimento.

### 8.4 Camminare sul ponte (a ogni frame)

1. `ShipNetworkSync.Update` (-101) e poi `ShipController.Update` (-100) portano la nave alla posa di questo frame.
2. `CrewInput.Update` legge l'Input System e passa il movimento a `CrewMotor.SetMoveInput` e lo sguardo a `CrewLook.AddLookInput`.
3. `CrewMotor.Update` sposta il `CharacterController` con direzioni locali (relative alla nave).
4. Il `NetworkTransform` del proprietario invia la posizione *locale*; gli altri peer la ricevono interpolata.

### 8.5 Governare la nave: dal tasto allo scafo

Il percorso più lungo e istruttivo, da `CrewInput` a `Transform` su tutti i peer:

1. Guardi la console e premi Interact → `CrewInteractor.Interact` → `FindStationInView` (raycast) → `HelmStation.RequestOccupy` → **RPC** `OccupyRpc` al server.
2. Il server verifica «libera» e `CanReach`, poi scrive `occupantClientId`.
3. Su tutti i peer scatta `OnOccupantChanged` → `ChangeOccupant` → `OnOccupied` e `CrewInteractor.OnStationTaken`, che blocca `CrewMotor`: ora sei al timone.
4. In `HelmStation.Update` il tuo client legge `CrewInput.HelmThrottle/HelmRudder`; quando i valori cambiano invia `SetHelmInputRpc` al server.
5. Il server memorizza l'input e, a ogni frame, chiama `ShipController.SetHelmInput`.
6. In `ShipController.Update` (server) → `Simulate`: `HelmState.Adjust` muove le leve, `ShipKinematics.Step` aggiorna `ShipMotionState`, poi `ShipWaveMotion` posiziona lo scafo.
7. `ShipNetworkSync.LateUpdate` (server) pubblica lo stato nella `NetworkVariable`.
8. Sui client: `OnStateChanged` → buffer; `Update` campiona a `ServerTime - 0,1 s` → `ApplyRemoteState` → `ShipController.Update` posiziona lo scafo.
9. Per lasciare: Interact di nuovo → `LeaveStation` → `ReleaseRpc` → il server libera → gli altri peer ricevono la variabile aggiornata e `OnStationLeft` sblocca `CrewMotor`.

Una sintesi su una riga: **input locale → RPC → server → modello → `NetworkVariable` → client → buffer → `ApplyRemoteState` → `Transform`.**

### 8.6 Il mare a ogni frame

`SeaSurface.LateUpdate`: sposta la griglia sul punto di riferimento (camera o `followTarget`), poi calcola altezze e normali con `WaveField` usando `SeaConfig.CurrentTime`. In sessione quel tempo è quello di rete; `ShipWaveMotion` usa lo stesso campo, quindi lo scafo e il mare disegnato sono coerenti.

---

## 9. Come comunicano tra loro gli script

### 9.1 Mappa delle relazioni

```
ConnectMenu ──► SessionLauncher ──► NetworkManager (Netcode) ◄── CrewSpawner ──► CrewRoster
     ▲               │ StatusChanged                │
     └───────────────┘                              └─ ServerTime ──► NetworkSeaClock
                                                                          │
                                       SeaConfig.TimeSource ◄─────────────┘
                                              │
                                              ▼
                            SeaSurface / ShipWaveMotion (usano WaveField)

Frigate (NetworkObject)
 ├─ ShipNetworkSync ──(NetworkVariable)──► client: ShipSnapshotBuffer ─► ShipController.ApplyRemoteState
 ├─ ShipController ──► ShipKinematics / HelmState / ShipWaveMotion ──► Transform dello scafo
 ├─ HelmIndicators   (legge ShipController)
 ├─ ShipCrewBerths   (posti, letti da CrewSpawner)
 └─ HelmStation ─ RPC ─► server: ShipController.SetHelmInput

CrewMember (figlio della nave)
 ├─ CrewInput ─► CrewMotor, CrewLook, CrewInteractor  (solo sul proprietario)
 ├─ CrewInteractor ─► Station.RequestOccupy / RequestRelease
 ├─ CrewNetworkPresence ─► LocalCrewSpawned ─► StandbyCamera
 └─ NetworkTransform (Owner, local space)
```

### 9.2 I quattro modi di comunicare

1. **Chiamate dirette.** Uno script ha un riferimento a un altro e ne chiama i metodi: `ShipController` → `ShipKinematics`, `CrewInteractor` → `Station`. Possibile solo se la direzione è consentita dal grafo delle assembly (§3.2).
2. **Eventi C#.** Uno script annuncia «è successo X» senza sapere chi ascolta. Esempi: `SessionLauncher.StatusChanged` (ascoltato da `ConnectMenu`), `CrewNetworkPresence.LocalCrewSpawned` (ascoltato da `StandbyCamera`). Uso: `evento += metodo` in `OnEnable`, `-=` in `OnDisable` (importante per non lasciare riferimenti a oggetti distrutti). `CLAUDE.md` consiglia di preferire gli eventi ai riferimenti incrociati; dove una dipendenza diretta è naturale e consentita, il codice usa la chiamata diretta.
3. **Callback di Netcode.** Funzioni passate al `NetworkManager` o alle `NetworkVariable`: `ConnectionApprovalCallback`, `OnServerStarted`, `OnClientDisconnectCallback`, `SceneManager.OnSceneEvent`, `NetworkVariable.OnValueChanged`.
4. **Stato statico condiviso.** `SeaConfig.TimeSource` è un campo statico: `NetworkSeaClock` lo scrive e `SeaConfig.CurrentTime` lo legge. `Core` non conosce il networking: riceve solo una funzione che restituisce il tempo.

### 9.3 Perché il grafo delle assembly conta

`Core` (mare) non sa nulla della nave; la nave non sa nulla del marinaio; il marinaio non sa nulla di rete di sessione. Quando due parti devono parlarsi «verso l'alto», si usa un evento o una funzione iniettata (come `TimeSource`): è la ragione per cui esistono.

---

## 10. Configurazione, Editor builder e test

### 10.1 Asset di configurazione (`Config/`)

| Asset | Classe | Cosa configura |
|---|---|---|
| `FrigateMovement.asset` | `ShipMovementConfig` | Velocità, accelerazioni, virata, velocità delle leve |
| `FrigateWaveMotion.asset` | `ShipWaveMotionConfig` | Dimensioni usate per il campionamento onde, risposta di heave/pitch/roll |
| `SeaConfig.asset` | `SeaConfig` | Le onde |
| `ShipNetwork.asset` | `ShipNetworkConfig` | Ritardo di interpolazione, estrapolazione massima |
| `CrewMovement.asset` | `CrewMovementConfig` | Velocità di camminata/corsa, gravità, sensibilità, portata di interazione |
| `Session.asset` | `SessionConfig` | Indirizzo, porta, indirizzo di ascolto |

Gli asset sono creati dal builder *solo se mancano*, quindi le modifiche che fai non vengono sovrascritte. Ti accorgi che un valore di bilanciamento vive qui, non nel codice: i numeri sono valori iniziali da tarare.

### 10.2 I builder (`Editor/`)

Nave, marinaio e scena **non si modificano a mano**: sono generati dal codice in `Editor/`. Il motivo è la riproducibilità: ogni modifica passa dal builder, quindi si può rigenerare tutto in un comando.

Da menu: `Vessels > Build Prototype` (oppure da riga di comando, vedi `CLAUDE.md` e `README.md`). Cosa fa ogni file:

| File | Genera |
|---|---|
| `PrototypeSceneBuilder` | Punto d'ingresso (`BuildAll`): crea le configurazioni mancanti, i materiali, i prefab, e ricostruisce la scena (mare, nave, camera di standby, `NetworkManager`, menu, `EventSystem`) |
| `FrigatePrefabBuilder` | La fregata da forme semplici (scafo, ponti, stanze, console, luci), con `NetworkObject`, `ShipController`, `ShipNetworkSync`, `HelmStation`, `HelmIndicators`, `ShipCrewBerths` (4 posti). Assi locali: +Z prua, +X dritta, Y=0 alla linea di galleggiamento |
| `CrewMemberPrefabBuilder` | Il marinaio: `CharacterController`, camera, i componenti `Crew*`, `NetworkTransform` (Owner, local space), `CrewNetworkPresence` con l'elenco `ownerOnly` |
| `ConnectMenuBuilder` | Il canvas del menu |
| `FrigateMaterials`, `PrototypeAssetUtility`, `UiStrings` | Materiali placeholder, helper comuni, configurazione delle stringhe localizzate |

Conseguenza pratica: **se vuoi cambiare la forma della nave, un campo collegato o un componente di un prefab, devi cambiare il builder**, non il prefab. È il motivo per cui nel codice vedi riferimenti collegati via `SerializedObject` (`PrototypeAssetUtility.SetReference`).

### 10.3 Test (`Tests/`)

- **EditMode** (senza scena): `AssemblyGraphTests`, `ShipKinematicsTests`, `HelmStateTests`, `ShipSnapshotBufferTests`, `CrewRosterTests`, `WaveFieldTests`. Verificano la logica pura (limiti di velocità, inerzia di virata, interpolazione, assegnazione dei posti, ecc.). Sono il modo migliore di *vedere* come si usa una classe pura: leggi il test e hai un esempio d'uso.
- **PlayMode** (con la scena reale): `CrewOnBoardTests` (il marinaio non scivola durante virate e accelerazioni, cammina da prua a sala macchine mentre la nave manovra, occupa e lascia il timone); `HostSessionTests` (avvia un host nella scena `Main`, controlla posto, parentela con la nave, occupazione del timone validata dal server, movimento della manetta).

Non esistono test automatici diretti per `CrewSpawner`, `SessionLauncher`, `ConnectMenu`; il caso client e quello `server_full` sono stati verificati a mano (vedi `DECISIONS.md`).

Come lanciarli: vedi sezione «Build, avvio e test» di `CLAUDE.md` (comando `unity test` con Editor chiuso, oppure `unity command test run` con Editor aperto).

---

## 11. Pacchetti e tecnologie usate

Versioni lette da `Game/Packages/manifest.json` (Unity 6000.6.11f1).

| Pacchetto | Versione | A cosa serve qui |
|---|---|---|
| Netcode for GameObjects | 2.14.0 | Tutto il multiplayer (§6-7) |
| Unity Transport | scelta da Netcode | Trasporto UDP; non ho letto la versione esatta |
| Input System | 1.20.1 | Azioni di input (`InputSystem_Actions`). Solo questo sistema è attivo |
| Localization | 1.5.14 | Testi UI localizzabili (tabella `UI`, lingua inglese) |
| Addressables | scelto da Localization | Costruisce le tabelle di stringhe per la piattaforma attiva |
| uGUI | 2.6.0 | Canvas, pulsanti, campi di testo (font integrato, senza TextMeshPro) |
| Universal Render Pipeline | 17.6.0 | Grafica |
| Test Framework | 1.8.0 | Test EditMode/PlayMode |
| Unity Pipeline | 1.0.1 | Strumenti CLI per pilotare l'Editor; non usato dal gioco |

Note: la nave **non** ha `Rigidbody` (non è un oggetto fisico: si muove per calcolo cinematico). La fisica serve solo al `CharacterController` e al raycast di interazione.

---

## 12. Dove si trova cosa

| Se vuoi… | Guarda in |
|---|---|
| Cambiare velocità, accelerazione, virata della nave | `Config/FrigateMovement.asset` (valori); `Scripts/Ship/Movement/ShipKinematics.cs` (regole) |
| Cambiare come la nave beccheggia/rolla | `Scripts/Ship/Movement/ShipWaveMotion.cs` e `Config/FrigateWaveMotion.asset` |
| Cambiare le onde | `Config/SeaConfig.asset`, `Scripts/Core/Sea/WaveField.cs` |
| Cambiare velocità di camminata, sensibilità del mouse | `Config/CrewMovement.asset`, `Scripts/Roles/Crew/` |
| Capire come si preme un tasto → effetto | `Scripts/Roles/Crew/CrewInput.cs` |
| Aggiungere una postazione | Nuova sottoclasse di `Station` in `Scripts/Roles/Stations/`; poi il builder (`FrigatePrefabBuilder`) per metterla sul prefab |
| Capire chi occupa una console | `Scripts/Roles/Stations/Station.cs` |
| Cambiare il numero di marinai per nave | `ShipCrewBerths` / `FrigatePrefabBuilder` (posti) |
| Cambiare come ci si connette | `Scripts/Networking/SessionLauncher.cs`, `Config/Session.asset` |
| Capire perché un client viene rifiutato | `Scripts/Networking/CrewSpawner.cs` (`Approve`, motivo `server_full`) |
| Cambiare ritardo di interpolazione | `Config/ShipNetwork.asset` |
| Cambiare il menu | `Scripts/UI/ConnectMenu.cs` e `Editor/ConnectMenuBuilder.cs` |
| Cambiare un testo dell'interfaccia | Tabella `UI` in `Localization/Tables/`, `Editor/UiStrings.cs` |
| Cambiare la forma di nave/marinaio/scena | `Editor/*Builder.cs`, poi `Vessels > Build Prototype` |
| Vedere un esempio d'uso di una classe pura | Il suo test in `Tests/EditMode/` |
| Verificare l'architettura | `Tests/EditMode/AssemblyGraphTests.cs`, `DECISIONS.md` |

### Tutti i file `.cs` in una riga

**Core/Sea:** `SeaConfig`, `Wave`, `WaveField`, `SeaSurface`.
**Ship:** `ShipController`, `ShipCrewBerths`, `HelmIndicators`.
**Ship/Movement:** `ShipMotionState`, `HelmState`, `ShipKinematics`, `ShipMovementSettings`, `ShipMovementConfig`, `ShipSnapshot`, `ShipSnapshotBuffer`, `ShipWaveMotion`, `ShipWaveMotionSettings`, `ShipWaveMotionConfig`.
**Ship/Networking:** `ShipNetworkState`, `ShipNetworkSync`, `ShipNetworkSettings`, `ShipNetworkConfig`.
**Roles/Crew:** `CrewInput`, `CrewMotor`, `CrewLook`, `CrewInteractor`, `CrewMovementSettings`, `CrewMovementConfig`, `CrewNetworkPresence`, `StandbyCamera`.
**Roles/Stations:** `Station`, `HelmStation`.
**Networking:** `SessionLauncher`, `SessionStatus`, `SessionConfig`, `CrewSpawner`, `CrewRoster`, `NetworkSeaClock`.
**UI:** `ConnectMenu`.
**Editor:** `PrototypeSceneBuilder`, `FrigatePrefabBuilder`, `CrewMemberPrefabBuilder`, `ConnectMenuBuilder`, `FrigateMaterials`, `PrototypeAssetUtility`, `UiStrings`.
**Tests:** vedi §10.3.

---

## 13. Stato attuale, limiti e punti da verificare

### 13.1 Completo (fasi 0-2)

Struttura e assembly con test del grafo; modello cinematico della nave; moto sulle onde; sessione host/client/server dedicato con menu e riga di comando; marinai con posto assegnato, spawn come figli della nave e liberazione alla disconnessione; sincronizzazione della nave con interpolazione/estrapolazione; timone con occupazione validata dal server; test EditMode e PlayMode.

### 13.2 Parziale o provvisorio

- Esiste solo la postazione del timone: niente ruoli né interfaccia di scelta (fase 3).
- Il menu permette solo host/join diretto per indirizzo e porta: niente lobby, squadre, scelta nave.
- Il marinaio a piedi è autorità del proprietario: nessun controllo server sul movimento.
- Disconnessione gestita (posti e postazioni liberati), nessuna riconnessione.
- Geometria e materiali sono primitive generate; il mare è una mesh su CPU; i valori di bilanciamento sono da tarare.
- Le uniche informazioni di debug sono pochi `Debug.Log`.

### 13.3 Non implementato

Combattimento (`Vessels.Combat` è vuota), danni, salute, incendi, allagamenti, ordini del capitano, radio, minigiochi, punteggio, voce, Relay, scoperta server in LAN, localizzazione oltre l'inglese.

### 13.4 Punti da verificare

Cose che il codice non chiarisce o che potrebbero essere un problema. Non le ho corrette (non è stato modificato nulla).

1. **Despawn di `Station`.** `OnNetworkDespawn` chiama `ChangeOccupant(Occupant, null)`, ma `Occupant` dipende da `IsSpawned`, che durante il despawn potrebbe già essere falso: il marinaio potrebbe non ricevere `OnStationLeft` e restare bloccato. Ipotesi da verificare; riguarda solo la distruzione della postazione mentre qualcuno la usa.
2. **Frequenza di invio dello stato.** Il server scrive la `NetworkVariable` a ogni frame; il commento dice «una volta per tick di rete». La frequenza effettiva la decide Netcode e non è stata verificata nella documentazione installata.
3. **Latenza di un frame sul timone.** `HelmStation.Update` gira dopo `ShipController`: l'input ricevuto nel frame N viene consumato nel frame N+1. Non è un errore, è una latenza non dichiarata.
4. **Stato statico globale.** `SeaConfig.TimeSource` e gli eventi `CrewNetworkPresence.LocalCrew*` sono statici; `StandbyCamera` e `NetworkSeaClock` ripuliscono, ma non è dimostrato in tutti i casi.
5. **Componenti non owner-only.** `CrewLook` e `CrewInteractor` restano attivi sugli altri peer, ma sono inerti (l'input non arriva); `CrewInteractor.IsLocallyControlled` dipende da `CrewInput` attivo, falso sugli altri.
6. **Codice non usato dal gioco.** `ShipCrewBerths.Ship` e `CrewMotor.IsGrounded` non hanno chiamanti; `CrewLook.FaceLocalDirection` e `ShipController.SetHelmOrder` sono usati solo dai test PlayMode.
7. **Posizione a piedi e `CLAUDE.md`.** `CLAUDE.md` elenca come server-autoritativi posizione e velocità delle *navi*, non dei giocatori; la scelta è documentata in `DECISIONS.md`. Non è una contraddizione diretta ma va confermata.
8. **Prefab di rete.** Il prefab del marinaio deve comparire in `DefaultNetworkPrefabs.asset` per poter essere spawnato; il builder non lo verifica e non ho letto il contenuto di quell'asset.
9. **Azione di riaggancio del cursore.** `CrewInput` usa `Player/Attack` (click sinistro) per riagganciare il cursore: il nome non corrisponde alla funzione.
10. **Affidabilità degli RPC.** Non ho verificato il valore predefinito di consegna (affidabile o no) degli RPC in Netcode 2.14.
11. **Valori effettivi degli asset.** Non ho letto i file `.asset` e `.unity`: i valori reali possono differire dai `Default` del codice.

---

## 14. Come orientarsi da soli (esercizi)

Un percorso graduale per fare pratica. Nessun esercizio richiede di modificare il progetto: sono tutti di lettura. In ordine di difficoltà:

1. **Leggi un test.** Apri `Tests/EditMode/HelmStateTests.cs`. Per ogni test, scrivi a parole cosa verifica. Poi apri `HelmState.cs` e trova il codice che lo rende vero.
2. **Segui un valore.** Parti da `maxForwardSpeed` in `ShipMovementSettings` e trova: chi lo legge (`ShipKinematics.TargetSpeed`), da dove arriva (`ShipMovementConfig` → asset), chi lo usa per altro (`HelmIndicators`, fondo scala dell'ago).
3. **Segui un frame.** Elenca in ordine tutti i metodi `Update`/`LateUpdate` che girano in un frame sul server e sul client, usando gli ordini di esecuzione (-101, -100, 0).
4. **Segui un RPC.** In `Station.cs` trova `OccupyRpc`: chi lo chiama? Dove viene eseguito? Quali controlli fa il server? Che cosa succede se il marinaio è lontano?
5. **Trova i confini.** Cerca nel codice `IsSimulating` e `IsServer`: perché alcuni rami valgono solo sul server? Cosa accadrebbe se il client simulasse anche lui?
6. **Pensa a un'estensione.** Immagina una postazione «radio»: quali classi estenderesti, cosa dovresti aggiungere al builder, che RPC servirebbero, come lo valideresti lato server? Confronta con `HelmStation`.
7. **Leggi `DECISIONS.md`** per vedere *perché* sono state fatte le scelte che hai visto; poi la spec per capire dove andrà il progetto.

---

## 15. Glossario

| Termine | Significato |
|---|---|
| **Asset** | Qualsiasi file del progetto Unity (script, prefab, config, texture, scena). |
| **Assembly (`.asmdef`)** | «Libreria» compilata a parte, con dipendenze dichiarate. |
| **Authority (autorità)** | Il peer che ha l'ultima parola su un dato. |
| **Berth** | Posto letto: punto di comparsa del marinaio su una nave. |
| **Client** | Programma collegato a un server; mostra lo stato e invia intenzioni. |
| **Component** | Pezzo di comportamento attaccato a un GameObject. |
| **Delta time** | Durata dell'ultimo frame in secondi (`Time.deltaTime`). |
| **Editor** | Il programma Unity con cui si costruisce il gioco; anche: codice che gira solo lì. |
| **Execution order** | Ordine in cui gli script ricevono `Update`. |
| **Frame** | Un'immagine disegnata; `Update` gira una volta per frame. |
| **GameObject** | Oggetto in scena; un contenitore di componenti. |
| **Heading** | Rotta della nave in gradi (0 = +Z). |
| **Host** | Server e giocatore nello stesso programma. |
| **Inspector** | Pannello dell'Editor che mostra i componenti dell'oggetto selezionato. |
| **Interpolazione** | Calcolo di valori intermedi tra due snapshot noti. |
| **Kinematic (cinematico)** | Movimento calcolato per regole semplici, senza simulazione fisica. |
| **Mesh** | Forma 3D (vertici e triangoli). |
| **NetworkBehaviour** | `MonoBehaviour` con accesso alla rete. |
| **NetworkManager** | Oggetto centrale di Netcode: avvia sessioni e gestisce connessioni. |
| **NetworkObject** | Componente che rende un GameObject presente in rete. |
| **NetworkVariable** | Variabile replicata automaticamente dal server ai client. |
| **Owner** | Il client che possiede un oggetto di rete. |
| **Peer** | Un programma partecipante alla sessione (server o client). |
| **Prefab** | GameObject salvato come file, usato come stampino. |
| **Raycast** | Raggio invisibile per scoprire cosa si trova in una direzione. |
| **RPC** | Funzione chiamata su un peer ed eseguita su un altro. |
| **ScriptableObject** | Dati salvati in un file asset, usati qui per la configurazione. |
| **Snapshot** | «Fotografia» timbrata dello stato della nave. |
| **Spawn** | Creare un oggetto di rete su tutti i peer. |
| **Station (postazione)** | Console a bordo occupabile da un marinaio alla volta. |
| **Struct** | Tipo valore, piccolo pacchetto di dati copiato per valore. |
| **Tick** | Un ciclo di aggiornamento della rete, indipendente dai frame. |
| **Transform** | Componente con posizione, rotazione, scala e gerarchia di ogni GameObject. |
| **Server dedicato** | Server senza giocatore. |
