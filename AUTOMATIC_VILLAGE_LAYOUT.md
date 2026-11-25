# Disposizione automatica del villaggio

## Ricerca

- [WorldBox](https://store.steampowered.com/app/1206560/WorldBox__God_Simulator/) descrive città che si sviluppano autonomamente, ma non pubblica un algoritmo di disposizione. La soluzione seguente è una scelta progettuale per questo gioco, non una riproduzione di WorldBox.
- [Factorio FFF 317](https://factorio.com/blog/post/fff-317) descrive l'uso di A* per instradare unità fra ostacoli. La [documentazione ufficiale dei blueprint](https://wiki.factorio.com/Blueprint) descrive anche la rimozione di alberi e rocce prima della costruzione.
- La [Rule Tile di Unity](https://docs.unity3d.com/kr/6000.0/Manual/com.unity.2d.tilemap.extras.html) gestisce automaticamente le connessioni visive dei sentieri; il progetto contiene già `Path_RuleTile.asset` e una Tilemap `Path`.
- [Against the Storm](https://wiki.hoodedhorse.com/Against_the_Storm/Housing_Need) separa i posti disponibili dai [nuovi arrivi periodici](https://wiki.hoodedhorse.com/Against_the_Storm/Villager). Il ritmo scelto qui è specifico del prototipo.

## Algoritmo adottato

`AutomaticVillageLayout` enumera lotti di 2×2 celle entro 12 celle dal falò. Scarta subito terreno non generato, biomi inadatti, edifici esistenti, deposito e nucleo del falò. Valuta quattro ingressi per lotto e sceglie i candidati con minori distanze e costi di sgombero. Su questi esegue A* ortogonale verso un punto comune a due celle dal falò: il nucleo 3×3 attorno al fuoco resta privo di sentiero, mentre le celle di sentiero esistenti costano meno e alberi e decorazioni rimovibili costano di più. Il punteggio finale comprende costo del percorso e ostacoli. Ordinamento e tie break stabili rendono la scelta ripetibile a parità di mappa.

Il piano contiene impronta, ingresso, celle del percorso e oggetti da sgomberare. Ogni ordine crea un proprio `ConstructionSite`: le impronte e i sentieri pianificati sono riservati subito, così le case successive non possono coprirli. Il renderer del cantiere resta nascosto durante la preparazione. I costruttori abbattono gli alberi con le riserve di `TreeResource` e rimuovono le altre decorazioni tramite `InfiniteBiomeWorld.TryClearDecoration`. La mappa conserva le celle sgomberate anche dopo lo streaming dei chunk. Solo quando tutti gli ostacoli sono spariti il cantiere compare, il sentiero viene disegnato con `Path_RuleTile` e il costruttore può consumare il legno e costruire.

La ricerca del percorso costruisce una sola mappa di costi dal punto comune vicino al falò e riusa le distanze per valutare tutti i lotti. La passabilità delle celle viene memorizzata durante il singolo ordine. Una ricerca A* locale è necessaria solo quando un lotto taglia il proprio percorso precalcolato, con un limite di 12 tentativi per mantenere reattivo il clic.

La UI permette di ordinare più case, anche con più cantieri attivi se il deposito ha legno sufficiente per tutti gli ordini non ancora avviati. Ogni casa completata aggiunge un posto: la prima accoglie subito un abitante, poi arriva al massimo un abitante ogni 60 secondi se esiste spazio. La UI mostra separatamente abitanti e posti. La crescita è intenzionalmente lenta finché i lavori disponibili sono solo raccolta e costruzione. Nuovi tipi di edificio potranno riusare la ricerca dei lotti definendo impronta, ingresso e vincoli specifici.
