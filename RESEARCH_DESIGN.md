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
previsto per il tutorial iniziale. La guida a obiettivi e la garanzia delle risorse
iniziali restano da implementare. Le meccaniche di ricerca continuano a far parte
della simulazione anche dopo il tutorial.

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

La prima progressione deve disporre di ciottoli raggiungibili sufficienti:
aumentarne soltanto la frequenza casuale non garantisce l'assenza di blocchi.
Quantità, raggio e modalità della garanzia iniziale sono da progettare.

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

La prima era richiede le scoperte iniziali e almeno una casa di pietra completata.
L'elenco preciso delle scoperte richieste resta da definire.
La nuova era sblocca possibilità, senza aumentare immediatamente bisogni e costi
del villaggio: eventuali nuovi consumi dipendono dall'uso dei nuovi contenuti.

### Sblocco delle politiche di governo

Direzione concordata, da implementare: una futura era introduce le politiche
di governo come nuove possibilità di amministrazione del regno.

- Prima dello sblocco, gli arrivi seguono automaticamente le condizioni di
  cibo e alloggio; il sovrano impara a gestire lavori e priorità nel tutorial.
- La prima politica prevista riguarda l'accoglienza: consentire gli arrivi
  quando ci sono risorse e posti sufficienti oppure sospenderli.
- Le politiche devono permettere di governare più villaggi senza richiedere
  l'approvazione di ogni singola famiglia. Una regola generale del regno potrà
  essere accompagnata da eccezioni locali, le cui modalità restano da definire.
- Le richieste rivolte direttamente al sovrano sono riservate a situazioni
  eccezionali che meritano una scelta, come un gruppo di profughi che supera
  la capacità disponibile. Questo è un esempio di evento, ancora da progettare.

L'era precisa dello sblocco, i requisiti, le altre politiche e le modalità delle
eccezioni restano da definire. Le politiche non fanno parte del prototipo attuale.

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

## Piano di sviluppo

### 1. Primo ciclo di ricerca giocabile

Ambito: ciottoli, utensili, estrazione, sblocco della muratura e schermata ricerche essenziale.
Gli upgrade effettivi, le ere e l'edificio di ricerca arrivano nelle fasi successive.

- Distinzione delle sorgenti e provenienza fino alla consegna del carico completate.
- Contatori cumulativi di legno, ciottoli e pietra estratta e stato delle due ricerche base completati.
- Raccolta iniziale limitata ai ciottoli completata: le rocce sono escluse dalla
  scelta delle sorgenti anche quando sono più vicine. Lo sblocco degli utensili
  ora abilita anche le rocce, senza richiedere nuove assegnazioni dei lavoratori.
- Assicurare una disponibilità iniziale raggiungibile di ciottoli adeguata al requisito.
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

Definire i traguardi della prima era; implementare il passaggio automatico,
l'edificio e i ricercatori, i costi iniziali e la sospensione dei singoli progetti.
Completare la rivelazione progressiva delle tecnologie sotto le nuvole.

## Decisioni ancora aperte

- Quantità di legno e ciottoli per gli utensili; pietra estratta per la muratura.
- Frequenza e garanzia iniziale dei ciottoli; gestione di sorgenti irraggiungibili o rimosse.
- Costi, durata e aspetto degli upgrade; valore iniziale e limiti della riserva.
- Con priorità non eseguibile, attendere o consentire il lavoro di priorità inferiore.
- Inclusione dei cantieri base non ancora completati nell'insieme iniziale della campagna.
- Elenco completo dei traguardi d'era e delle tecnologie successive.
- Costo e modalità di costruzione dell'edificio di ricerca; velocità e limite dei ricercatori.
- Salvataggio persistente di progressi, provenienza dei carichi e campagne.

Queste scelte non bloccano la documentazione. Prima dell'implementazione della
rispettiva fase vanno risolte oppure rese esplicitamente provvisorie e verificabili.
