using System.Collections.Generic;
using UnityEngine;

namespace Rhodes {
    public static class DungeonArt {
        static readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
        public static Sprite Load(string file) {
            string key="full/"+file;if(cache.TryGetValue(key,out var sp))return sp;
            var tex=Resources.Load<Texture2D>("Art/Industrial/"+file);
            if(!tex)throw new System.Exception("Missing industrial art: "+file);
            sp=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,64,0,SpriteMeshType.FullRect);cache[key]=sp;return sp;
        }
        static Sprite Cell(string file,int column,int row,int columns,int rows,Vector2 pivot) {
            string key=file+"/"+column+"/"+row;if(cache.TryGetValue(key,out var sp))return sp;
            var tex=Resources.Load<Texture2D>("Art/V4/"+file);float w=tex.width/(float)columns,h=tex.height/(float)rows;
            sp=Sprite.Create(tex,new Rect(column*w,(rows-1-row)*h,w,h),pivot,64,0,SpriteMeshType.FullRect);cache[key]=sp;return sp;
        }
        public static Sprite Background(int biome)=>Load("background_"+biome);
        static Sprite Region(string file,string name,Rect topRect,Vector2 pivot) {
            string key=file+"/"+name;if(cache.TryGetValue(key,out var sp))return sp;
            var tex=Resources.Load<Texture2D>("Art/V4/"+file);
            topRect=new Rect(topRect.x*tex.width/1536f,topRect.y*tex.height/1024f,topRect.width*tex.width/1536f,topRect.height*tex.height/1024f);
            topRect.y=tex.height-topRect.y-topRect.height;
            sp=Sprite.Create(tex,topRect,pivot,64,0,SpriteMeshType.FullRect);cache[key]=sp;return sp;
        }
        public static Sprite Projectile(int style) {
            if(style/10==1)return Region("projectile-atlas","bullet",new Rect(20,150,520,190),new Vector2(.78f,.5f));
            return Region("projectile-atlas",style%10==2?"molten":"fireball",new Rect(style%10==2?540:0,512,540,512),new Vector2(.75f,.5f));
        }
        public static Sprite Muzzle=>Cell("projectile-atlas",1,0,3,2,new Vector2(.45f,.5f));
        public static Sprite Impact=>Cell("projectile-atlas",2,0,3,2,Vector2.one*.5f);
        public static Sprite Eruption=>Region("projectile-atlas","eruption",new Rect(1080,512,456,512),new Vector2(.5f,.15f));
        static readonly string[] Props={"crate","canister","lamp","medical","pipes","cable-tray","cabinet","bracket"};
        public static Sprite Prop(int index)=>Load(Props[index]);
    }
}
