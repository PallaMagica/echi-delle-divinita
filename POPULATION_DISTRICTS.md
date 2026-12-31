# Prestazioni con quartieri estesi

Prove del 30 dicembre 2026 su Mac M2 con 8 GB, a batteria, Unity 6000.3.28f1.
La [prima fase](POPULATION_BENCHMARK.md) manteneva gli edifici di un villaggio
di 55 persone. Qui aumentano anche le case, i pozzi, le latrine e le strade.
A 500 abitanti ci sono 268 case e 642 celle stradali. A 1.000 sono 518 e 1.289.

## Scenario

Ogni prova parte da Era3_Inverno. Il generatore collega i nuovi lotti alla
rete stradale, completa gli edifici e assegna le abitazioni. Ogni dieci adulti
aggiunti, quattro ricevono incarichi di lavoro. Gli adulti liberi si muovono
in gruppi fino a 32 verso una meta comune. Gli ordini di prova cedono la
precedenza alle attività ordinarie, compreso il riposo. Il test esclude
formazioni, scontri e gestione delle collisioni fra unità.

In parallelo avanzano 24 economie aggiuntive di città lontane. Il loro costo
esclude la simulazione fisica di altri 24 villaggi e le decisioni diplomatiche.
La costruzione istantanea dei quartieri esclude il costo della crescita naturale.

## Risultati con grafica

La serie finale usa Metal a 1280 × 720, velocità ×3, limite di 240 FPS e
sincronizzazione verticale disattivata. Dopo quattro secondi di riscaldamento
misuriamo otto secondi reali per popolazione. Per sostenere 60 FPS chiediamo
che il 99% dei fotogrammi impieghi al massimo 16,67 ms e che la simulazione
mantenga ×3.

| Abitanti | FPS medi | p50 (ms) | p95 (ms) | p99 (ms) | Massimo (ms) | Percorsi riusati / richiesti |
|---:|---:|---:|---:|---:|---:|---:|
| 300 | 145,9 | 7,82 | 9,15 | 15,17 | 30,94 | 228 / 538 |
| 500 | 127,6 | 8,21 | 9,07 | 19,78 | 37,50 | 341 / 780 |
| 750 | 118,5 | 8,29 | 9,16 | 37,71 | 43,29 | 557 / 1147 |
| 1000 | 114,6 | 8,36 | 9,18 | 40,09 | 45,60 | 737 / 1458 |

La simulazione ha mantenuto ×3 in tutte e quattro le prove. Solo il campione
da 300 rispetta anche la soglia del p99. È un riferimento provvisorio per
questo Mac. Con limite di 120 FPS la prova preliminare a 300 ha registrato
25,19 ms al p99. Prima di fissare un limite occorre ripetere le misure
a diverse velocità, con quartieri cresciuti durante una partita e su più
giornate. Il prossimo obiettivo è individuare con il profiler quali attività
si concentrano nei fotogrammi più lenti a partire da 500 abitanti.

## Un giorno di gioco a 500 abitanti

La prova senza grafica a 30 FPS massimi dura 125 secondi reali a ×3,
circa 375 secondi simulati contro i 360 di una giornata. Il ciclo ha
mantenuto ×3 con 28,5 FPS medi. Sono stati riutilizzati 3.255 percorsi
su 8.934 richieste. Unity ha registrato 1.228 raccolte di generazione zero.
La frequenza delle raccolte merita un controllo con il profiler.

La memoria allocata rilevata da Unity passa da 51,09 a 51,75 MB, con un
massimo campionato di 51,75 MB (MB decimali). La lettura avviene circa
una volta al secondo e a fine prova. Esclude parte della memoria del processo
e può perdere picchi brevi. Una giornata non basta per escludere perdite
di memoria su più stagioni o dopo salvataggi e caricamenti.

## Confronto delle ottimizzazioni

La copertura igienica viene ricalcolata quando cambiano i dati rilevanti.
Il movimento consulta un indice dei lotti, riutilizza le strutture di ricerca
A* e può copiare un tragitto dello stesso fotogramma, a parità di partenza e
destinazione, verificando di nuovo la percorribilità delle celle.

Nel [CSV](POPULATION_DISTRICTS.csv) le serie preliminari senza grafica
`beforephase2`, `afterphase2` e `pooled` durano sei secondi con limite di
120 FPS. La seconda introduce il riuso della copertura e la terza comprende
anche le ottimizzazioni del movimento. Fra la prima e la terza, a 500 abitanti
il p99 scende da 31,76 a 22,60 ms, a 1.000 da 44,58 a 44,07 ms e a 300
sale da 23,58 a 25,14 ms. Un singolo campione per configurazione non basta
per attribuire un guadagno stabile alle modifiche.

Anche `districtbaseline`, `phase2metal` e `phase2metal240` precedono la
correzione degli ordini durante il riposo. I limiti di FPS introducono
attese diverse. Confrontare solo serie con le stesse impostazioni.
Le serie aggiornate sono `phase2final` e `phase2correct`. Il campo `routes`
conta le richieste di percorso, `reused` quelle soddisfatte per copia.
Una cella vuota indica che la misura non era disponibile.

