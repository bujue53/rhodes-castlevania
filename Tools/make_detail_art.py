"""Higher density native masonry textures. Source-generated assets, no screenshot assets."""
from PIL import Image, ImageDraw
from pathlib import Path
import random, math
out=Path(__file__).resolve().parents[1]/'Assets/Resources/Art/V4'
out.mkdir(parents=True,exist_ok=True)
palettes=[((9,18,28),(31,53,65),(66,93,100)),((10,18,32),(32,51,72),(70,98,119)),((17,16,30),(48,42,59),(103,82,89))]
for style,(dark,mid,hi) in enumerate(palettes):
    r=random.Random(440+style)
    def shade(c,n):return tuple(max(0,min(255,v+n)) for v in c)
    im=Image.new('RGB',(256,256),dark);d=ImageDraw.Draw(im)
    for row in range(16):
        y=row*16
        for x in range(-32 if row%2 else 0,256,48):
            n=r.randrange(-7,8);c=shade(mid,n);right=x+46
            d.polygon([(x+2,y+2),(right-3,y+1),(right,y+4),(right-1,y+13),(x+4,y+14),(x+1,y+11)],fill=c)
            d.line((x+4,y+2,right-5,y+2,right-2,y+4),fill=shade(hi,n-12))
            d.line((x+3,y+4,x+3,y+10),fill=shade(mid,12+n))
            d.line((x+5,y+13,right-2,y+13),fill=shade(dark,3))
            for k in range(55):
                px=r.randrange(x+4,right-1);py=r.randrange(y+4,y+13)
                d.point((px,py),fill=shade(c,r.randrange(-12,14)))
            if r.random()<.55:
                k=r.randrange(x+9,right-8);d.line((k,y+3,k+2,y+6,k-2,y+10,k+1,y+13),fill=shade(dark,4))
                d.point((k+2,y+7),fill=shade(hi,-18))
            if style==0 and r.random()<.3:
                for k in range(5):
                    px=r.randrange(x+2,right);d.rectangle((px,y+1,px+2,y+2),fill=(38+r.randrange(15),65+r.randrange(12),49))
    im.save(out/f'stone_{style}.png')
    cap=Image.new('RGBA',(256,32));cd=ImageDraw.Draw(cap)
    for x in range(0,256,32):
        top=r.randrange(2,5);bottom=r.randrange(23,31)
        cd.polygon([(x+1,top+1),(x+28,top),(x+31,top+4),(x+28,bottom-3),(x+22,bottom),(x+2,bottom-3)],fill=(*shade(mid,10),255))
        cd.line((x+3,top+1,x+27,top+1,x+30,top+4),fill=(*shade(hi,8),255),width=2)
        cd.line((x+3,top+5,x+26,top+5),fill=(*shade(mid,19),255))
        cd.line((x+3,bottom-4,x+22,bottom-2),fill=(*shade(dark,3),255),width=2)
        for _ in range(40):
            px=r.randrange(x+3,x+28);py=r.randrange(top+6,bottom-3);cd.point((px,py),fill=(*shade(mid,r.randrange(-10,20)),255))
        cd.line((x+15,top+2,x+13,top+8,x+17,top+12),fill=(*dark,255))
        if style==0:
            for k in range(5):
                px=r.randrange(x+2,x+28);cd.rectangle((px,top,px+3,top+1),fill=(72,103,66,255))
    cap.save(out/f'cap_{style}.png')
    wood=Image.new('RGBA',(256,32));wd=ImageDraw.Draw(wood)
    for x in range(0,256,32):
        wd.polygon([(x,1),(x+30,2),(x+31,23),(x+2,25)],fill=(65+style*4,53,49,255))
        for _ in range(15):
            y=r.randrange(4,23);wd.line((x+3,y,x+r.randrange(9,29),y),fill=(r.randrange(68,95),65,53,255))
        wd.line((x+1,2,x+29,2),fill=(139,118,83,255),width=2)
        for xx in [x+3,x+27]:wd.rectangle((xx,3,xx+2,26),fill=(34,43,51,255));wd.point((xx+1,7),fill=(148,142,112,255))
    wd.rectangle((0,27,255,31),fill=(12,23,32,255));wood.save(out/f'walkway_{style}.png')
shadeim=Image.new('RGBA',(8,128))
for y in range(128):
    for x in range(8):shadeim.putpixel((x,y),(3,7,16,int(170*(y/127)**.6)))
shadeim.save(out/'depth-shade.png')
print('Created dense masonry, chipped caps, wood-and-iron walkways and depth shading.')
