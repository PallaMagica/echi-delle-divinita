# Direzione artistica — Echi delle Divinità

## Scopo e identità

Questo documento definisce la base visiva per prototipi e asset futuri. Il riferimento di genere è *WorldBox – God Simulator*: mondo a celle visto dall’alto, scala contenuta e molti elementi leggibili insieme. L’ispirazione riguarda soltanto queste qualità generali. Sagome, palette, icone, interfaccia, biomi e asset di Echi delle Divinità devono avere un’identità originale e non riutilizzare design o asset di altri giochi.

L’identità proposta è quella di un mondo mitico, colorato e vivo, osservato da una divinità. La natura comunica abbondanza e varietà; gli insediamenti sono caldi e riconoscibili; i poteri divini usano forme concentriche, anelli incompleti e brevi onde visive che richiamano il tema degli “echi”.

## Principi visivi

1. **Leggibilità prima del dettaglio.** Ogni elemento deve essere riconoscibile dalla sagoma e dal valore tonale prima che dai dettagli interni.
2. **Scala piccola e coerente.** Terreno, personaggi, edifici e risorse condividono una griglia di riferimento di 16 pixel.
3. **Mondo ricco, terreno quieto.** Fiori, rocce e ciuffi d’erba aggiungono varietà, ma hanno meno contrasto degli abitanti, degli edifici interattivi e delle minacce.
4. **Top-down quasi verticale.** Mostrare soprattutto la pianta di oggetti e personaggi, con un leggero volume sui tetti e sulle chiome. Evitare prospettiva obliqua marcata.
5. **Luce coerente.** Luce dall’alto a sinistra, ombre brevi e colorate. Evitare il nero puro e ombre molto estese.
6. **Informazioni non affidate solo al colore.** Ruoli, pericoli e stati devono distinguersi anche per sagoma, posizione, animazione o icona.

## Griglia, sprite e scala

Le dimensioni sotto sono valori iniziali per il prototipo, non limiti assoluti. Le impronte logiche degli oggetti e le loro dimensioni visive possono differire: un albero può avere il tronco su una cella e la chioma estesa sulle celle vicine.

| Elemento | Dimensione iniziale | Regole |
|---|---:|---|
| Cella e tile terreno | 16×16 px | Un tile base occupa 1×1 unità Unity con 16 Pixels Per Unit (PPU). |
| Dettaglio secondario | 8×8 px | Usarlo per piccoli fiori, ciottoli e accenti; non per informazioni indispensabili. |
| Abitante | 12×16 o 16×16 px | Sagoma compatta; pivot ai piedi; pochi colori e nessun dettaglio facciale minuto. |
| Risorsa piccola | 8×8 o 16×16 px | Deve distinguersi dal terreno anche quando è vicino a decorazioni. |
| Albero | 24×24 o 32×32 px | Chioma oltre la cella, tronco e pivot alla base; specie differenziate dalla forma. |
| Edificio piccolo | 16×16 o 24×24 px | Impronta logica 1×1 o 1×2 celle; tetto e ingresso leggibili dall’alto. |
| Edificio standard | 32×32 px | Impronta tipica 2×2 celle; pivot alla base per l’ordinamento. |
| Edificio grande | 48×48 px o multipli di 16 | Impronta e area occupata dichiarate separatamente dallo sprite. |

Preferire dimensioni multiple di 8 o 16. Gli sprite che superano la propria cella devono avere margini e pivot coerenti, così da non coprire informazioni importanti nelle celle vicine.

## Palette iniziale

Usare in genere 3–5 colori principali per elemento, oltre a trasparenza. Le tinte di contorno e ombra sono colorate; oro e luce divina sono accenti rari.

| Gruppo | Colore | HEX | Uso |
|---|---|---|---|
| Inchiostro | Ombra profonda | `#282536` | Contorni selettivi e ombre più scure. |
| Inchiostro | Ombra fredda | `#414052` | Contorni morbidi, cavità e ombre secondarie. |
| Pietra | Pietra scura | `#665656` | Rocce, muri e dettagli architettonici. |
| Pietra | Pietra chiara | `#A08A72` | Blocchi illuminati e sentieri. |
| Luce calda | Avorio solare | `#E2BE88` | Pareti, sabbia chiara e punti di luce ambientale. |
| Prato | Verde ombra | `#3C654C` | Erba scura, bordi e base delle chiome. |
| Prato | Verde base | `#63905A` | Terreno erboso principale. |
| Prato | Verde luce | `#A7B96A` | Ciuffi, erba illuminata e variazioni del prato. |
| Terra | Terra rossa | `#A45D45` | Suolo arido, tegole e terreno smosso. |
| Terra | Argilla | `#D38358` | Mattoni, tetti e accenti caldi. |
| Materiali | Legno | `#704B39` | Travi, tronchi, porte e utensili. |
| Acqua | Blu profondo | `#28586D` | Acque profonde e ombre fredde. |
| Acqua | Turchese base | `#438B91` | Acqua leggibile a distanza. |
| Acqua | Schiuma chiara | `#8BC5AA` | Rive, onde e riflessi. |
| Divino | Oro | `#F2C65D` | Selezioni, obiettivi e poteri; usare con parsimonia. |
| Divino | Luce divina | `#FFE7A0` | Nuclei luminosi e segnali di massima importanza. |
| Accento | Fiore corallo | `#C75F68` | Fiori, tessuti e piccoli segnali caldi. |
| Accento | Viola rituale | `#826AA1` | Templi, reliquie e magia non urgente. |

