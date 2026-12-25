"""Social poses. Preserve the walking stride, clothing, hat and foot pivot."""
from pathlib import Path
from PIL import Image, ImageDraw

art = Path(__file__).resolve().parents[2] / "Game/Assets/Art"
source = art / "Characters/Resources/VillagerPng"
sheet = Image.new("RGBA", (16 * 7, 16 * 15))
skin, shade = "#e2be88", "#a08a72"


def pose(base, walk, column):
    frame = base.copy()
    draw = ImageDraw.Draw(frame)
    shoulder = 9 if walk else 10
    if column < 4:
        # Replace the swinging arm with an extended, raised or waving arm.
        draw.rectangle((9, shoulder, 11, 12), fill=(0, 0, 0, 0))
        x, dy = [(11, 0), (12, -2), (11, -3), (12, -3)][column]
        draw.line([(9, shoulder), (10, shoulder), (x, shoulder + dy)], fill=shade)
        draw.point((x, shoulder + dy), fill=skin)
        if column == 3:
            draw.rectangle((5, shoulder, 6, 12), fill=(0, 0, 0, 0))
            draw.line([(6, shoulder), (5, shoulder), (3, shoulder - 3)], fill=shade)
            draw.point((3, shoulder - 3), fill=skin)
    else:
        # Nod, turn away, or slump forward. Leave the feet planted.
        dx, dy = [(0, 1), (-1, 0), (1, 1)][column - 4]
        head = base.crop((0, 0, 16, shoulder))
        draw.rectangle((0, 0, 15, shoulder - 1), fill=(0, 0, 0, 0))
        frame.paste(head, (dx, dy), head)
        if column == 6:
            draw.point((9, shoulder + 1), fill=shade)
            draw.point((9, shoulder + 2), fill=skin)
    return frame


for outfit, prefix in enumerate(("", "era_", "farmer_")):
    for stride, name in enumerate(("idle_0", "walk_0", "walk_1", "walk_2", "walk_3")):
        base = Image.open(source / f"{prefix}{name}.png").convert("RGBA")
        for column in range(7):
            sheet.paste(pose(base, stride, column), (16 * column, 16 * (5 * outfit + stride)))
sheet.save(art / "Resources/villager_reactions.png")
