"""Offline raster QA for the exact Spine pose vertices emitted by OfflineTests.
This is a model inspection sheet, not a Unity gameplay screenshot.
"""
import json, math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont
ROOT=Path(__file__).resolve().parents[1]
def render(path,width=320,height=360):
    meshes=json.loads(path.read_text('utf-8'))
    allv=np.concatenate([np.array(m['vertices']).reshape(-1,2) for m in meshes])
    lo=allv.min(axis=0);hi=allv.max(axis=0)
    scale=min((width-30)/(hi[0]-lo[0]),(height-20)/(hi[1]-lo[1]))
    frame=np.zeros((height,width,4),dtype=np.float32)
    textures={}
    for m in meshes:
        key=m['texture']
        if key not in textures:
            textures[key]=np.array(Image.open(ROOT/key).convert('RGBA')).astype(np.float32)/255
        tex=textures[key];th,tw=tex.shape[:2]
        vertices=np.array(m['vertices']).reshape(-1,2)
        points=np.stack([(vertices[:,0]-(lo[0]+hi[0])/2)*scale+width/2,(hi[1]-vertices[:,1])*scale+10],axis=1)
        uvs=np.array(m['uv']).reshape(-1,2)
        for tri in np.array(m['triangles']).reshape(-1,3):
            a,b,c=points[tri]
            xmin=max(0,int(np.floor(min(a[0],b[0],c[0]))));xmax=min(width-1,int(np.ceil(max(a[0],b[0],c[0]))))
            ymin=max(0,int(np.floor(min(a[1],b[1],c[1]))));ymax=min(height-1,int(np.ceil(max(a[1],b[1],c[1]))))
            if xmax<xmin or ymax<ymin:continue
            denominator=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
            if abs(denominator)<1e-6:continue
            yy,xx=np.mgrid[ymin:ymax+1,xmin:xmax+1];xx=xx+.5;yy=yy+.5
            aa=((b[1]-c[1])*(xx-c[0])+(c[0]-b[0])*(yy-c[1]))/denominator
            bb=((c[1]-a[1])*(xx-c[0])+(a[0]-c[0])*(yy-c[1]))/denominator
            cc=1-aa-bb;mask=(aa>=0)&(bb>=0)&(cc>=0)
            uv=aa[...,None]*uvs[tri[0]]+bb[...,None]*uvs[tri[1]]+cc[...,None]*uvs[tri[2]]
            tx=np.clip((uv[...,0]*tw).astype(int),0,tw-1);ty=np.clip((uv[...,1]*th).astype(int),0,th-1)
            sample=tex[ty,tx].copy();tint=np.array(m['color']);sample[:,:,:3]*=tint[:3]*tint[3];sample[:,:,3]*=tint[3]
            sample*=mask[...,None]
            target=frame[ymin:ymax+1,xmin:xmax+1]
            target[:]=sample+target*(1-sample[:,:,3:4])
    # Convert the premultiplied composed image for PNG and Pillow compositing.
    frame[:,:,:3]/=np.maximum(frame[:,:,3:4],1e-5)
    return Image.fromarray(np.uint8(np.clip(frame,0,1)*255))
def main():
    fontpath='C:/Windows/Fonts/msyh.ttc'
    title=ImageFont.truetype(fontpath,38);namefont=ImageFont.truetype(fontpath,25);small=ImageFont.truetype(fontpath,17)
    catalog=json.loads((ROOT/'Assets/Resources/Data/catalog.json').read_text('utf-8'))
    for group,file in [('operators','models-operators.png'),('enemies','models-enemies.png')]:
        items=catalog[group];cols=4;rows=math.ceil(len(items)/cols)
        sheet=Image.new('RGB',(1600,140+rows*430),(9,22,30));d=ImageDraw.Draw(sheet)
        d.text((50,35),'PRTS 原始模型 · '+('干员' if group=='operators' else '敌人'),font=title,fill=(218,235,231))
        d.text((50,93),'离线骨骼解析与贴图检查 / 非 Unity 运行截图',font=small,fill=(118,161,165))
        for i,item in enumerate(items):
            x=30+(i%cols)*395;y=140+(i//cols)*430
            d.rectangle((x,y,x+365,y+405),fill=(15,36,44));d.line((x,y,x+365,y),fill=(94,216,185),width=2)
            image=render(ROOT/'QA'/(item['id']+'-pose.json'))
            sheet.paste(image,(x+22,y+5),image)
            d.text((x+20,y+350),item['name'],font=namefont,fill=(225,236,230))
            d.text((x+20,y+387),f"ATK {item['attack']}  DEF {item['defense']}  RES {item['resistance']:g}",font=small,fill=(139,174,174))
        sheet.save(ROOT/'QA'/file)
    print('Saved two model inspection sheets.')
if __name__=='__main__':main()
