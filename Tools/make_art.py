"""Procedural original environment art; all character art remains the PRTS models."""
from PIL import Image, ImageDraw, ImageFilter
from pathlib import Path
import math, random
random.seed(7)
root=Path(__file__).resolve().parents[1]/'Assets/Resources/Art';root.mkdir(parents=True,exist_ok=True)
w,h=2048,1024
im=Image.new('RGB',(w,h));p=im.load()
for y in range(h):
    t=y/h
    for x in range(w):
        v=random.randrange(0,3);p[x,y]=(int(12+3*t)+v,int(24+6*t)+v,int(33+8*t)+v)
d=ImageDraw.Draw(im)
# Ancient pointed windows, ribs, traceries and a distant misted nave.
for cx in range(-80,w+300,410):
    outer=[(cx-144,830),(cx-144,340),(cx-115,240),(cx-65,160),(cx,88),(cx+65,160),(cx+115,240),(cx+144,340),(cx+144,830)]
    d.polygon(outer,fill=(25,43,52));d.line(outer+[outer[0]],fill=(43,65,72),width=9)
    inner=[(cx-120,825),(cx-120,340),(cx-95,255),(cx-50,185),(cx,129),(cx+50,185),(cx+95,255),(cx+120,340),(cx+120,825)]
    d.polygon(inner,fill=(20,51,60));d.line(inner+[inner[0]],fill=(16,33,43),width=7)
    for dx in [-80,-40,0,40,80]:
        d.line((cx+dx,325+abs(dx)*.3,cx+dx,825),fill=(37,67,72),width=5)
    for y in [400,590,780]:d.line((cx-119,y,cx+119,y),fill=(34,60,66),width=5)
    d.ellipse((cx-45,235,cx+45,325),outline=(47,84,86),width=6)
    d.line((cx-44,280,cx+44,280),fill=(47,84,86),width=4)
    d.line((cx,235,cx,325),fill=(47,84,86),width=4)
    d.rectangle((cx-196,0,cx-165,1024),fill=(12,26,35))
    d.line((cx-163,0,cx-163,1024),fill=(29,47,55),width=5)
    # chains and broken hanging metalwork
    chainx=cx+165
    for yy in range(0,300,13):d.ellipse((chainx-3,yy,chainx+3,yy+12),outline=(53,65,65),width=2)
    d.polygon([(chainx-18,302),(chainx+18,302),(chainx+10,340),(chainx-10,340)],fill=(43,51,51))
for y in range(850,1024,45):
    d.line((0,y,w,y),fill=(24,39,45),width=3)
    for x in range((y//45)%2*70,w,140):d.line((x,y,x,y+45),fill=(24,39,45),width=2)
fog=Image.new('RGBA',(w,h));fd=ImageDraw.Draw(fog)
for i in range(14):
    x=random.randrange(w);y=random.randrange(650,1000)
    fd.ellipse((x-350,y-60,x+350,y+60),fill=(57,110,113,15))
im=Image.alpha_composite(im.convert('RGBA'),fog.filter(ImageFilter.GaussianBlur(38)))
im.save(root/'cathedral.png')
for name in ['glow','ring']:
    out=Image.new('RGBA',(128,128));px=out.load()
    for y in range(128):
        for x in range(128):
            r=math.hypot(x-63.5,y-63.5)/63.5
            a=max(0,1-r)**2 if name=='glow' else max(0,1-abs(r-.75)/.045)
            px[x,y]=(255,255,255,int(a*255))
    out.save(root/(name+'.png'))
print('Environment art generated.')
