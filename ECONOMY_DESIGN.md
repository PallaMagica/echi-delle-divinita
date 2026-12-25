# Terza era — Economia della città

Bozza di progettazione. La terza era seguirà una direzione mista, a partire
dall'economia. Il nome dell'era, le regole e i valori qui proposti sono
provvisori. Nessuna di queste meccaniche è attiva nel prototipo.

## Direzione scelta — Economia ibrida

Il deposito e la tesoreria restano pubblici. Durante la terza era gli
abitanti iniziano a percepire salari e a spendere denaro autonomamente.
L'introduzione è graduale. Il passaggio d'era da solo non genera spese.

La sequenza seguente è una proposta da provare in partita.

1. **Commercio esterno.** Il sovrano apre il mercato e finanzia la tesoreria
   vendendo eccedenze. Il villaggio continua a funzionare anche a saldo zero.
2. **Salari e mercato interno.** Il sovrano destina parte delle entrate
   al lavoro degli abitanti. Nello stesso momento si aprono gli acquisti
   personali al banco pubblico.
3. **Politica fiscale.** Dopo aver verificato redditi e consumi, valutare
   imposte, sostegni e servizi pubblici. Il primo ciclo funziona senza tasse.

## La prima visita al mercato

Una carovana offre di comprare pane e vende pietra. Il sovrano può finanziare
un cantiere cedendo parte delle scorte, conservare il pane per l'inverno o
incassare e attendere un'offerta successiva. La visita termina anche se il
sovrano lascia passare l'occasione. Nessuna penalità per chi rinuncia.

Il primo obiettivo giocabile è completare uno scambio e vedere in Scorte
come cambia l'autonomia alimentare. Il successivo è impiegare il ricavato
per un progetto scelto dal giocatore.

## Chi possiede cosa

- Il deposito rimane comune. Gli abitanti continuano a mangiare e lavorare
  secondo le regole esistenti. In questa prima fase le monete circolano solo fra tesoreria e carovane.
- La tesoreria del sovrano parte da zero. Le monete persistono fra le visite
  e non occupano spazio nel deposito. Il registro conserva entrate, uscite,
  quantità scambiate e saldo.
- Il mercato si costruisce con legno, pietra e lavoro. Il sovrano assegna un
  adulto al banco. Quando il banco è presidiato, l'addetto esegue gli scambi
  autorizzati durante le visite. La prima visita è annunciata all'apertura.
  Le visite successive seguono il tempo della simulazione.
- Le carovane rappresentano partner esterni. Per il primo test bastano
  offerte a prezzo fisso con quantità limitate per visita. Ogni merce ha
  una sola direzione di scambio durante la visita. La prima carovana compra
  anche legno per consentire di incassare senza vendere cibo.

## Una vendita verificabile

Esempio con valori di prova. Con 40 abitanti e politica ordinaria si consumano
40 razioni al minuto. Il deposito contiene 100 razioni, di cui 30 pani.
Il sovrano vuole conservare due minuti di autonomia e almeno 15 pani.
La carovana compra fino a 25 pani a 2 monete ciascuno.

La riserva alimentare permette di cedere 20 razioni. Il minimo di pane
limita la vendita a 15 pani. Cedendoli tutti si incassano 30 monete e restano
85 razioni, circa 2 minuti e 8 secondi ai consumi attuali. Se la carovana
offre pietra a 3 monete, il ricavato paga fino a 10 pietre.

L'autonomia è una stima ai consumi attuali. Mostrare accanto la prossima
scadenza, perché il deterioramento può ridurla.

## Regole del primo test

1. Il sovrano vede offerta residua, prezzo unitario, scorte e saldo prima
   e dopo la quantità scelta. Può acquistare solo ciò che può pagare e
   depositare. Il saldo non può scendere sotto zero.
2. Il minimo da conservare per la vendita è distinto dal massimo di deposito
   già presente. Per il cibo vale anche una riserva in minuti, calcolata con
   popolazione e politica alimentare correnti. Durante la fame e il recupero
   le esportazioni alimentari sono sospese.
