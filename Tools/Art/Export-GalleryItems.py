"""Bake transparent gallery illustrations from village sprites and pixel art (Pillow)."""

from pathlib import Path
from PIL import Image, ImageDraw

r = Path(__file__).resolve().parents[2] / "Game/Assets/Art/Resources"
terrain = r.parent / "Terrain/IslandBiomeSprites/sprites"
i = Image.new("RGBA", (224 * 6, 192 * 4))


def put(a, x, y, height, base=False):
    a = a.convert("RGBA")
    a = a.crop(a.getbbox())
    k = height / max(a.size)
    a = a.resize((round(a.width * k), round(a.height * k)), 0)
    i.alpha_composite(a, (x - a.width // 2, y - (a.height if base else a.height // 2)))


def food(j):
    a = Image.new("RGBA", (32, 26))
    p = ImageDraw.Draw(a)
    dark = "#563739"
    br = "#925138"
    tan = "#d08545"
    h = "#ffcb70"
    l = "#ffe9b0"
    green = "#849648"

    def poly(coords, c):
        p.polygon(coords, c)

    def oval(x, y, w, z, c):
        p.ellipse((x, y, x + w - 1, y + z - 1), c)

    def ln(coords, c, w=1):
        p.line(coords, c, w)

    if j == 0:
        for x, y, w, z, c in [
            (1, 4, 30, 19, dark),
            (2, 5, 28, 16, br),
            (2, 5, 28, 13, tan),
            (4, 5, 24, 10, "#edac54"),
            (6, 5, 19, 6, h),
        ]:
            oval(x, y, w, z, c)
        for x in [9, 15, 21]:
            ln([(x - 2, 6), (x, 8), (x + 1, 12)], br, 2)
            ln([(x - 1, 6), (x + 1, 8), (x + 2, 11)], l)
        ln([(5, 16), (10, 18), (22, 18), (26, 16)], h)
        for x, y in [(4, 12), (7, 10), (16, 14), (24, 9), (20, 13), (10, 14)]:
            p.point((x, y), l)
    elif j == 1:
        for x, y in [(11, 1), (3, 7), (17, 6)]:
            oval(x, y, 13, 17, dark)
            oval(x + 1, y + 1, 11, 15, "#bf8764")
            oval(x + 1, y + 1, 10, 13, "#eec493")
            oval(x + 2, y + 2, 7, 10, "#ffebc4")
            oval(x + 3, y + 4, 3, 4, "#fff9e0")
    elif j == 2:
        for x, y, dx in [(6, 4, 1), (15, 0, 0), (26, 4, -1)]:
            for s in range(20):
                xx = x + round(s * dx * 0.4)
                p.rectangle((xx, y + s, xx + 1, y + s), tan)
                p.point((xx, y + s), h)
            for s in [0, 4, 8]:
                xx = x + round((s + 4) * dx * 0.4)
                for k in [-1, 1]:
                    poly(
                        [
                            (xx, y + s + 6),
                            (xx + k * 3, y + s + 4),
                            (xx + k * 4, y + s + 1),
                            (xx + k, y + s + 2),
                        ],
                        tan if k > 0 else h,
                    )
                    ln(
                        [(xx + k * 3, y + s + 1), (xx + k, y + s + 4)],
                        l if k < 0 else h,
                    )
            ln([(x, y), (x + dx, y + 4)], h, 2)
        ln([(10, 18), (21, 16)], br, 3)
        ln([(10, 17), (21, 15)], "#ffda83")
    elif j == 3:
        for x, y, dx in [(15, 10, -1), (15, 8, 1), (18, 13, 1)]:
            poly(
                [
                    (x, y),
                    (x + dx * 4, y - 6),
                    (x + dx * 12, y - 7),
                    (x + dx * 9, y - 2),
                ],
                green,
            )
            ln([(x, y), (x + dx * 9, y - 6)], "#c6c764")
        for x, y in [(5, 7), (13, 6), (20, 9), (2, 14), (10, 12), (17, 15), (9, 17)]:
            oval(x, y, 9, 9, dark)
            oval(x + 1, y + 1, 7, 7, "#a3354a")
            oval(x + 1, y + 1, 6, 5, "#dc4f55")
            oval(x + 2, y + 2, 3, 2, "#ffae84")
    elif j == 4:
        for x, y, k in [(12, 1, 18), (1, 9, 15)]:
            oval(x + k // 2 - 4, y + k // 3, 9, k * 2 // 3 + 3, br)
            oval(x + k // 2 - 3, y + k // 3, 6, k * 2 // 3 + 2, l)
            oval(x, y, k, k * 2 // 3, dark)
            oval(x + 1, y, k - 2, k * 2 // 3 - 2, "#b84c34")
            oval(x + 2, y, k - 5, k // 2, "#e47840")
            for dx, dy in [(4, 4), (8, 1), (k - 6, 5)]:
                oval(x + dx, y + dy, 3, 2, l)
    else:
        poly(
            [
                (10, 1),
                (22, 1),
                (19, 7),
                (26, 14),
                (27, 21),
                (23, 24),
                (7, 24),
                (5, 20),
                (6, 14),
                (13, 7),
            ],
            br,
        )
        poly(
            [
                (11, 2),
                (21, 2),
                (17, 8),
                (24, 14),
                (24, 20),
                (20, 22),
                (8, 22),
                (7, 17),
                (14, 8),
            ],
            "#d39a61",
        )
        poly([(8, 20), (9, 14), (14, 9), (17, 9), (13, 14), (12, 20)], "#f1c985")
        ln([(11, 6), (20, 6)], dark, 2)
        ln([(12, 5), (20, 5)], h)
        ln([(6, 16), (25, 16)], "#a74a36", 3)
        ln([(6, 16), (25, 16)], "#f0b462")
        ln([(16, 9), (18, 22)], br, 2)
    return a


def work(j, x, y):
    obj = [
        "plants/oak",
        "wood_straw_house",
        "plants/berry_bush",
        "rocks/rock_pile",
        "field_ready",
        "research_hall",
    ][j]
    path = (
        terrain / obj
        if "/" in obj
        else r / ("Farming" if j == 4 else "Buildings") / obj
    )
    put(
        Image.open(str(path) + ".png"),
        x + 32,
        y,
        [146, 128, 100, 103, 112, 135][j],
        True,
    )
    n = ["era_wood", "builder", "era_food", "era_stone", "farmer_harvest", "idle"][j]
    a = (
        Image.open(r / "builder.png").crop((16, 0, 32, 16))
        if j == 1
        else Image.open(r.parent / ("Characters/Resources/VillagerPng/" + n + "_0.png"))
    )
    put(a, x - 53, y + 6, 107, True)
    if j == 2:
        put(Image.open(terrain / "plants/mushrooms.png"), x + 77, y + 7, 49, True)
    if j == 5:
        put(food(5), x - 21, y + 6, 39, True)


# Each row corresponds to a group of cards in VillageGallery.
for n in range(6):
    x = n * 224 + 112
    work(n, x, 165)
    put(food(n), x, 192 + 93, [180, 141, 145, 157, 150, 129][n])


def material(n):
    a = Image.new("RGBA", (32, 32))
    p = ImageDraw.Draw(a)
    outline = "#482f32"
    if n == 0:
        for x, y in [(4, 14), (12, 17), (8, 9)]:
            p.polygon(
                [
                    (x, y),
                    (x + 13, y - 5),
                    (x + 17, y - 5),
                    (x + 17, y + 4),
                    (x + 4, y + 10),
                    (x, y + 8),
                ],
                outline,
            )
            p.polygon(
                [(x + 3, y + 1), (x + 15, y - 4), (x + 16, y + 3), (x + 4, y + 8)],
                "#975234",
            )
            p.line((x + 3, y + 2, x + 15, y - 3), "#dc8e4a", 2)
            p.ellipse((x - 2, y, x + 6, y + 9), outline)
            p.ellipse((x - 1, y + 1, x + 5, y + 8), "#f3c987")
            p.ellipse((x + 1, y + 3, x + 3, y + 6), "#b36a3b")
    elif n == 1:
        return Image.open(terrain / "rocks/rock_pile.png").convert("RGBA")
    elif n <= 4:
        pal = [
            ("#90462e", "#d97444", "#ffbf78"),
            ("#4c5369", "#8e94a5", "#dad7cf"),
            ("#24202c", "#423e4c", "#686072"),
        ][n - 2]
        for x, y in [(8, 2), (0, 11), (13, 14)]:
            p.polygon(
                [
                    (x, y + 10),
                    (x + 3, y + 3),
                    (x + 10, y),
                    (x + 16, y + 5),
                    (x + 17, y + 11),
                    (x + 11, y + 15),
                    (x + 3, y + 14),
                ],
                outline,
            )
            p.polygon(
                [
                    (x + 1, y + 10),
                    (x + 4, y + 4),
                    (x + 10, y + 1),
                    (x + 15, y + 6),
                    (x + 16, y + 10),
                    (x + 11, y + 14),
                    (x + 4, y + 13),
                ],
                pal[0],
            )
            p.polygon(
                [
                    (x + 1, y + 10),
                    (x + 4, y + 4),
                    (x + 10, y + 1),
                    (x + 13, y + 4),
                    (x + 9, y + 10),
                ],
                pal[1],
            )
            p.line((x + 4, y + 5, x + 10, y + 2), pal[2], 2)
    else:
        base, mid, top = (
            ("#a54b34", "#e0804f", "#ffc083")
            if n == 5
            else ("#5f6575", "#929fb2", "#e4e6dc")
        )
        for x, y in [(0, 13), (10, 17), (5, 7)]:
            p.polygon(
                [
                    (x, y + 8),
                    (x + 3, y + 3),
                    (x + 14, y),
                    (x + 18, y + 1),
                    (x + 20, y + 7),
                    (x + 8, y + 12),
                    (x, y + 10),
                ],
                outline,
            )
            p.polygon(
                [
                    (x + 1, y + 8),
                    (x + 4, y + 4),
                    (x + 15, y + 1),
                    (x + 17, y + 2),
                    (x + 19, y + 6),
                    (x + 8, y + 11),
                    (x + 2, y + 9),
                ],
                base,
            )
            p.polygon(
                [(x + 8, y + 11), (x + 9, y + 6), (x + 17, y + 2), (x + 19, y + 6)], mid
            )
            p.polygon(
                [(x + 4, y + 4), (x + 14, y + 1), (x + 17, y + 2), (x + 9, y + 6)], top
            )
    return a


def tool(n):
    a = Image.new("RGBA", (32, 32))
    p = ImageDraw.Draw(a)
    p.line((5, 27, 22, 9), "#794330", 5)
    p.line((5, 26, 22, 8), "#e4a660", 2)
    edge = "#f6edce"
    steel = "#a1adbb"
    if n == 0:
        p.polygon(
            [(12, 5), (16, 2), (23, 7), (30, 10), (28, 17), (23, 21), (20, 13)], steel
        )
        p.line([(29, 10), (27, 16), (23, 20)], edge, 2)
    elif n == 1:
        p.polygon(
            [(8, 3), (15, 3), (22, 7), (27, 13), (29, 21), (23, 14), (16, 8)], steel
        )
        p.line([(8, 3), (15, 3), (22, 7), (27, 13)], edge)
    else:
        p.arc((7, 1, 29, 25), 202, 455, steel, 4)
        p.arc((7, 1, 29, 25), 202, 455, edge)
        p.line((12, 20, 19, 24), "#dda15b", 3)
        p.line((12, 20, 20, 11), (0, 0, 0, 0), 6)
    return a


for n in range(7):
    put(material(n), n % 6 * 224 + 112, (2 + n // 6) * 192 + 93, 145)
for n in range(3):
    put(tool(n), (n + 1) * 224 + 112, 3 * 192 + 93, 142)
i.save(r / "VillageUI/gallery_items.png")
