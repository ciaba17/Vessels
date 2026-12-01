# NAVAL PvP — Specifica del primo prototipo

> Documento destinato a un agente di codice. Descrive cosa costruire, in quale ordine e come verificare che funzioni.
> Lingua del progetto: italiano per la documentazione di design, inglese per codice, commenti, testo di gioco e UI.

---

## 0. Come usare questo documento (istruzioni per l'agente)

1. Lavora **una fase alla volta** (sezione 14). Non iniziare la fase N+1 finché i criteri di accettazione della fase N non sono soddisfatti.
2. Ogni fase deve lasciare il progetto **compilabile e avviabile**.
3. Tutti i valori numerici di bilanciamento (danni, tempi, vita, cooldown) vanno in **ScriptableObject o file di config**, mai hardcoded. I numeri in questo documento sono valori iniziali da tarare.
4. Se un requisito è ambiguo, scegli il comportamento più semplice, annotalo in `DECISIONS.md` e vai avanti. Non bloccarti.
5. Quando una regola dice "fuori scope", **non implementarla**, ma lascia l'architettura abbastanza pulita da poterla aggiungere dopo.
6. Prima di scrivere codice di rete verifica la documentazione del pacchetto effettivamente installato: le API cambiano tra versioni.

---

## 1. Visione

Gioco PvP multiplayer in **prima persona 3D**. Piccoli equipaggi di giocatori gestiscono una nave da guerra moderna, camminandoci dentro e svolgendo compiti a postazioni dedicate. Due flotte si affrontano.

Il gioco si gioca su due livelli:
- **Dentro la nave:** collaborazione frenetica tra i membri dell'equipaggio.
- **Tra le navi:** coordinamento della flotta tramite comunicazioni.

**Sensazione obiettivo:** frenetico e quasi "overwhelming", con momenti di tensione estrema alternati a brevi respiri. Il capitano deve avere la sensazione di tenere insieme una macchina che sta per rompersi.

**Livello di realismo:** simulazione impegnativa nei sistemi (danni localizzati, componenti che si rompono, procedure), ma le singole azioni dei giocatori sono brevi (minigiochi da 10-30 secondi) per non rallentare il ritmo.

---

## 2. Scope del prototipo

### Dentro (da implementare)
- Ambientazione contemporanea.
- 2 squadre, **2 navi per squadra**, **4 giocatori per nave** → 16 giocatori totali (deve funzionare anche con meno giocatori, vedi sezione 10).
- **Una sola classe di nave**: nave militare media moderna (tipo fregata/incrociatore leggero).
- 4 ruoli: Capitano/Timoniere, Addetto ai motori, Artigliere, Addetto alle comunicazioni.
- Spostamento in prima persona dentro la nave, interazione con postazioni.
- Sistema di danni e riparazioni a componenti.
- Task comuni per i tempi morti.
- Morte e respawn dei giocatori, nave in stallo con task di emergenza.
- Comunicazione: voce di prossimità a bordo + canale radio di flotta.
- Una mappa di mare aperto con qualche isola o ostacolo.
- Condizione di vittoria e limite di tempo.

### Fuori scope (NON implementare ora)
- Abbordaggi e combattimento a piedi tra giocatori.
- Altre classi di nave (sottomarino, portaerei, corazzata, ecc.).
- Aerei, caccia imbarcati, "maiali" (siluri pilotati).
- Altre epoche (Seconda guerra mondiale, futuristico).
- Matchmaking, account, progressione, store, personalizzazione.
- Sostituzione dei giocatori usciti con bot avanzati (vedi sezione 10 per la soluzione minima).
- Flotte numerose o variabili.

---

## 3. Stack tecnico

