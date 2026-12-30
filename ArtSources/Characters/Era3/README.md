# Gente di città

![Anteprima dei cicli di animazione](animations.gif)

L’anteprima alterna riposo, cammino e gesto caratteristico. I tempi sono
illustrativi. In Unity il movimento ha precedenza sul gesto di lavoro.

Il [foglio dei concept](cast.png) contiene prima i due riferimenti originali
e poi i sei soggetti della [tavola](concept.png). Per rigenerare
[l’atlante](../../../Game/Assets/Art/Resources/city_characters.png) dalla
radice del progetto usa `python3 Tools/Art/Export-CityCharacters.py` con Pillow.
Ogni cella misura 16×16 pixel, con pivot ai piedi (8, 1) e 16 PPU.

Le colonne 1–4 mostrano il riposo, le 5–8 il cammino e le 9–12 il gesto
indicato sotto. Le righe si leggono dall’alto.

| Personaggio | Quando compare il terzo ciclo |
|---|---|
| Mercante | Conta le monete durante il servizio al mercato |
| Medico | Assiste il paziente durante la visita |
| Esploratore | Scruta l’orizzonte durante una sosta |
| Fabbro | Batte il maglio durante un ordine di forgiatura |
| Trasportatore | Cammina con il carico di alimenti o delle botteghe |
| Asinello | Bruca durante la sosta della carovana itinerante |

Per vedere l’asinello apri **Era3_Mercato** e inquadra il mercato. Alla
ripresa del tempo restano circa 15 secondi di simulazione prima della partenza.
Il breve tratto davanti al banco è un’animazione locale. Le rotte ricorrenti
restano gestite dal sistema commerciale.
