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

# Limestone, from the contact shadow to the sunlit face. Each entry is
# (start along the road, offset across it, pebble length) in the 16 px tile.
limestone = [(*bytes.fromhex(c), 255) for c in "664734 8e7862 b1a38c ded4b6 fff4d4".split()]
borders = [
    [(0, 4, 2), (3, 4, 3), (7, 5, 1), (10, 4, 3), (14, 4, 1),
     (1, 10, 3), (5, 11, 2), (9, 10, 2), (12, 10, 3)],
    [(1, 4, 3), (5, 4, 1), (8, 4, 2), (11, 4, 3),
     (0, 10, 2), (3, 10, 3), (7, 10, 1), (10, 11, 2), (13, 10, 2)],
    [(0, 4, 1), (2, 4, 2), (5, 4, 3), (10, 4, 1), (12, 4, 3),
     (1, 10, 2), (4, 10, 1), (6, 10, 3), (11, 10, 3), (15, 10, 1)],
]


def add_pebbles(tile, mask, variant):
    # Keep the light above the stones even when the path turns north.
    horizontal = {1: ("3", "0"), 2: ("43", "20"), 3: ("432", "210")}
    vertical = {1: ("30",), 2: ("43", "20"), 3: ("43", "32", "10")}

    def pebble(x, y, rows):
        for j, row in enumerate(rows):
            for i, tone in enumerate(row):
                tile.putpixel((x + i, y + j), limestone[int(tone)])

    for upright in (False, True):
        # Stop each border where a perpendicular branch opens onto it.
        start, end = (1, 4) if upright else (8, 2)
        left, right = (8, 2) if upright else (1, 4)
        if not mask & (start | end):
            continue
        for along, across, length in borders[variant]:
            side = left if across < 8 else right
            low = 0 if mask & start else 5
            high = 16 if mask & end else 11
            if mask & side:
                if along < 8:
                    high = 4
                else:
                    low = 12
            if along < low or along + length > high:
                continue
            if upright:
                pebble(across, along, vertical[length])
            else:
                pebble(along, across, horizontal[length])

    # Rounded tips, including the isolated tile before its neighbours arrive.
    for connection, x, y, shapes in [(1, 7, 10, horizontal), (4, 7, 4, horizontal),
                                     (8, 10, 7, vertical), (2, 4, 7, vertical)]:
        if mask in (0, connection):
            # The tip lies opposite the only connected edge.
            pebble(x, y, shapes[2 + variant % 2])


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
            if era == 1:
                add_pebbles(tile, mask, variant)
            sheet.paste(tile, (mask * 16, (era * 3 + variant) * 16))
sheet.save(output)