- **Engine:** Unity 6.6, PC (Windows). Render pipeline: URP.
- **Input:** Input System package.
- **Multiplayer:** Netcode for GameObjects con Unity Transport. Architettura **server-authoritative**: il server (o l'host) decide danni, posizioni delle navi, stato dei sistemi. I client inviano input e ricevono stato.
  - Modalità di test: **host + client** (un giocatore fa da host). Mantieni il codice compatibile con un futuro server dedicato.
  - Per sessioni/lobby usa Unity Multiplayer Services (Lobby + Relay), oppure un semplice join tramite IP nella fase iniziale.
- **Voce di prossimità:** Unity Vivox, o in alternativa un'altra soluzione voce con posizionamento 3D. Se non è subito disponibile, parti con la chat testuale e sostituiscila in una fase successiva (vedi fase 8).
- **Mare:** onde semplici (shader o mesh animata). Non serve realismo idrodinamico: serve che la nave sembri galleggiare e che il movimento sia leggibile.
- **Fisica della nave:** movimento **cinematico semplificato** (velocità, accelerazione, virata con inerzia), non una simulazione fluidodinamica completa. Il giocatore che cammina dentro la nave deve restare stabile mentre la nave si muove: usa il sistema "il giocatore è figlio della nave" o equivalente, con gestione corretta della sincronizzazione di rete.
- **Struttura del codice consigliata:** assembly definition separate per `Core`, `Ship`, `Roles`, `Combat`, `Networking`, `UI`.

> Nota: l'agente deve verificare le versioni esatte dei pacchetti compatibili con Unity 6.6 prima di installarli e annotarle in `DECISIONS.md`.

---

## 4. Regole di partita

### Flusso
1. **Lobby:** i giocatori entrano, scelgono la squadra (A/B) e la nave, poi il ruolo principale (tra quelli liberi).
2. **Briefing breve (30-60 s):** le navi si posizionano, i giocatori camminano a bordo, il capitano può parlare con la flotta.
3. **Battaglia.**
4. **Fine partita** e schermata di riepilogo.

### Condizione di vittoria
- Vince la flotta che **affonda tutte le navi avversarie**.
- **Limite di tempo: 20 minuti.** Allo scadere vince chi ha più punti.
- **Formula di punteggio (valori iniziali, pesi tutti configurabili):**
  - **1000** punti per ogni nave nemica affondata;
  - **+1 punto** per ogni **1%** di scafo residuo delle proprie navi (somma delle navi della squadra);
  - **+10 punti** per ogni **1%** di danno inflitto a scafo e sistemi delle navi nemiche.

### Incontri e scala del mare (stile World of Warships)
- La mappa è **piccola, pochi chilometri per lato** (ordine di grandezza ~4×4 km, configurabile).
- Le due flotte **spawnano ai lati opposti** e **convergono entro il primo minuto** dopo il briefing: non c'è una caccia lunga, l'incontro è rapido e quasi garantito.
- Il radar/minimappa dell'addetto alle comunicazioni segnala i contatti per guidare l'avvicinamento (portate in sezione 9).
- **Collisioni:** le isole **bloccano** la nave con rallentamento e danno leggero (mai uno scafo a 0 da un urto). I confini della mappa sono un **muro invisibile**.
- La nave **non si arena mai**: non esiste uno stallo da fondale. L'unico stallo è quello da scafo a 0 (sezione 10).

### Durata
- Partita target: **15-20 minuti**. Obiettivo di design: nessun giocatore deve restare inattivo a lungo (vedi sezione 10).

---

## 5. La nave

La nave è un **modello a sistemi e compartimenti**. Ogni sistema ha uno stato di salute, può danneggiarsi e va riparato.

### Sistemi (valori iniziali da tarare)
| Sistema | Funzione | Se danneggiato |
|---|---|---|
| Scafo | Integrità generale della nave | A 0 la nave va in stallo (sezione 10) |
| Motori | Velocità massima e accelerazione | Velocità ridotta fino a fermarsi |
| Timone | Capacità di virata | Virata lenta o bloccata |
| Armi | Cannone/i principali | Cadenza ridotta, imprecisione o blocco |
| Radio | Comunicazioni di flotta | Disturbi, poi canale interrotto |
| Energia | Alimenta gli altri sistemi | Altri sistemi funzionano a potenza ridotta |
| Incendi / falle | Eventi che peggiorano nel tempo se ignorati | Danno continuo agli altri sistemi |

### Resistenza e zone di danno (valori iniziali da tarare)
- **Resistenza:** una nave regge circa **8-12 colpi** in area scafo prima di affondare (hp scafo configurabile; riferimento ~10 colpi standard a piena integrità). Scontri brevi e violenti, coerenti con partite da 15-20 minuti.
- **Zone di danno = hitbox fisiche:** la nave ha **6-8 volumi di collisione visibili** (prua/armi, torre/plancia, scafo centrale, sala macchine, timone, poppa...). Il **punto d'impatto reale** del proiettile seleziona la zona e quindi il sistema colpito: mira mirata ha conseguenze leggibili.
- Ogni zona colpita consuma sia la risorsa del sistema sia una quota di scafo.

### Sistema energia
- L'energia è una **potenza totale fissa** che il motorista ripartisce su **3 leve con pesi fissi**: motori, armi, radio (valori iniziali: totale 100, pesi configurabili).
- Ogni sistema ha una quota minima per funzionare a pieno; sotto la quota il sistema va a **potenza ridotta**.
- Chiedere più potenza di quanta ne sia disponibile genera **sovraccarico** (evento da gestire, voce "Incendi / falle" della tabella sopra).
- A energia **0**: tutti i sistemi al minimo (nave lenta, armi bloccate, radio disturbata).

### Meccanica "tensione"
- Il danno subito genera **eventi** (incendio in un compartimento, falla, sovraccarico). Se non vengono gestiti, peggiorano ogni X secondi.
- **Risoluzione degli eventi:** ogni incendio o falla è un **evento con minigioco dedicato** (incendio → estintore su un punto preciso; falla → pannello di taratura in sequenza). Finché non è risolto, l'evento infligge **danno continuo** a scafo e sistemi del compartimento.
- Più eventi contemporanei aumentano la pressione sull'equipaggio: è il meccanismo principale per ottenere il ritmo frenetico.
- Dopo ogni attacco ci devono essere **finestre di respiro** (10-30 secondi) in cui il carico cala, per alternare tensione e rilascio.

### Layout fisico
- La nave ha interni percorribili: ponte di comando, sala macchine, postazione armi, sala radio, corridoi, ponte esterno.
- Layout semplice ma leggibile: ogni postazione deve essere raggiungibile in **meno di 15 secondi** a piedi dal ponte.
- Segnaletica chiara (luci, colori, cartelli) per orientarsi rapidamente.

---

## 6. Ruoli e postazioni

**Regola generale:** ogni giocatore sceglie un **ruolo principale** prima della partita. Qualsiasi postazione libera può essere usata da **chiunque** a bordo, ma con efficacia ridotta se non è il proprio ruolo (es. 50-60% di velocità/precisione). Il ruolo principale dà bonus e accesso alle azioni avanzate.

**Postazioni: layout fisso, occupazione variabile.** La nave ha sempre lo stesso layout con **una postazione principale per ruolo** (plancia, armi, radio, quadro energia) più **2-3 postazioni secondarie** generiche (es. rifornimento munizioni, rinforzo scafo). Con equipaggi ridotti le postazioni restano vuote ma comunque usabili: non esistono postazioni duplicate e il layout non cambia tra una partita e l'altra.

### 6.1 Capitano / Timoniere
- Il capitano **è anche il timoniere**: guida la nave dal ponte (rotta, velocità).
- Ha una **plancia con panoramica**: stato di tutti i sistemi, avvisi di danno, posizione delle navi alleate e nemiche note, stato dell'equipaggio (chi è vivo, dove si trova).
- Può **assegnare ordini in tempo reale** a singoli membri o a tutti: gli ordini appaiono come notifiche sull'HUD del destinatario (es. "Motori: ripara il timone", "Artigliere: bersaglio a prua", "Tutti: allarme incendio").
  - Ordini rapidi tramite **menu radiale con elenco fisso di circa 8-10 ordini predefiniti** (es. "Ripara il sistema", "Bersaglio a prua/poppa", "Allarme incendio", "Concentrate il fuoco", "Ripiegamento", "Tutti a postazione"), oltre alla voce. **Niente testo libero** nel prototipo.
  - Il destinatario può confermare/rifiutare con un tasto.
- **Successione automatica:** se il capitano muore o abbandona, il ruolo capitano (timone, plancia, ordini) **passa automaticamente** a un altro membro dell'equipaggio. In assenza di un capitano esperto la plancia resta comunque usabile da chiunque con efficacia ridotta (regola generale).
- Non fa task di riparazione. Il suo carico di lavoro deve essere alto: guidare, leggere la plancia, dare ordini e dialogare con le comunicazioni.
- Interazione con l'esterno **non diretta**: passa tramite l'addetto alle comunicazioni.

### 6.2 Addetto ai motori
- Gestisce propulsione ed energia. È il **ruolo tecnico principale** per riparazioni e manutenzione.
- Azioni:
  - Ripartire l'energia tra sistemi con le **3 leve a pesi fissi** motori/armi/radio (vedi sezione 5, "Sistema energia"), evitando sovraccarichi.
  - **Riparare** sistemi danneggiati con minigiochi 3D brevi (10-30 s), per esempio:
    - ricollegare cavi per colore,
    - girare valvole in sequenza,
    - allineare indicatori su un pannello,
    - spegnere un incendio con un estintore su un punto preciso.
  - Gestire sovraccarichi (es. raffreddare un reattore/motore a tempo).
- Anche gli altri ruoli possono riparare, ma più lentamente.

### 6.3 Artigliere
- Usa la postazione armi: mira, spara, ricarica.
- Il cannone ha **tempo di ricarica**, **munizioni** (con rifornimento, che richiede un minigioco), **brandeggio limitato** (angoli di tiro) e **traiettoria a proiettile fisico con parabola** (gravità e tempo di volo: si punta stimando distanza e movimento del bersaglio).
- **Due tipi di munizioni** (scelti prima del tiro, quantità configurabili):
  - **AP (perforante):** più danno ai sistemi, meno danno allo scafo.
  - **HE (alto esplosivo):** più danno allo scafo, probabilità di appiccare un **incendio** al compartimento colpito.
- Il bersaglio deve essere **identificato** tramite sensori/informazioni dalla radio o dal capitano: l'artigliere ha una visuale di mira, ma l'informazione sul bersaglio arriva dalla coordinazione.
- Quando non ci sono bersagli: **task secondarie** (manutenzione armi, controllo munizioni, calibrazione) per non restare inattivo.

### 6.4 Addetto alle comunicazioni
- Postazione radio. È **l'unico che può parlare sul canale di flotta** (vedi sezione 8).
- Azioni:
  - Trasmettere e ricevere sul canale di flotta.
  - **Radar/sensori** della nave: vede bersagli e navi alleate sulla mappa tattica e può marcare i contatti, condividendoli con la plancia e con le altre navi. **Portate iniziali (configurabili):** contatti visibili al radar entro **6-8 km**; oltre, nessun contatto (a meno di informazioni ricevute via radio dalle altre navi). Entro **~2 km** il nemico è comunque visibile a vista da chiunque (sezione 9).
  - Eseguire piccoli minigiochi di sintonizzazione per mantenere il segnale pulito sotto disturbo.
- Fa da ponte tra capitano e flotta: raccoglie informazioni dalle altre navi, le filtra e le riferisce.

---

## 7. Task comuni per i tempi morti

Obiettivo: nessun ruolo resta mai senza qualcosa di utile e **divertente** da fare.

- Ogni nave ha un insieme di **task di miglioramento** disponibili a tutti nei momenti calmi. Completarle dà **bonus temporanei** alla nave (es. +armatura, +velocità, ricarica più rapida, riparazione più veloce) o ricompense di partita.
- Esempi (tutti minigiochi brevi nel mondo 3D):
  - rinforzare lo scafo in un compartimento,
  - calibrare i sensori,
  - riempire/spostare munizioni,
  - ottimizzare i circuiti di energia,
  - preparare kit di riparazione.
- **Regola di design:** ogni task deve richiedere interazione attiva (non solo "tieni premuto un tasto") e durare 10-30 secondi.
- I bonus hanno una **durata limitata** o un **tetto**, per non creare squilibri.
- **Regola anti-stack:** ogni tipo di bonus **non si cumula con se stesso** (massimo 1 istanza per tipo di bonus). Ripetere lo stesso task ne **rinfresca la durata** invece di aggiungere un livello. Bonus di tipi diversi possono coesistere, ognuno con la propria durata.
- Il riparatore (cioè chi ha il ruolo motori) non deve mai essere senza attività: se non ci sono danni, ha accesso a task di manutenzione e miglioramento prioritari per il suo ruolo.

---

## 8. Comunicazione

> **Nota prototipo:** si parte con la **chat testuale** (nave e flotta) e il **menu radiale di ordini** come sostituti della voce. Il codice prevede fin da subito un'**astrazione del sistema vocale** (interfaccia con canale 3D di prossimità e canale di flotta) da riempire con Vivox o equivalente in una fase successiva. Regole di accesso identiche per voce e chat.

### Due canali
1. **Voce di prossimità a bordo:** chi è vicino ti sente, con attenuazione per distanza. Rende la nave un ambiente vivo e dà peso alla posizione dei membri.
2. **Canale di flotta (radio):** tra le navi alleate. **Solo l'addetto alle comunicazioni** può trasmettere; gli altri membri possono ascoltarlo se sono nella sala radio o tramite l'inoltro del capitano.
   - Il capitano può **inoltrare** una comunicazione dalla plancia, ma passa sempre dall'addetto alle comunicazioni.

### Supporti non vocali
- **Ordini rapidi** (menu radiale) e **ping** sulla mappa per chi non può o non vuole usare il microfono.
- Chat testuale di nave e di flotta come alternativa, con le stesse regole di accesso.

### Informazioni da scambiare
- Posizione dei bersagli, stato delle navi alleate (danni gravi, in stallo), richieste di supporto, piani d'attacco.

---

## 9. Combattimento e danni

- **Armamento base:** un cannone principale (o una batteria) per nave, con munizioni limitate e tempo di ricarica. Secondo tipo di arma opzionale (missile) solo se resta tempo dopo aver completato tutte le fasi.
- **Tiro:** il colpo è un **proiettile fisico con parabola** (gravità e tempo di volo). Niente hitscan: l'artigliere corregge mira e anticipo; la traiettoria è visibile.
- **Munizioni: due tipi** (vedi sezione 6.3):
  - **AP (perforante):** più danno ai sistemi, meno allo scafo.
  - **HE (alto esplosivo):** più danno allo scafo, probabilità di appiccare incendi.
- **Impatti:** i colpi danneggiano lo scafo e **possono danneggiare un sistema specifico** in base al punto di impatto (la nave ha zone di danno mappate ai sistemi).
- **Danno localizzato:** un impatto in sala macchine danneggia i motori; un impatto a prua danneggia le armi; ecc. Le zone sono **hitbox fisiche sulla nave (6-8)**: il punto d'impatto reale del proiettile seleziona la zona colpita (vedi sezione 5).
- **Resistenza:** ~**8-12 colpi** in area scafo per affondare (sezione 5), tutto configurabile.
- **Visibilità e rilevamento (valori iniziali, configurabili):**
  - **Vista:** una nave nemica è visibile a occhio entro **~2 km**, se nella linea di vista.
  - **Radar/sensori:** l'addetto alle comunicazioni vede i contatti entro **6-8 km** sulla mappa tattica e può condividerli con la flotta.
  - Oltre la portata radar: nessun contatto, salvo informazioni ricevute via radio dalle navi alleate.
- **Fuoco amico: disattivato.** I proiettili **attraversano le navi alleate** senza danneggiarle né i giocatori a bordo. Solo le navi nemiche subiscono danno.
- **Giocatori ai danni:** l'impatto nel compartimento colpito infligge **danno d'area** proporzionale al colpo a tutti i giocatori presenti. I giocatori hanno una **barra vita**: resta ferito con vita ridotta (visibile in HUD e ai compagni), muore solo quando la vita arriva a 0. Con la vita a 0 si applica il respawn (sezione 10).
- **Feedback chiaro:** ogni colpo deve avere effetti visivi, sonori e di scossa della telecamera; ogni sistema danneggiato deve avere un indicatore visibile sia in plancia sia nel luogo fisico.

---

## 10. Morte, respawn, stallo, abbandoni

### Morte del giocatore
- I giocatori possono morire per danni subìti nel loro compartimento, incendi, esplosioni.
- **Respawn a bordo** della propria nave dopo **30-60 secondi** (configurabile), in un punto sicuro (infermeria o ponte).
- Durante l'attesa il giocatore può osservare la plancia o i compagni; non resta davanti a uno schermo nero.
- Se la postazione occupata corrispondeva al **suo ruolo principale**, un altro membro può **sostituirlo temporaneamente** (regola delle postazioni libere della sezione 6).

### Nave in stallo (scafo a 0)
- La nave **si ferma**, non può più sparare né interagire con l'esterno (la radio resta di sola ricezione).
- Si attiva una **sequenza di emergenza**: serie di task che coinvolgono **tutti i ruoli** (es. motori: riavviare l'energia, artigliere: ripristinare l'alimentazione delle armi, comunicazioni: ristabilire il segnale, capitano: coordinare e confermare il riavvio).
- **Ruoli assenti:** se un ruolo necessario non è presente a bordo (giocatore morto, in attesa di respawn, assente o nave con equipaggio ridotto), il task di quel ruolo **va affrontato da un altro membro dell'equipaggio** al suo posto, con efficacia ridotta (regola postazioni della sezione 6). Con 2 giocatori la sequenza si riduce ai task dei ruoli presenti: lo stallo resta **sempre recuperabile** con chi c'è a bordo.
- Se completate entro **60-90 secondi**, la nave **torna operativa** con una frazione di scafo (es. 30%).
- Se la nave subisce un altro colpo mentre è in stallo, oppure scade il tempo, viene **affondata definitivamente**.

### Nave affondata
- L'equipaggio è **eliminato** per il resto della partita (la partita dura al massimo 20 minuti, quindi l'attesa è limitata).
- Gli eliminati passano in **modalità spettatore** sulle proprie navi alleate e possono comunicare tramite ping e chat degli spettatori.
- *Idea per versioni future:* rientro con una nave di riserva o trasferimento dell'equipaggio (fuori scope ora).

