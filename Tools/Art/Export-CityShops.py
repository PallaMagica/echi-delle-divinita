"""Draw the 24px city lots in the village's indexed palette."""
from pathlib import Path
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parents[2] / "Game/Assets/Art/Resources/Buildings"
palette = ["#"+c for c in "282536 5C5A66 704B39 A08A72 A2522C D78949 E2BE88 F0E6D0 526140 87914C B9BC66 52888A".split()]
def rect(x,y,r,b,c):
    pen.rectangle((x,y,r,b),palette[c])
def line(x,y,r,b,c):
    pen.line((x,y,r,b),palette[c])
def dot(x,y,c):
    pen.point((x,y),palette[c])
def tile(x,y,w,h,c,light):
    rect(x,y,x+w-1,y+h-1,0)
    rect(x+1,y+1,x+w-2,y+h-2,c)
    line(x+1,y+1,x+w-2,y+1,light)
    dot(x+1,y+2,light)
def tree(x,y,fruit):
    rect(x-1,y-2,x,y+3,2)
    for dx,dy in [(0,-4),(-2,-2),(2,-2),(0,-1)]:
        tile(x+dx-2,y+dy-2,5,5,8,9)
        dot(x+dx,y+dy-1,10)
        dot(x+dx+1,y+dy,fruit)
