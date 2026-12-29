"""Rebuild the Cronaca icon strip with Pillow, in ChronicleIcon order."""

from pathlib import Path
from PIL import Image

art = Path(__file__).resolve().parents[2] / "Game/Assets/Art"
resources = art / "Resources"
ui = resources / "VillageUI"
sheet = Image.new("RGBA", (640, 64))
palette = dict(a="#80513f", b="#ce905d", c="#f6d69b", d="#ffe8b9", e="#aa493f", f="#ed795b", g="#774036")


def pixel_icon(rows):
    image = Image.new("RGBA", (12, 12))
    for y, row in enumerate(rows.split("/")):
        for x, key in enumerate(row):
            if key in palette:
                image.putpixel((x, y), tuple(bytes.fromhex(palette[key][1:])) + (255,))
    return image


def stamp(index, image, size=60):
    image = image.convert("RGBA")
    image = image.crop(image.getbbox())
    ratio = size / max(image.size)
    image = image.resize((round(image.width * ratio), round(image.height * ratio)), Image.Resampling.NEAREST)
    sheet.alpha_composite(image, (64 * index + (64 - image.width) // 2, (64 - image.height) // 2))


stamp(0, pixel_icon("............/..aaaaaaaaa./.abdddddddda/.acbbbbbbbba/.abeeeeeeeeg/.afeeeeeeeeg/"
                    ".afeccccceeg/.afeeeeeeeeg/.afeccceeeeg/.afeeeeeeeeg/.abeeeeeeeeg/.agggggggggg"))
stamp(1, pixel_icon("............/............/.bbbbbbbbbb./bdbccccccbdb/bddbccccbddb/bdddbccbdddb/"
                    "bdddbggbdddb/bddbceefbddb/bdbccgeccbdb/bccccccccccb/.aaaaaaaaaa./............"))
stamp(2, pixel_icon(".....ff...../....fccf..../....fccf..../...fcggcf.../...fcggcf.../..fccggccf../"
                    "..fccggccf../.fccccccccf./.fcccggcccf./fccccggccccf/fccccccccccf/.eeeeeeeeee."))
for index, name in enumerate(["wood_straw_house", "research_hall", "market"], 3):
    stamp(index, Image.open(resources / "Buildings" / (name + ".png")))
stamp(6, Image.open(resources / "Discoveries/Ruins.png"))
stamp(7, Image.open(ui / "resident_cards.png").crop((1120, 480, 1344, 640)))
stamp(8, Image.open(ui / "gallery_items.png").crop((0, 384, 224, 576)))
stamp(9, Image.open(resources / "Buildings/granary.png"))
sheet.save(ui / "chronicle.png")