### Abbandono di un giocatore
- **Soluzione minima per il prototipo:** quando un giocatore esce, la sua postazione resta libera e può essere usata dai compagni (regola della sezione 6). Opzionale: un **bot semplicissimo** che occupa la postazione con un'efficacia molto bassa e si limita a un comportamento di base (es. l'artigliere bot spara al bersaglio più vicino in arco, il motorista bot ripara automaticamente con velocità ridotta).
- **Il bot di qualità è fuori scope**: se ne parlerà dopo il prototipo.

### Partite con meno giocatori
- Il prototipo deve poter essere testato anche con **2-4 persone**: le navi senza giocatore sono guidate da **bot semplici** o restano ferme come bersagli per i test.

---

## 11. Ritmo di gioco

- Il gioco alterna **picchi di pressione** e **respiri**: dopo uno scontro intenso, 10-30 secondi con carico basso in cui si fanno task comuni e riparazioni.
- Il carico può essere regolato da un "direttore" semplice che modula la frequenza di eventi (incendi, sovraccarichi) in base all'intensità recente.
- Il capitano deve sempre avere abbastanza informazioni e ordini da dare, senza però poter fare tutto da solo.

---

## 12. Interfaccia (HUD)

- **Tutti:** indicatore di vita, ordine attivo del capitano, indicatori della propria postazione, mini-mappa della nave con eventuali emergenze.
- **Capitano:** plancia con stato sistemi, lista equipaggio, mappa tattica, menu ordini rapidi.
- **Comunicazioni:** mappa radar, lista contatti, indicatore del canale di flotta.
- **Artigliere:** mirino, munizioni, ricarica, indicatore dell'arco di tiro, tipo di munizione selezionata (AP/HE).
- **Motori:** pannello energia, lista sistemi danneggiati con priorità.
- Testi e UI in **inglese** (struttura localizzabile).

