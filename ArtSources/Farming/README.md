# Campi coltivabili

`fields_concept_ai.png` è il concept generato con lo strumento ImageGen integrato.
Il prompt chiedeva cinque tile di coltivazione dall'alto coerenti con la casa e la
palette del villaggio: terreno preparato, semina, germogli, grano maturo e covoni
in attesa di trasporto; nessuna persona o testo.

`Tools/Art/Export-CropTiles.ps1` campiona ciascun concept su una griglia reale
16×16, usa sei colori della palette del mondo e rifinisce semi e germogli sulla
griglia. I PNG in `Game/Assets/Art/Resources/Farming` hanno 16 pixel per unità,
filtro Point e bordi netti; `fields_preview.png` è un ingrandimento senza filtri.
I solchi sono file continue, senza alternanza a scacchiera. Il terreno è opaco
per coprire la cella coltivata. Il campo usa una tile per cella, senza alterare
la posizione logica, gli accessi o il ciclo agricolo.

`field_stake_ai.png` è il concept ImageGen del paletto di cantiere; lo script lo
ricostruisce sulla griglia trasparente 16×16. Prompt: piccolo palo di legno con
un lembo di stoffa color paglia, vista dall'alto leggermente frontale, quattro
colori della palette, nessun terreno o personaggio. Quattro paletti segnano il
campo durante la prima preparazione, mentre i solchi compaiono per colonne
adiacenti in proporzione al lavoro già svolto. La modifica è solo visiva: dal
ciclo successivo il suolo coltivato rimane visibile e tempi e rese sono invariati.
