"""Build the city atlas from the 16 px concepts. Requires Pillow."""
from pathlib import Path
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parents[2]
cast = Image.open(root / 'ArtSources/Characters/Era3/cast.png').convert('RGBA')
atlas = Image.new('RGBA', (192, 96))
merchant, doctor, scout, smith, porter, donkey = range(6)
skin, wood, green, gold, iron, grey, clay = (
    '#E2BE88', '#704B39', '#3C654C', '#F2C65D', '#414052', '#665656', '#D38358')


def shift(frame, box, dx, dy):
    part = frame.crop(box)
    frame.paste((0, 0, 0, 0), box)
    frame.paste(part, (box[0] + dx, box[1] + dy), part)


def walk(frame, role, t, loaded=False):
    draw = ImageDraw.Draw(frame)
    x = 8 if role == porter else 7
    draw.rectangle((x, 13, x+1, 14), (0, 0, 0, 0))
    if t % 2:
        shift(frame, (0, 0, 16, 13), 0, 1)
        draw.point((x + t//2, 14), skin)
        draw.point((x + 2 - t, 13), skin)
    else:
        draw.line((x, 13, x+1, 13), skin)
        draw.point((x-1, 14), skin if t else wood)
        draw.point((x+2, 14), wood if t else skin)
    if role == scout:
        shift(frame, (10, 10, 11, 16), int(t < 2), -int(t % 2 == 1))
        draw.point((10, 11), skin)
    if loaded:
        y = 6 + t % 2
        draw.rectangle((5, y, 6, y+1), skin)
        draw.line((4, y+1, 6, y+1), clay)


def animal(frame, cycle, t):
    draw = ImageDraw.Draw(frame)
    if cycle == 1:
        draw.rectangle((0, 12, 15, 15), (0, 0, 0, 0))
        for leg, x in enumerate((2, 5, 8, 10)):
            phase = (t + (0, 2, 3, 1)[leg]) % 4
            dx = (1, 0, -1, 0)[phase]
            draw.line((x if leg != 3 else 9, 12, x+dx, 14-int(phase == 3)), grey)
            draw.point((x+dx, 14-int(phase == 3)), iron)
        shift(frame, (10, 2, 16, 10), 0, t % 2)
    elif cycle == 2:
        shift(frame, (10, 2, 16, 10), 0, (1, 3, 4, 2)[t])
    elif t:
        shift(frame, (10, 3, 11, 5), -int(t == 2), int(t == 1))
        shift(frame, (0, 10, 1, 13), int(t == 3), -int(t == 2))


def gesture(frame, role, t):
    draw = ImageDraw.Draw(frame)
    if role == smith:
        draw.rectangle((10, 5, 15, 14), (0, 0, 0, 0))
        x, y = [(11, 7), (10, 5), (14, 11), (13, 10)][t]
        draw.line((9, 10, 11, 9 if t < 2 else 11), skin)
        draw.line((11, 9 if t < 2 else 11, x, y), wood)
        draw.rectangle((x-1, y-1, x+1, y), iron)
        if t == 2:
            draw.point([(12, 9), (15, 8)], gold)
    elif role == merchant:
        y = (10, 9, 8, 10)[t]
        draw.line((9, 11, 11, y+1), skin)
        draw.point((11, y), gold)
    elif role == doctor:
        x = (10, 11, 12, 11)[t]
        draw.line((9, 10, x, 11), skin)
        # The renderer adds the carried dose only for a visit with medicine.
        draw.point((x, 10), skin)
    elif role == scout:
        y = (10, 8, 7, 8)[t]
        draw.line((8, 11, 9, y), skin)
        draw.line((9, y, 10, y), skin)


for role in range(6):
    x = (role+2)*16
    for column in range(12):
        cycle, t = divmod(column, 4)
        frame = cast.crop((x, 0, x+16, 16))
        if role == donkey:
            animal(frame, cycle, t)
        elif cycle == 1 or (cycle == 2 and role == porter):
            walk(frame, role, t, cycle == 2)
        elif cycle == 2:
            gesture(frame, role, t)
        elif t:
            # Breathing, then a small glance. Keep the feet planted.
            left = 7 if role == porter else 5
            shift(frame, (left, 4, 11, 9), int(t >= 2), -int(t != 3))
            if t != 3:
                ImageDraw.Draw(frame).line((8, 8, 9, 8), skin)
        assert frame.getbbox()[3] == 15, (role, column)
        atlas.paste(frame, (column*16, role*16))
atlas.save(root / 'Game/Assets/Art/Resources/city_characters.png')
