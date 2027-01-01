# Echi delle Divinità

Gestionale fantasy 2D con visuale dall'alto, sviluppato in Unity. Il giocatore
interpreta il sovrano di un villaggio e ne guida lo sviluppo verso un regno.

## Visione del gioco

Gli abitanti svolgono autonomamente le attività quotidiane: raccolgono risorse,
costruiscono e popolano il villaggio. Il sovrano assegna i lavori, stabilisce
priorità e decide come impiegare le risorse. Il fulcro del gioco sono le scelte
di governo e le loro conseguenze sulla comunità, con richieste degli abitanti
e interessi da conciliare, oltre alla crescita materiale dell'insediamento.

Le divinità appartengono all'ambientazione mitica mediterranea e alla cultura
degli abitanti. Il titolo resta **Echi delle Divinità**; il ruolo del giocatore
è quello di un sovrano umano. Eventuali culti, credenze e rapporti con il divino
sono da progettare all'interno di questa prospettiva.

La progressione iniziale, dalla fondazione al primo raccolto, è pensata
come tutorial guidato per imparare lavori, costruzione e scoperte. Gli obiettivi
e le risorse iniziali dovranno permettere di apprendere senza blocchi casuali.
Il tutorial accompagna l'ingresso nella gestione libera del villaggio.

Il prototipo comprende raccolta, lavori, costruzione automatica delle case,
scoperte iniziali e guida fino alla prima consegna di grano. La muratura permette una
campagna di miglioramento delle case. Con utensili, muratura, una casa di pietra e
10 abitanti il villaggio passa automaticamente alla seconda era. Sono disponibili
casa del sapere, ricerca dell'agricoltura, campi di grano, granaio e sospensione
degli arrivi. Dalla seconda era gli abitanti possono presentare richieste al sovrano.
Le decisioni del sovrano influenzano la fiducia del villaggio e il ritmo degli arrivi.
Dopo le prime esplorazioni, il sovrano può avviare trattative con gli altri
popoli, dichiarare guerra e organizzare la difesa contro le incursioni.

## Scene di playtest

In Unity apri **Assets → Scenes → Playtest**, fai doppio clic su una
scena e premi **Play**. Per iniziare direttamente nella terza era scegli
**Era3_Inizio**. Il tempo parte in pausa. Scegli **×1** per avviarlo.
In **Cronaca** trovi un suggerimento per la prova.

| Scena | Abitanti | Cosa puoi provare |
|---|---:|---|
| [Era2_Agricoltura](Game/Assets/Scenes/Playtest/Era2_Agricoltura.unity) | 13 | Primo grano al deposito, due campi, mulino e forno da costruire |
| [Era2_VersoLaCitta](Game/Assets/Scenes/Playtest/Era2_VersoLaCitta.unity) | 38 | Pane e utensili metallici già prodotti, nomina dell’amministratore e passaggio d’era |
| [Era3_Inizio](Game/Assets/Scenes/Playtest/Era3_Inizio.unity) | 40 | Prime decisioni della città, mercato e servizi ancora da costruire |
| [Era3_Mercato](Game/Assets/Scenes/Playtest/Era3_Mercato.unity) | 43 | Mercante assegnato, 10 dracme, rotta aperta e paghe da attivare |
| [Era3_Botteghe](Game/Assets/Scenes/Playtest/Era3_Botteghe.unity) | 45 | Paghe, abiti, rimedi, trasporto e manutenzione del quartiere |
| [Era3_Inverno](Game/Assets/Scenes/Playtest/Era3_Inverno.unity) | 55 | Malessere da freddo in corso, medico e infermeria con 12 dosi |

Ogni **Play** riparte dalla situazione iniziale della scena. In **Partita**
puoi scegliere **Ricomincia prova** anche durante la simulazione. La conferma
scarta i progressi non salvati e conserva il salvataggio manuale.
**Salva villaggio** e **Carica** usano uno slot distinto per ogni scena.
La partita normale resta in [IslandBiomeDemo](Game/Assets/Scenes/IslandBiomeDemo.unity).

Le scene condividono il prefab di prova in `Playtest/Support`. I punti di
partenza provengono dalla simulazione integrata con seme 1234. Per verificare
avvio, ripristino e isolamento dei salvataggi su una copia di prova, eseguire
`PlaytestSceneValidation.Run` in Unity batch senza `-quit`.

## Crescita del villaggio

Nella prima era le case crescono attorno al falò. Dalla seconda era i
costruttori cercano di avvicinare le attività che lavorano insieme. Il
granaio preferisce i campi, il forno cerca il mulino e le case evitano
le fonderie. Il terreno e gli accessi possono cambiare la disposizione.

Le case tendono a formare gruppi di otto lungo le strade. Da tre case in
poi il villaggio cerca di tenere libero un lotto sulla strada per un pozzo,
una fontana, una latrina o un’infermeria. Puoi ancora scegliere la zona
dei servizi di quartiere. Se lo spazio scarseggia, i costruttori possono
usare il lotto per altri edifici. Le nuove regole lasciano al loro posto
gli edifici già costruiti.

## Sentieri del villaggio

Quando un cantiere viene sgomberato, il collegamento al villaggio nasce in
terra battuta. Dalla seconda era i costruttori liberi migliorano i sentieri
con terra ocra e pietre chiare. Iniziano dall’anello del falò, poi danno
priorità alle vie principali che collegano almeno sei ingressi alla piazza,
alle vie di quartiere che ne collegano da due a cinque e infine ai sentieri.
A parità di priorità partono dai tratti più vicini al falò.
Ogni cella richiede due secondi di lavoro sul posto, senza prelievi dal deposito.
Tra un tratto e il successivo i costruttori danno precedenza ai cantieri.
Il riposo o un cambio di incarico interrompono il lavoro senza azzerarlo.

I salvataggi conservano le migliorie e i lavori parziali. Nei villaggi salvati
prima di questa modifica le strade ripartono dalla terra battuta.
Nella terza era i costruttori liberi passano al lastricato.

## Difesa del villaggio

Dalla fondazione apri **Lavori → Difesa** e premi **Mobilita**. Ogni ordine
assegna alla milizia un adulto libero e in salute. I pulsanti **+8** e
**+32** reclutano fino al numero indicato, fermandosi quando finiscono
gli adulti disponibili. Se tutti lavorano,
riduci prima un incarico civile. I miliziani, riconoscibili dallo scudo
rosso, si radunano sulle strade vicine al falò.

Dalla seconda era autorizza la **Caserma** in **Costruzioni → Difesa**.
Puoi costruirne una per villaggio. Servono un costruttore, 6 legni e 4
pietre. A lavori conclusi usa **Recluta** nella caserma o in **Lavori →
Difesa**. Le guardie con lo scudo blu presidiano le vie di accesso alla
caserma.

L'organico mostra chi ha raggiunto il posto, chi è in viaggio e chi
riposa, è malato o ha il percorso bloccato. Gli abitanti terminano le
consegne in corso e continuano a seguire le proprie routine. Quando le
paghe sono attive, entrambi gli incarichi maturano uno stipendio regolabile
in **Stipendi**. Il congedo libera l'ultima persona reclutata nel corpo
scelto. Puoi quindi assegnarle un nuovo lavoro civile. Un pensionamento
lascia il posto vacante fino al prossimo reclutamento.

### Armeria e addestramento

Dalla seconda era, in **Costruzioni → Difesa**, puoi autorizzare anche
un'armeria e un campo di addestramento. Ognuno costa 6 legni e 4 pietre.
La milizia può usarli anche prima di costruire la caserma.

Per equipaggiare i soldati completa l'armeria e la fucina. Assegna un
fabbro in **Lavori → Metallurgia**. Ordina una lancia, una spada o una corazza in
**Lavori → Difesa** oppure dalla fucina. Ogni pezzo richiede un lingotto
di rame o ferro, un carbone e 20 secondi di lavoro. La fucina accetta
un solo ordine alla volta, condiviso con gli utensili civili. L'ordine
riserva il lingotto e consuma i materiali al completamento. Puoi annullarlo
dalla fucina perdendo il lavoro già svolto.

L'armeria distribuisce i pezzi a chi raggiunge il presidio o il campo.
Ogni soldato può avere un’arma e una corazza. Il ferro sostituisce il
rame, che torna disponibile. Anche congedo e pensionamento restituiscono
l'equipaggiamento. Gli scudi colorati continuano a identificare i corpi.

Con il campo completato, avvia o sospendi le esercitazioni per ciascun
corpo da **Lavori → Difesa**. Durante le esercitazioni i soldati lasciano
il presidio. Il tempo di viaggio e il riposo non contano come allenamento.
Dopo 20 secondi di esercizio la velocità di marcia in servizio aumenta
del 5%. A 60 secondi il bonus raggiunge il 10% e il soldato torna al
presidio. L'esperienza appartiene alla persona e si conserva al congedo.
L'organico mostra livello, progressi ed equipaggiamento individuale.

### Specialità delle squadre

In **Lavori → Difesa → Squadre e reparti** premi **Specializza** sotto
una squadra al presidio. Milizia e guardie possono scegliere tra cinque ruoli.
Per cambiare una squadra in missione usa prima **Rientra**.

- **Lancieri**. Con la lancia colpiscono fino a 2,05 celle di distanza
  e possono sostenere la prima fila da dietro. È la specialità iniziale
  anche per le squadre dei salvataggi precedenti.
- **Spadaccini**. Con la spada attaccano ogni 1,2 secondi anziché ogni
  1,65. Devono avvicinarsi entro 1,48 celle.
- **Fanteria pesante**. Con spada e corazza assorbe altri 3 danni per
  colpo e infligge 5 danni aggiuntivi alle porte. La velocità di marcia
  in servizio si riduce del 20%. Ogni colpo ricevuto infligge almeno
  un danno, anche con il muro di scudi.
- **Arcieri**. Tirano dalla seconda linea contro predoni e incursori.
  Con la faretra vuota o in mischia combattono a mani nude.
- **Cavalleria**. Usa la lancia e si muove il 60% più velocemente in
  servizio quando è in sella. Chi aspetta un cavallo combatte a piedi.

**Equipaggiati** conta i soldati con la dotazione richiesta. Al presidio
o al campo ciascuno restituisce l’arma incompatibile anche se la nuova
manca. In quel caso combatte a mani nude finché riceve l’arma. La corazza
protegge anche lancieri e spadaccini. I soldati già in missione tengono
l’equipaggiamento che portano con sé.

### Arcieri e rifornimenti

Con armeria e fucina complete, assegna un fabbro e ordina un **arco**
per 2 legni o **24 frecce** per 1 legno in **Lavori → Difesa → Armeria**.
Ogni ordine occupa la fucina per 20 secondi. Il legno viene consumato
subito e si perde se annulli il lavoro. Per otto arcieri con faretre
piene occorrono otto archi e quattro lotti di frecce.

Al presidio o al campo ciascun arciere ritira un arco e fino a 12 frecce.
**Pronti** indica quanti hanno arco e munizioni. Il pannello mostra anche
il totale delle frecce rimaste. Usa **Rientra** per rifornire la squadra.
Il congedo restituisce l’arco e le frecce inutilizzate.

Usa **Schiera** per tenere gli arcieri dietro i lancieri. Durante le
incursioni le squadre in posizione combattono insieme. Contro un predone
interviene solo la squadra incaricata. Il tiro supera le file amiche e
richiede un passaggio libero tra le celle, senza alberi, edifici o mura.
La portata va da oltre 1,48 fino a 5 celle. Ogni freccia impiega 0,36
secondi e infligge all’impatto 12 danni più 3 per livello di addestramento.
Il salvataggio conserva anche le frecce in volo. Per assaltare una porta
impiega la fanteria da mischia.

### Scuderia e cavalleria

Dalla seconda era costruisci la **Scuderia** nella seconda pagina di
**Costruzioni → Difesa**. Costa 6 legni e 4 pietre. Puoi averne una
per villaggio. In **Lavori → Difesa** specializza una squadra al presidio
in **Cavalleria** e ordina la preparazione di uno o otto cavalli.
Ogni cavallo consuma subito 2 unità di grano dalle scorte alimentari.

I cavalieri in servizio senza cavallo raggiungono la scuderia e lavorano
insieme. Servono 20 secondi di lavoro per cavallo. Se sono tutti in
missione o a riposo, il lavoro rimane in sospeso. I cavalli liberi hanno
la precedenza sui nuovi ordini. La lancia si ordina separatamente in
armeria. Il pannello distingue i soldati in sella da quelli in sella
con lancia. Il congedo restituisce il cavallo alla scuderia. Se cambi
specialità, la cavalcatura torna disponibile al presidio o al campo.

