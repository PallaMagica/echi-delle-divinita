# Direzione artistica — Echi delle Divinità

## Scopo e identità

Questo documento fissa la direzione visiva per prototipi e asset futuri. Il riferimento a *WorldBox – God Simulator* riguarda soltanto l'idea generale di un mondo a celle osservato dall'alto, leggibile e popolato. Non riprodurre asset, palette, interfacce, silhouette, biomi o segni grafici riconoscibili di quel gioco.

Echi delle Divinità avrà un'identità originale da mondo mitico mediterraneo: terreni caldi e vivaci, villaggi compatti, natura differenziata per silhouette e accenti divini ispirati a cerchi incompleti e onde d'eco. La priorità è vedere subito cosa succede su una mappa affollata.

Il giocatore interpreta un sovrano umano, secondo la [visione del gioco](README.md#visione-del-gioco).
Gli accenti divini appartengono all'ambientazione e alla cultura degli abitanti;
l'interfaccia del giocatore deve comunicare il governo del villaggio.

## Principi visivi

1. **Pixel minimi e leggibili.** Le forme essenziali sono costruite con pochi pixel netti. Vietati antialiasing, sfumature e rumore casuale.
2. **Abitanti minuscoli.** La figura visibile è alta 6–10 pixel. Non disegnare occhi, bocche o altri dettagli facciali.
3. **La semplicità non cambia con lo zoom.** Avvicinare la camera ingrandisce gli stessi pixel; non aggiunge linee, accessori o dettaglio ad alta risoluzione.
4. **Una cella, una lettura.** Terreno e piccole risorse rispettano una griglia di 16×16 pixel. Oggetti più grandi mantengono allineamento e pivot coerenti con la griglia.
5. **Densità senza rumore.** Mantenere le superfici base tranquille. Decorazioni sparse e contrasto selettivo fanno emergere personaggi, edifici, risorse e minacce.
6. **Sagoma prima del colore.** Ruoli, specie e funzioni devono restare distinguibili con una silhouette semplice; il colore da solo non comunica informazioni indispensabili.
7. **Top-down quasi verticale.** Mostrare soprattutto la pianta di personaggi e oggetti, con un minimo di lati visibili per separare le forme. La luce convenzionale arriva dall'alto a sinistra.

## Griglia e proporzioni

| Elemento | Specifica di partenza | Regola |
|---|---:|---|
| Cella logica e tile base | 16×16 px | 1×1 unità Unity a 16 Pixels Per Unit (PPU). |
| Abitante | sagoma 4–7 px larga × 6–10 px alta | Canvas allineato 16×16; pivot ai piedi; nessun dettaglio facciale. |
| Risorsa piccola | 8×8 o 16×16 px | Una sola forma riconoscibile, 2–4 colori. |
| Roccia | 8×8 o 16×12 px | Sagoma distinta; ingombro logico massimo 1 cella. |
| Albero | 16×24 o 24×32 px | Impronta logica 1 cella; tronco/pivot alla base; chioma contenuta. |
| Casa iniziale | 24×24 px | Impronta logica 1 cella; canvas approvato a 16 PPU, sfalsamento fisso di 1–2 pixel interi e centri distanti almeno 2 celle. |
| Deposito iniziale | 24×16 px | Impronta 2×1 celle, pila leggibile dall'alto. |

Dimensioni maggiori sono ammesse quando richieste dall'ingombro, ma non devono introdurre una seconda scala di pixel. Gli sprite fuori misura della cella restano multipli della griglia; l'ingombro visivo va distinto dall'ingombro logico.

## Palette iniziale

Questa palette comune è deliberatamente contenuta. Un singolo asset usa **2–4 colori opachi**; un edificio può arrivare a 5 se necessario. Contorni e ombre usano colori cromatici, non nero puro. Oro e avorio sono accenti rari.

| Gruppo | Nome | HEX | Uso |
|---|---|---|---|
| Contorno | Ombra profonda | `#282536` | Sagome e ombre principali; applicare in modo selettivo. |
| Contorno | Ombra fredda | `#414052` | Ombra secondaria e cavità. |
| Pietra | Pietra scura | `#665656` | Rocce e muri. |
| Pietra | Pietra chiara | `#A08A72` | Piani illuminati e sentieri. |
| Luce | Avorio caldo | `#E2BE88` | Pareti e punti luce ambientali. |
| Prato | Verde ombra | `#3C654C` | Bordi di chiome e ombre dell'erba. |
| Prato | Verde base | `#63905A` | Terreno erboso principale. |
| Prato | Verde luce | `#A7B96A` | Ciuffi e accenti d'erba. |
| Terra | Terra rossa | `#A45D45` | Suolo battuto e terreno arido. |
| Terra | Argilla | `#D38358` | Tetti, mattoni e variazioni del suolo. |
| Legno | Legno caldo | `#704B39` | Tronchi, travi e oggetti. |
| Acqua | Blu profondo | `#28586D` | Acqua scura. |
| Acqua | Turchese | `#438B91` | Acqua base. |
| Acqua | Schiuma chiara | `#8BC5AA` | Rive e riflessi. |
| Divino | Oro | `#F2C65D` | Interazioni e segnali divini prioritari. |
| Divino | Luce divina | `#FFE7A0` | Nucleo di un effetto divino, in pixel limitati. |
| Accento | Corallo | `#C75F68` | Fiore o dettaglio di ruolo. |
| Accento | Viola rituale | `#826AA1` | Reliquie e rituali non urgenti. |

Non introdurre varianti cromatiche casuali per asset dello stesso gruppo. Un nuovo colore richiede un uso definito e deve restare poco frequente.

## Personaggi, edifici e natura

- **Abitanti:** silhouette compatta, figura alta 6–10 pixel e larga 4–7. Usare 2–4 colori e nessun tratto del volto. Distinguere un ruolo con un solo accento cromatico o un segno/utensile di 1–2 pixel; se non è leggibile alla vista villaggio, comunicarlo con un indicatore UI separato invece di ingrandire o arricchire la figura.
- **Edifici:** un tetto o una massa principale, un solo accento strutturale e una base d'ombra. La funzione deve leggersi dall'impronta e dalla sagoma, senza finestre o decorazioni fini.
- **Alberi:** differenziare le specie con il profilo della chioma — per esempio larga, stretta o a strati — non con texture fitte. Lasciare un'indicazione del tronco alla base.
- **Rocce e risorse:** silhouette asimmetriche, blocchi di colore piatti e pochi pixel di luce. Distinguere risorse interattive dalle decorazioni con sagoma e indicatore, non con dettagli minuscoli.
- **Terreni:** colore base uniforme con variazioni sparse. Evitare di riempire ogni cella di puntini, fiori o ciottoli.
- **Poteri divini:** usare anelli incompleti, cerchi e onde brevi come firma visiva originale. Gli effetti possono animarsi, ma devono restare netti e leggibili senza aggiungere micro-dettagli allo zoom ravvicinato.

## Biomi per il prototipo

Il primo set si concentra su **prateria e bosco**: verde base e ombra per l'erba, terra rossa per suolo battuto, chiome in 2–3 tonalità del gruppo prato, legno caldo per tronchi e strutture. Costa e roccioso possono essere aggiunti dopo aver verificato che la mappa base rimanga leggibile. Un bioma usa poche varianti e transizioni ampie, senza bordi decorativi rumorosi.

## Zoom e densità

Lo zoom cambia la dimensione apparente dei pixel, mai la quantità di dettaglio dell'asset. Evitare livelli intermedi che sfocano la griglia. I seguenti valori sono target da verificare alla risoluzione di riferimento 640×360, non configurazioni già applicate:

| Vista | Celle visibili indicative | Pixel apparenti per cella | Informazione attesa |
|---|---:|---:|---|
| Villaggio | circa 40×22 | 16×16 | Insediamento, flussi, risorse e gruppi di abitanti. |
| Ravvicinata | circa 20×11 | 32×32 | Posizione e attività; asset identici ingranditi 2×, senza dettagli aggiunti. |
| Mappa | circa 80×45 | 8×8 | Biomi, confini, minacce e indicatori aggregati. |

Verificare densità con 12, 48 e 96 abitanti simultanei. Anche nella zona più affollata, gli abitanti devono rimanere distinguibili come punti colorati e sagome in movimento; per informazioni individuali usare selezione e UI. Alberi, decorazioni e ombre non devono coprire tutti gli abitanti di una zona.

## Regole per asset generati con AI

Ogni richiesta di generazione deve indicare: soggetto originale, canvas e griglia esatti, altezza massima dell'abitante se pertinente, palette HEX consentita, vista quasi verticale, numero massimo di colori, luce, trasparenza e pivot. Non chiedere imitazioni di un gioco o di un asset esistente.

L'output AI è una bozza da ripulire manualmente: ridurre alla palette, eliminare antialiasing e semitrasparenze, riallineare alla griglia, rimuovere dettagli non leggibili e confrontare la sagoma con gli asset approvati. Verificare gli stessi pixel a zoom mappa, villaggio e ravvicinato; non produrre varianti più dettagliate per la vista ravvicinata. Conservare brief e sorgenti fuori dalle cartelle di runtime; importare in Unity solo file approvati.

## Prima scena di prova

Usare una scena sandbox separata, senza alterare le scene di gioco esistenti. Preparare una mappa Tilemap di 40×22 celle con prateria, terreno battuto e una piccola zona boschiva; inserire alberi con silhouette diverse, rocce, casa, deposito e gruppi di abitanti di 6–10 pixel.

Verificare le tre viste della tabella, in particolare che la vista ravvicinata ingrandisca gli stessi sprite senza introdurre nuove linee o facce. Provare zone scarne e dense con 12, 48 e 96 abitanti; controllare contrasto, sovrapposizione con gli alberi, riconoscibilità degli edifici e lettura della mappa a 8 pixel per cella.

## Impostazioni di import Unity

- Griglia: 16×16 pixel per cella; 1 cella = 1 unità Unity; 16 PPU.
- Texture pixel art: **Filter Mode Point**, compressione **None**, mipmap disattivate, alpha trasparente senza bordi semitrasparenti.
- Tile: pivot centrale e canvas esattamente 16×16. Entità e oggetti più alti: pivot bottom-center alla base.
- Usare la Pixel Perfect Camera soltanto se il package è disponibile e approvato per la versione del progetto; in assenza, provare la camera esistente e documentare i compromessi di zoom senza aggiungere dipendenze implicite.

Le impostazioni qui sopra sono criteri della pipeline, non modifiche già apportate al progetto. Le dimensioni e le densità andranno convalidate nella sandbox prima di ampliare il set artistico.
