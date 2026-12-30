"""Rebuild workshop_animation.png with Python 3 and Pillow. No resampling."""
from math import cos, sin, radians
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2] / "Game/Assets/Art/Resources/Buildings"
PALETTE = ("#282536", "#5C5A66", "#704B39", "#A08A72", "#A2522C", "#D78949", "#E2BE88", "#F0E6D0", "#52888A")


def paint(image, x, y, *rows):
    # The extra eight rows above each building leave space for the smoke.
    for j, row in enumerate(rows):
        for i, pixel in enumerate(row):
            if pixel != " ":
                color = (0, 0, 0, 0) if pixel == "." else bytes.fromhex(PALETTE[int(pixel)][1:]) + b'\xff'
                image.putpixel((x + i, y + j + 8), tuple(color))


def mill(image, angle, _idle):
    # Restore the tiles and plaster behind the original painted sails.
    paint(image, 4, 2, "................", "................", ".......22.......",
          ".....25442......", "....22554222....", "...2542552442...",
          "..254442224442..", ".22222222222222.", "...3677777633...",
          "...3676776763...", "...3767776763...", "...3677677633...",
          "...3676677363...", "...6773222363...", "..37762000263...")
    for arm in range(4):
        theta = radians(-45 + angle * 7.5 + 90 * arm)
        dx, dy = cos(theta), sin(theta)
        for y in range(-1, 21):
            for x in range(1, 23):
                along = (x - 11.5) * dx + (y - 9.5) * dy
                across = (y - 9.5) * dx - (x - 11.5) * dy
                if not 0 <= along < 10:
                    continue
                if abs(across) <= .55:
                    paint(image, x, y, '2')
                if along >= 3 and -.35 <= across < 1.65:
                    paint(image, x, y, '6' if across < .55 else '7')
    paint(image, 11, 9, "63", "32")


