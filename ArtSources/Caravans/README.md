# Le tre carovane

![Marcia e sosta delle tre carovane](journeys.gif)

La carovana di Elaia usa le due anfore della variante A con la foglia
d’ulivo della B sull’anfora maggiore. Il [carico finale](goods-final.png)
riprende gli [studi delle anfore](Elaia/concept.png). I carichi identificano
le città. Le offerte effettive variano a ogni viaggio.

## Animazioni in Unity

Nella scena **Era3_Botteghe** la carovana di Thalassia è già al mercato.
Alla ripresa del tempo restano circa 14 secondi di sosta. Le carovane
delle rotte si avvicinano al mercato negli ultimi due secondi del viaggio
e ripartono nei primi due del ritorno. La sosta dura 60 secondi.
L’asinello itinerante ha un calendario indipendente.

Il gioco cerca un tratto libero che includa un sentiero entro sei celle dal
mercato. La lunghezza del tratto limita il movimento. Se manca lo spazio
per le quattro celle del convoglio, compare solo l’asino da soma della città.
Se tutti i tratti sono occupati, la visita prosegue senza animazione.
Durante la visita ogni convoglio mantiene il proprio posto anche quando
arrivano o ripartono altri mercanti. Se un cantiere riduce lo spazio di
manovra, il gioco accorcia il tragitto mantenendo il centro della sosta.
Cerca un altro posto solo se il tratto rimasto non può più ospitare il
convoglio o non raggiunge più un sentiero. Al caricamento i posti vengono
ricalcolati dalle visite attive e dal terreno disponibile.
Queste scelte grafiche lasciano invariati ordini, merci e tempi di scambio.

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