def roof(x,y,w,color):
    for i in range(6):
        l=x+3-i//2; r=x+w-4+i//2
        line(l-1,y+i,r+1,y+i,0)
        for k in range(l,r+1):
            dot(k,y+i,color+int((k+i//2)%3!=0 and i%2==0))
    line(x,y+6,x+w-1,y+6,0)
def jug(x,y,c):
    rect(x-1,y-3,x+1,y+1,0)
    tile(x-2,y-2,5,5,c,c+1)
    dot(x,y-3,6)
    dot(x+1,y+1,2)
def sheep(x,y):
    rect(x-2,y+1,x+1,y+2,0)
    tile(x-3,y-2,6,5,6,7)
    rect(x+1,y-1,x+3,y+1,0)
    dot(x+2,y,7)
    dot(x-2,y,7)
def barrel(x,y):
    tile(x,y,6,8,2,5)
    for k in [2,5]: line(x+1,y+k,x+4,y+k,3)
def fence(y):
    for x in [2,7,12,17,21]:
        line(x,y-3,x,y+1,2); dot(x,y-3,6)
    line(2,y-1,21,y-1,2); line(2,y-2,21,y-2,5)
def shop(kind):
    rect(2,18,21,20,1);rect(4,21,19,21,1)
    if kind=='well':
        for x in (4,17):tile(x,6,3,13,2,5)
        roof(1,2,22,4)
        line(6,10,17,10,2);line(10,9,10,15,6)
        tile(3,14,18,7,1,6)
        rect(5,15,18,16,0);line(6,16,16,16,11)
        for x in (7,12,17):line(x,18,x,19,0)
        tile(14,11,5,5,2,5)
        jug(20,18,4);return
    if kind=='fountain':
        tile(3,13,18,8,1,7);tile(1,15,22,5,1,6)
        rect(3,16,20,17,11)
        tile(9,3,6,13,1,7);tile(8,5,8,4,3,6)
        for x,d in ((10,-1),(13,1)):
            dot(x,9,0);line(x,10,x+d*3,11,11)
            line(x+d*3,12,x+d*3,16,11)
            line(x+d*2,16,x+d*4,16,7);dot(x+d*3,13,7)
        return
    if kind=='latrine':
        tile(2,8,20,13,3,6)
        roof(1,4,22,2)
        for x in (4,10,16):
            tile(x,11,5,10,2,5);dot(x+2,13,0);dot(x+1,16,6)
        for x in (2,20):line(x,12,x,19,8);dot(x+1,17,9)
        return
    if kind in ('olivegrove','vineyard','herbgarden','apiary','claypit','sheepfold'):
        rect(2,10,21,18,8 if kind!='claypit' else 4)
        for y in range(11,19,3):
            for x in range(3+y%2,21,4):dot(x,y,9 if kind!='claypit' else 5)
        if kind=='olivegrove':
            for x,y in [(8,8),(16,10),(6,15),(18,16)]:tree(x,y,0)
        elif kind=='vineyard':
            for y in [6,12,17]:
                for x in [4,11,18]:rect(x,y-3,x+1,y+2,2)
                for x in range(3,21):
                    line(x,y-3+x%2,x,y,8)
                    dot(x,y-3+x%2,10)
                    if x%3==0:rect(x,y,x+1,y+1,0);dot(x,y,11)
        elif kind=='herbgarden':
            for y in [6,11,16]:
                tile(2,y,20,5,2,5)
                for x in range(4,21,3):
                    line(x,y-1,x,y+2,8);dot(x-1,y,9);dot(x+1,y-1,10);dot(x,y-2,7 if x%2 else 5)
        elif kind=='claypit':
            for x,y in [(5,7),(9,4),(14,6),(4,11),(12,10),(17,13)]:
                tile(x,y,6,5,4,5)
            line(7,18,14,9,6);line(10,9,15,12,0)
        elif kind=='apiary':
            for x,y in [(4,5),(13,5),(8,12),(16,13)]:
                tile(x,y,7,7,5,6);line(x+1,y+3,x+5,y+3,4)
                dot(x+3,y+5,0);line(x+2,y-1,x+4,y-1,2)
            for x,y in [(6,3),(16,2),(4,15)]:dot(x,y,0);dot(x+1,y,6)
        else:
            tile(2,6,13,9,2,5);roof(1,2,15,4);rect(6,10,10,14,0)
            sheep(17,11);sheep(7,16);sheep(15,17)
        fence(21);return
    tile(3,7,18,14,6,7)
    tile(6,11,6,10,2,4)
    rect(7,13,10,19,0)
    tile(13,11,6,6,2,5)
    if kind in ('pottery','jeweller','soapworks'):
        tile(14,1,5,8,3,6);line(14,2,18,2,0)
    roof(1,3 if kind!='carpenter' else 4,22,4 if kind not in ('weaver','perfumer','dairy') else 2)
    if kind in ('weaver','tailor'):
        for x,c in [(4,11),(8,4),(12,9),(16,7)]:
            rect(x,10,x+3,17,0);rect(x+1,10,x+2,16,c);line(x+1,15,x+2,15,6)
        if kind=='tailor':line(5,11,18,11,2);rect(10,12,13,18,7);rect(9,12,14,13,7);line(10,16,13,16,4)
    elif kind=='infirmary':
        tile(11,2,9,9,7,6)
        rect(15,4,15,8,11);rect(13,6,17,6,11)
        for x in (4,11):line(x,11,x,19,3)
        tile(12,16,10,5,2,6);rect(13,16,20,17,7)
        dot(14,15,6);dot(15,15,6)
    elif kind=='apothecary':
        tile(10,12,12,9,2,5)
        for x,c in ((12,8),(16,4),(20,10)):jug(x,14,c)
        line(11,17,20,17,6)
        for x in (4,6,8):
            line(x,11,x,13,8);dot(x-1,12,9);dot(x+1,13,10)
        jug(5,18,3)
    elif kind=='carpenter':
        for y in [15,17,19]:line(9,y,22,y,2);line(10,y-1,22,y-1,5);dot(10,y-1,6)
        line(6,18,3,11,5);line(3,11,6,12,1)
    elif kind=='winery':barrel(11,13);barrel(17,12);tree(4,13,0)
    elif kind=='oilpress':
        tile(10,10,11,7,2,5);line(8,12,22,12,0);rect(14,7,15,16,3);jug(13,18,8);jug(19,18,5)
    elif kind=='dairy':
        jug(4,18,6);jug(9,17,6)
        for y in [18,15]:tile(13,y,8,4,5,6)
    elif kind=='soapworks':
        tile(9,14,13,7,1,3);line(10,15,20,15,11)
        for x in [11,14,17]:rect(x,13,x+1,14,7)
        jug(5,18,8)
    elif kind=='pottery':jug(6,17,4);jug(13,18,5);jug(19,16,4)
    elif kind=='perfumer':
        tile(4,16,17,5,2,5)
        for x,c in [(7,8),(12,5),(17,3)]:jug(x,14,c);dot(x,13,7)
    elif kind=='jeweller':
        tile(5,15,16,6,2,5);rect(6,15,19,17,0)
        for x in [7,11,15]:line(x,16,x+2,16,5);dot(x+1,15,7)
        line(16,10,16,13,5);rect(15,12,17,13,6)
if __name__ == '__main__':
    for name in 'sheepfold weaver tailor dairy olivegrove oilpress vineyard winery apiary claypit herbgarden carpenter pottery soapworks perfumer jeweller infirmary apothecary well fountain latrine'.split():
        image=Image.new('RGBA',(24,24))
        pen=ImageDraw.Draw(image)
        shop(name)
        image.save(root/(name+'.png'))
