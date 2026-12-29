# Proposta di organizzazione dell'interfaccia

Stato: disposizione implementata, 20 dicembre 2026, dal mockup approvato
in [layout-concept.png](ArtSources/UI/LayoutProposal20261220/layout-concept.png).
Le sezioni seguenti documentano la proposta che ha guidato l'implementazione.
Le [schermate reali e la verifica](ArtSources/UI/LayoutImplementation20261220/README.md)
registrano il confronto visivo effettuato dal revisionatore.
Deriva dalla visione in README.md, dalla progressione in RESEARCH_DESIGN.md
e dal confronto fra due agenti su gerarchia e flussi del prototipo.
Il giocatore resta il sovrano umano: assegna lavori e prende decisioni di governo.

## Problema da risolvere

PrototypeUI concentra sette sezioni in un pannello di 280 px sulla destra.
Governo raccoglie salvataggio, messaggi, arrivi e amministratore; l'orologio
compare accanto ad Abitanti. Le finestre degli edifici sono invece fluttuanti.
Il problema è la classificazione dei contenuti oltre alla loro posizione.

## Disposizione proposta

| Zona | Contenuto | Quando compare |
|---|---|---|
| Fascia superiore sottile | Legno, pietra, cibo, abitanti e posti letto | Sempre dopo la fondazione |
| Estremità superiore destra | Giorno, ora, pausa e velocità | Sempre |
| Menu partita in alto a sinistra | Salva, carica, impostazioni | Su apertura |
| Barra inferiore centrale | Lavori, Costruzioni, Scorte, Abitanti, Governo, Sapere | Sempre dopo la fondazione |
| Centro, fra le due barre | Finestra ridimensionabile con categorie, schede e comandi | Lavori, Costruzioni, Scorte, Abitanti, Governo, Sapere o Cronaca |
| Sinistra, sopra la barra inferiore | Una vista operativa richiudibile | Altre funzioni di gestione |
| Destra, sotto la fascia superiore | Scheda della persona, casa, campo o edificio selezionato | Solo con selezione |
| Angolo inferiore sinistro | Accesso permanente alla Cronaca, non letti e breve avviso recente | Fuori dalle gallerie centrali, avviso quando serve |
| Alto a sinistra, sotto la fascia | Obiettivo corrente del tutorial | Durante la guida, nascosto nelle sette finestre centrali |

La mappa è lo spazio principale. A pannelli chiusi restano solo fascia, barra
comandi e accessi compatti. La scheda destra non ospita più i registri globali.
Il pulsante Cronaca apre la stessa finestra centrale usata dalle sezioni della barra.
Una sola vista di gestione può essere aperta; navigazione e risorse hanno
posizioni stabili. I valori del mockup sono illustrativi.

## Contenuti per funzione

- **Lavori:** adulti disponibili e assegnazioni di raccoglitori, boscaioli,
  costruttori e scalpellini. Per i contadini compare solo il totale e le
  assegnazioni restano nei campi. I ricercatori si possono assegnare anche
  dalla casa del sapere.
  Prima di una modifica manuale si rende visibile che sospenderà la delega,
  nei casi già previsti dalla simulazione.
- **Costruzioni:** cantieri, priorità nuove case/miglioramenti, campagna di
  miglioramenti, riserva di pietra, edifici e tracciamento campi disponibili.
  Le case del prototipo sono automatiche: non si introduce il piazzamento manuale.
  Ogni intervento mostra costo, requisito mancante e motivo dell'attesa.
- **Scorte:** capienze, consumi, consegne, autonomia, razioni in attesa e
  interventi sui depositi già disponibili. Cliccare Cibo nella fascia apre
  direttamente gli alimenti. Ogni scheda mostra la quantità in unità.
  La barra indica la quota sul totale degli alimenti presenti. A deposito
  vuoto tutte le barre restano vuote. Le medie conservano l'indicazione del periodo osservato.
- In **Abitanti → Registro** e **Famiglie** le schede usano gli stessi sprite
  della mappa, senza distinzioni visive di genere. Età, mestiere e oggetti
  distinguono le figure. Il nome completo compare in basso con l’età, la
  casa e l’attività o il legame familiare. **Alloggi** mostra le case e i
  posti occupati. **Mostra** centra la visuale e apre la scheda della persona
  o della casa. **Comunità** raccoglie benessere, fiducia, malcontento e
  memoria del villaggio. **Salute** e **Igiene** si attivano nella terza era.
- In **Governo → Politiche** i ritratti di Clea, Doro e Mirto permettono
  di confrontare le priorità prima di assegnare il mandato. Da qui si apre
  anche **Accoglienza**. Il contatore delle richieste appare su Governo e
  accanto a **Udienze**. Le altre categorie sono Tesoreria, Stipendi,
  Mercato, Botteghe e Sanità.