Seleziona una singola squadra di cavalleria con almeno un soldato in
sella e premi **Aggira**. Indica prima il passaggio sul fianco, poi la
posizione da difendere. La squadra attende i compagni in servizio alla
prima tappa, prosegue verso la seconda e vi rimane schierata. La scelta
del fianco spetta a te. L’aggiramento da solo non assegna danni da carica.

### Cariche e difesa con le lance

Dopo **Schiera**, seleziona la singola squadra di cavalleria e premi
**Carica**. I cavalieri in posizione con una lancia partono quando
un predone o un incursore si trova tra 3 e 5 celle e la corsia è libera.
Puntano alla posizione del nemico al momento della partenza. Un avversario
che si sposta può evitare l’impatto. Dopo almeno 1,5 celle di rincorsa,
il primo colpo in avanti infligge 18 danni aggiuntivi. La squadra mantiene
il posto assegnato come punto di rientro.

Ogni cavaliere deve rientrare e attendere almeno 6 secondi dalla fine
della corsa per caricare ancora. **Frena** disattiva le cariche e fa
tornare i cavalieri. Un nuovo ordine disattiva le cariche. La corsa
e il tempo di recupero vengono salvati. Le cariche non danneggiano le porte.

I centauri eleati possono caricare per 14 danni aggiuntivi. Schiera i
lancieri in **Linea** o **Muro di scudi** con il fronte verso l’arrivo
dei centauri. Una lancia rivolta verso il nemico entro 45° dal fronte
annulla il bonus. Se il lanciere colpisce durante la rincorsa, la ferma
e infligge 12 danni aggiuntivi. Fianchi e retro restano scoperti.

### Squadre, reparti e ordini sulla mappa

Milizia e guardie si organizzano separatamente in squadre (compagnie) di massimo
otto persone. Una recluta entra nella prima compagnia del proprio corpo
con un posto libero al presidio. Se tutte sono piene o in missione,
si forma una nuova compagnia. Le compagnie vuote si sciolgono.

Apri **Lavori → Difesa → Squadre e reparti** e scegli una squadra oppure
fai clic su un soldato nella vista locale. Nel pannello in alto a destra
scegli a chi dare l'ordine.

- **Squadra** comanda fino a 8 persone dello stesso corpo.
- **Rep.** seleziona il reparto della squadra, fino a 4 squadre e 32 persone.
- **Batt.** seleziona il battaglione, fino a 4 reparti e 128 persone.
- **Esercito** seleziona tutti i battaglioni, inclusi milizia e guardie.

I reparti si formano automaticamente in ordine di reclutamento. Una nuova
squadra può occupare il posto di una sciolta senza rinumerare le altre.
Un ordine successivo a una squadra lascia invariati quelli delle altre.
Per intercettare un predone o avviare un assedio dal pannello torna a
**Squadra**.

Premi il nome della formazione per scorrere linea, colonna, cuneo, quadrato,
ordine sparso e muro di scudi. Il pulsante accanto ruota lo schieramento
di 90°. Le impostazioni si applicano quando confermi la destinazione.

- **Mista** è disponibile selezionando almeno due squadre in un reparto,
  battaglione o esercito. Scegli la direzione e indica il centro dello
  schieramento. La fanteria forma un muro di scudi davanti, gli arcieri
  si allineano dietro e le squadre di cavalleria si dispongono a cuneo,
  alternando fianco destro e sinistro. Controlla l’anteprima sul terreno.
  Le squadre mantengono le rispettive posizioni e formazioni al caricamento.
- **Schiera** richiede un clic sul terreno. I soldati raggiungono le celle
  assegnate e mantengono la posizione.
- **Pattuglia** richiede due tappe distinte. La compagnia aspetta i membri
  in servizio prima di invertire la marcia e ripete il percorso.
- **Rientra** revoca l'ordine. I soldati riprendono il normale orario di
  riposo, presidio e addestramento.

Con **Schiera** e **Pattuglia** ogni squadra usa la formazione scelta.
Le squadre si dispongono attorno al punto indicato, ciascuna con celle
riservate. Le pattuglie invertono la marcia indipendentemente per squadra.
Se manca spazio o un percorso è impraticabile, tutte conservano gli
ordini precedenti.

L'anteprima indica in verde le posizioni libere ed esplorate e in arancione
quelle da correggere. Al clic viene verificato anche il percorso di ciascun
membro, incluso il rientro. Il limite di ricerca è 96 celle per tragitto.
Un ordine rifiutato lascia attivo il precedente. **Esc** o clic destro
annullano la scelta in corso. Se non stai scegliendo una tappa, chiudono
il pannello senza richiamare la compagnia.

I soldati aggirano individualmente gli ostacoli e ricompongono la formazione
a destinazione. Durante la missione sono sospesi addestramento e distribuzione
dei nuovi equipaggiamenti. Il salvataggio conserva composizione, posizioni
assegnate, orientamento e prossima tappa. Le partite precedenti raggruppano
automaticamente i soldati al presidio.

### Servizio militare continuativo

Le guardie e i miliziani in missione restano in servizio anche di notte.
**Schiera**, **Pattuglia** e **Aggira** svegliano i soldati a riposo e
interrompono il rientro a casa. La compagnia continua la marcia, mantiene
la posizione e combatte anche dopo il tramonto. La regola vale anche
per gli ordini impartiti a reparti, battaglioni e all’intero esercito.

In tempo di pace, per far riposare la compagnia usa **Rientra**. I soldati
al presidio seguono il normale orario del villaggio. I malati e
i feriti in convalescenza hanno priorità di cura. Quando si riprendono
raggiungono la compagnia se l’ordine è ancora attivo. Il servizio dipende
dall’ordine salvato e riprende anche caricando una partita di notte.

### Allerta e mobilitazione generale

Apri **Lavori → Difesa → Allerta**. Il livello scelto vale per tutto il
villaggio e resta salvato. Cambiarlo lascia intatti gli ordini sul campo
e i rapporti diplomatici. Le vecchie partite iniziano in **Pace**.

| Livello | Effetto |
|---|---|
| Pace | Riposo ordinario al presidio e addestramento secondo le impostazioni. |
| Vigilanza | Le guardie al presidio restano in servizio anche di notte. |
| Mobilitazione | Anche la milizia resta in servizio, si sospendono le esercitazioni e puoi ordinare la leva. |
| Guerra | I soldati pronti al presidio combattono gli incursori vicini anche senza un ordine **Schiera**. |
| Assedio | Alla difesa di guerra si aggiunge il razionamento obbligatorio per tutto il villaggio, con un consumo inferiore del 25% rispetto alla razione ordinaria. |

Il servizio prolungato consuma energia. Le riserve dei turni conservano
il riposo programmato. Restano prioritari le cure, il riposo obbligatorio
e il riordino per morale basso. Uscendo da **Assedio** torna la politica
alimentare precedente. Tornando a **Vigilanza** o **Pace** riprendono
le esercitazioni già autorizzate.

Da **Mobilitazione** in su scegli se chiamare solo gli adulti liberi o
includere anche boschi, cantieri, raccolta, pietra e campi. Controlla
il numero di lavoratori coinvolti prima di premere **Mobilita**.
Specialisti, ricercatori, malati e adulti in riposo obbligatorio sono
esclusi. Una leva generale può interrompere il raccolto.

Le compagnie **Leva** ricevono ordini come la milizia ordinaria. Per
scioglierle, interrompi i turni, richiamale e usa **Congeda la leva libera
al presidio**. Il congedo lascia in servizio le altre compagnie. I civili
tornano disponibili in **Lavori**, dove puoi riassegnarli secondo le nuove
priorità del villaggio.

### Logistica militare e caserma

In **Lavori → Difesa → Logistica** trovi il costo giornaliero previsto
per l'organico attuale. Quando attivi le paghe, il lordo comprende
milizia, leva e guardie. Il netto tiene conto delle imposte. La sezione
indica anche quanti soldati aspettano pagamenti arretrati. Per cambiare
le tariffe usa **Stipendi**. Il conteggio effettivo segue le ore di servizio
e le tariffe in vigore, come per gli altri lavoratori.

La caserma completa offre otto letti alle prime otto guardie in organico.
Quando vanno a dormire in caserma recuperano 1,75 punti di energia al
secondo invece di 1,25. Conservano la propria casa e i legami familiari.
Le altre guardie seguono le normali abitudini di riposo.

I soldati partecipano ai pasti ordinari del villaggio. Ogni soldato in
servizio a più di **10 caselle dal falò** richiede anche **una razione da
campo ogni 120 secondi**. La compagnia condivide le scorte. Per esempio,
otto soldati lontani consumano insieme una razione ogni 15 secondi.
Il fabbisogno alimentare del villaggio include questa spesa aggiuntiva.

1. Al presidio premi **Prepara razioni** per caricare fino a una razione
   per soldato. Per ritirarle deve essere arrivato almeno un membro della
   compagnia.
2. In missione il rifornimento automatico reintegra le scorte. Puoi passare
   al rifornimento manuale per decidere a chi destinare il cibo e usare
   **Invia razioni** quando hai scorte disponibili.
3. Le razioni escono dal deposito alla partenza. Ogni consegna richiede
   un secondo per casella di distanza dal soldato più lontano, fino a
   120 secondi. Il viaggio è simulato con un conto alla rovescia.
   Se richiami la compagnia, le razioni in viaggio restano destinate a lei.

Il deposito protegge 30 secondi di pasti ordinari e sospende le spedizioni
in caso di fame. Quando la compagnia salta una razione da campo ricevi un
avviso. Finché resta lontana e senza rifornimenti perde 10 punti di morale
e consuma il 25% di energia in più. Il salvataggio conserva le scorte,
il consumo parziale, le consegne in corso e la modalità di rifornimento.

### Turni di guardia

In **Lavori → Difesa → Squadre e reparti** puoi affidare una postazione
fissa a tre squadre. I turni iniziano alle **06**, alle **14** e alle **22**.
Per esempio, con 24 soldati puoi tenere otto persone di guardia per turno.

1. Usa **Schiera** per assegnare la postazione alla prima squadra.
2. Sotto il suo nome premi **Organizza turni di guardia**. La squadra
   schierata copre il turno in corso.
3. Scegli una riserva per il turno successivo e conferma con **Avvia turni
   con** sulla terza squadra. Le riserve devono essere libere al presidio e
   occupare gli stessi posti nella formazione della prima squadra. Possono
   avere specialità diverse. Una squadra partecipa a una sola rotazione.

All’ora del cambio la riserva raggiunge le stesse celle, con la stessa
formazione e lo stesso orientamento. La squadra uscente torna al presidio
solo quando tutti i sostituti sono in posizione. Di notte può andare a
dormire. Il pannello mostra la squadra in servizio, gli orari e gli
eventuali motivi di attesa. Il salvataggio conserva anche un cambio in corso.

Se la riserva è malata, deve recuperare energia o trova il percorso
bloccato, il cambio attende. Gli scontri e gli incursori vicini alla
postazione sospendono l’avvicendamento. Se nel frattempo è trascorso
un intero turno, riparte la squadra prevista per l’ora corrente.
Anche chi è di guardia può dover lasciare il posto per malattia, ferite
o sfinimento. Controlla l’organico se un cambio tarda.

**Interrompi turni** mantiene la squadra di guardia sul posto. Un nuovo
ordine confermato a una delle tre squadre interrompe la rotazione.
**Rientra** richiama la squadra selezionata. Se la composizione cambia
per congedo, pensionamento o morte, la cronaca avvisa il sovrano e le
squadre già sul campo mantengono gli ordini. Per le pattuglie mobili
resta disponibile il comando **Pattuglia**.

### Energia e stanchezza dei soldati

In **Lavori → Difesa → Organico** la barra di ogni soldato mostra
l’energia residua su 100. I punti vita misurano separatamente le ferite.

| Energia | Condizione | Marcia e carica | Danni inflitti |
|---|---|---:|---:|
| 80–100 | Riposato | normali | normali |
| 60–79 | Operativo | normali | normali |
| 40–59 | Affaticato | −10% | normali |
| 20–39 | Stanco | −10% | −20% |
| 1–19 | Esausto | −10% | −40% |
| 0 | Sfinito | −10% | −40% |

Le penalità ai danni riguardano mischia, frecce, cariche, risposta dei
lancieri e assalti alle porte. Il gioco arrotonda i danni a punti interi.
La freccia conserva la potenza calcolata al lancio. Corazze e scudi
continuano a proteggere allo stesso modo.

Ogni secondo di simulazione costa 0,15 punti di energia in esercitazione,
0,20 in posizione, 0,35 in marcia e 0,55 in combattimento o in carica.
Il servizio dalle 21 alle 5 e l’equipaggiamento completo della fanteria
pesante aumentano ciascuno il consumo del 25%. I due fattori si moltiplicano.