---

## 13. Architettura multiplayer (linee guida)

- **Autorità del server** su: posizione/velocità delle navi, stato dei sistemi, danni, salute dei giocatori, risultato dei minigiochi (il client può eseguire l'interazione, il server convalida l'esito).
- **Sincronizzazione della nave:** le navi si muovono sul server; i giocatori che camminano a bordo hanno una **posizione relativa alla nave**, per evitare scatti.
- **Eventi:** danni, incendi, ordini del capitano e messaggi radio come messaggi di rete affidabili.
- **Voce:** architettata come servizio esterno con canali: uno per posizione 3D a bordo, uno per la flotta (con permesso di trasmissione limitato). **Nel prototipo il canale vocale è rappresentato dalla chat testuale** con le stesse regole di accesso; l'interfaccia resta quella definitiva per inserire Vivox o equivalente senza riscritture.
- **Test locali:** possibilità di avviare più istanze sulla stessa macchina per provare host e client.
- **Latenza:** target di gioco accettabile fino a ~150 ms; usa interpolazione per navi e giocatori.

---

## 14. Fasi di sviluppo (in ordine)

Ogni fase ha **obiettivo**, **da fare** e **criteri di accettazione**. Non passare alla successiva se i criteri non sono soddisfatti.

### Fase 0 — Setup progetto
- **Da fare:** progetto Unity 6.6 con URP, Input System, struttura cartelle e assembly, `DECISIONS.md`, `README.md` con le istruzioni di build/avvio.
- **Accettazione:** il progetto si apre e compila senza errori; una scena vuota è avviabile.

