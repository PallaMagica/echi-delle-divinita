# Prestazioni militari

## Servizio continuativo con 1.000 soldati

Prova del 1° gennaio 2027 sul Mac M2 a batteria, Metal a 1280 × 720,
scena Era3_Mercato, simulazione civile attiva. Il test `-service`
misura cinque intervalli di 30 secondi reali a velocità ×4. In totale
sono circa 40 ore del villaggio. Ogni intervallo copre un cambio di turno.

Il test prepara 1.000 miliziani in 146 compagnie. Seleziona 17 postazioni
raggiungibili per tre squadre da otto, con 136 soldati di guardia e
272 di riserva. Gli altri 592 mantengono lo schieramento senza turni.
Il deposito riceve 16.000 razioni iniziali per isolare il costo delle
consegne dalla produzione alimentare. La simulazione gestisce energia,
sonno, morale e rifornimenti senza ripristini forzati. Le misure iniziano
dopo il reclutamento, la scelta delle celle e due secondi simulati.

Il controllo dei percorsi di un cambio verifica fino a otto tragitti di
andata e ritorno. Ora il villaggio avvia la verifica di una postazione per
fotogramma. Finché il cambio arriva, la compagnia uscente conserva il
posto. I tragitti dei soldati verso il presidio o il riposo condividono
con le marce il limite di 24 nuovi percorsi per fotogramma. Gli spostamenti
già in corso proseguono normalmente.

Nei [campioni del servizio](MILITARY_SERVICE.csv) `base` precede queste
modifiche e `final` le include. `military99` e `militaryMax` misurano
in millisecondi il blocco militare di LateUpdate, inclusi i controlli
per gli avvicendamenti. I tempi dell'intero fotogramma, che comprendono
anche movimento, simulazione civile e grafica, sono in `p99` e `max`.
I conteggi di cambi, razioni spedite, episodi di sfinimento e recuperi
sono cumulativi. Il recupero termina alla fine del riposo obbligatorio,
prima della marcia di ritorno. Le carenze sono rilevate a fine intervallo.
I risultati descrivono una singola esecuzione per versione.

| Misura sui cinque turni | Prima | Dopo |
|---|---:|---:|
| Picco aggiornamento militare | 13,071 ms | 1,665 ms |
| FPS medi | 211,0 | 212,0 |
| Peggior p99 del fotogramma | 6,754 ms | 6,774 ms |
| Fotogramma più lento | 21,061 ms | 24,228 ms |
| Fotogrammi oltre 16,67 ms | 17 su 31.650 | 15 su 31.806 |
| Cambi completati | 85 | 85 |
| Razioni da campo spedite | 2.674 | 2.677 |

Il picco della parte militare è sceso dell'87%. Il tempo tipico del
fotogramma è rimasto simile e il peggior fotogramma complessivo è stato
più lento. La simulazione ha mantenuto la velocità ×4 in ogni intervallo.
La build ha segnalato un `ComputeBuffer` liberato dal garbage collector
in chiusura, avviso presente anche nelle prove precedenti.

Nella prova finale, tutti i 592 soldati fuori dai turni hanno raggiunto
lo sfinimento almeno una volta. Nessuno dei 408 assegnati alla rotazione
lo ha raggiunto. Dei 595 episodi di sfinimento, 592 si sono conclusi e
tre erano ancora in corso alla fine della prova. Al quarto rilevamento
rimanevano solo 67 soldati in servizio oltre dieci caselle dal falò,
contro 456 al terzo e al quinto. È una conseguenza della partenza
simultanea con energia piena. Per mantenere coperte le postazioni più
importanti conviene predisporre riserve prima della partenza.

La prova di combattimento è separata. Dopo l'introduzione della logistica,
in 120 secondi a velocità ×1 la mischia fra 500 miliziani e 500 incursori
ha prodotto 16.156 fotogrammi (134,6 FPS). Il p99 peggiore fra i quattro
intervalli è stato 8,86 ms. Dodici fotogrammi hanno superato 16,67 ms.
Alla fine erano pronti 500 difensori e attivi 500 incursori. Il controllo
dei bersagli ha superato 2.000 confronti. Questa prova ripristina la salute
e la resistenza della porta per mantenere la mischia a carico costante.
I dati sono nelle righe `logistics` dei [campioni sul campo](MILITARY_FIELD.csv).

## Marce, volée e tenuta nel tempo

