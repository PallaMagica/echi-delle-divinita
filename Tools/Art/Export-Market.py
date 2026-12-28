"""Rebuild the 24px wool awning and produce stall using the workshop palette."""
from pathlib import Path
from PIL import Image

colors = ("282536", "5C5A66", "704B39", "A08A72", "A2522C", "D78949", "E2BE88", "F0E6D0")
image = Image.new("RGBA", (24, 24))
rows = """
..........00
..........020
.....00000220000000
....0277744477744420
...027777455577764420
...076774455577774440
..02767744555777744420
..07777445555777774440
.0277774455557777744420
.0666664444446666644440
.0266602444402666024420
..00002000000200002000
...023020000000000230
...023000665005500230
...023065665055650230
..00232222222222222300
..06666555366665553320
..02222222222222222220
...035523355235523320
...022222222222222220
..12021011111111020211
....11..........11
"""
for y, row in enumerate(rows.strip().splitlines(), 1):
    for x, pixel in enumerate(row):
        if pixel != ".":
            image.putpixel((x, y), (*bytes.fromhex(colors[int(pixel)]), 255))
image.save(Path(__file__).resolve().parents[2] / "Game/Assets/Art/Resources/Buildings/market.png")