- In **Sapere → Ricerche** le tre schede mostrano lo stato delle scoperte.
  Sotto la selezione compaiono il beneficio e le barre di avanzamento.
  Per Agricoltura la fascia inferiore riporta il costo o i ricercatori
  assegnati e il comando disponibile. **Ricercatori** usa i controlli di
  Lavori per la casa del sapere. **Ere** mostra i requisiti della prossima era.
- In **Cronaca** la notizia selezionata occupa la parte alta, con illustrazione,
  titolo, giorno, ora e testo. Sotto compaiono fino a quattro altre notizie.
  Le categorie filtrano per argomento, urgenza o stato di lettura. Il rombo
  indica le righe da leggere. **Segna tutti come letti** agisce su tutta la
  sessione. **Riprendi** appare durante la pausa automatica per un avviso.
  Le decisioni sulle richieste restano in **Governo → Udienze**.
- **Menu partita:** salvataggio, caricamento e preferenze, compresa la pausa
  automatica per carenza alimentare. Non sono decisioni politiche del sovrano.

Scorte ha un ingresso esplicito nella barra, oltre agli indicatori cliccabili:
aiuta a scoprire la diagnosi economica senza conoscere scorciatoie nascoste.
Le icone eventuali accompagnano etichette leggibili.

## Scheda contestuale

Una sola sede stabile sostituisce le finestre fluttuanti: nome dell'elemento,
stato, problema attuale, personale e azioni pertinenti. Campo ed edificio
mostrano i propri incarichi; la persona mostra attività e alloggio.
Chiudere la scheda non modifica gli incarichi. Mostra o centra visuale è
un'azione esplicita, senza spostamenti di camera causati da semplici avvisi.

## Flussi da provare nel prototipo

1. **Redistribuire lavoro:** Lavori → disponibili e incarichi insieme → +/−.
   Per un campo, il collegamento apre la scheda locale senza cercarlo sulla mappa.
2. **Rispondere alla fame:** avviso persistente con razioni in attesa e pausa
   evidente → dettaglio Cibo → collegamenti a Lavori, campi e accoglienza.
   Scorte basse e razioni non pagate rimangono condizioni distinte.
   Si conserva l'attuale preferenza per la pausa automatica; gli avvisi ordinari
   non aprono viste né rubano il focus. La ripresa resta un comando esplicito.
3. **Sviluppare il villaggio:** Costruzioni → costo e condizione → autorizzazione
   o tracciamento solo dove già previsto → motivo dell'attesa e avanzamento.
4. **Decidere su una richiesta:** Governo con contatore → Udienze → richiedente,
   motivo, costo e conseguenze nello stesso spazio → decisione nello storico.
   Non si aggiungono scadenze: le richieste attuali possono restare aperte.
5. **Seguire la guida:** un solo obiettivo compatto → evidenzia il comando
   pertinente nella sua posizione reale → riconosce i risultati della simulazione.

## Dimensioni e comportamento

Su desktop ampio possono convivere vista sinistra e scheda destra. Come nel
mockup, fra i due pannelli resta circa il 59% della larghezza della mappa.
Sotto 1254 px le due viste si alternano in un unico spazio. La selezione resta
disponibile quando si chiude la gestione; riaprire una sezione riparte dall'alto.
Sotto 720 px le risorse usano due righe. I caratteri mantengono una scala minima
di 0,75 rispetto al riferimento, con scorrimento nelle viste più lunghe.
Il tutorial si riduce a una riga quando compete con una vista di gestione.
Esc chiude prima la vista in primo piano e annulla una modalità di piazzamento
prima di aprire il menu. I comandi UI bloccano i clic sulla mappa sottostante.

## Ordine di un'eventuale implementazione

1. Introdurre una disposizione condivisa per barra, vista operativa e scheda;
   aggiornare insieme disegno e aree che bloccano l'input sulla mappa.
2. Spostare i contenuti esistenti nelle nuove destinazioni, senza cambiare
   le regole della simulazione. Mantenere accessibili tutti i comandi attuali.
3. Unificare le schede di edifici e campi nella sede contestuale.
4. Collegare avvisi, indicatori e tutorial alle viste pertinenti.
5. Provare i cinque flussi su finestre ampie e strette, anche con testi lunghi,
   pausa per fame, conferma di sovrascrittura e caricamento del villaggio.

Alternativa valutata: un unico pannello inferiore per gestione e selezione.
Libera i lati ma copre il terreno e rende difficile confrontare incarichi
globali e stato di un campo. Si preferiscono zone con ruoli stabili e apertura
su richiesta; su schermi stretti la vista unica resta il ripiego previsto.

Non sono previsti in questa proposta minimappa, combattimento, miracoli,
nuove risorse, gruppi sociali o altre meccaniche non implementate.
