# Terza era — Salute e assistenza

Prima proposta di progettazione. Il prototipo gestisce già stagioni, riposo,
fame della comunità e morte naturale per età. L'esposizione al freddo,
le visite e le politiche sanitarie descritte qui sono ancora da implementare.
Soglie, tempi e tariffe sono valori di prova.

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

## Decisione aperta — Chi paga la visita

Il personale percepisce uno stipendio pubblico. Per il primo confronto
il servizio comprende anche l'eventuale rimedio.

- **Assistenza pubblica.** Visite gratuite per tutti.
- **Contributo familiare.** Tariffa di 1 dracma. La famiglia versa fino a
  quanto può permettersi e la città rinuncia alla parte mancante.
- **Cure a pagamento.** La visita richiede l'intera dracma. Chi non può
  pagarla continua il riposo e conserva la priorità se trova i fondi.

Per le tariffe usare le regole del vestiario per borsellino e fondo familiare.
Riservare la quota alla partenza e versarla alla tesoreria solo al termine.
Annullare la prenotazione se la visita salta. Una modifica della politica
vale dalla partenza successiva. La rinuncia all'incasso non genera una seconda
spesa oltre a salari e materiali.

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
