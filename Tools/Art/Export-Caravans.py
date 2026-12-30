"""Generate 80 × 24 caravan poses from the separate concept layers (Pillow)."""
from pathlib import Path
from foreign_people import resident
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parents[2]
src = root / 'ArtSources/Caravans'
dest = root / 'Game/Assets/Art/Resources'
wood, dark, hoof, hide, skin = '#704B39', '#282536', '#414052', '#665656', '#E2BE88'


def read(name):
    return Image.open(src / (name + '.png')).convert('RGBA')


def tile(sheet, index, size):
    return sheet.crop((index * size, 0, (index + 1) * size, size))


def shift(im, box, dx, dy):
    part = im.crop(box)
    im.paste((0, 0, 0, 0), box)
    im.paste(part, (box[0] + dx, box[1] + dy), part)


carts, packs, traders, draught = map(read, ['carts', 'pack', 'traders', 'draught'])
goods = read('goods')
studies = read('Elaia/amphorae')
jars = tile(studies, 0, 24)
# Scale B's diagonal olive leaf down to the larger belly of A. Keep the two handles clear.
leaf = studies.getpixel((24 + 14, 10))
assert leaf[3] == 255
ImageDraw.Draw(jars).point([(13, 8), (12, 9), (13, 9), (11, 10), (12, 10), (10, 11)], leaf)
jars.alpha_composite(read('Elaia/olives'))
goods.paste(jars, (48, 0))
goods.save(src / 'goods-final.png')


def animal(base, t, moving):
    im = base.copy()
    pen = ImageDraw.Draw(im)
    if moving:
        im.paste((0, 0, 0, 0), (0, 12, 16, 16))
        # Stagger the four hoof contacts while the head nods twice per stride.
        for hip, delay in ((3, 0), (5, 2), (8, 3), (9, 1)):
            phase = (t + delay) % 4
            x = hip + (1, 0, -1, 0)[phase]
            y = 13 if phase == 3 else 14
            pen.line((hip, 12, x, y), hide)
            pen.point((x, y), hoof)
        shift(im, (10, 2, 16, 10), 0, t % 2)
    else:
        if t in (2, 3, 9):
            shift(im, (10, 3, 11, 5), -1, int(t == 3))
        if t in (6, 7, 8):
            shift(im, (0, 10, 1, 13), int(t == 7), -1)
    return im


def trader(city, t, moving):
    if city != 0:
        return resident(city, t if moving else t // 3, moving)
    im = tile(traders, city, 16)
    pen = ImageDraw.Draw(im)
    if moving:
        im.paste((0, 0, 0, 0), (0, 14, 16, 16))
        if t % 2:
            shift(im, (0, 0, 16, 13), 0, 1)
            pen.point((7 + t % 4 // 2, 14), skin)
        else:
            pen.point((6, 14), skin if t % 4 else wood)
            pen.point((9, 14), wood if t % 4 else skin)
    elif 4 <= t <= 7:
        # Look back at the load, keeping the rein hand in place.
        head = im.crop((5, 4, 12, 10)).transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        im.paste(head, (5, 4))
    return im


def wagon(city, t, moving):
    im = tile(carts, city, 24)
    pen = ImageDraw.Draw(im)
    if moving:
        # Retain the rim and hub, alternate diagonal and upright spokes.
        radius = 3 if city == 1 else 2
        for cx in (6, 17):
            cy = 22 - radius
            rim = dark if city == 1 else wood
            spoke = ('#F0E6D0', '#A08A72', skin)[city]
            for dx in range(1-radius, radius):
                for dy in range(1-radius, radius):
                    if dx == dy == 0:
                        continue
                    if dx*dx + dy*dy > (radius-1)**2 + 1:
                        continue
                    upright = dx == 0 or dy == 0
                    diagonal = abs(dx) == abs(dy)
                    lit = upright if t % 2 else diagonal
                    pen.point((cx+dx, cy+dy), spoke if lit else rim)
    cargo = tile(goods, city, 24)
    if city == 0:
        if t in (2, 3, 4, 5):
            shift(cargo, (1, 10, 4, 16), -1, 0)
    elif city == 1:
        if t in (1, 2, 3, 7, 8):
            shift(im, (5, 5, 8, 8), 0, -1 if t in (2, 3) else 1)
    elif t in (3, 4, 5):
        shift(im, (3, 7, 6, 9), 1, 0)
    im.alpha_composite(cargo)
    return im


def frame(city, t, moving):
    im = Image.new('RGBA', (80, 24))
    pen = ImageDraw.Draw(im)
    pen.line((38, 17, 51, 17), wood)
    pen.line([(58, 17 + (t % 2 if moving else 0)), (63, 19), (68, 18)], wood)
    if city == 2:
        pen.line((68, 18, 74, 15), wood)
    im.alpha_composite(animal(tile(packs, city, 16), (t+1) % 12, moving), (1, 8))
    im.alpha_composite(wagon(city, t, moving), (18, 0))
    im.alpha_composite(animal(draught, t, moving), (45, 8))
    im.alpha_composite(trader(city, t, moving), (62, 8))
    assert im.getbbox()[3] == 23
    return im


atlas = Image.new('RGBA', (80 * 12, 24 * 6))
for city in range(3):
    for moving in (False, True):
        for t in range(12):
            atlas.paste(frame(city, t, moving), (80*t, 24*(2*city+moving)))
atlas.save(dest / 'caravans.png')

# Compare the three routes at the same scale, first walking, then at rest.
preview = []
for moving, loops in ((True, 2), (False, 1)):
    for t in range(12 * loops):
        board = Image.new('RGB', (80, 72), '#F7EFD9')
        for city in range(3):
            y = 24 * (2 * city + moving)
            x = t % 12 * 80
            pose = atlas.crop((x, y, x + 80, y + 24))
            for start, end in ((1, 15), (21, 39), (46, 59), (67, 72)):
                ImageDraw.Draw(board).line((start, city*24+22, end, city*24+22), '#D7C6A3')
            board.paste(pose, (0, city*24), pose)
        preview.append(board.resize((640, 576), Image.Resampling.NEAREST))
preview[0].save(src / 'journeys.gif', save_all=True, append_images=preview[1:],
                duration=[120, 130] * 12 + [250] * 12, loop=0, disposal=1)
