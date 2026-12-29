"""Rebuild the construction menu atlas with Pillow. Coordinates start at the top left."""
from pathlib import Path
import re
from PIL import Image, ImageDraw

assets = Path(__file__).resolve().parents[2] / "Game/Assets"
resources = assets / "Art/Resources"
ui = resources / "VillageUI"
atlas = Image.new("RGBA", (1440, 1216))
draw = ImageDraw.Draw(atlas)
gold, bronze = "#e4bf87", "#76605b"


def frame(x, y, width, height, name, scale=3):
    source = Image.open(ui / (name + ".png")).convert("RGBA")

    def slices(size):
        edge = 7 * scale
        return [(0, 7, 0, edge), (7, 9, edge, size - 2 * edge), (9, 16, size - edge, edge)]

    for left, right, dx, w in slices(width):
        for top, bottom, dy, h in slices(height):
            patch = source.crop((left, top, right, bottom))
            atlas.alpha_composite(patch.resize((w, h), Image.Resampling.NEAREST), (x + dx, y + dy))


def diamond(x, y, radius):
    draw.polygon([(x-radius, y), (x, y-radius), (x+radius, y), (x, y+radius)], gold)


frame(0, 0, 1440, 904, "panel", 4)
for start, end in [(68, 514), (926, 1372)]:
    draw.rectangle((start, 68, end, 69), bronze)
    diamond(end if start == 68 else start, 69, 7)
frame(1322, 40, 66, 60, "button")
for sign in [-1, 1]:
    draw.line((1344, 70-11*sign, 1366, 70+11*sign), "#f8dfaf", 4)
draw.line((394, 137, 394, 733), bronze, 2)
draw.rectangle((53, 759, 1387, 760), bronze)
diamond(394, 759, 7)

for x, style in [(0, "card"), (320, "hover")]:
    frame(x, 912, 306, 290, style)
    draw.ellipse((x+78, 1082, x+228, 1103), "#292637")
    draw.line((x+40, 1129, x+266, 1129), gold if x else bronze, 2)
diamond(593, 945, 17)
draw.line([(585, 945), (591, 951), (601, 938)], "#302739", 4)
frame(640, 912, 329, 76, "hover")
diamond(947, 950, 9)
frame(980, 912, 66, 60, "button")
frame(640, 1000, 293, 82, "hover", 4)

# Recolour the HUD's wood and stone pixels for the cost display.
theme = (assets / "Scripts/Gameplay/VillageUITheme.cs").read_text()
icons = re.findall('"([0123/]{100,})"', theme)
for left, pixels, palette in zip([640, 777], icons, [
    [None, "#b5774e", "#523537", "#ffc57b"], [None, "#a8a6ac", "#514957", "#e2d9c8"]
]):
    for y, row in enumerate(pixels.split("/")):
        for x, pixel in enumerate(row):
            if pixel != "0":
                draw.point((left + x, 1100 + y), palette[int(pixel)])
    tile = atlas.crop((left, 1100, left+16, 1110))
    atlas.paste(tile.resize((64, 40), Image.Resampling.NEAREST), (left, 1100))

atlas.save(ui / "construction_menu.png")
