# Terza era — Economia della città

Il prototipo comprende la [tesoreria](README.md#terza-era-e-tesoreria) e
[stipendi, famiglie e mercato](README.md#stipendi-famiglie-e-mercato).
La terza fase introduce [filiere e vestiario](README.md#filiere-e-vestiario).
Il prototipo usa un trasportatore condiviso, una cava e un orto dedicati.
In caso di carenza il formaggio viene prelevato direttamente per le razioni
mancanti. I capi si usurano e proteggono dal [freddo invernale](README.md#freddo-e-visite).
Per ora si esporta pane al banco. Carovane, città autonome e rotte restano
in progettazione. Prezzi e soglie sono provvisori.

## Direzione scelta — Economia ibrida

Il deposito e la tesoreria restano pubblici. Durante la terza era gli
abitanti iniziano a percepire salari e a spendere denaro autonomamente.
L'introduzione è graduale. Il passaggio d'era da solo non genera spese.

La sequenza seguente è una proposta da provare in partita.

1. **Commercio esterno.** Il sovrano apre il mercato e finanzia la tesoreria
   vendendo eccedenze. Il villaggio continua a funzionare anche a saldo zero.
2. **Salari e mercato interno.** Il sovrano destina parte delle entrate
   al lavoro degli abitanti. Nello stesso momento si aprono gli acquisti
   personali al banco pubblico.
3. **Politica fiscale.** La prima imposta riguarda il reddito da lavoro.
   Il sovrano sceglie fra tassazione uniforme e progressiva. Il mercato
   e i salari possono funzionare anche prima dell'attivazione dell'imposta.

## Decisione — Due forme di commercio esterno

Il sovrano può trattare con carovane itineranti e aprire rotte regolari con
città permanenti scoperte dagli esploratori. Le carovane continuano a visitare
il villaggio anche dopo l'apertura delle rotte. La scoperta di una città
non è un requisito per aprire il mercato o incassare le prime dracme.

Le modalità di scoperta, i partner e le condizioni di viaggio descritti qui
sono proposte per il primo test.

### Carovane itineranti

All'apertura arriva la prima carovana con le offerte introduttive descritte
sotto. In seguito variano la data di arrivo, le merci, le quantità e i prezzi.
Il banco mostra quanto manca alla partenza. Ogni offerta resta valida per
la visita e richiede una decisione del sovrano. Lasciar passare una carovana
non modifica la frequenza delle visite o le relazioni con le città.

### Città permanenti e spedizioni

Aggiungere le città ai [luoghi scoperti](README.md#luoghi-scoperti) dalla
seconda era. L'avvistamento rivela il simbolo sulla carta dei biomi. Al ritorno
al deposito il rapporto in **Cronaca** registra il contatto, anche se la
spedizione è stata richiamata. Dalla terza era, con il mercato aperto, la
scheda della città permette di stabilire una rotta. I rapporti precedenti
restano validi senza un secondo viaggio.

Il seme determina posizione e specializzazione iniziale di ciascuna città. Per la prova
cercare almeno un sito avvistabile lungo un percorso di esplorazione valido
entro gli attuali 56 passi, con accesso terrestre dal deposito. Nome, posizione
e specializzazione corrente persistono fra le visite. Esempi di partner possibili:

| Città | Specializzazione | Vende al villaggio | Compra dal villaggio |
|---|---|---|---|
| Thalassia | Tessitura | Tessuti e tuniche | Lana e olio |
| Petrea | Cave e miniere | Pietra e rame grezzo | Pane e formaggio |
| Elaia | Olivicoltura | Olive e olio | Utensili e ceramiche |

### Decisione — Simulazione ibrida delle città

Le città permanenti continuano a produrre, consumare e commerciare a distanza.
Durante una visita la simulazione segue anche gli abitanti e il lavoro nelle
singole botteghe. Il sovrano può osservare la città e gestire i propri accordi.
Gli incarichi locali restano sotto il controllo della città ospite.

Le regole operative seguenti sono proposte per il primo test.

#### A distanza

Dal primo avvistamento ogni città conserva popolazione, addetti per settore,
capacità delle botteghe, scorte, consumi, tesoreria e riserve locali. Ogni
sei ore di gioco, in coincidenza con gli intervalli del meteo, aggiorna i
totali senza calcolare percorsi individuali. I lotti richiedono materie prime
e personale. Conservare il lavoro parziale fra due intervalli.

Le offerte dipendono da ciò che rimane dopo i consumi e le riserve locali.
Prima della partenza la città mette da parte merci e denaro per gli acquisti
della carovana. Queste risorse restano indisponibili agli altri usi fino
al rientro. Al banco passano di proprietà solo le quantità scambiate.
Al ritorno la città riceve gli acquisti, il ricavato e le rimanenze.

Per esempio, se Thalassia ha 10 tuniche e ne riserva 4 agli abitanti, può
inviarne al massimo 6. Se il nostro mercante ne compra 4 a 3 dracme ciascuna,
tornano 2 tuniche e 12 dracme. In assenza di altre attività Thalassia chiude
il viaggio con 6 tuniche e 12 dracme in più rispetto alla tesoreria iniziale.

#### In visita

Dopo il rapporto dell'esploratore, **Visita città** apre il centro abitato
dalla scheda sulla mappa. Per la prova si può visitare una città alla volta.
Scorrere la carta lascia attiva la simulazione aggregata. Il villaggio del
giocatore continua le attività con lo stesso orologio e la stessa pausa.

Alla prima visita generare una disposizione stabile di case, botteghe e
mercato a partire dal seme e dall'identità della città, includendo edifici
e cantieri già avviati durante la simulazione a distanza. Distribuire gli
addetti già conteggiati fra i luoghi di lavoro. Gli abitanti raggiungono
le botteghe, ritirano materiali e consegnano prodotti. Se manca lana, il
tessitore attende e la scheda della città spiega perché la prossima carovana
potrebbe offrire meno tuniche. **Torna al villaggio** riporta al falò.

#### Continuità e verifica

- Prima di ogni passaggio aggiornare la modalità uscente fino all'istante
  corrente. Solo la modalità attiva fa avanzare l'economia della città.
  Passare alla successiva scorte, lavori parziali e consegne in corso.
  Un carico in viaggio rimane separato dalle scorte vendibili.
- Conservare nel salvataggio identità e disposizione della città, ultimo
  istante simulato, progressi, risorse impegnate, rotte e viaggi. Alla
  ripresa sul falò riportare la città visitata in modalità aggregata senza
  far trascorrere tempo durante la chiusura del gioco.
- Provare due partite con lo stesso seme e gli stessi ordini. In una
  restare al villaggio, nell'altra visitare Thalassia prima della partenza,
  salvare durante il viaggio e rientrare dopo lo scambio. Verificare che
  ogni lotto e ogni pagamento siano registrati una sola volta. Ripetere
  entrata e uscita in pausa e controllare che saldi e progressi siano identici.
  Misurare separatamente l'effetto dei tempi di trasporto sulla produzione.

### Decisione — Evoluzione autonoma delle città

L'obiettivo finale è un mondo in cui le città possano prosperare, cambiare
vocazione, entrare in crisi e anche scomparire. Lo sviluppo procede per ere.

#### Terza era — Crescita economica

Le città gestiscono autonomamente popolazione, incarichi, costruzioni e
nuove produzioni. La specializzazione iniziale orienta le priorità. Una
città tessile può avviare un allevamento se dipende troppo dalla lana
importata. Il sovrano può influenzare queste decisioni attraverso gli scambi.
La città conserva la facoltà di scegliere come impiegare le proprie risorse.

Per la prima prova, a ogni alba entrambe le modalità di simulazione applicano
le stesse priorità una sola volta per città.

1. **Proteggere le scorte.** Se il cibo scende sotto la riserva locale,
   sospendere le esportazioni alimentari, spostare addetti sulla produzione
   di cibo e rinviare nuovi investimenti finché la riserva si ricostituisce.
2. **Accogliere nuovi abitanti.** Consentire arrivi quando ci sono letti e
   cibo sufficienti. Se mancano letti e le scorte sono stabili, valutare
   la costruzione di una casa prima di ampliare le botteghe.
3. **Investire.** Per una domanda rimasta insoddisfatta per più giorni,
   verificare prima se mancano addetti, materie prime o capacità produttiva.
   Riassegnare personale, cercare forniture o avviare un cantiere in base
   alla causa. Un nuovo edificio richiede terreno adatto, materiali liberi
   e lavoro di costruzione. Solo dopo il completamento può produrre.

La scheda della città riporta la decisione più recente, la sua causa e
l'effetto sulle offerte. Salvare anche la domanda inevasa, l'ultima alba
elaborata e i progressi dei cantieri. Una crisi economica può interrompere
le forniture. La città resta sulla carta e può riprendersi.

#### Quarta era e sviluppi successivi — Territori e conflitti

Dalla quarta era si prevede di introdurre fondazione di nuovi insediamenti,
espansione territoriale e conflitti fra potenze. Conquiste, trasformazione
della vocazione prevalente e possibile scomparsa di una città completano
l'obiettivo di lungo periodo. Restano da progettare le condizioni di questi
eventi e il destino degli abitanti, dei carichi in viaggio e delle rotte.

#### Prova di sviluppo a Thalassia

Preparare due partite con la stessa richiesta di tuniche e scorte di lana
insufficienti. Nella prima il sovrano rifornisce Thalassia. Nella seconda
interrompe le consegne. Verificare che la città distingua la carenza di lana
da quella di telai. Se decide di costruire un ovile, visitarla a cantiere
aperto, salvare e tornare dopo la prima tosatura. Controllare che materiali
e lavoro siano conteggiati una sola volta e che l'offerta di tuniche aumenti
solo dopo le effettive consegne della filiera.

### Mandato commerciale

In **Mercato → Rotte** il sovrano sceglie una città e autorizza ordini
ricorrenti. Per ciascuna merce indica direzione, quantità massima per visita
e prezzo massimo di acquisto o minimo di vendita. Può sospendere, modificare
o revocare il mandato senza annullare gli scambi già conclusi. Le soglie
valgono solo per il commercio esterno. Il prezzo al banco locale continua
a seguire la politica del mercato interno.

Per la prima prova la città partner invia una propria carovana. La durata del
tragitto determina la frequenza delle visite. Prima di aprire la rotta mostrare
il tempo previsto fra due arrivi e le merci abituali. All'apertura parte il
primo viaggio. Merci e monete passano di mano soltanto al banco presidiato.
Il mercante esegue gli ordini una volta per visita, prima le vendite e poi
gli acquisti, rispettando le priorità del sovrano.

- Applicare le stesse verifiche delle visite occasionali a ogni singolo
  ordine. Sui mandati è autorizzata la quantità parziale compatibile con
  l'offerta, le riserve, la capienza e le dracme libere dopo paghe e arretrati.
- Un prezzo fuori soglia blocca solo quella merce. Se manca l'addetto per
  tutta la visita, la carovana riparte. Nessun recupero automatico degli
  ordini saltati alla visita successiva.
- Il registro indica quantità richieste e scambiate, saldo e motivo di ogni
  riduzione. Una rotta sospesa conserva gli ordini e non avvia nuovi viaggi.
  Una carovana già partita può arrivare, ma non scambia con mandato sospeso.

### Prova prima dell'inverno

Con 20 dracme in tesoreria, 8 riservate ai salari e 6 tuniche disponibili
da Thalassia, il sovrano autorizza fino a 5 tuniche a un massimo di 3 dracme
ciascuna. A 3 dracme il mercante ne importa 4, lasciando intatte le paghe.
I capi entrano nel deposito e seguono la politica invernale scelta. A 4 dracme
il mercante rinuncia e segnala il superamento del limite.

Provare un salvataggio prima del rapporto, uno durante il viaggio commerciale
e uno subito dopo lo scambio. Verificare che contatto, prossima visita,
mandato e quantità residue siano conservati. Far arrivare nello stesso giorno
una carovana itinerante e una regolare per verificare che un capo venduto o
una dracma spesa non siano disponibili al secondo scambio.

## La prima visita al mercato

Una carovana offre di comprare pane e vende pietra. Il sovrano può finanziare
un cantiere cedendo parte delle scorte, conservare il pane per l'inverno o
incassare e attendere un'offerta successiva. La visita termina anche se il
sovrano lascia passare l'occasione. Nessuna penalità per chi rinuncia.

Il primo obiettivo giocabile è completare uno scambio e vedere in Scorte
come cambia l'autonomia alimentare. Il successivo è impiegare il ricavato
per un progetto scelto dal giocatore.

## Chi possiede cosa

- Il deposito rimane comune. Gli abitanti continuano a mangiare e lavorare
  secondo le regole esistenti. In questa prima fase le monete circolano solo fra tesoreria e carovane.
- La tesoreria del sovrano parte da zero. Le monete persistono fra le visite
  e non occupano spazio nel deposito. Il registro conserva entrate, uscite,
  quantità scambiate e saldo.
- Il mercato si costruisce con legno, pietra e lavoro. Il sovrano assegna un
  adulto al banco. Quando il banco è presidiato, l'addetto esegue gli scambi
  autorizzati durante le visite. La prima visita è annunciata all'apertura.
  Le visite successive seguono il tempo della simulazione.
- Le carovane rappresentano partner esterni. Per il primo test bastano
  offerte a prezzo fisso e quantità limitate per la durata della visita. Ogni merce ha
  una sola direzione di scambio durante la visita. La prima carovana compra
  anche legno per consentire di incassare senza vendere cibo.

## Una vendita verificabile

Esempio con valori di prova. Con 40 abitanti e politica ordinaria si consumano
40 razioni al minuto. Il deposito contiene 100 razioni, di cui 30 pani.
Il sovrano vuole conservare due minuti di autonomia e almeno 15 pani.
La carovana compra fino a 25 pani a 2 monete ciascuno.

La riserva alimentare permette di cedere 20 razioni. Il minimo di pane
limita la vendita a 15 pani. Cedendoli tutti si incassano 30 monete e restano
85 razioni, circa 2 minuti e 8 secondi ai consumi attuali. Se la carovana
offre pietra a 3 monete, il ricavato paga fino a 10 pietre.

L'autonomia è una stima ai consumi attuali. Mostrare accanto la prossima
scadenza, perché il deterioramento può ridurla.

## Regole del primo test

1. Il sovrano vede offerta residua, prezzo unitario, scorte e saldo prima
   e dopo la quantità scelta. Può acquistare solo ciò che può pagare e
   depositare. Il saldo non può scendere sotto zero.
2. Il minimo da conservare per la vendita è distinto dal massimo di deposito
   già presente. Per il cibo vale anche una riserva in minuti, calcolata con
   popolazione e politica alimentare correnti. Durante la fame e il recupero
   le esportazioni alimentari sono sospese.
3. Contano solo beni disponibili nel deposito. Per il pane si prelevano
   prima i lotti più vecchi. Al momento dello scambio si ricontrollano
   disponibilità, riserve, capienza, saldo, addetto e visita. Se la quantità
   richiesta è diventata impossibile, aggiornare l'offerta e spiegare il motivo.
4. Merci e monete cambiano insieme. Salvare e ricaricare deve conservare
   saldo, registro, riserve, tempo della visita e quantità residue, anche
   dopo uno scambio parziale.

## Verifica e sviluppi

Provare una partita dalla seconda era senza forniture di debug. Verificare
che sia possibile aprire il mercato a saldo zero, vendere legno, comprare
pietra e completare un cantiere. Ripetere con pane in scadenza, passaggio
ad Abbondanza prima della conferma e ricaricamento a metà visita. Misurare
quanto lavoro locale risparmia l'importazione rispetto al lavoro necessario
per produrre le merci cedute e presidiare il banco.

## Decisione — Mercato interno misto

I prezzi al banco pubblico variano con domanda e offerta. In **Governo →
Prezzi** il sovrano può lasciare libero ogni prodotto, fissare un minimo,
un massimo o entrambi, oppure imporre un prezzo fisso. Le offerte delle
carovane restano separate. I prezzi indicati nelle ricette sono valori di
partenza. Gli esempi a prezzo costante presuppongono un prezzo fisso.

### Proposta per il primo test

All'alba il banco aggiorna una volta il prezzo di mercato di ciascun bene.
Usa la situazione alla chiusura della giornata precedente, prima delle nuove
paghe. Per il pane extra si parte da 1 dracma. Ogni altro bene parte dal
prezzo della propria ricetta.

- **Scarsità.** Se il banco ha esaurito le unità vendibili e rimangono
  richieste che potevano essere pagate, aumentare il prezzo del 10%.
- **Eccedenza.** Se restano più unità vendibili di quante ne siano state
  acquistate nella giornata, ridurre il prezzo del 10%.
- **Equilibrio.** Negli altri casi mantenere il prezzo. Sospendere il calcolo
  se il banco è rimasto chiuso tutto il giorno, le vendite sono vietate
  o il bene è in distribuzione gratuita.

Contare solo le scorte disponibili al banco, escluse le riserve protette.
Contare una sola volta ogni richiesta ancora aperta, anche dopo più tentativi
o un cambio di addetto. Per gli acquisti familiari verificare la disponibilità
del fondo in ordine di priorità, senza impegnare due volte lo stesso denaro.
Chi non può pagare la propria quota compare fra le richieste bloccate dal
prezzo e non provoca un rincaro.

### Intervento del sovrano

Per la prova limitare il prezzo di mercato fra metà e doppio del prezzo
iniziale e arrotondare ai centesimi. Applicare poi i limiti del sovrano
per ottenere il prezzo esposto. Accettare solo importi positivi e un minimo
non superiore al massimo. Un prezzo fisso sostituisce entrambi i limiti.
La stima di mercato continua a evolvere anche sotto controllo. Mostrare
il prezzo che entrerebbe in vigore prima di rimuovere un vincolo.

Le modifiche confermate valgono dall'alba successiva. Al momento della
vendita applicare al prezzo esposto l'eventuale sussidio e controllare il
saldo disponibile. Aggiornare gli obiettivi di risparmio senza cancellare
la fila o modificare acquisti conclusi. La distribuzione gratuita ha sempre
precedenza sul prezzo minimo. Un tetto limita la spesa per articolo, ma
la disponibilità dipende ancora dalle consegne delle botteghe.

### Prova con le tuniche

In autunno le tuniche da 4 dracme finiscono e due persone in grado di
pagare restano in attesa. All'alba il prezzo di mercato sale a 4,40.
Con un tetto di 4,20 il banco espone 4,20. Al rifornimento, con sussidio
invernale attivo, una persona con 3 dracme paga 3 e il registro indica
1,20 di sconto. La differenza di 0,20 dovuta al tetto non è un sussidio.

Verificare anche il caso inverso. Se si vendono due tuniche e ne restano
cinque, da 4 dracme si scende a 3,60. Con un minimo di 3,80 il banco espone
3,80. Salvare prima dell'alba e verificare che al caricamento variazione
e provvedimento si applichino una sola volta.

## Salari e mercato interno

### Decisione — Stipendi per mestiere

Ogni mestiere ha una paga predefinita che il sovrano può modificare
separatamente. La stessa tariffa vale per tutti gli addetti al mestiere,
anche quando li assegna l'amministratore. Il costo complessivo deriva dalle
tariffe e dagli incarichi. I valori e le regole operative sotto sono proposte.

| Dracme per giornata intera | Mestieri con questa paga iniziale |
|---|---|
| 2 | Raccoglitore di cibo, boscaiolo, raccoglitore di pietra, contadino, trasportatore |
| 3 | Costruttore, mugnaio, fornaio, allevatore, carbonaio, mercante, pastore, tessitore, sarto |
| 4 | Minatore, fonditore, fabbro, ricercatore, esploratore |

In **Governo → Stipendi** ogni riga mostra un mestiere, gli addetti, la paga
in vigore, quella proposta e la spesa giornaliera prevista a organico invariato.
Prima di confermare, il sovrano vede la variazione totale e il saldo previsto
dopo le paghe. Può ripristinare il valore iniziale di un singolo mestiere.
Le tariffe si conservano anche con zero addetti. Le modifiche confermate
entrano in vigore all'alba successiva e restano valide fino a nuova decisione.

### Maturazione e pagamento

A ogni alba si liquida la giornata appena conclusa prima di applicare le
nuove tariffe. Conta la frazione di giornata trascorsa con ciascun incarico.
Mezza giornata da contadino e mezza da fabbro maturano 3 dracme alle tariffe
iniziali. Riposo e attese con incarico mantengono la paga. Il tempo senza
incarico non matura salario. Il pensionamento conserva quanto già maturato.

La tesoreria riserva progressivamente la paga maturata prima di autorizzare
importazioni. Se i fondi sono insufficienti, il registro segnala l'ammanco.
Alla scadenza si paga la stessa percentuale del dovuto a ciascun lavoratore.
Il residuo resta un credito personale, da saldare con le prossime entrate
prima di nuove spese. Gli arretrati sono debiti pubblici e non aumentano le
monete in circolazione. Verificare in prova se la cadenza giornaliera è
adeguata, dato che ogni giorno di gioco equivale a un anno di età.

### Decisione — Imposta sul reddito

Il sovrano sceglie in **Governo → Imposte** come tassare i salari individuali.
Le aliquote, gli scaglioni e i tempi seguenti sono proposte per il primo test.

- **Uniforme.** Una sola aliquota sull'intera paga lorda, inizialmente il 10%.
- **Progressiva.** Le prime 2 dracme giornaliere sono esenti. Si applica
  il 20% alla parte fra 2 e 3 dracme e il 30% alla sola parte oltre 3.

Prima della conferma il pannello stima il gettito e la spesa salariale netta
con l'organico attuale. La scheda di ogni abitante mostra lordo, trattenuta,
netto e contributo familiare. La scelta vale dalla giornata successiva.
Risparmi, eredità e trasferimenti familiari restano esclusi.

Per un fabbro che guadagna 4 dracme, il regime progressivo trattiene 0,20
sulla terza dracma e 0,30 sulla quarta. Delle 3,50 nette, 1,75 vanno al
borsellino e 1,75 al fondo familiare. A parità di lordo, il regime uniforme
lascia 3,60 dracme nette.

Con quattro contadini e due fabbri a giornata intera, su 16 dracme lorde
il regime uniforme trattiene 1,60 dracme e quello progressivo 1,00.
La progressività in questo villaggio lascia più denaro ai contadini e
riduce le risorse disponibili per le opere pubbliche. Il risultato dipende
dalla distribuzione dei salari.

#### Paghe e arretrati

- Sommare tutti gli incarichi della stessa persona nella stessa giornata
  prima di applicare gli scaglioni. Conservare il regime della giornata
  di maturazione anche quando la paga arriva in ritardo.
- Riservare il lordo come previsto per le paghe. Al pagamento la tesoreria
  trattiene l'imposta e versa solo il netto. Il registro espone le due voci
  senza accreditare di nuovo la trattenuta. Le tasse sui salari pubblici
  riducono la spesa del sovrano senza creare moneta.
- Contabilizzare in centesimi di dracma. Arrotondare al centesimo più vicino,
  per eccesso a metà. Per ogni rata trattenere la differenza fra l'imposta
  sul lordo cumulato già pagato per quella giornata, inclusa la rata corrente,
  e quanto già trattenuto. Salvare entrambi i progressivi per giornata.
- Verificare che due rate da 2 dracme per la stessa giornata progressiva
  producano trattenute di zero e 0,50 anche dopo un salvataggio e un cambio
  di regime. Due giornate distinte da 2 dracme ciascuna restano invece esenti
  con gli stessi scaglioni.

### Decisione — Patrimonio personale e fondo familiare

Ogni lavoratore conserva parte della paga nel proprio borsellino e contribuisce
alle spese della famiglia. Gli abitanti gestiscono questi trasferimenti in
autonomia. La quota e le regole di seguito sono proposte per il primo test.

- Alla nascita di un figlio si apre un fondo per i due genitori e il figlio.
  Il saldo iniziale è zero. I risparmi precedenti restano personali e un
  cambio di alloggio lascia invariati i legami e i saldi.
- A ogni pagamento effettivo, compreso il saldo degli arretrati, dividere il
  netto a metà fra lavoratore e fondo. Chi vive senza legami familiari conserva tutto.
  Per importi dispari in centesimi alternare la destinazione del centesimo residuo, iniziando
  dal borsellino e salvando il turno fra un pagamento e il successivo.
- I figli adulti continuano a contribuire al fondo di origine. Quando formano
  una nuova famiglia dividono la sola quota familiare fra i due fondi, finché
  almeno un genitore è vivo. Se resta un centesimo, alternare i fondi.
  Il contributo totale resta invariato.
- I pensionati conservano l'accesso al fondo. Alla morte di un componente il
  fondo resta ai superstiti. Quando rimane un solo componente, il fondo si
  chiude e il saldo passa a quella persona, con la stessa tutela prevista
  per le eredità dei minori. L'eventuale ultima paga rientra nell'eredità.

Prima delle imposte, una contadina e un fabbro ricevono 2 e 4 dracme. Conservano
rispettivamente 1 e 2 dracme e versano in tutto 3 dracme al fondo. Se la
famiglia spende una dracma per il figlio, nel fondo ne restano 2.

### Acquisti e risparmi

Ogni adulto ha un borsellino personale, indipendente dal letto occupato.
A 18 anni si apre il borsellino e a 65 anni si conservano i risparmi.
Per la prima prova, alla morte il saldo e l'eventuale ultima paga passano
ai figli in parti uguali, oppure alla comunità in assenza di figli vivi.
Le quote dei minori restano accantonate fino alla maggiore età.

Il villaggio continua a distribuire le razioni previste dalla politica
alimentare a tutti, inclusi minori, pensionati e adulti senza incarico.
La disponibilità di cibo resta vincolata alle scorte. Il primo acquisto
facoltativo è un pane extra al banco pubblico, al massimo uno per abitante
al giorno. Il fondo finanzia prima i minori e poi i pensionati. Gli altri
adulti pagano dal borsellino. Un pensionato può usare i propri risparmi
se il fondo è esaurito. Il limite vale per persona anche quando due fondi
possono coprire lo stesso acquisto. Il pane viene consumato subito e il
ricavato torna alla tesoreria.
Si applicano le stesse riserve e sospensioni delle esportazioni alimentari.
Il pane extra non sostituisce il pasto ordinario e non concede un secondo
bonus di varietà. Per il primo test registrare quante persone riescono
a permetterselo prima di collegare la spesa al malcontento.

### Esempio di bilancio senza imposte

Con 30 dracme pubbliche, quattro contadini e due fabbri senza legami
familiari a giornata intera,
la paga totale è 16 dracme. Portare la tariffa dei contadini da 2 a 3 costa
4 dracme aggiuntive dal giorno successivo. A tariffe iniziali, dopo la paga
restano 14 dracme pubbliche. Se sei abitanti comprano un pane ciascuno a una
dracma, la tesoreria sale a 20 e restano 10 dracme nei borsellini. Il deposito
ha ceduto sei pani. Ogni trasferimento interno deve conservare il totale delle
monete, compresi fondi familiari, paghe riservate ed eredità accantonate.

### Verifiche e decisioni aperte

- Verificare che un aumento ai contadini lasci invariati gli altri mestieri
  e la paga già maturata. Salvare prima dell'alba e verificare al caricamento
  la tariffa prevista, i cambi di incarico e il saldo degli arretrati.
- Ripetere il ciclo con tesoreria vuota, nascite, pensionamenti, cambio di
  casa e salvataggio prima della paga. Verificare che nessuno perda il pasto
  ordinario per mancanza di denaro e che nessuna paga venga duplicata.
- Misurare dopo più periodi quanto denaro rimane fermo nei borsellini e
  quanto spesso il banco sospende le vendite per proteggere le scorte.
- Seguire un figlio fino alla formazione della sua famiglia. Verificare che
  la quota familiare non raddoppi, che due paghe nette da 3 dracme lascino in tutto
  3 dracme personali anche dopo un salvataggio e che la chiusura del fondo
  trasferisca il saldo una sola volta.
- Valutare la quota familiare e la spesa per il vestiario. Una possibile udienza
  riguarda la scelta fra aumentare le paghe e importare pietra per un'opera
  pubblica prima che la carovana riparta.

## Abbigliamento — La prima tunica

La prima filiera di beni durevoli sarà l'abbigliamento. Per la prova iniziale
proponiamo una tunica di lana di uso quotidiano. Ricette, prezzi, durata e
regole di acquisto sono ipotesi da verificare insieme.

### Dall'ovile al mercato

Il sovrano autorizza gli edifici, assegna gli addetti e decide quanto lavoro
destinare alla filiera. Gli abitanti curano il gregge, lavorano la lana,
trasportano le merci e acquistano i capi in autonomia.

| Edificio | Incarico | Produzione per ciclo |
|---|---|---|
| Ovile con pascolo | Pastore | La tosatura del gregge produce 2 unità di lana |
| Tessitoria | Tessitore | 2 unità di lana diventano 1 pezza di tessuto |
| Sartoria | Sarto | 1 pezza di tessuto diventa 1 tunica |

Per avviare la filiera bastano legno, pietra e terreno adatto. L'ovile
comprende il primo gregge e il pascolo lo alimenta senza consumare grano.
La tosatura si ripete dopo la ricrescita della lana. La tessitoria comprende
la filatura. Per ora il gregge si gestisce come gruppo.

Un trasportatore dedicato collega ovile, tessitoria, sartoria e deposito,
lasciando disponibile quello della filiera alimentare. Ogni laboratorio
trattiene il prodotto finché viene ritirato e sospende la produzione se
l'uscita è piena. Solo le tuniche consegnate al deposito sono in vendita al
banco pubblico. Il vestiario ha spazio separato dalle scorte alimentari.

### Chi compra e quando

- Tutti conservano gli abiti di base. La tunica di lana protegge dal freddo
  durante le attività all'aperto. Il registro distingue chi indossa una
  tunica in buono stato da chi ne cerca una.
- Per la prima prova una tunica costa **4 dracme** e dura **8 giorni di gioco**
  dalla consegna, pari a due cicli stagionali. Ogni persona può usare una
  sola tunica alla volta. Alla scadenza torna a indossare gli abiti di base.
- Il fondo familiare copre prima i minori e poi i pensionati. Gli adulti
  acquistano con i propri risparmi. I pensionati possono integrare con i
  propri risparmi se il fondo non basta. Un abitante che risparmia per una
  tunica accantona la quota a suo carico prima di spendere in pane extra, lasciando
  invariati i pasti ordinari.
- Il banco serve in ordine di attesa chi può pagare. Chi ha fondi insufficienti
  conserva il proprio turno senza bloccare gli altri. Al momento della vendita
  si versa la quota dovuta alla tesoreria, si scala un capo e si registra chi
  lo indossa. Nessun addebito anticipato o doppio acquisto fra due fondi.

### Decisione — Politiche per il vestiario invernale

Il sovrano può scegliere fra tre politiche in **Governo → Vestiario**.
Tutte sono disponibili insieme all'apertura del mercato interno. Per la prima
prova si parte dal mercato libero. Durata, importi e criteri sono provvisori.

- **Mercato libero.** Gli abitanti o le famiglie pagano il prezzo esposto
  senza sussidi, inclusi gli eventuali limiti decisi dal sovrano.
- **Sussidio invernale.** Chi dispone di meno del prezzo intero riceve uno
  sconto pari alla somma mancante, fino al 50% del prezzo. Per una tunica
  da 4 dracme, chi dispone di 3 ne paga 3. Chi dispone di 2 ne paga 2.
  Chi ha meno di 2 resta in attesa senza addebiti. Contano soltanto i fondi
  utilizzabili per quella persona secondo le regole familiari.
- **Distribuzione pubblica.** Chiunque sia privo di una tunica in buono
  stato riceve gratuitamente un capo disponibile, indipendentemente dal
  patrimonio. Anche con la tesoreria vuota si possono distribuire le scorte.

La scelta resta in vigore fino alla modifica. Sussidio e distribuzione si
applicano in autunno e inverno. In primavera ed estate vale il prezzo intero.
Prima della conferma mostrare il periodo di validità, i capi disponibili,
quante persone si possono vestire subito e gli incassi previsti.

Il banco applica la politica al momento della consegna. Cambiarla conserva
la fila e lascia invariati i capi già consegnati. Si serve in ordine di attesa
chi può coprire la propria quota, anche quando è zero. Se mancano tuniche,
le richieste restano aperte fino al rifornimento. Il registro distingue
l'attesa per mancanza di scorte da quella per fondi insufficienti.

Poiché il banco e le tuniche appartengono alla comunità, il sostegno riduce
gli incassi del banco. Registrare separatamente il denaro ricevuto e il
valore degli sconti. I salari della filiera sono già contabilizzati.

#### Prova del cambio di politica

In autunno tre persone in fila dispongono rispettivamente di 1, 3 e 4 dracme
personali. Con due tuniche da 4 dracme e il sussidio attivo, la seconda e la
terza ritirano i capi. Il banco incassa 7 dracme e registra 1 di sconto.
Passare alla distribuzione pubblica, salvare e ricaricare. Alla consegna
della terza tunica la prima persona la riceve conservando la sua dracma.
Verificare che gli incassi restino 7 e nessuno riceva due capi.

### Decisione — Abbigliamento e simulazione climatica

Gli indumenti proteggono la salute e aiutano a mantenere la produttività
durante il freddo. Il primo caso da provare è il lavoro invernale all'aperto.
I valori e le regole operative seguenti sono proposte da bilanciare.

Usare le [stagioni e previsioni esistenti](README.md#stagioni-e-meteo).
Ogni stagione dura un giorno. Le previsioni coprono 24 ore e si dividono
in intervalli di sei ore. In inverno nevica sempre dalle 06:00 alle 12:00
e può nevicare anche negli altri intervalli. In autunno **Stagioni e meteo**
mostra quanti addetti all'aperto arriveranno all'inverno senza protezione,
includendo i capi in scadenza. Il sovrano può potenziare la sartoria o
spostare temporaneamente alcuni lavoratori al coperto.

Per lasciare tempo alla produzione e al risparmio, provare gli effetti
dal primo inverno che inizia almeno otto giorni dopo l'apertura del mercato
interno con salari attivi. Mostrare la data in anticipo e conservarla anche
se il banco chiude. Le prime due ere mantengono le regole attuali.

#### Esposizione e recupero

- Ogni ora di gioco all'aperto in inverno accumula 1 punto di esposizione,
  oppure 2 sotto la neve. La tunica dimezza l'accumulo finché dura. Contano
  il luogo e il tempo effettivo, compresi i tragitti e le consegne notturne.
  Una tessitrice al telaio è al riparo, un trasportatore in viaggio è esposto.
- Al coperto, durante il riposo al falò o fuori dall'inverno si recuperano
  4 punti all'ora fino a zero. Il cambio di incarico o di abito conserva
  l'esposizione già maturata.
- Da 8 punti l'abitante ha freddo e il lavoro manuale all'aperto procede
  al 90% finché l'esposizione resta almeno a 8. Movimento, salario e crescita
  dei campi seguono le regole esistenti.
- A 16 punti compare un malessere temporaneo. Dopo l'eventuale consegna
  l'abitante cerca autonomamente riparo a casa o al falò fino a tornare
  sotto 8 punti. Se il deposito è pieno conserva il carico durante la pausa.
  Mantiene incarico, paga e progressi. Anche minori e pensionati cercano
  riparo. Il primo test esclude danni permanenti e mortalità da freddo.

Il [progetto sanitario](HEALTH_DESIGN.md) descrive il recupero assistito e le visite.
In **Abitanti** mostrare indumento, durata residua, stato di salute e causa
dell'eventuale rallentamento o riposo. Il sovrano deve poter distinguere
una squadra al riparo da una squadra che attende materiali.

#### Prova sotto la neve

Alle 06:00 due boscaioli partono da zero e restano all'aperto fino alle
12:00. Con gli abiti di base si raggiungono 8 punti alle 10:00 e 12 a
mezzogiorno. Con la tunica si arriva a 6 punti e si lavora a pieno ritmo.
Prolungare la prova fino al malessere e verificare rientro e ripresa.
Ripetere con una tunica che scade alle 09:00. A mezzogiorno l'esposizione
deve essere 9 anche salvando e ricaricando a metà turno o cambiando velocità.
La pausa della simulazione ferma esposizione, recupero e usura.

### Prima partita di prova

Con mercato libero, seguire una contadina con famiglia, senza risparmi e con aliquota uniforme
del 10%. Su 2 dracme lorde al giorno conserva 0,90 per sé. Dopo cinque paghe
può comprare una tunica e le restano 0,50 dracme. Verificare che il fondo
familiare possa intanto acquistare un capo per il figlio.

Con 40 abitanti e una durata di 8 giorni, vestire tutti richiede in media
5 tuniche al giorno a regime, oltre alla fornitura iniziale. Confrontare
questo fabbisogno con le consegne effettive prima di fissare tempi e capienze.
Distinguere chi aspetta per mancanza di capi da chi deve ancora risparmiare.
Provare anche un trasporto interrotto e un salvataggio prima dell'acquisto.
Controllare che la ripresa conservi carico, saldi, ordine di attesa e durata
residua dei capi già acquistati.

## Filiere successive — Dalla tavola alle botteghe

Completiamo la progettazione delle filiere economiche prima di passare alla
sanità. L'ordine e le ricette seguenti sono proposte per le prove. Ogni riga
indica un lotto. I prezzi sono in dracme per singolo prodotto finito.

### 1. Formaggio, olio, vino e miele

| Origine | Lavorazione | Prodotto e prezzo |
|---|---|---|
| Ovile, mungitura del gregge | Il casaro lavora 2 unità di latte nel caseificio | 2 porzioni di formaggio a 1 ciascuna |
| Oliveto, raccolta autunnale | Il frantoiano spreme 4 olive al frantoio | 2 dosi di olio a 1 ciascuna |
| Vigneto, vendemmia estiva | Il vignaiolo lavora 4 unità di uva in cantina e avvia la fermentazione | 2 porzioni di vino a 2 ciascuna |
| Apiario, raccolta primaverile ed estiva | L'apicoltore estrae il miele e recupera la cera da 2 favi | 2 porzioni di miele a 1 ciascuna e 1 cera per le botteghe |

**Prima prova con il formaggio.** Il sovrano autorizza il caseificio e
assegna un casaro. Nell'ovile sceglie se dare precedenza alla mungitura
o alla tosatura quando entrambe sono pronte. Ogni attività richiede tempo
al pastore e ha un proprio intervallo di recupero. Mungere lascia intatta
la lana. La produzione si ferma se manca spazio per il lotto successivo.

Il latte dura 2 minuti di simulazione dalla mungitura, anche in viaggio.
Il caseificio usa prima il latte più vecchio e verifica la scadenza all'avvio.
Il formaggio dura 8 minuti dalla fine della lavorazione. Per la prima prova
il granaio rallenta il deterioramento del formaggio depositato come per il
pane. Mostrare le perdite per scadenza separatamente per latte e formaggio.

**Colture stagionali.** I contadini curano oliveti e vigneti permanenti.
Il primo raccolto richiede almeno una stagione intera di crescita prima
della finestra utile. In cantina la fermentazione occupa un recipiente per
una stagione, durante la quale il vignaiolo può preparare il lotto successivo. Per la prova
le olive e l'uva durano un giorno dalla raccolta. Olio, vino, miele e cera
si conservano per l'intero ciclo stagionale di quattro giorni e oltre, senza
scadenza iniziale. Il banco mostra quando sarà possibile rifornirsi di nuovo.

**Acquisti a tavola.** Il mercato offre pane, formaggio, miele e olio come
alternative per un solo extra a persona al giorno. L'olio condisce un pasto
già assegnato. Il vino è disponibile solo agli adulti e occupa lo stesso
acquisto. A parità di accessibilità, preferire il prodotto consumato meno
di recente e poi il meno caro. I pasti ordinari mantengono le regole attuali.
Il pane in vendita resta nelle scorte comuni fino all'acquisto e mantiene
le riserve alimentari già previste. Gli altri extra restano nel deposito
delle botteghe, esclusi dalla stima di autonomia alimentare. In caso di fame
il banco sospende le vendite alimentari e destina al deposito comune il
formaggio disponibile, una razione per porzione, conservandone la scadenza.
Ogni porzione trasferita esce subito dalle merci vendibili.

### 2. Arredamento

| Bottega | Materiali e lavoro | Articolo e prezzo |
|---|---|---|
| Falegnameria | Il falegname usa 2 legni | 1 tavolo a 5 |
| Tessitoria | Il tessitore usa 2 pezze di tessuto | 1 tappeto a 6 |
| Bottega del vasaio | Il vasaio modella 2 argille e cuoce con 1 legno | 1 vaso decorativo a 4 |

La famiglia acquista dal fondo comune, fino a un articolo per tipo.
Chi non ha famiglia usa il borsellino. Gli oggetti appartengono agli
acquirenti e seguono il titolare in caso di trasloco. Per un fondo condiviso
il titolare è il genitore vivente più anziano. Mostrare gli oggetti nella
scheda della casa e il comfort nella scheda della famiglia. Cambiare casa
non genera un nuovo ordine. Per il primo test i raccoglitori di pietra possono
essere destinati a una cava di argilla. In assenza di una cava raggiungibile
il mercante deve poter importare argilla prima di proporre la bottega.

### 3. Cura personale

| Bottega | Materiali e lavoro | Articolo e prezzo |
|---|---|---|
| Saponeria | Il saponaio usa 1 olio e 1 cenere | 2 saponi a 1 ciascuno |
| Bottega del profumiere | Il profumiere usa 1 olio e 2 erbe aromatiche | 1 profumo a 3 |
| Bottega del profumiere | Il profumiere usa 1 olio, 1 cera e 1 erba aromatica | 1 unguento a 2 |

La carbonaia recupera 1 cenere per ciclo. Se il contenitore è pieno continua
a produrre carbone. I raccoglitori possono cercare erbe nei prati su incarico
del sovrano. Un sapone serve per due giorni, un profumo o un unguento per
un giorno. I due ultimi prodotti sono alternativi. Registrare l'utilizzo
nella scheda personale. Gli effetti sanitari restano da progettare.

### 4. Lusso

| Bottega | Materiali e lavoro | Articolo e prezzo |
|---|---|---|
| Bottega dell'orafo | L'orafo lavora 1 lingotto di rame | 1 bracciale a 8 |
| Bottega del vasaio | Il vasaio rifinisce 1 vaso del deposito con 1 rame grezzo e 1 legno | 1 ceramica pregiata a 10 |
| Sartoria | Il sarto usa 2 pezze di tessuto e 1 ornamento di rame | 1 abito ricamato a 12 |

L'orafo ricava 2 ornamenti da 1 lingotto di rame. Bracciale e abito sono
acquisti personali durevoli, uno per tipo. L'abito offre la stessa protezione
della tunica, occupa il suo posto e dura altrettanto. Si può scegliere
  al momento del rinnovo se il borsellino copre il prezzo intero. La distribuzione
pubblica riguarda soltanto le tuniche semplici. La ceramica pregiata è un
acquisto familiare. Per sostenere la domanda dopo i primi acquisti, il
sovrano può offrire alle carovane i prodotti finiti ancora nel deposito.

### Regole comuni e scelte del sovrano

- Aprire una filiera alla volta. Un nuovo mestiere parte da 3 dracme al
  giorno, modificabili in Governo. Ogni bottega lavora una ricetta per volta.
  Il sovrano sceglie le priorità e un limite di scorta per prodotto.
- Il trasportatore delle botteghe serve anche queste filiere. Permettere
  ulteriori addetti se la coda cresce. Dare precedenza ai lotti in scadenza
  senza sottrarre il trasportatore di mulino, forno e pollaio.
- Vendite e lavorazioni rispettano le riserve impostate
  per gli usi essenziali. Il sovrano può proteggere legno per le case,
  tessuti per le tuniche, rame per gli utensili e olio per la tavola.
  La riserva limita gli usi secondari anche quando la merce è già prenotata
  ma ancora da prelevare. Un lotto iniziato conserva i materiali consumati.
- Accantonare prima la quota per gli abiti necessari. Con il residuo gli
  abitanti scelgono fra gli altri beni. Per evitare che le piccole spese
  impediscano ogni acquisto durevole, il titolare può risparmiare in autonomia
  per un solo articolo alla volta, destinandogli metà del reddito residuo.
  Mostrare obiettivo e somma accantonata. Il denaro resta nel saldo del
  titolare fino all'acquisto. Nessun bene facoltativo acquistato a debito.
- Per ogni articolo mostrare scorte, vendite, richieste inevase per prezzo
  o disponibilità e tempo di lavoro impiegato. Separare gli incassi interni
  dalle esportazioni, che portano nuove monete in città.

### Prove prima di fissare costi e tempi

1. **Due prodotti dallo stesso gregge.** Confrontare due autunni con lo
   stesso villaggio e priorità invertite. Misurare latte scaduto, formaggi
   venduti e tuniche disponibili all'inizio dell'inverno. Salvare con latte
   in viaggio e verificare la scadenza alla ripresa.
2. **Olio conteso.** Con 6 dosi e una riserva di 4 per la tavola, le botteghe
   possono avviare al massimo due lotti da una dose in totale. Verificare
   il limite anche con ordini simultanei e dopo il caricamento.
3. **Risparmio familiare.** Seguire una famiglia fino al primo tavolo,
   trasferirla e controllare proprietà, saldo e assenza di ordini duplicati.
4. **Esportazione o consumo locale.** Con un solo lingotto riservato agli
   utensili, verificare che l'orafo attenda. Liberare la riserva, produrre
   un bracciale e controllare che banco e carovana non possano vendere
   due volte lo stesso pezzo.
