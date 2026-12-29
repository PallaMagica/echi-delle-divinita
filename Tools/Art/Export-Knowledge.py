"""Rebuild the four Sapere illustrations with Pillow and the village sprites."""

from pathlib import Path
from PIL import Image, ImageDraw

art = Path(__file__).resolve().parents[2] / "Game/Assets/Art"
resources = art / "Resources"
ui = resources / "VillageUI"
items = Image.open(ui / "gallery_items.png")
sheet = Image.new("RGBA", (4 * 256, 176))


def item(column, row):
    x, y = column * 224, row * 192
    return items.crop((x, y, x + 224, y + 192))


def stamp(image, x, bottom, size):
    image = image.convert("RGBA")
    image = image.crop(image.getbbox())
    ratio = size / max(image.size)
    image = image.resize((round(image.width * ratio), round(image.height * ratio)), Image.Resampling.NEAREST)
    card.alpha_composite(image, (x - image.width // 2, bottom - image.height))


for index in range(4):
    card = Image.new("RGBA", (256, 176))
    shadow = (7, 136, 249, 168) if index == 3 else (33, 143, 224, 162)
    ImageDraw.Draw(card).ellipse(shadow, "#282637")
    if index == 0:
        stamp(item(2, 1), 128, 149, 133)
    elif index == 1:
        stamp(item(1, 2), 162, 151, 110)
        stamp(item(2, 3), 101, 148, 127)
    elif index == 2:
        stamp(Image.open(resources / "Buildings/stone_house.png"), 128, 150, 136)
    else:
        stamp(item(2, 1), 189, 146, 120)
        stamp(Image.open(art / "Characters/Resources/VillagerPng/farmer_harvest_0.png"), 89, 148, 143)
    sheet.alpha_composite(card, (index * 256, 0))

sheet.save(ui / "knowledge.png")
