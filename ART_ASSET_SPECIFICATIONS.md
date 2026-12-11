# Specifiche asset — Forest Asset Pack 01

## Scopo

Questo è il primo pacchetto grafico per una sandbox di prateria e bosco. Le specifiche definiscono solo contenuti e import: non generano sprite né modificano scene. Tutti i soggetti devono essere originali e seguire [ART_DIRECTION.md](ART_DIRECTION.md).

## Griglia e regole comuni

- **Cella/tile:** 16×16 px.
- **Scala Unity:** 16 Pixels Per Unit; 1 cella = 1 unità Unity.
- **Stile:** pixel duri, nessun antialiasing, nessuna sfumatura, nessun rumore casuale. Contorno scuro selettivo, non una cornice obbligatoria su ogni pixel.
- **Colori:** 2–4 colori opachi per asset (massimo 5 per edificio), selezionati dalla palette sotto. Trasparenza solo fuori dalla sagoma; niente pixel semitrasparenti sui bordi.
- **Zoom:** la camera ingrandisce o riduce gli stessi pixel. Non esistono una versione “close-up” dettagliata e una versione mappa semplificata dello stesso asset.
- **Orientamento:** vista quasi verticale; luce convenzionale dall'alto a sinistra.
- **Pivot:** terreno centrato nella cella; alberi, abitanti, casa e deposito bottom-center sul contatto col terreno. Separare ingombro logico e canvas visivo.
- **Import texture:** Texture Type Sprite, Filter Mode Point, Compression None, mipmap Off, 16 PPU. Tiles: pivot center. Entità e edifici: pivot bottom-center. Disattivare il trimming automatico quando altera allineamento o pivot. Lasciare a Unity i file `.meta`.

## Palette del pacchetto

Ogni asset usa un sottoinsieme, non tutta la palette.

| Funzione | Colori ammessi |
|---|---|
| Contorno/ombra | `#282536`, `#414052` |
| Prato | `#3C654C` ombra, `#63905A` base, `#A7B96A` luce |
| Terra | `#A45D45` base, `#D38358` luce |
| Tronco/struttura in legno | `#704B39`, con ombra `#282536` |
| Pietra | `#665656` ombra, `#A08A72` luce |
| Accenti rari | `#C75F68` fiore/capo; `#E2BE88` luce calda |

Non introdurre colori fuori elenco per differenziare le varianti. La varietà deve derivare soprattutto dalla sagoma e dalla disposizione dei pixel.

## Elenco asset e specifiche

### Erba, terra e transizioni

| Asset | Dimensione e quantità | Silhouette/variazioni |
|---|---|---|
| Erba base | tile 16×16; 1 base + 4 varianti | Base quasi uniforme; varianti con un singolo ciuffo, due pixel di fiore, una coppia di sassolini o una macchia d'erba scura. Non affollare più di una variante decorativa per cella. |
| Terra battuta | tile 16×16; 1 base + 3 varianti | Base terracotta; variazioni con pochi pixel più chiari/scuri, una traccia di passaggio o due sassolini. Nessun pattern diagonale ripetuto evidente. |
| Transizione erba-terra | 9 tile da 16×16 | Centro e otto posizioni di bordo/angolo per costruire chiazze irregolari. Tenere il bordo semplice e non usare contorni scuri continui. |

Per i tile ripetibili i bordi opposti devono combaciare senza cuciture. Variare la distribuzione, non il numero di colori: massimo 3 per tile base e 4 per una variante con fiore.

### Alberi del bosco

| Tipo | Canvas | Impronta e palette | Variazioni |
|---|---:|---|---|
| Albero a chioma larga | 24×24 px | Ingombro logico 1 cella; tronco visibile in basso; 3–4 colori del gruppo prato/legno | 2 profili: chioma larga e chioma spostata di un pixel. |
| Cipresso | 16×32 px | Ingombro logico 1 cella; profilo stretto; 3–4 colori | 2 altezze di chioma entro il canvas. |
| Conifera compatta | 24×24 px | Ingombro logico 1 cella; 3–4 colori | 2 profili a gradini, con pochi scalini ampi. |

Le tre specie si distinguono dalla silhouette anche in monocromia. Non aggiungere aghi, frutti o texture di corteccia inferiori a 2 pixel. Il pivot coincide con il centro del tronco alla base.

### Rocce

| Tipo | Canvas | Quantità e resa |
|---|---:|---|
| Ciottolo | 8×8 px | 3 sagome asimmetriche; 2 colori, massimo 3. |
| Masso piccolo | 16×12 px | 3 sagome; 2–3 colori pietra; un solo blocco di luce in alto a sinistra. |

La roccia deve contrastare con il terreno, ma restare meno vistosa di una risorsa selezionabile. Nessuna texture puntinata.

### Abitanti

