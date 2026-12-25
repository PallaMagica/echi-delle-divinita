# Alimentazione e fame del villaggio

Questo documento distingue il sistema implementato, il design della seconda era
da implementare e le estensioni rimandate. Il design futuro non descrive meccaniche
già attive né lavori con una scadenza fissata. La direzione resta quella di [README.md](README.md): il giocatore
governa una comunità umana attraverso lavori, priorità e decisioni.

## Sistema attuale

- In regime ordinario ogni abitante richiede una razione ogni 60 secondi. Un contatore
  condiviso accumula le frazioni e preleva razioni intere progressivamente.
- Un deposito vuoto è una scorta bassa; diventa carenza solo quando una razione
  dovuta non può essere pagata. Le scorte non devono uguagliare la popolazione.
- Le consegne pagano prima le razioni in attesa. Il debito è limitato a una
  razione per abitante; ulteriori pasti mancati restano nelle statistiche, senza
  produrre un arretrato impossibile da recuperare. Non si identificano ancora
  singoli cittadini affamati.
- Gli stati sono **Regolare**, **Scorte basse** e **Carenza alimentare**. La soglia
  iniziale per l'avviso di scorte basse è un'autonomia inferiore a 30 secondi,
  calcolata dopo le razioni in attesa e senza ipotizzare nuovi rifornimenti.
- Gli arrivi richiedono un alloggio libero e di base impiegano 60 secondi.
  Dalla seconda era il clima sociale può portare il tempo a 50 o 80 secondi. Una
  carenza mette in pausa il conteggio conservando il progresso. Riprende dopo
  aver pagato le razioni in attesa e mantenuto il rifornimento regolare per
  15 secondi di simulazione. Al momento dell'arrivo deve esserci una razione
  disponibile. Se il sovrano accoglie la richiesta delle famiglie e tiene attiva
  la riserva, servono invece 30 secondi di consumo della popolazione attuale,
  arrotondati per eccesso e limitati alla capienza. Il conteggio completato
  resta valido mentre si attende il rifornimento.
- Il deposito iniziale conserva 40 cibi; il granaio aggiunge 120 posti. Un flusso sufficiente
  consente di nutrire più di 40 persone: la capienza non è un limite demografico.
- L'interfaccia espone fabbisogno/minuto, consegne e consumo effettivi recenti,
  autonomia, razioni in attesa e motivo dell'attesa dei nuovi arrivi.
- Le statistiche usano una finestra di massimo 120 secondi di simulazione,
  con memoria fissa. Il consumo non richiede un aggiornamento per ogni abitante
  a ogni frame. Le velocità ×1, ×2, ×3 e ×15 cambiano solo il tempo simulato.
- Le consegne registrano solo cibo accettato nel deposito, comprese le forniture
  debug; le risorse iniziali non contano come produzione. Il deposito pieno
  sospende la raccolta: le consegne osservate non stimano la capacità produttiva
  massima e non costituiscono un requisito numerico rigido per gli arrivi.
- Nel prototipo la carenza produce avvisi e sospensione degli arrivi. Non
  causa mortalità, abbandono del villaggio o rallentamenti del lavoro.

La scena IslandBiomeDemo seleziona ora un seed casuale a ogni avvio del Play mode.
InfiniteBiomeWorld permette di disattivare Randomize Seed On Play e riprodurre
un seed preciso. Seed, posizione di fondazione e configurazione del mondo sono
registrati nel manifest. Il bilanciamento va confrontato su pi? seed e posizioni,
considerando anche l'esplorazione che carica nuove sorgenti.

Quantit? dei cespugli e dei funghi, intervallo di rigenerazione e durata del
prelievo sono configurabili sul mondo prima del Play mode, con valori iniziali
4, 2, 60 secondi e 0,8 secondi. Ogni sorgente conserva capacit? e intervallo
scelti alla creazione, anche durante lo streaming. La telemetria distingue cibo
prelevato e ricresciuto e registra disponibilit? caricata, tentativi di ricerca,
distanze effettive percorse dai raccoglitori e viaggi falliti verso le fonti.
Disponibilit? entro 32 unit? dalla fondazione ? una misura spaziale, da affiancare
alla raggiungibilit? effettiva. Questi parametri preparano la taratura della
transizione agricola.

I valori 60/15/30/120 secondi sono una taratura iniziale. Consumo individuale,
recupero e soglia di scorte basse sono configurabili su `VillagePopulation`.