Usa **Rientra** prima dello sfinimento. Al presidio, fuori dalle esercitazioni,
il soldato recupera 0,25 punti al secondo. Dormendo ne recupera 1,25.
A zero energia continua a combattere fino alla fine del contatto, poi
rientra per dormire. Dopo 48 secondi di sonno raggiunge 60 punti e può
ripartire se è in salute. L’ordine della compagnia resta valido e il
viaggio di ritorno alla postazione consuma di nuovo energia.

Il salvataggio conserva la stanchezza individuale e il riposo obbligatorio,
anche dopo un congedo. Gli abitanti delle vecchie partite partono con
energia piena.

### Morale e ritirata delle compagnie

In **Lavori → Difesa → Squadre e reparti** trovi il morale di ogni compagnia e
i fattori che lo modificano. La base è 70 su 100, anche nelle vecchie
partite. L'equipaggiamento adatto al ruolo aggiunge fino a 5 punti.
La stanchezza sotto i 60 punti di energia costa fino a 20 punti di morale,
la fame fino a 5 e le paghe arretrate fino a 10. Questi effetti dipendono
dalle condizioni attuali dei soldati.

Ogni caduto costa 15 punti alla sua compagnia. Sconfiggere un predone,
respingere un'incursione o ottenere la resa di una città vale 10 punti
per ciascuna compagnia coinvolta. Se gli incursori portano via legname,
le compagnie che li hanno affrontati perdono 10 punti.

Durante un'incursione, ogni secondo il gioco conta i combattenti entro
cinque caselle dal primo soldato pronto di ogni compagnia in posizione.
Con almeno tre nemici ogni due difensori, la compagnia perde un punto
per ogni nemico in più, fino a tre al secondo. Puoi inviare rinforzi
vicino ai soldati in difficoltà per ridurre la pressione.

A 15 punti o meno la compagnia si ritira al presidio. I turni di guardia
si interrompono, ma il cambio già in marcia prosegue verso il posto.
Al presidio la compagnia recupera un punto al secondo fino ad annullare
il saldo negativo degli scontri. A 40 punti ricevi un avviso e puoi
impartire nuovi ordini. Il salvataggio conserva il saldo e il riordino.

### Combattimento contro un predone

Seleziona una compagnia, usa **Schiera** su un tratto di terreno aperto
e aspetta che i soldati siano in posizione. Premi **Intercetta un predone**
e conferma. Per la prima prova conviene schierare almeno tre persone in
linea o a muro di scudi, con spazio libero davanti. Una recluta isolata e
senza equipaggiamento rischia di morire.

Il predone entra in campo a quattro celle da un soldato, cerca il bersaglio
più vicino e avanza aggirando gli ostacoli. Solo la compagnia incaricata
partecipa. I soldati tengono la posizione e colpiscono automaticamente a
portata. Le barre verdi mostrano la salute dei difensori, quella rossa
i punti vita del predone. **Rientra** interrompe subito lo scontro. Anche
un nuovo schieramento o una pattuglia confermati ordinano la ritirata.

- Ogni soldato ha 100 punti vita. Un colpo in mischia infligge 9 danni senza arma,
  15 con il rame e 21 con il ferro. Ogni livello di addestramento aggiunge
  3 danni. Le lance colpiscono anche oltre la prima fila.
- Il predone ha 120 punti vita e infligge 17 danni. La corazza di rame
  ne assorbe 5, quella di ferro 10. Ogni livello di addestramento assorbe
  un altro punto. Il muro di scudi assorbe altri 3 danni se un compagno
  in posizione occupa una cella adiacente sul lato, davanti o dietro.
- A zero punti vita la morte è permanente. Il nome entra nel memoriale,
  il posto resta vacante e l'equipaggiamento torna alle scorte.
  Dopo lo scontro chi ha al massimo 50 punti vita va a riposo fino a
  superare la soglia. Le ferite guariscono più in fretta a riposo.
  Puoi seguire il recupero in **Lavori → Difesa → Organico**.

Si può affrontare un solo predone alla volta. Servono almeno due adulti
in età lavorativa nel villaggio. Il predone si ritira dopo un minuto di
simulazione o se perde il contatto. Il salvataggio conserva ferite,
posizione del predone e tempi fra i colpi. Questi incontri facoltativi
non coinvolgono i villaggi stranieri e non cambiano la diplomazia.

## Terza era e tesoreria

In **Sapere** controlla i requisiti dell'Era della città. Dalla seconda era
il passaggio avviene automaticamente quando hai almeno 40 abitanti e 10 case
di pietra, hai prodotto pane e forgiato un utensile metallico e hai nominato
un amministratore. Un mandato sospeso conta. La città conserva l'era raggiunta
anche se in seguito perdi abitanti o revochi la nomina.

In **Governo → Tesoreria** trovi il saldo iniziale di zero dracme e gli
ultimi tre movimenti. Per finanziare il villaggio assegna un mercante al
mercato e tratta con la prima carovana. Le quantità già scambiate nei
vecchi salvataggi vengono scalate dall'offerta iniziale.

Nei salvataggi precedenti la prima infornata viene riconosciuta se il pane
è al forno, in viaggio, al deposito o nei pasti recenti. Se è già stato
consumato e non ne resta traccia, occorre una nuova infornata.

## Città e rotte

Dalla seconda era assegna un esploratore in **Lavori**. Quando avvista
una città, il simbolo appare sulla carta dei biomi. Al rientro registra
il contatto in **Cronaca**. Apri **Governo → Città scoperte** e scegli
**Mostra sulla mappa** per centrare la telecamera sul mercato. Puoi muoverti
con WASD o le frecce e usare la rotella per lo zoom. Premi **H** per tornare
al tuo villaggio. **Visita città** apre il riepilogo di botteghe, scorte e decisioni locali.
Thalassia produce tessuti e tuniche, Petrea pietra e rame, Elaia olive e olio.
Il tempo continua a scorrere anche nel villaggio. Puoi mettere in pausa
o tornare con Esc. Se salvi in visita, al caricamento riparti dal villaggio.

Sulla mappa ogni città occupa terreno libero attorno al mercato. I percorsi
collegano fino a sette case e sette sedi produttive. Le città crescono secondo
le decisioni del consiglio locale. I salvataggi conservano i lotti e i percorsi.
Nei vecchi salvataggi il quartiere viene pianificato attorno al contatto esistente.
Su una costa stretta gli edifici che non trovano spazio restano visibili nel
riepilogo. La posizione degli edifici nel riepilogo è schematica.

Thalassia usa intonaco chiaro e tegole rosse, Petrea grandi blocchi di basalto
e rame, Elaia padiglioni aperti in legno. Per rigenerare le quindici immagini
con Pillow esegui `python3 Tools/Art/Export-ForeignArchitecture.py`.

La visita mostra un quartiere animato con mercato, strade, case e botteghe.
Il consiglio locale decide assunzioni e cantieri. Gli addetti si muovono tra
mercato e bottega seguendo i tempi di produzione. Le figure davanti alle case
rappresentano il resto della popolazione. La città simula abitanti e posti letto
come totali, senza percorsi individuali per ogni residente. Puoi riconoscere
i Talassiani dalle tuniche azzurre, i ciclopi di Petrea dalle spalle larghe
e dagli elmi di rame e i centauri di Elaia dal corpo equino. Anche le guide
delle carovane mantengono questi tratti al tuo mercato.

Dalla terza era ritrovi i contatti in **Governo → Mercato → Rotte**.
Con il mercante al banco scegli **Apri rotta**. Gli **Scambi abituali**
descrivono la specializzazione della città. In **Offerte di questo viaggio**
vedi invece quali merci tratta la carovana in arrivo. Ad esempio, Thalassia
può avere già lana a sufficienza e offrire tuniche. Seleziona un’offerta
per preparare un ordine al prezzo indicato. Controlla quantità e priorità
prima di autorizzarlo. L’ordine rimane valido per le visite successive.

Per ogni merce indica
acquisto o vendita, quantità massima per viaggio, prezzo limite in centesimi
e priorità da 1 a 9. Il mercante vende prima di acquistare.
In ciascun gruppo esegue prima gli ordini di priorità 9.
Controlla il registro per le quantità effettive e i motivi delle mancate
consegne. Puoi sospendere o revocare una rotta. Le merci rimaste e il
denaro della carovana rientrano nella città di origine.

## Popoli e diplomazia

Dopo il rapporto dell’esploratore, scegli una città in **Governo → Città scoperte**
oppure, dalla terza era, in **Governo → Mercato → Rotte**. Apri **Diplomazia**
per vedere il popolo, l’ultima decisione e gli effetti delle scelte disponibili.

| Città | Popolo | Carattere | Rapporti iniziali | Dono | Tributo | Primo scambio del giorno |
|---|---|---|---:|---:|---:|---:|
| Thalassia | Talassiani, umani | Mercantili | 0 | +10 | −25 | +5 |
| Petrea | Petrei, ciclopi | Territoriali | −15 | +8 | −30 | +2 |
| Elaia | Eleati, centauri | Ospitali | +5 | +15 | −20 | +3 |

Puoi prendere una decisione per città tra un’alba e la successiva. Un dono
trasferisce 2 legni liberi alla città. Un tributo ne trasferisce 3 al tuo deposito
se c’è spazio e la città ha scorte sufficienti. I popoli ostili rifiutano i tributi.
Con rapporti negativi puoi avviare colloqui gratuiti e recuperare fino a 5 punti,
senza superare lo zero. Lo scambio sulla rotta dà un bonus separato.

I rapporti vanno da −100 a +100. Le città applicano ai beni che ti vendono
un rincaro del 25% in caso di ostilità (fino a −40) o del 10% in caso di
diffidenza (da −39 a −10). In neutralità il prezzo resta quello di base.
L’amicizia (da +20) concede il 10% di sconto e la fratellanza (da +60) il 20%.
I prezzi cambiano alla partenza successiva. I salvataggi precedenti assegnano
a ogni città il suo rapporto iniziale.

### Guerra e incursioni

In **Governo → Città scoperte → Diplomazia** puoi scegliere **Dichiara
guerra** e confermare dopo aver visto la stima delle forze e dei tempi.
La guerra porta i rapporti a −60 o peggio, interrompe le visite e revoca
la rotta e gli ordini. La carovana già in viaggio restituisce il carico
alla città. Gli altri contatti restano indipendenti.

Anche una città straniera può dichiarare guerra. Se un tributo porta i
rapporti alla soglia indicata o più in basso, la città invia un ultimatum.
Resta un giorno intero per intervenire prima della seconda alba. Supera
la soglia con un dono, i colloqui o uno scambio. Se i rapporti restano
alla soglia o peggiorano, la città dichiara guerra alla scadenza.

| Popolo | Soglia | Preparazione minima | Truppe |
|---|---:|---:|---|
| Talassiani | −50 | 45 s | lancieri |
| Petrei | −40 | 30 s | ciclopi lenti, resistenti e forti |
| Eleati | −55 | 60 s | centauri rapidi, più vulnerabili |

Ogni città mantiene due soldati di base e mobilita al massimo metà degli
abitanti, fino a sette soldati. Tiene da parte 20 dracme e può spendere
metà del resto per i rinforzi, a 10 dracme ciascuno. La città paga alla
partenza. In **Diplomazia** trovi la stima aggiornata e il costo per la
città straniera. Durante la spedizione vedi meno abitanti per le sue strade.
I caduti stranieri non riducono la popolazione aggregata.

Un soldato ogni tre è uno specialista. Una colonna di due soldati ha solo
lancieri, una di sei ne schiera quattro insieme a due specialisti.

- I **portascudi talassiani** proteggono se stessi e i compagni entro 2,25
  caselle. Riducono di 3 i danni di ogni colpo, incluse le frecce e i dardi
  delle torri. Due scudi vicini non sommano il bonus.
- I **demolitori petrei** impugnano un martello. Ogni colpo toglie 40 PV
  alle fortificazioni, il doppio di un normale ciclope.
- I **centauri arcieri eleati** si fermano tra 2 e 5 caselle dal difensore
  più vicino se hanno la linea di tiro libera. Hanno quattro frecce da 12
  danni prima delle protezioni. Ogni freccia impiega 0,36 secondi per
  raggiungere il punto mirato e può mancare un bersaglio in movimento.
  Da vicino usano la lancia. Esaurite le frecce possono caricare.

Le partenze avvengono fra le 6 e le 18, a distanza di almeno un giorno per città.
Una sola incursione alla volta può attraversare la mappa. Se è in corso
uno scontro con il predone, la colonna attende. La cronaca avvisa quando
i soldati partono. **Mostra incursori** in **Lavori → Difesa** o in
**Diplomazia** porta la visuale sulle truppe in marcia.