- Canvas di ogni frame: **16×16 px**, allineato alla cella.
- Sagoma dipinta: **4–7 px di larghezza e 6–10 px di altezza**; piedi sul bordo inferiore del canvas, pivot bottom-center.
- Palette: 2–3 colori per personaggio, contorno solo dove serve a separare la figura dal terreno.
- Vietati occhi, bocca, naso, rughe, cuciture e dettagli facciali di qualsiasi dimensione.
- Definire 3 silhouette di ruolo: abitante base (6–8 px), raccoglitore (7–9 px con un singolo accento/utensile da 1–2 px), costruttore (8–10 px con un segno compatto da 1–2 px). La figura resta minuscola; se il segno non è leggibile alla vista villaggio, comunicarlo con la UI invece di allargare o arricchire la figura.
- Preparare 3 varianti cromatiche d'abito usando colori già ammessi, non ulteriori forme facciali o ornamentali.
- Per il prototipo: idle 2 frame e camminata 4 frame. Il ciclo può muovere braccia o piedi di pochi pixel; la testa non riceve dettagli. Stessa sagoma base tra ruoli, con un solo segnale di mestiere.

### Casa

- **Canvas:** 24×24 px, centrato su impronta logica di una cella. Il canvas approvato resta a 16 PPU: la sporgenza visiva del tetto non aggiunge collisioni o celle riservate.
- **Posizionamento nel villaggio:** lotto logico centrato; sprite figlio sfalsato di 1–2 pixel interi, stabile con il seed. Almeno due celle fra i centri delle case evitano sovrapposizioni anche con lo sfalsamento massimo. Nessuna rotazione, interpolazione o modifica della scala dei pixel.
- **Forma:** un tetto semplice come massa principale, un lato/ingresso suggerito con 1–2 pixel, base d'ombra contenuta.
- **Palette:** massimo 4 colori: argilla, pietra o legno, ombra e luce opzionale.
- **Varianti:** 2 colori del tetto, mantenendo invariati forma e impronta. Niente finestre a singolo pixel ripetute o decorazioni minute.
- **Pivot:** bottom-center alla base dell'edificio.

### Deposito

- **Canvas:** 24×16 px, impronta logica 2×1 celle.
- **Forma:** sagoma bassa di tettoia o piattaforma; rendere visibile una pila di legna o casse tramite 2–3 masse, non oggetti minuti separati.
- **Palette:** 3–4 colori legno/ombra; un pixel di accento può indicare la risorsa immagazzinata.
- **Varianti:** 2 disposizioni grandi della pila; stessa sagoma esterna e stesso pivot bottom-center.

## Organizzazione proposta in `Game/Assets/`

```text
Game/Assets/Art/
  Palettes/
    EchiCorePalette.png (solo se serve una palette indicizzata di lavoro)
  Terrain/
    ForestPack01/
      Grass/
      Soil/
      Transitions/
  Nature/
    Trees/Forest/
  Props/
    Rocks/
  Characters/
    Villagers/
      Sprites/
      Animations/
  Buildings/
    Houses/
    Storage/
  Resources/
  Effects/
  Editor/ (utility di import, solo se necessaria)
```

Le cartelle contengono solo asset approvati per Unity. Prompt, brief, sorgenti di lavoro e output AI grezzi restano fuori da `Assets/`. Usare nomi descrittivi e consistenti, per esempio `tile_grass_base.png`, `tree_cypress_a.png`, `villager_gatherer_walk.png` e `building_house_a.png`.

## Controllo di coerenza per asset AI

Per ogni elemento generato conservare una scheda con nome, soggetto originale, dimensioni canvas, altezza/larghezza della sagoma, palette HEX autorizzata, numero massimo di colori, pivot e funzione in gioco. Il prompt deve chiedere pixel art originale, vista quasi verticale, risoluzione esatta, palette piatta e assenza di dettagli facciali; non deve richiamare asset o personaggi di altri giochi.

Prima dell'import:

1. Ridimensionare o ridisegnare sulla griglia esatta; non accettare scaling con interpolazione.
2. Rimuovere antialiasing, semitrasparenze, colori fuori palette, gradienti e rumore.
3. Controllare il conteggio pixel degli abitanti: figura alta 6–10 px e volto completamente privo di dettagli.
4. Confrontare silhouette e densità con gli asset approvati, non solo le tinte.
5. Provare il file a vista mappa, villaggio e ravvicinata: la vista ravvicinata deve mostrare gli stessi pixel ingranditi, senza richiedere micro-dettagli.

## Verifica nella scena di prova

Usare una scena sandbox separata, non modificare `SampleScene` o altre scene esistenti. Allestire una Tilemap di 40×22 celle con erba, terra, una transizione, alberi, rocce, una casa, un deposito e 12/48/96 abitanti per verificare la densità. Provare una vista villaggio che mostri circa 40×22 celle, una vista ravvicinata intorno a 20×11 e una mappa intorno a 80×45 celle alla reference 640×360.

Controllare le sagome su sfondo di prato e terra, sovrapposizione tra chiome e abitanti, ripetizione dei tile, contrasto delle risorse, pivot e pixel shimmer ai diversi zoom. Se l'asset fallisce la lettura, semplificare forma o contrasto; non aggiungere dettagli alla versione ravvicinata.
