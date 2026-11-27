"""Original masonry and three room panoramas for the redesigned level."""
from PIL import Image, ImageDraw, ImageFilter
from pathlib import Path
import math,random
random.seed(25)
out=Path(__file__).resolve().parents[1]/'Assets/Resources/Art'
palettes=[((27,40,39),(48,64,54),(83,101,76)),((24,39,47),(45,65,71),(87,106,100)),((32,29,40),(62,55,66),(111,91,84))]
for style,(dark,mid,edge) in enumerate(palettes):
    im=Image.new('RGB',(128,128),dark);d=ImageDraw.Draw(im)
    for row in range(4):
        y=row*32
        for x in range(-32 if row%2 else 0,128,64):
            delta=random.randint(-6,6);fill=tuple(max(0,c+delta) for c in mid)
            d.rectangle((x+2,y+2,x+61,y+29),fill=fill)
            d.line((x+3,y+3,x+59,y+3),fill=edge,width=1)
            d.line((x+3,y+4,x+3,y+28),fill=tuple(int(c*.85) for c in edge),width=1)
            for _ in range(50):
                xx=random.randrange(max(0,x+3),min(128,x+61));yy=random.randrange(y+5,y+29)
                d.point((xx,yy),fill=tuple(max(0,c+random.randint(-10,8)) for c in fill))
            if random.random()<.35:d.line((x+22,y+4,x+25,y+12,x+20,y+19),fill=dark,width=1)
    if style==0:
        for _ in range(120):
            x=random.randrange(128);y=random.randrange(128)
            if y%32<8:d.rectangle((x,y,x+random.randrange(2,8),y+2),fill=random.choice([(34,62,37),(49,76,42),(62,82,43)]))
    im.save(out/f'stone_{style}.png')
    tile=Image.new('RGB',(128,32),dark);td=ImageDraw.Draw(tile)
    for x in range(0,128,16):
        td.rectangle((x+1,0,x+14,25),fill=mid);td.line((x+2,2,x+12,2),fill=edge)
        td.ellipse((x+5,12,x+7,14),fill=edge)
    td.rectangle((0,26,127,31),fill=tuple(int(c*.65) for c in mid));tile.save(out/f'walkway_{style}.png')

W,H=1536,1024
def background(style):
    im=Image.new('RGB',(W,H));px=im.load();base=[(14,26,29),(11,26,37),(23,20,36)][style]
    for y in range(H):
        for x in range(W):
            shade=int(8*math.exp(-((y-430)/370)**2));noise=random.randrange(3)
            px[x,y]=tuple(c+shade+noise for c in base)
    return im
def arch(d,cx,y,w,h,fill,edge,thick=8):
    points=[(cx-w/2,y+h),(cx-w/2,y+h*.35),(cx-w*.42,y+h*.22),(cx-w*.24,y+h*.09),(cx,y),(cx+w*.24,y+h*.09),(cx+w*.42,y+h*.22),(cx+w/2,y+h*.35),(cx+w/2,y+h)]
    d.polygon(points,fill=fill);d.line(points,fill=edge,width=thick)