3. Contano solo beni disponibili nel deposito. Per il pane si prelevano
   prima i lotti più vecchi. Al momento dello scambio si ricontrollano
   disponibilità, riserve, capienza, saldo, addetto e visita. Se la quantità
   richiesta è diventata impossibile, aggiornare l'offerta e spiegare il motivo.
4. Merci e monete cambiano insieme. Salvare e ricaricare deve conservare
   saldo, registro, riserve, tempo della visita e quantità residue, anche
   dopo uno scambio parziale.

## Verifica e sviluppi

Provare una partita dalla seconda era senza forniture di debug. Verificare
che sia possibile aprire il mercato a saldo zero, vendere legno, comprare
pietra e completare un cantiere. Ripetere con pane in scadenza, passaggio
ad Abbondanza prima della conferma e ricaricamento a metà visita. Misurare
quanto lavoro locale risparmia l'importazione rispetto al lavoro necessario
per produrre le merci cedute e presidiare il banco.

## Salari e mercato interno

### Decisione — Stipendi per mestiere

Ogni mestiere ha una paga predefinita che il sovrano può modificare
separatamente. La stessa tariffa vale per tutti gli addetti al mestiere,
anche quando li assegna l'amministratore. Il costo complessivo deriva dalle
tariffe e dagli incarichi. I valori e le regole operative sotto sono proposte.

| Dracme per giornata intera | Mestieri con questa paga iniziale |
|---|---|
| 2 | Raccoglitore di cibo, boscaiolo, raccoglitore di pietra, contadino, trasportatore |
| 3 | Costruttore, mugnaio, fornaio, allevatore, carbonaio, mercante |
| 4 | Minatore, fonditore, fabbro, ricercatore, esploratore |

In **Governo → Stipendi** ogni riga mostra un mestiere, gli addetti, la paga
in vigore, quella proposta e la spesa giornaliera prevista a organico invariato.
Prima di confermare, il sovrano vede la variazione totale e il saldo previsto
dopo le paghe. Può ripristinare il valore iniziale di un singolo mestiere.
Le tariffe si conservano anche con zero addetti. Le modifiche confermate
entrano in vigore all'alba successiva e restano valide fino a nuova decisione.

### Maturazione e pagamento

A ogni alba si liquida la giornata appena conclusa prima di applicare le
nuove tariffe. Conta la frazione di giornata trascorsa con ciascun incarico.
Mezza giornata da contadino e mezza da fabbro maturano 3 dracme alle tariffe
iniziali. Riposo e attese con incarico mantengono la paga. Il tempo senza
incarico non matura salario. Il pensionamento conserva quanto già maturato.

La tesoreria riserva progressivamente la paga maturata prima di autorizzare
importazioni. Se i fondi sono insufficienti, il registro segnala l'ammanco.
Alla scadenza si paga la stessa percentuale del dovuto a ciascun lavoratore.
Il residuo resta un credito personale, da saldare con le prossime entrate
prima di nuove spese. Gli arretrati sono debiti pubblici e non aumentano le
monete in circolazione. Verificare in prova se la cadenza giornaliera è
adeguata, dato che ogni giorno di gioco equivale a un anno di età.

### Decisione — Patrimonio personale e fondo familiare

Ogni lavoratore conserva parte della paga nel proprio borsellino e contribuisce
alle spese della famiglia. Gli abitanti gestiscono questi trasferimenti in
autonomia. La quota e le regole di seguito sono proposte per il primo test.

- Alla nascita di un figlio si apre un fondo per i due genitori e il figlio.
  Il saldo iniziale è zero. I risparmi precedenti restano personali e un
  cambio di alloggio lascia invariati i legami e i saldi.
- A ogni pagamento effettivo, compreso il saldo degli arretrati, metà va al
  lavoratore e metà al fondo. Chi vive senza legami familiari conserva tutto.
  Per paghe dispari alternare la destinazione della dracma residua, iniziando
  dal borsellino e salvando il turno fra un pagamento e il successivo.
