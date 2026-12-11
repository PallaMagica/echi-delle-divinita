# Ricerche e progressione del villaggio

Stato: design concordato, implementati la distinzione tra ciottoli e rocce,
la raccolta iniziale limitata ai ciottoli e lo sblocco automatico di Utensili primitivi,
che abilita l'estrazione dalle rocce. Sono implementati anche il contatore della
pietra estratta, lo sblocco automatico della muratura e la schermata ricerche essenziale.
Gli upgrade effettivi delle case e le ere restano da implementare.
I valori di bilanciamento
e le decisioni aperte sono indicati esplicitamente; non costituiscono requisiti definitivi.

## Obiettivo

Il giocatore è il sovrano del villaggio, come descritto nella
[visione del gioco](README.md#visione-del-gioco). Le scoperte derivano dalle
attività della comunità e dalle priorità assegnate dal sovrano.

Guidare lo sviluppo del villaggio attraverso scoperte legate alle attività degli
abitanti. Nella prima era il villaggio impara facendo; nell'era successiva può
investire materiali e lavoro in una ricerca specializzata scelta dal giocatore.

La sequenza dalla fondazione alla prima casa di pietra costituisce il percorso
previsto per il tutorial iniziale. La guida attuale arriva agli utensili primitivi;
l'estensione fino alla prima casa di pietra resta da implementare. I ciottoli
iniziali sono garantiti, mentre legno, cibo e rocce dipendono dalla generazione
naturale. Le meccaniche di ricerca continuano a far parte della simulazione
anche dopo il tutorial.

## Prima progressione

1. Gli abitanti raccolgono legno e ciottoli senza utensili.
2. Le consegne al deposito soddisfano i requisiti della ricerca base
   **Utensili primitivi**, che si completa automaticamente.
3. Gli utensili sbloccano l'estrazione dalle rocce. Sono uno sblocco permanente:
   in questa fase non esistono produzione individuale, inventario o usura degli utensili.
4. La pietra estratta e consegnata fa avanzare la ricerca base
   **Lavorazione della pietra**, che abilita le case di pietra.
5. Il giocatore può avviare una campagna di miglioramento delle abitazioni.
6. Raggiunti tutti i traguardi dichiarati della prima era, il villaggio passa
   automaticamente all'era successiva, che rende disponibile l'edificio di ricerca.

I nomi delle ricerche sono nomi di lavoro. Quantità e tempi restano da bilanciare.

## Ricerche automatiche e contatori

- Non richiedono selezione attiva e non consumano le risorse dei requisiti.
- Contano le quantità effettivamente consegnate al deposito dalla fondazione
  del villaggio, anche prima che la ricerca diventi visibile o disponibile.
- Il consumo successivo delle scorte non riduce i progressi accumulati.
- Una ricerca si completa quando soddisfa sia i prerequisiti sia le quantità.
- Ciottoli e pietra estratta confluiscono nella stessa scorta di **pietra**.
  La provenienza deve comunque essere conservata nei contatori di progressione.
- Per Utensili primitivi contano legno e ciottoli; per Lavorazione della pietra
  conta soltanto la pietra estratta dalle rocce dopo lo sblocco degli utensili.
- Accumulare soltanto ciottoli non deve completare la ricerca di muratura.

La prima progressione dispone di ciottoli raggiungibili garantiti alla fondazione,
in quantità pari al requisito degli utensili. Le regole di distribuzione attuali
sono descritte nel README; la frequenza naturale casuale rimane invariata.

## Campagna di miglioramento delle case

Lo sblocco della muratura abilita gli upgrade, ma non autorizza da solo spese.
Il giocatore avvia la campagna dal pannello del villaggio, separato dalle ricerche.

- Ogni casa base offre un posto; la casa di pietra ne offre due.
- Un avvio autorizza gli upgrade delle case base esistenti in quel momento.
  Le case costruite successivamente non vengono aggiunte alla campagna.
- La campagna procede una casa alla volta, anche se ci sono già posti liberi.
- Il giocatore imposta una riserva minima di pietra da mantenere **dopo** la spesa.
  Un lavoro può partire soltanto se scorte meno costo sono almeno pari alla riserva.
- I materiali del singolo upgrade vengono impegnati all'avvio del suo cantiere;
  non viene prelevato in anticipo il costo dell'intera campagna.
- In mancanza di pietra la campagna attende e riprende quando la condizione è soddisfatta.
- Il giocatore può sospenderla: nessun nuovo upgrade parte, ma quello già iniziato termina.
- Durante i lavori restano disponibili i posti esistenti; il posto aggiuntivo
  viene assegnato solo al completamento, una sola volta per casa.
- La campagna termina quando tutte le case autorizzate sono migliorate.
  Per le nuove case serve una nuova autorizzazione.
- Il giocatore sceglie una priorità generale tra **Nuove case** e **Upgrade**.
  La priorità riguarda i lavori da iniziare e non interrompe quelli in corso.

Il pulsante deve indicare quando la campagna è avviabile. Durante l'esecuzione
il pannello deve rendere leggibili avanzamento, riserva e motivo dell'attesa o sospensione.
Il deposito pieno non è il requisito di avvio: è stato sostituito dalla riserva configurabile.

## Ere

Il passaggio è automatico, senza pulsante di conferma. Requisiti e avanzamento
devono essere consultabili prima del passaggio, rendendo comprensibile quale
azione completerà l'ultimo requisito.

La nuova era sblocca possibilità, senza aumentare immediatamente bisogni e costi
del villaggio: eventuali nuovi consumi dipendono dall'uso dei nuovi contenuti.

### Passaggio dalla prima alla seconda era

Design da implementare. Il passaggio richiede contemporaneamente:

- **Utensili primitivi** completati.
- **Lavorazione della pietra** completata.
- Almeno **una casa di pietra completata**, non un upgrade appena avviato.
- Almeno **10 abitanti presenti** nel villaggio; letti liberi e arrivi in attesa
  non contano. Dieci è una soglia iniziale configurabile, da verificare giocando.

La schermata ricerche mostra tutti e quattro i requisiti e i valori correnti.
Il passaggio avviene una sola volta e non viene revocato se successivamente
la popolazione diminuisce. Non consuma risorse, non ricrea il villaggio e non
assegna automaticamente lavoratori o avvia cantieri e ricerche a pagamento.
Non richiede deposito pieno, agricoltura o edificio di ricerca, che si sbloccano
solo nella nuova era. La fine della guida attuale non equivale al passaggio d'era.

La soglia demografica deve essere raggiungibile con la raccolta spontanea,
lasciando abitanti disponibili per legno, pietra e costruzione. La partita
segnalata con circa 37 raccoglitori su 40 abitanti è un riferimento per indagare
produttività, distanze e trasporto, non un rapporto di lavoro da rendere normale.
L'agricoltura deve arrivare prima che alimentare il villaggio assorba quasi
tutta la comunità; non deve nascondere eventuali problemi della raccolta iniziale.

### Seconda era: agricoltura e specializzazione

Nome di lavoro: **Era del villaggio**. Il suo obiettivo è sostenere la crescita
liberando lavoro per costruzione, ricerca e altri mestieri.

- Il passaggio rende disponibili l'edificio di ricerca, la politica di
  accoglienza e la costruzione del granaio. Nessuno viene costruito automaticamente.
- L'edificio di ricerca permette il progetto **Agricoltura**, disponibile
  immediatamente come prima ricerca speciale. Il progetto sblocca i campi e il
  lavoro dei contadini; non richiede colture, raccolti o materiali agricoli.
- Edificio, progetto, primo campo e granaio usano materiali già ottenibili
  nella prima era. Costi e tempi devono consentire l'avvio con un solo ricercatore
  e con gli altri abitanti ancora impegnati a sostenere il villaggio.
- Il sovrano destina terreno adatto e raggiungibile alla coltivazione e assegna
  contadini. Preparazione, semina, crescita e raccolto sono attività autonome.
  Il primo ciclo usa una sola coltura e produce la risorsa condivisa **cibo**.
- L'agricoltura richiede attesa iniziale e lavoro, ma deve offrire una resa media
  per lavoratore superiore alla raccolta spontanea in condizioni confrontabili.
  I raccoglitori restano utili per sostenere l'avvio e integrare i raccolti.
- Il granaio aumenta la capacità alimentare condivisa: non introduce ancora
  depositi locali o trasportatori. Deve permettere scorte adeguate all'intervallo
  tra i raccolti; dimensionamento e gestione delle eccedenze sono descritti in
  [Food design](FOOD_DESIGN.md#agricoltura-e-scorte-nella-seconda-era).
- La politica di accoglienza permette di stabilizzare popolazione e scorte
  durante l'investimento in campi e ricerca.

Il primo sviluppo esclude stagioni, siccità, irrigazione obbligatoria,
fertilità che si esaurisce, semi come risorsa, mulini, farina e pane. Colture
diverse e trasformazioni alimentari potranno ampliare il sistema dopo aver
verificato il ciclo essenziale. Non si aggiungono nuovi bisogni al solo cambio d'era.

La seconda era deve essere valutata con una partita continua dalla fondazione:
raggiungere la soglia senza forniture debug, costruire l'edificio, ricercare
con un solo abitante, avviare il campo e superare il primo intervallo tra raccolti.
Una prova a 40 abitanti deve poi misurare quanti lavoratori alimentari servono,
comprendendo preparazione e trasporto, e verificare che rimanga una quota
sostanziale della popolazione disponibile per gli altri lavori.

Il passaggio alla terza era resta da progettare. Popolazione, produzione agricola
e specializzazione sono possibili traguardi, ma non costituiscono requisiti già
fissati; nessun ulteriore passaggio deve attivarsi con obiettivi segnaposto.

### Sblocco delle politiche di governo

Direzione concordata, da implementare: la seconda era introduce le politiche
di governo come nuove possibilità di amministrazione del regno.

- Prima dello sblocco, gli arrivi seguono automaticamente le condizioni di
  cibo e alloggio; il sovrano impara a gestire lavori e priorità nel tutorial.
- La prima politica prevista riguarda l'accoglienza: consentire gli arrivi
  quando ci sono risorse e posti sufficienti oppure sospenderli.
- All'ingresso nella seconda era resta attivo **Consenti arrivi**. **Sospendi
  arrivi** conserva il progresso del timer senza accumulare nuovi arrivi;
  riattivandoli valgono ancora i normali controlli su cibo e alloggio. Non allontana
  gli abitanti già presenti e non consuma risorse.
- Le politiche devono permettere di governare più villaggi senza richiedere
  l'approvazione di ogni singola famiglia. Una regola generale del regno potrà
  essere accompagnata da eccezioni locali, le cui modalità restano da definire.
- Le richieste rivolte direttamente al sovrano sono riservate a situazioni
  eccezionali che meritano una scelta, come un gruppo di profughi che supera
  la capacità disponibile. Questo è un esempio di evento, ancora da progettare.

Le altre politiche e le modalità delle eccezioni restano da definire.
Le politiche non fanno parte del prototipo attuale.

## Ricerche speciali

- Richiedono l'edificio dedicato, disponibile nell'era successiva.
- Il giocatore seleziona la ricerca; una sola ricerca speciale avanza alla volta nel villaggio.
- I materiali vengono pagati all'avvio del progetto e non rimborsati quando viene sospeso.
- Servono abitanti assegnati come ricercatori; aumentarne il numero accelera il lavoro.
- Senza ricercatori il progetto si ferma conservando i progressi.
- È possibile passare a un altro progetto mantenendo progressi e investimento
  del precedente. Riprenderlo non richiede di pagarne nuovamente il costo iniziale.

## Schermata ricerche

- Le ricerche disponibili mostrano requisiti, avanzamento e beneficio.
- Il livello immediatamente successivo è visibile ma bloccato, con nome,
  beneficio e prerequisiti leggibili.
- Le tecnologie più lontane sono coperte da nuvole e si rivelano con la progressione.
- Le ricerche automatiche devono distinguersi da quelle selezionabili.
- I requisiti del passaggio d'era sono consultabili nella schermata.
- Riserva di pietra, avvio e sospensione della campagna appartengono al pannello villaggio.

## Stato attuale del codice

Stato dopo i primi cinque interventi sulla raccolta e sulla ricerca:

- `StoneSource` distingue ciottoli e rocce con un tipo immutabile.
  `InfiniteBiomeWorld` li registra come sorgenti finite, con scorte differenti,
  e consente di riservare e raccogliere ciottoli fin dall'inizio e rocce soltanto
  dopo Utensili primitivi. Il bootstrap collega esplicitamente la ricerca del
  villaggio al mondo; senza ricerca collegata le rocce restano bloccate.
  La regola vale anche per le risorse debug e sopravvive allo streaming.
- `ResourceLedger` conserva la pietra corrente, con capacità 30, e il totale dei
  ciottoli consegnati, distinto dalla pietra generica/debug e da quella delle rocce.
  Il totale della pietra estratta registra solo consegne accettate di origine Rock;
  la muratura esclude il totale già presente al completamento degli utensili.
  Il totale del legno consegnato rimane cumulativo anche dopo il consumo.
- `StoneGathering` conserva la provenienza del carico fino al deposito; solo la
  quantità accettata aggiorna il totale dei ciottoli.
- `VillageResearch` si inizializza alla fondazione, valuta anche le consegne
  pregresse e completa Utensili primitivi una sola volta, senza spesa. Le soglie
  provvisorie di 8 legni e 6 ciottoli sono configurabili su `PrototypeBootstrap`.
  La muratura richiede poi 12 pietre estratte, soglia provvisoria configurabile sul
  bootstrap. Entrambe le ricerche si completano una sola volta senza consumare scorte.
- Il pulsante Ricerche apre la vista dedicata con requisiti, progressi, benefici
  e prerequisiti. Un segnaposto sotto le nuvole rappresenta le conoscenze lontane:
  il loro catalogo e le regole di rivelazione arriveranno con le ere.
  Stato e progressi sono consultabili anche nel pannello F3.
- Un deposito pieno può essere liberato dal giocatore tramite Scarta 5 pietre e
  conferma nel pannello lavori. Lo scarto non riduce i contatori o revoca scoperte;
  evita che i ciottoli occupino tutto lo spazio necessario alla muratura.
- La capienza 30 è un valore del prototipo: costo degli upgrade e riserva devono
  poter essere soddisfatti insieme, oppure il sistema rimarrebbe in attesa per sempre.
- Le case base sono costruite automaticamente per necessità abitativa e aggiungono
  un posto tramite `VillagePopulation`. Gli upgrade richiedono una gestione propria.
- Lo stato delle sorgenti sopravvive allo streaming dei chunk nella sessione;
  questo non equivale a un sistema di salvataggio persistente della progressione.

## Statistiche per il bilanciamento

Design da implementare. Serve un rapporto di partita consultabile dagli strumenti
di sviluppo ed esportabile per valutare l'intero gameplay: economia, progressione,
ritmo, difficoltà, comprensibilità e scelte del sovrano. Deve supportare una singola
prova e il confronto tra più partite e versioni, senza dipendere da un problema
specifico, da una risorsa o da una soglia di popolazione. Non modifica da solo il gioco.

### Ricerca e criteri adottati

Fonti consultate l'11 dicembre 2026. Le pratiche seguenti motivano il metodo;
catalogo, intervalli e formati proposti sotto sono adattamenti per questo progetto,
non standard universali né obblighi di installare gli SDK delle fonti.

- [Unity — Events](https://docs.unity.com/en-us/analytics/events/events): definire
  le domande di design e registrare azioni con il contesto necessario a valutarle.
  Applicazione: ogni metrica deve dichiarare domanda, unità e decisione supportata.
- [GameAnalytics — Plan implementation](https://docs.gameanalytics.com/getting-started/plan-your-sdk-implementation/):
  eventi di sessione, progressione, risorse, uso delle funzioni ed errori hanno
  ruoli diversi. Applicazione: famiglie distinte, con contratto comune estensibile.
- [GameAnalytics — Resource events](https://docs.gameanalytics.com/events-metrics-and-filtering/event-types/resource-events/):
  distinguere acquisizioni e spese con quantità e causa. Applicazione: flussi di
  tutte le risorse e impiego dei materiali per attività, oltre alle scorte.
- [GameAnalytics — Progression events](https://docs.gameanalytics.com/events-metrics-and-filtering/event-types/progression-events/)
  e [Unity — Funnels](https://docs.unity.com/en-us/analytics/funnels/funnels):
  registrare inizio ed esito delle tappe, percentuali e tempi di avanzamento.
  Applicazione: tutorial, scoperte ed ere, con gestione delle prove interrotte.
- [GameAnalytics — Design events](https://docs.gameanalytics.com/events-metrics-and-filtering/event-types/design-events/):
  usare eventi specifici del gioco e nomi stabili, tenendo valori dinamici nei
  parametri. Applicazione: scelte, disponibilità delle opzioni e uso delle funzioni.
- [Drachen et al. — Game Analytics: The Basics, sezioni 2.1.7 e 2.3](https://cmps-people.ok.ubc.ca/bowenhui/game/readings/ch2-game-metrics.pdf):
  distinguere raccolta per evento, periodica e attivata per diagnosi, scegliendo
  il dettaglio in funzione dell'utilità e del costo. Applicazione: eventi esatti,
  riepiloghi periodici e tracce dettagliate opzionali.
- [Unity — Create a custom event](https://docs.unity.com/en-us/analytics/events/custom-event):
  schemi e tipi coerenti riducono gli errori di registrazione. Applicazione:
  catalogo versionato, campi validati e controlli di qualità del rapporto.
- [UCSC — GUR Testing Methods](https://gur.ucsc.edu/testing-methods) e
  [Games User Research — Analysing a study](https://gamesuserresearch.com/analysing-a-games-user-research-study/):
  osservazioni e spiegazioni dei giocatori aiutano a interpretare comportamento
  ed esperienza rispetto all'intento del designer. Applicazione: note di playtest
  collegate alla cronologia, senza dedurre divertimento o intenzioni dai soli numeri.

### Domande generali e piano di misura

Per ogni funzionalità definire prima dell'implementazione: domanda di design,
metrica primaria, eventi e stati necessari, popolazione osservabile, denominatore,
periodo di analisi e cambiamento che i risultati potrebbero motivare. Un parametro
non deve essere raccolto soltanto perché disponibile.

| Domanda | Misure principali | Possibili interventi da valutare |
| --- | --- | --- |
| Il tutorial insegna e permette di agire? | Passi iniziati/completati/saltati, tempo per passo, tentativi rifiutati per causa, tempo tra istruzione e azione valida | Testo, sequenza, controlli, risorse iniziali |
| La progressione ha il ritmo desiderato? | Tempo di accesso e completamento dei traguardi, attese per prerequisiti, prima adozione dopo lo sblocco | Requisiti, tempi, ordine e benefici degli sblocchi |
| L'economia sostiene scelte e crescita? | Entrate/uscite per causa, variazione delle riserve, costo in materiali e lavoro, capacità satura o inutilizzata | Rese, costi, consumi, trasporto e stoccaggio |
| Ci sono alternative utili o una scelta ricorrente molto più efficace? | Scelte rispetto alle opportunità effettive, ordine di acquisto/ricerca, inversioni e risultati successivi a parità di contesto | Benefici, prerequisiti e compromessi tra opzioni |
| Quanto è impegnativo recuperare da una crisi? | Frequenza, durata, gravità, tempo al recupero, interventi del giocatore e risorse impiegate | Margini di sicurezza, conseguenze e strumenti di recupero |
| Quanto lavoro decisionale richiede il governo? | Ordini significativi per minuto reale attivo, riassegnazioni, pause, velocità scelta, tempo senza nuove decisioni o traguardi | Automazione, politiche, chiarezza e ritmo |
| Mappa e crescita cambiano la difficoltà? | Risultati per seed, bioma, distanze, densità di risorse, popolazione ed era | Generazione, accessibilità e capacità di espansione |
| Un problema tecnico altera la prova? | Errori, percorsi falliti, tempi di frame e costo della simulazione/registrazione | Correzione del codice prima della taratura numerica |

Queste misure individuano segnali da approfondire. Molte pause non dimostrano
frustrazione, nessun ordine non dimostra noia e una scelta frequente non dimostra
da sola superiorità. Confermare le interpretazioni osservando le prove e chiedendo
al giocatore cosa ha capito, perché ha scelto e dove ha percepito attesa o difficoltà.
Per i sistemi futuri aggiungere le relative domande alla stessa struttura.

Oggi il pannello lavori e F3 mostrano fabbisogno, consegne e consumo alimentare
recenti, autonomia, razioni in attesa, assegnazioni e stato dei lavoratori.
La finestra alimentare è di 120 secondi e include i rifornimenti debug. Mancano
uno storico esportabile, la separazione completa delle origini e una contabilità
del tempo di lavoro. Mancano inoltre eventi strutturati su decisioni, opportunità,
tutorial e fine della prova e strumenti per confrontare più partite.

### Dati da raccogliere

| Ambito | Statistiche | Decisioni supportate |
| --- | --- | --- |
| Contesto della prova | Identificativo sessione, versione del gioco e dello schema dati, seed, posizione del villaggio, configurazione effettiva di costi, capacità, tempi, rese e consumi | Ripetere una prova e attribuire differenze ai parametri realmente usati |
| Sessione e osservazione | Identificativi separati di partita e sessione, scenario/obiettivo della prova, esperienza del tester dichiarata facoltativamente, inizio/fine e motivo noto della chiusura | Distinguere prove complete, riprese, test automatici e interruzioni |
| Tutorial e accesso ai contenuti | Passi iniziati, completati o saltati, opzioni sbloccate, prima presentazione e primo utilizzo | Comprensibilità, accessibilità e ritardo di adozione |
| Decisioni del sovrano | Opzioni realmente disponibili, ordini accettati/rifiutati e cause, priorità, assegnazioni, politiche e cambiamenti | Alternative utili, costo delle decisioni e frequenza degli interventi |
| Popolazione e lavoro | Abitanti, letti, arrivi, assegnati per mestiere, non assegnati, variazioni delle assegnazioni e tempo trascorso con ciascuna distribuzione | Soglia d'era, velocità degli arrivi e quota di lavoro disponibile |
| Risorse | Scorta iniziale e corrente, capacità, quantità raccolte, consegnate, consumate, scartate, in carico e in attesa; provenienza e motivo di ogni variazione | Rese, capacità di carico, costi e dimensioni dei depositi |
| Alimentazione | Domanda teorica, consumo pagato, consegne per fonte, saldo rispetto alla domanda, autonomia, nuove razioni mancate, debito corrente e tempo in carenza | Consumo individuale, resa alimentare e margine di sicurezza |
| Attività dei lavoratori | Tempo di raccolta/lavoro, viaggio verso la risorsa, ritorno con carico, consegna, ricerca di un incarico e attesa, distinti per mestiere e causa | Durata del lavoro, velocità di movimento e disponibilità di risorse |
| Risorse e percorsi | Tentativi di ricerca senza sorgenti idonee disponibili, viaggi completati, durata e distanza effettiva dei tragitti, fallimenti di percorso e abbandoni per timeout | Distribuzione delle risorse, raggiungibilità e trasporto |
| Case e crescita | Tempi di pianificazione, sgombero e costruzione; attese per materiali, costruttori o lotti; durata dei blocchi degli arrivi per causa | Costi delle case, ritmo di espansione e limiti alla crescita |
| Ricerca ed ere | Istante di ogni scoperta e requisito soddisfatto, avvio/pausa/ripresa dei progetti, lavoro dei ricercatori, costo e istante del passaggio d'era | Soglie di scoperta, accessibilità della seconda era e durata delle ricerche |
| Agricoltura, quando presente | Area coltivata, contadini assegnati, tempi di ogni fase, raccolto prodotto e consegnato, eccedenze ferme e intervallo senza consegne | Resa dei campi, manodopera, durata dei cicli e capacità del granaio |
| Crisi ed esiti | Inizio/fine della carenza o altro blocco, gravità, recupero, costi e interventi correlati | Difficoltà, recuperabilità e accumulo degli svantaggi |
| Ritmo e interfaccia | Durata reale attiva e simulata, pause, cambi velocità, apertura delle viste principali e primo uso dei comandi | Attesa percepita, carico di gestione e funzioni poco scoperte |
| Qualità tecnica e osservazioni | Errori, tempi di frame aggregati, costo della raccolta dati, note del tester collegate a tempo e contesto | Separare prestazioni, problemi di interfaccia e problemi di bilanciamento |

Le metriche di sistemi futuri restano **non disponibili** fino alla loro
implementazione; non mostrare zero come se fossero stati misurati.

### Come raccogliere: eventi, stati e tracce opzionali

Gli eventi provengono dal sistema che conferma l'azione o cambia lo stato, non
dal disegno dell'interfaccia. Un clic è un tentativo; una spesa riuscita è una
transazione; il completamento di un edificio è un esito. Collegarli senza
contare come esecuzione un comando rifiutato o ripetuto dalla GUI.

Ogni evento contiene `event_id` univoco, `event_name` stabile, `schema_version`,
`run_id`, `session_id`, sequenza crescente, tempo simulato e reale trascorso,
versione/configurazione, villaggio, era quando presente, attore (giocatore,
simulazione, debug, test automatico), esito e parametri tipizzati pertinenti.
Usare identificativi di gioco e sessione locali; non servono nomi o dati di contatto.
Seed, coordinate e identificativi delle entità sono parametri, non nuovi nomi evento.

Catalogo iniziale proposto, con nomi indicativi da fissare nello schema:

| Evento | Momento di emissione | Parametri specifici minimi |
| --- | --- | --- |
| `session_started` / `session_ended` | Inizio/fine osservata della prova | Scenario, origine normale/debug/automatica, copertura e motivo noto della fine |
| `village_founded` | Fondazione confermata, senza contare l'anteprima | Posizione, seed, scorte e popolazione iniziali, fondazione normale/debug |
| `tutorial_step_changed` | Passo iniziato, completato o saltato | Passo, tentativo, stato, causa |
| `option_availability_changed` | Un'opzione diventa utilizzabile o smette di esserlo | Opzione, requisiti, disponibilità, causa; stato iniziale incluso |
| `option_presented` | Una scelta viene presentata al giocatore | Identificativo dell'occasione, alternative visibili e utilizzabili |
| `player_decision` | Un ordine è accettato o rifiutato dal sistema | Tipo, opzione, occasione quando presente, prima/dopo, causa del rifiuto |
| `resource_flow` | Una transazione modifica una riserva o un carico | Risorsa, quantità, origine/destinazione, causa, saldo prima/dopo, transazione correlata |
| `progression_changed` | Un obiettivo, progetto o era cambia stato | Tipo, identificativo, tentativo, inizio/completamento/pausa/ripresa/fallimento se previsto |
| `construction_changed` | Un edificio cambia fase | Tipo edificio, fase, costo, identificativo del cantiere |
| `crisis_changed` | Inizio, variazione significativa o fine della crisi | Tipo, gravità, causa, identificativo dell'episodio |
| `population_changed` | Variazione effettiva della popolazione | Prima/dopo, causa e provenienza normale/debug |
| `simulation_control_changed` | Cambio pausa o velocità | Valori prima/dopo, comando del giocatore o sistema |
| `technical_issue` / `playtest_note` | Errore o annotazione esplicita | Codice/severità oppure categoria e nota del tester |

L'assenza di una fine osservata indica sessione incompleta, non sconfitta,
abbandono per noia o completamento. Il gioco attuale non ha un esito di vittoria
o mortalità da inventare per la telemetria. Il saltare il tutorial è un esito
distinto; il soddisfare un obiettivo prima della sua presentazione resta valido.

Gli stati periodici riepilogano riserve, popolazione, assegnazioni, opportunità
attive e somme dei tempi; le transizioni brevi vengono conservate attraverso
eventi e integrali. Tracce per singolo lavoratore e posizioni dettagliate sono
opzionali, attivate per intervalli diagnostici. Il rapporto generale conserva
tempi e distanze aggregati senza registrare ogni posizione a ogni frame.

### Regole di misura

- Produzione, consumo e lavoro usano secondi e minuti di **simulazione**, dalla fondazione.
  In pausa non maturano lavoro, consumi o campioni temporali duplicati. La
  velocità selezionata resta registrata come contesto, separata dai tassi.
- Sessione, interazioni e ritmo percepito conservano anche il tempo **reale**:
  durata totale, in pausa, fuori fuoco e attiva. Per gli ordini al minuto reale
  attivo dichiarare il denominatore (app in primo piano e fuori pausa),
  registrando a parte le decisioni prese in pausa. Non confondere accelerazione
  della simulazione con una sessione più lunga o un comportamento più rapido.
- Registrare le variazioni di risorse e i traguardi quando accadono. Per lo
  storico usare riepiloghi ogni **10 secondi simulati**, valore iniziale
  configurabile, con un ultimo intervallo parziale al momento dell'esportazione.
  I riepiloghi conservano totali, integrali temporali, minimi e massimi, così
  una carenza breve non scompare tra due campioni. Evitare log per ogni frame.
- Mostrare periodo recente di 120 secondi, totale di sessione e intervallo
  selezionato. Indicare durata osservata e numerosità di viaggi/cicli: una
  finestra breve o un ciclo agricolo incompleto non è una stima stabile.
- La produttività osservata è **quantità consegnata / minuti-lavoratore
  assegnati al mestiere nell'intervallo**. I minuti-lavoratore sono la somma
  del tempo assegnato a ciascun abitante, comprese attese e viaggi; non dividere
  per il numero di lavoratori presente al momento dell'esportazione.
- Il tasso di adozione di una funzione usa come base le partite in cui era
  utilizzabile e il tempo di esposizione disponibile. Per una scelta tra
  alternative contare le occasioni effettivamente presentate e le opzioni
  utilizzabili in ciascuna: una ricerca bloccata non è un'opzione ignorata.
- I passaggi di progressione riportano inizi, completamenti, salti, fallimenti
  previsti e casi ancora aperti. Il tempo al completamento tra soli successi
  va accompagnato dai casi non conclusi e dalla loro durata di osservazione,
  senza trasformarli in completamenti a tempo zero o fallimenti.
- Conservare anche il tempo di lavoro attivo e il mestiere effettivo del carico.
  Una consegna dopo una riassegnazione resta attribuita al lavoro che l'ha
  generata. Carichi già presenti all'inizio o ancora in viaggio alla fine
  dell'intervallo vanno segnalati; produttività senza denominatore è **N/D**.
- La domanda alimentare integra abitanti e consumo configurato nel tempo.
  Distinguere **consegne meno domanda teorica** da **consegne meno consumo
  pagato**: durante la fame un consumo basso non indica equilibrio alimentare.
  Le razioni mancate sono eventi; le razioni in attesa sono uno stato e non
  vanno sommate di nuovo a ogni campione.
- Separare raccolta naturale, agricoltura futura, recupero da sgombero,
  scorte iniziali, forniture debug e scarti. Una raccolta entra nella produzione
  quando il prelievo riesce; una consegna conta solo la quantità accettata.
  Verificare per ogni risorsa: scorta finale = iniziale + entrate - uscite.
- Le risorse piazzate con debug mantengono questa provenienza anche se raccolte
  normalmente. Registrare anche abitanti e case debug e le relative modifiche
  di capacità. Marcare i periodi assistiti e conservare la cronologia: sottrarre
  soltanto il cibo regalato non elimina i suoi effetti su crescita e lavoro.
- Per ogni lavoratore il tempo viene attribuito a una sola attività alla volta.
  Separare mestiere assegnato e attività effettiva: lo stato generale del
  controller non descrive da solo il lavoro dei raccoglitori di cibo e pietra.
- Le attese distinguono almeno deposito pieno, nessuna sorgente idonea
  disponibile, percorso fallito, materiali mancanti, nessun cantiere, nessuna
  assegnazione e causa non determinata. Un tentativo di ricerca fallito non
  dimostra che tutte le risorse della mappa siano esaurite.
- Conteggiare separatamente tentativi di percorso falliti e tempo perso; non
  aggiungere un fallimento a ogni frame dello stesso tentativo. Per blocchi
  sovrapposti degli arrivi registrare tutte le condizioni ma una sola causa
  principale con precedenza esplicita, senza duplicare la durata totale.
- Le consegne osservate non stimano la produzione massima se il deposito è
  pieno. Affiancare sempre la quota di tempo bloccata dalla capienza; non
  estrapolare automaticamente quanti abitanti potrebbe sostenere il mestiere.

### Rapporto, archivio automatico ed esportazione

Prevedere un pannello **Bilanciamento** negli strumenti di sviluppo. L'indice
generale comprende economia, progressione/tutorial, scelte/adozione, crisi/recupero,
ritmo e qualità tecnica; lavoro e logistica approfondiscono l'economia.
Ogni indicatore mostra definizione, unità, periodo, numerosità, copertura e filtri.
Il rapporto permette di scendere dal riepilogo alla cronologia degli eventi.

Mostrare serie temporali per risorse e popolazione, flussi per origine/impiego,
distribuzioni dei tempi e passaggi del tutorial/progressione. In una raccolta
di prove aggiungere mediana, percentili 10/90 e intervallo minimo/massimo con
numero di partite e tester; le percentuali riportano numeratore e denominatore.
Una sola prova consente una diagnosi locale, non una conclusione sulla popolazione
dei giocatori. Valori obiettivo e intervalli desiderati devono essere dichiarati
dal designer per scenario/era: finché non definiti, nessuna etichetta automatica
"bilanciato" o "sbilanciato".

Il salvataggio locale è **automatico**, dall'inizio della sessione giocabile:
non occorre aprire il pannello, premere Esporta o ricordarsi di salvare prima
di uscire. L'archivio comprende un riepilogo leggibile in italiano, serie temporali
e riepiloghi CSV ed eventi JSONL con configurazione e dizionario delle metriche.
Deve essere possibile analizzare più sessioni archiviate
insieme filtrando versione, scenario, seed, esperienza del tester, era,
popolazione e presenza di assistenza debug. Futuri dati di ritorno tra sessioni
richiedono un identificativo del tester facoltativo e stabile; non sono
deducibili dal solo seed o da identificativi diversi a ogni avvio.
Non richiedere un servizio esterno o il salvataggio persistente del mondo.
La registrazione inizia quando
la sessione giocabile è pronta, prima della fondazione, anche se il pannello non
viene aperto. Conservare tempo dalla sessione e tempo dalla fondazione, quando
avvenuta, per osservare anche l'avvio del tutorial. Un futuro caricamento deve dichiarare la copertura
effettiva dello storico e non fingere di aver misurato la parte precedente.

#### Posizione e organizzazione dei file

In Unity Editor usare **`BalanceReports/` nella radice del repository**, accanto
a `Game/` e al README, fuori da Assets e dalle cartelle temporanee di Unity.
Per questo checkout il percorso previsto è
`D:\.t3\projects\echi-delle-divinita\BalanceReports\`; non codificarlo nel gioco.
Nella build usare `BalanceReports/` sotto la cartella dati persistenti
dell'applicazione, senza presumere che la cartella di installazione sia scrivibile.
Consentire una destinazione alternativa negli strumenti di sviluppo. Se la
destinazione dell'Editor non è scrivibile, tentare quella persistente e indicare
chiaramente il percorso effettivamente usato. Non salvare i rapporti in Temp o Library.

Ogni sessione ha una cartella autonoma con data/ora UTC e identificativo univoco,
per esempio `2026-12-11T153000Z_<session_id>/`. Data/ora rende ordinabile l'archivio,
l'identificativo evita collisioni; `run_id` collega eventuali sessioni della stessa
partita senza sovrascriverle. La cartella contiene:

| File | Destinatario e contenuto |
| --- | --- |
| `summary.txt` | Prima lettura: scenario, versione, seed, durata reale/simulata, esiti, indicatori principali, assistenza debug e qualità/copertura dei dati |
| `metrics.csv` | Indicatori aggregati con unità e denominatori, per confronto in un foglio di calcolo o script |
| `timeseries.csv` | Storico periodico per analizzare l'andamento della sessione |
| `events.jsonl` | Eventi con contesto per approfondire e ricalcolare le metriche |
| `manifest.json` | Identificativi, schema, configurazione effettiva, file presenti, stato della sessione e ultimo salvataggio riuscito |
| `metric_dictionary.json` | Definizioni, unità e regole delle metriche della versione registrata |

Nella radice dell'archivio mantenere **`index.csv`**, una riga per sessione, con
data, versione/configurazione, scenario, seed, durata, stato, presenza di debug,
qualità e percorso relativo al riepilogo. È il punto di ingresso per chi revisiona
molte prove. Deve poter essere ricostruito dai manifest: la sua eventuale corruzione
non deve rendere illeggibili le singole sessioni. I percorsi interni sono relativi,
così l'intera cartella può essere spostata o condivisa conservando i collegamenti.

Il pannello Bilanciamento offre **Apri archivio**, **Apri ultima sessione** e
**Salva ora**, mostra destinazione effettiva, ultimo salvataggio riuscito e stato
di registrazione. Salva ora è un aggiornamento aggiuntivo, non un requisito per
conservare i dati. Un comando **Prepara pacchetto** crea, su richiesta, uno ZIP
autonomo della sessione selezionata con riepilogo, dati e definizioni, pronto per
essere passato a chi si occupa del bilanciamento; nessun invio è automatico.

#### Durata dei dati e affidabilità

Scrivere progressivamente e aggiornare riepilogo, manifest e indice almeno ogni
**10 secondi reali**, valore iniziale configurabile indipendente dalla velocità
di simulazione, e finalizzare alla chiusura normale o all'uscita dal Play mode.
Questo intervallo riguarda la persistenza: i riepiloghi statistici restano ogni
10 secondi simulati. La pausa non crea campioni simulati duplicati, ma non deve
impedire il salvataggio dei dati già raccolti o delle decisioni prese in pausa.

Aggiornare i file sostituiti tramite file temporaneo e sostituzione atomica dove
supportata; l'append degli eventi conserva record completi. Alla revisione di una
sessione non finalizzata, segnalare la copertura fino all'ultimo salvataggio valido
e recuperare i record leggibili: un crash non va presentato come chiusura regolare
né come prova completa. Non promettere il recupero dei dati ancora in memoria.

Nessuna cancellazione automatica nella prima versione. Mostrare lo spazio occupato
e permettere una pulizia esplicita delle sessioni selezionate. Gli archivi generati
sono esclusi da Git tramite `/BalanceReports/`; la consegna al revisore avviene
tramite cartella o pacchetto, non mediante commit dei log. I rapporti sopravvivono
alla chiusura del gioco e alle pulizie delle cache di Unity, indipendentemente
dall'assenza di un salvataggio persistente del villaggio.

Prima versione: contesto e sessioni, tutorial, decisioni/adozione dei controlli
esistenti, progressione disponibile, economia di tutte le risorse, popolazione,
attività/attese, crisi alimentari, percorsi, ritmo e qualità della registrazione.
Aggiungere case di pietra, ere, politiche, ricerca speciale e campi insieme ai
rispettivi sistemi. Conservare aggregati a memoria limitata e scrivere lo storico
progressivamente su file; una prova lunga non deve accumulare eventi per frame
o liste senza limite. Misurare il costo della registrazione a diversi carichi
di popolazione e alla velocità massima disponibile. Usare scritture a blocchi,
flush a intervalli e alla chiusura normale, recuperando il prefisso valido dei
file interrotti. Esporre campi mancanti, eventi scartati o duplicati, errori di
schema e buchi temporali; un errore del registratore non deve fermare il gameplay.
La prima implementazione usa file locali e non richiede SDK o servizi di analytics esterni.

### Come usare i dati

Ogni iterazione segue una domanda e un'ipotesi verificabile, stabilisce il criterio
atteso prima della prova e registra parametro modificato e versione. Per esempio:
ridurre un prerequisito dovrebbe anticipare l'accesso a una scoperta senza togliere
occasioni di apprendimento; aumentare un rendimento dovrebbe liberare lavoro senza
rendere superflue le alternative. Controllare anche effetti sugli altri sistemi.

Per regressioni e taratura della simulazione, confrontare scenari controllati con
stesso seed e piano di ordini. Per le scelte e l'esperienza, aggiungere playtest
liberi con persone, più mappe e diversi livelli di familiarità. I test automatici
misurano la simulazione, non comprensione o divertimento. Raccogliere una breve
valutazione finale su chiarezza, ritmo, difficoltà e motivi delle scelte, collegata
alla sessione e senza convertire opinioni in misure oggettive.

Confrontare versioni per gruppi comparabili, mostrando distribuzioni e numerosità.
Una scelta frequente associata a buoni risultati può dipendere dall'esperienza o
dalla mappa; non dimostra un effetto causale. Se si dispone di abbastanza tester
indipendenti, valutare varianti assegnate casualmente, dichiarando metrica primaria,
durata e criterio di confronto in anticipo. Con pochi playtest indicare tendenze
e limiti, senza percentuali di certezza o soglie statistiche inventate. Partite
ripetute dello stesso tester non sono giocatori indipendenti.

Collegare ogni raccomandazione a periodo, eventi, gruppi osservati e note pertinenti;
distinguere osservazione, ipotesi e modifica da provare. Le metriche di ritorno
dei giocatori possono servire a futuri playtest prolungati; monetizzazione e KPI
commerciali non sono obiettivi introdotti nel gameplay di questo prototipo.

Criteri di verifica della futura implementazione:

- Stesso scenario controllato a velocità diverse: unità temporali, contabilità
  e normalizzazione coerenti; pausa ed esportazione non modificano la simulazione.
- Assegnazioni cambiate durante la prova: denominatori temporali corretti,
  consegne attribuite correttamente e nessuna divisione per zero.
- Deposito pieno, deposito parziale, fame e recupero: nessuna produzione o
  consegna duplicata, scorte riconciliate e deficit distinto dal consumo pagato.
- Debug e sorgenti artificiali identificabili; sistemi non presenti indicati
  come non disponibili; streaming senza duplicazione di risorse o eventi.
- Traguardi e fallimenti registrati una volta, durate delle attività coerenti
  con il tempo osservato, ultimo intervallo parziale incluso nell'esportazione.
- Tutorial saltato o concluso in anticipo, funzione bloccata o mai presentata,
  partita interrotta: denominatori e stati corretti, senza falsi fallimenti.
- Riapertura dell'interfaccia o esportazione ripetuta non duplicano eventi;
  tipi non validi, buchi e file troncati sono segnalati come qualità insufficiente.
- Chiudere senza aprire il pannello, terminare il Play mode e avviare più sessioni:
  file presenti nell'archivio, riepiloghi aggiornati e nessuna sovrascrittura.
- Archivio copiato su un'altra macchina, indice ricostruito o pacchetto aperto:
  sessioni identificabili e dati revisionabili senza il checkout originale.
- Arresto anomalo, destinazione non scrivibile o scrittura interrotta: conservare
  i dati validi, segnalare errori e copertura senza bloccare la simulazione.
- Prove ripetute con contesti e versioni diversi: filtri, conteggi, percentili e
  confronto aggregato riproducibili; osservazioni dei tester separate dai risultati.

## Piano di sviluppo

### Strumenti preliminari di bilanciamento

Implementare schema comune, catalogo degli eventi, raccolta locale e rapporto
generale prima delle successive tarature. Validarli con scenari brevi su tutorial,
economia, decisioni e crisi, poi con partite complete a più dimensioni del villaggio.
Confrontare almeno una configurazione precedente e una modificata, controllando
che il rapporto supporti le domande di design e segnali i dati insufficienti.
Le fasi di gameplay seguenti restano da implementare; il rapporto non ne è uno
sblocco per il giocatore e non ha come scopo esclusivo la seconda era.

### 1. Primo ciclo di ricerca giocabile

Ambito: ciottoli, utensili, estrazione, sblocco della muratura e schermata ricerche essenziale.
Gli upgrade effettivi, le ere e l'edificio di ricerca arrivano nelle fasi successive.

- Distinzione delle sorgenti e provenienza fino alla consegna del carico completate.
- Contatori cumulativi di legno, ciottoli e pietra estratta e stato delle due ricerche base completati.
- Raccolta iniziale limitata ai ciottoli completata: le rocce sono escluse dalla
  scelta delle sorgenti anche quando sono più vicine. Lo sblocco degli utensili
  ora abilita anche le rocce, senza richiedere nuove assegnazioni dei lavoratori.
- Disponibilità iniziale raggiungibile di ciottoli adeguata al requisito completata.
- Schermata essenziale con requisiti, progressi, benefici e ragioni dei blocchi completata;
  il catalogo delle ricerche lontane e la rivelazione progressiva restano per la fase delle ere.
- Rendere configurabili i valori provvisori, senza presentarli come bilanciamento definitivo.

Criteri di verifica:

- Prima degli utensili un raccoglitore consegna ciottoli ma non estrae dalle rocce.
- Solo le consegne accettate avanzano i contatori; deposito pieno e tentativi ripetuti
  non duplicano il progresso.
- Gli utensili si sbloccano senza sottrarre materiali; da quel momento le rocce sono lavorabili.
- I ciottoli consegnati, anche dopo gli utensili, non avanzano la muratura.
- La pietra estratta consegnata avanza la muratura e ne sblocca il beneficio una volta sola.
- Consumare scorte o scaricare e ricaricare un chunk non azzera né duplica i progressi.
- Le quantità richieste sono raggiungibili con capacità dei depositi e risorse iniziali previste.

### 2. Upgrade delle abitazioni

Implementare capienza delle case di pietra, campagna con insieme iniziale di case,
riserva, sospensione e priorità. Verificare che i costi non siano impegnati due volte,
che la riserva sia rispettata e che le nuove case restino escluse dalla campagna.

### 3. Ere e ricerca specializzata

Implementare i quattro traguardi della prima era e il passaggio automatico,
l'edificio e i ricercatori, i costi iniziali e la sospensione dei singoli progetti.
Completare la rivelazione progressiva delle tecnologie sotto le nuvole.
Verificare soglia demografica, notifica unica, continuità del villaggio e assenza
di regressione d'era. Introdurre la politica di accoglienza con timer conservato.

### 4. Agricoltura e scorte

Implementare il progetto Agricoltura, l'assegnazione dei terreni e dei contadini,
il primo ciclo di coltivazione e il granaio. Verificare che fermare o riassegnare
un contadino non duplichi né perda lavoro o raccolto, che i campi non blocchino
strade e accessi e che il cibo eccedente possa essere consegnato successivamente.
Misurare l'intera transizione e la sostenibilità a 40 abitanti prima di aggiungere
altre colture o filiere. Regole alimentari in FOOD_DESIGN.md.

## Decisioni ancora aperte

- Quantità di legno e ciottoli per gli utensili; pietra estratta per la muratura.
- Taratura della distribuzione iniziale dei ciottoli e gestione di sorgenti rimosse.
- Costi, durata e aspetto degli upgrade; valore iniziale e limiti della riserva.
- Con priorità non eseguibile, attendere o consentire il lavoro di priorità inferiore.
- Inclusione dei cantieri base non ancora completati nell'insieme iniziale della campagna.
- Taratura della soglia iniziale di 10 abitanti e traguardi delle ere successive.
- Costo e modalità di costruzione dell'edificio di ricerca; velocità e limite dei ricercatori.
- Costi e tempi di Agricoltura, dimensioni dei campi, resa e durata del ciclo,
  numero di contadini per campo, costo e capacità del granaio.
- Salvataggio persistente di progressi, provenienza dei carichi e campagne.

Queste scelte non bloccano la documentazione. Prima dell'implementazione della
rispettiva fase vanno risolte oppure rese esplicitamente provvisorie e verificabili.