## Riproduzione

Preparare la build con il comando Unity della [prima fase](POPULATION_BENCHMARK.md#riproduzione).
Dalla radice del progetto eseguire in zsh i due comandi seguenti.

```sh
app="$PWD/Game/TempBench/Population.app"
open -gnW --env ECHI_COUNTS=300,500,750,1000 --env ECHI_SPEED=3 \
  --env ECHI_TRAFFIC=1 --env ECHI_DISTRICT=1 --env ECHI_CITIES=24 \
  --env ECHI_GROUP=32 --env ECHI_SECONDS=8 --env ECHI_CAP=240 \
  "$app" --args -screen-fullscreen 0 -screen-width 1280 -screen-height 720 \
  -logFile /tmp/phase2final.log

ECHI_COUNTS=500 ECHI_SPEED=3 ECHI_TRAFFIC=1 ECHI_DISTRICT=1 ECHI_CITIES=24 \
  ECHI_GROUP=32 ECHI_SECONDS=125 ECHI_CAP=30 nice -n 10 \
  "$app/Contents/MacOS/Game" -batchmode -nographics -job-worker-count 2 \
  -logFile /tmp/phase2correct.log
```

## Terza fase · picchi di elaborazione

Il 31 dicembre 2026 abbiamo ripetuto il confronto sullo stesso M2, questa
volta collegato alla corrente. I [campioni della terza fase](POPULATION_SPIKES.csv)
confrontano la revisione `f95af24` con la revisione `5d1eceb`.
I risultati a batteria riportati sopra restano separati.

Le misure diagnostiche senza grafica hanno evidenziato picchi sia nel calcolo
della copertura igienica sia nelle ricerche di percorso. I tempi delle singole
funzioni, rilevati in una copia strumentata, sono esclusi dal confronto finale.

- Chi condivide l'ingresso di casa riusa la lista ordinata dei servizi
  raggiungibili. Ogni abitante conserva la propria priorità e il proprio posto.
  Quando fallisce la ricerca di un posto, il calcolo evita di riesplorare
  le stesse sezioni sature per le richieste successive della stessa rete.
- La manutenzione trova strade e latrine per posizione e identificativo.
  L'indice viene ricreato dopo il caricamento. La lista salvata conserva
  l'ordine usato per scegliere tra incarichi con la stessa priorità.
- Una ricerca di percorso scarta le mete circondate da ostacoli e i tragitti
  che supererebbero le 96 celle anche proseguendo in linea diretta.
- Da 64 lavoratori in poi, dopo un viaggio impossibile verso cibo o pietra,
  i raccoglitori riprovano in 16 gruppi, dopo 5–5,47 secondi di simulazione.
  Lo scaglionamento riguarda solo i tentativi falliti. Il movimento e le
  consegne proseguono a ogni fotogramma.

Per ripetere il confronto, creare la build su ciascuna revisione e usare
il comando Metal sopra con `ECHI_COUNTS=500,1000,1000,500`. Tutti gli altri
parametri restano uguali. Le due ripetizioni per popolazione permettono
di osservare la variabilità a breve termine. Il p99 è calcolato separatamente
per ciascuna finestra di otto secondi.

| Versione | Abitanti | FPS medi | p95 (ms) | p99 (ms) | Massimo (ms) | Velocità |
|---|---:|---:|---:|---:|---:|---:|
| Prima | 500 | 193,3 | 8,68 | 12,03 | 26,75 | 3,01 |
| Prima | 1000 | 114,6 | 9,59 | 44,63 | 47,50 | 3,00 |
| Prima | 1000 | 113,4 | 9,63 | 45,07 | 48,87 | 3,00 |
| Prima | 500 | 198,8 | 8,53 | 12,57 | 28,83 | 3,00 |
| Dopo | 500 | 195,9 | 8,65 | 11,86 | 17,16 | 3,00 |
| Dopo | 1000 | 115,2 | 10,93 | 15,19 | 23,98 | 3,00 |
| Dopo | 1000 | 116,4 | 10,75 | 16,30 | 17,60 | 3,00 |
| Dopo | 500 | 198,6 | 8,58 | 11,27 | 17,61 | 3,00 |

A 1.000 abitanti la media dei due p99 scende da 44,85 a 15,75 ms
(circa il 65% in meno). Entrambi i p99 finali rispettano il criterio dei
60 FPS. Il fotogramma peggiore dura 23,98 ms. Il p95 sale da circa
9,6 a 10,8 ms e la mediana resta vicina a 8,4 ms. Il beneficio si concentra
quindi sui picchi più rari. Nelle due prove finali i camminatori completano
783 tragitti per finestra contro i 792 iniziali. La velocità simulata resta ×3.

Queste prove brevi sostengono l'obiettivo di 1.000 abitanti per questo
scenario. Restano da verificare le partite prolungate, il passaggio fra
stagioni e le battaglie con unità che interagiscono tra loro.
