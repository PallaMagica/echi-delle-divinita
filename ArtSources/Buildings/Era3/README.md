# Le botteghe del villaggio

![Cicli di lavoro](animations.gif)

Il mercato usa il [banco C](Market/c-piazza.png) con il bordo del
[tessuto B](Market/b-tessuti.png) appeso tra la frutta e l’anfora.
La [prima tavola](concept.png) e lo [studio del mercato](Market/concept.png)
restano come riferimenti per le varianti precedenti.

| Edificio | A riposo | Durante il lavoro |
|---|---|---|
| Forgia | Braci basse | Fuoco, fumo e scintille sul metallo |
| Mercato | Vento sul pennone e sulla stoffa | Il tendone ondeggia mentre il mercante presta servizio |
| Tessitura | Si muove il bordo del tessuto | La navetta attraversa l’ordito |
| Apiario | Un’ape intorno alle arnie | Tre api in volo |
| Infermeria | Erbe mosse dal vento | La tenda si apre durante le visite del medico |

## Esportazione

Dalla radice del progetto, con Python 3 e Pillow, eseguire in ordine

```sh
python3 Tools/Art/Export-CityShops.py
python3 Tools/Art/Export-Market.py
python3 Tools/Art/Export-WorkshopAnimations.py
python3 Tools/Art/Export-Construction.py
python3 Tools/Art/Export-Chronicle.py
```

L’[atlante](../../../Game/Assets/Art/Resources/Buildings/workshop_animation.png)
ha 12 colonne. Ogni edificio occupa due righe, prima il lavoro e poi il riposo.
I fotogrammi misurano 24×32 pixel con 8 pixel liberi sopra il lotto e pivot
a (12, 12) dal basso. La pausa congela la posa corrente.

Per controllare l’importazione e l’avanzamento dei cicli in Unity usa
**Echi → Check House Art**. La scena **Era3_Mercato** contiene mercato,
forgia, tessitura e infermeria. L’apiario va costruito.
