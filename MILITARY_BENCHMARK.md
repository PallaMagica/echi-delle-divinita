# Prestazioni militari

Prove del 31 dicembre 2026 su Mac con Apple M2, a batteria, Unity 6000.3.28f1,
build macOS con Metal e interfaccia attiva a 1280 × 720, sincronizzazione
verticale disattivata e frequenza libera. Il gioco procede a velocità ×1.

## Risultati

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

## Metodo e limiti

Il banco di prova ricarica Era3_Mercato per ogni carico. Aggiunge abitanti
e assegna alla milizia il numero indicato. Distribuisce i soldati in muri di
scudi su celle libere, con posti vacanti dove il terreno è occupato. I tre
scenari contano 11, 44 e 86 compagnie. A fine campione risultano in posizione
64, 255 e 511 soldati. Una fortificazione su cinque è una torre, le altre
sono mura. Ci sono un'incursione di Petrea e un assedio a Thalassia simultanei.

Solo la build di prova genera queste forze e le posiziona direttamente sul
campo. Ripristina la salute dei nemici e la resistenza della porta fra i
fotogrammi per mantenere lo scontro attivo. Gli abitanti conservano le
normali routine. Il gioco continua a inviare al massimo quattro incursori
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

I [campioni grezzi](MILITARY_BENCHMARK.csv) comprendono tre versioni.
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

Per ogni esecuzione della versione finale verifica tre righe `MIL_RESULT`
e tre righe `MIL_INDEX_PASS`. La versione iniziale registra solo le misure.
