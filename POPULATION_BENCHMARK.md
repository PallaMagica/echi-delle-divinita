# Carico della popolazione

Misure del 30 dicembre 2026 su Apple M2 con 8 GB di memoria, Unity 6000.3.28f1,
build macOS autonoma. Le prove grafiche usano Metal in finestra a 1280 × 720,
con interfaccia attiva, sincronizzazione verticale disattivata e frequenza libera.
Il tempo fra due fotogrammi del gioco include le attese del processo. Gli FPS
indicano la velocità del ciclo di gioco, indipendentemente dalla frequenza del monitor.

## Obiettivo di fluidità

Per valutare i 60 FPS usiamo un criterio prudente. Il 99% dei fotogrammi
deve rientrare in 16,67 ms e il tempo simulato deve seguire la velocità scelta.
Conserviamo anche il massimo, perché un singolo rallentamento può sfuggire
al percentile. Un valore più basso in millisecondi indica maggiore fluidità.

## Cosa viene simulato

Ogni prova ricarica Era3_Inverno con 55 abitanti. Per ogni dieci adulti
aggiunti dal comando di debug assegniamo un boscaiolo, un costruttore,
un raccoglitore e un addetto alla pietra. Sono disattivati gli arrivi spontanei
e la pausa automatica per gli avvisi urgenti. Gli altri sistemi continuano
a funzionare. I posti letto aggiuntivi sono temporanei. Case, campi, risorse,
edifici produttivi e territorio restano quelli dello scenario originale.
Le misure escludono la generazione della popolazione.

Nella prova con traffico, gli adulti senza incarico percorrono inoltre le
strade a 2,2 celle al secondo di simulazione. Le partenze sono distribuite
su tre secondi simulati. Il test usa il normale calcolo dei percorsi tra
destinazioni sulle strade migliorate. A 1.000 abitanti ci sono 577 camminatori
aggiuntivi. Dopo quattro secondi di riscaldamento misuriamo otto secondi
reali, equivalenti a 24 secondi di gioco a ×3. Nella prova ordinaria le
finestre sono di due e quattro secondi.

Questi campioni brevi misurano il costo degli abitanti e degli spostamenti.
Per fissare un limite di gioco servono anche città cresciute naturalmente,
con edifici e servizi proporzionati, turni, cambi di stagione, salvataggi e
partite prolungate. I risultati non sono trasferibili direttamente ad altri
dispositivi o risoluzioni.

## Risultati con traffico

**Con gli edifici fissi dello scenario iniziale il Mac di prova sostiene 1.000 abitanti.**
Per le città con edifici e strade proporzionati alla popolazione usare le
[misure della seconda fase](POPULATION_DISTRICTS.md).
A ×3 i due campioni a 1.000 abitanti rispettano il criterio. Anche il singolo
campione a 1.250 lo rispetta. A 1.500 abitanti il p99 varia fra 10,99 e
23,67 ms e solo una delle due prove rientra nel tempo previsto.
A 2.500 abitanti il tempo simulato mantiene ×3, con rallentamenti visibili
nei dati. Le righe duplicate indicano esecuzioni separate.

| Abitanti | Velocità | FPS medi | Mediana (ms) | p95 (ms) | p99 (ms) | Massimo (ms) |
|---:|---:|---:|---:|---:|---:|---:|
| 500 | ×1 | 473,6 | 2,02 | 2,62 | 2,85 | 8,66 |
| 1000 | ×1 | 268,3 | 3,57 | 4,27 | 5,22 | 16,08 |
| 1500 | ×1 | 185,3 | 5,19 | 5,99 | 7,21 | 25,71 |
| 100 | ×3 | 1142,9 | 0,82 | 1,05 | 1,62 | 6,62 |
| 300 | ×3 | 641,3 | 1,48 | 2,14 | 2,44 | 7,31 |
| 500 | ×3 | 440,8 | 2,10 | 2,86 | 3,50 | 9,21 |
| 750 | ×3 | 314,1 | 2,94 | 3,87 | 4,58 | 12,44 |
| 1000 | ×3 | 238,0 | 4,17 | 5,08 | 6,20 | 16,77 |
| 1000 | ×3 | 246,1 | 3,99 | 4,90 | 6,10 | 15,51 |
| 1250 | ×3 | 197,8 | 4,95 | 5,96 | 7,41 | 20,71 |
| 1500 | ×3 | 161,0 | 6,01 | 7,22 | 23,67 | 26,42 |
| 1500 | ×3 | 166,0 | 5,84 | 7,03 | 10,99 | 25,73 |
| 2000 | ×3 | 119,9 | 7,81 | 9,85 | 35,04 | 39,44 |
| 2500 | ×3 | 94,6 | 9,61 | 12,52 | 49,73 | 56,49 |

## Effetto delle modifiche

- Con 500 abitanti a ×3 senza rendering e senza traffico aggiuntivo, indicizzare
  gli incarichi ha ridotto il tempo mediano da 22,88 a 2,30 ms. I lavoratori
  conservano la posizione nella lista ordinata anche dopo cambi di mansione.
- Con 1.000 abitanti a ×3 e traffico, a parità di impostazioni grafiche e scenario,
  il tempo mediano è passato da 17,46 a 4,17 ms dopo gli interventi sui percorsi.
  Il 95° percentile è passato da 88,14 a 5,08 ms. I percorsi calcolati in otto
  secondi sono passati da 2.013 a 2.174. La ricerca usa i cantieri registrati
  e riutilizza le informazioni su alberi e terreno delle zone caricate.

I [campioni](POPULATION_BENCHMARK.csv) riportano anche le prove intermedie.
`baseline` e `optimized` confrontano gli incarichi senza grafica. `metal` e
`scale` misurano la build con incarichi indicizzati prima delle modifiche ai percorsi.
`traffic` aggiunge i camminatori. `fast`, `busy` e `repeat` usano entrambe
le ottimizzazioni e i camminatori. Le righe con velocità effettiva diversa
da quella richiesta sono escluse dalla stima. I conteggi di raccolta della
memoria (`gc`) valgono per l'intera finestra, con numero di frame variabile.

## Riproduzione

Dalla radice del progetto, su una copia con Unity chiuso, eseguire in zsh:

```sh
unity=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
"$unity" -batchmode -nographics -quit -projectPath "$PWD/Game" \
  -executeMethod PopulationBenchmarkBuild.Build -logFile /tmp/echi-build.log

for speed in 1 3; do
  open -gnW --env ECHI_COUNTS=500,1000,1250,1500,2000,2500 \
    --env ECHI_SPEED="$speed" --env ECHI_TRAFFIC=1 \
    "$PWD/Game/TempBench/Population.app" --args \
    -screen-fullscreen 0 -screen-width 1280 -screen-height 720 \
    -logFile "/tmp/echi-$speed.log"
  grep '^BENCH' "/tmp/echi-$speed.log"
done
```

Per la simulazione ordinaria usare `ECHI_TRAFFIC=0`. La build dedicata
definisce `ECHI_BENCHMARK` e si chiude da sola al termine. La partita normale
non include il codice di carico.
