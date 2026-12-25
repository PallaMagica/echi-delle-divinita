"""Build pixel animations from the same beach masks and tree PNGs as the biome catalog."""
from pathlib import Path
from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parents[2] / "Game/Assets/Art"
BIOMES = ART / "Terrain/IslandBiomeSprites"
sheet = Image.new("RGBA", (8 * 20, 23 * 16))


def put(row, frame, image):
    sheet.paste(image, (frame * 20, row * 16))


# Distance on the water side of each irregular beach mask. No foam on dry land.
for mask in range(1, 15):
    beach = Image.open(BIOMES / f"transitions/02_beach/beach_mask_{mask:02}.png").convert("RGBA")
    land = [(x, y) for y in range(16) for x in range(16) if beach.getpixel((x, y))[3]]
    for frame, reach in enumerate((4, 3, 2, 1, 1, 2, 3, 4)):
        cell = Image.new("RGBA", (20, 16))
        draw = ImageDraw.Draw(cell)
        for y in range(16):
            for x in range(16):
                distance = round(min((x-i)**2 + (y-j)**2 for i, j in land) ** .5)
                if distance == 0:
                    continue
                broken = (x + 2*y + frame//2) % 7
                if distance == reach and broken < (5 if frame < 5 else 3):
                    draw.point((x+2, y), "#E6F8FF" if 1 < frame < 5 else "#A4DCF2")
                elif distance < reach and broken == 1:
                    draw.point((x+2, y), "#6CBAE6")
        put(mask-1, frame, cell)

for frame in range(8):
    cell = Image.new("RGBA", (20, 16))
    draw = ImageDraw.Draw(cell)
    length = (1, 3, 5, 6, 5, 4, 2, 1)[frame]
    x = 5 + frame//2
    draw.line((x, 7, x+length-1, 7), "#E6F8FF" if frame in (2, 3) else "#A4DCF2")
    if 1 <= frame <= 5:
        draw.line((x+4, 9, x+6, 9), "#6CBAE6")
    if frame == 3:
        draw.line((x+2, 6, x+2, 8), "#FFFFFF")
    put(14, frame, cell)

for row, colors in enumerate((("#A07C34", "#D8B858"), ("#357A2E", "#89C754"), ("#1F4C26", "#519541")), 15):
    for frame, lean in enumerate((0, 1, 2, 2, 1, 0, -1, 0)):
        cell = Image.new("RGBA", (20, 16))
        draw = ImageDraw.Draw(cell)
        for x, y, height, direction in ((6, 10, 2, -1), (8, 10, 4, 0), (10, 10, 2, 1), (14, 6, 2, 1)):
            tip = x + direction + (lean if height > 2 else round(lean/2))
            draw.line((x, y, tip, y-height), colors[0])
            draw.point((tip, y-height), colors[1])
        put(row, frame, cell)

# Two spare pixels per side let the crown bend without cropping or shifting the roots.
for row, name in enumerate(("oak", "oak_autumn", "birch", "pine"), 18):
    tree = Image.open(BIOMES / f"sprites/plants/{name}.png").convert("RGBA")
    for frame, lean in enumerate((0, 1, 2, 1, 1, 0, -1, 0)):
        cell = Image.new("RGBA", (20, 16))
        for y in range(16):
            shift = round(lean * max(0, 11-y) / 11)
            cell.paste(tree.crop((0, y, 16, y+1)), (2+shift, y))
        put(row, frame, cell)

for frame in range(8):
    cell = Image.new("RGBA", (20, 16))
    draw = ImageDraw.Draw(cell)
    draw.point((10, 8), "#D4E06A")
    draw.point((11, 8 + (0, 1, 0, -1)[frame % 4]), "#78962A")
    put(22, frame, cell)

sheet.save(ART / "Resources/landscape_motion.png")