Usa **Schiera** per presidiare il percorso o il deposito. Le compagnie
già in posizione combattono automaticamente. Puoi schierarne più di una.
Le pattuglie, le reclute al presidio e i civili restano fuori dallo scontro.
**Rientra** ritira i tuoi soldati e lascia proseguire gli incursori. Quando
il primo raggiunge il deposito, la città prende fino a un legno libero per
soldato superstite. Il legname riservato alle botteghe resta protetto.

Dall'alba successiva alla dichiarazione, **Concludi la pace** richiama
subito gli incursori della città e porta i rapporti a −25. Le rotte vanno
riaperte manualmente. Il salvataggio conserva gli ultimatum, le partenze
previste, le posizioni, la salute, i ruoli, le munizioni e le frecce in volo.
La simulazione delle città straniere mantiene la popolazione aggregata e
genera i soldati alla partenza.

### Fortificazioni

Dalla seconda era apri **Costruzioni → Difesa**, scegli una fortificazione
e premi **Posa sulla mappa**. Ogni clic autorizza un tratto di una cella e
consuma subito i materiali. Puoi cambiare tipo senza uscire dalla posa.
Usa **Esc** o il clic destro per terminare. Assegna almeno un costruttore
in **Lavori**. Più costruttori possono lavorare su tratti diversi.

| Difesa | Legno | Pietra | Resistenza | Funzione |
|---|---:|---:|---:|---|
| Mura | 1 | 2 | 120 PV | Bloccano il passaggio a tutti |
| Porta | 3 | 1 | 80 PV | Lascia transitare gli abitanti e ferma gli incursori |
| Torre | 4 | 5 | 100 PV | Blocca il passaggio e tira sugli incursori se presidiata |

Scegli terreno esplorato, libero e raggiungibile entro 24 celle dal centro.
Lascia una porta sulle vie di accesso per evitare di isolare i lavoratori.
Controlla i passaggi in entrambe le direzioni. **Schiera** un soldato entro
due celle dalla torre per attivarla. Finché resta in servizio, la torre
colpisce un incursore entro sei celle per 14 danni ogni due secondi.

Gli incursori colpiscono il primo tratto integro lungo il percorso. A zero
punti vita si apre una breccia. Per ispezionare un tratto, torna in modalità
di posa e fai clic sulla struttura. **Ripara** costa un legno e una pietra
e richiede un costruttore. **Demolisci** libera la cella dopo una conferma,
senza recuperare i materiali. Il salvataggio conserva i lavori e i danni.

### Assediare una città

1. Durante una guerra usa **Mostra sulla mappa** nella scheda della città.
2. Usa **Schiera** per portare i soldati entro quattro celle dal centro
   straniero. Scegli una formazione che entri nello spazio disponibile.
3. Premi **Assedia** dal pannello della compagnia o da **Diplomazia**.
   Partecipano tutti i soldati schierati a portata. La guarnigione risponde
   ogni due secondi e può ucciderli. Le corazze e il muro di scudi riducono
   i danni. Lance e addestramento accelerano la caduta della porta.

L'assedio sospende le nuove partenze della città. Le colonne già in marcia
restano attive. La porta ha 240 PV a Thalassia, 300 a Petrea e 200 a Elaia.
**Interrompi assedio** ferma gli attacchi, mentre **Rientra** richiama solo
la compagnia selezionata. Se tutti lasciano la posizione, l'assedio termina.
I danni restano fino alla pace, anche dopo aver ricaricato la partita.

La caduta della porta impone la resa. La guerra finisce, gli incursori
si ritirano e i rapporti passano a −25. Le compagnie attendono nuovi ordini.
La città resta indipendente. L'annessione del territorio è uno sviluppo futuro.

## Stipendi, famiglie e mercato

1. Nell'Era della città autorizza il **Mercato** in **Costruzioni**. Un
   costruttore usa 6 legni e 4 pietre. In **Governo → Mercato** assegna
   un adulto al banco. Il servizio inizia quando il mercante arriva sul posto.
2. Apri **Governo → Mercato → Carovane**. La prima carovana compra fino a
   6 legni a una dracma e 25 pani a due dracme ciascuno. Vende fino a due
   pietre a tre dracme ciascuna. Le visite durano 60 secondi di simulazione.
   Gli arrivi successivi hanno prezzi e disponibilità variabili. Il limite
   complessivo di esportazione è di 50 pani al giorno.
