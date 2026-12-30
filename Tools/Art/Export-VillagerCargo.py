"""Rebuild the bottom-aligned 8 px cargo strip, in CargoKind order (Pillow)."""
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parents[2]
base = Image.open(root / 'ArtSources/Characters/Cargo/founding.png').convert('RGBA')
palette = dict(zip('dswhirgtylvbapc', (
    '282536', '5C5A66', '704B39', 'A08A72', 'F0E6D0', 'A2522C', 'D78949',
    'E2BE88', 'F2C65D', 'A7B96A', '3C654C', '28586D', '52888A', '826AA1', 'C75F68')))

# The first 24 tiles follow Good, including the two by-products wax and ash.
tiles = {
    'Wool':      '..ii./.iitii/iitiit/tiiith/.thth',
    'Milk':      '.wwww./.iiii./.tittw/iitiitw/itiiitw/tiiitw/.wwww',
    'Cloth':     '.aaaaa/aiiiib/abbbab/.aaaab/iiiiib/abbbbb',
    'Tunic':     '.a..a./aaiiaa/baaaab/.aiia./.aaaa./.baab.',
    'Cheese':    '...yy./..yiyg/.yyggg/yyyyyg/yggygw/ggggww',
    'Olives':    '..lv../.vlvlv/lvlvlv/tttttt/.wtww',
    'Oil':       '..ww../..tt../.vttv./vtlltv/.vllv./.vttv./..ww..',
    'Grapes':    '...vl./..vv../.ppppp/pspsps/.ppps./..ps../..p...',
    'Wine':      '..ww../..cc../.pcpc./pcpcpp/.pcpp./.ppps./..ss..',
    'Honey':     '.wwww./.yyyy./gyyggw/gyiygw/.gyyg./.wwww.',
    'Wax':       '.yy.y./yiyyiy/gyygyg/gggggg',
    'Clay':      '...gg./..ggrr/.rrwrr/gggrrr/grrrww',
    'Herbs':     '.l..v./vl.lv./.vlvvv/..vv../.wttw./..vv..',
    'Ash':       '..hh../.hshs./hshshs/wwwwww/.dwwd.',
    'Table':     '.tttttt/tgggggg/wwwwwww/.w.w.w./.w...w.',
    'Rug':       '.rrrr./rititr/rrrwrw/tiiiit/rrrrrw/.t.t.t',
    'Vase':      '.www./..g../.tgg./tggrr/gggrr/.grr./.www.',
    'Soap':      '..iiii./.iiiiia/iaaaaaa/iaaaaab/.bbbbb.',
    'Perfume':   '..yy./..ww./..ii./.ippw/ippip/.pppw/.www.',
    'Balm':      '.tttt./wwwwww/avvvva/vaaaav/.wwww.',
    'Bracelet':  '.yyyy./iy..yg/yg..yg/.yyyy./..gg..',
    'FineVase':  '.bbbb./..ii../.iaab./aiiiab/abibib/.iaab./.bbbb.',
    'Ornament':  'y....y/.y..y./..yy../.yccy./.yicy./..yy..',
    'Robe':      '.p..p./ppyypp/spypps/.pyyp./.pppp./ppyypp/spspss',
    'CopperOre': '...gg./..gtgr/.ggrrr/ggwrgr/grrrww/.wwww.',
    'IronOre':   '..hh../.hiss./.hssdh/hsdshs/ssdssd/.dddd.',
    'Remedy':    '..ww../..aa../.vvvv./vviivv/viiiiv/vviivv/.vvvv.',
    'CopperIngot': '..ttttt/.gggggr/tgggggr/rrrrrrw',
    'IronIngot':   '..iiiii/.hhhhhs/ihhhhhs/ssssssd',
}

assert base.size == (64, 8)
sheet = Image.new('RGBA', (base.width + 8 * len(tiles), 8))
sheet.paste(base)
for column, (name, pattern) in enumerate(tiles.items(), base.width // 8):
    rows = pattern.split('/')
    width = max(map(len, rows))
    assert width <= 8 and len(rows) <= 8 and len(set(pattern) - set('./')) <= 4, name
    for y, row in enumerate(rows, 8 - len(rows)):
        for x, key in enumerate(row, column * 8 + (8 - width) // 2):
            if key != '.':
                sheet.putpixel((x, y), (*bytes.fromhex(palette[key]), 255))
sheet.save(root / 'Game/Assets/Art/Resources/villager_cargo.png')
