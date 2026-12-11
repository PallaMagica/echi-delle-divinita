# Alimentazione e fame del villaggio

Questo documento distingue il sistema approvato e implementato dalle estensioni
rimandate. Le proposte future non sono requisiti già attivi né lavori con una
scadenza fissata. La direzione resta quella di [README.md](README.md): il giocatore
governa una comunità umana attraverso lavori, priorità e decisioni.

## Sistema attuale

- Ogni abitante richiede un cibo ogni 60 secondi di simulazione. Un contatore
  condiviso accumula le frazioni e preleva razioni intere progressivamente.
- Un deposito vuoto è una scorta bassa; diventa carenza solo quando una razione
  dovuta non può essere pagata. Le scorte non devono uguagliare la popolazione.
- Le consegne pagano prima le razioni in attesa. Il debito è limitato a una
  razione per abitante; ulteriori pasti mancati restano nelle statistiche, senza
  produrre un arretrato impossibile da recuperare. Non si identificano ancora
  singoli cittadini affamati.
- Gli stati sono **Regolare**, **Scorte basse** e **Carenza alimentare**. La soglia
  iniziale per l'avviso di scorte basse è un'autonomia inferiore a 30 secondi,
  calcolata dopo le razioni in attesa e senza ipotizzare nuovi rifornimenti.
- Gli arrivi richiedono un alloggio libero e avanzano ogni 60 secondi. Una
  carenza mette in pausa il conteggio conservando il progresso. Riprende dopo
  aver pagato le razioni in attesa e mantenuto il rifornimento regolare per
  15 secondi di simulazione. Al momento dell'arrivo deve esserci una razione
  disponibile; scorte basse senza razioni mancate non sospendono il conteggio.
- Il deposito conserva la capienza attuale di 40 cibi. Un flusso sufficiente
  consente di nutrire più di 40 persone: la capienza non è un limite demografico.
- L'interfaccia espone fabbisogno/minuto, consegne e consumo effettivi recenti,
  autonomia, razioni in attesa e motivo dell'attesa dei nuovi arrivi.
- Le statistiche usano una finestra di massimo 120 secondi di simulazione,
  con memoria fissa. Il consumo non richiede un aggiornamento per ogni abitante
  a ogni frame. Le velocità ×1, ×2, ×3 e ×15 cambiano solo il tempo simulato.
- Le consegne registrano solo cibo accettato nel deposito, comprese le forniture
  debug; le risorse iniziali non contano come produzione. Il deposito pieno
  sospende la raccolta: le consegne osservate non stimano la capacità produttiva
  massima e non costituiscono un requisito numerico rigido per gli arrivi.
- Nel prototipo la carenza produce avvisi e sospensione degli arrivi. Non
  causa mortalità, abbandono del villaggio o rallentamenti del lavoro.

I valori 60/15/30/120 secondi sono una taratura iniziale. Consumo individuale,
recupero e soglia di scorte basse sono configurabili su `VillagePopulation`.

## Estensioni rimandate

### Pasti e pause visibili degli abitanti

In futuro gli abitanti potranno fare pause per mangiare, con orari sfalsati e
luoghi accessibili. Prima servono regole per la conclusione delle attività in
corso, prenotazione delle razioni e scelta del luogo. Una pausa non deve far
perdere carichi, raddoppiare il consumo o lasciare un lavoratore bloccato.
Le animazioni non devono precedere l'esistenza del comportamento reale.

Per ora la contabilità resta condivisa: nessun percorso aggiuntivo verso il
falò o le abitazioni e nessuna interruzione automatica del lavoro per mangiare.

### Mercati, distribuzione e depositi locali

Mercati e trasportatori potranno distribuire cibo a quartieri e abitazioni;
posizione e distanza dei depositi potranno diventare scelte di governo.
Serviranno regole per distinguere cibo prodotto, trasportato e raggiungibile,
senza dichiarare la comunità nutrita soltanto perché esistono scorte lontane.
Per ora i pasti usano il deposito condiviso già esistente.

### Deterioramento e conservazione

Valutare durata del cibo, magazzini più adatti e metodi di conservazione quando
le catene alimentari avranno sufficiente profondità. La perdita di scorte deve
essere prevedibile e visibile; produzione, consumo e deterioramento dovranno
avere contatori separati. Non vengono introdotti ora deperimento, ratti,
stagioni o nuovi edifici di stoccaggio.

### Varietà e qualità dell'alimentazione

Quando esisteranno coltivazioni e cucina, differenziare alimenti e benefici
di una dieta varia. Definire allora eventuali razioni, ricette e requisiti.
I nuovi bisogni dovranno accompagnare contenuti usati dal giocatore, senza
imporre consumi aggiuntivi immediati soltanto per un passaggio d'era.
Il prototipo continua a usare un'unica risorsa cibo.

### Consenso, richieste e crisi alimentari

Collegare una carenza prolungata a richieste degli abitanti, fiducia e scelte
del sovrano quando questi sistemi saranno implementati. Possibili decisioni
sono spostare manodopera sulla raccolta o scegliere altre fonti alimentari;
non sono ordini o eventi già disponibili.

Mortalità, abbandono e riduzione della produttività richiedono una decisione
separata sul grado di sopravvivenza desiderato e sul tempo concesso al recupero.
In particolare, rallentare chi produce cibo può creare una spirale negativa:
non viene aggiunto come conseguenza automatica della fame.

Le politiche future sull'accoglienza restano descritte in
[RESEARCH_DESIGN.md](RESEARCH_DESIGN.md); non si aggiunge ora l'approvazione
manuale di ogni nuovo abitante.

## Riferimenti di design

- [Against the Storm: pause e consumo](https://wiki.hoodedhorse.com/Against_the_Storm/Breaks)
  e [fame](https://wiki.hoodedhorse.com/Against_the_Storm/Resolve#Hunger_Tolerance):
  distinguere scorte e pasti effettivamente mancati.
- [Foundation: bisogni](https://wiki.polymorph.games/foundation/Needs): conseguenze
  e recupero dei bisogni collegati alla vita della comunità.
- [Manor Lords: approvazione](https://wiki.hoodedhorse.com/Manor_Lords/Approval):
  riferimento per la futura relazione fra benessere e immigrazione.
- [Farthest Frontier: risorse e stoccaggio](https://www.farthestfrontier.com/guide/gameplay/resources/):
  distinguere capacità produttiva, logistica e riserve.

I riferimenti ispirano la proposta; numeri e regole del prototipo sono propri
di Echi delle Divinità e non riproducono integralmente i sistemi citati.

## Verifiche

**Echi → Check Population Rules** verifica distribuzione e frazioni dei consumi,
scorte basse senza falsa fame, debito limitato, priorità delle razioni in attesa,
recupero, progresso degli arrivi conservato, statistiche e crescita oltre 21
abitanti e oltre la capienza del deposito. Confronta inoltre consumi a ×1/×2/×3/×15.
Le prove del tutorial e dell'espansione usano i lavoratori e i rifornimenti reali.