def bricks(d,color,fromy=0,toy=H,size=110):
    for y in range(fromy,toy,45):
        d.line((0,y,W,y),fill=color,width=2)
        for x in range((y//45)%2*size//2,W,size):d.line((x,y,x,y+45),fill=color,width=2)
def chain(d,x,end):
    for y in range(0,end,14):d.ellipse((x-3,y,x+3,y+12),outline=(57,65,64),width=2)
for style in range(3):
    im=background(style);d=ImageDraw.Draw(im);bricks(d,[(21,36,36),(18,38,47),(35,31,45)][style])
    if style==0:
        for cx in [130,555,1010,1420]:
            arch(d,cx,160,260,710,(9,21,25),(48,65,60),13)
            arch(d,cx,180,220,690,(15,33,35),(27,47,44),5)
            for x in range(cx-90,cx+100,28):d.line((x,350,x,855),fill=(39,58,53),width=6)
            for y in [500,710]:d.line((cx-110,y,cx+110,y),fill=(42,58,54),width=8)
            d.rectangle((cx-164,100,cx-147,1024),fill=(13,25,28));d.line((cx-144,100,cx-144,1024),fill=(39,52,46),width=6)
        # Broken plaster and vegetation follow architectural corners.
        for x in [20,360,820,1240]:
            for k in range(90):
                y=k*7;xx=x+int(math.sin(k*.5)*14)
                d.line((xx,y,xx+7,y+12),fill=(27,57,37),width=3)
                if k%3==0:d.ellipse((xx-6,y,xx+4,y+5),fill=(41,67,39))
        for x,end in [(300,420),(960,260)]:chain(d,x,end)
    elif style==1:
        for cx in [190,740,1300]:
            arch(d,cx,75,370,830,(9,27,36),(39,67,72),13)
            for off in [-150,150]:
                d.rectangle((cx+off-18,100,cx+off+18,930),fill=(18,37,47));d.line((cx+off+20,100,cx+off+20,930),fill=(53,76,78),width=5)
        for y in [240,565]:
            d.rectangle((0,y,W,y+29),fill=(42,51,49));d.line((0,y,W,y),fill=(80,85,67),width=4)
            for x in range(40,W,130):d.rectangle((x,y-4,x+16,y+35),fill=(52,64,61))
        for x in [360,1030]:
            d.rectangle((x,100,x+35,800),fill=(38,56,57));d.line((x+3,100,x+3,800),fill=(71,88,79),width=4)
        for y in range(805,H,13):d.line((0,y,W,y),fill=(17+(y%6),51+(y%9),60+(y%7)),width=3)
        d.rectangle((1220,430,1490,570),fill=(15,31,41));
        for x in range(1235,1490,30):d.line((x,435,x,570),fill=(47,62,66),width=7)
    else:
        # Clock-window is a single large landmark, with no repeated wallpaper motif.
        cx,cy=920,345
        for r,c in [(288,(42,34,51)),(272,(71,58,72)),(257,(25,25,42)),(235,(86,65,68)),(223,(45,40,61))]:d.ellipse((cx-r,cy-r,cx+r,cy+r),fill=c)
        for i in range(16):
            a=i*math.tau/16;end=(cx+math.cos(a)*220,cy+math.sin(a)*220)
            d.line((cx,cy,*end),fill=(103,78,76),width=7)
        for r in [86,169]:d.ellipse((cx-r,cy-r,cx+r,cy+r),outline=(100,77,78),width=6)
        for x in [40,460,1390]:
            arch(d,x,85,230,880,(18,19,33),(57,46,62),14)
            d.rectangle((x-130,20,x-108,H),fill=(24,23,38));d.line((x-104,20,x-104,H),fill=(66,52,62),width=7)
        chain(d,730,350);chain(d,1210,220)
        for x in range(0,W,185):d.polygon([(x,H),(x+75,840),(x+135,930),(x+180,H)],fill=(20,20,31))
    # Atmospheric light remains behind collision surfaces and character silhouettes.
    haze=Image.new('RGBA',(W,H));hd=ImageDraw.Draw(haze)
    for _ in range(10):
        x=random.randrange(W);y=random.randrange(200,H)
        hd.ellipse((x-250,y-75,x+250,y+75),fill=[(86,115,76,12),(43,125,146,15),(154,102,99,12)][style])
    im=Image.alpha_composite(im.convert('RGBA'),haze.filter(ImageFilter.GaussianBlur(50)))
    im.save(out/f'biome_{style}.png')
banner=Image.new('RGBA',(128,256));d=ImageDraw.Draw(banner)
d.polygon([(4,0),(124,0),(124,192),(106,218),(104,194),(83,245),(64,229),(49,251),(31,215),(18,231),(4,195)],fill=(190,177,164,255))
for x in [15,25,102,112]:d.line((x,0,x,200),fill=(229,205,170,255),width=2)
d.polygon([(64,49),(81,87),(65,119),(46,87)],outline=(235,207,152,255),width=4)
banner.save(out/'banner.png')
bell=Image.new('RGBA',(160,180));d=ImageDraw.Draw(bell)
d.polygon([(63,18),(97,18),(104,47),(111,64),(120,129),(144,148),(143,159),(17,159),(16,148),(40,129),(49,64),(56,47)],fill=(93,84,75,255))
d.line((55,64,47,130,32,146,131,146),fill=(157,132,93,255),width=5);d.ellipse((70,151,90,176),fill=(75,68,65,255));d.line((82,32,72,83,85,94,77,139),fill=(31,30,36,255),width=3)
bell.save(out/'bell.png')
print('Generated 3 original biome panoramas, 6 material tiles, banners and bell.')
