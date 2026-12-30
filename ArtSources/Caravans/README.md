# Le tre carovane

![Marcia e sosta delle tre carovane](journeys.gif)

La carovana di Elaia usa le due anfore della variante A con la foglia
d’ulivo della B sull’anfora maggiore. Il [carico finale](goods-final.png)
riprende gli [studi delle anfore](Elaia/concept.png). I carichi identificano
le città. Le offerte effettive variano a ogni viaggio.

## Animazioni in Unity

Nella scena **Era3_Botteghe** la carovana di Thalassia è già al mercato.
Alla ripresa del tempo restano circa 14 secondi di sosta. Le carovane
delle rotte percorrono un tratto locale davanti al mercato durante gli
ultimi due secondi di avvicinamento e i primi due di ritorno. La sosta
dura 60 secondi. L’asinello itinerante ha un calendario indipendente.

L’[atlante di gioco](../../Game/Assets/Art/Resources/caravans.png) contiene
12 colonne da 80×24 px. Ogni città ha due righe, prima la sosta e poi la
marcia. L’ordine è Thalassia, Petrea, Elaia. Il pivot è a (40, 1) dal basso.
La pausa e il caricamento usano il tempo della rotta salvata.

Per rigenerare l’atlante, il carico finale e l’anteprima dalla radice del
progetto usa `python3 Tools/Art/Export-Caravans.py` con Pillow.

## [Tavola originale](concept.png)

Il [foglio delle carovane](caravans.png) contiene tre righe da 80×24 px
nell’ordine Thalassia, Petrea, Elaia. Ogni fila guarda verso destra.
La base delle ruote e degli zoccoli è sulla riga 22, contando da zero.

Per ricomporre le figure, usa le coordinate dall’angolo superiore sinistro.
Le colonne dei fogli seguono lo stesso ordine delle città.

| Elemento | Cella in pixel | Posizione |
|---|---|---|
| [Asino da soma](pack.png) | 16×16 | 1, 8 |
| [Carro](carts.png) | 24×24 | 18, 0 |
| [Carico del carro](goods.png) | 24×24 | 18, 0 |
| [Asino da tiro comune](draught.png) | 16×16 | 45, 8 |
| [Mercante](traders.png) | 16×16 | 62, 8 |

Il foglio delle carovane aggiunge il timone e le redini. La tavola aggiunge
le ombre e una prova di leggibilità sul sentiero.