La palette è un punto di partenza. Nuovi colori vanno aggiunti a un gruppo e a un uso preciso, evitando variazioni casuali tra sprite simili.

## Personaggi

- Disegnare gli abitanti come sagome compatte: testa/copricapo, torso e piedi devono restare separabili a colpo d’occhio.
- Distinguere ruoli con uno o due segnali grandi — per esempio utensile, copricapo o colore dominante — senza cambiare la struttura base del personaggio.
- Lasciare i dettagli minuti alla vista ravvicinata. Alla vista villaggio, conservare soprattutto postura, colore e indicatore dell’attività.
- Usare pivot ai piedi e animazioni contenute: idle iniziale di 2–4 frame, camminata di 4 frame per direzione. Aggiungere animazioni di lavoro quando chiariscono davvero il compito.

## Edifici, alberi e risorse

- **Edifici:** tetto come forma principale, ingresso o lato funzionale visibile dall’alto; famiglie di materiali coerenti in legno, pietra e argilla. Funzioni diverse devono avere silhouette distinguibili anche senza colore.
- **Alberi:** variare la sagoma della chioma per specie e bioma; mantenere visibili tronco, ombra e punto di raccolta. Evitare chiome tutte circolari con sole variazioni cromatiche.
- **Risorse:** usare forme semplici e icone ambientali chiare (legna, pietra, cibo). Le risorse raccoglibili devono contrastare più delle decorazioni.
- **Decorazioni:** fiori, cespugli e ciottoli arricchiscono il terreno ma non devono sembrare risorse, ostacoli o minacce.

## Terreni e biomi

Ogni bioma ha un colore base, una variante d’ombra, una variante di luce e pochi dettagli riconoscibili. Le transizioni tra terreni devono evitare bordi geometrici ripetuti troppo evidenti.

| Bioma iniziale | Base e variazioni | Elementi distintivi |
|---|---|---|
| Prateria | Verdi del gruppo Prato | Fiori corallo, erba alta, rocce sparse. |
| Bosco | Verdi più scuri, legno caldo | Chiome di specie diverse, tronchi e sottobosco. |
| Costa | Turchesi e schiuma chiara con terra/sabbia | Riva irregolare, ciottoli e vegetazione costiera. |
| Roccioso | Pietre scure e chiare, terra rossa | Massi e sentieri; vegetazione meno contrastata. |
| Palude (fase successiva) | Acqua profonda, verdi freddi e viola rituale | Pozze, canneti e macchie di terreno umido. |

Il set iniziale può limitarsi a prateria, bosco, costa e roccioso; gli altri biomi sono estensioni della palette, non requisiti per la prima scena di prova.

## Zoom e leggibilità

La vista del villaggio è il riferimento principale per il gameplay. Il giocatore deve leggere le attività della comunità e individuare pericoli senza selezionare ogni abitante.

Come primo target da prototipare, usare una reference resolution di **640×360** e PPU **16**, che corrispondono a circa 40×22 celle alla vista base. Provare tre livelli di densità, misurati in dimensione apparente della cella nel frame di riferimento:

| Vista | Cella apparente | Celle visibili indicative | Priorità informativa |
|---|---:|---:|---|
| Ravvicinata | 32×32 px | 20×11 | Ruolo, posa, utensile e azione del singolo abitante. |
| Villaggio | 16×16 px | 40×22 | Edifici, flussi di lavoro, risorse e stato degli abitanti. |
| Mappa | 8×8 px | 80×45 | Biomi, distribuzione, minacce e indicatori aggregati. |

Questi sono target di inquadratura, da verificare con la Pixel Perfect Camera e con le risoluzioni effettive: lo zoom deve essere testato per evitare pixel instabili o dettagli che spariscono. A zoom mappa non richiedere il riconoscimento di volti o utensili; mantenere invece visibili sagome, segnali di minaccia e indicatori aggregati selezionabili.

Verificare la leggibilità con scene sparse e affollate, con 12, 24, 48 e 96 abitanti come carichi di prova (non obiettivi di popolazione). Controllare sovrapposizioni tra alberi, edifici e personaggi, selezione, movimento e una risoluzione inferiore. Elementi interattivi e minacce devono avere contrasto superiore a terreno e decorazioni, e non dipendere soltanto dalla tonalità.

## Specifiche tecniche Unity

