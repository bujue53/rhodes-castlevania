using System.Collections.Generic;
using UnityEngine;

namespace Rhodes {
    public sealed class World : MonoBehaviour {
        public static Sprite Pixel,Glow,Ring;
        public static readonly Color Teal=new Color(.35f,.92f,.8f),Gold=new Color(.98f,.72f,.39f);
        public LevelLayout Layout;
        public readonly List<Vector3> Ladders=new List<Vector3>();
        public readonly List<Collider2D> DropPlatforms=new List<Collider2D>();
        public readonly List<GameObject> Gates=new List<GameObject>();
        public readonly float[] GateX={42,86},CheckpointX={3,47,91};
        readonly List<Transform> lights=new List<Transform>();
        readonly List<Vector3> lightSizes=new List<Vector3>();
        readonly List<Transform> scenery=new List<Transform>();
        readonly List<Vector3> sceneryOrigins=new List<Vector3>();
        readonly List<float> sceneryParallax=new List<float>();
        static Material beamMaterial;
        static readonly Color[] Accents={new Color(.81f,.7f,.25f),new Color(.4f,.69f,.72f),new Color(.79f,.53f,.25f)};
        public static void InitArt() {
            if(Pixel)return;
            Pixel=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,2,2),Vector2.one*.5f,2);
            var g=Resources.Load<Texture2D>("Art/glow");Glow=Sprite.Create(g,new Rect(0,0,g.width,g.height),Vector2.one*.5f,g.width);
            var r=Resources.Load<Texture2D>("Art/ring");Ring=Sprite.Create(r,new Rect(0,0,r.width,r.height),Vector2.one*.5f,r.width);
        }
        public static GameObject Box(string name,Vector2 pos,Vector2 size,Color color,int order=0,Transform parent=null,Sprite sprite=null) {
            var go=new GameObject(name);go.transform.SetParent(parent);go.transform.position=pos;
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite?sprite:Pixel;sr.color=color;sr.sortingOrder=order;
            var bounds=sr.sprite.bounds.size;var inherited=parent?parent.lossyScale:Vector3.one;
            go.transform.localScale=new Vector3(size.x/bounds.x/inherited.x,size.y/bounds.y/inherited.y,1);
            return go;
        }
        // Equipment always uses uniform scaling; structural surfaces tile at 64px/unit.
        GameObject Equipment(string name,Vector2 pos,float height,Sprite sprite,int order=-1,Transform parent=null) {
            return Box(name,pos,new Vector2(height*sprite.bounds.size.x/sprite.bounds.size.y,height),Color.white,order,parent?parent:transform,sprite);
        }
        void Tiled(string name,Vector2 pos,Vector2 size,Sprite sprite,int order,Transform parent=null) {
            var go=new GameObject(name);go.transform.SetParent(parent?parent:transform);go.transform.position=pos;
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.drawMode=SpriteDrawMode.Tiled;
            sr.tileMode=SpriteTileMode.Continuous;sr.size=size;sr.sortingOrder=order;
        }
        void Platform(PlatformDef p) {
            var go=new GameObject(p.id);go.transform.SetParent(transform);go.transform.position=new Vector2(p.x,p.y-p.depth*.5f);
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=DungeonArt.Load(p.drop?"walkway_"+p.style:"panel_"+p.style);sr.drawMode=SpriteDrawMode.Tiled;sr.size=new Vector2(p.width,p.depth);sr.sortingOrder=3;
            go.layer=p.drop?7:6;var col=go.AddComponent<BoxCollider2D>();col.size=new Vector2(p.width,p.depth);
            if(p.climb)go.AddComponent<ClimbSurface>();
            if(p.drop) {
                col.usedByEffector=true;var eff=go.AddComponent<PlatformEffector2D>();eff.useOneWay=true;eff.surfaceArc=160;eff.useSideFriction=false;DropPlatforms.Add(col);
                for(float x=p.x-p.width*.5f+.6f;x<p.x+p.width*.5f-.2f;x+=1.5f) {
                    Box("栈道紧固件",new Vector2(x,p.y-.15f),new Vector2(.045f,.045f),new Color(.6f,.65f,.68f),5,transform);
                    var brace=Box("悬挑支撑",new Vector2(x,p.y-.5f),new Vector2(.09f,.7f),Accents[p.style]*.6f,1,transform);brace.transform.rotation=Quaternion.Euler(0,0,-35);
                }
            }
            if(!p.drop) {
                Box("模块纵深阴影",new Vector2(p.x,p.y-p.depth*.5f),new Vector2(p.width,p.depth),Color.white,4,transform,DungeonArt.Load("depth-shade"));
                var cap=new GameObject("钢制抓握边");cap.transform.SetParent(transform);cap.transform.position=new Vector2(p.x,p.y-.13f);
                var edge=cap.AddComponent<SpriteRenderer>();edge.sprite=DungeonArt.Load("cap_"+p.style);edge.drawMode=SpriteDrawMode.Tiled;edge.size=new Vector2(p.width,.5f);edge.sortingOrder=5;
                if(p.climb&&p.depth>4&&p.width<8)foreach(float side in new[]{-1f,1f}) {
                    float x=p.x+side*(p.width*.5f-.06f);
                    for(float y=p.y-1;y>p.y-p.depth+.5f;y-=1.2f)
                        Box("竖向攀爬标识",new Vector2(x,y),new Vector2(.09f,.34f),new Color(.73f,.78f,.8f,.85f),6,transform);
                }
            }
            Box("钢板接缝",new Vector2(p.x,p.y-p.depth+.04f),new Vector2(p.width,.08f),new Color(.025f,.035f,.045f),4,transform);
            if(p.drop)foreach(float x in new[]{p.x-p.width*.5f+.2f,p.x+p.width*.5f-.2f})Box("单向平台下落标记",new Vector2(x,p.y+.025f),new Vector2(.2f,.035f),Accents[p.style],6,transform);
        }
        public void Generate(LevelLayout layout=null) {
            InitArt();Layout=layout??RunGenerator.Generate(172103);
            for(int i=0;i<3;i++) {
                float zoneLeft=i==0?-4:i==1?42:86,zoneRight=i==0?42:i==1?86:139,center=(zoneLeft+zoneRight)*.5f;
                // Two authored 1536x768 layers repeat without changing pixel aspect ratio.
                for(int layer=0;layer<2;layer++) {
                    var go=new GameObject((layer==0?"设施结构远景 / ":"设施设备中景 / ")+i);go.transform.SetParent(transform,false);
                    go.transform.position=new Vector3(center,4.5f,0);
                    var wall=go.AddComponent<SpriteRenderer>();wall.sprite=layer==0?DungeonArt.Background(i):DungeonArt.Load("equipment_"+i);
                    wall.drawMode=SpriteDrawMode.Tiled;wall.tileMode=SpriteTileMode.Continuous;
                    wall.size=new Vector2(zoneRight-zoneLeft,40);wall.sortingOrder=layer==0?-35:-25;
                    scenery.Add(go.transform);sceneryOrigins.Add(go.transform.position);sceneryParallax.Add(layer==0?.045f:.075f);
                }
                Equipment("分区功能标牌",new Vector2(zoneLeft+5.5f,5.9f),.9f,DungeonArt.Load("sign_"+i),-9);
            }
            foreach(float x in GateX)Pillar(x,-11,33,x<60?0:1);
            foreach(var p in Layout.platforms)Platform(p);
            foreach(var l in Layout.ladders)Ladder(l.x,l.bottom,l.top);
            for(int i=0;i<GateX.Length;i++)Gate(GateX[i]);
            foreach(float x in CheckpointX)Terminal(x);
            DressRooms();
            Beam(7,11,new Vector2(-2,-9),new Vector2(4,-9),new Color(.72f,.8f,.84f,.035f));
            Beam(68,13,new Vector2(-3,-13),new Vector2(5,-13),new Color(.55f,.8f,.84f,.04f));
            Beam(128,14,new Vector2(-8,-14),new Vector2(1,-14),new Color(.88f,.7f,.45f,.035f));
            Exit();
            var left=Box("边界",new Vector2(-4.5f,4),new Vector2(1,36),Color.clear,0,transform);left.layer=6;left.AddComponent<BoxCollider2D>();
            var right=Box("边界",new Vector2(139.5f,4),new Vector2(1,36),Color.clear,0,transform);right.layer=6;right.AddComponent<BoxCollider2D>();
            // Also enclose the legacy traversal fixture with visible solid steel modules.
            if(Layout.spawns==null) {
                Platform(new PlatformDef{id="封闭地基",x=67.5f,y=-7,width=145,depth=2,style=1});
                Platform(new PlatformDef{id="穹顶",x=67.5f,y=15,width=145,depth=1,style=2});
            }
        }
        void DressRooms() {
            var random=new System.Random(Layout.seed^4471);int index=0;
            foreach(var p in Layout.platforms) {
                if(p.y< -8||p.y>12||p.width<3||p.depth>16||p.id=="连续封闭地基")continue;
                float left=p.x-p.width*.5f,right=p.x+p.width*.5f;
                if(!p.drop&&p.width>4) {
                    int kind=p.style==0?0:p.style==1?6:random.Next(2);float x=left+.9f+(float)random.NextDouble()*(p.width-1.8f);
                    bool clear=true;
                    foreach(var l in Layout.ladders)if(Mathf.Abs(l.x-x)<1.1f)clear=false;
                    foreach(var c in Layout.caches)if(Mathf.Abs(c.x-x)<1.1f&&Mathf.Abs(c.y-p.y)<1)clear=false;
                    if(clear) {
                        float height=kind==6?2.2f:kind==0?1.35f:1.55f;
                        Equipment("设施 / 货箱与控制柜",new Vector2(x,p.y+height*.5f),height,DungeonArt.Prop(kind));
                        Box("设备接地阴影",new Vector2(x,p.y+.035f),new Vector2(.95f,.1f),new Color(.01f,.025f,.04f,.4f),-1,transform,Glow);
                    }
                    Equipment("封闭线缆槽",new Vector2(right-1,p.y+.16f),.32f,DungeonArt.Prop(5),-1);
                }
                if(index++%2==0) {
                    WorkLight(p.x,p.y+2.5f,p.style);
                }
                if(p.y>1&&p.width>4) {
                    Equipment("封闭管束",new Vector2(left+.4f,p.y-1.1f),2.2f,DungeonArt.Prop(4),2);
                    Equipment("钢制悬挑支座",new Vector2(right-.5f,p.y-.55f),1.1f,DungeonArt.Prop(7),2);
                }
            }
        }
        void Pillar(float x,float bottom,float height,int style) {
            Box("承重壁柱",new Vector2(x,bottom+height*.5f),new Vector2(.85f,height),new Color(.055f,.075f,.085f),-8,transform);
            Box("壁柱反光",new Vector2(x+.35f,bottom+height*.5f),new Vector2(.08f,height),Accents[style]*.48f,-7,transform);
            foreach(float y in new[]{bottom+.25f,bottom+height-.4f})Box("柱箍",new Vector2(x,y),new Vector2(1.25f,.27f),Accents[style]*.43f,-6,transform);
        }
        void Gate(float x) {
            var gate=new GameObject("工业封锁闸门");gate.transform.SetParent(transform);gate.transform.position=new Vector2(x,4);gate.layer=6;
            gate.AddComponent<BoxCollider2D>().size=new Vector2(.5f,36);Gates.Add(gate);
            Tiled("闸门钢制帘片",new Vector2(x,4),new Vector2(.38f,36),DungeonArt.Load("shutter"),6,gate.transform);
            foreach(float dx in new[]{-.29f,.29f})Box("闸门导轨",new Vector2(x+dx,4),new Vector2(.09f,36),new Color(.31f,.37f,.42f),7,gate.transform);
            for(float y=-11;y<22;y+=1.4f)Box("闸门安全黄标",new Vector2(x, y),new Vector2(.32f,.11f),Accents[0],7,gate.transform);
            Box("门锁控制板",new Vector2(x,1.8f),new Vector2(.65f,.7f),new Color(.12f,.18f,.23f),8,gate.transform);
            Box("锁定状态灯",new Vector2(x,1.95f),new Vector2(.4f,.06f),Accents[2],9,gate.transform);
            Box("锁定标识",new Vector2(x,1.72f),new Vector2(.23f,.08f),new Color(.74f,.79f,.82f),9,gate.transform);
        }
        void Terminal(float x) {
            Equipment("医疗恢复终端",new Vector2(x,.98f),1.96f,DungeonArt.Prop(3),6);
            Box("医疗工作灯",new Vector2(x,1.23f),Vector2.one*1.5f,new Color(.4f,.8f,.84f,.06f),5,transform,Glow);
            Box("医疗终端可用指示",new Vector2(x,1.67f),new Vector2(.35f,.035f),new Color(.73f,.9f,.91f),7,transform);
        }
        void Ladder(float x,float bottom,float top) {
            Ladders.Add(new Vector3(x,bottom,top));
            Box("梯井阴影",new Vector2(x,(bottom+top)*.5f),new Vector2(.95f,top-bottom),new Color(.025f,.04f,.05f,.7f),-2,transform);
            for(float y=bottom+.13f;y<top;y+=.24f)Box("防滑梯阶",new Vector2(x,y),new Vector2(.64f,.055f),new Color(.55f,.61f,.65f),2,transform);
            foreach(float dx in new[]{-.31f,.31f})Box("设施爬梯扶手",new Vector2(x+dx,(bottom+top)*.5f),new Vector2(.07f,top-bottom+.12f),new Color(.7f,.73f,.74f),2,transform);
            Box("梯口安全标记",new Vector2(x,top+.08f),new Vector2(.9f,.055f),Accents[0],6,transform);
        }
        public bool FindLadder(Vector2 feet,float inputY,out Vector3 ladder) {
            float nearest=.88f;ladder=default;bool found=false;
            foreach(var l in Ladders) {
                float distance=Mathf.Abs(feet.x-l.x);
                if(distance>nearest||feet.y<l.y-.25f||feet.y>l.z+.25f)continue;
                if(inputY>0&&feet.y>l.z-.06f||inputY<0&&feet.y<l.y+.06f)continue;
                nearest=distance;ladder=l;found=true;
            }
            return found;
        }
        void WorkLight(float x,float y,int style) {
            Equipment("检修工作灯",new Vector2(x,y),.45f,DungeonArt.Prop(2),-3);
            Color accent=Accents[style];accent.a=.035f;
            var light=Box("工作灯照度",new Vector2(x,y),Vector2.one*2.5f,accent,-3,transform,Glow);
            lights.Add(light.transform);lightSizes.Add(light.transform.localScale);
        }
        void Beam(float x,float y,Vector2 left,Vector2 right,Color color) {
            var go=new GameObject("顶置工作照明");go.transform.SetParent(transform);go.transform.position=new Vector2(x,y);
            var mesh=new Mesh();mesh.vertices=new[]{Vector3.zero,(Vector3)left,(Vector3)right};mesh.triangles=new[]{0,1,2};mesh.colors=new[]{color,new Color(color.r,color.g,color.b,0),new Color(color.r,color.g,color.b,0)};
            go.AddComponent<MeshFilter>().sharedMesh=mesh;var mr=go.AddComponent<MeshRenderer>();if(!beamMaterial)beamMaterial=new Material(Shader.Find("Sprites/Default"));mr.sharedMaterial=beamMaterial;mr.sortingOrder=-4;
        }
        void Exit() {
            Equipment("运输舱出口",new Vector2(134,2.7f),5.4f,DungeonArt.Load("transport-exit"),5);
            Box("出口通行指示",new Vector2(134,4.35f),new Vector2(1.6f,.055f),Accents[2],6,transform);
        }
        void LateUpdate() {
            if(Camera.main)for(int i=0;i<scenery.Count;i++) {
                var origin=sceneryOrigins[i];var camera=Camera.main.transform.position;
                // Horizontal biome borders stay aligned with gates; vertical layers shift gently.
                scenery[i].position=origin+new Vector3(0,Mathf.Clamp(camera.y-origin.y,-12,12)*sceneryParallax[i],0);
            }
            for(int i=0;i<lights.Count;i++)lights[i].localScale=lightSizes[i]*(1+Mathf.Sin(Time.time*3+i)*.055f);
        }
        void OnDestroy(){foreach(var mf in GetComponentsInChildren<MeshFilter>(true))if(mf.sharedMesh)Destroy(mf.sharedMesh);}
    }
    public sealed class ClimbSurface : MonoBehaviour { }
}
