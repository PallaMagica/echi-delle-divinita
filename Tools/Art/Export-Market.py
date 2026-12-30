"""Combine the square stall and the turquoise textile on the 24 px village grid."""
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parents[2]
concepts = root / "ArtSources/Buildings/Era3/Market"
stall = Image.open(concepts / "c-piazza.png").convert("RGBA")
textiles = Image.open(concepts / "b-tessuti.png").convert("RGBA")
# Hang the patterned end over the counter, between the fruit and the amphora.
stall.paste(textiles.crop((15, 15, 20, 22)), (10, 16))
# Use the wood shadow for the dark recess to keep the five-colour palette.
for y in range(24):
    for x in range(24):
        if stall.getpixel((x, y)) == (40, 37, 54, 255):
            stall.putpixel((x, y), (112, 75, 57, 255))
stall.save(root / "Game/Assets/Art/Resources/Buildings/market.png")
