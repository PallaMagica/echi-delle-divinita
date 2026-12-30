# Merci in viaggio

![I carichi sulle figure del villaggio](deliveries.gif)

Il [foglio dei carichi](../../../Game/Assets/Art/Resources/villager_cargo.png)
contiene 37 celle trasparenti da 8×8 pixel, con pivot al centro della base.
Per rigenerarlo dalla radice del progetto usa
`python3 Tools/Art/Export-VillagerCargo.py` con Pillow.

| Colonne da sinistra, a partire da 1 | Contenuto |
|---|---|
| 1–8 | Gli otto carichi originali di [founding.png](founding.png) |
| 9–32 | Prodotti delle botteghe nell’ordine di `Good`, dalla lana all’abito ricamato |
| 33–35 | Minerale di rame, minerale di ferro, rimedio |
| 36–37 | Lingotti di rame e ferro |

Il trasportatore delle botteghe mostra il lotto in viaggio al deposito oppure
la dose per l’infermeria. Il medico mostra la dose durante il tragitto verso
il paziente. Al suo arrivo la fiala fa parte della posa di cura.

La cera arriva insieme al miele. Cenere e lingotti entrano direttamente
nelle scorte. Le loro quattro sprite sono pronte nel foglio e restano fuori
dall’anteprima dei trasporti.

In Unity, **Echi → Check Villager Animations** verifica le colonne del foglio,
il cambio di incarico, la scadenza del latte e il ripristino dei carichi.
