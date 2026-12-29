# Terza era — Salute e assistenza

La [fase 4](README.md#sanità-e-igiene) implementa malesseri temporanei
da freddo, visite, rimedi e politiche sanitarie. Il sovrano può avviare
l’emergenza manualmente. La cessazione automatica segue l’esaurimento della
coda di assistenza finché le epidemie restano in progettazione. Per l’igiene
sono disponibili pozzi, fontane, latrine e squadre di manutenzione. Le
richieste vengono riunite nella Cronaca. Le sezioni seguenti comprendono
anche le estensioni future. Soglie, tempi e tariffe sono valori di prova.

## Decisione — Gravità e conseguenze delle malattie

L'obiettivo finale comprende malattie gravi, decessi per malattia ed epidemie
con conseguenze sulle famiglie, sulla popolazione e sull'economia. La gravità
aumenterà per fasi. La sequenza seguente è una proposta di sviluppo, senza
assegnare le fasi successive a un'era specifica.

1. **Malesseri temporanei.** Provare riposo, prevenzione e visite domiciliari
   con il freddo invernale. Misurare quanto tempo passa tra l'avviso e l'arrivo
   del medico. In questa fase si muore soltanto per le cause naturali già
   presenti nel prototipo.
2. **Malattie gravi.** Introdurre peggioramento, assistenza prolungata e
   convalescenza. Le assenze possono richiedere sostituti nei servizi
   essenziali. Provare questa fase senza decessi per verificare che gli
   avvisi lascino tempo sufficiente per intervenire.
3. **Rischio di morte.** Solo le condizioni indicate come critiche possono
   avere esito fatale. Prima di attivare il rischio, il sovrano deve aver
   ricevuto un avviso e avuto tempo per attuare almeno una misura accessibile.
   Un decesso libera letto e incarico, aggiorna il registro dei defunti e
   attiva le regole di eredità. Chiudere le visite pendenti e restituire
   le risorse prenotate una sola volta.
4. **Epidemie.** Gestire più casi contemporanei e la pressione sui servizi.
   Il sovrano può potenziare l'assistenza, garantire scorte alle famiglie
   e destinare sostituti alla produzione di cibo. Mostrare nella Cronaca
   durata della crisi, guarigioni, decessi e attività rimaste scoperte.

### Un avviso che permette di intervenire

In **Comunità → Salute** distinguere rischio, peggioramento e stato critico.
Il messaggero segnala il passaggio a una nuova gravità. Per una crisi
collettiva raggruppa le segnalazioni e permette di aprire l'elenco dei casi.
Mostrare quale servizio manca, il tempo stimato prima del prossimo peggioramento
e l'effetto previsto delle azioni disponibili.

Per esempio, se l'unico medico si ammala mentre tre persone attendono una
visita, l'avviso apre la gestione dell'infermeria e indica se c'è un adulto
disponibile per sostituirlo. Se manca personale, il sovrano vede da quale
squadra potrebbe spostarlo e le conseguenze per quella produzione.

Prima di introdurre i decessi, provare la stessa crisi con e senza intervento,
anche a velocità tripla, con tesoreria vuota e dopo un salvataggio durante
l'allerta. Verificare che il caricamento conservi il tempo residuo e che
la misura proposta possa cambiare l'esito prima della scadenza.

## Igiene e prevenzione — Proposta per la terza era

### Il primo quartiere che cresce

Il pozzo vicino al falò serve ancora le famiglie del centro. Oltre il ruscello
sono sorte sei case. Dalla mappa il pozzo sembra vicino, ma per raggiungerlo
occorre risalire fino al guado. Le famiglie chiedono una fontana. Il sovrano
può autorizzare un secondo pozzo o estendere la distribuzione dal primo,
se dispone ancora di acqua sufficiente.

### Decisione — Modello B, fonti e rete di distribuzione

Ogni fonte ha una capacità giornaliera condivisa fra i punti di distribuzione
collegati. Pozzi e sorgenti alimentano la rete. Le fontane estendono la
copertura e gli acquedotti rendono disponibile la portata di nuove sorgenti.
Il modello scelto non prevede trasporto o stoccaggio di acqua come merce.

### Capacità e priorità proposte

Per la prima prova misurare quante persone possono usare un servizio ogni
giorno. La capacità rappresenta gli abitanti serviti, senza aggiungere litri
al deposito o viaggi obbligatori per ogni pasto. L'acqua per bere resta
disponibile come nelle prime ere. L'ingresso nella terza era non interrompe
il lavoro e non comporta penalità immediate.

| Opera | Funzione proposta | Limite |
|---|---|---|
| Pozzo | Serve direttamente gli abitanti vicini e alimenta le fontane | 24 persone al giorno in totale |
| Fontana pubblica | Avvicina un punto d'acqua alle case lontane | Fino a 12 persone al giorno, a carico della rete collegata |
| Latrine pubbliche | Offrono un servizio igienico di quartiere | 16 persone al giorno con manutenzione regolare |
| Terme | Offrono un bagno e un luogo di ritrovo | Richiedono acqua disponibile, legna e un addetto |
| Acquedotto | Collega una nuova sorgente alla rete di fontane e terme | La portata dipende dalla sorgente |
| Fognature | Collegano le latrine e riducono il lavoro di manutenzione locale | Richiedono tratti costruiti lungo le strade |

Iniziare da pozzi, fontane e latrine. Provare le terme quando il villaggio
può destinare legna e personale al servizio. Riservare acquedotto e fognature
alla città più estesa. I tre valori di capacità sono ipotesi da bilanciare.

Per ogni rete sommare una sola volta le capacità delle fonti collegate.
Servire prima le abitazioni, poi destinare alle terme la capacità residua.
Le reti separate mantengono bilanci indipendenti. La capacità inutilizzata
non si accumula per il giorno successivo.

### Come decide il sovrano

In **Comunità → Igiene** mostrare separatamente accesso all'acqua, accesso
alle latrine e manutenzioni in attesa. Per ogni rete indicare la capacità
totale, quella assegnata agli abitanti e quella disponibile per le terme. Selezionando una casa si vedono il
percorso fino al servizio e il motivo di un'eventuale esclusione. Una carenza
di capacità richiede un intervento diverso da un tragitto troppo lungo.

Il sovrano indica la zona e l'opera desiderata. Il sistema di
[disposizione automatica](AUTOMATIC_VILLAGE_LAYOUT.md) propone un lotto
collegato ai sentieri che lasci liberi gli accessi esistenti. Prima di
autorizzare il cantiere, mostrare quanti abitanti in più saranno serviti e
quanta capacità resterà alla fonte. I costruttori realizzano l'opera.

Per la prima prova contare al massimo 12 passi percorribili fra ingresso
di casa e servizio. Per chi dorme al falò usare il falò come riferimento.
Contare gli occupanti effettivi, inclusi i minori. Assegnare ogni abitante
a un solo punto d'acqua e a una sola latrina. Dare precedenza a chi dispone
di meno alternative e, a parità, a chi attende da più tempo. Ricalcolare
dopo traslochi, nuovi arrivi, variazioni di capacità e modifiche ai percorsi.

### Prevenzione e lavoro quotidiano

- Gli abitanti curano la propria igiene in autonomia. Il sapone personale
  già previsto nell'[economia](ECONOMY_DESIGN.md) dura due giorni e offre
  comfort aggiuntivo. L'accesso di base alle opere pubbliche è gratuito.
- Un addetto alla manutenzione percorre i quartieri e serve prima le latrine
  in attesa da più tempo. Provare un intervento al giorno per struttura e
  una giornata di preavviso prima di ridurre il servizio. Il sovrano sceglie
  quanti addetti assegnare. Le fognature permetteranno di servire più latrine
  con un unico intervento sulla rete.
- Nella prima prova registrare soltanto giorni senza servizio e richieste
  degli abitanti. In seguito una carenza persistente potrà contribuire ai
  malesseri individuali dopo un avviso. Evitare effetti cumulativi su tutta
  la città e distinguere queste carenze dall'esposizione al freddo.

### Decisione — Modello B per la gestione dei rifiuti

Le abitazioni e le botteghe generano sporcizia. Gli stessi addetti che
curano le latrine percorrono le strade e puliscono le zone servite.
Le fognature riducono il lavoro necessario. La sporcizia si misura sul
posto, senza creare carichi da trasportare o scorte da smaltire.

Per la prima prova attribuire la sporcizia al tratto di strada davanti
all'ingresso. Il contributo delle case dipende dagli occupanti, quello delle
botteghe dal tempo di attività. Case vuote e botteghe ferme smettono di
contribuire. Lo sporco già accumulato resta fino alla pulizia.

Il sovrano assegna il personale e indica i quartieri prioritari. Gli addetti
alternano pulizia e manutenzione delle latrine, dando precedenza ai servizi
che rischiano la sospensione. A parità di urgenza e priorità scelgono il
tratto in attesa da più tempo. Sui tratti collegati alle fognature provare
a dimezzare il tempo di pulizia a parità di sporco. La durata del tragitto
resta invariata.

In **Comunità → Igiene** mostrare le strade in attesa, il tempo dall'ultima
pulizia e gli addetti disponibili. Per verificare l'effetto delle fognature,
confrontare lo stesso quartiere prima e dopo l'allaccio a parità di abitanti,
produzione e personale. Misurare il tempo dedicato a spostamenti, pulizia e
latrine. Controllare che le vie periferiche ricevano il servizio anche nelle
giornate di maggiore attività delle botteghe.

### Prova con sei case oltre il guado

Con 18 abitanti serviti dal pozzo e 6 fuori portata, la nuova fontana deve
portare la copertura da 18 a 24. Se il pozzo serve già 24 persone, la stessa
fontana non aumenta la copertura totale. L'anteprima deve indicare che serve
una nuova fonte. Collegare una seconda fontana alla stessa rete e verificare
che la capacità totale resti di 24 persone. Ripetere dopo un trasloco in una casa di pietra e salvare
durante la manutenzione. Verificare che ogni persona occupi un solo posto
per servizio e che alla ripresa restino valide le priorità e le scadenze.

## Una mattina d'inverno

Due boscaioli rientrano al falò per il freddo. Il medico può visitarne uno
alla volta. Il sovrano vede quanti abitanti sono a riposo, quali squadre
sono scoperte e quante dosi rimangono. Può destinare più erbe alle cure,
ridurre il lavoro all'aperto o finanziare la distribuzione di tuniche.
Gli abitanti cercano riparo e il medico organizza le visite autonomamente.

## Salute individuale

Nella scheda di ogni abitante mostrare la causa del malessere, gli effetti
sull'attività e il tempo di recupero stimato nelle condizioni attuali.
Per la prima prova basta lo stato ricavato dall'esposizione già prevista
nel [progetto economico](ECONOMY_DESIGN.md#esposizione-e-recupero).

- **In salute.** Sotto 8 punti l'abitante svolge normalmente il suo incarico.
- **Infreddolito.** Da 8 punti il lavoro manuale all'aperto procede al 90%.
- **A riposo per malessere.** A 16 punti l'abitante rientra come previsto
  dalle regole invernali. Riprende l'attività solo sotto 8 punti, anche se
  durante il recupero è già sceso sotto 16. Conserva incarico e paga.
- **In attesa o in cura** descrive la visita e si aggiunge allo stato di
  salute. Il recupero spontaneo continua anche mentre il medico è in viaggio.

Il riposo al coperto o al falò resta accessibile a tutti. La prima prova
mantiene la mortalità naturale esistente. Un malessere da freddo è temporaneo
e non contagioso. La fame è oggi rilevata per l'intera comunità. Prima di
introdurre debolezza da pasti saltati occorre sapere chi non ha mangiato.
Evitare di penalizzare due volte tutta la popolazione per una razione mancante.

## Edifici, personale e rimedi

1. **Infermeria.** Il sovrano autorizza l'edificio e assegna un medico.
   Dall'infermeria il medico raggiunge chi riposa in casa o al falò.
   Una visita richiede mezz'ora di gioco sul posto. L'assistenza porta il
   recupero da 4 a 6 punti all'ora per il resto dell'episodio.
2. **Erboristeria.** Un erborista trasforma 2 unità delle erbe aromatiche
   già previste per i profumieri in 1 dose di rimedio. Il sovrano può
   riservare erbe per l'erboristeria. Gli addetti delle botteghe consegnano
   le dosi all'infermeria. La produzione si ferma a deposito pieno.
3. **Visita con rimedio.** Se disponibile alla partenza, il medico prende
   una dose. A visita completata la consuma e il recupero passa a 8 punti
   all'ora complessivi. Una sola visita completata per episodio. Gli effetti
   sono regole di gioco da verificare in partita.

Provare paghe iniziali di 4 dracme per il medico e 3 per l'erborista,
modificabili come gli altri mestieri. Costruire l'infermeria deve essere
utile anche prima di avviare la produzione di rimedi.

## Coda e continuità del servizio

Il medico parte per l'abitante a riposo con l'esposizione maggiore. A parità
di gravità precede chi attende da più tempo. Una visita iniziata prosegue
senza interruzioni per nuovi arrivi. Se il paziente si riprende prima della
conclusione, chiudere la richiesta, restituire la dose e liberare il medico.
Un medico indisposto riposa come gli altri. Se manca un sostituto, tutti
continuano a recuperare spontaneamente.

In **Comunità → Salute** distinguere chi riposa, chi attende una visita,
chi è già assistito e le dosi disponibili o in viaggio. Segnalare la causa
di un servizio fermo senza chiedere al sovrano di assegnare ogni paziente.

## Decisione — Politiche sanitarie

In **Governo → Sanità** il sovrano può scegliere e cambiare durante la
partita una delle tre politiche ordinarie. Durante un'epidemia può inoltre
dichiarare l'emergenza sanitaria. Le tariffe e le modalità operative proposte
di seguito sono da verificare in partita.

### Assistenza ordinaria

Il personale percepisce uno stipendio pubblico in tutti e tre i regimi.
La tariffa di prova è 1 dracma per visita, incluso l'eventuale rimedio.

- **Assistenza pubblica.** Visite gratuite per tutti.
- **Assistenza sovvenzionata.** Il paziente o la famiglia versa quanto ha a
  disposizione fino alla tariffa intera. Anche chi non ha nulla riceve la visita.
- **Assistenza privata.** Il paziente o la famiglia paga la tariffa intera.
  Chi non può pagarla continua il riposo e conserva il tempo di attesa senza
  bloccare gli altri. Il medico rivaluta la richiesta quando cambiano i fondi
  o la copertura.

Per borsellino e fondo familiare valgono le regole del vestiario. Riservare
la quota alla partenza del medico e versarla alla tesoreria solo al termine.
Liberare la quota se la visita salta. Un cambio di regime ordinario vale
dalla partenza successiva. La rinuncia all'incasso non genera una seconda
spesa oltre a salari e materiali.

### Emergenza sanitaria

Il sovrano può attivarla dall'avviso di epidemia o da **Governo → Sanità**.
Prima della conferma mostrare le persone in attesa, quante sono escluse per
mancanza di fondi, i medici disponibili e le scorte di rimedi.

- Rendere gratuite tutte le visite ancora da completare. Liberare subito le
  quote prenotate senza interrompere i viaggi o le cure in corso. Le visite
  concluse restano contabilizzate. Riammettere chi era in attesa per motivi
  economici rispettando gravità e tempo già trascorso in coda.
- Dare precedenza all'erboristeria sulle profumerie per le erbe ancora
  disponibili. Le lavorazioni già iniziate proseguono. Mostrare al sovrano
  eventuali carenze di personale e lasciare a lui le nuove assegnazioni.
- Conservare la politica ordinaria e le priorità di produzione precedenti.
  Proporre la revoca manuale in qualunque momento e la cessazione automatica
  alla fine dell'epidemia. Al termine ripristinare le impostazioni precedenti
  e avvisare il sovrano. Le visite già partite restano gratuite. Per chi
  attende ancora vale la tariffa vigente alla partenza del medico.

L'emergenza modifica l'accesso alle cure e la destinazione delle erbe anche
con tesoreria vuota. La capacità di assistenza dipende ancora dai lavoratori
e dalle dosi disponibili. In **Cronaca** riepilogare durata, visite gratuite,
rimedi consumati e persone ancora in attesa.

### Prova del passaggio fra politiche

Con assistenza privata, avviare una visita con 1 dracma prenotata e lasciare
in attesa una persona con 0,40 dracme. Dichiarare l'emergenza, salvare e
ricaricare. Verificare che la prima dracma sia di nuovo disponibile una sola
volta e che la seconda persona possa ricevere assistenza. Revocare l'emergenza
durante la seconda visita. Entrambe devono concludersi gratuitamente.
Verificare il ripristino delle priorità delle erbe e della tariffa intera.
Ripetere con cessazione automatica e assistenza sovvenzionata iniziale.
Alla prima visita successiva, con 0,40 dracme disponibili, la tesoreria deve
incassare esattamente 0,40.

## Prima prova giocabile

- Partire con due abitanti a 16 punti già al riparo. Dopo mezz'ora entrambi
  sono a 14. Se una visita con rimedio termina in quel momento, dopo un'altra
  ora il primo è a 6 e può riprendere il lavoro. Il secondo, senza assistenza,
  è a 10 e resta a riposo. Ripetere senza dose e verificare che a 8 punti
  esatti il paziente attenda ancora prima di uscire.
- Confrontare tempi di viaggio e di recupero spontaneo. Misurare quante visite
  arrivano troppo tardi, ore di lavoro recuperate e costo giornaliero.
  Se quasi tutti guariscono prima dell'arrivo, rivedere il servizio a domicilio.
- Salvare durante il viaggio e durante la visita. Verificare che riposo,
  coda, carico, quota riservata e avanzamento riprendano senza duplicazioni.
  Ripetere con una guarigione spontanea, un medico indisposto e saldo zero.
