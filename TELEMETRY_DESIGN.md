# Telemetria e rapporti di bilanciamento

Prima versione implementata per il prototipo. Il bootstrap avvia automaticamente
il registratore prima della fondazione. Sono presenti archivio locale, riepilogo,
CSV, eventi JSONL, manifest e indice, con salvataggio periodico e finalizzazione.
Sono registrati flussi accettati di risorse, assegnazioni, tutorial, scoperte,
cantieri, popolazione, velocit? e stati alimentari. I tempi di attivit? vengono
aggregati per mestiere. Le attivit? di ricerca e ritorno includono ancora attese
che richiedono una strumentazione pi? precisa.

La seconda era registra anche upgrade, passaggio d'era, costruzioni speciali,
ricerca agricola, sospensione degli arrivi, creazione e area dei campi, capienza
agricola, lavoratori per campo, fasi colturali e cibo consegnato dall'agricoltura.

Restano da implementare esposizione delle alternative, tentativi rifiutati,
provenienza delle sorgenti piazzate dal debug, distanze dei mestieri diversi
dai raccoglitori di cibo, analisi
aggregata tra partite, pacchetti ZIP e configurazione del percorso. Le risorse
aggiunte direttamente dal debug e gli interventi di posizionamento marcano la
sessione come assistita. Le sezioni seguenti definiscono anche questi sviluppi.

La raccolta alimentare registra inoltre cibo prelevato e rigenerato, tentativi
di ricerca e mancate prenotazioni, stock caricato e stock entro 32 unit? dalla
fondazione, distanza percorsa e fallimenti di viaggio verso le sorgenti. Il
manifest include seed effettivo, posizione di fondazione e parametri del mondo.
Lo storico aggiunge colonne mantenendo i nomi delle colonne precedenti. Gli
indicatori di disponibilit? descrivono sorgenti registrate, con aggiornamento
ogni 10 secondi simulati. Il movimento della camera influenza le sorgenti caricate.

Serve un rapporto di partita consultabile dagli strumenti
di sviluppo ed esportabile per valutare l'intero gameplay: economia, progressione,
ritmo, difficoltà, comprensibilità e scelte del sovrano. Deve supportare una singola
prova e il confronto tra più partite e versioni, senza dipendere da un problema
specifico, da una risorsa o da una soglia di popolazione. Non modifica da solo il gioco.

## Ricerca e criteri adottati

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

## Domande generali e piano di misura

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

## Dati da raccogliere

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

## Come raccogliere: eventi, stati e tracce opzionali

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

## Regole di misura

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

## Rapporto, archivio automatico ed esportazione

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

### Posizione e organizzazione dei file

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

### Durata dei dati e affidabilità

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

## Come usare i dati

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

Implementare schema comune, catalogo degli eventi, raccolta locale e rapporto
generale prima delle successive tarature. Validarli con scenari brevi su tutorial,
economia, decisioni e crisi, poi con partite complete a più dimensioni del villaggio.
Confrontare almeno una configurazione precedente e una modificata, controllando
che il rapporto supporti le domande di design e segnali i dati insufficienti.
Le fasi di gameplay seguenti restano da implementare; il rapporto non ne è uno
sblocco per il giocatore e non ha come scopo esclusivo la seconda era.
