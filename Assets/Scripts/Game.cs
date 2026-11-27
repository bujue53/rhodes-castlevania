using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rhodes {
    public enum GameMode { Selection, Playing, Paused, Codex, Map, Reward, Dead, Victory }
    public sealed class Game : MonoBehaviour {
        public static Game I;
        public Catalog Data;
        public World World;
        public PlayerController Player;
        public List<EnemyController> Enemies=new List<EnemyController>();
        public GameMode Mode=GameMode.Selection;
        public int Selected, Kills,Total,Room;
        public int Seed,RewardRoom;public int[] RewardChoices;
        public readonly List<int> Relics=new List<int>();
        public bool Fixture {get;private set;}
        public float Elapsed,Checkpoint=3,ShakeTime;
        public string Message;public float MessageTime;
        public Camera Cam;public RenderTexture[] Portraits;
        public readonly bool[] Rested=new bool[3];
        public readonly string[] Rooms={"01   维护舱区","02   能源管线","03   装卸控制"};
        float cameraLead=2.2f;
        Vector3 cameraVelocity;
        Transform runRoot;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if(!FindObjectOfType<Game>())new GameObject("Rhodes / Castlevania").AddComponent<Game>(); }
        void Awake() {
            I=this;Application.targetFrameRate=120;QualitySettings.vSyncCount=1;Time.fixedDeltaTime=1f/60;Time.maximumDeltaTime=.1f;
            Data=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Data/catalog").text);
            Portraits=new RenderTexture[Data.operators.Length];
            Physics2D.IgnoreLayerCollision(8,9,true);Physics2D.IgnoreLayerCollision(9,9,true);
            Cam=Camera.main;
            if(!Cam){var c=new GameObject("Main Camera");c.tag="MainCamera";Cam=c.AddComponent<Camera>();c.AddComponent<AudioListener>();}
            Cam.orthographic=true;Cam.orthographicSize=7.8f;Cam.backgroundColor=new Color(.025f,.045f,.075f);Cam.cullingMask=~(1<<12);Cam.transform.position=new Vector3(12,3.7f,-10);
            Cam.gameObject.AddComponent<Atmosphere>();
            World=new GameObject("移动设施").AddComponent<World>();World.Generate();
            new GameObject("Combat effects").AddComponent<Effects>();gameObject.AddComponent<GameUI>();
            MakePortraits();
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--smoke-test")>=0)gameObject.AddComponent<RuntimeSmoke>();
        }
        void MakePortraits() {
            for(int i=0;i<Data.operators.Length;i++) {
                var pos=new Vector3(-100-i*20,-100,0);
                var modelGo=new GameObject("档案模型 / "+Data.operators[i].name);modelGo.layer=12;modelGo.transform.position=pos;
                var model=modelGo.AddComponent<PrtsModel>();model.Setup(Data.operators[i].id,3.1f);model.Facing=-1;
                var cameraGo=new GameObject("档案预览相机");var camera=cameraGo.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=2.05f;camera.cullingMask=1<<12;
                camera.transform.position=pos+new Vector3(0,1.55f,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;
                Portraits[i]=new RenderTexture(440,400,16,RenderTextureFormat.ARGB32);camera.targetTexture=Portraits[i];
            }
        }
        public void StartRun(){BeginRun(Guid.NewGuid().GetHashCode(),false);}
        public void StartSeed(int seed){BeginRun(seed,false);}
        public void StartFixture(){BeginRun(0,true);}
        void BeginRun(int seed,bool fixture) {
            Time.timeScale=1;
            if(runRoot){runRoot.gameObject.SetActive(false);Destroy(runRoot.gameObject);}
            if(World){World.gameObject.SetActive(false);Destroy(World.gameObject);}
            Seed=seed;Fixture=fixture;Relics.Clear();RewardChoices=null;
            World=new GameObject("移动设施 / "+seed).AddComponent<World>();
            World.Generate(fixture?JsonUtility.FromJson<LevelLayout>(Resources.Load<TextAsset>("Data/level").text):RunGenerator.Generate(seed));
            Effects.I.Clear();
            foreach(var projectile in FindObjectsOfType<Projectile>())Destroy(projectile.gameObject);
            foreach(var cannon in FindObjectsOfType<WaterCannon>())Destroy(cannon.gameObject);
            Enemies.Clear();Kills=0;Room=0;Elapsed=0;Checkpoint=3;
            for(int i=0;i<3;i++)Rested[i]=false;
            foreach(var gate in World.Gates)gate.SetActive(true);
            runRoot=new GameObject("当前探索").transform;
            var p=new GameObject("Player");p.transform.SetParent(runRoot);p.transform.position=new Vector3(4,.95f,0);Player=p.AddComponent<PlayerController>();Player.Setup(Data.operators[Selected]);
            if(fixture) {
            Spawn(0,16,.95f,0);Spawn(2,29,.95f,0);Spawn(1,30,6.55f,0,false,true);Spawn(0,26,-3.05f,0,false,true);Spawn(5,37,.95f,0);
            Spawn(0,55,-2.05f,1);Spawn(3,64,-2.05f,1);Spawn(2,72,7.95f,1,false,true);Spawn(4,79,.95f,1);Spawn(1,81,4.95f,1,false,true);
            Spawn(2,106,3.15f,2,false,true);Spawn(5,115,.95f,2);Spawn(1,112,6.15f,2,false,true);Spawn(4,125,.95f,2);Spawn(6,132,.95f,2,true);
            ExplosiveBarrel.Create(new Vector2(62,-2.35f),runRoot);ExplosiveBarrel.Create(new Vector2(63,-2.35f),runRoot);
            ExplosiveBarrel.Create(new Vector2(129,.65f),runRoot);ExplosiveBarrel.Create(new Vector2(130,.65f),runRoot);ExplosiveBarrel.Create(new Vector2(131,.65f),runRoot);
            } else {
                foreach(var s in World.Layout.spawns)Spawn(s.enemy,s.x,s.y,s.room,s.champion,s.optional);
                foreach(var barrel in World.Layout.barrels)ExplosiveBarrel.Create(new Vector2(barrel.x,barrel.y),runRoot);
            }
            foreach(var cache in World.Layout.caches)SupplyCache.Create(cache,runRoot);
            Total=Enemies.Count;Mode=GameMode.Playing;Cam.transform.position=new Vector3(12,4.2f,-10);
            cameraVelocity=Vector3.zero;cameraLead=2.2f;
            Player.GetComponent<OperatorVoice>().Play("deploy");
            Toast("本局种子 "+Seed+" · 肃清主路，在封锁门前选择强化 · M 地图");
        }
        void Spawn(int index,float x,float y,int room,bool champion=false,bool optional=false) {
            var go=new GameObject(Data.enemies[index].name);go.transform.SetParent(runRoot);go.transform.position=new Vector3(x,y,0);
            var enemy=go.AddComponent<EnemyController>();enemy.Setup(Data.enemies[index],room,champion);enemy.BlocksExit=!optional;Enemies.Add(enemy);
        }
        void Update() {
            MessageTime-=Time.unscaledDeltaTime;
            if(Input.GetKeyDown(KeyCode.Escape)) {
                if(Mode==GameMode.Playing)SetMode(GameMode.Paused);
                else if(Mode==GameMode.Paused||Mode==GameMode.Codex||Mode==GameMode.Map)SetMode(GameMode.Playing);
            }
            if(Input.GetKeyDown(KeyCode.Tab)) {
                if(Mode==GameMode.Playing)SetMode(GameMode.Codex);
                else if(Mode==GameMode.Codex)SetMode(GameMode.Playing);
            }
            if(Input.GetKeyDown(KeyCode.M)) {
                if(Mode==GameMode.Playing)SetMode(GameMode.Map);
                else if(Mode==GameMode.Map)SetMode(GameMode.Playing);
            }
            if(Mode==GameMode.Selection) {
                for(int i=0;i<Data.operators.Length;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i))Selected=i;
                if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space))StartRun();
                return;
            }
            if(Mode==GameMode.Reward) {
                for(int i=0;i<3;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i))ChooseRelic(i);
                return;
            }
            if(Mode!=GameMode.Playing||!Player)return;
            Elapsed+=Time.deltaTime;
            float x=Player.transform.position.x;
            Room=x<43?0:x<87?1:2;
            for(int i=0;i<2;i++)if(World.Gates[i].activeSelf&&BlockingAlive(i)==0) {
                if(Fixture){World.Gates[i].SetActive(false);continue;}
                if(Mathf.Abs(x-World.GateX[i])<3) {
                    RewardRoom=i;RewardChoices=RunRelics.Roll(Seed,i);SetMode(GameMode.Reward);Effects.I.Sound(990);return;
                }
            }
            for(int i=0;i<3;i++) {
                if(!Rested[i]&&Mathf.Abs(x-World.CheckpointX[i])<1.4f&&Mathf.Abs(Player.transform.position.y)<1.7f) {
                    Rested[i]=true;Checkpoint=World.CheckpointX[i];Player.Restore();Toast("恢复终端已激活 · 生命与血瓶补满");
                }
            }
            if(x>(Fixture?133:137)&&BlockingAlive(2)==0){SetMode(GameMode.Victory);Player.GetComponent<OperatorVoice>().Play("win",true);}
        }
        void LateUpdate() {
            if(Mode!=GameMode.Playing)return;
            if(!Player)return;
            float half=Cam.orthographicSize*Cam.aspect;
            cameraLead=Mathf.Lerp(cameraLead,Player.Facing*2.2f,1-Mathf.Exp(-Time.deltaTime*4));
            float verticalLead=Mathf.Clamp(Player.Body.velocity.y*.07f,-1.4f,.65f);
            Vector3 target=new Vector3(Mathf.Clamp(Player.transform.position.x+cameraLead,half-4,139-half),Mathf.Clamp(Player.transform.position.y+.95f+verticalLead,Fixture?-.7f:-3.2f,Fixture?9.7f:13.2f),-10);
            Cam.transform.position=Vector3.SmoothDamp(Cam.transform.position,target,ref cameraVelocity,.17f,100,Time.deltaTime);
            if(ShakeTime>0){ShakeTime-=Time.deltaTime;Cam.transform.position+=(Vector3)UnityEngine.Random.insideUnitCircle*.06f;}
        }
        public int Alive(int room) {int count=0;foreach(var e in Enemies)if(e&&!e.Dead&&e.Room==room)count++;return count;}
        public int BlockingAlive(int room) {int count=0;foreach(var e in Enemies)if(e&&!e.Dead&&e.Room==room&&e.BlocksExit)count++;return count;}
        public void Killed(EnemyController e){Kills++;if(Player&&Player.Living&&Player.KillHeal>0){float gain=Player.MaxHp*Player.KillHeal;Player.Hp=Mathf.Min(Player.MaxHp,Player.Hp+gain);Effects.I.NumberAt(Player.transform.position,gain,DamageKind.True,true);}}
        public void ChooseRelic(int choice) {
            if(Mode!=GameMode.Reward||choice<0||choice>=3)return;
            int relic=RewardChoices[choice];Relics.Add(relic);Player.ApplyRelic(relic);World.Gates[RewardRoom].SetActive(false);RewardChoices=null;
            SetMode(GameMode.Playing);Toast(RunRelics.All[relic].name+" · 本局强化已获得");Effects.I.Cast(Player.transform.position,Selected,1);
        }
        public void Shake(float time){ShakeTime=time;}
        public void Toast(string text){Message=text;MessageTime=3;}
        public void Die(){SetMode(GameMode.Dead);Player.GetComponent<OperatorVoice>().Play("lose",true);Toast("本局强化随记录封存 · 再次探索将生成新地图");}
        public void SetMode(GameMode mode){Mode=mode;Time.timeScale=mode==GameMode.Playing||mode==GameMode.Selection?1:0;}
        public void Selection(){SetMode(GameMode.Selection);if(runRoot){runRoot.gameObject.SetActive(false);Destroy(runRoot.gameObject);}Player=null;Effects.I.Clear();Cam.transform.position=new Vector3(12,4.2f,-10);}
        public List<EnemyController> Targets(Vector2 pos,int facing,float range,float height,bool reveal) {
            var result=new List<EnemyController>();
            foreach(var e in Enemies) {
                if(!e||e.Dead)continue;
                Vector2 delta=(Vector2)e.transform.position-pos;
                if(delta.x*facing<-.4f||Mathf.Abs(delta.x)>range||Mathf.Abs(delta.y)>height)continue;
                if(e.Def.invisible&&!e.Revealed&&!reveal)continue;
                if(Physics2D.Linecast(pos,e.transform.position,1<<6))continue;
                result.Add(e);
            }
            result.Sort((a,b)=>Vector2.SqrMagnitude((Vector2)a.transform.position-pos).CompareTo(Vector2.SqrMagnitude((Vector2)b.transform.position-pos)));
            return result;
        }
        void OnDestroy(){Time.timeScale=1;foreach(var rt in Portraits)if(rt)rt.Release();}
    }

    public sealed class SupplyCache : MonoBehaviour {
        public string Label;
        public bool Boon;
        public static void Create(LandmarkDef def,Transform parent) {
            var go=World.Box(def.label,new Vector2(def.x,def.y-.3f),new Vector2(.8f,.9f),Color.white,8,parent,DungeonArt.Prop(0));
            var cache=go.AddComponent<SupplyCache>();cache.Label=def.label;cache.Boon=def.boon;
            World.Box("补给标识",new Vector2(def.x,def.y+.4f),Vector2.one*.3f,World.Gold,9,go.transform,World.Ring);
        }
        void Update() {
            var g=Game.I;if(g.Mode!=GameMode.Playing||!g.Player)return;
            if(Vector2.Distance(g.Player.transform.position,transform.position)>.95f)return;
            var p=g.Player;float gain=Mathf.Min(p.MaxHp-p.Hp,p.MaxHp*.3f);p.Hp+=gain;p.Flasks=Mathf.Min(3,p.Flasks+1);
            foreach(var skill in p.Skills)skill.Gain(10);
            if(Boon){p.RunAttack+=.05f;p.ExplorationMarks++;}
            Effects.I.NumberAt(transform.position,gain,DamageKind.True,true);Effects.I.Burst(transform.position,World.Gold,24);
            g.Toast(Label+(Boon?" · 本局攻击 +5% / 恢复补给":" · 生命 +30% / 血瓶 +1 / 技力 +10"));Destroy(gameObject);
        }
    }

    public sealed class ExplosiveBarrel : MonoBehaviour {
        bool exploded;
        public static void Create(Vector2 pos,Transform parent) {
            var go=World.Box("源石爆桶",pos,new Vector2(.7f,1.25f),new Color(.9f,.7f,.6f),7,parent,DungeonArt.Prop(1));go.layer=11;
            var collider=go.AddComponent<BoxCollider2D>();collider.isTrigger=true;collider.size=new Vector2(.55f/go.transform.lossyScale.x,1.2f/go.transform.lossyScale.y);go.AddComponent<ExplosiveBarrel>();
            World.Box("警示条",pos,new Vector2(.6f,.1f),World.Gold,8,go.transform);
            World.Box("源石芯",pos+Vector2.up*.25f,Vector2.one*.18f,World.Gold,9,go.transform,World.Glow);
        }
        public void Detonate() {
            if(exploded)return;exploded=true;
            Effects.I.Flash(transform.position,World.Gold,6);Effects.I.Burst(transform.position,World.Gold,40,9);Effects.I.Sound(80);Game.I.Shake(.25f);
            foreach(var e in Game.I.Enemies)if(e&&!e.Dead&&Vector2.Distance(e.transform.position,transform.position)<4)e.Hit(4500,DamageKind.True);
            foreach(var barrel in FindObjectsOfType<ExplosiveBarrel>())if(barrel!=this&&!barrel.exploded&&Vector2.Distance(barrel.transform.position,transform.position)<3)barrel.Detonate();
            if(Game.I.Player&&Vector2.Distance(Game.I.Player.transform.position,transform.position)<2)Game.I.Player.TakeDamage(350,DamageKind.True);
            Destroy(gameObject);
        }
    }
}
