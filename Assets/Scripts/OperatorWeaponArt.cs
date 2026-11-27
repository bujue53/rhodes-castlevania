using System.Collections.Generic;
using UnityEngine;
namespace Rhodes {
    public static class OperatorWeaponArt {
        static readonly Dictionary<int,Sprite> cache=new Dictionary<int,Sprite>();
        public static Sprite Load(int style) {
            int variant=style/10==5?0:style%10==3?3:style%10==1?1:2;
            if(cache.TryGetValue(variant,out var sprite))return sprite;
            var t=new Texture2D(128,48,TextureFormat.RGBA32,false);t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<48;y++)for(int x=0;x<128;x++) {
                Color c=Color.clear;
                if(x>12&&x<112&&Mathf.Abs(y-24)<2)c=new Color(.36f,.43f,.48f);
                if(variant==0) {
                    if(x>96&&x<124&&Mathf.Abs(y-24)<(124-x)*.32f)c=new Color(.9f,.93f,.92f);
                    if(x>8&&x<35&&Mathf.Abs(y-24)<(35-x)*.28f&&Mathf.Abs(y-24)>3)c=new Color(.85f,.62f,.16f);
                    if(x>38&&x<92&&y==26)c=new Color(.96f,.82f,.43f);
                } else if(variant==1) {
                    if(x>68&&x<102&&y>7&&y<40&&x<102-Mathf.Abs(y-24)*.65f)c=new Color(.6f,.85f,1);
                    if(x>70&&x<76&&y>7&&y<40)c=Color.white;
                } else {
                    if(x>45&&x<122&&Mathf.Abs(y-24)<(122-x)*.19f)c=variant==3?new Color(.74f,.82f,.95f):new Color(.65f,.87f,1);
                    if(x>18&&x<45&&Mathf.Abs(y-24)<4)c=new Color(.32f,.33f,.36f);
                    if(x>42&&x<48&&Mathf.Abs(y-24)<10)c=new Color(.92f,.77f,.35f);
                    if(x>50&&x<118&&Mathf.Abs(y-24)<2)c=Color.white;
                }
                t.SetPixel(x,y,c);
            }
            t.Apply();sprite=Sprite.Create(t,new Rect(0,0,128,48),new Vector2(.5f,.5f),128);cache[variant]=sprite;return sprite;
        }
    }
}
