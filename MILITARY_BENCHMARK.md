# Prestazioni militari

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