Prove del 1° gennaio 2027 su Mac M2 a batteria, con Metal,
interfaccia attiva a 1280 × 720, frequenza libera e velocità ×1. Ogni
scenario usa un nuovo processo con la scena Era3_Mercato. I risultati
includono la simulazione civile. La preparazione della scena, il
reclutamento e la scelta delle celle avvengono prima della misura.

| Scenario | FPS medi | p99 (ms) | Picco (ms) | Rallentamenti / fotogrammi |
|---|---:|---:|---:|---:|
| Marcia prima | 206,1 | 6,331 | 78,961 | 4 / 6184 |
| Marcia dopo | 201,4 | 6,560 | 36,481 | 4 / 6042 |
| Volée | 285,4 | 4,896 | 18,721 | 2 / 5290 |
| Mischia 0–30 s | 135,6 | 8,829 | 23,031 | 3 / 4068 |
| Mischia 30–60 s | 135,6 | 8,742 | 23,127 | 3 / 4067 |
| Mischia 60–90 s | 132,8 | 8,951 | 23,713 | 3 / 3986 |
| Mischia 90–120 s | 133,1 | 8,855 | 23,187 | 3 / 3993 |

[Campioni delle prove sul campo](MILITARY_FIELD.csv)

Il p99 è il tempo entro cui si completa il 99% dei fotogrammi. La colonna
dei rallentamenti conta i fotogrammi oltre 16,67 ms, il budget per 60 FPS.
Sono misure di singole esecuzioni. Il picco dipende anche dalle attività
del Mac durante la prova.

### Marcia di mille miliziani

I miliziani partono insieme da una cella di raduno e raggiungono posti
distinti in formazione. Il test seleziona celle raggiungibili. Il cronometro
parte a ordini assegnati e comprende la ricerca dei percorsi effettivi,
i movimenti e gli eventuali ricalcoli. Restano fuori la convalida dell'ordine
nell'interfaccia e la scelta della formazione. Gli abitanti possono
condividere una cella durante la marcia.

Il villaggio avvia al massimo 24 nuovi percorsi militari per fotogramma.
Le unità in attesa rimangono ferme e riprovano al fotogramma successivo.
Gli spostamenti già avviati e i tragitti dei civili proseguono regolarmente.
In entrambe le prove 999 soldati risultavano in posizione dopo 30 secondi,
con 1.029 percorsi calcolati e nessun percorso bloccato. Dopo la modifica
il 99% era in posizione dopo 15,5 secondi. Il conteggio richiede che gli
abitanti siano anche disponibili al servizio.

### Dodici volée

Ogni arciere ha un bersaglio fermo a tre caselle. A ogni scarica il test
seleziona 500 arcieri pronti tra 512, controllando la linea di tiro. Usa le
munizioni, i tempi di recupero, i proiettili e il calcolo degli impatti del
gioco. I bersagli restano al loro posto e il test somma i danni senza
rimuoverli. La prova isola il tiro con bersagli assegnati ed esclude il
costo della scelta autonoma del nemico. Le frecce riutilizzano gli oggetti
grafici e condividono lo sprite caricato alla prima richiesta.

In 18,533 secondi sono partite 6.000 frecce e sono stati registrati
72.000 danni, pari a 12 per freccia. La prima scarica ha richiesto 3,873 ms
per il lancio, inclusa la creazione degli oggetti grafici. La più lenta delle
successive ha richiesto 0,787 ms. Questi tempi escludono la selezione
dei tiratori e il volo, inclusi invece nei tempi del fotogramma.

### Due minuti di mischia

Le 84 compagnie schierano 500 miliziani contro 500 incursori petrei,
con 200 fortificazioni. Il test ripristina la salute dei due schieramenti e
la resistenza della porta a ogni fotogramma. Mantiene attive le regole
di combattimento e l'orologio. Nella prima prova, con le routine normali,
al calare della notte restavano 82 miliziani in servizio e l'incursione
era terminata. L'ultimo intervallo di quella prova è escluso dai risultati.

La tabella riporta la prova storica con la guardia notturna forzata dal
banco di prova. Da quando gli ordini sul campo restano attivi anche di
notte, il test usa le normali regole di servizio. Le assenze per malattia
rimangono possibili. Il risultato misura la stabilità a carico
costante per due minuti. Le partite lunghe e il bilanciamento delle
perdite richiedono verifiche separate.

