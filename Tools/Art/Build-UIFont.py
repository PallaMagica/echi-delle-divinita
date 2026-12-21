"""Create static Alegreya UI weights and original UI symbols. Requires fonttools."""
import argparse
import math
from pathlib import Path
from fontTools.ttLib import TTFont
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.varLib.instancer import instantiateVariableFont


def polygon(pen, points):
    pen.moveTo(points[0])
    for point in points[1:]:
        pen.lineTo(point)
    pen.closePath()


def rectangle(pen, x, y, width, height):
    polygon(pen, [(x, y), (x + width, y), (x + width, y + height), (x, y + height)])


def symbol(codepoint, units):
    pen = TTGlyphPen(None)
    if codepoint == 0x2630:
        for y in (200, 465, 730):
            rectangle(pen, 120, y, 760, 70)
    elif codepoint == 0x2161:
        for x in (260, 640):
            rectangle(pen, x, 140, 80, 660)
    elif codepoint == 0x25B4:
        polygon(pen, [(180, 280), (820, 280), (500, 720)])
    elif codepoint == 0x25BE:
        polygon(pen, [(180, 720), (500, 280), (820, 720)])
    elif codepoint == 0x22EF:
        for x in (200, 500, 800):
            polygon(pen, [(x + 45 * math.cos(a * math.pi / 4), 450 + 45 * math.sin(a * math.pi / 4)) for a in range(8)])
    elif codepoint == 0x25A4:
        rectangle(pen, 170, 140, 50, 720)
        rectangle(pen, 780, 140, 50, 720)
        for y in (140, 810):
            rectangle(pen, 220, y, 560, 50)
        for y in (320, 480, 640):
            rectangle(pen, 300, y, 400, 40)
    glyph = pen.glyph()
    # Alegreya uses 1000 units per em; retain correct proportions if upstream changes.
    if units != 1000:
        coordinates = glyph.coordinates
        for i, (x, y) in enumerate(coordinates):
            coordinates[i] = (round(x * units / 1000), round(y * units / 1000))
    return glyph


def build(source, destination):
    destination.mkdir(parents=True, exist_ok=True)
    for weight, style in ((400, "Regular"), (600, "SemiBold")):
        font = TTFont(source)
        instantiateVariableFont(font, {"wght": weight}, inplace=True, updateFontNames=False)
        names = {1: "Echi Alegreya " + style, 2: "Regular", 4: "Echi Alegreya " + style,
                 6: "EchiAlegreya-" + style, 16: "Echi Alegreya", 17: style}
        for name in font["name"].names:
            if name.nameID in names:
                name.string = names[name.nameID].encode(name.getEncoding())
        units = font["head"].unitsPerEm
        order = font.getGlyphOrder()
        for codepoint in (0x2630, 0x2161, 0x25B4, 0x25BE, 0x22EF, 0x25A4):
            name = "echiUI" + hex(codepoint)[2:]
            order.append(name)
            font["glyf"][name] = symbol(codepoint, units)
            font["hmtx"].metrics[name] = (units, round(units * .12))
            for table in font["cmap"].tables:
                if table.isUnicode():
                    table.cmap[codepoint] = name
        font.setGlyphOrder(order)
        font.save(destination / ("Alegreya-" + style + ".ttf"))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("destination", type=Path)
    args = parser.parse_args()
    build(args.source, args.destination)