**Configurazione verificata:** il progetto usa Unity 6000.3.28f1 e URP 2D. Il manifest contiene Tilemap e gli strumenti 2D; al momento della stesura non dichiara `com.unity.2d.pixel-perfect`.

**Configurazione proposta per il prototipo:**

- Uniformare gli sprite a **16 PPU** e impostare l’Asset PPU della Pixel Perfect Camera allo stesso valore.
- Provare reference resolution **640×360**, adatta alla griglia proposta. Valutare eventuali risoluzioni alternative se cambiano densità, aspect ratio target o dimensioni minime dell’interfaccia.
- Valutare l’aggiunta del package ufficiale **2D Pixel Perfect** compatibile con l’Editor 6000.3 prima di costruire la camera definitiva; non è attualmente nel manifest.
- Per texture pixel art impostare **Filter Mode: Point**, **Compression: None**, **Generate Mip Maps: Off** e una modalità Wrap coerente con l’asset (Clamp per sprite singoli; Repeat solo per texture progettate per tiling).
- Usare Tilemap per il terreno a celle. Tenere pivot e sorting dei personaggi, alberi ed edifici ancorati alla base; separare layer del terreno, entità, effetti divini e UI.
- Provare livelli di zoom stabili e controllati; scegliere crop/letterbox in base ai formati schermo supportati. Validare movimento e transizioni per rilevare shimmer, sfocatura o sfarfallio prima di fissare i parametri.

Le impostazioni sono raccomandazioni, non sono state applicate al progetto. La [documentazione Unity 2D Pixel Perfect](https://docs.unity3d.com/ja/6000.0/Manual/com.unity.2d.pixel-perfect.html) descrive la Pixel Perfect Camera, il valore Asset PPU e la reference resolution; la versione corretta del package va comunque verificata per l’Editor effettivamente usato. Per il filtro Point e le impostazioni di import vedere la [documentazione Unity per l’import delle texture Sprite](https://docs.unity3d.com/ja/current/Manual/texture-type-sprite.html).

## Struttura proposta degli asset

```text
Game/Assets/Art/
  Palettes/
  Terrain/
    Tilesets/
    Biomes/
      Meadow/
      Forest/
      Coast/
      Rocky/
    Transitions/
    Decorations/
  Characters/
    Villagers/
      Sprites/
      Animations/
      Portraits/
    Creatures/
  Buildings/
    Houses/
    Production/
    Storage/
    Defense/
    Shrines/
  Resources/
  Effects/
    Divine/
    Weather/
    Combat/
  UI/
    Icons/
    Frames/
    Fonts/
  Atlases/
```

Conservare sorgenti di lavoro, brief e output AI grezzi fuori da `Assets/`, per esempio in `Game/ArtSource/`; solo asset approvati e pronti per il gioco entrano in `Assets/Art/`. Lasciare che Unity generi e mantenga i file `.meta` accanto agli asset.

## Coerenza degli asset generati con AI

Ogni generazione parte da un brief comune che dichiara: soggetto originale, vista quasi verticale, dimensioni esatte in pixel, griglia, PPU, palette HEX consentita, luce dall’alto a sinistra, quantità di colori, contorno, pivot, trasparenza e uso nel gioco. Non chiedere asset che imitino uno specifico gioco; usare la direzione artistica di questo documento come riferimento generale.

Trattare l’output AI come bozza: rifinire manualmente la griglia, ridurre i colori alla palette, rimuovere antialiasing e pixel semitrasparenti indesiderati, correggere contorni e pivot, e controllare i bordi dei tile ripetibili. Conservare prompt e sorgenti di lavoro in `Game/ArtSource/` per la tracciabilità; dare ai file finali nomi coerenti come `villager_gatherer_idle_v001.png`. Verificare ogni sprite nella scena di prova ai tre zoom e insieme agli asset già approvati prima di considerarlo definitivo.

## Prima scena di prova

Creare in seguito una scena separata, per esempio `Game/Assets/Scenes/ArtSandbox.unity`, senza modificare `SampleScene`. Popolarla con:

1. Una Tilemap di terreno 40×22 celle con prateria, costa, bosco, roccia e almeno due transizioni.
2. Un piccolo gruppo di abitanti, alcuni edifici 1×1 e 2×2, alberi di due silhouette, risorse e decorazioni.
3. Una camera ortografica con Pixel Perfect Camera, se il package viene aggiunto, e controlli che passino tra i target ravvicinato, villaggio e mappa.
4. Una zona affollata con personaggi sovrapposti a chiome/edifici e alcuni indicatori di stato o minaccia.
5. Una verifica a 640×360 di riferimento e a una risoluzione inferiore, controllando silhouette, contrasto, pixel shimmer, transizioni terreno e leggibilità di elementi interattivi.

La scena serve a scegliere le dimensioni e lo zoom effettivi prima di produrre grandi quantità di asset; non è stata creata né modificata come parte di questo documento.
