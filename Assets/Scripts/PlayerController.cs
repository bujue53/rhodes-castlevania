using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Rhodes {
    public sealed partial class PlayerController : MonoBehaviour {
        public OperatorDef Def;
        public SkillClock[] Skills;
        public PrtsModel Model;
        public Rigidbody2D Body;
        public BoxCollider2D Collider;
        public float Hp,MaxHp;
        public int Facing=1,Flasks=3;
        public float DodgeCooldown,Invulnerable,AttackTimer;
        public bool Crouching,Grounded,Climbing,WallAttached,Plunging;
        public int WallSide {get;private set;}
        public int Mantles {get;private set;}
        public float RunAttack,SpRate=1,KillHeal,FlaskBonus,DodgeReduction;
        public int ExplorationMarks;
        public bool TestControl;
        public float TestX,TestY;
        public bool TestJump,TestJumpHeld,TestDodge,TestCrouch,TestDrop,TestAttack,TestDrink,TestPlunge;
        public const float RunSpeed=8.8f,ClimbSpeed=6.8f,JumpSpeed=14.2f,BaseGravity=3.2f,DodgeDuration=.24f;
        public int AirJumps {get;private set;}=1;
        float dodge,heal,attackPose,coyote,jumpBuffer,dropTimer,boostTimer,auraTimer;
        float moveX,moveY,groundIgnore,ladderLock,jumpAge,wallLock,kickLock,wallDust;
        bool jumpHeld;
        Vector3 activeLadder;
        readonly List<Collider2D> climbPlatforms=new List<Collider2D>();
        Vector2 standSize=new Vector2(.62f,1.7f);
        WaterCannon cannon;
        public float AttackStat => IsNewOperator?NewAttackStat:Def.attack*(1+TalentAttack+SkillAttack)*(1+RunAttack);
        public float DodgeDelay=>Mathf.Max(.29f,.65f-DodgeReduction);
        public float Defense => IsNewOperator?NewDefense:Def.defense*(1+(Skills[1].Active&&IsSilverAsh?1:0)-(Skills[2].Active&&IsSilverAsh?.7f:0));
        float TalentAttack => IsSilverAsh?.1f:IsExusiai?.06f:IsEyja?.14f:0;
        float SkillAttack => IsSilverAsh&&Skills[2].Active?2:IsEyja?(Skills[2].Active?1.3f:0)+(Skills[0].Active&&Skills[0].Uses>=2?.6f:0):IsWeedy&&Skills[1].Active?2:0;
        public DamageKind Kind => IsNewOperator?NewKind:IsEyja?DamageKind.Arts:DamageKind.Physical;
        public float Range => IsNewOperator?NewRange:IsSilverAsh?(Skills[2].Active?7:Skills[1].Active?1.8f:4.3f):IsExusiai?11:IsEyja?(Skills[2].Active?11:8):Skills[1].Active?7:2.1f;
        public bool Living => Hp>0;
        public void Setup(OperatorDef def) {
            Def=def;gameObject.layer=8;
            gameObject.AddComponent<OperatorVoice>().Setup(def.id);
            Body=gameObject.AddComponent<Rigidbody2D>();Body.freezeRotation=true;Body.gravityScale=BaseGravity;Body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;Body.interpolation=RigidbodyInterpolation2D.Interpolate;
            Collider=gameObject.AddComponent<BoxCollider2D>();Collider.size=standSize;
            var pm=new PhysicsMaterial2D("No friction"){friction=0,bounciness=0};Collider.sharedMaterial=pm;
            var visual=new GameObject("PRTS · "+def.name);visual.transform.SetParent(transform,false);visual.transform.localPosition=Vector3.down*.85f;
            Model=visual.AddComponent<PrtsModel>();Model.Setup(def.id,2.1f);
            MaxHp=def.hp*(IsExusiai?1.1f:1);Hp=MaxHp;
            float bonus=IsEyja?Random.Range(7,16):0;
            Skills=new SkillClock[3];for(int i=0;i<3;i++)Skills[i]=new SkillClock(def.skills[i],bonus);
        }
        bool Key(KeyCode k)=>!TestControl&&Input.GetKey(k);
        bool Down(KeyCode k)=>!TestControl&&Input.GetKeyDown(k);
        void Update() {
            if(!Living||Game.I.Mode!=GameMode.Playing) return;
            float dt=Time.deltaTime;
            moveX=TestControl?TestX:(Key(KeyCode.D)?1:0)-(Key(KeyCode.A)?1:0);
            moveY=TestControl?TestY:(Key(KeyCode.W)?1:0)-(Key(KeyCode.S)?1:0);
            jumpHeld=TestControl?TestJumpHeld:Key(KeyCode.Space);
            DodgeCooldown=Mathf.Max(0,DodgeCooldown-dt);Invulnerable=Mathf.Max(0,Invulnerable-dt);AttackTimer-=dt;attackPose-=dt;dropTimer-=dt;
            bool blazeEnding=Identity==OperatorIdentity.Blaze&&Skills[2].Active;
            foreach(var s in Skills){bool active=s.Active;s.Tick(dt);if(!active&&!s.Def.attackRecovery)s.Gain(dt*(SpRate-1));}
            UpdateNewOperator(dt,blazeEnding);
            auraTimer-=dt;
            if(auraTimer<=0&&(Skills[1].Active||Skills[2].Active||IsEyja&&Skills[0].Active)) {
                auraTimer=.12f;Effects.I.Aura(transform.position,System.Array.IndexOf(Game.I.Data.operators,Def),Skills[2].Active?2:1);
            }
            if(IsSilverAsh&&Skills[1].Active)Hp=Mathf.Min(MaxHp,Hp+MaxHp*.06f*dt);
            if(Down(KeyCode.Q))UseSkill(1);
            if(Down(KeyCode.E))UseSkill(2);
            if(Down(KeyCode.F)&&IsWeedy)DeployCannon();
            bool ctrl=Key(KeyCode.LeftControl)||Key(KeyCode.RightControl)||TestCrouch;
            if((ctrl&&Down(KeyCode.S))||TestDrop) {TestDrop=false;StartCoroutine(DropThrough());}
            if(TestPlunge||((Down(KeyCode.Space)||TestJump)&&moveY<-.5f&&!Grounded&&!Climbing)) {
                TestPlunge=false;TestJump=false;jumpBuffer=0;WallAttached=false;Plunging=true;
            }
            else if(Down(KeyCode.Space)||TestJump) {TestJump=false;jumpBuffer=.14f;}
            else jumpBuffer-=dt;
            if((Down(KeyCode.LeftShift)||Down(KeyCode.RightShift)||TestDodge)&&DodgeCooldown<=0&&heal<=0) {
                TestDodge=false;if(moveX!=0)Facing=moveX>0?1:-1;
                if(Climbing)ExitLadder();
                WallAttached=false;Plunging=false;wallLock=.22f;
                dodge=DodgeDuration;Invulnerable=.29f;DodgeCooldown=DodgeDelay;
                Effects.I.Burst(transform.position,World.Teal,10);Effects.I.Sound(220);
            }
            if((Down(KeyCode.R)||TestDrink)&&Flasks>0&&Hp<MaxHp&&heal<=0&&dodge<=0){TestDrink=false;heal=.7f;Flasks--;Game.I.Toast("正在使用应急理智合剂…");}
            if(heal>0) {heal-=dt;if(heal<=0) {float n=Mathf.Min(MaxHp-Hp,MaxHp*(.6f+FlaskBonus));Hp+=n;Effects.I.NumberAt(transform.position,n,DamageKind.True,true);Effects.I.Burst(transform.position,World.Teal,30);Effects.I.Sound(880);}}
            bool attacking=Key(KeyCode.J)||(!TestControl&&Input.GetMouseButton(0))||TestAttack;
            if(attacking&&AttackTimer<=0&&heal<=0&&dodge<=0&&!Climbing)Attack();
            Crouching=ctrl&&Grounded&&dodge<=0;
            // Do not expand into the low tunnel ceiling.
            if(!Crouching&&Collider.size.y<1.7f&&Physics2D.OverlapBox((Vector2)transform.position+Vector2.up*.68f,new Vector2(.55f,.3f),0,1<<6))Crouching=true;
            bool tucked=Crouching||dodge>0;
            Collider.size=tucked?new Vector2(.62f,.85f):standSize;Collider.offset=tucked?Vector2.down*.425f:Vector2.zero;
            Model.Facing=Facing;Model.transform.localScale=new Vector3(Mathf.Abs(Model.transform.localScale.x),Mathf.Abs(Model.transform.localScale.x)*(tucked?.65f:1),1);
            // Operator combat models have no walk animation in the source atlas.
            // Preserve their idle animation and add a light procedural stride.
            float stride=Grounded&&Mathf.Abs(Body.velocity.x)>.3f?Mathf.Abs(Mathf.Sin(Time.time*18))*.07f:0;
            Model.transform.localPosition=Vector3.down*.85f+Vector3.up*stride;
            Model.transform.localRotation=Quaternion.Euler(0,0,WallAttached?-WallSide*9:Plunging?-Facing*12:0);
            Model.Tint=Invulnerable>0?new Color(.5f,1,.92f):Color.white;
            if(attackPose<=0)Model.Play(IsNewOperator?NewIdleAnimation:dodge>0||Climbing||WallAttached||Plunging||Mathf.Abs(Body.velocity.x)>.3f?"Move":"Idle");
        }
        void FixedUpdate() {
            if(!Living||Game.I.Mode!=GameMode.Playing)return;
            float dt=Time.fixedDeltaTime;
            groundIgnore-=dt;ladderLock-=dt;wallLock-=dt;kickLock-=dt;wallDust-=dt;jumpAge+=dt;
            Vector2 feet=Body.position+Vector2.down*.85f;
            Grounded=!Climbing&&groundIgnore<=0&&dropTimer<=0&&Body.velocity.y<.1f&&Physics2D.BoxCast(feet+Vector2.up*.09f,new Vector2(.5f,.1f),0,Vector2.down,.18f,(1<<6)|(1<<7));
            coyote=Grounded?.14f:coyote-dt;
            if(Grounded)AirJumps=1;
            if(Plunging&&Grounded)LandPlunge(feet);
            if(moveX!=0)Facing=moveX>0?1:-1;
            if(dodge>0) {
                dodge-=dt;Body.gravityScale=BaseGravity;
                Body.velocity=new Vector2(Facing*19,Mathf.Max(-22,Body.velocity.y));return;
            }
            if(Plunging) {
                WallAttached=false;Body.gravityScale=0;Body.velocity=new Vector2(moveX*4.5f,-26);return;
            }
            if(!Climbing&&ladderLock<=0&&heal<=0&&Mathf.Abs(moveY)>.1f&&!Crouching&&Game.I.World.FindLadder(feet,moveY,out var ladder))EnterLadder(ladder);
            if(Climbing) {
                Body.gravityScale=0;
                Body.position=new Vector2(Mathf.MoveTowards(Body.position.x,activeLadder.x,18*dt),Body.position.y);
                Body.velocity=new Vector2(0,moveY*ClimbSpeed);
                if(jumpBuffer>0) {
                    ExitLadder();Jump(JumpSpeed);
                    Body.velocity=new Vector2(moveX*RunSpeed,JumpSpeed);return;
                }
                // Diagonal up/down keeps the ladder; sideways alone dismounts.
                if(Mathf.Abs(moveX)>.1f&&Mathf.Abs(moveY)<.1f) {
                    ExitLadder();Body.velocity=new Vector2(moveX*RunSpeed,1.5f);return;
                }
                float nextFeet=Body.position.y-.85f+moveY*ClimbSpeed*dt;
                if(moveY>0&&nextFeet>=activeLadder.z) {
                    Body.position=new Vector2(activeLadder.x,activeLadder.z+.87f);Body.velocity=Vector2.zero;
                    ExitLadder();Grounded=true;coyote=.14f;AirJumps=1;return;
                }
                if(moveY<0&&nextFeet<=activeLadder.y) {
                    Body.position=new Vector2(activeLadder.x,activeLadder.y+.87f);Body.velocity=Vector2.zero;
                    ExitLadder();Grounded=true;coyote=.14f;AirJumps=1;return;
                }
                return;
            }
            if(TryWall(feet))return;
            float target=moveX*(Crouching?3.8f:RunSpeed)*(heal>0?.2f:1);
            float acceleration=Grounded?(moveX==0?110:100):(moveX==0?14:62);
            if(kickLock<=0)Body.velocity=new Vector2(Mathf.MoveTowards(Body.velocity.x,target,acceleration*dt),Body.velocity.y);
            if(jumpBuffer>0) {
                if(coyote>0)Jump(JumpSpeed);
                else if(AirJumps>0) {AirJumps--;Jump(JumpSpeed*.88f);Effects.I.Flash(feet,World.Teal,1.2f);}
            }
            float gravity=Body.velocity.y<0?1.65f:!jumpHeld&&jumpAge>.08f?2.1f:1;
            Body.gravityScale=BaseGravity*gravity;
            if(Body.velocity.y< -22)Body.velocity=new Vector2(Body.velocity.x,-22);
            // Physical foundations catch ordinary falls. This only recovers corrupted/teleported positions.
            if(Body.position.y< -13||Body.position.x< -5||Body.position.x>140) {ExitLadder();WallAttached=false;Plunging=false;Body.position=new Vector2(Game.I.Checkpoint,.95f);Body.velocity=Vector2.zero;}
        }
        bool TryWall(Vector2 feet) {
            bool wasAttached=WallAttached;WallAttached=false;
            if(wallLock>0||heal>0||Crouching||dropTimer>0)return false;
            if(wasAttached&&jumpBuffer>0) {WallKick();return true;}
            int side=moveX>.1f?1:moveX<-.1f?-1:wasAttached&&moveY>0?WallSide:0;
            if(side==0)return false;
            var hit=Physics2D.Raycast(Body.position+Vector2.down*.55f,Vector2.right*side,.53f,1<<6);
            if(!hit||!hit.collider.GetComponent<ClimbSurface>())return false;
            if(moveY<=0&&(Grounded||Body.velocity.y>0&&!wasAttached)&&jumpBuffer<=0)return false;
            WallSide=side;WallAttached=true;AirJumps=1;Body.gravityScale=0;
            if(jumpBuffer>0) {
                WallKick();return true;
            }
            float top=hit.collider.bounds.max.y;
            if(moveY>0&&feet.y>top-1.15f) {
                float x=side>0?hit.collider.bounds.min.x+.5f:hit.collider.bounds.max.x-.5f;
                Vector2 landing=new Vector2(x,top+.89f);
                // Correct only the last hand-height of a ledge, with standing clearance.
                bool approachClear=!Physics2D.BoxCast(Body.position,new Vector2(.6f,1.66f),0,Vector2.up,Mathf.Max(0,landing.y-Body.position.y),1<<6);
                if(approachClear&&!Physics2D.OverlapBox(landing,new Vector2(.6f,1.66f),0,1<<6)) {
                    Body.position=new Vector2(Body.position.x,landing.y);Body.velocity=new Vector2(side*7.2f,1.5f);
                    WallAttached=false;wallLock=.18f;kickLock=.12f;groundIgnore=.05f;Mantles++;
                    Effects.I.Burst(new Vector2(x,top),World.Gold,5,2);return true;
                }
            }
            Body.velocity=new Vector2(0,moveY>0?7.4f:moveY<0?-6:-2.5f);
            if(wallDust<=0) {wallDust=.13f;Effects.I.Burst(Body.position+Vector2.right*side*.34f,World.Gold,2,1.1f);}
            return true;
        }
        void WallKick() {
            WallAttached=false;wallLock=.22f;kickLock=.16f;
            Jump(JumpSpeed*.96f);Body.velocity=new Vector2(-WallSide*11,Body.velocity.y);
            Effects.I.Burst(Body.position+Vector2.right*WallSide*.35f,World.Gold,8,3);
        }
        void LandPlunge(Vector2 feet) {
            Plunging=false;Body.gravityScale=BaseGravity;
            Effects.I.Flash(feet,World.Gold,3.5f);Effects.I.Burst(feet,World.Gold,22,6);Effects.I.Sound(130);Game.I.Shake(.18f);
            foreach(var e in Game.I.Enemies)if(e&&!e.Dead&&Mathf.Abs(e.transform.position.y-transform.position.y)<2&&Vector2.Distance(e.transform.position,transform.position)<3.2f&&!Physics2D.Linecast(transform.position,e.transform.position,1<<6)) {
                e.Hit(AttackStat*1.1f,Kind);if(!e.Dead)e.Push(e.transform.position.x>transform.position.x?1:-1,1,.4f);
            }
        }
        void Jump(float speed) {
            Body.velocity=new Vector2(Body.velocity.x,speed);jumpBuffer=0;coyote=0;jumpAge=0;groundIgnore=.1f;Grounded=false;
            Effects.I.Burst((Vector2)transform.position+Vector2.down*.8f,World.Teal,6,2);
        }
        void EnterLadder(Vector3 ladder) {
            activeLadder=ladder;Climbing=true;WallAttached=false;Crouching=false;AirJumps=1;Body.velocity=Vector2.zero;
            foreach(var p in Game.I.World.DropPlatforms) {
                if(p.bounds.min.x<ladder.x&&p.bounds.max.x>ladder.x&&p.bounds.max.y>ladder.y+.05f&&p.bounds.max.y<=ladder.z+.15f) {
                    Physics2D.IgnoreCollision(Collider,p,true);climbPlatforms.Add(p);
                }
            }
        }
        void ExitLadder() {
            Climbing=false;ladderLock=.2f;Body.gravityScale=BaseGravity;
            if(climbPlatforms.Count>0) {
                var delayed=new List<Collider2D>();
                foreach(var platform in climbPlatforms) {
                    float surface=platform.bounds.max.y;
                    if(Body.position.y-.85f>=surface-.005f||Body.position.y+.85f<surface-.005f)Physics2D.IgnoreCollision(Collider,platform,false);
                    else delayed.Add(platform);
                }
                climbPlatforms.Clear();if(delayed.Count>0)StartCoroutine(RestorePlatforms(delayed.ToArray()));
            }
        }
        IEnumerator RestorePlatforms(Collider2D[] restore) {
            // Wait until the body leaves a platform plane before re-enabling it.
            yield return new WaitForSeconds(.08f);
            foreach(var p in restore) {
                while(p&&Collider.bounds.min.y<p.bounds.max.y-.015f&&Collider.bounds.max.y>p.bounds.max.y+.015f)yield return new WaitForFixedUpdate();
                if(p)Physics2D.IgnoreCollision(Collider,p,false);
            }
        }
        IEnumerator DropThrough() {
            if(!Grounded)yield break;
            var cols=new List<Collider2D>();
            foreach(var p in Game.I.World.DropPlatforms) if(Mathf.Abs(p.bounds.max.y-(transform.position.y-.85f))<.3f&&p.bounds.min.x<transform.position.x&&p.bounds.max.x>transform.position.x)cols.Add(p);
            if(cols.Count==0)yield break;
            foreach(var p in cols)Physics2D.IgnoreCollision(Collider,p,true);
            dropTimer=.32f;Body.position+=Vector2.down*.12f;Body.velocity=new Vector2(Body.velocity.x,-4);if(Climbing)ExitLadder();ladderLock=.35f;
            yield return new WaitForSeconds(.45f);
            foreach(var p in cols)if(p)Physics2D.IgnoreCollision(Collider,p,false);
        }
        public void UseSkill(int index) {
            var s=Skills[index];
            if(index==1&&IsSilverAsh&&s.Active){s.Permanent=false;s.Remaining=0;Game.I.Toast("已解除雪境生存法则");return;}
            if(index>0&&s.Def.automatic){Game.I.Toast(s.Def.name+" · 自动释放");return;}
            Activate(index);
        }
        void Activate(int index) {
            if(IsNewOperator){ActivateNew(index);return;}
            var s=Skills[index];
            // S2/S3 that replace the same attack pattern cannot overlap.
            if(IsSilverAsh&&((index==1&&Skills[2].Active)||(index==2&&Skills[1].Active))) {Game.I.Toast("先结束当前姿态");return;}
            if(IsExusiai&&((index==1&&Skills[2].Active)||(index==2&&Skills[1].Active)))return;
            if(!s.Use(IsSilverAsh&&index==1||IsWeedy&&index==1))return;
            Game.I.Toast(s.Def.name+" / 已发动");Effects.I.Cast(transform.position,System.Array.IndexOf(Game.I.Data.operators,Def),index);Effects.I.Sound(660);
            GetComponent<OperatorVoice>().Play("skill",true);
            if(IsWeedy&&index==2) {
                Model.Play("Skill_3",false,true);attackPose=.65f;
                FireNitrogen((Vector2)transform.position);
                if(cannon&&Vector2.Distance(cannon.transform.position,transform.position)<8)cannon.Nitrogen();
            }
        }
        public void FireNitrogen(Vector2 origin) {
            Projectile.Spawn(origin+Vector2.up*.25f,Vector2.right*Facing,19,AttackStat*3.5f,DamageKind.Arts,true,13,1.4f,3,8,false,0,33);
        }
        public void DeployCannon() {
            if(cannon||boostTimer>Time.time){Game.I.Toast("蓄水炮尚未就绪");return;}
            var go=new GameObject("工程蓄水炮");go.transform.position=transform.position+Vector3.right*Facing*1.2f+Vector3.down*.85f;
            cannon=go.AddComponent<WaterCannon>();cannon.Setup(this);boostTimer=Time.time+35;Game.I.Toast("工程蓄水炮 · 持续 20 秒");
        }
        public void Attack() {
            if(IsNewOperator){AttackNew();return;}
            float interval=Def.interval;
            if(IsExusiai)interval=(interval+(Skills[2].Active?-.11f:0))/1.12f;
            if(IsEyja)interval=(interval+(Skills[2].Active?-1.1f:0))/(Skills[0].Active?1.6f:1);
            if(IsWeedy&&Skills[1].Active)interval*=3.2f;
            AttackTimer=interval;attackPose=.45f;
            string animation=IsSilverAsh&&Skills[2].Active?"Skill":IsEyja&&Skills[2].Active?"Skill_Loop":IsWeedy&&Skills[1].Active?"Skill_2_Attack":"Attack";
            Model.Play(animation,false,true);
            float atk=AttackStat;DamageKind kind=Kind;int hits=1,maxTargets=1;bool empowered=false;
            if(Skills[0].Ready&&!IsEyja) {Skills[0].Use();empowered=true;}
            if(IsSilverAsh) {
                if(empowered)atk*=2.9f;
                if(Skills[2].Active)maxTargets=6;
            } else if(IsExusiai) {
                if(Skills[2].Active){hits=5;atk*=1.1f*(empowered?1.45f:1);}
                else if(Skills[1].Active){hits=4;atk*=1.25f*(empowered?1.45f:1);}
                else if(empowered){hits=3;atk*=1.45f;}
            } else if(IsEyja) { if(Skills[2].Active)maxTargets=6; }
            else { maxTargets=2;if(empowered)atk*=1.5f; }
            var targets=Game.I.Targets(transform.position,Facing,Range,IsSilverAsh&&Skills[2].Active?3:1.9f,IsSilverAsh);
            if(targets.Count>0)GetComponent<OperatorVoice>().Play("attack");
            bool melee=IsSilverAsh||IsWeedy&&!Skills[1].Active;
            if(melee) {
                Effects.I.OperatorSlash(transform.position,Facing,Range,System.Array.IndexOf(Game.I.Data.operators,Def),Skills[2].Active?2:0,empowered);
                foreach(var barrel in FindObjectsOfType<ExplosiveBarrel>()) {
                    Vector2 delta=barrel.transform.position-transform.position;
                    if(delta.x*Facing>=0&&Mathf.Abs(delta.x)<Range&&Mathf.Abs(delta.y)<1.6f)barrel.Detonate();
                }
                int n=0;
                foreach(var enemy in targets) {
                    if(n++>=maxTargets)break;
                    float strength=IsSilverAsh&&!Skills[2].Active&&Vector2.Distance(transform.position,enemy.transform.position)>2? .8f:1;
                    enemy.Hit(atk*strength,kind);
                    if(IsWeedy&&empowered)enemy.Push(Facing,2,1.2f);
                }
                if(targets.Count>0)Effects.I.Sound(180);
            } else {
                bool ignite=IsEyja&&!Skills[2].Active&&Skills[1].Ready;
                // Auto 'next attack' skills retain charges until an attack has a target.
                if(ignite&&targets.Count>0){Skills[1].Use();atk*=3.7f;}
                int style=System.Array.IndexOf(Game.I.Data.operators,Def)*10+(Skills[2].Active?3:Skills[1].Active||ignite?2:empowered?1:0);
                int n=Mathf.Min(maxTargets,targets.Count);
                for(int i=0;i<Mathf.Max(1,n);i++) {
                    var target=targets.Count>i?targets[i]:null;
                    Vector2 dir=target?((Vector2)target.transform.position-(Vector2)transform.position).normalized:Vector2.right*Facing;
                    if(IsExusiai)StartCoroutine(FireVolley(dir,hits,atk,kind,style));
                    else Projectile.Spawn((Vector2)transform.position+dir*.45f+Vector2.up*.15f,dir,14,atk,kind,true,Range,ignite?1.7f:IsWeedy?1.6f:0,IsWeedy?(empowered?2:1):0,0,ignite,IsWeedy&&empowered?1.2f:0,style);
                }
                Effects.I.Sound(IsExusiai?520:330);
            }
            // Attack recovery is per basic attack, independent of burst bullet count.
            for(int i=0;i<Skills.Length;i++)if(i!=0||!empowered)Skills[i].Attack();
        }
        IEnumerator FireVolley(Vector2 dir,int hits,float atk,DamageKind kind,int style) {
            for(int j=0;j<hits;j++) {
                if(!Living)yield break;
                Projectile.Spawn((Vector2)transform.position+dir*.65f+Vector2.up*.08f,dir,36,atk,kind,true,Range,0,0,0,false,0,style);
                if(j+1<hits)yield return new WaitForSeconds(.045f);
            }
        }
        public void TakeDamage(float raw,DamageKind kind) {
            if(!Living||Invulnerable>0)return;
            float damage=CombatRules.Damage(raw,Defense,Def.resistance,kind);Hp=Mathf.Max(0,Hp-damage);
            ResolveBlazeSurvival();
            Effects.I.NumberAt(transform.position,damage,kind);Invulnerable=.25f;heal=0;
            if(damage>0){Effects.I.Burst(transform.position,new Color(.9f,.22f,.25f),15);Game.I.Shake(.13f);Effects.I.Sound(100);}
            if(!Living){Model.Play("Die",false,true);Game.I.Die();}
        }
        public void Restore() {Hp=MaxHp;Flasks=3;Effects.I.Burst(transform.position,World.Teal,24);}
        public void ApplyRelic(int relic) {
            if(relic==0)RunAttack+=.15f;
            if(relic==1){float hp=Def.hp*(IsExusiai?1.1f:1)*.2f;MaxHp+=hp;Hp=Mathf.Min(MaxHp,Hp+hp);}
            if(relic==2)SpRate+=.25f;
            if(relic==3)DodgeReduction+=.12f;
            if(relic==4)KillHeal+=.03f;
            if(relic==5){FlaskBonus+=.2f;Flasks=3;}
        }
        // Auto timed skills enter here so manual UI never forces an auto skill.
        public void AutoSkills() {
            if(Identity==OperatorIdentity.Blaze&&Skills[1].Ready)Activate(1);
            if(IsEyja&&Skills[0].Ready)Activate(0);
            if(IsExusiai&&Skills[2].Ready&&!Skills[1].Active)Activate(2);
            if(IsWeedy&&Skills[1].Ready)Activate(1);
        }
        void LateUpdate(){if(Living&&Game.I.Mode==GameMode.Playing)AutoSkills();}
    }
}
