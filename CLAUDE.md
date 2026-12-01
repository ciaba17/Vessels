# CLAUDE.md

Guida operativa per Claude Code in questo repository.

## Progetto

- Prototipo PvP navale 3D in prima persona, multiplayer. Unity 6.6, PC (Windows), URP, Input System, Netcode for GameObjects + Unity Transport.
- **Fonte di verità:** `NAVAL_PVP_prototipo_spec.md` (in italiano). Leggila prima di iniziare qualsiasi lavoro. Questo file contiene solo regole operative: i dettagli di gioco stanno nella spec (§4-§10 regole, ruoli, sistemi, danni, stallo; §13 architettura; §14 fasi). Se spec e questo file si contraddicono, segnalalo all'utente invece di scegliere da solo.
- **Stato attuale:** nessuna fase completata. Fase 0 non iniziata: non esistono ancora progetto Unity, script di build o test. Aggiorna questa riga a ogni fase completata.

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

Non ancora definiti. Quando esistono (fase 0), scrivi qui:
- comando di build batchmode;
- comando del Test Runner da riga di comando;
- come avviare host + client in locale;
- layout di cartelle e assembly.

## Filosofia di ingegneria

- Preferisci soluzioni semplici. Ogni astrazione deve giustificare la propria esistenza.
- Riusa il codice esistente prima di introdurre un nuovo sistema. Evita dipendenze e framework non necessari.
- Non fare refactor di codice non correlato.
- Profila prima di ottimizzare.
- Correttezza, sicurezza e prestazioni non si sacrificano per avere meno righe.

