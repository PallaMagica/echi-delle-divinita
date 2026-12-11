# Disposizione automatica del villaggio

## Ricerca

- [WorldBox](https://store.steampowered.com/app/1206560/WorldBox__God_Simulator/) descrive città che si sviluppano autonomamente, ma non pubblica un algoritmo di disposizione. La soluzione seguente è una scelta progettuale per questo gioco, non una riproduzione di WorldBox.
- [Factorio FFF 317](https://factorio.com/blog/post/fff-317) descrive l'uso di A* per instradare unità fra ostacoli. La [documentazione ufficiale dei blueprint](https://wiki.factorio.com/Blueprint) descrive anche la rimozione di alberi e rocce prima della costruzione.
- La [Rule Tile di Unity](https://docs.unity3d.com/kr/6000.0/Manual/com.unity.2d.tilemap.extras.html) gestisce automaticamente le connessioni visive dei sentieri; il progetto contiene già `Path_RuleTile.asset` e una Tilemap `Path`.
- [Against the Storm](https://wiki.hoodedhorse.com/Against_the_Storm/Housing_Need) separa i posti disponibili dai [nuovi arrivi periodici](https://wiki.hoodedhorse.com/Against_the_Storm/Villager). Il ritmo scelto qui è specifico del prototipo.

## Algoritmo adottato

`AutomaticVillageLayout` cerca lotti di una cella partendo dalle vicinanze del
falo. Il fuoco occupa una cella, circondata da otto tile di sentiero a formare
un anello continuo. L'anello viene riservato alla fondazione e sgomberato e
disegnato nella normale preparazione della prima casa. Le case possono occupare
tutti i lati esterni all'anello; nessuna strada viene disegnata sotto il fuoco.
Quattro passaggi radiali rimangono liberi dalle case per non chiudere le uscite
dell'anello. I sentieri vengono disegnati lungo questi passaggi solo quando
servono ai collegamenti, senza generare una croce di strade sulla mappa iniziale.
Il deposito mantiene un accesso collegato al fuoco, riservato insieme ai sentieri.
Le impronte delle case non possono coprire questa rete, gli altri edifici o il deposito.

La prima ricerca usa un raggio di 12 celle. Soltanto se non trova un lotto valido
riprova con 24 e poi 32 celle; richiede sempre terreno caricato, adatto e collegabile.
La ricerca dei percorsi ha un margine di otto celle oltre il raggio dei lotti.
Ogni lotto considera quattro ingressi. Una mappa dei costi condivisa parte dal
fuoco e valuta tutti i candidati, favorendo le strade esistenti rispetto ai nuovi
percorsi e penalizzando gli ostacoli da rimuovere. Se il lotto taglia il proprio
percorso, una ricerca A* locale verifica un accesso alternativo; gli ingressi
successivi non vengono scartati solo perche un altro ingresso dello stesso lotto fallisce.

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
dalla sua singola cella di collisione. Se la posizione iniziale di un nuovo
abitante e stata occupata da una casa, l'arrivo avviene sulla cella libera del falo.

Il villaggio parte con tre abitanti senza case. Le prime tre case danno loro
riparo; i posti successivi consentono arrivi ogni 60 secondi di simulazione se
il cibo e sufficiente. La pianificazione automatica mantiene un solo cantiere
attivo e prepara un nuovo posto quando non ne rimangono liberi.

## Verifiche

- **Echi > Check Village Layout**: lotti su tutti i lati del fuoco, espansione
  oltre il raggio originale, quaranta lotti senza sovrapposizioni e collegamenti
  conservati al fuoco e al deposito. Registra i tempi dell'Editor in
  `Temp/village-layout-timings.txt`.
- **Echi > Check Village Expansion Play Loop**: prova la posizione (20.5, 8.5)
  segnalata nella scena IslandBiomeDemo e completa venti case con lavoratori,
  raccolta e sgombero reali. Dopo il tutorial ordina case oltre la domanda
  abitativa corrente, senza forniture debug, per verificare la costruzione.
- **Echi > Check Tutorial Play Loop**: conserva la prova normale di cinque case,
  progressione e continuita della sessione.