### Fase 1 — Nave e movimento (singleplayer)
- **Da fare:** mare semplice, una nave con interni percorribili, giocatore in prima persona che cammina a bordo senza scivolare o tremare mentre la nave si muove. Controlli di navigazione (rotta, velocità) dal ponte.
- **Accettazione:** il giocatore può camminare dalla plancia alla sala macchine mentre la nave vira e accelera, senza glitch evidenti.

### Fase 2 — Multiplayer base
- **Da fare:** host/client, lobby minima, spawn di più giocatori sulla stessa nave, sincronizzazione di nave e giocatori (posizione relativa).
- **Accettazione:** 2-4 giocatori camminano insieme sulla nave mentre il timoniere la guida; la posizione è coerente tra i client.

### Fase 3 — Postazioni e ruoli
- **Da fare:** i 4 ruoli, scelta del ruolo principale, sistema di postazioni (occupa/libera), regola "postazione usabile da chiunque con efficacia ridotta".
- **Accettazione:** ogni postazione può essere occupata, con interfaccia base; un giocatore non specializzato può usarla con efficacia ridotta verificabile.

### Fase 4 — Sistemi nave e danni
- **Da fare:** sistemi della sezione 5 (incluso **sistema energia a 3 leve**), zone di danno con hitbox fisiche, eventi (incendi, falle, sovraccarichi), degrado nel tempo, indicatori in plancia.
- **Accettazione:** un danno simulato provoca un evento che peggiora se ignorato e che si risolve riparando; la plancia mostra lo stato in tempo reale.

