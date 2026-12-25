# Terza era — Economia della città

Bozza di progettazione. La terza era seguirà una direzione mista, a partire
dall'economia. Il nome dell'era, le regole e i valori qui proposti sono
provvisori. Nessuna di queste meccaniche è attiva nel prototipo.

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
  secondo le regole esistenti. Le famiglie non hanno ancora portafogli.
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

Dopo il primo test valutare ordini ricorrenti con soglie, contratti stagionali
e spese pubbliche. Prima delle imposte decidere se le famiglie avranno redditi
propri e quali servizi riceveranno. Una futura udienza potrebbe riguardare
la richiesta dei fornai di garantire una fornitura all'estero durante l'inverno.