def bakery(image, frame, idle):
    paint(image, 15, -7, *(['.......'] * 12))
    paint(image, 8, 17, "00000", "00000", "00000")
    if idle:
        paint(image, 8, 19, ("24202", "24502", "24204", "24202")[frame // 3])
        return
    flames = ((" 5   ", "465 4", "57655"), ("   4 ", " 5465", "56765"),
              ("  5  ", " 565 ", "45764"), ("4    ", "55 54", "67565"))
    paint(image, 8, 17, *flames[frame % 4])
    for offset in (0, 6):
        age = (frame + offset) % 12
        x = 17 + (0, -1, 0, 1, 2, 3)[age // 2]
        y = 4 - age
        if age < 3:
            paint(image, x, y, '7')
        elif age < 8:
            paint(image, x, y, '73', ' 7')
        elif age < 11:
            paint(image, x, y, '3' if age == 10 else '37')


def coop(image, frame, idle):
    paint(image, 5, 17, '...', '...', '...')
    paint(image, 14, 17, '.....', '.....', '.....')
    # The two birds pace and peck out of phase inside the existing fence.
    left = (0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0) if idle else (0, 1, 1, 2, 1, 0, 0, 0, 2, 0, 0, 0)
    paint(image, 5, 18, *[(' 4 ', '775'), ('4  ', '577'), ('  4', ' 75')][left[frame]])
    step = (0, 0, 0, 0, 0, 0, 0, 1, 1, 0, 0, 0) if idle else (0, 1, 1, 0, 2, 3, 4, 4, 3, 2, 5, 0)
    poses = [('   4 ', ' 7775', ' 777 '), ('     ', ' 7 4 ', ' 7775'),
             ('  4  ', ' 5777', '  777'), (' 4   ', '5777 ', ' 777 '),
             ('     ', ' 4 7 ', '5777 '), ('  4  ', '7775 ', '777  ')]
    paint(image, 14, 17, *poses[step[frame]])



def smoke(image, x, y, frame, idle):
    for offset in ((0,) if idle else (0, 4, 8)):
        age = (frame + offset) % 12
        if age >= 10:
            continue
        drift = (0, -1, 0, 1, 2)[age // 2]
        paint(image, x + drift, y - age, *(['3'] if idle or age > 7 else ['37', ' 3']))


def kiln(image, frame, idle):
    smoke(image, 11, 6, frame, idle)
    if not idle:
        paint(image, 10, 17, *[(' 4 ', '454'), ('4 4', '565'), ('  4', '465')][frame % 3])


def foundry(image, frame, idle):
    smoke(image, 16, 2, frame, idle)
    if not idle:
        paint(image, 12, 16, *[('  4 ', ' 554', '5675'), (' 4  ', '455 ', '5765'),
                              ('4  4', '5455', '6576')][frame % 3])
        paint(image, 9, 20, '4565' if frame % 2 else '5654')


def forge(image, frame, idle):
    # The smith already swings a hammer. Only the fire, smoke and billet move here.
    if idle:
        paint(image, 5, 14, '00000', '00000', '04440' if frame < 4 else '00400')
        return
    smoke(image, 6, 1, frame, False)
    paint(image, 5, 14, *[('  4  ', ' 554 ', '45654'), (' 4 4 ', ' 454 ', '56565'),
                           ('   4 ', ' 455 ', '46564')][frame % 3])
    paint(image, 14, 12, '6554' if frame < 6 else '5544')
    if frame in (2, 3, 4):
        age = frame - 2
        paint(image, 13 - age, 11 - age, '6' if age < 2 else '4')
        paint(image, 17 + age, 11 - age * 2, '5')


def market(image, frame, idle):
    # Keep the flag attached to the mast and delay the movement at the hem.
    flag = (0, 0, 1, 2, 2, 1, 0, 0, 0, 1, 1, 0)[frame]
    paint(image, 12, 0, *[('....', '444.', '44..'), ('..4.', '444.', '4...'),
                           ('..44', '444.', '44..')][flag])
    hem = (0, 0, 0, 0, 1, 1, 1, 0, 0, -1, 0, 0)[frame]
    if hem:
        cloth = image.crop((10, 28, 15, 31))
        paint(image, 10, 20, '44444', '22222', '.....')
        image.paste(cloth, (10 + hem, 28))
    if not idle:
        # A small awning ripple follows the flag.
        x = (2, 7, 12, 17)[frame // 3]
        paint(image, x, 10, '2222' if frame % 3 == 1 else '    ')


def weaver(image, frame, idle):
    if idle:
        # A loose fringe stirs, but the beater and shuttle stay still.
        if frame in (4, 5, 6):
            paint(image, 7, 20, '2666666666')
        return
    x = (6, 7, 9, 11, 13, 14, 14, 13, 11, 9, 7, 6)[frame]
    paint(image, 7, 12, '626262626')
    if frame in (0, 5, 6, 11):
        paint(image, 6, 13, '66666666666', '22222222222')
    # The shuttle crosses the open warp and returns before the next beat.
    paint(image, x, 13, '767')


def apiary(image, frame, idle):
    # Replace the three painted bees with independent closed flight paths.
    for x, y in ((2, 3), (12, 2), (21, 6)):
        paint(image, x, y, '. ', ' .')
    paths = (
        [(1, 7), (1, 6), (2, 5), (3, 4), (4, 3), (4, 2),
         (3, 1), (2, 1), (1, 2), (0, 3), (0, 5), (0, 6)],
        [(10, 5), (11, 4), (12, 3), (13, 2), (14, 1), (13, 0),
         (11, 0), (10, 1), (9, 2), (9, 3), (10, 4), (10, 5)],
        [(21, 7), (22, 6), (22, 5), (21, 4), (20, 3), (19, 2),
         (18, 1), (19, 1), (20, 1), (21, 2), (22, 3), (22, 5)])
    for path in paths[:1 if idle else 3]:
        x, y = path[frame]
        paint(image, x, y, '72' if frame % 2 else '7 ', ' 2')


def infirmary(image, frame, idle):
    # Breeze in the herb planter. The doorway opens during consultations.
    if frame in (3, 4, 5, 6):
        paint(image, 15, 17, '86867')
    if not idle:
        opening = (0, 0, 1, 1, 2, 2, 2, 2, 1, 1, 0, 0)[frame]
        paint(image, 7, 14, *[('88222', '88222', '82222', '82222'),
                               ('88722', '86222', '82222', '82222'),
                               ('87722', '87622', '86222', '22222')][opening])


# Pixel coordinates share the same 24 px lot and palette as the grain workshops.
for name, top, rows in [
    ('kiln', 6, [
        '         0000', '        013310', '      0012222100', '     013323233110',
        '    01322222222110', '   0132233223322210', '   0122322222232210',
        '  013223232232232110', '  012223220002222210', '  013222203331022310',
        '  012232013001102210', '  012222010000102210', '  013222010000102110',
        ' 06262620133331011000', ' 02222220000000001010', '  000000  1111  0000']),
    ('foundry', 2, [
        '             000000', '             033310', '              0310', '              0130',
        '      00      0310', '     0640    013310', '    064440   033110', '   06424440 01313110',
        '  064442444013313310', ' 0664444244401111310', ' 0222222222203311310',
        '  063777630331133110', '  063222630113331310', '  063000630330000310',
        '  063000631300000010', '  063000631300000010', '  063000631300000010',
        '  063000631300000010', '  032000331133331110', '  000000000000000000'])]:
    canvas = Image.new('RGBA', (24, 32))
    paint(canvas, 0, top, *rows)
    canvas.crop((0, 8, 24, 32)).save(ROOT / (name + '.png'))


source = Path(__file__).resolve().parents[2] / "ArtSources/Buildings/Era3"
(ROOT / 'forge.png').write_bytes((source / 'forge.png').read_bytes())

# Paired active/idle rows in WorkshopVisual order.
workshops = (mill, bakery, coop, kiln, foundry, forge, market, weaver, apiary, infirmary)
atlas = Image.new("RGBA", (12 * 24, len(workshops) * 2 * 32))
for row, draw in enumerate(workshops):
    base = Image.open(ROOT / (draw.__name__ + ".png")).convert("RGBA")
    for idle in (False, True):
        for frame in range(12):
            cell = Image.new("RGBA", (24, 32))
            cell.paste(base, (0, 8))
            draw(cell, frame, idle)
            atlas.paste(cell, (frame * 24, (row * 2 + idle) * 32))
atlas.save(ROOT / "workshop_animation.png")