### Fase 5 — Minigiochi di riparazione e task comuni
- **Da fare:** almeno **3 minigiochi di riparazione** e **3 task comuni** in 3D, con feedback chiari.
- **Accettazione:** ogni minigioco dura 10-30 secondi, ha esito successo/fallimento e produce l'effetto previsto sul sistema o sul bonus.

### Fase 6 — Combattimento tra navi
- **Da fare:** cannone con mira/ricarica/munizioni (**proiettile fisico con parabola**, **AP e HE**), impatti, danno localizzato tramite **hitbox di zona (6-8)**, 2 navi che si sparano, vittoria/sconfitta per scafo a 0.
- **Accettazione:** due navi controllate da giocatori possono ingaggiarsi e affondarsi (~8-12 colpi); il punto d'impatto reale seleziona la zona e quindi il sistema danneggiato; AP e HE hanno effetti distinguibili; i colpi alleati non danneggiano la nave amica.

### Fase 7 — Morte, respawn, stallo, fine partita
- **Da fare:** morte e respawn dei giocatori, nave in stallo con sequenza di emergenza, affondamento definitivo, modalità spettatore, condizione di vittoria e limite di 20 minuti con punteggio.
- **Accettazione:** un ciclo completo di partita arriva a un vincitore; lo stallo si può recuperare o termina con l'affondamento.

