# Terza era — Salute e assistenza

Prima proposta di progettazione. Il prototipo gestisce già stagioni, riposo,
fame della comunità e morte naturale per età. L'esposizione al freddo,
le visite e le politiche sanitarie descritte qui sono ancora da implementare.
Soglie, tempi e tariffe sono valori di prova.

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
