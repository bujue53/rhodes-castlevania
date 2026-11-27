using UnityEngine;

namespace Rhodes {
    public sealed class EnemyController : MonoBehaviour {
        public EnemyDef Def;public float Hp;public int Room;public bool BlocksExit=true;
        public Rigidbody2D Body;public PrtsModel Model;
        public bool Dead=>Hp<=0;
        public bool Revealed;
        public float Tell,Stun,ResDebuff,Rupture;
        public float ArmorBreak,Bind,Silence;
        public float EffectiveDefense=>Def.defense*(ArmorBreak>0?.8f:1);
        float cooldown=1,knockTimer,knockVelocity,attackPose,armorNotice;
        Vector2 previous;
        int facing=-1;
        public void Setup(EnemyDef def,int room,bool champion=false) {
            Def=def;Hp=def.hp;Room=room;gameObject.layer=9;
            Body=gameObject.AddComponent<Rigidbody2D>();Body.gravityScale=3.5f;Body.freezeRotation=true;Body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            var col=gameObject.AddComponent<BoxCollider2D>();col.size=new Vector2(champion?.9f:.7f,champion?2:1.7f);
            col.sharedMaterial=new PhysicsMaterial2D("Enemy friction"){friction=0};
            var visual=new GameObject("PRTS · "+def.name);visual.transform.SetParent(transform,false);visual.transform.localPosition=Vector3.down*.85f;
            Model=visual.AddComponent<PrtsModel>();Model.Setup(def.id,champion?2.9f:2.15f);
            previous=transform.position;
        }
        void Update() {
            if(Dead||Game.I.Mode!=GameMode.Playing)return;
            float dt=Time.deltaTime;ArmorBreak=Mathf.Max(0,ArmorBreak-dt);Bind=Mathf.Max(0,Bind-dt);Silence=Mathf.Max(0,Silence-dt);cooldown-=dt;Stun=Mathf.Max(0,Stun-dt);ResDebuff=Mathf.Max(0,ResDebuff-dt);attackPose-=dt;armorNotice-=dt;
            var player=Game.I.Player;if(!player||!player.Living)return;
            Vector2 delta=player.transform.position-transform.position;
            facing=delta.x>=0?1:-1;Model.Facing=facing;
            Revealed=!Def.invisible||delta.magnitude<1.8f||player.Identity==OperatorIdentity.SilverAsh&&Mathf.Abs(delta.x)<player.Range&&Mathf.Abs(delta.y)<3;
            Model.Tint=Def.invisible&&!Revealed?new Color(.45f,.65f,.7f,.22f):Stun>0?new Color(.5f,.9f,1):Color.white;
            if(Rupture>0) {
                Rupture-=dt;float distance=Vector2.Distance(previous,transform.position);
                if(distance>0&&distance<8)Hit(distance*.5f*1200,DamageKind.True,false);
            }
            previous=transform.position;
            if(Stun>0){Tell=0;return;}
            if(Tell>0) {
                Tell-=dt;
                if(Tell<=0) {
                    Model.Play("Attack",false,true);attackPose=.5f;cooldown=Def.interval;
                    if(Def.ranged)Projectile.Spawn((Vector2)transform.position+Vector2.up*.2f,delta.normalized,Def.arts?7:10,Def.attack,Def.arts?DamageKind.Arts:DamageKind.Physical,false,12);
                    else if(Mathf.Abs(delta.x)<1.8f&&Mathf.Abs(delta.y)<1.8f)player.TakeDamage(Def.attack,DamageKind.Physical);
                    Effects.I.Slash(transform.position,facing,Def.ranged?.6f:1.5f,new Color(1,.35f,.28f));
                }
                return;
            }
            if(cooldown<=0&&Mathf.Abs(delta.x)<(Def.ranged?9:1.4f)&&Mathf.Abs(delta.y)<(Def.ranged?4:1.7f))Tell=Def.ranged?.7f:.48f;
            if(attackPose<=0)Model.Play(Mathf.Abs(Body.velocity.x)>.1f?"Move":"Idle");
        }
        void FixedUpdate() {
            if(Dead||Game.I.Mode!=GameMode.Playing)return;
            if(knockTimer>0){knockTimer-=Time.fixedDeltaTime;Body.velocity=new Vector2(knockVelocity,Body.velocity.y);return;}
            if(Stun>0||Tell>0||Bind>0){Body.velocity=new Vector2(0,Body.velocity.y);return;}
            var p=Game.I.Player;if(!p)return;
            Vector2 delta=p.transform.position-transform.position;
            bool chase=Mathf.Abs(delta.x)<13&&Mathf.Abs(delta.x)>(Def.ranged?6:1.1f)&&Mathf.Abs(delta.y)<1.8f;
            // Do not walk off elevated patrol platforms or across sealed room gates.
            bool floor=Physics2D.Raycast((Vector2)transform.position+Vector2.right*facing*.8f,Vector2.down,1.5f,(1<<6)|(1<<7));
            Body.velocity=new Vector2(chase&&floor?facing*Def.speed*1.8f:0,Body.velocity.y);
            if(transform.position.y< -13){Body.position=new Vector2(Mathf.Clamp(transform.position.x,-3,138),.95f);Body.velocity=Vector2.zero;}
        }
        public void Hit(float raw,DamageKind kind,bool feedback=true) {
            if(Dead)return;
            float damage=CombatRules.Damage(raw,EffectiveDefense,Def.resistance*(ResDebuff>0?.75f:1),kind);
            Hp=Mathf.Max(0,Hp-damage);
            if(feedback){
                if(damage<.01f&&kind==DamageKind.Physical){if(armorNotice<=0){Effects.I.ArmorAt(transform.position,raw,EffectiveDefense);armorNotice=.75f;}}
                else Effects.I.NumberAt(transform.position,damage,kind);
                Effects.I.Burst(transform.position,kind==DamageKind.Arts?new Color(1,.5f,.35f):World.Gold,8);
            }
            if(Dead) {
                Game.I.Killed(this);Effects.I.Burst(transform.position,World.Teal,20);Body.simulated=false;
                GetComponent<Collider2D>().enabled=false;Model.Play("Die",false,true);Destroy(gameObject,.65f);
            }
        }
        public void Push(int direction,float force,float stun=0) {
            // One Arknights tile is two Unity world units. Weights reduce push.
            float level=force-Def.weight;
            float speed=level>=1?13:level>=0?8:level>=-1?4:level>=-2?1.3f:0;
            knockVelocity=direction*speed;knockTimer=.4f;Stun=Mathf.Max(Stun,stun);
        }
    }
    public sealed class WaterCannon : MonoBehaviour {
        PlayerController owner;PrtsModel model;float life=20,attack,spTimer;
        public void Setup(PlayerController p) {
            owner=p;model=gameObject.AddComponent<PrtsModel>();model.Setup("token_10009_weedy_cannon",1.25f,9);
            // Setup scales the root, but the summon position remains in world units.
        }
        void Update() {
            if(Game.I.Mode!=GameMode.Playing)return;
            life-=Time.deltaTime;attack-=Time.deltaTime;spTimer+=Time.deltaTime;
            if(life<=0||!owner){Destroy(gameObject);return;}
            if(spTimer>=3) {
                spTimer-=3;
                if(Vector2.Distance(transform.position,owner.transform.position)<8)foreach(var s in owner.Skills)s.Gain(1);
            }
            model.Facing=owner.Facing;
            var targets=Game.I.Targets(transform.position+Vector3.up*.7f,owner.Facing,6,2,true);
            if(attack<=0&&targets.Count>0) {
                attack=2.4f;model.Play("Attack",false,true);
                Projectile.Spawn((Vector2)transform.position+Vector2.up*.7f,((Vector2)targets[0].transform.position-(Vector2)transform.position-Vector2.up*.7f).normalized,13,585,DamageKind.Physical,true,6,0,1);
            }
        }
        public void Nitrogen(){owner.FireNitrogen((Vector2)transform.position+Vector2.up*.7f);model.Play("Attack",false,true);}
    }
}