Nella verifica del servizio continuativo (righe `continuous` del CSV),
all'ultima rilevazione erano in servizio 500 miliziani su 500, con
500 incursori ancora attivi. La simulazione ha attraversato le 21
senza sospendere gli ordini. Il ripristino della salute resta limitato
alla prova di carico.

### Ripetere le prove

Dopo la compilazione descritta nella sezione [Riproduzione](#riproduzione),
esegui dalla radice del progetto i quattro scenari in sequenza.

```sh
for mode in march volleys endurance service; do
  log="/tmp/echi-$mode.log"
  open -gnW "$PWD/Game/TempBench/Population.app" --args -militaryBench "-$mode" \
    -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "$log"
  grep -E 'BENCH_DEVICE|FIELD_RESULT|MIL_INDEX_PASS|SERVICE_START|SERVICE_PASS|Exception' "$log"
done
```

Verifica una riga `FIELD_RESULT` per la marcia e una per il tiro, quattro
per la mischia con `MIL_INDEX_PASS` e cinque per il servizio con
`SERVICE_PASS` alla fine. Un'eccezione invalida
la prova, anche quando il programma ha già stampato le misure.

## Fase 7 · Battaglie fino a 1.000 unità

Prove del 1° gennaio 2027 su Apple M2 a batteria, Unity 6000.3.28f1,
build macOS con Metal e interfaccia attiva a 1280 × 720, a velocità ×1,
senza sincronizzazione verticale o limite di fotogrammi. La versione di
partenza usa il codice di gioco di `f94d195` e il banco di prova di
`bc00149`. Entrambe le versioni eseguono due volte i quattro scenari.

Il combattimento salta i tentativi di attacco dei difensori in recupero,
che restano bersagli validi. Evita i controlli di tiro per chi non ha un
arco e quelli di mischia fuori portata, salvo possibili cariche.
Gli incursori aggiornano sprite, colore e posa dell'arma solo quando cambiano.
La simulazione continua a ogni fotogramma.

I tempi sono in millisecondi. Le prime due misure sono medie delle mediane,
l'ultima è il peggiore dei due 99° percentili. La soglia per 60 FPS è
16,67 ms per fotogramma.

| Soldati assegnati | Incursori | Fortificazioni | Combattimento prima → dopo | Fotogramma prima → dopo | p99 prima → dopo |
|---:|---:|---:|---:|---:|---:|
| 64 | 4 | 40 | 0,034 → 0,030 | 1,199 → 1,196 | 1,992 → 1,980 |
| 256 | 64 | 200 | 0,386 → 0,329 | 2,913 → 2,880 | 4,028 → 3,715 |
| 512 | 128 | 200 | 0,911 → 0,799 | 4,918 → 4,805 | 5,845 → 6,165 |
| 500 | 500 | 200 | 2,952 → 2,452 | 7,735 → 7,226 | 9,282 → 8,676 |

Con 1.000 unità il costo mediano del combattimento cala del 17% e quello
del fotogramma del 6,6%. La media delle frequenze passa da 127,4 a 136,2 FPS.
A 640 unità il p99 peggiora di 0,32 ms pur restando sotto la soglia.
Tutti i campioni mantengono la velocità ×1 e gli stessi danni cumulativi
per scenario. I controlli dei bersagli e del loro ordine passano in ogni prova.

Nella mischia più grande ci sono 84 compagnie, 500 miliziani assegnati,
500 incursori petrei e 200 fortificazioni. Alla verifica finale 499 dei
500 miliziani sono pronti alla postazione. Gli abitanti mantengono le
routine quotidiane. Ogni postazione ha un nemico a portata di mischia,
quindi nessun soldato vicino alla porta ha un attacco libero per l'assedio.
Il test verifica che l'assedio rimanga attivo e che la porta resti intatta.
Negli altri tre scenari richiede invece danni alla porta.

Il confronto riguarda la mischia di fanteria già schierata. La prova non
misura la marcia di mille unità, il tiro simultaneo di centinaia di arcieri,
le cariche di massa o la stabilità termica in una partita lunga.
I campioni `army-base` e `army-fast` nel [CSV](MILITARY_BENCHMARK.csv)
contengono le misure prima e dopo questa fase.

## Prove precedenti · Indicizzazione spaziale

Prove del 31 dicembre 2026 su Mac con Apple M2, a batteria, Unity 6000.3.28f1,
build macOS con Metal e interfaccia attiva a 1280 × 720, sincronizzazione
verticale disattivata e frequenza libera. Il gioco procede a velocità ×1.

### Risultati precedenti

Ogni riga riassume due esecuzioni prima e due dopo. I tempi sono in millisecondi.
Per il combattimento e il fotogramma intero riportiamo la media delle due mediane.
Per il 99° percentile del fotogramma riportiamo il peggiore dei due campioni.

| Soldati assegnati | Incursori | Fortificazioni | Combattimento prima → dopo | Fotogramma prima → dopo | p99 prima → dopo |
|---:|---:|---:|---:|---:|---:|
| 64 | 4 | 40 | 0,037 → 0,032 | 1,19 → 1,19 | 1,94 → 1,93 |
| 256 | 64 | 200 | 1,994 → 0,350 | 4,56 → 2,86 | 5,77 → 3,64 |
| 512 | 128 | 200 | 7,832 → 0,833 | 12,15 → 4,79 | 14,05 → 6,16 |

Nel caso maggiore il costo mediano del combattimento scende dell'89% e
quello del fotogramma del 61%. Il caso con quattro incursori mostra tempi
complessivi pressoché invariati. Tutti i campioni rispettano il criterio
del progetto di 16,67 ms al 99° percentile con simulazione a velocità piena.
La frequenza misurata è quella del ciclo di gioco, indipendente dal monitor.

### Metodo e limiti delle prove precedenti

Il banco di prova ricarica Era3_Mercato per ogni carico. Aggiunge abitanti
e assegna alla milizia il numero indicato. Distribuisce i soldati in muri di
scudi su celle libere, con posti vacanti dove il terreno è occupato. I tre
scenari contano 11, 44 e 86 compagnie. A fine campione risultano in posizione
64, 255 e 511 soldati. Una fortificazione su cinque è una torre, le altre
sono mura. Ci sono un'incursione di Petrea e un assedio a Thalassia simultanei.

Solo la build di prova genera queste forze e le posiziona direttamente sul
campo. Ripristina la salute dei nemici e la resistenza della porta fra i
fotogrammi per mantenere lo scontro attivo. Gli abitanti conservano le
normali routine. Nel gioco le città inviano da due a sette incursori
per volta. Le prove misurano il combattimento già in corso. Per valutare
marce di massa, cantieri, salvataggi estesi o partite prolungate servono
scenari dedicati. I risultati non stabiliscono un limite di popolazione.

Dopo un secondo di riscaldamento misuriamo cinque secondi per scenario.
Il tempo di combattimento comprende l'aggiornamento militare in LateUpdate,
inclusi proiettili, ricerca dei bersagli, torri, incursione e assedio.
Il tempo del fotogramma comprende anche simulazione civile, disegno e attese.
I danni cumulativi agli incursori e alla porta coincidono fra le versioni
per tutti e tre i carichi. La build finale confronta i soldati individuati
e il loro ordine con una scansione completa a fine campione, fuori dal cronometraggio.

I campioni del 31 dicembre nel [CSV](MILITARY_BENCHMARK.csv) comprendono tre versioni.
`base` è il commit `669afe2`. `fast` usa le posizioni condivise e l'elenco
delle torri. `final` esclude anche le barre della salute fuori inquadratura.
Le colonne `combat50` e `combat99` riguardano il solo aggiornamento militare,
`sim` il rapporto fra tempo simulato e reale, `gc` il totale delle raccolte
di memoria nella finestra, `damage` e `gate` i danni a incursori e porta.

## Riproduzione

Dalla radice di una copia di lavoro con il progetto chiuso in Unity, esegui
questi comandi in zsh. La build di prova termina automaticamente.

```sh
unity=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
"$unity" -batchmode -nographics -quit -projectPath "$PWD/Game" \
  -executeMethod PopulationBenchmarkBuild.BuildMilitary -logFile /tmp/echi-military-build.log
for run in 1 2; do
  log="/tmp/echi-military-$run.log"
  open -gnW "$PWD/Game/TempBench/Population.app" --args -militaryBench \
    -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "$log"
  grep -E 'BENCH_DEVICE|MIL_RESULT|MIL_INDEX_PASS|Exception' "$log"
done
```

Per ogni esecuzione della build attuale verifica quattro righe `MIL_RESULT`
e quattro righe `MIL_INDEX_PASS`. Queste ultime confrontano ordine e presenza
dei bersagli con una scansione completa, fuori dalla finestra di misura.