- I figli adulti continuano a contribuire al fondo di origine. Quando formano
  una nuova famiglia dividono la sola quota familiare fra i due fondi, finché
  almeno un genitore è vivo. Se resta una dracma dispari, alternare i fondi.
  Il contributo totale resta invariato.
- I pensionati conservano l'accesso al fondo. Alla morte di un componente il
  fondo resta ai superstiti. Quando rimane un solo componente, il fondo si
  chiude e il saldo passa a quella persona, con la stessa tutela prevista
  per le eredità dei minori. L'eventuale ultima paga rientra nell'eredità.

Per esempio, una contadina e un fabbro ricevono 2 e 4 dracme. Conservano
rispettivamente 1 e 2 dracme e versano in tutto 3 dracme al fondo. Se la
famiglia spende una dracma per il figlio, nel fondo ne restano 2.

### Acquisti e risparmi

Ogni adulto ha un borsellino personale, indipendente dal letto occupato.
A 18 anni si apre il borsellino e a 65 anni si conservano i risparmi.
Per la prima prova, alla morte il saldo e l'eventuale ultima paga passano
ai figli in parti uguali, oppure alla comunità in assenza di figli vivi.
Le quote dei minori restano accantonate fino alla maggiore età.

Il villaggio continua a distribuire le razioni previste dalla politica
alimentare a tutti, inclusi minori, pensionati e adulti senza incarico.
La disponibilità di cibo resta vincolata alle scorte. Il primo acquisto
facoltativo è un pane extra al banco pubblico, al massimo uno per abitante
al giorno. Il fondo finanzia prima i minori e poi i pensionati. Gli altri
adulti pagano dal borsellino. Un pensionato può usare i propri risparmi
se il fondo è esaurito. Il limite vale per persona anche quando due fondi
possono coprire lo stesso acquisto. Il pane viene consumato subito e il
ricavato torna alla tesoreria.
Si applicano le stesse riserve e sospensioni delle esportazioni alimentari.
Il pane extra non sostituisce il pasto ordinario e non concede un secondo
bonus di varietà. Per il primo test registrare quante persone riescono
a permetterselo prima di collegare la spesa al malcontento.

### Esempio di bilancio

Con 30 dracme pubbliche, quattro contadini e due fabbri senza legami
familiari a giornata intera,
la paga totale è 16 dracme. Portare la tariffa dei contadini da 2 a 3 costa
4 dracme aggiuntive dal giorno successivo. A tariffe iniziali, dopo la paga
restano 14 dracme pubbliche. Se sei abitanti comprano un pane ciascuno a una
dracma, la tesoreria sale a 20 e restano 10 dracme nei borsellini. Il deposito
ha ceduto sei pani. Ogni trasferimento interno deve conservare il totale delle
monete, compresi fondi familiari, paghe riservate ed eredità accantonate.

### Verifiche e decisioni aperte

- Verificare che un aumento ai contadini lasci invariati gli altri mestieri
  e la paga già maturata. Salvare prima dell'alba e verificare al caricamento
  la tariffa prevista, i cambi di incarico e il saldo degli arretrati.
- Ripetere il ciclo con tesoreria vuota, nascite, pensionamenti, cambio di
  casa e salvataggio prima della paga. Verificare che nessuno perda il pasto
  ordinario per mancanza di denaro e che nessuna paga venga duplicata.
- Misurare dopo più periodi quanto denaro rimane fermo nei borsellini e
  quanto spesso il banco sospende le vendite per proteggere le scorte.
- Seguire un figlio fino alla formazione della sua famiglia. Verificare che
  la quota familiare non raddoppi, che due paghe da 3 dracme lascino in tutto
  3 dracme personali anche dopo un salvataggio e che la chiusura del fondo
  trasferisca il saldo una sola volta.
- Valutare la quota familiare e quali beni offrire oltre al pane. Una possibile udienza
  riguarda la scelta fra aumentare le paghe e importare pietra per un'opera
  pubblica prima che la carovana riparta.
