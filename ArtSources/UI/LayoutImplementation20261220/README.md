# Verifica dell'interfaccia implementata

Schermate reali del Game View in Unity 6000.3.28f1, 20 dicembre 2026.
Riferimento approvato: [mockup](../LayoutProposal20261220/layout-concept.png).

- [Desktop 1672 × 900](desktop-1672x900.png): disposizione misurata sul mockup.
- [Desktop 1280 × 720](desktop-1280x720.png): tutti i comandi dei lavori visibili.
- [Scheda compatta 800 × 600](compact-inspector-800x600.png).
- [Tutorial compatto 800 × 600](compact-tutorial-800x600.png): la selezione
  resta conservata, mentre la scheda è temporaneamente nascosta.

La fixture usa dati illustrativi su una copia di validazione: richieste aperte,
scorte e campo in crescita permettono di controllare tutte le parti del layout.
Il fondale conserva gli asset e la visuale del gioco; non riproduce il paesaggio
illustrativo generato nel mockup. Non modifica salvataggi del giocatore.

## Verifiche

Entrypoint editor `VillageUILayoutValidation.RunCapture`, su una copia del
progetto con argomento `-uiValidationCopy`, senza `-batchmode` né `-nographics`
per consentire le catture a fine frame. Risultati in `UICaptures` nella copia.

Eseguiti con esito positivo:

- compilazione runtime ed editor in Unity;
- regole esistenti di tutorial, messaggi e sviluppo;
- catture di Lavori, Scorte, Costruzioni, Abitanti, Comunità, Governo, Udienze,
  Cronaca, menu partita e Sapere;
- aree UI che intercettano i clic, mappa ancora accessibile fra i pannelli;
- alternanza compatta e chiusura con Esc, senza perdere la selezione nascosta;
- esclusione della scheda mentre il tutorial compatto è espanso.

Risultato della fixture: `UI_CAPTURE_PASS`. Nessun errore gameplay registrato.
L'avvio dell'editor sulla copia ha prodotto un errore dell'indice Search di
Unity, registrato separatamente dal controllo gameplay.

Un agente revisionatore ha confrontato direttamente il mockup con sei catture
finali, inclusa Sapere. Esito: disposizione e gerarchia approvate; nessun taglio
o sovrapposizione residuo segnalato alle tre risoluzioni verificate.
