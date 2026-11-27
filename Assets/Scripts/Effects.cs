using System.Collections.Generic;
using UnityEngine;

namespace Rhodes {
    public sealed class Effects : MonoBehaviour {
        public static Effects I;
        public sealed class Number { public Vector3 pos;public string text;public Color color;public float life=1;public int size=21;public float width=160; }
        public readonly List<Number> Numbers=new List<Number>();
        readonly List<Spark> sparks=new List<Spark>();
        sealed class Spark { public Transform t; public Vector3 velocity,size;public float life,max,growth,spin;public SpriteRenderer sr;public Color color; }
        Sprite crescent;
        AudioSource audioSource;
        readonly Dictionary<int,AudioClip> tones=new Dictionary<int,AudioClip>();
        void Awake(){I=this;audioSource=gameObject.AddComponent<AudioSource>();audioSource.volume=.12f;
            var tex=new Texture2D(128,128,TextureFormat.RGBA32,false);tex.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<128;y++)for(int x=0;x<128;x++) {
                float dx=(x-63.5f)/64,dy=(y-63.5f)/64,r=Mathf.Sqrt(dx*dx+dy*dy),angle=Mathf.Abs(Mathf.Atan2(dy,dx));
                float alpha=Mathf.Clamp01((1-r)*48)*Mathf.Clamp01((r-.83f)*28)*Mathf.Clamp01((1.35f-angle)*6);
                tex.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            tex.Apply();crescent=Sprite.Create(tex,new Rect(0,0,128,128),Vector2.one*.5f,128);
        }
        public void Clear(){foreach(var s in sparks)if(s.t)Destroy(s.t.gameObject);sparks.Clear();Numbers.Clear();}
        void Shape(string name,Vector2 pos,Vector2 size,Color color,Sprite sprite,float life,float growth=0,float spin=0,Vector2 drift=default,float angle=0) {
            var go=World.Box(name,pos,size,color,23,transform,sprite);go.transform.rotation=Quaternion.Euler(0,0,angle);
            sparks.Add(new Spark{t=go.transform,sr=go.GetComponent<SpriteRenderer>(),life=life,max=life,color=color,size=go.transform.localScale,growth=growth,spin=spin,velocity=drift});
        }
        public void Ripple(Vector2 pos,Color color,float size=2,float life=.4f) {Shape("扩散冲击环",pos,Vector2.one*size,color,World.Ring,life,1.3f);}
        public Color Accent(int op)=>op==4?new Color(1,.38f,.16f):op==5?new Color(.96f,.76f,.28f):op==6?new Color(.4f,.78f,1):op==0?new Color(.62f,.9f,1):op==1?new Color(1,.65f,.25f):op==2?new Color(1,.28f,.16f):new Color(.3f,1,.83f);
        public void Cast(Vector2 pos,int op,int skill) {
            if(op==1) {
                Burst(pos+Vector2.up,World.Gold,12,2);Ripple(pos+Vector2.up*1.55f,new Color(1,.77f,.4f,.6f),.8f,.4f);
                Flash(pos,new Color(1,.65f,.3f,.18f),1.7f);return;
            }
            if(op==2) {
                for(int i=-1;i<=1;i++)Shape("火山启燃",pos+new Vector2(i*.55f,-.8f),new Vector2(.8f,skill==2?1.8f:1.15f),Color.white,DungeonArt.Eruption,.38f,.2f);
                Burst(pos,World.Gold,skill==2?24:10,4);Flash(pos,new Color(1,.35f,.1f,.25f),2.4f);if(skill==2)Game.I.Shake(.14f);return;
            }
            Color c=Accent(op);Ripple(pos+Vector2.down*.7f,c,2.6f,.65f);Flash(pos,c,skill==2?4:2.6f);Burst(pos,c,skill==2?30:16,6);
            for(int i=0;i<(skill==2?8:4);i++) {
                float a=i*6.283f/(skill==2?8:4);Vector2 d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                Shape("发动光芒",pos+d*.8f,new Vector2(.045f,.6f),c,World.Pixel,.45f,.7f,0,d*2,a*Mathf.Rad2Deg-90);
            }
            if(op==0)for(int i=0;i<3;i++)Shape("雪境刃光",pos,new Vector2(4+i,2+i*.6f),new Color(.7f,.95f,1,.65f),crescent,.45f,1,80,default,i*120);
            if(op==1){Ripple(pos+Vector2.up*1.8f,c,1.5f,.8f);for(int d=-1;d<=1;d+=2)Shape("光翼展开",pos+new Vector2(d*.7f,1),new Vector2(1.7f,.13f),c,World.Glow,.7f,1,0,new Vector2(d*.4f,.5f),d*25);}
            if(op==2)for(int i=0;i<7;i++)Shape("火山喷发",pos+new Vector2(Random.Range(-1.4f,1.4f),-.7f),new Vector2(.28f,1.5f),i%2==0?c:World.Gold,World.Glow,.65f,1,0,new Vector2(Random.Range(-1f,1f),4));
            if(op==3)for(int i=0;i<3;i++)Ripple(pos+new Vector2(i-1,.15f),new Color(.6f,1,.95f,.7f),1.8f+i*.4f,.55f+i*.1f);
            if(skill==2)Game.I.Shake(.18f);
        }
        public void Aura(Vector2 pos,int op,int skill) {
            Color c=Accent(op);c.a=.28f;
            if(op!=1)Shape("技能持续 / 足下符环",pos+Vector2.down*.76f,new Vector2(2.3f,.45f),c,World.Ring,.35f,.15f,25);
            if(op==1) {
                Shape("过载光环",pos+Vector2.up*1.65f,new Vector2(1.1f,.4f),new Color(1,.7f,.3f,.6f),World.Ring,.35f);
                for(int d=-1;d<=1;d+=2)Shape("连射光翼",pos+new Vector2(d*.65f,1),new Vector2(1.05f,.16f),c,World.Glow,.35f,0,0,default,d*32);
            } else {
                Vector2 at=pos+new Vector2(Random.Range(-.9f,.9f),-.65f);
                Shape(op==2?"熔岩火星":"技能微粒",at,new Vector2(.06f,op==0?.3f:.13f),Accent(op),World.Glow,.55f,0,op==0?140:0,Vector2.up*(op==2?3:1.5f));
            }
        }
        public void OperatorSlash(Vector2 pos,int dir,float range,int op,int skill,bool empowered) {
            Color c=Accent(op);float size=skill==2&&op==0?range*1.5f:empowered?4:2.8f;
            int count=op==0&&skill==2?3:1;
            for(int i=0;i<count;i++)Shape("斩击 / "+skill,pos+Vector2.right*dir*.1f,new Vector2(size,size*(op==3?.5f:.7f)),c,crescent,.23f+i*.055f,.3f,dir*(120+i*40),Vector2.right*dir*(skill==2?8:2),dir<0?180-i*13:i*13);
            if(op==3){Ripple(pos+Vector2.right*dir,World.Teal,1.4f,.25f);Burst(pos+Vector2.right*dir,c,empowered?18:7,5);}
            if(empowered||count>1)Burst(pos+Vector2.right*dir*2,c,18,7);
        }
        public void Trail(Vector2 pos,Vector2 dir,int style) {
            int op=style/10;int tier=style%10;Color c=Accent(op);c.a=tier>0?.75f:.45f;
            float angle=Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg;
            if(op==1)Shape("短曳光",pos-dir*.2f,new Vector2(tier>0?.7f:.4f,.018f),new Color(1,.76f,.35f,.55f),World.Pixel,.04f,0,0,-dir*4,angle);
            else if(op==2){
                Shape("卷曲尾焰",pos-dir*.35f,new Vector2(.33f,.65f),new Color(1,.7f,.35f,.45f),DungeonArt.Eruption,.16f,-.65f,0,-dir*1.5f,angle+90);
                Shape("火星",pos-dir*.3f+Random.insideUnitCircle*.12f,new Vector2(.035f,.035f),World.Gold,World.Pixel,.3f,-.3f,140,-dir*2+Vector2.up);
            }
            else if(op==5)Shape("弩矢轨迹",pos-dir*.3f,new Vector2(tier==3?1.3f:.7f,.025f),c,World.Pixel,.055f,0,0,-dir,angle);
            else if(op==6)Shape("投掷气流",pos-dir*.25f,new Vector2(.4f,.06f),c,World.Glow,.13f,0,0,-dir,angle);
            else if(op==3)Shape("水流旋环",pos,Vector2.one*(tier==3?1.4f:.55f),c,World.Ring,.25f,.7f,130,-dir,angle);
        }
        public void Impact(Vector2 pos,int style,float area) {
            int op=style/10,tier=style%10;Color c=Accent(op);Burst(pos,c,tier>0?22:6,tier>0?7:3);
            if(op==1){Shape("弹着火花",pos,Vector2.one*(tier>0?1:.7f),Color.white,DungeonArt.Impact,.11f,.3f,Random.Range(0,30));return;}
            if(op==2) {
                float scale=tier>=2?2.4f:1.35f;
                Shape("火球炸裂",pos+Vector2.down*.65f,new Vector2(scale,scale*1.4f),Color.white,DungeonArt.Eruption,.34f,.25f);
                Flash(pos,new Color(1,.4f,.12f,.3f),scale*1.2f);Burst(pos,World.Gold,tier>=2?14:6,4);return;
            }
            if(tier>0){Ripple(pos,c,Mathf.Max(1,area*1.2f),.35f);Flash(pos,c,Mathf.Max(1.4f,area*2));}
            if(op==3&&tier==3)for(int i=0;i<8;i++) {
                float angle=i*45;Vector2 d=new Vector2(Mathf.Cos(angle*Mathf.Deg2Rad),Mathf.Sin(angle*Mathf.Deg2Rad));
                Shape("液氮结晶",pos+d*.5f,new Vector2(.07f,.5f),new Color(.8f,1,1,.85f),World.Pixel,.45f,0,70,d*3,angle-90);
            }
        }
        public void BlazeCut(Vector2 pos,int facing,bool active,bool empowered) {
            Color c=active?new Color(1,.4f,.12f):new Color(.85f,.92f,.95f);
            Vector2 at=pos+Vector2.right*facing*(active?1.4f:1);
            Shape("电锯切割",at,new Vector2(active?2.6f:1.7f,.12f),c,World.Pixel,.1f,0,0,default,facing*12);
            for(int i=0;i<(empowered?16:active?9:4);i++) {
                Vector2 drift=new Vector2(facing*Random.Range(2,7),Random.Range(-2,4));
                Shape("金属火花",at+Random.insideUnitCircle*.4f,new Vector2(.04f,Random.Range(.12f,.3f)),World.Gold,World.Pixel,.22f,0,180,drift,Random.Range(0,180));
            }
            if(empowered){Ripple(at,new Color(1,.55f,.2f,.6f),active?3:1.3f,.3f);Flash(at,c,1.2f);}
        }
        public void GunMuzzle(Vector2 origin,Vector2 dir,int tier) {
            float a=Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg;
            Shape("枪口焰",origin,new Vector2(tier>0?1:.8f,.75f),Color.white,DungeonArt.Muzzle,.045f,0,0,dir,a);
            Shape("抛壳",origin-dir*.35f,new Vector2(.045f,.09f),new Color(.9f,.65f,.3f),World.Pixel,.36f,0,760,-dir*2+Vector2.up*2.5f);
            Flash(origin,new Color(1,.65f,.3f,.2f),.6f);
        }
        public void ArmorAt(Vector3 pos,float raw,float defense) {
            Numbers.Add(new Number{pos=pos+Vector3.up*1.4f,text="未破防（"+Mathf.RoundToInt(raw)+" ≤ 防御 "+Mathf.RoundToInt(defense)+"）",color=new Color(.7f,.8f,.88f),size=14,width=290,life=1.1f});
        }
        public void Sound(int frequency=440,float duration=.06f) {
            int key=frequency;
            if(!tones.TryGetValue(key,out var clip)) {
                int count=(int)(22050*duration);var samples=new float[count];
                for(int i=0;i<count;i++) { float t=i/22050f; samples[i]=(Mathf.Sin(t*frequency*6.283f)*.6f+Random.Range(-.2f,.2f))*Mathf.Pow(1-i/(float)count,3); }
                clip=AudioClip.Create("Combat "+key,count,1,22050,false);clip.SetData(samples,0);tones[key]=clip;
            }
            audioSource.PlayOneShot(clip);
        }
        public void NumberAt(Vector3 pos,float value,DamageKind kind,bool heal=false) {
            Numbers.Add(new Number {pos=pos+Vector3.up*1.6f+Vector3.right*Random.Range(-.3f,.3f),text=heal?"+"+Mathf.RoundToInt(value):value<1?"0":Mathf.RoundToInt(value).ToString(),color=heal?World.Teal:kind==DamageKind.Arts?new Color(1,.64f,.55f):kind==DamageKind.True||kind==DamageKind.Elemental?new Color(.7f,.65f,1):new Color(1,.88f,.66f)});
        }
        public void Burst(Vector2 pos,Color color,int count=12,float force=4) {
            for(int i=0;i<count;i++) {
                var go=World.Box("余烬",pos,new Vector2(Random.Range(.025f,.08f),Random.Range(.08f,.22f)),color,25,transform);
                float life=Random.Range(.18f,.5f);sparks.Add(new Spark{t=go.transform,sr=go.GetComponent<SpriteRenderer>(),velocity=Random.insideUnitCircle*force,life=life,max=life,color=color,size=go.transform.localScale,spin=Random.Range(-160,160)});
            }
        }
        public void Flash(Vector2 pos,Color color,float size=2) {
            var go=World.Box("冲击光",pos,Vector2.one*size,color,21,transform,World.Glow);
            sparks.Add(new Spark{t=go.transform,sr=go.GetComponent<SpriteRenderer>(),life=.22f,max=.22f,color=color,size=go.transform.localScale,growth=.6f});
        }
        public void Slash(Vector2 from,int dir,float range,Color color) {
            var go=World.Box("剑气",from+Vector2.right*dir*range*.45f,new Vector2(range,.14f),color,22,transform);
            go.transform.rotation=Quaternion.Euler(0,0,dir*12);
            sparks.Add(new Spark{t=go.transform,sr=go.GetComponent<SpriteRenderer>(),life=.13f,max=.13f,color=color,size=go.transform.localScale});
            Burst(from+Vector2.right*dir, color,6);
        }
        void Update() {
            float dt=Time.deltaTime;
            for(int i=Numbers.Count-1;i>=0;i--) { var n=Numbers[i];n.life-=dt;n.pos+=Vector3.up*dt*.8f;if(n.life<=0)Numbers.RemoveAt(i); }
            for(int i=sparks.Count-1;i>=0;i--) {
                var s=sparks[i];s.life-=dt;
                if(s.life<=0) {Destroy(s.t.gameObject);sparks.RemoveAt(i);continue;}
                s.t.position+=s.velocity*dt;s.t.Rotate(0,0,s.spin*dt);s.t.localScale=s.size*Mathf.Max(.05f,1+s.growth*(1-s.life/s.max));
                var c=s.color;c.a*=s.life/s.max;s.sr.color=c;
            }
        }
    }
}