Il futuro [rapporto di bilanciamento](TELEMETRY_DESIGN.md)
è uno strumento generale per economia, progressione, scelte, ritmo e difficoltà.
La parte alimentare estenderà questi indicatori con storico esportabile,
minuti-lavoratore, tempi di viaggio e attesa, crisi/recupero e separazione delle
forniture debug. È design da implementare: i tassi alimentari attuali includono
ancora il cibo consegnato tramite debug.

## Agricoltura e scorte nella seconda era

Primo ciclo implementato, collegato alla [progressione delle ere](RESEARCH_DESIGN.md#ere).
L'agricoltura deve sostenere più abitanti per lavoratore alimentare, permettendo
alla comunità di destinare lavoro anche a ricerca e costruzione. Il caso riportato
di circa 37 raccoglitori per 40 abitanti richiede anche una verifica della raccolta
attuale: distanze, disponibilità delle sorgenti e tempi di trasporto.

- Dopo il progetto Agricoltura, il sovrano destina un'area adatta a campo e assegna
  contadini; gli abitanti preparano, seminano e raccolgono autonomamente.
- Il primo ciclo usa il grano, senza semi acquistabili. Dal primo raccolto
  si possono costruire mulino, forno e pollaio. Consumo,
  arretrati e regole della fame restano quelli del villaggio.
- La crescita delle colture usa il tempo di simulazione; preparazione, semina,
  raccolta e trasporto richiedono lavoro effettivo. Senza contadini le attività
  di lavoro attendono, conservando i progressi; la crescita già avviata continua.
  Pause, riassegnazioni e streaming non devono ricreare prodotti o azzerare il ciclo.
- Il primo raccolto non è immediato. Prima di assegnare i raccoglitori ai campi,
  il giocatore deve poter leggere lavoro richiesto, tempo al raccolto e scorte
  disponibili. La raccolta spontanea rimane accessibile dopo il cambio d'era.
- Il **granaio**, costruibile dalla seconda era senza ricerca agricola, aumenta
  la capacità del deposito condiviso. Non concede cibo e non richiede personale
  permanente in questa prima versione. Costi e capacità restano da bilanciare.
- Un deposito pieno non distrugge il raccolto: il prodotto non ancora consegnato
  resta nel campo o nel carico, senza contare nelle scorte consumabili. Il ciclo
  successivo della porzione interessata attende che il prodotto sia stato rimosso;
  le consegne successive devono registrare una sola volta il cibo accettato.
- Il pannello distingue cibo disponibile e raccolto in attesa di consegna,
  mostrando anche carenza di contadini, accessi bloccati e deposito pieno.

La capacità necessaria va dimensionata sul consumo durante l'intervallo senza
consegne, aggiungendo un margine per ritardi e crescita. Con i valori attuali,
40 abitanti consumano 40 razioni al minuto di simulazione. Il deposito iniziale
pieno copre un minuto con alimenti pronti o mezzo minuto con solo grano. Il valore del granaio deve quindi essere
scelto insieme a resa e durata dei cicli, non come aumento arbitrario della capienza.

Il bilanciamento misura cibo consegnato per lavoratore e per minuto sull'intero
ciclo, inclusi preparazione e trasporto, con terreno e distanze confrontabili.
La prova dalla fondazione deve consentire l'avvio con un solo ricercatore senza
bloccare i rifornimenti; quella a 40 abitanti deve lasciare una quota sostanziale
di lavoratori libera per altri mestieri. Il rapporto preciso resta da tarare.
### Deterioramento e conservazione

Le scadenze decorrono dal deposito e sono indipendenti per ogni consegna.
I pasti e le lavorazioni prelevano le unità più vecchie di ciascun tipo.
Il granaio completato dimezza la velocità di invecchiamento senza azzerare
il tempo passato in deposito. In pausa o fuori partita il tempo si ferma.
I salvataggi conservano la durata residua di ogni unità e le perdite totali.
Per le durate vedi [Conservazione delle scorte](README.md#conservazione-delle-scorte).

La scadenza libera posti prima dei pasti. Il flusso di magazzino usa la
causale `spoilage` e la serie temporale registra le unità fisiche perse in
`spoiled_units`. Produzione netta e consumo dei pasti restano separati dalle
perdite. L'autonomia stima la durata ai consumi attuali senza nuove consegne
o perdite future. Le provviste generiche non scadono.

### Varietà e politiche alimentari

Dalla seconda era la fiducia effettiva è la fiducia di base più il contributo
della tavola, limitata fra 0 e 100. Il contributo dipende dalla politica e
dai tipi realmente serviti nei 120 secondi precedenti, anche per saldare
arretrati. Si conserva l'ultimo pasto per ciascun tipo, senza cronologie
individuali. Le consegne e i prelievi per le lavorazioni non danno bonus.
Una carenza sostituisce il contributo con −20 fino al saldo degli arretrati.
Le modifiche nel tempo dovute a fame e riparo agiscono sulla fiducia di base.

La politica modifica del 25% il consumo futuro e lascia intatti gli arretrati.
Con l'intervallo base di 60 secondi, un abitante consuma una razione ogni
80 secondi in razionamento e ogni 48 in abbondanza. Il salvataggio conserva
politica, rotazione e tempo residuo di ciascun alimento.
Vedi [Politiche alimentari](README.md#politiche-alimentari) per i valori.

### Trasformazione del grano

Ogni unità occupa un posto. Bacche, funghi, pane, uova e provviste valgono
una razione intera. Il grano si usa per ultimo, due unità per pasto. I grani
spaiati restano disponibili. La farina non è commestibile. Le provviste
includono le scorte iniziali e il cibo senza origine dei vecchi salvataggi.
La produzione netta misura le consegne in razioni, meno il grano prelevato
da mulino e pollaio. Il consumo misura solo i pasti. Gli eventi di magazzino
contano pezzi fisici. Nella serie temporale food indica le razioni intere
e food_units lo spazio occupato.

Il trasportatore alterna i ritiri disponibili fra i tre edifici. Se manca
spazio al deposito, la consegna parziale lascia il resto al trasportatore.
Per costi, rese e tempi vedi [Dal grano alla tavola](README.md#dal-grano-alla-tavola).

### Campi disegnati e capienza

Il giocatore traccia un rettangolo sulla mappa. Il limite massimo è **15 tile**.
Non sono previste taglie fisse. La finestra aperta cliccando il campo mostra area,
fase, raccolto in attesa, posti e contadini assegnati. I lavoratori sono dedicati
a quel campo; i totali nel pannello lavori sono informativi.

Con A tile, il limite iniziale dei contadini è `ceil(A / 6)`, quindi da 1 a 3.
Il costo iniziale è `ceil(2 * A / 9)` legni. Il raccolto base è `4 * A` grani.
Le falci aggiungono `ceil(A / 3)` grani. Preparazione, semina e raccolta
richiedono rispettivamente `8 * A / 9`, `4 * A / 9` e `8 * A / 9` secondi-lavoratore.
La crescita richiede 90 secondi simulati di base. Dopo la prima consegna di
grano la velocità varia con la stagione e il meteo.
Ogni contadino trasporta al massimo 39 grani per viaggio. I tempi effettivi
dipendono dal percorso. I contadini condividono il lavoro sullo stesso campo.
La semina avvia la crescita e le fasi lavorate attendono quando manca personale.

Questi valori sono una prima taratura. Confrontare cibo consegnato per minuto-
lavoratore su cicli completi, contando anche attese e trasporto. Il confronto tra
aree deve mostrare superficie, contadini effettivi e posti massimi, per evitare
di attribuire all'area un effetto dovuto al maggior personale. I rapporti includono
superficie coltivata, posti agricoli, assegnazioni per campo, transizioni del
ciclo e consegne di origine agricola.

Il granaio è un edificio unico per il primo villaggio e aggiunge 120 posti
ai 40 iniziali. Costa 6 legni e 4 pietre, senza richiedere lavoratori permanenti.
L'udienza dei contadini offre una scelta tra altri 20 posti e
una resa maggiore dei campi come descritto nel [README](README.md).

### Annullamento e rimozione dei campi

Durante il tracciamento, il tasto destro o Esc annulla la selezione senza costi.
La finestra del campo piazzato consente la rimozione con conferma esplicita.
I contadini assegnati tornano disponibili e la riserva dell'area viene liberata.
Il raccolto ancora sul campo viene scartato e non è previsto un rimborso del
legno. I carichi già prelevati continuano a essere consegnati al deposito. La
rimozione registra il raccolto scartato nella telemetria. Il terreno liberato
non ripristina le fonti naturali che erano state cancellate dal piazzamento.

## Estensioni rimandate oltre il primo ciclo agricolo

### Pasti e pause visibili degli abitanti

In futuro gli abitanti potranno fare pause per mangiare, con orari sfalsati e
luoghi accessibili. Prima servono regole per la conclusione delle attività in
corso, prenotazione delle razioni e scelta del luogo. Una pausa non deve far
perdere carichi, raddoppiare il consumo o lasciare un lavoratore bloccato.
Le animazioni non devono precedere l'esistenza del comportamento reale.

Per ora la contabilità resta condivisa: nessun percorso aggiuntivo verso il
falò o le abitazioni e nessuna interruzione automatica del lavoro per mangiare.

### Mercati, distribuzione e depositi locali

Mercati e trasportatori potranno distribuire cibo a quartieri e abitazioni;
posizione e distanza dei depositi potranno diventare scelte di governo.
Serviranno regole per distinguere cibo prodotto, trasportato e raggiungibile,
senza dichiarare la comunità nutrita soltanto perché esistono scorte lontane.
Per ora i pasti usano il deposito condiviso già esistente.

### Consenso, richieste e crisi alimentari

Dalla seconda era le razioni in attesa possono generare la richiesta delle
famiglie di garantire una riserva prima dei nuovi arrivi. Ogni secondo di fame
aumenta il malcontento di 1 e riduce la fiducia di 0,2. A ripresa conclusa,
con tutti gli abitanti alloggiati, il malcontento cala di 0,5 al secondo e la
fiducia risale di 0,1 al secondo fino a 50. La fiducia superiore a 50 si conserva.

Mortalità, abbandono e riduzione della produttività richiedono una decisione
separata sul grado di sopravvivenza desiderato e sul tempo concesso al recupero.
In particolare, rallentare chi produce cibo può creare una spirale negativa:
non viene aggiunto come conseguenza automatica della fame.

Le politiche future sull'accoglienza restano descritte in
[RESEARCH_DESIGN.md](RESEARCH_DESIGN.md); non si aggiunge ora l'approvazione
manuale di ogni nuovo abitante.

## Riferimenti di design

- [Against the Storm: pause e consumo](https://wiki.hoodedhorse.com/Against_the_Storm/Breaks)
  e [fame](https://wiki.hoodedhorse.com/Against_the_Storm/Resolve#Hunger_Tolerance):
  distinguere scorte e pasti effettivamente mancati.
- [Foundation: bisogni](https://wiki.polymorph.games/foundation/Needs): conseguenze
  e recupero dei bisogni collegati alla vita della comunità.
- [Manor Lords: approvazione](https://wiki.hoodedhorse.com/Manor_Lords/Approval):
  riferimento per la relazione fra benessere e immigrazione.
- [Farthest Frontier: risorse e stoccaggio](https://www.farthestfrontier.com/guide/gameplay/resources/):
  distinguere capacità produttiva, logistica e riserve.

I riferimenti ispirano la proposta; numeri e regole del prototipo sono propri
di Echi delle Divinità e non riproducono integralmente i sistemi citati.

## Verifiche

**Echi → Check Population Rules** verifica distribuzione e frazioni dei consumi,
scorte basse senza falsa fame, debito limitato, priorità delle razioni in attesa,
recupero, progresso degli arrivi conservato, statistiche e crescita oltre 21
abitanti e oltre la capienza del deposito. Confronta inoltre consumi a ×1/×2/×3/×15.
Le prove del tutorial e dell'espansione usano i lavoratori e i rifornimenti reali.

### Prova alimentare a popolazione fissa

Su una copia del progetto Unity, eseguire un processo per ciascun valore di
`-balancePopulation` (20, 30 o 40). Esempio con il seed predefinito:

```text
Unity.exe -batchmode -nographics -projectPath <copia> -executeMethod DevelopmentPlayValidation.RunFoodBalance -balancePopulation 20 -balanceSeed 1234 -logFile <log>
```

Il parametro facoltativo `-grainLimit 80` limita le nuove consegne a 80
unità di grano in deposito dal momento in cui si aggiungono gli abitanti.
Senza parametro il grano non ha un limite individuale.

La prova sospende gli arrivi nella seconda era. Dopo il primo raccolto e la
costruzione del granaio e delle tre botteghe, aggiunge abitanti e posti letto
temporanei tramite debug. Non aggiunge cibo. Impiega due taglialegna, un
mugnaio, un fornaio, un allevatore e un trasportatore. Il 30% della popolazione
raccoglie alimenti spontanei e il 20% coltiva, con un contadino per campo.

Si possono variare gli incarichi con `-balanceGatherers` e `-balanceFields`,
lasciando almeno sei lavoratori per legna e botteghe. La misurazione inizia
all'assegnazione dell'ultimo campo e dura di norma due giorni di gioco
(720 secondi) in regime ordinario. `-balanceDays` accetta da 1 a 4 giorni.
La riga `FOOD_BALANCE` riporta
le razioni intere disponibili all'inizio, al minimo e alla fine, le consegne
e le perdite in unità fisiche, i secondi di fame e le razioni in attesa.
Per confrontare la produzione con il fabbisogno (`demand`), `netMeals`
sottrae dal grano consegnato quello destinato a mulino e pollaio
(`processedGrain`), divide la differenza per due e somma gli alimenti
spontanei, il pane e le uova consegnati. Le perdite (`spoiled`) sono separate.
Le scorte iniziali dipendono
dalla preparazione. La prova non misura la crescita naturale del villaggio.

### Serie storica precedente alla nuova resa

Prima serie sul seed 1234, una partita per dimensione:

| Abitanti | Razioni iniziali | Minimo | Razioni finali | Grano nel deposito alla fine |
|---:|---:|---:|---:|---:|
| 20 | 41 | 39 | 116 | 87/160 |
| 30 | 37 | 12 | 81 | 157/160 |
| 40 | 40 | 12 | 95 | 129/160 |

Nessuna razione in attesa e nessuna perdita per deterioramento nei tre
intervalli. A 40 abitanti il minimo copre appena 18 secondi di domanda.
Il deposito termina sempre pieno. Per verificare se conviene destinare meno
spazio al grano, ripetere a 40 abitanti con un campo in meno, confrontando
autonomia minima e consegne di pane e uova a parità di raccoglitori.

Con `-balancePopulation 40 -grainLimit 80` sullo stesso seed, mantenendo
otto campi e dodici raccoglitori, il grano è rimasto entro 80 unità nei
72 campioni. Da 40 razioni iniziali si è scesi a un minimo di 12 e si è
terminato con 90 razioni e 130 posti occupati su 160. Sono stati consegnati
125 pani e 24 uova, senza fame né deterioramento nei due giorni osservati.
Una singola partita per configurazione non basta per stabilire un limite ottimale.

### Taratura con stagioni e meteo

In **Scorte** il saldo appare dopo 30 secondi. Alla produzione netta media
degli ultimi 120 secondi al massimo si sottraggono le perdite medie per
deterioramento e il fabbisogno attuale. Un cambio di politica alimentare
aggiorna subito il fabbisogno. Un saldo negativo fra due consegne può essere
temporaneo. Se nessun campo è pronto o in mietitura, un avviso segnala
quando l'autonomia è inferiore al tempo stimato fino alla prima maturazione.
Servono poi tempo per la mietitura e spazio per la consegna.

Prova di stress con `RunSaveRegression` sul seme 1234. Dopo la prima consegna
la popolazione passa a 40 abitanti. Per 600 secondi lavorano 9 contadini
su 8 campi, senza raccoglitori né botteghe. La durata delle carenze somma
gli intervalli in stato `Shortage` registrati dagli eventi `crisis_changed`.

| Grani per campo 3 × 3 | Carico massimo | Razioni iniziali | Grani consegnati | Secondi di carenza | Razioni finali | Pasti in attesa alla fine |
|---:|---:|---:|---:|---:|---:|---:|
| 12 | 12 | 69 | 336 | 437,2 | 0 | 40 |
| 36 | 39 | 82 | 756 | 7,7 | 61 | 0 |

La nuova resa incide già sulle scorte iniziali. Restano due brevi carenze
prima delle consegne. Per coprire queste pause conviene affiancare ai
contadini alcuni raccoglitori e scaglionare le semine.

Prove con botteghe per un ciclo completo di quattro stagioni. Usare
`-balancePopulation 40 -balanceFields 8 -balanceDays 4 -balanceGatherers 6`
e specificare il seme con `-balanceSeed`. Con un contadino per campo e
politica ordinaria, il fabbisogno è di 960 razioni in 1.440 secondi.

| Seme | Raccoglitori | Razioni iniziali | Minimo | Razioni finali | Produzione netta in razioni | Secondi di fame |
|---:|---:|---:|---:|---:|---:|---:|
| 1234 | 6 | 30 | 5 | 69 | 999 | 0 |
| 5678 | 6 | 59 | 13 | 80 | 981 | 0 |
| 5678 | 12 | 80 | 15 | 79 | 959,5 | 0 |

Nessuna razione arretrata o perdita per deterioramento nei tre cicli.
Sul seme 1234 il minimo copre appena 7,5 secondi senza consegne. Sul seme
5678 il grano occupa alla fine 158 e 159 posti su 160 rispettivamente.
La capienza limita le consegne e le scorte di partenza variano. Queste
singole partite non stabiliscono un numero ottimale di raccoglitori.