### Fase 8 — Comunicazioni e ordini
- **Da fare:** chat testuale nave e flotta con le **regole di accesso della voce** (canale di flotta riservato all'addetto alle comunicazioni), radar/contatti condivisi, ordini del capitano con notifiche, ping. L'**astrazione del sistema vocale** è già predisposta: la voce vera e propria (Vivox o equivalente) si collega qui solo se disponibile senza bloccare la fase, altrimenti la chat resta il sostituto ufficiale.
- **Accettazione:** il capitano assegna un ordine e il destinatario lo vede in HUD; le comunicazioni tra due navi funzionano solo tramite l'addetto alle comunicazioni (solo l'addetto alle comunicazioni trasmette sulla chat di flotta; l'ascolto segue la sezione 8); il codice vocale è intercambiabile senza modifiche alle regole.

### Fase 9 — Flotta (2 navi per squadra) e ritmo
- **Da fare:** partita completa 2 contro 2 navi (4 vs 4 giocatori per nave = 16 giocatori), direttore di intensità, mappa con isole, bilanciamento iniziale.
- **Accettazione:** una partita completa dura 15-20 minuti, senza giocatori inattivi per lunghi periodi, con alternanza visibile di tensione e respiro.

### Fase 10 — Rifinitura e test
- **Da fare:** abbandoni (postazioni libere ed eventuale bot minimo), partite con pochi giocatori, tutorial/briefing minimo, correzione dei bug principali, raccolta dati utile al bilanciamento (log di danni, tempi di task, durata partita).
- **Accettazione:** partita completa giocabile da un gruppo di amici senza assistenza; elenco dei problemi noti in `KNOWN_ISSUES.md`.

---

## 15. Convenzioni di lavoro per l'agente

- **Consegna per fase:** al termine di ogni fase scrivi un breve riepilogo (cosa è stato fatto, cosa no, come testarlo).
- **Test:** dove sensato aggiungi test automatici (logica di danni, regole di respawn, calcolo del punteggio). Per ciò che richiede più persone, descrivi uno **scenario di test manuale** passo-passo.
- **Qualità del codice:** nomi chiari, classi piccole, niente numeri magici, eventi invece di riferimenti incrociati dove possibile.
- **Asset:** per il prototipo usa **primitive e asset gratuiti/placeholder**. Non inseguire la grafica finale.
- **Non inventare funzioni** non richieste: se pensi a un miglioramento, scrivilo in `IDEAS.md`.
- **Se un requisito è troppo costoso o rischioso**, proponi una semplificazione in `DECISIONS.md` e procedi con quella.

---

## 16. Funzioni future (solo per tenere pulita l'architettura)

- Abbordaggi e combattimento a piedi.
- Altre classi: sottomarino, portaerei (con caccia imbarcati), corazzata, fregata, cacciatorpediniere.
- "Maiali" (siluri a lenta corsa pilotati da incursori).
- Altre epoche: Seconda guerra mondiale, futuristica.
- Flotte numerose e variabili; numero di giocatori per nave in funzione della classe (es. sottomarino 3, portaerei 8).
- Bot di qualità che sostituiscono i giocatori usciti.
- Matchmaking, progressione, personalizzazione.
- Rientro con nave di riserva o trasferimento dell'equipaggio dopo l'affondamento.

Predisponi nel codice interfacce e strutture dati (`ShipClass`, `Role`, `Weapon`, `Era`) abbastanza generiche da accoglierle senza riscrivere tutto.

---

## 17. Decisioni prese e decisioni ancora aperte

### Prese
- Ambientazione contemporanea; prima persona 3D; simulazione impegnativa con azioni brevi.
- 2 navi per squadra, 4 giocatori per nave, una sola classe di nave nel prototipo.
- 4 ruoli: capitano/timoniere, motori, artigliere, comunicazioni.
- Ruolo principale scelto prima della partita, postazioni usabili da chiunque con efficacia ridotta. **Layout postazioni fisso, occupazione variabile.**
- Abbordaggi rimandati; respawn dei giocatori a bordo in 30-60 s; nave in stallo con task di emergenza. **Ruoli assenti durante lo stallo: coperti da un altro membro dell'equipaggio.**
- Vittoria: affondare la flotta avversaria, con limite di 20 minuti e vittoria ai punti **con formula definita (sezione 4)**.
- Unity 6.6, PC, multiplayer.
- **Incontri:** mappa piccola (pochi km), spawn opposti, convergenza entro il primo minuto (stile World of Warships).
- **Tiro:** proiettile fisico con parabola; munizioni **AP e HE**; zone di danno = **hitbox fisiche 6-8**; **~8-12 colpi** per affondare; **fuoco amico disattivato**.
- **Rilevamento:** vista ~2 km, radar 6-8 km.
- **Danno ai giocatori:** barra vita con **danno d'area** nel compartimento colpito.
- **Collisioni:** isole bloccanti con danno leggero, confini a muro invisibile, nessun arenamento.
- **Energia:** 3 leve a pesi fissi (motori/armi/radio), sovraccarico se eccesso di richiesta.
- **Eventi incendio/falla:** ciascuno risolto con un minigioco dedicato.
- **Capitano assente:** successione automatica del ruolo a un altro membro; ordini da **elenco fisso** di ~8-10 voci, niente testo libero.
- **Bonus dei task:** nessuno stack per tipo; ripetere il task rinfresca la durata.
- **Voce:** nel prototipo si parte da **chat testuale + ordini radiali**, con astrazione pronta per Vivox o equivalente.

### Ancora aperte (decide l'agente con la soluzione più semplice e la annota in `DECISIONS.md`)
- Soluzione voce definitiva (Vivox o altro): da scegliere quando si reintroduce la voce, il prototipo parte con la chat.
- Server dedicato o host come modalità principale di test.
- Valori esatti di bilanciamento (danni, tempi, bonus) — gli ordini di grandezza sono definiti, i numeri precisi no.
- Tipo preciso di minigiochi oltre ai 3 minimi.
- Se introdurre un secondo tipo di arma (missile) nel prototipo.
