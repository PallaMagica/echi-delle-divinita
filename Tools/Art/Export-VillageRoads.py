"""Village road atlas. Columns use the terrain palette's N/E/S/W connection bits."""
from pathlib import Path
from random import Random
from math import hypot
from PIL import Image

output = Path(__file__).resolve().parents[2] / "Game/Assets/Art/Resources/village_roads.png"
sheet = Image.new("RGBA", (256, 144))
palettes = [
    "805332 98663c b47a45 c78e53 dba564 e6b982",
    "945c33 b4783f d5934d e6aa60 f2c176 ffe0a2",
    "746045 907657 b29b78 c8b48e d7c39e ead7ae",
]
for era, palette in enumerate(palettes):
    colors = [bytes.fromhex(c) for c in palette.split()]
    for variant in range(3):
        for mask in range(16):
            rng = Random(100 * era + 20 * variant + mask)
            tile = Image.new("RGBA", (16, 16))
            # Slightly offset courses of limestone blocks.
            stones = [(x + rng.randrange(2), y + rng.randrange(2), rng.choice([3, 3, 4]))
                      for y in range(-2, 20, 4) for x in range(-4 + (y // 4 % 2)*2, 21, 5)]
            for y in range(16):
                for x in range(16):
                    dx, dy = x - 7.5, y - 7.5
                    d = hypot(dx, dy)
                    if mask & (1 if dy < 0 else 4):
                        d = min(d, abs(dx))
                    if mask & (8 if dx < 0 else 2):
                        d = min(d, abs(dy))
                    edge = min(x, y, 15-x, 15-y)
                    depth = (3.15, 4.1, 5.1)[era] - d
                    if edge:
                        depth += rng.uniform(-1, 1) * (1, .75, .48)[era]
                    if depth < -.9:
                        continue
                    if depth < 0:
                        tile.putpixel((x, y), (79, 56, 27, 105))
                        continue
                    tone = 1 if depth < .55 else 2 if depth < 1.4 else rng.choice([2, 3, 3, 3, 3, 4])
                    if era == 2:
                        near, other = sorted((((x-u)**2 + (y-v)**2, v, t) for u, v, t in stones))[:2]
                        gap = other[0] - near[0]
                        tone = 0 if gap < 4 else (5 if y < near[1] else 2) if gap < 9 else near[2]
                        if depth < .55:
                            tone = 1
                    elif era == 1 and .45 < depth < 1.7 and rng.random() < .28:
                        tone = 5
                        if x and tile.getpixel((x-1, y))[3] == 255:
                            tile.putpixel((x-1, y), (*colors[4], 255))
                    elif rng.random() < .045:
                        tone = 5 if depth > 1.5 else 0
                    tile.putpixel((x, y), (*colors[tone], 255))
            sheet.paste(tile, (mask * 16, (era * 3 + variant) * 16))
sheet.save(output)
