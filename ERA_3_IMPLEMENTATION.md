# Terza era — Piano di implementazione

Il coordinamento integra i commit, verifica i salvataggi e avvia i controlli
Unity. Le modifiche parallele partono da una base comune in worktree separati.
Ogni responsabile aggiorna il proprio codice e le prove correlate. La revisione
controlla la fase integrata prima del passaggio a quella successiva.

## Fase 1 — Fondamenta

- [x] 01 Progressione. Prova di passaggio automatico e permanente a 40 abitanti,
  10 case di pietra, pane prodotto, utensile metallico e amministratore nominato.
  Soglie provvisorie. Mostrare requisiti e avanzamento, preservare la seconda era.
- [x] 02 Economia. Tesoreria in centesimi di dracma con saldo iniziale zero,
  entrate, uscite e registro. Verificare che un pagamento scoperto non cambi il saldo.
- [x] Coordinamento. Collegare la tesoreria all'interfaccia, provare una prima
  offerta commerciale limitata e salvare il progresso senza duplicare gli incassi.
- [x] Verifica. Controllare vecchi salvataggi, ripresa in terza era,
  regressioni di sviluppo e revisione del codice integrato.

### Controlli della prima fase

In Unity eseguire dal menu Echi i controlli Check Development Rules, Check
City Era, Check Village Treasury e Check City Trade. Su una copia di prova
in batch eseguire separatamente `DevelopmentPlayValidation.RunSaveRegression`
e `VillageTradeValidation.RunSaveRegression`. Il secondo imposta direttamente
la terza era per isolare il salvataggio di un'offerta parziale. Le cinque
condizioni di passaggio sono verificate nel controllo City Era. Resta da
bilanciare la progressione con una partita completa senza aiuti.

## Fase 2 — Economia interna

- [x] 03 Famiglie. Borsellini, fondi condivisi, eredità e tutela dei minori.
- [x] 04 Governo. Stipendi per incarico, imposte, riserve e arretrati.
- [x] 05 Mercato. Prezzi dinamici, limiti, acquisti e domanda insoddisfatta.
- [x] Coordinamento. Mercato costruibile, mercante, gestione del pane,
  collegamento con il calendario, registro abitanti e salvataggi.

Dal menu Echi eseguire Check Village Households, Check Village Payroll
e Check Village Market. Su copia di prova in batch eseguire
`CityEconomyValidation.Run`. Il controllo imposta la terza era e fornisce
risorse per isolare costruzione, assegnazione del mercante, prima paga,
vendite, conservazione delle dracme e ripresa dopo il caricamento.
Restano da bilanciare il ricavo delle esportazioni e la sostenibilità
delle paghe in città di grandi dimensioni.

## Fase 3 — Produzione e filiere

- [x] 06 Produzione. Sedici strutture con ricette, priorità, riserve,
  deterioramento, colture stagionali e un trasportatore condiviso.
- [x] Coordinamento. Incarichi e paghe, mercato, politiche invernali,
  acquisti personali e familiari, usura dei capi e salvataggi.
- [x] Verifica. Dal pascolo alla consegna e all’acquisto in partita.
  Controlli separati per scadenza del capo e cambio di politica.

Dal menu Echi eseguire Check Crafts e Check City Shopping. Su una copia
di prova in batch eseguire `CityCraftsPlayValidation.Run`. Il test imposta
la terza era, fornisce materiali, cibo e quattro dracme e usa tre abitanti
facendoli cambiare di mestiere. Verifica anche il caricamento dopo la vendita.
Ripetere `CityEconomyValidation.Run` per il mercato del pane.

Rimangono da bilanciare i tempi di trasporto, le capienze e i prezzi su
più cicli stagionali. Il prototipo usa un solo trasportatore delle botteghe.
L’abbigliamento è visibile nel registro.

## Fase 4 — Sanità e urbanistica

- [x] 07 Sanità. Esposizione invernale, riposo, medico a domicilio, rimedi,
  tre regimi ordinari ed emergenza con revoca manuale o automatica.
- [x] 08 Urbanistica. Pozzi, fontane e latrine, anteprima per zona,
  copertura su percorsi a piedi, pulizia e manutenzione con più addetti.
- [x] Coordinamento. Incarichi e paghe, prenotazione delle tariffe,
  erboristeria, consegne, pannelli e persistenza.
- [x] Verifica. Neve, quartiere oltre il guado, cambio di politica,
  salvataggio durante assistenza e manutenzione, regressioni delle filiere.

Dal menu Echi eseguire Check Village Health e Check Hygiene. Il secondo
prova il passaggio da 18 a 24 utenti oltre un guado e il limite delle
fontane collegate allo stesso pozzo. Su copia di prova in batch eseguire
`CityHealthPlayValidation.Run`. Il controllo imposta la terza era, fornisce
materiali, erbe, cibo e denaro e porta l’orologio all’inverno dopo il periodo
di grazia. I lavoratori costruiscono i servizi, preparano e consegnano il
rimedio. Il test salva con tariffa prenotata e verifica l’unico incasso
dopo il caricamento. Ripetere le due prove in partita delle fasi 2 e 3.

