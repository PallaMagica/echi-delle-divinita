"""Draw the three settlements on a common 32 px grid. Requires Pillow."""
from pathlib import Path
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parents[2]
atlas = Image.new('RGBA', (160, 96))
colors = dict(d='#493744', b='#865040', w='#FFF0CC', s='#D7B282', t='#B78057',
              c='#BA5337', r='#E97A42', y='#FFCE63', a='#30576A', l='#57A9AB',
              g='#395E49', h='#719446', f='#AFBE58', i='#565267', k='#89818A',
              m='#BBB0A3', v='#E2D6B6')


def box(x, y, u, v, color):
    pen.rectangle((x, y, u, v), colors[color])


def beam(x, y, u, v, color):
    pen.line((x, y, u, v), colors[color])


def roof(x, y, width, shade, light):
    for j in range(8):
        dx = (7-j)//2
        box(x+dx, y+j, x+width-dx, y+j, shade if j == 7 else light)
        if j in (2, 5):
            beam(x+dx, y+j, x+width-dx, y+j, shade)
    for i in range(x+4, x+width-2, 4):
        beam(i, y+1, i-2, y+6, light)
    beam(x+3, y, x+width-3, y, 'y')


for city in range(3):
    for kind in range(5):  # home, exchange, primary, secondary, bakery
        im = Image.new('RGBA', (32, 32))
        pen = ImageDraw.Draw(im)
        box(4, 25, 28, 27, 'd')
        box(6, 28, 25, 28, 'b')
        if city == 0:
            # Lime plaster, overlapping terracotta roofs and sea-blue shutters.
            box(5, 12, 26, 25, 's')
            box(5, 12, 22, 24, 'w')
            box(13, 19, 17, 25, 'a')
            box(14, 18, 16, 19, 'a')
            for x in (7, 19):
                box(x, 18, x+2, 20, 'a')
                beam(x, 18, x, 20, 'l')
                beam(x-1, 21, x+3, 21, 't')
            roof(3, 8, 24, 'c', 'r')
            if kind in (1, 3):
                box(6, 5, 13, 12, 'w')
                box(8, 7, 10, 10, 'a')
                box(5, 4, 14, 5, 'c')
                beam(6, 4, 13, 4, 'r')
        elif city == 1:
            # Stepped basalt courses with a massive trilithon at the entrance.
            for j in range(5):
                x = 3 + j
                y = 22 - j*4
                box(x, y, 31-x, y+3, 'd')
                box(x, y, 30-x, y+2, 'k')
                beam(x, y, 29-x, y, 'm')
                for i in range(x+3+j%2*4, 30-x, 7):
                    beam(i, y, i, y+2, 'i')
            box(10, 14, 21, 25, 'i')
            box(13, 16, 18, 25, 'd')
            box(9, 13, 22, 15, 'b')
            box(9, 13, 21, 14, 'r')
            box(14, 12, 17, 15, 'y')
            for x in (6, 23):
                box(x, 18, x+2, 21, 'd')
                box(x+1, 19, x+1, 20, 'r')
            if kind in (1, 3):
                for x in (7, 21):
                    box(x, 3, x+3, 9, 'i')
                    box(x-1, 3, x+4, 4, 'r')
                    beam(x, 2, x+3, 2, 'y')
        else:
            # Open timber hall, split ridge and an olive bough.
            for x in (5, 10, 21, 26):
                box(x, 13, x+1, 25, 'b')
                beam(x, 15, x, 24, 't')
            box(7, 15, 24, 21, 'g')
            box(7, 21, 24, 22, 't')
            for x in (4, 21):
                box(x, 20, x+6, 21, 's')
                box(x, 24, x+6, 24, 't')
            for j in range(11):
                x = 14-j-2*(j//6)
                box(x, 5+j, 31-x, 5+j, 'g' if j in (5, 10) else 'h')
                beam(x, 5+j, min(x+4, 16), 5+j, 'f')
            beam(12, 3, 19, 9, 's')
            beam(19, 3, 12, 9, 's')
            box(14, 11, 17, 14, 'y')
            for x, y in ((4, 16), (2, 18), (6, 19), (25, 13), (27, 16)):
                box(x, y, x+2, y+2, 'h')
                beam(x, y, x+1, y, 'f')
        if kind == 1:
            for i in range(7):
                x = 5+3*i
                box(x, 17, x+2, 20+i%2, ('l', 'r', 'f')[city] if i%2 else 'w')
            box(5, 24, 25, 26, 'b')
            box(5, 23, 25, 23, 's')
            for x in (6, 12, 20):
                box(x, 22, x+2, 23, 'y')
        elif kind in (2, 3):
            # Hanging cloth, stacks of ore or terracotta oil jars.
            for x in (3, 8) if kind == 2 else (21, 26):
                if city == 0:
                    box(x, 18, x+3, 26, 'a')
                    box(x, 18, x+2, 24, 'l')
                    beam(x, 23, x+2, 23, 'w')
                elif city == 1:
                    box(x, 23, x+4, 26, 'i')
                    box(x+1, 21, x+3, 24, 'm' if kind == 2 else 'r')
                    beam(x+1, 21, x+2, 21, 'v' if kind == 2 else 'y')
                else:
                    box(x+1, 20, x+2, 26, 'b')
                    box(x, 22, x+3, 24, 'c')
                    beam(x, 20, x+3, 20, 'r')
                    beam(x+1, 22, x+1, 24, 'y')
        elif kind == 4:
            box(21, 5, 24, 13, 'b')
            box(20, 5, 25, 6, 't')
            box(10, 21, 21, 26, 't')
            box(12, 19, 19, 25, 'd')
            box(13, 23, 18, 25, 'r')
            box(15, 22, 16, 25, 'y')
        atlas.paste(im, (32*kind, 32*city))

atlas.save(root / 'Game/Assets/Art/Resources/foreign_architecture.png')
