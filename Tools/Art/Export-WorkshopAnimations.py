"""Rebuild workshop_animation.png with Python 3 and Pillow. No resampling."""
from math import cos, sin, radians
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2] / "Game/Assets/Art/Resources/Buildings"
PALETTE = ("#282536", "#5C5A66", "#704B39", "#A08A72", "#A2522C", "#D78949", "#E2BE88", "#F0E6D0")


def paint(image, x, y, *rows):
    # The extra eight rows above each building leave space for the smoke.
    for j, row in enumerate(rows):
        for i, pixel in enumerate(row):
            if pixel != " ":
                color = (0, 0, 0, 0) if pixel == "." else bytes.fromhex(PALETTE[int(pixel)][1:]) + b'\xff'
                image.putpixel((x + i, y + j + 8), tuple(color))


def mill(image, angle, flutter):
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
                edge = 2.6 if flutter and along > 7 and arm in (0, 3) else 1.65
                if along >= 3 and -.35 <= across < edge:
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


atlas = Image.new("RGBA", (12 * 24, 6 * 32))
for row, draw in enumerate((mill, bakery, coop)):
    base = Image.open(ROOT / (draw.__name__ + ".png")).convert("RGBA")
    for idle in (False, True):
        for frame in range(12):
            cell = Image.new("RGBA", (24, 32))
            cell.paste(base, (0, 8))
            draw(cell, frame, idle)
            atlas.paste(cell, (frame * 24, (row * 2 + idle) * 32))
atlas.save(ROOT / "workshop_animation.png")