Restano da bilanciare tempi e costi su una partita completa. Terme,
acquedotti, fognature, malattie gravi ed epidemie sono estensioni future.

## Fase 5 — Commercio esterno e città autonome

- [x] 09 Commercio esterno. Carovane itineranti, ordini ricorrenti,
  limiti di prezzo, priorità, sospensione, revoca e registro.
- [x] 10 Civiltà. Contatti dalle spedizioni, produzione e consumi a distanza,
  visite alle città e decisioni del consiglio locale.
- [x] Coordinamento. Deposito, tesoreria, paghe, scorte e salvataggi.

Eseguire in Unity `CaravanValidation.Check` e `ForeignCityValidation.Check`.
Su copia di prova in batch eseguire `CityTradePlayValidation.Run`. La prova
anticipa i passaggi d'era, assegna un esploratore, costruisce il mercato,
vende legno e apre una rotta con Thalassia. Salva durante la visita e
controlla al rientro il carico e l'acquisto di una tunica per tre dracme.
Ripetere anche `CityEconomyValidation.Run` per paghe e riserve di pane.

La visita mostra un quartiere schematico. Tempi di viaggio, prezzi e
disponibilità delle merci richiedono ancora prove su più stagioni.

## Fase 6 — Collaudo della progressione e delle paghe

- [x] Partire dalla scelta della regione con tre fondatori. Raggiungere la
  città tramite lavori, spedizioni, produzione e nomina dell’amministratore.
- [x] Osservare quattro stagioni dall’attivazione degli stipendi. Verificare
  che gli incassi esterni corrispondano alla somma di cassa e fondi privati.
- [x] Salvare e ricaricare la città. Controllare popolazione, cibo, era,
  paghe attive, tesoreria, fondi privati e arretrati.
- [x] Mostrare la copertura giornaliera prima dell’attivazione e consentire
  una proposta uniforme senza cambiare le tariffe predefinite.

### Ripetere le partite

Su copia di prova avviare Unity con `-batchmode -nographics -projectPath`
seguito dal percorso assoluto della copia di Game e aggiungere
`-executeMethod CityProgressionValidation.Run -balanceSeed 1234`.
Ripetere con `-fundPayroll`, poi eseguire entrambe le configurazioni sul
seme 5678. Usare processi separati in sequenza perché le prove condividono
il salvataggio temporaneo. Omettere `-quit`. Il controllo termina da solo.
Il log contiene campioni `PROGRESSION` ogni 180 secondi simulati e il
riepilogo `PROGRESSION_PASS`. Gli importi nel log sono in centesimi.
Il successo indica progressione e coerenza dei dati. Fame e arretrati
sono misure economiche e vanno letti anche quando il controllo passa.

Entrambe le strategie vendono pane e legno alle carovane itineranti,
programmano l’imposta progressiva e sospendono gli arrivi a 42 persone.
Le nascite continuano. La strategia immediata attiva le paghe predefinite
al primo incasso. Con `-fundPayroll` si propone una dracma per ogni lavoro
e si attende almeno un giorno dall’apertura del mercato, con fondi per
una giornata intera agli incarichi correnti. Il test usa il normale deposito,
senza aggiungere abitanti, denaro o risorse e senza forzare l’era.

### Esiti in Unity 6000.3.28f1

| Seme | Paghe | Terza era (s) | Inizio paghe (s) | Abitanti finali | Minimo razioni dal mercato | Tesoreria (dr.) | Arretrati lordi (dr.) |
|---|---|---:|---:|---:|---:|---:|---:|
| 1234 | Immediate | 3089 | 3245 | 45 | 16 | 0,00 | 117,38 |
| 1234 | Con riserva | 3089 | 3734 | 47 | 13 | 41,87 | 0,00 |
| 5678 | Immediate | 3329 | 3358 | 46 | 16 | 0,00 | 111,62 |
| 5678 | Con riserva | 3329 | 3997 | 47 | 13 | 5,94 | 0,00 |

Tutte e quattro le partite hanno raggiunto la terza era con 40 abitanti
e trascorso zero secondi in stato di fame. Gli arretrati riguardano solo
giornate chiuse. Il saldo include quanto accantonato per il giorno in corso.
La strategia con riserva modifica sia la paga sia la durata della raccolta
di fondi. Il confronto non isola i due effetti. Sul seme 5678 la cassa finale
è inferiore al costo di un’altra giornata. La tenuta su più anni di paghe,
con rotte regolari, sanità e botteghe attive insieme, resta da verificare.

Riferimenti di progetto: [economia](ECONOMY_DESIGN.md), [salute](HEALTH_DESIGN.md),
[progressione](RESEARCH_DESIGN.md) e [governo](GOVERNANCE_DESIGN.md).
