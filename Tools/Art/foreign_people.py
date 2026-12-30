"""16 px district residents and caravan guides. Run with Pillow to rebuild the atlas."""
from pathlib import Path
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parents[2]
human = Image.open(root / 'ArtSources/Caravans/traders.png').convert('RGBA').crop((0, 0, 16, 16))
palette = dict(d='#483442', b='#844435', r='#BE6540', c='#E69650', s='#F4C98B',
               g='#416452', l='#92B354', y='#F8D56A', w='#FFF0CE', a='#566078')


def stamp(im, x, y, rows):
    for j, row in enumerate(rows):
        for i, key in enumerate(row):
            if key != '.':
                ImageDraw.Draw(im).point((x+i, y+j), palette[key])


def resident(city, phase, moving):
    im = Image.new('RGBA', (16, 16))
    pen = ImageDraw.Draw(im)
    t = phase % 4
    bob = t % 2 if moving else int(t == 2)
    stride = (1, 0, -1, 0)[t] if moving else 0
    if city == 0:
        im.alpha_composite(human.crop((0, 0, 16, 14)), (0, bob))
        for x, dx in ((7, -stride), (8, stride)):
            pen.point((x+dx, 14), '#E2BE88')
    elif city == 1:
        # Broad copper pauldrons, a single upright crest and a basalt apron.
        for x, dx in ((6, -stride), (9, stride)):
            pen.line((x, 12, x+dx, 14), palette['b'], width=2)
            pen.line((x+dx, 14, x+dx+1, 14), palette['d'])
        stamp(im, 3, 1+bob, [
            '.....c.....',
            '....cy.....',
            '...rccrr...',
            '..rrbbbbr..',
            '..bcssscb..',
            '...ccssc...',
            '.ccrbbbrcc.',
            'crrraaybrrr',
            'rb.daad..br',
            'sc.dbbbd.cs',
            'cc.aaaad.cc',
            '...ddddd...'])
    else:
        # Offset hoof contacts keep the two pairs of legs distinct in motion.
        for hip, delay in ((4, 0), (6, 2), (10, 3), (12, 1)):
            step = (t + delay) % 4
            x = hip + ((-1, 0, 1, 0)[step] if moving else 0)
            y = 14 - int(moving and step == 3)
            pen.line((hip, 11, x, y), palette['r' if delay < 2 else 'b'])
            pen.point((x, y), palette['d'])
        stamp(im, 0, 8-int(t == 1), ['..dd', '.ddd', '.dd.', 'dd..', 'd...'])
        stamp(im, 3, 8, ['.ccrrrgggr', 'ccrrrgllyrr', 'rrrrrggggrr', 'brrrbbbbbrb', '.bb.....bb.'])
        stamp(im, 7, 1+bob, [
            '.l..l..', '..ggll.', '.ddddd.', '.dbssc.', 'ddcssc.',
            'dgllg..', '.ggygs.', '.gllg..'])
    assert im.getbbox()[3] == 15
    return im


if __name__ == '__main__':
    atlas = Image.new('RGBA', (128, 48))
    for city in range(3):
        for i in range(8):
            atlas.paste(resident(city, i, i >= 4), (16*i, 16*city))
    atlas.save(root / 'Game/Assets/Art/Resources/foreign_people.png')
