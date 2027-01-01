# Disposizione automatica del villaggio

## Ricerca

- [WorldBox](https://store.steampowered.com/app/1206560/WorldBox__God_Simulator/) descrive città che si sviluppano autonomamente, ma non pubblica un algoritmo di disposizione. La soluzione seguente è una scelta progettuale per questo gioco, non una riproduzione di WorldBox.
- [Factorio FFF 317](https://factorio.com/blog/post/fff-317) descrive l'uso di A* per instradare unità fra ostacoli. La [documentazione ufficiale dei blueprint](https://wiki.factorio.com/Blueprint) descrive anche la rimozione di alberi e rocce prima della costruzione.
- La [Rule Tile di Unity](https://docs.unity3d.com/kr/6000.0/Manual/com.unity.2d.tilemap.extras.html) gestisce automaticamente le connessioni visive dei sentieri; il progetto contiene già `Path_RuleTile.asset` e una Tilemap `Path`.
- [Against the Storm](https://wiki.hoodedhorse.com/Against_the_Storm/Housing_Need) separa i posti disponibili dai [nuovi arrivi periodici](https://wiki.hoodedhorse.com/Against_the_Storm/Villager). Il ritmo scelto qui è specifico del prototipo.

La crescita incrementale e il punteggio di attrazione/repulsione si ispirano a
[Procedural Generation of Villages on Arbitrary Terrains](https://perso.liris.cnrs.fr/egalin/Articles/2012-villages.pdf).
La separazione minima riprende il principio del [Poisson disk sampling](https://www.cs.ubc.ca/~rbridson/docs/bridson-siggraph07-poissondisk.pdf):
qui i candidati restano sulla griglia del gioco; non viene eseguito il generatore
continuo completo ne la generazione 3D dei lavori citati.

## Algoritmo adottato

`AutomaticVillageLayout` cerca lotti di una cella partendo dalle vicinanze del
falo. Il fuoco occupa una cella, circondata da otto tile di sentiero a formare
un anello continuo. L'anello viene riservato alla fondazione e sgomberato e
disegnato nella normale preparazione della prima casa. Le case possono occupare
tutti i lati esterni all'anello; nessuna strada viene disegnata sotto il fuoco.
La posizione di ogni casa rispetta una distanza minima di due celle dai centri
vicini, anche in diagonale. Lo spazio libero resta percorribile e non aumenta
la collisione della casa. Un punteggio locale combina distanza preferita dai
vicini, penalita per l'affollamento, costo degli ostacoli e variazioni legate al
seed. Il punteggio valuta un intorno fisso di nove celle per lato, senza scorrere
tutte le abitazioni del regno. La distanza preferita varia fra circa 2.5 e 3.5
celle in diverse zone; questi sono valori iniziali di taratura.

I raggi disponibili sono 12, 24 e 32 celle. Dalla seconda era la ricerca può
partire da un raggio maggiore per includere il nucleo attivo o la filiera più
vicina. La scelta esplicita di zona usa sempre il raggio massimo. Il sistema richiede sempre terreno caricato, adatto e collegabile.
La ricerca dei percorsi ha un margine di otto celle oltre il raggio dei lotti.
La rete connessa all'anello alimenta una mappa dei costi condivisa: ogni nuovo
sentiero si aggancia alla rete esistente. Solo gli ingressi migliori passano a
una ricerca A* locale che considera anche la direzione e penalizza le svolte
inutili. Il lavoro per raggio e limitato a 64 controlli di accessibilita e 32
ricerche locali, ciascuna con al massimo 2048 estrazioni dalla coda.

Non esistono quattro assi rettilinei su cui e vietato costruire. Prima di
approvare un lotto, un controllo topologico verifica che tutti i suoi vicini
precedentemente raggiungibili restino collegati senza attraversare la casa.
Questo impedisce di chiudere strettoie naturali e mantiene accessibile il terreno
per le espansioni future. Il collegamento al deposito viene protetto separatamente.

## Pianificazione dalla seconda era

Per ogni ordine, `VillagePlanning` ricostruisce i nuclei dall’ordine dei
cantieri salvati. Una casa oltre cinque celle su uno degli assi rispetto alla
prima del gruppo apre un nuovo nucleo, così come la nona casa. La posizione
preferita del nucleo successivo è a otto celle dal precedente. Non serve
salvare confini e le strutture esistenti conservano la propria posizione.

Una visita in ampiezza a partire dagli ingressi o dai bordi dei campi
stima la distanza in passi sulle celle collegabili prima della costruzione.
Considera anche i tratti sgomberabili. Per ogni gruppo di sorgenti conta
solo la più vicina. L’ingresso della prima casa attira le successive,
mentre fonderie, carbonaie, forge e cave di argilla le allontanano.

I lotti affacciati sulla rete e quelli che ne prolungano i lati hanno
precedenza. Dai tre edifici residenziali si cerca un lotto accessibile
vicino alla prima casa se manca un servizio nel raggio del nucleo. Il
punteggio scoraggia la sua occupazione, la costruzione immediatamente
adiacente e gli attraversamenti. La riserva si ricalcola a ogni ordine e
non impedisce di tracciare un campo o di usare l’ultimo lotto disponibile.

Per gli interventi sulle strade, una visita dall’anello assegna a ciascun
ingresso un percorso minimo sulla rete preparata. Sommando gli ingressi
dalle estremità verso la piazza si stimano le vie più utilizzate.
`VillageRoads` aggiorna la stima alla prima richiesta di lavori dopo una
nuova posa. Le priorità sono indipendenti dal materiale della strada.

## Preparazione del cantiere

La percorribilita viene memorizzata per il singolo ordine, anche fra i raggi
successivi. L'idoneita dei biomi resta in una cache della sessione con chiave debole
al mondo: evita di ricalcolare il rumore per ogni casa e viene liberata insieme
al mondo. La presenza dei tile caricati viene ricontrollata a ogni nuovo ordine.
Il pianificatore non dipinge strade, non crea risorse e non cambia la mappa.

Ogni piano contiene impronta, ingresso, sentieri e ostacoli da sgomberare.
Il cantiere occupa una cella e rimane nascosto durante lo sgombero. Solo dopo la rimozione degli
ostacoli compaiono cantiere e sentieri; un costruttore raggiunge una cella libera
accanto al lotto, spende quattro legni e completa la casa. La generazione usa
sempre gli sprite e i Rule Tile esistenti, con il canvas visivo della casa distinto
dalla sua singola cella di collisione. Lo sprite e un oggetto figlio: a costruzione
completata riceve uno sfalsamento fisso di uno o due pixel su griglia 16 PPU,
determinato dalle coordinate del lotto e dal seed del mondo. Il lotto, i punti
di lavoro e le collisioni non si spostano. Se la posizione iniziale di un nuovo
abitante e stata occupata da una casa, l'arrivo avviene sulla cella libera del falo.

Il villaggio parte con tre abitanti senza case. Le prime tre case danno loro
riparo; i posti successivi consentono arrivi ogni 60 secondi di simulazione se
il cibo e sufficiente. La pianificazione automatica mantiene un solo cantiere
attivo e prepara un nuovo posto quando non ne rimangono liberi.

## Verifiche

- **Echi > Check Village Layout**: lotti su tutti i lati del fuoco, espansione
  oltre il raggio originale, ripetibilita dei seed, sfalsamenti in pixel interi, distanze minime, strettoie,
  quaranta lotti senza sovrapposizioni e collegamenti
  conservati al fuoco e al deposito. Registra i tempi dell'Editor in
  `Temp/village-layout-timings.txt`.
- **Echi > Check Village Expansion Play Loop**: prova la posizione (20.5, 8.5)
  segnalata nella scena IslandBiomeDemo e completa venti case con lavoratori,
  raccolta e sgombero reali. Dopo il tutorial ordina case oltre la domanda
  abitativa corrente, senza forniture debug, per verificare la costruzione.
- **Echi > Check Tutorial Play Loop**: conserva la prova normale di cinque case,
  progressione e continuita della sessione.
