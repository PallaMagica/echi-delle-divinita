# Ricerche e progressione del villaggio

Stato: design concordato, implementati la distinzione tra ciottoli e rocce,
la raccolta iniziale limitata ai ciottoli e lo sblocco automatico di Utensili primitivi,
che abilita l'estrazione dalle rocce. Sono implementati anche il contatore della
pietra estratta, lo sblocco automatico della muratura e la schermata ricerche essenziale.
Sono implementati campagna di upgrade, prima casa di pietra, passaggio alla
seconda era, casa del sapere e ricerca Agricoltura. La campagna considera le case
base completate all'autorizzazione, procede in sequenza e mantiene la riserva.
La priorità non eseguibile permette altri cantieri; un lavoro avviato termina
anche se la campagna viene sospesa. I valori iniziali sono 6 pietre per upgrade,
riserva 4 e almeno 10 abitanti per il passaggio d'era.
I valori di bilanciamento
e le decisioni aperte sono indicati esplicitamente; non costituiscono requisiti definitivi.

## Obiettivo

Il giocatore è il sovrano del villaggio, come descritto nella
[visione del gioco](README.md#visione-del-gioco). Le scoperte derivano dalle
attività della comunità e dalle priorità assegnate dal sovrano.

Guidare lo sviluppo del villaggio attraverso scoperte legate alle attività degli
abitanti. Nella prima era il villaggio impara facendo; nell'era successiva può
investire materiali e lavoro in una ricerca specializzata scelta dal giocatore.

La guida segue la fondazione, la prima casa di pietra e l'ingresso nella seconda
era, poi accompagna il giocatore fino alla prima consegna di grano. I ciottoli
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

Implementato. Il passaggio richiede contemporaneamente:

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

Implementata nel prototipo con il nome **Era del villaggio**. Il suo obiettivo è sostenere la crescita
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
- Il granaio aumenta la capacità alimentare condivisa. La prima consegna
  di grano sblocca mulino, forno, pollaio e trasporto dei prodotti.
  Il granaio deve permettere scorte adeguate all'intervallo
  tra i raccolti; dimensionamento e gestione delle eccedenze sono descritti in
  [Food design](FOOD_DESIGN.md#agricoltura-e-scorte-nella-seconda-era).
- La politica di accoglienza permette di stabilizzare popolazione e scorte
  durante l'investimento in campi e ricerca.

Il primo sviluppo esclude stagioni, siccità, irrigazione obbligatoria,
fertilità che si esaurisce e semi come risorsa. Colture
diverse e trasformazioni alimentari potranno ampliare il sistema dopo aver
verificato il ciclo essenziale. Non si aggiungono nuovi bisogni al solo cambio d'era.

La seconda era deve essere valutata con una partita continua dalla fondazione:
raggiungere la soglia senza forniture debug, costruire l'edificio, ricercare
con un solo abitante, avviare il campo e superare il primo intervallo tra raccolti.
Una prova a 40 abitanti deve poi misurare quanti lavoratori alimentari servono,
comprendendo preparazione e trasporto, e verificare che rimanga una quota
sostanziale della popolazione disponibile per gli altri lavori.

### Passaggio alla terza era

Implementato con soglie iniziali di 40 abitanti e 10 case di pietra completate.
Servono inoltre una prima infornata, una dotazione metallica completata e
un amministratore nominato. Il passaggio è automatico e permanente. Sblocca
[lastricato e tesoreria](README.md#terza-era-e-tesoreria).
La [bozza economica](ECONOMY_DESIGN.md) descrive le estensioni previste.

### Sblocco delle politiche di governo

La seconda era introduce le politiche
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
Il prototipo implementa la politica di accoglienza del singolo villaggio.

## Ricerche speciali

La prima ricerca speciale implementata è Agricoltura. La casa del sapere viene
costruita dai costruttori per 6 legni e 4 pietre. Il progetto costa 4 legni e 2
pietre all'avvio e richiede 30 secondi di lavoro sul posto, mantenuti in pausa.
La finestra aperta cliccando l'edificio permette di assegnare fino a 2
ricercatori. I contadini si assegnano nella finestra dei singoli campi e la loro
capienza dipende dall'area. Dettagli agricoli in [Food design](FOOD_DESIGN.md).
I valori sono configurabili su PrototypeBootstrap prima del Play mode.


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

Il primo ciclo di raccolta e ricerca conserva le regole seguenti:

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
  un posto tramite `VillagePopulation`. Gli upgrade sono gestiti dalla campagna di VillageDevelopment.
- Lo stato delle sorgenti sopravvive allo streaming dei chunk e viene ripristinato
  dal salvataggio manuale insieme a progressione, provenienza dei carichi e campagne.

Il metodo generale di misura e i rapporti di bilanciamento sono descritti in
[Telemetria e rapporti di bilanciamento](TELEMETRY_DESIGN.md).

## Piano di sviluppo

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
- Taratura di costi e durata degli upgrade e grafica definitiva delle case di pietra.
- Taratura della soglia iniziale di 10 abitanti e traguardi delle ere successive.
- Taratura del costo della casa del sapere e della velocità dei ricercatori (limite iniziale 2).
- Costi e tempi di Agricoltura, dimensioni dei campi, resa e durata del ciclo,
  numero di contadini per campo, costo e capacità del granaio.

Queste scelte non bloccano la documentazione. Prima dell'implementazione della
rispettiva fase vanno risolte oppure rese esplicitamente provvisorie e verificabili.
