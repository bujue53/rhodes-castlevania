using UnityEngine;

namespace Rhodes {
    public sealed class Projectile : MonoBehaviour {
        Vector2 direction;float speed,damage,remaining,area,push,rupture,stun;bool friendly,ignite;
        DamageKind kind;
        public int VisualStyle {get;private set;}=-1;float trailTimer,age;Vector3 visualSize;
        public float ArmorBreak,Bind,Silence;public bool CeobeTalent,Targeted;public EnemyController Target;
        public static Projectile Spawn(Vector2 origin,Vector2 direction,float speed,float damage,DamageKind kind,bool friendly,float range,float area=0,float push=0,float rupture=0,bool ignite=false,float stun=0,int visualStyle=-1) {
            Color c=kind==DamageKind.Arts?new Color(1,.44f,.22f):friendly?World.Gold:new Color(1,.25f,.3f);
            if(rupture>0||push>0)c=World.Teal;
            Vector2 size=new Vector2(kind==DamageKind.Arts?.35f:.45f,kind==DamageKind.Arts?.25f:.065f);Sprite sprite=kind==DamageKind.Arts?World.Glow:World.Pixel;
            if(visualStyle>=0) {
                int op=visualStyle/10,tier=visualStyle%10;c=Effects.I.Accent(op);
                if(op==1){float length=tier>0?.8f:.65f;size=new Vector2(length,length*190/520);sprite=DungeonArt.Projectile(visualStyle);c=Color.white;Effects.I.GunMuzzle(origin,direction,tier);}
                if(op==2){size=Vector2.one*(tier==2?1.5f:tier==3?1.25f:1.05f);sprite=DungeonArt.Projectile(visualStyle);c=Color.white;}
                if(op==5||op==6){sprite=OperatorWeaponArt.Load(visualStyle);size=new Vector2(op==5?(tier==3?1.7f:1.2f):tier==3?1.6f:1.15f,(op==5?.45f:.7f));c=Color.white;}
                if(op==3){size=new Vector2(tier==3?2.3f:1,tier==3?1.2f:.7f);sprite=World.Ring;}
                if(op==3)Effects.I.Flash(origin,c,tier>0?1.25f:.5f);
            }
            var go=World.Box("弹道 / "+visualStyle,origin,size,c,20,null,sprite);
            go.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
            var p=go.AddComponent<Projectile>();p.direction=direction;p.speed=speed;p.damage=damage;p.kind=kind;p.friendly=friendly;p.remaining=range;p.area=area;p.push=push;p.rupture=rupture;p.ignite=ignite;p.stun=stun;
            p.VisualStyle=visualStyle;p.visualSize=go.transform.localScale;return p;
        }
        void Update() {
            if(Game.I.Mode!=GameMode.Playing)return;
            if(Targeted) {
                if(!Target||Target.Dead){Destroy(gameObject);return;}
                direction=((Vector2)Target.transform.position-(Vector2)transform.position).normalized;
                transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
            }
            age+=Time.deltaTime;
            if(VisualStyle/10==2&&VisualStyle>=0)transform.localScale=new Vector3(visualSize.x,visualSize.y*(1+Mathf.Sin(age*35)*.06f),1);
            trailTimer-=Time.deltaTime;if(VisualStyle>=0&&trailTimer<=0){trailTimer=.035f;Effects.I.Trail(transform.position,direction,VisualStyle);}
            float step=speed*Time.deltaTime;
            int layer=friendly?9:8;
            var hits=Physics2D.CircleCastAll(transform.position,.14f,direction,step,(1<<layer)|(1<<6)|(friendly?1<<11:0));
            foreach(var hit in hits) {
                if(hit.collider.gameObject.layer==6){if(VisualStyle>=0)Effects.I.Impact(hit.point,VisualStyle,0);Destroy(gameObject);return;}
                if(hit.collider.gameObject.layer==11){hit.collider.GetComponent<ExplosiveBarrel>().Detonate();Destroy(gameObject);return;}
                if(friendly) {
                    var enemy=hit.collider.GetComponent<EnemyController>();
                    if(!enemy||enemy.Dead||!enemy.Revealed||Targeted&&enemy!=Target)continue;
                    Impact(enemy,hit.point);return;
                }
                var player=hit.collider.GetComponent<PlayerController>();
                if(player){player.TakeDamage(damage,kind);Effects.I.Burst(hit.point,new Color(1,.4f,.2f),6);Destroy(gameObject);return;}
            }
            transform.position+=(Vector3)(direction*step);remaining-=step;
            if(remaining<=0)Destroy(gameObject);
        }
        void Impact(EnemyController primary,Vector2 point) {
            if(VisualStyle>=0)Effects.I.Impact(point,VisualStyle,area);
            if(area>0) {
                foreach(var enemy in Game.I.Enemies) {
                    if(!enemy||enemy.Dead||Vector2.Distance(enemy.transform.position,primary.transform.position)>area)continue;
                    enemy.Hit(damage*(ignite&&enemy!=primary?.5f:1),kind);
                    if(ignite)enemy.ResDebuff=6;
                    if(push>0)enemy.Push(direction.x>=0?1:-1,push,stun);
                    if(rupture>0)enemy.Rupture=rupture;
                }
                Effects.I.Flash(point,kind==DamageKind.Arts?new Color(1,.4f,.2f):World.Teal,area*2);
            } else {
                if(ArmorBreak>0)primary.ArmorBreak=Mathf.Max(primary.ArmorBreak,ArmorBreak);
                primary.Bind=Mathf.Max(primary.Bind,Bind);primary.Silence=Mathf.Max(primary.Silence,Silence);
                float extra=CeobeTalent?OperatorRules.CeobeBonus(primary.EffectiveDefense):0;
                primary.Hit(damage,kind);if(extra>0&&!primary.Dead)primary.Hit(extra,DamageKind.Arts);if(push>0)primary.Push(direction.x>=0?1:-1,push,stun);}
            Destroy(gameObject);
        }
    }
}
