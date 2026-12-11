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
di sviluppo ed esportabile, per capire quali parametri cambiare e confrontare
le prove successive. Non è un sistema che modifica automaticamente il bilanciamento.

Oggi il pannello lavori e F3 mostrano fabbisogno, consegne e consumo alimentare
recenti, autonomia, razioni in attesa, assegnazioni e stato dei lavoratori.
La finestra alimentare è di 120 secondi e include i rifornimenti debug. Mancano
uno storico esportabile, la separazione completa delle origini e una contabilità
del tempo di lavoro: i valori attuali non bastano a spiegare una bassa produttività.

### Dati da raccogliere

| Ambito | Statistiche | Decisioni supportate |
| --- | --- | --- |
| Contesto della prova | Identificativo sessione, versione del gioco e dello schema dati, seed, posizione del villaggio, configurazione effettiva di costi, capacità, tempi, rese e consumi | Ripetere una prova e attribuire differenze ai parametri realmente usati |
| Popolazione e lavoro | Abitanti, letti, arrivi, assegnati per mestiere, non assegnati, variazioni delle assegnazioni e tempo trascorso con ciascuna distribuzione | Soglia d'era, velocità degli arrivi e quota di lavoro disponibile |
| Risorse | Scorta iniziale e corrente, capacità, quantità raccolte, consegnate, consumate, scartate, in carico e in attesa; provenienza e motivo di ogni variazione | Rese, capacità di carico, costi e dimensioni dei depositi |
| Alimentazione | Domanda teorica, consumo pagato, consegne per fonte, saldo rispetto alla domanda, autonomia, nuove razioni mancate, debito corrente e tempo in carenza | Consumo individuale, resa alimentare e margine di sicurezza |
| Attività dei lavoratori | Tempo di raccolta/lavoro, viaggio verso la risorsa, ritorno con carico, consegna, ricerca di un incarico e attesa, distinti per mestiere e causa | Durata del lavoro, velocità di movimento e disponibilità di risorse |
| Risorse e percorsi | Tentativi di ricerca senza sorgenti idonee disponibili, viaggi completati, durata e distanza effettiva dei tragitti, fallimenti di percorso e abbandoni per timeout | Distribuzione delle risorse, raggiungibilità e trasporto |
| Case e crescita | Tempi di pianificazione, sgombero e costruzione; attese per materiali, costruttori o lotti; durata dei blocchi degli arrivi per causa | Costi delle case, ritmo di espansione e limiti alla crescita |
| Ricerca ed ere | Istante di ogni scoperta e requisito soddisfatto, avvio/pausa/ripresa dei progetti, lavoro dei ricercatori, costo e istante del passaggio d'era | Soglie di scoperta, accessibilità della seconda era e durata delle ricerche |
| Agricoltura, quando presente | Area coltivata, contadini assegnati, tempi di ogni fase, raccolto prodotto e consegnato, eccedenze ferme e intervallo senza consegne | Resa dei campi, manodopera, durata dei cicli e capacità del granaio |

Le metriche di sistemi futuri restano **non disponibili** fino alla loro
implementazione; non mostrare zero come se fossero stati misurati.

### Regole di misura

- Durate e tassi usano secondi e minuti di **simulazione**, dalla fondazione.
  In pausa non maturano lavoro, consumi o campioni temporali duplicati. La
  velocità selezionata resta registrata come contesto, separata dai tassi.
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

### Rapporto ed esportazione

Prevedere un pannello **Bilanciamento** negli strumenti di sviluppo, con
riepilogo del periodo e storico di popolazione, assegnazioni, domanda/consegne,
scorte e tempi di attività. Il rapporto evidenzia dove si concentra il tempo,
senza dichiarare automaticamente quale parametro sia sbagliato.

L'esportazione locale, manuale e ripetibile, comprende un riepilogo leggibile
in italiano, serie temporali CSV ed eventi/configurazione in formato strutturato.
Usare nomi univoci per non sovrascrivere prove precedenti, mostrare il percorso
salvato e rendere leggibili gli errori di scrittura. Non richiedere un servizio
esterno o il salvataggio persistente del mondo. La registrazione inizia alla
fondazione anche se il pannello non viene aperto; esportare prima di chiudere
la sessione conserva la prova. Un futuro caricamento deve dichiarare la copertura
effettiva dello storico e non fingere di aver misurato la parte precedente.

Prima versione: contesto, popolazione/assegnazioni, flussi delle tre risorse,
alimentazione, attività/attese dei lavoratori, percorsi e traguardi già esistenti.
Aggiungere case di pietra, ere, politiche, ricerca speciale e campi insieme ai
rispettivi sistemi. Conservare aggregati a memoria limitata e scrivere lo storico
progressivamente su file; una prova lunga non deve accumulare eventi per frame
o liste senza limite. Il costo della registrazione va misurato nella prova a
40 abitanti e alla velocità massima disponibile.

### Come usare i dati

Per il caso dei 40 abitanti, osservare prima la quota assegnata al cibo, poi
produttività e distribuzione dei tempi nello stesso intervallo. Molto viaggio
suggerisce di verificare distanze e carichi; molte ricerche senza sorgente
richiedono di controllare disponibilità e prenotazioni; molta attesa a deposito
pieno può indicare manodopera sovrabbondante o scorte insufficienti per i picchi.
Un deficit anche con risorse vicine e poco tempo perso richiede di confrontare
resa e consumo. Sono ipotesi da verificare, non diagnosi automatiche.

Confrontare prima prove con lo stesso seed, fondazione, configurazione e politica
di assegnazione, cambiando un parametro per volta; verificare poi su più seed.
Usare traguardi comparabili (10, 20 e 40 abitanti, ingresso d'era, primo raccolto)
e annotare le scelte del giocatore. Separare le prove assistite da quelle normali.
Non ricavare una regola generale da un'unica partita.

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

## Piano di sviluppo

### Strumenti preliminari di bilanciamento

Implementare la prima versione del rapporto sopra descritto prima di tarare
soglia demografica e agricoltura. Acquisire una prova dalla fondazione e una
prova di crescita verso 40 abitanti; usarle per separare i limiti della raccolta
da quelli di trasporto, assegnazione e deposito. Le fasi di gameplay seguenti
restano da implementare; il rapporto non ne è uno sblocco per il giocatore.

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