3. In **Governo → Stipendi** verifica la spesa prevista, poi attiva le paghe.
   Prima di attivarle, confronta il saldo con il netto di una giornata
   a organico invariato. Se mancano fondi puoi aspettare altre vendite.
   **Proponi 1 dracma per incarico** prepara una tariffa uniforme modificabile.
   **Proponi tariffe predefinite** ripristina le differenze fra i mestieri
   nella proposta. Conferma in fondo alla scheda e attendi l’alba per
   applicare la modifica. Puoi scegliere l’imposta separatamente.
   L'attivazione è permanente. Gli stipendi maturano da quel momento anche
   se il mercato chiude. Ogni incarico ha una tariffa giornaliera modificabile
   da 0 a 99 dracme. Puoi scegliere nessuna imposta, aliquota uniforme del
   10% o progressiva (prime 2 dracme esenti, 20% sulla terza, 30% sull'eccedenza).
   Conferma in fondo al pannello. Tariffe e imposte cambiano alle 06:00 dopo
   la liquidazione del giorno precedente.
4. Consulta **Abitanti → Registro** per borsellino, fondi familiari, lordo,
   imposte e arretrati. La paga tiene conto del tempo in ciascun incarico.
   In caso di fondi insufficienti il pagamento è proporzionale e gli arretrati
   più vecchi hanno priorità. La tesoreria protegge il maturato dagli acquisti
   di pietra. I cambi di imposta non modificano le giornate già chiuse.

Chi ha famiglia conserva metà del netto e versa il resto al fondo condiviso.
I figli adulti che formano una nuova famiglia dividono il contributo tra i
due fondi. Gli altri lavoratori senza legami familiari tengono tutto il netto.
I minori conservano le eredità fino ai 18 anni. Senza eredi il patrimonio
ritorna alla comunità.

Con gli stipendi attivi, al banco presidiato si compra automaticamente al
massimo un extra alimentare a persona tra due albe. Hanno precedenza minori e
pensionati. Gli acquisti trasferiscono denaro alla tesoreria. Le razioni
ordinarie restano gratuite. In **Governo → Mercato** imposta quanti pani
conservare e l'autonomia minima per i pasti (30–300 secondi). Entrambi i
limiti proteggono sia dalle vendite interne sia dalle esportazioni. Fame e
ripresa sospendono entrambe.

Il prezzo interno del pane parte da 1 dracma. All'alba il prezzo di mercato aumenta
del 10% in caso di domanda solvibile rimasta senza pane o scende del 10%
in caso di eccedenza, fra 0,50 e 2 dracme. Puoi imporre un minimo, un
massimo, entrambi oppure un prezzo fisso. **Libero** svuota i campi.
**Conferma** programma le nuove regole per l'alba successiva.

Le partite precedenti agli stipendi partono senza paghe attive. Chi aveva
già impostato le paghe conserva le tariffe e riceve quelle dei nuovi mestieri.

## Filiere e vestiario

In terza era apri **Costruzioni → Filiere e botteghe**. Ogni edificio
costa 6 legni e 4 pietre. Per vestire gli abitanti parti da tre edifici.

1. Nell’**ovile** assegna il pastore. La tosatura fornisce 2 lane.
2. In **tessitoria** il tessitore usa 2 lane per preparare una pezza.
3. In **sartoria** il sarto trasforma la pezza in una tunica.

Assegna da una delle botteghe il **trasportatore delle botteghe**. Serve
tutte le nuove filiere, ritira prima i lotti in scadenza e porta i prodotti
al deposito. Se lo riassegni, il carico rimane in attesa e continua a
invecchiare. Puoi riaprire gli edifici da **Lavori**. La priorità 0 sospende
i nuovi lotti. In **Scorte → Botteghe → Gestisci** regola limiti e riserve
di legno, tessuto, olio, rame e lingotti. Ogni nuovo mestiere parte da
3 dracme al giorno, modificabili in **Governo → Stipendi**.

Con paghe attive e mercante al banco, una tunica parte da 4 dracme e dura
8 giorni dalla consegna. In **Governo → Vestiario e botteghe** scegli fra
mercato libero, sussidio fino al 50% e distribuzione gratuita. Gli ultimi
due valgono in autunno e inverno. Controlla la stima di consegne e incassi
prima di confermare. Nello stesso pannello scorri i prodotti per regolare
i prezzi. Gli abiti ricamati si pagano sempre per intero.

Il caseificio trasforma il latte in formaggio. Oliveto e frantoio producono
olio, vigneto e cantina vino, l’apiario miele e cera. Le raccolte seguono
le stagioni. Formaggio, olio, miele e vino competono con il pane per l’unico
extra giornaliero. Il vino è riservato agli adulti. Se mancano razioni,
si usa anche il formaggio, una porzione per razione.

Falegnameria, tessitoria e vasaio forniscono arredi. La cava produce argilla.
L’orto aromatico e la cenere della carbonaia alimentano profumeria e
saponeria. L’orafo lavora i lingotti per bracciali e ornamenti da ricamo.
In **Abitanti** trovi abiti, durata residua, prodotti di cura e comfort.
La scheda della casa riporta gli arredi delle famiglie che vi abitano.

## Sanità e igiene

In terza era apri **Costruzioni → Sanità e igiene**. Ogni opera costa
6 legni e 4 pietre. Puoi cominciare dai servizi di quartiere anche prima
di attivare gli stipendi.

### Acqua e manutenzione

Scegli una zona vicino al falò o a una casa. Premi **Valuta** per vedere
quanti residenti in più potrebbero usare il servizio e quanti posti
resterebbero disponibili. **Autorizza** affida il cantiere ai costruttori.
Il calcolo usa i percorsi a piedi, fino a 12 passi dall’ingresso di casa
o dal falò. L’anteprima è una stima e può cambiare dopo lo sgombero.

- Un **pozzo** offre 24 posti. Una **fontana** può avvicinarne fino a 12
  alle case periferiche. Se il pozzo è saturo, serve una seconda fonte.
  Apri la scheda della fontana per cambiare il pozzo di alimentazione.
- Le **latrine** offrono 16 posti. Dopo un giorno richiedono manutenzione.
  Se passa un altro giorno senza intervento il servizio si sospende fino
  alla riparazione.
- In **Abitanti → Igiene** regola il numero di addetti, verifica la
  copertura e assegna priorità agli interventi. Gli addetti si dividono
  pulizia delle strade e manutenzioni. Le latrine prossime alla chiusura
  hanno la precedenza. Le schede delle case riportano distanza e accesso
  degli occupanti. Le carenze generano avvisi senza causare malattie.

### Freddo e visite

Il primo inverno con effetti sulla salute inizia almeno otto giorni dopo
l’apertura del mercato presidiato con paghe attive. Nelle partite precedenti
alla fase 4 il conteggio parte alla prima apertura rilevata dopo il caricamento.
In autunno consulta **Stagioni e meteo** per sapere quanti addetti all’aperto
rischiano di arrivare all’inverno senza un capo in buono stato.

Un’ora all’aperto in inverno aggiunge 1 punto di esposizione, 2 sotto la
neve. Tuniche e abiti ricamati dimezzano l’accumulo. Da 8 punti il lavoro
manuale all’aperto procede al 90%. A 16 l’abitante rientra spontaneamente
e riposa finché scende sotto 8, conservando incarico e paga.

In **Abitanti → Salute** controlla i casi e assegna un medico dopo aver
costruito l’**infermeria**. Il medico raggiunge a casa o al falò chi ha
più bisogno. La visita dura mezz’ora di gioco. Il recupero al riparo passa
da 4 a 6 punti all’ora, oppure a 8 con un rimedio. In **erboristeria** lo
speziale trasforma 2 erbe in una dose. Il trasportatore delle botteghe la
consegna all’infermeria, che gestisce fino a 12 dosi. Puoi riservare erbe
alle cure. Le paghe giornaliere iniziali sono 4 dracme per il medico e
3 per lo speziale e ciascun addetto all’igiene.

In **Governo → Sanità** scegli l’assistenza pubblica gratuita, sovvenzionata
con un contributo secondo disponibilità fino a 1 dracma, o privata a 1 dracma.
La quota viene prenotata alla partenza e incassata solo a visita conclusa.
Chi non può pagare la tariffa privata conserva il turno e recupera spontaneamente.

Puoi dichiarare l’**emergenza sanitaria** anche a tesoreria vuota. Tutte le
visite ancora da completare diventano gratuite e le erbe disponibili vanno
all’erboristeria. Puoi revocarla o farla terminare quando si esaurisce la
coda, incluse le visite in corso. Il prototipo simula malesseri temporanei.
Epidemie e decessi per malattia restano obiettivi del [progetto sanitario](HEALTH_DESIGN.md).

## Dal grano alla tavola

Dopo la prima consegna di grano, apri **Costruzioni** per autorizzare
mulino, forno e pollaio. Ogni edificio richiede 6 legni, 4 pietre e un
costruttore. Puoi realizzarne uno per tipo. In **Lavori → Alimentazione**
apri l'edificio e assegna un adulto. Un solo trasportatore serve tutte e tre
le strutture. I nuovi mestieri sono gestiti manualmente.

| Incarico | Materiali per ciclo | Risultato | Tempo di lavoro |
|---|---|---|---|
| Mugnaio | 2 grani | 2 farine | 12 s |
| Fornaio | 2 farine e 1 legno | 5 pani | 16 s |
| Allevatore | 1 grano | 2 uova | 30 s |
| Trasportatore | Un carico per viaggio | Farina al forno, pane e uova al deposito | Dipende dalla distanza |

Per produrre uova bastano pollaio, allevatore e trasportatore. Per il pane
servono entrambi gli edifici e tre lavoratori. I contadini continuano a
consegnare il raccolto. In **Scorte** sono distinti i posti occupati e
le razioni intere. Ogni alimento occupa un posto. Bacche, funghi, pane, uova e
provviste valgono una razione ciascuno. Servono due grani per un pasto.
Un grano spaiato resta disponibile per il pollaio o per il prossimo raccolto.
La farina in lavorazione non alimenta il villaggio.
I pasti usano prima gli altri alimenti. Mulino e pollaio sospendono il
prelievo se resterebbero meno di 30 secondi di cibo o durante la ripresa
dalla fame. Pane e uova valgono una razione ciascuno solo alla consegna.

I salvataggi conservano incarichi, lavorazioni, prodotti e carichi in viaggio.
Il cibo dei vecchi salvataggi resta commestibile. Il conteggio del grano
disponibile per le lavorazioni parte dalla prima nuova consegna.

## Limiti del deposito

Dopo la prima consegna di grano, in **Scorte → Alimenti → Limiti** puoi
regolare separatamente grano, pane, uova, funghi e bacche. **−5** e **+5**
modificano il massimo in unità fisiche. **Libero** consente di usare tutto
lo spazio disponibile, anche dopo un ampliamento. È la scelta iniziale
anche per le partite salvate prima dell'introduzione dei limiti.

Con 160 posti e un limite di 80 grani, il grano può occupare al massimo
metà deposito nelle nuove consegne. Gli altri alimenti condividono il resto.
Abbassare il limite non elimina le eccedenze. Le consegne riprendono quando
la quantità scende sotto il limite. A zero si fermano del tutto. I prodotti
in attesa restano nei campi, nelle botteghe o in mano agli abitanti.

## Conservazione delle scorte

La durata parte dalla consegna al deposito. In **Scorte → Consumi** trovi la prima
scadenza, la quantità coinvolta e il totale delle unità deteriorate. Negli
ultimi 30 secondi compare un avviso. Il tempo è quello della simulazione.

| Alimento | Deposito | Granaio completato |
|---|---:|---:|
| Funghi | 2 min | 4 min |
| Bacche | 3 min | 6 min |
| Pane | 4 min | 8 min |
| Uova | 5 min | 10 min |
| Grano | 12 min | 24 min |

Il granaio dimezza la velocità di deterioramento anche per le scorte già
presenti. Per ogni alimento si prelevano prima le unità più vecchie.
Le provviste generiche restano stabili. Raccolti in campo, carichi e prodotti
nei laboratori iniziano a invecchiare solo quando entrano nel deposito.
Nei vecchi salvataggi gli alimenti privi di scadenza partono freschi.

## Politiche alimentari

Dalla seconda era apri **Scorte → Consumi → Politiche alimentari**. La scelta vale per
tutto il villaggio, anche con gli incarichi delegati. Il fabbisogno, l'autonomia
e le riserve si aggiornano subito. Resta invariata la frazione di pasto maturata.

| Politica | Razioni per abitante al minuto | Fiducia |
|---|---:|---:|
| Razionamento | 0,75 | −10 |
| Ordinaria | 1 | 0 |
| Abbondanza | 1,25 | +5 |

Gli abitanti alternano bacche, funghi, uova e pane disponibili. Poi usano le
provviste generiche e infine il grano. **Comunità** mostra quanti alimenti
diversi hanno mangiato negli ultimi 120 secondi di gioco. Dal secondo tipo
ogni alimento aggiunge 5 punti di fiducia fino a 15. Il grano conta, le
provviste generiche sono escluse. Durante la fame una penalità di 20 punti
sostituisce sia il bonus di varietà sia l'effetto della politica sulla fiducia.

La fiducia effettiva determina il ritmo degli arrivi. I modificatori della
tavola sono temporanei e non si accumulano cambiando politica. I salvataggi
precedenti ripartono dalla politica ordinaria e senza memoria dei pasti.

## Vita quotidiana

Dalla fondazione, apri **Abitanti** per vedere il nome, l'alloggio,
l'incarico e l'attività di ciascun cittadino. **Mostra** centra la visuale
sulla persona o sulla casa in cui dorme. I nomi dipendono dal seme e
dall'ordine di arrivo. La prima casa libera ospita chi aspetta da più tempo.
Una casa in legno ha un posto e una casa di pietra ne ha due.
Seleziona una casa per vedere chi ci abita e quanti letti sono liberi.

La partita comincia alle 06:00. A velocità normale un giorno dura sei minuti.
La luce cambia gradualmente e la mappa dei biomi mantiene i colori originali.
Gli abitanti iniziano a rientrare fra le 21 e le 22 e si svegliano fra le
4 e le 5. Chi è senza casa cerca posto vicino al falò. Le consegne in corso
hanno precedenza sul riposo. Se il deposito è pieno, il carico rimane
all'abitante. Con scorte basse o razioni in attesa, contadini e raccoglitori
possono lavorare anche di notte. I soldati in missione seguono le regole del
[servizio militare continuativo](#servizio-militare-continuativo).
Consumi e crescita dei campi continuano.

Il salvataggio conserva l'orario, i nomi, le dimore e il riposo. Caricando
una partita precedente, il primo giorno parte alle 06:00 e vengono assegnati
i posti già disponibili.

### Stagioni e meteo

Seleziona l’orologio nella fascia superiore per aprire **Stagioni e meteo**.
Il villaggio nasce alle 06:00 di una giornata serena di primavera. A mezzanotte
inizia l’estate, poi arrivano autunno e inverno. Ogni stagione occupa un giorno
del calendario e il ciclo completo dura 24 minuti a velocità normale.
L’invecchiamento degli abitanti segue il ritmo già previsto di un anno al giorno.

Le previsioni coprono le prossime 24 ore di gioco. Il tempo può cambiare
alle 00:00, 06:00, 12:00 e 18:00. La sequenza dipende dal seme della mappa
e dall’orario salvato. La pausa ferma anche pioggia, neve e foglie.

Fino alla prima consegna di grano la crescita resta al 100%. In seguito
la velocità di base è del 110% in primavera, del 100% in estate e autunno
e dell’80% in inverno. La pioggia aggiunge 20 punti percentuali, il caldo
intenso ne toglie 25, il temporale 10 e la neve 20. Con cielo sereno o nuvoloso
vale la velocità della stagione. La resa e il tempo di mietitura restano invariati.

Il tempo indicato sui campi considera anche i cambiamenti previsti. In estate
il caldo rallenta la crescita tra mezzogiorno e le 18:00. In inverno nevica
sempre fra le 06:00 e mezzogiorno. Controlla l’autonomia in **Scorte → Consumi** prima
di spostare i raccoglitori su altri incarichi.

### Famiglie e crescita

Ogni giorno di gioco equivale a un anno di età. I fondatori e gli abitanti
che arrivano dall'esterno sono adulti. In **Abitanti** trovi età, genitori,
figli e il numero di persone abbastanza grandi per ricevere un incarico.
Con **Solo famiglie** puoi limitare l'elenco ai genitori e ai loro figli.

Un giorno dopo la prima consegna di grano, due abitanti alloggiati fra i
18 e i 45 anni possono formare una famiglia. Serve un letto libero e cibo
per almeno un minuto per tutti, incluso il nuovo nato. Una carestia o la
successiva fase di ripresa sospendono le nascite. Il villaggio può avere
al massimo una nascita al giorno e ogni coppia cresce un solo figlio.
**Sospendi arrivi** riguarda solo chi viene da fuori.

Ogni bambino occupa un letto normale e consuma una razione come gli adulti.
Alla nascita il villaggio cerca una casa di pietra dove il figlio possa
vivere con uno dei genitori. Gli altri abitanti coinvolti ricevono i letti
liberati dal trasferimento. Le coppie di genitore e minore già conviventi
mantengono la loro casa. Se mancano case adatte, il bambino conserva
il proprio letto e il villaggio riprova al completamento di una casa
o quando si libera un alloggio per un decesso.

In **Abitanti → Registro → Solo famiglie**, apri la scheda del minore.
Con **Scambia i letti dei genitori** scegli quale dei due vive con il figlio.
Il figlio rimane nella stessa casa. La scelta viene salvata con il villaggio.
Anche i vecchi salvataggi riuniscono i minori con un genitore dove possibile.

Fino a 5 anni il bambino resta
vicino a casa, poi si sposta fra casa e falò. A 12 anni entra nell'adolescenza.
A 18 anni si aggiunge agli adulti disponibili senza cambiare gli incarichi
già assegnati. Il messaggero annuncia nascite e maggiore età.

Le pose cambiano a 5, 12, 18 e 65 anni. I più piccoli, i bambini, gli
adolescenti e gli anziani hanno animazioni dedicate per la camminata e il
riposo. Gli anziani si riconoscono dai capelli chiari e dal bastone.

### Pensionamento e memoria

A 65 anni gli abitanti vanno in pensione. Conservano il posto letto e
consumano cibo. Di giorno passeggiano fra casa e falò. Se un adulto è
libero, subentra nel posto lasciato vacante. Altrimenti la squadra perde
un addetto e il messaggero segnala il settore interessato. I mandati
restano attivi. Per i contadini si aggiorna anche il campo di appartenenza.

La morte naturale avviene fra 78 e 90 anni. Il posto letto torna disponibile
e i familiari conservano i nomi dei parenti scomparsi. In **Abitanti → Registro**,
in fondo all'elenco completo, **In memoria** riporta il totale dei decessi
e i nomi e le età degli ultimi venti abitanti scomparsi.
Nelle partite precedenti gli abitanti che hanno già superato una soglia
di età la applicano alla ripresa della simulazione.

## Salvare e riprendere il villaggio

Dopo la fondazione scegli **☰ → Salva villaggio**. Esiste un solo slot
manuale. Per sostituirlo serve conferma. Prima di chiudere salva i progressi.
Alla prossima apertura scegli **Riprendi villaggio** sulla mappa iniziale.
Da una partita in corso puoi usare **☰ → Carica**. Il villaggio si riapre
in pausa sul falò. Premi **×1** per ripartire.

Il salvataggio conserva il seme, le risorse raccolte, gli abitanti con i carichi,
le scorte, la progressione, i cantieri, le strade, i campi e il mandato.
Gli abitanti ricalcolano i percorsi e i ricercatori rientrano dalla porta.
Messaggi, statistiche recenti e rapporti ripartono con la nuova sessione.
Il file `villaggio.save` si trova in `Application.persistentDataPath`.
Il gioco verifica il contenuto e, se il file è danneggiato, prova l'ultima
copia valida `villaggio.save.bak`. Il comando F3 **Salva ora** riguarda
solo i rapporti di bilanciamento.

## Udienze del villaggio

Dalla seconda era il registro **Udienze** mostra quante richieste attendono
risposta. Ogni richiesta compare una volta. Puoi lasciarla aperta senza
scadenza, accoglierla oppure respingerla definitivamente senza spendere risorse.
Il registro conserva anche le decisioni prese e viene salvato con il villaggio.

| Richiedenti | Quando si presentano | Decisione disponibile |
|---|---|---|
| Boscaioli | Deposito del legno pieno con boscaioli assegnati | Spendere 3 pietre per 4 posti in più nella legnaia |
| Famiglie | Almeno una razione in attesa | Richiedere una scorta di 30 secondi di cibo prima di accogliere nuovi abitanti. La regola si può disattivare in Governo |
| Contadini | Prima consegna di grano | Scegliere fra casse per altri 20 posti al costo di 4 legni e falci per tutti i campi al costo di 4 pietre |

Con le falci, il raccolto successivo rende un grano aggiuntivo per ogni
gruppo di tre celle, arrotondando il numero di gruppi per eccesso. Un campo
3 × 3 passa da 36 a 39 grani con le impostazioni iniziali. Il grano già
raccolto resta invariato. La scelta vale anche per i nuovi campi.

## Comunità

Dalla seconda era **Comunità** mostra tre valori per l'intero villaggio.
Il benessere dipende dal riparo (fino a 50 punti in proporzione agli abitanti
alloggiati) e dal cibo (50 punti con scorte regolari, 35 con scorte basse,
15 durante la ripresa e 0 con razioni in attesa).

La fiducia di base parte da 50 e il malcontento da 0. Accogliere una richiesta dà
8 punti di fiducia e toglie 6 di malcontento. Respingerla toglie 8 punti
di fiducia e aggiunge 12 di malcontento. Rimandare lascia invariati i valori.
La fame e la mancanza di alloggi peggiorano entrambi gli indicatori nel tempo.
Dopo la ripresa, con pasti e ripari garantiti, il malcontento scende e la
fiducia di base risale fino a 50. I vecchi salvataggi partono dai valori iniziali.

| Condizioni | Tempo per un nuovo arrivo a condizioni costanti |
|---|---|
| Fiducia fino a 35 oppure malcontento da 60 in su | 80 secondi |
| Benessere 100, fiducia almeno 65 e malcontento sotto 25 | 50 secondi |
| Altri casi | 60 secondi |

Il messaggero segnala il rallentamento senza mettere in pausa la partita.
Restano validi i requisiti di alloggio e cibo. Se al termine del conteggio
manca la riserva richiesta, l'arrivo attende il rifornimento.

## Governo e interfaccia del villaggio

La fascia superiore mostra legno, pietra, cibo, abitanti e letti; giorno, ora,
pausa e velocità restano a destra. **Spazio** mette in pausa o riprende alla
velocità precedente (×1 all’avvio). **1**, **2** e **3**, anche sul tastierino
numerico, avviano il tempo rispettivamente a ×1, ×2 e ×3.
La barra inferiore apre **Lavori**,
**Costruzioni**, **Scorte**, **Abitanti**, **Governo** e **Sapere**.

**Lavori**, **Costruzioni**, **Scorte**, **Abitanti**, **Governo**, **Sapere** e **Cronaca** condividono una finestra centrale.
Scegli una categoria a sinistra e una scheda a destra. Per cambiare pagina
usa le frecce o la rotella. Trascina la barra del titolo per spostare la finestra
o fai doppio clic sulla barra per ricentrarla. La posizione viene salvata e
condivisa tra le sette sezioni. Trascina l’angolo inferiore destro per regolare
la dimensione delle sette finestre. Un doppio clic sullo stesso angolo
ripristina quella iniziale.

In **Lavori → Villaggio** usa **−** e **+** per cambiare gli incarichi.
La scheda **Contadini** riporta il totale. Seleziona un campo sulla mappa
per assegnare i contadini a quel campo.
In **Scorte → Alimenti** il numero indica le unità in deposito. La barra
mostra la quota di ciascun alimento sul totale presente, comprese le
provviste. A deposito vuoto tutte le barre sono vuote.

In **Abitanti → Registro** scegli una persona per vedere nome completo, età,
alloggio e attività. **Mostra** centra la mappa e apre la scheda personale.
**Famiglie** mostra chi ha legami familiari e **Alloggi** elenca le case
con i posti occupati e i nomi degli abitanti. In **Comunità** trovi il
benessere e la memoria del villaggio. **Salute** e **Igiene** sono disponibili
dalla terza era.

**Governo** separa politiche e **Udienze**.
In **Sapere → Ricerche** seleziona una scheda per vedere cosa sblocca e
quanto manca alla scoperta. Le consegne fanno avanzare Utensili primitivi
e Muratura. Puoi avviare, sospendere e riprendere Agricoltura. In
**Ricercatori** assegni gli abitanti alla casa del sapere e in **Ere**
controlli i requisiti per il passaggio successivo.

Selezionando una persona, una casa, un campo o un
edificio, la sua scheda compare in una posizione fissa a destra. Sui piccoli
schermi gestione e selezione si alternano. Il tutorial resta un obiettivo
comprimibile in alto a sinistra. **Cronaca**, in basso a sinistra, apre i
messaggi anche senza notizie non lette; l'avviso delle richieste apre le Udienze.
Il menu **☰** ospita salvataggio, caricamento e pausa automatica per carenza
alimentare. **Esc** chiude la vista visibile o annulla il tracciamento del campo.
Disposizione e riferimento visivo sono in [Interfaccia](UI_LAYOUT_DESIGN.md).
Le assegnazioni iniziano sotto il controllo diretto del sovrano.

Dalla seconda era, in **Governo → Politiche**, puoi confrontare tre candidati.
Seleziona un ritratto per leggere le priorità e la valutazione del villaggio.
Con **Mandato** puoi impostare le autorizzazioni prima della nomina.
Premi **Nomina** per conferire il mandato. Da **Gestisci** puoi modificarlo,
sospenderlo o revocarlo. Per cambiare persona revoca il mandato. Gli
incarichi esistenti restano attivi.

**Accoglienza** raccoglie le decisioni sugli arrivi. Il numero accanto a
**Udienze** indica quante richieste attendono una risposta. In **Mercato**
trovi le città scoperte e, dalla terza era, le funzioni commerciali.

- **Clea**, prudente, rinforza la raccolta prima che le scorte scendano sotto
  l'obiettivo. Aggiunge un margine pari a 30 secondi di consumo, arrotondato
  per eccesso ed entro la capienza del deposito.
- **Doro**, pratico, cerca prima la pietra e poi il legno mancanti al cantiere.
  Tiene conto della riserva di pietra quando è attiva una campagna di miglioramenti.
- **Mirto**, previdente, può inviare un contadino nei 10 secondi che precedono
  la maturazione del grano. La coltura mantiene i suoi tempi di crescita.

Scegli i lavori autorizzati, il limite complessivo di lavoratori e l'obiettivo
di scorte alimentari. In caso di razioni mancate tutti danno precedenza alla
raccolta di cibo se autorizzata. La ricerca, le spese e l'apertura dei cantieri
restano sotto il tuo controllo. I salvataggi precedenti conservano il profilo
prudente con Clea e quello pratico con Doro.

Dopo la scoperta dell'agricoltura puoi attivare **Contadini nei campi esistenti**.
Ogni 10 secondi di gioco l'amministratore può cambiare un incarico. Tra i campi
privilegia il trasporto del grano pronto e il raccolto. Distribuisce un primo
contadino per campo attivo prima di assegnare aiutanti, libera chi attende la
crescita e torna ad assegnare personale quando il grano matura. Se vuoi delegare
solo i campi, deseleziona gli altri lavori. I contadini già assegnati contano
nel limite. Se il totale lo supera, le decisioni si fermano finché rientra.

Puoi sospendere o revocare la delega. Modificare a mano un lavoro generico
o il numero di contadini in un campo delegato sospende l'intero mandato.
Le decisioni recenti sono consultabili in **Governo**. Il salvataggio conserva
le autorizzazioni. Nei vecchi salvataggi la delega agricola parte disattivata.

Apri **Cronaca** in basso a sinistra per sfogliare le notizie della sessione,
dalla più recente. Usa **Da leggere** e **Urgenti** oppure scegli **Villaggio**,
**Udienze**, **Commercio** o **Spedizioni**. Seleziona una riga per leggere i
dettagli e vedere giorno e ora dell’evento. **Segna tutti come letti** azzera
i non letti di tutte le categorie e conserva lo storico.

Una carenza alimentare effettiva genera un avviso urgente e di norma mette
in pausa il gioco. **Riprendi** ripristina la velocità precedente solo se la
pausa è scattata per l’avviso. Puoi disattivarla nel menu **☰**.

Gli scontri armati, i messaggeri fisici e l'amministrazione di più territori non sono ancora
implementati. La direzione futura è in [Governo e identità](GOVERNANCE_DESIGN.md).

## Prototype and development

Research progression and the agreed implementation phases are documented in
[Research design](RESEARCH_DESIGN.md) (Italian; implementation status and planned features).

Il rapporto di bilanciamento viene registrato automaticamente durante il Play mode.
I file sono in `BalanceReports/` nella radice del repository, con una cartella per
sessione e `index.csv` come indice. Apri `summary.txt` per il riepilogo, `metrics.csv`
per flussi e tempi di lavoro, `timeseries.csv` per lo storico ed `events.jsonl` per
la cronologia. F3 offre **Apri archivio** e **Salva ora**. Il salvataggio avviene ogni
10 secondi reali e alla chiusura del Play mode. Le build usano la cartella dati
persistenti dell'applicazione. Ambito attuale e sviluppi sono descritti in
[Telemetry design](TELEMETRY_DESIGN.md).

Open `Game` in the Unity version listed in `Game/ProjectSettings/ProjectVersion.txt`.
After changing the terrain catalog or campfire art, save the scene and run
**Echi → Check Island Scene**. The same references are checked when building
the island scene. For an end-to-end check, enter Play mode and place a campfire
on clear green ground. Three villagers should appear, initially without built shelter.

Keep `IslandBiomeCatalog.cs` and its Unity-generated `.meta` file together.
The art importer treats the campfire PNG as a single sprite. If its import
mode changes, reassign the imported sprite in the scene before sharing it.

The campfire uses a 16x16 pixel sprite with a gentle four-frame flame idle;
its stones and logs stay fixed, and the animation pauses with the simulation.
Founding also creates a temporary
storage cart with four visual load states, from empty to loaded, based on the
combined wood, stone and food stocks relative to their current capacities.
Deliveries, spending and loading a village update the displayed cargo.
Art sources, prompts and native pixel previews are in `ArtSources/Founding`;
`Tools/Art/Export-FoundingSprites.ps1` reproduces the exports. Run
**Echi → Check Founding Art** to check imports and load-state transitions.

## First village tutorial

In IslandBiomeDemo, **La prima scintilla** guides the actual village through
campfire placement, the first food delivery, three founder homes, a fourth
resident after a fourth home, and primitive tools. The remaining six steps cover
masonry, the first stone house, entry into the second era, the research hall,
agriculture and the first grain delivery. Assign jobs with the highlighted **+** controls;
the guide observes real results and recognises objectives completed early.
Wood already spent on housing still counts toward the tools discovery.

The first food delivery produces a short golden ring at the campfire.
Only grain accepted at the store completes the final step. Foraged food,
standing crops and grain still in transit do not count.
**Salta tutorial** dismisses only the guide. Neither skipping nor finishing
changes scenes, recreates the village, or grants resources. Research and debug
panels temporarily hide the guide so their controls remain accessible.
The isolated forest prototype keeps its existing introduction.

Manual saves include the tutorial stage and dismissal. Run **Echi → Check Tutorial Rules** in Unity
to verify accepted food deliveries, actions performed early, progress retained
after spending resources, and village continuity when skipping or finishing.
**Echi → Check Village Resources** checks berry regrowth and permanent clearing.
**Echi → Check Tutorial Play Loop** runs the opening with real workers at an
accelerated simulation speed, continues until five homes are completed to check
builder access after primitive tools, then exits Play mode. Run it from a single saved
scene outside Play mode; it restores the previously open scene afterward.
On a validation copy, the Unity batch entry point `DevelopmentPlayValidation.RunHarvestTutorial`
checks the full progression through the first grain delivery.

## Primitive food gathering

In IslandBiomeDemo, place the campfire and assign **Raccoglitori** with the work
panel. Workers gather the existing mushroom and berry-bush props and carry food
to the shared depot. Mushrooms provide 2 food and berry bushes 4; sources are
exclusive to one gatherer at a time and disappear when depleted. Partial stocks
survive chunk unloading/reloading within the current world session. Berry bushes
regrow one food every 60 simulation seconds, up to four, including while unloaded.
Mushrooms remain finite. Clearing a source for construction permanently cancels
its regrowth, including when the depleted bush is temporarily invisible.

The village starts with 15 food and stores up to 40. Consumption is distributed
over simulation time, averaging one ration per resident every 60 seconds under the ordinary policy. An empty
depot signals low stocks; only an unpaid due ration creates a shortage. Deliveries
pay pending rations first, with arrears capped at one ration per resident.
Shortages pause arrivals without discarding their progress; after arrears are paid,
15 stable simulation seconds allow the timer to resume. A spare bed and one stored
ration are required at arrival. Low stocks alone do not pause the timer, and depot
capacity does not impose a population limit. Hunger does not kill residents.
The stock panel shows demand, recent net production and consumption, reserve autonomy,
pending rations and arrival status. All rates use simulation minutes, including
at accelerated speeds. These are initial prototype balance values; current rules
and deferred extensions are documented in [Food design](FOOD_DESIGN.md).
Food gathering
currently targets the biome world, not the isolated forest fallback scene.
Natural resources follow the existing biome decoration catalog. Founding a
village seeds only reachable pebbles for primitive tools: exactly the configured
pebble requirement (6 by default), in deposits of up to two. Deposits are at least
8 cells from the campfire along one axis and 6 cells apart, preferring distant,
widely separated positions. Wood, food and rocks come from natural generation.

Run **Echi ? Check Foraging Rules** in Unity to check resource ownership,
depletion, retained stock, depot capacity, workforce assignments and hunger.

## Mappa dei biomi

In IslandBiomeDemo la partita comincia sulla carta dei biomi. Spostati con
WASD o le frecce e cambia scala con la rotellina. Prima dell'arrivo la carta
mostra la geografia generale, senza svelare singole risorse o terreno dettagliato.

1. Clicca vicino a un bosco. Puoi spostare il segno con un altro clic.
2. Premi **Porta qui i tre coloni**. Il gioco cerca una radura entro 12 celle
   per asse, con spazio per falò, deposito e prima casa, ciottoli iniziali,
   un albero e una fonte di cibo raggiungibili. Se non la trova, resta sulla
   carta e consente di riprovare senza mostrare il terreno.
3. All'arrivo la zona diventa definitiva. I tre coloni vedono 11 celle intorno
   alla radura. Piazza il falò entro 8 celle dal centro quando è verde.
   Il centro stesso è un punto valido.

Il falò rivela un raggio di 26 celle e ogni abitante scopre altre 4 celle
di raggio lungo il proprio percorso. Le zone conosciute restano visibili
anche dopo il caricamento. La telecamera non sposta le nuvole. I campi
richiedono un'area già scoperta. Dopo la fondazione la rotellina permette
di tornare alla carta e **H** la ricentra sul villaggio.

La fondazione conserva i requisiti di terreno libero e risorse iniziali. Quando
si esplora lontano, i chunk intorno al villaggio restano caricati per consentire
agli abitanti di continuare le attività; i lavoratori fuori dalle aree caricate
restano soggetti ai normali limiti dello streaming.

## Spedizioni

### Prova rapida in Unity

Apri [ExpeditionDemo](Game/Assets/Scenes/ExpeditionDemo.unity) e premi **Play**.
Il villaggio di prova parte nella seconda era con tre adulti e scorte piene.
La visuale segue l'esploratore verso est. Solo in questa scena i cinque luoghi
sono disposti lungo il primo tragitto, sul terreno del seme 1234.

- Usa **×3** per accelerare. Il contatore in alto mostra le scoperte in viaggio.
- **Visuale libera**, WASD o la rotellina interrompono l'inseguimento.
  **Segui esploratore** lo riattiva.
- Al primo rientro l'incarico termina. Apri **Cronaca** per leggere i rapporti
  e premi **Mostra luogo** più volte per rivedere le cinque sprite sul terreno.
- Apri **Lavori → Esplorazione → Miniere** dopo il primo rientro. Le scorte iniziali
  bastano per aprire un giacimento e assegnare un minatore.
- Per provare il caricamento, salva dal menu durante il tragitto e scegli
  **Carica**. Riparti con **×1**. La scena usa uno slot di prova separato.
  Esci e rientra in Play per ricominciare da zero.

### In una partita normale

Dalla seconda era, in **Lavori → Esplorazione**, premi **Prossima meta**
per scegliere tra Automatica, Nord, Est, Sud e Ovest. Assegna un adulto
libero come esploratore. Puoi seguirne la posizione con **Mostra esploratore**
o richiamarlo. Il cambio di direzione vale dalla partenza successiva.

L'esploratore raggiunge il deposito, cerca una meta sconosciuta entro 56
passi percorribili e prende una razione extra. Non parte se manca una meta,
durante la fame o la ripresa, oppure se resterebbero meno di 30 secondi
di scorte. Il turno di riposo e la fame lo richiamano automaticamente.
Durante il viaggio rivela un raggio di 8 celle. Al rientro la cronaca indica
quante nuove celle ha scoperto. Se resta assegnato, prepara un'altra spedizione.
Il salvataggio conserva viaggiatore, meta, direzione e rientro.

Il limite di percorso mantiene le spedizioni nella zona caricata attorno al
villaggio sulla mappa attuale.

### Luoghi scoperti

Oltre le 26 celle iniziali del falò, l'esploratore può avvistare giacimenti
di rame e di ferro, rovine antiche, templi abbandonati
e monumenti leggendari. Il rame è la scoperta più frequente e il monumento
la più rara. Il seme della mappa determina le posizioni candidate e il tipo
di luogo. Sono ammesse solo celle percorribili e libere.

Durante l'andata e il ritorno, i luoghi entro 8 celle dall'esploratore
appaiono sul terreno e sulla carta dei biomi. Al rientro al deposito, anche
dopo un richiamo, **Cronaca** riporta per ogni nuova scoperta il nome
dell'esploratore, la direzione e la distanza dal falò. Il salvataggio conserva
i luoghi e i rapporti ancora da consegnare. Nelle partite precedenti si possono
scoprire luoghi anche attraversando zone già note.

### Miniere di rame e ferro

Dalla seconda era, dopo il rapporto dell’esploratore, apri **Lavori → Esplorazione → Miniere**.
**Mostra** centra la visuale sul giacimento. Per autorizzare l’apertura
servono 6 legni, 4 pietre e un percorso dal deposito. L’ingresso appare
subito. Puoi aprire più miniere e assegnare un solo adulto alla volta.

Il minatore raggiunge il sito, estrae 2 unità in 12 secondi di simulazione
e le porta al deposito. In **Scorte** il rame e il ferro grezzi aumentano
alla consegna. Il tempo dei viaggi dipende dal percorso. Se cambi miniera
o liberi il minatore, il lavoro parziale resta sul sito e l’abitante completa
la consegna di un eventuale carico. Il salvataggio conserva questi progressi.

Per ora i giacimenti non si esauriscono e le scorte di minerale non hanno
un limite.

### Dalla miniera ai lingotti

Alla prima consegna di rame o ferro si sblocca **Costruzioni → Metallurgia**.
Puoi autorizzare una carbonaia e una fonderia. Ciascun edificio richiede
6 legni, 4 pietre e un costruttore. A lavori conclusi, apri gli edifici
in **Lavori → Metallurgia** per assegnare un adulto a ciascuno.

| Edificio | Incarico | Materiali per ciclo | Risultato | Tempo di lavoro |
|---|---|---|---|---|
| Carbonaia | Carbonaio | 2 legni | 2 unità di carbone | 12 s |
| Fonderia | Fonditore | 2 unità di rame o di ferro e 1 carbone | 1 lingotto del metallo scelto | 18 s |

La carbonaia lavora quando ci sono almeno 6 legni, così ne lascia 4 per
gli altri lavori. Si ferma se la nuova produzione supererebbe le 8 unità
di carbone. La fonderia alterna rame e ferro quando entrambi sono disponibili.
Se manca un minerale, usa l’altro. Il metallo scelto resta lo stesso per
tutto il ciclo.

Gli abitanti lavorano presso gli edifici. Al termine di ogni ciclo i
materiali e i prodotti si aggiornano direttamente in **Scorte**. Non serve
un trasportatore. Puoi sospendere il lavoro liberando l’addetto e riprenderlo
anche dopo un salvataggio.

### Fucina e utensili

Al primo lingotto apri **Costruzioni → Metallurgia** e autorizza la fucina
per 6 legni e 4 pietre. A edificio completato, scegli **Lavori → Metallurgia
→ Fucina**, assegna un fabbro e premi **rame** o **ferro** accanto alla
dotazione che vuoi ordinare. Ogni ordine richiede 20 secondi di lavoro,
1 lingotto del metallo scelto e 1 carbone.

- Le **asce** velocizzano il taglio dei boscaioli.
- I **picconi** velocizzano l’estrazione di pietra dalle rocce e di minerale
  dalle miniere. La raccolta di ciottoli resta invariata.
- Le **falci** velocizzano la mietitura. Il bonus di resa delle falci ottenute
  tramite le Udienze continua a valere separatamente.

Il rame aumenta la velocità di lavoro del 25%, il ferro del 50%. I tempi di
viaggio restano invariati. Ogni dotazione vale per tutti gli addetti presenti
e futuri. Puoi scegliere direttamente il ferro o sostituire il rame con il
ferro. I due bonus non si sommano. In **Scorte** trovi le dotazioni in uso.

La fucina accetta un ordine alla volta e consuma i materiali al completamento.
Senza carbone il lavoro si ferma. Liberare il fabbro conserva i progressi,
annullare l’ordine li azzera. Il salvataggio conserva l’ordine in corso e gli
utensili già consegnati.

## Food balance and world seeds

IslandBiomeDemo chooses a random seed for each new game. The actual seed
appears in F3 and in the balancing manifest, together with the founding position
and the world configuration. To reproduce a map, disable **Randomize Seed On Play**
on InfiniteBiomeWorld and enter the recorded **Seed** before Play mode. Founding
position and camera exploration also affect which sources are available to workers.

The same component exposes **Berry Regrowth Seconds**, **Berry Food Capacity**,
**Mushroom Food Capacity** and **Food Gather Seconds**. Defaults are one regrown berry every 60 simulation seconds, four food per bush,
two per mushroom source and 0.8 simulation seconds per harvest. Set them before Play mode.

Telemetry includes harvested and regrown food, search attempts without an available
source, loaded food stock, food stock within 32 world units of founding, food-worker
travel distance and failed outbound trips. These describe registered/loaded sources
and do not certify path reachability or total map abundance. The counters and
configuration permit comparing different seeds using the same balance settings.

**Echi ? Check Village Resources** checks custom regrowth intervals and telemetry.
**Echi ? Check Food Across Seeds** compares five fixed seeds and writes
`Game/Temp/food-seeds.csv` (relative to the repository). Run the latter from a saved
scene outside Play mode. It checks repeatable founding suggestions and local food
availability, rather than a complete survival playthrough.

## Seconda era e agricoltura

Dopo la muratura, dal pannello Costruzioni avvia i miglioramenti delle case e scegli
riserva minima di pietra e priorità fra nuove case e upgrade. La campagna riguarda
le case già completate al suo avvio. Ogni miglioramento costa 6 pietre e aggiunge
un posto al termine dei lavori. La sospensione lascia terminare il lavoro avviato.

**Sapere → Ere** mostra i requisiti della seconda era. Dalla nuova era,
puoi sospendere gli arrivi, autorizzare la casa del sapere e il granaio. Entrambi
costano 6 legni e 4 pietre e vengono realizzati dai costruttori sui lotti collegati.
Il granaio aggiunge 120 posti al deposito alimentare condiviso e dimezza la velocità di deterioramento.

Clicca la casa del sapere per aprire la finestra sopra l'edificio. Da lì assegni
fino a 2 ricercatori e avvii o sospendi Agricoltura. L'avvio costa 4 legni e 2 pietre,
una volta sola; il progetto richiede 30 secondi di lavoro complessivi sul posto.
I ricercatori assegnati raggiungono la porta ed entrano nell'edificio, anche
quando attendono una ricerca; se riassegnati escono prima di iniziare altri lavori.

Dopo la scoperta scegli **Traccia campo** nella sezione Costruzioni. Trascina un
rettangolo di terreno libero e raggiungibile, fino a **15 tile**. L'anteprima
mostra la griglia, le dimensioni, il legno necessario, i posti per i contadini e
la resa prevista. Il bordo verde indica che puoi rilasciare per creare il campo.
Con il bordo arancione, il pannello spiega cosa impedisce il piazzamento.
Per annullare usa **Annulla**, il tasto destro o Esc.
Le nuove case lasciano una tile di distanza dal campo, anche in diagonale.
Questa fascia resta percorribile e può ospitare strade.
Clicca un campo piazzato e scegli **Rimuovi campo**, poi conferma. I contadini
assegnati tornano disponibili e il terreno viene liberato. Il raccolto ancora nel
campo viene perso e il legno non viene rimborsato; i carichi già prelevati
proseguono verso il deposito. Il terreno coltivato rimane percorribile e viene
riservato per evitare sovrapposizioni di edifici e strade. Clicca il campo per
aprire la sua finestra e assegnare i contadini. Il limite cresce con l'area,
da un lavoratore nei campi più piccoli a tre in un campo da 15 tile.

La coltivazione richiede preparazione, semina, crescita e raccolta. I contadini
portano il cibo al deposito; il raccolto eccedente resta nel campo. La crescita
continua anche senza lavoratori assegnati. Costi e tempi della seconda era sono
valori iniziali configurabili nelle Development Settings di PrototypeBootstrap.

Con le impostazioni iniziali ogni cella produce 4 grani. Un campo 3 × 3
fornisce 36 grani, sufficienti per 18 pasti se consumati direttamente.
Un contadino trasporta fino a 39 grani per viaggio, compreso il raccolto
di un campo 3 × 3 migliorato con le falci. Serve spazio libero nel deposito.

In **Scorte → Consumi**, dopo 30 secondi, il saldo in razioni al minuto confronta
la produzione recente con le perdite per deterioramento e il fabbisogno
attuale. Un saldo negativo può essere temporaneo fra due raccolti.
Se le scorte non bastano fino alla prossima maturazione, compare un avviso.
La mietitura e il viaggio al deposito richiedono altro tempo. Conviene
mantenere alcuni raccoglitori attivi mentre si avviano i campi.

I campi mostrano tile 16×16 diverse per preparazione, semina, crescita, raccolta
e prodotto pronto, con solchi continui. Durante la prima preparazione alcuni
paletti delimitano il lotto e le colonne lavorate appaiono progressivamente;
nei cicli successivi il terreno rimane coltivato. I contadini assegnati allo
stesso campo lavorano su celle distinte e raggiungibili. Le tile si ripetono per
ogni cella senza cambiare forma o dimensioni del lotto. Granaio, casa del sapere e casa di
pietra usano sprite pixel art 24×24, con trasparenza netta e importazione a
16 pixel per unità; compaiono al completamento dei rispettivi lavori. I master,
i prompt e le anteprime ingrandite sono in `ArtSources/Housing`. Le versioni
con tetto in terracotta di casa di pietra e casa del sapere sono conservate
come risorse per un'era futura, non ancora progettata né disponibile in gioco;
granaio e altri edifici mantengono le proprie sprite. Gli script di export sono
in `Tools/Art`. Le cornici e i
pulsanti dell'interfaccia usano sprite 16×16 descritti in `ArtSources/UI`.

## Stone gathering

Assign **Ciottoli** workers in the same panel. They collect loose pebbles by
hand, then bring stone to the shared depot. Rocks, sandstone, mossy rocks,
boulders and snowy rocks require **Utensili primitivi**. Once it is discovered,
the same workers can extract them automatically and the job label becomes
**Pietra**. Debug-placed resources obey
the same rule. Menhirs, crystals and other special props remain excluded.
Each source retains its kind and finite stock across chunk streaming during
the current session; depletion removes it from the world. Pebbles still deposit
the shared stone resource, separately from wood and food, with no crafting use yet.
Natural pebble spawn frequency is unchanged; village founding supplies the
pebbles needed for its configured primitive-tools requirement.

Run **Echi → Check Foraging Rules** to verify that a nearby locked rock does
not hide farther pebbles and that rocks cannot be extracted before tools, even if reserved.
For a Play-mode smoke test, use F3 to place pebbles and a rock near the depot,
assign a Ciottoli worker, and confirm only pebbles are depleted and deposited.
Before tools, the worker searches for more pebbles without mining the rock.
After unlocking tools, the same worker can reserve and mine the rock without
being reassigned. Source selection still uses the nearest available eligible
source, so pebbles remain gatherable after tools.

## Primitive tools research

At village founding, **Utensili primitivi** starts automatically. Deliver a
cumulative **8 wood and 6 pebbles** to unlock it without consuming any stock.
These are provisional balance values: configure **Primitive Tools Wood Required**
and **Primitive Tools Pebbles Required** on the scene's `PrototypeBootstrap`
before entering Play mode. Totals survive resource spending and manual saves.

Only accepted deliveries count. Stone cargo preserves its source kind until
deposit, so generic stone supplies and rock-origin deliveries do not count as
pebbles. F3 shows both delivery totals, requirements and completion state.
The existing debug **+4 wood** command uses the normal wood delivery path and
advances its total; **+5 stone** has no source kind and does not advance pebbles.
For a smoke test, assign lumberjacks and pebble gatherers (or place pebbles with
F3), reach both targets, and confirm that tools become discovered with no stock
deduction. Confirm that rocks can now be mined and delivered to the same stone
stock without increasing the pebble delivery total.

**Echi → Check Foraging Rules** also checks exact thresholds, retroactive
deliveries, partial/full deposits, origin filtering, retained progress after
spending, single completion notifications, and the transition from pebble-only
gathering to rock extraction after the research completes.

## Masonry and research screen

After primitive tools, deliver **12 stone extracted from rocks** to complete
**Lavorazione della pietra** automatically. Pebbles and generic/debug stone do
not advance it. Any artificial rock-origin deposits made before primitive tools
are excluded. Only accepted deliveries count, and the discovery does not spend
resources. Configure the provisional **Masonry Extracted Stone Required** value
on `PrototypeBootstrap` before Play mode (default tools plus masonry need 18 of
the depot's 30 stone slots).

Open **Sapere → Ricerche** after founding the village. Select a card to
check requirements, progress and benefits. Tools and masonry advance with
deliveries. Agriculture requires the research hall and a one-time payment.
Use **Ricercatori** to assign researchers and **Ere** to check era requirements.
Close with **×**, **Sapere** or Escape. Opening research keeps the simulation
running but blocks camera movement, zoom and debug placement.

If pebbles fill the depot before masonry completes, open **Scorte → Materiali → Pietra**.
**Scarta 5 pietre**, followed by **Conferma**, frees space for extraction.
This explicit action reduces stock without reducing cumulative research progress.
There is no automatic disposal. Test with a full depot, discard, then deliver
extracted stone and confirm the research can continue.

Completing masonry exposes the stone-house upgrade campaign under Costruzioni.
Manual saves preserve research progress and delivery totals.
**Echi → Check Foraging Rules** covers
masonry prerequisites, origin filtering, exact thresholds, single completion,
partial/full deliveries and progress retained after freeing storage.

## Villager animations

Villagers now use PNG animation frames from
`Game/Assets/Art/Characters/Resources/VillagerPng`: a mirrored side walk,
wood chopping, hand collection of loose pebbles, rock extraction and food
gathering. The animation follows actual movement or resource work, rather than
the assigned job alone. Idle uses the approved six-frame breathing cycle (2.4 seconds),
with fixed feet and separate phases for each villager. All frames share the
16px canvas, world palette and feet pivot; no terrain patch is drawn below them.
From the second era, residents wear the new agricultural-era clothing. Assigned
farmers have their own hat, idle and walking animations, plus distinct gestures
for preparation, sowing and harvesting; gestures follow actual field work.
The Aseprite sources are retained and are no longer required by `VillagerVisual`.
ImageGen masters, exact prompts, sheets and animated PNG previews are in
`ArtSources/Characters/Animations`. Run **Echi → Check Villager Animations** for
asset and state-selection checks.

The age variants use hand-authored pixel rows in `Tools/Art/Export-VillagerAges.ps1`.
Run the script in PowerShell to export the 80 transparent 16 × 16 PNGs and
`ArtSources/Characters/Animations/villager-ages-preview.png`. Each era has
four rows (under 5, 5–11, 12–17, 65+). The first six columns show idle
poses and the last four show walking. All ages use the same world scale.

## Automatic housing

Completed base houses display the wood-and-straw sprite in
`Game/Assets/Art/Resources/Buildings/wood_straw_house.png`. It uses a 24×24 pixel
canvas, four colors from the world's palette, 16 PPU and point filtering. The
area around the house is transparent, without a grass patch or green base. The sprite
appears at native scale when construction finishes. The logical lot stays at
the tile centre; a separate child sprite receives a stable seed-based offset
of one or two whole pixels (16 PPU), without rotations or fractional pixels.
The plot marker remains centred during construction. Normal, fallback and
debug-placed houses use the same appearance. Cost, build time and capacity are
unchanged.

The AI master and enlarged pixel preview are kept in `ArtSources/Housing`,
outside Unity's runtime assets. `Tools/Art/Export-WoodStrawHouse.ps1` reproduces
the palette-limited export. Run **Echi → Check House Art** to check import settings,
pixel colors, transparency and the construction transition; **Check Tutorial
Play Loop** also verifies the sprite on a house completed by actual workers.

The village starts with three residents and no built beds. The first three
completed houses shelter these founders without adding residents or other bonuses.
The fourth completed house provides the first spare bed; with sufficient food,
a fourth resident can arrive after the normal 60 simulation seconds. Each later
house adds one bed under the same arrival rules. There are no shelter penalties
in this prototype.

After placing the campfire, assign at least one builder and lumberjack.
Villagers build one house at a time until the founders have shelter, then plan
another whenever there are no spare beds, using the
existing connected-lot planner. Each pending house counts toward the housing
need, so construction does not consume wood for unnecessary houses. The HUD
reports missing builders, missing wood, active construction, or unavailable
connected lots. The construction order menu has been removed.

The campfire occupies its own cell, bordered by a continuous eight-tile road
ring. The first house's normal preparation clears and paints the ring; its cells
are reserved from founding so houses cannot cover it. Single-cell house lots can
surround the ring on every side, with at least two tiles between house centres.
The intervening space remains walkable. Local attraction, crowding penalties,
terrain costs and seeded variation create small, irregular neighbourhoods.
New paths attach to the connected street network, with a small turn penalty.
Candidate lots are rejected if they would disconnect previously reachable
terrain, streets or depot access; there are no fixed radial building exclusions.
When the nearby district is full, planning expands its search from 12 to 24 and then 32 cells,
while still requiring loaded, suitable terrain and keeping existing streets free.
Terrain suitability is cached per world session to avoid repeating biome noise
calculations for every house. **Echi → Check Village Layout** verifies all four
sides, extended search, seed repeatability, spacing, fixed pixel offsets,
natural passages and forty sequential lots, and records
editor timings in `Temp/village-layout-timings.txt`.
**Echi → Check Village Expansion Play Loop** uses the reported village position
and real workers to complete twenty homes, including construction beyond current
housing demand, without debug resource supplies.

Builders choose a reachable free work cell beside the house. Movement blocks
the actual single-cell house footprint, leaving adjacent passages available; failed
construction routes are cleared before a later attempt.

Campfire placement validates a connected first house lot, reachable depot and
space for the scattered research pebbles before allowing founding. The preview does
not spawn anything; the pebbles appear once when the village is founded.
Other tutorial resources depend on the surrounding natural supplies.

Use the normal HUD controls **×1**, **×2** and **×3** to change simulation speed.
Camera movement uses real time, so WASD/arrows keep the same speed at every
simulation multiplier and while paused. A short eased acceleration (0.12 s) and
deceleration (0.10 s) soften starting and stopping; both are configurable on
`WorldCameraController`. Wheel zoom also eases toward its target in real time,
with a short configurable 0.08 s smoothing time, increased wheel sensitivity
and the existing zoom limits.
Opening research resets camera and zoom inertia.
Gathering, construction, food consumption and arrivals all follow simulation time;
tutorial messages retain their real-time display duration. The active speed is
shown beside the controls. Leaving the village UI restores normal speed.
Run **Echi → Check Population Rules** to verify founder shelter, fourth-house
arrivals, hunger and house art constraints.

## Play-mode debug tools

After placing the campfire, press **F3** or use the small Debug button at the
bottom left. Select a resource (tree, mushrooms, berries, pebbles, rock), a
resident, or a house construction site, then click a valid map cell to place it.
The panel reports whether placement succeeded. Resources use the regular
collection/reservation systems. Food and stone placed through the panel survive
chunk unloading and reloading for this play session; debug trees remain active
until harvested. A house site still needs a builder and 4 wood. The panel also
shows village state, offers temporary depot supplies, and pauses or changes
simulation speed. Close the panel with F3 to stop placement.

To smoke test: place a fal?; open F3; add one of each resource and a villager;
assign the corresponding jobs; confirm stock moves to the depot and depleted
props disappear; add a house site and a builder, then supply 4 wood; pan away
and back to confirm placed food and stone return with their remaining stock.

## Debug tools

In Play mode, press **F3** or click **F3 Debug** at the bottom left.
Before normal campfire placement, choose **Villaggio** and click walkable land
to start a test settlement without the usual starter-resource rule. After
founding the village, the panel can place gatherable trees, mushrooms, berries,
pebbles and rocks, add a resident, or create a house construction site at the
clicked cell. It also shows village status, fills resource stocks for testing,
and pauses or changes simulation speed. Debug placement exists for experiments,
not as a player construction control.

**Echi ? Check Worker Movement** verifies a land detour, blocked destination,
and distance bound. The UI panel was verified at the current Game view size;
its placement tools should be checked in a manual Play session after changes.

## Prestazioni della popolazione

[Metodo, risultati e istruzioni per la prova di carico](POPULATION_BENCHMARK.md)

[Prove con quartieri estesi, spostamenti di gruppo ed economie esterne](POPULATION_DISTRICTS.md)

[Prove di carico con compagnie, incursori, assedi e fortificazioni](MILITARY_BENCHMARK.md)
