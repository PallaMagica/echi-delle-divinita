"""Generate construction stages and hammer poses using Pillow and the original village sprites."""
from pathlib import Path
from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parents[2] / 'Game/Assets/Art'
BUILDINGS = ART / 'Resources/Buildings'
NAMES = ['wood_straw_house', 'research_hall_early', 'granary', 'mill', 'bakery', 'coop', 'kiln', 'foundry', 'forge', 'stone_house_early']
INK, SLATE, WOOD, STONE, CLAY, STRAW, LIGHT = ('#282536', '#5C5A66', '#704B39', '#A08A72', '#A2522C', '#E2BE88', '#F0E6D0')


def beam(draw, x, y, end):
    draw.line((x, y, end, y), STRAW)
    draw.line((x, y + 1, end, y + 1), WOOD)


def post(draw, x, y, base):
    draw.rectangle((x, y, x + 1, base), WOOD)
    draw.line((x, y, x, base - 1), STONE)
    draw.point((x, y), LIGHT)


def stone_course(draw, x, y, end):
    draw.rectangle((x, y, end, y + 1), SLATE)
    for i in range(x, end, 4):
        draw.line((i, y, min(end, i + 2), y), STONE)
        draw.point((i, y), LIGHT)


def stage(row, step):
    cell = Image.new('RGBA', (24, 24))
    draw = ImageDraw.Draw(cell)
    upgrade = row == 9
    if upgrade:
        cell.paste(buildings[0])
        if step >= 2:
            top = [18, 14, 10, 5][step - 2]
            cell.paste(buildings[row].crop((0, top, 24, 24)), (0, top))
        for x in (2, 19):
            post(draw, x, 7, 21)
            post(draw, x + 2, 8, 21)
            for y in (10, 14, 18):
                beam(draw, x, y, x + 3)
        beam(draw, 2, 10 if step < 4 else 6, 22)
        if step < 4:
            for y in (18, 20):
                stone_course(draw, 4, y, 9)
        return cell

    if step <= 1:
        for y in (10, 20):
            draw.line((4, y - 1, 19, y - 1), STRAW)
            for x in (4, 18):
                post(draw, x, y - 4, y)
        if step == 0:
            draw.rectangle((6, 6, 8, 7), CLAY)
    if 1 <= step <= 3:
        if step >= 2:
            for y in (10, 19):
                stone_course(draw, 4, y, 19)
            for x in (4, 18):
                draw.rectangle((x, 11, x + 1, 19), STONE)
        for y in (13, 15, 17):
            beam(draw, 6, y, 12)
            draw.point((6, y), LIGHT)
        if row != 0:
            for y in (15, 17):
                stone_course(draw, 13, y, 17)
    if step == 3:
        for x in (5, 17):
            post(draw, x, 6, 19)
        beam(draw, 4, 7, 19)
        draw.line((5, 13, 10, 8), WOOD)
        draw.line((18, 13, 13, 8), WOOD)
    if step >= 4:
        # Keep the workshop fixtures off the exposed rafters until the final frame.
        top = 12 if step == 4 else 7
        for x in (5, 17):
            post(draw, x, 8, 19)
        for x in (4, 18):
            draw.line((x, 10, 11, 4), WOOD, 2)
            draw.line((x, 9, 11, 3), STRAW)
        beam(draw, 4, 10, 19)
        cell.paste(buildings[row].crop((0, top, 24, 24)), (0, top))
        if row == 4:
            draw.rectangle((8, 17, 12, 19), INK)
        if row == 5:
            draw.rectangle((5, 17, 7, 19), (0, 0, 0, 0))
            draw.rectangle((14, 17, 18, 19), (0, 0, 0, 0))
        for x in (3, 6):
            post(draw, x, 10, 21)
        for y in (11, 14, 17):
            beam(draw, 3, y, 7)
        if step == 4:
            beam(draw, 3, 12, 20)
    return cell


def dust(step):
    cell = Image.new('RGBA', (24, 24))
    draw = ImageDraw.Draw(cell)
    for x, height, drift in [(5, 2, -1), (8, 1, -1), (13, 0, 1), (16, 2, 1), (18, 1, 1)]:
        x += step * drift
        y = 21 - height - (step * (height + 1) // 2)
        if step < 3:
            draw.line((x - 1, y, x + 1, y), STRAW)
            draw.point((x, y + 1), STONE)
        if step < 4 or height:
            draw.point((x, y - 1), LIGHT if step < 3 else STRAW)
    return cell


buildings = [Image.open(BUILDINGS / (name + '.png')).convert('RGBA') for name in NAMES]
atlas = Image.new('RGBA', (6 * 24, 11 * 24))
for row in range(10):
    for step in range(6):
        atlas.paste(stage(row, step), (step * 24, row * 24))
for step in range(6):
    atlas.paste(dust(step), (step * 24, 10 * 24))
atlas.save(BUILDINGS / 'construction.png')

# Retain the era outfit and foot pivot while replacing the axe with a mason's hammer.
poses = Image.new('RGBA', (64, 32))
for era, prefix in enumerate(('', 'era_')):
    for frame, (x, y) in enumerate([(3, 5), (13, 8), (12, 10), (11, 8)]):
        body = Image.open(ART / 'Characters/Resources/VillagerPng' / f'{prefix}wood_{frame}.png').convert('RGBA')
        draw = ImageDraw.Draw(body)
        draw.rectangle((x, y, x + 1, y + 2), SLATE)
        draw.line((x, y, x, y + 1), STONE)
        draw.point((x, y), LIGHT)
        poses.paste(body, (frame * 16, era * 16))
poses.save(ART / 'Resources/builder.png')
