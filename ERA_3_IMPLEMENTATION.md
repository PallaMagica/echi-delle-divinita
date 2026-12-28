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

## Fasi successive e responsabilità

- [ ] Fase 2, dopo la tesoreria. 03 Famiglie gestisce borsellini ed eredità.
  04 Governo gestisce salari e imposte. 05 Mercato integra gli acquisti e i
  prezzi dinamici. Verificare la conservazione del denaro tra famiglie e città.
- [ ] Fase 3, dopo il mercato interno. 06 Produzione realizza le filiere dalla
  lana al lusso. Seguire un capo dal pascolo all'acquisto e all'usura.
- [ ] Fase 4, dopo il vestiario. 07 Sanità gestisce esposizione, assistenza
  e politiche. 08 Urbanistica gestisce servizi, rete idrica e manutenzione.
  Provare un inverno e la copertura di un quartiere periferico.
- [ ] Fase 5, dopo mercato e filiere. 09 Commercio esterno estende le offerte
  a carovane e rotte. 10 Civiltà gestisce le città autonome. Verificare
  transazioni, cambi di simulazione e continuità al caricamento.

Riferimenti di progetto: [economia](ECONOMY_DESIGN.md), [salute](HEALTH_DESIGN.md),
[progressione](RESEARCH_DESIGN.md) e [governo](GOVERNANCE_DESIGN.md).
