"""Rebuild the Abitanti portraits from the village sprites with Pillow."""

from pathlib import Path
from PIL import Image, ImageDraw

art = Path(__file__).resolve().parents[2] / "Game/Assets/Art"
resources = art / "Resources"
characters = art / "Characters/Resources/VillagerPng"
terrain = art / "Terrain/IslandBiomeSprites/sprites"
ui = resources / "VillageUI"
items = Image.open(ui / "gallery_items.png")
builders = Image.open(resources / "builder.png")
width, height = 224, 160
sheet = Image.new("RGBA", (7 * width, 4 * height))


def stamp(image, x, y, *, scale=None, size=None):
    image = image.convert("RGBA")
    image = image.crop(image.getbbox())
    factor = scale or size / max(image.size)
    image = image.resize((round(image.width * factor), round(image.height * factor)), Image.Resampling.NEAREST)
    card.alpha_composite(image, (x - image.width // 2, y - image.height))


def person(name, x, scale, baseline=145):
    stamp(Image.open(characters / (name + ".png")), x, baseline, scale=scale)


def item(column, row):
    x, y = column * 224, row * 192
    return items.crop((x, y, x + 224, y + 192))


def ball():
    image = Image.new("RGBA", (10, 10))
    pen = ImageDraw.Draw(image)
    pen.ellipse((0, 0, 9, 9), "#783f36")
    pen.ellipse((0, 0, 8, 7), "#c46c48")
    pen.line([(1, 2), (4, 4), (7, 4), (8, 3)], "#ffda87", 2)
    pen.rectangle((3, 1, 5, 1), "#ffe8ae")
    return image


# Two rows per era, in the order of ResidentPose in ResidentsMenu.cs.
for era, prefix in enumerate(["", "era_"]):
    for pose in range(14):
        card = Image.new("RGBA", (width, height))
        if pose != 12:
            ImageDraw.Draw(card).ellipse((17, 135, 208, 154), "#282637")
        if pose == 0:
            person(prefix + "idle_0", 112, 13)
        elif pose == 1:
            stamp(item(2, 1), 175, 145, size=76)
            person("farmer_harvest_0", 90, 10)
        elif pose == 2:
            stamp(item(0, 2), 168, 145, size=89)
            person(prefix + "wood_0", 73, 12)
        elif pose == 3:
            stamp(Image.open(terrain / "plants/berry_bush.png"), 155, 145, size=98)
            person(prefix + "food_0", 71, 11)
        elif pose == 4:
            stamp(Image.open(terrain / "rocks/rock_pile.png"), 154, 145, size=105)
            person(prefix + "stone_1", 69, 12)
        elif pose == 5:
            stamp(Image.open(resources / "Buildings/wood_straw_house.png"), 163, 145, size=99)
            stamp(builders.crop((16, era * 16, 32, era * 16 + 16)), 66, 145, scale=12)
        elif pose == 6:
            stamp(Image.open(resources / "Buildings/research_hall.png"), 159, 145, size=113)
            person(prefix + "idle_0", 63, 13)
        elif pose == 7:
            person(prefix + "toddler_idle_0", 112, 13)
        elif pose == 8:
            person(prefix + "child_walk_1", 88, 12)
            stamp(ball(), 156, 145, size=40)
        elif pose == 9:
            person(prefix + "teen_walk_1", 112, 13)
        elif pose == 10:
            stamp(Image.open(terrain / "plants/flowers.png"), 160, 145, size=51)
            person(prefix + "elder_idle_0", 97, 13)
        elif pose == 11:
            # The gallery draws the current specialist's workplace alongside the adult.
            person(prefix + "idle_0", 66, 13)
        elif pose == 12:
            person(prefix + "idle_0", 86, 15)
            person(prefix + "child_idle_0", 146, 12)
        else:
            stamp(Image.open(resources / "Buildings/wood_straw_house.png"), 112, 145, size=135)
        sheet.alpha_composite(card, (pose % 7 * width, (era * 2 + pose // 7) * height))

sheet.save(ui / "resident_cards.png")
