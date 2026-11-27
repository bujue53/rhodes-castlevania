using UnityEngine;
namespace Rhodes {
    public sealed partial class PlayerController {
        public OperatorIdentity Identity=>OperatorRules.Identify(Def.id);
        bool IsSilverAsh=>Identity==OperatorIdentity.SilverAsh;
        bool IsExusiai=>Identity==OperatorIdentity.Exusiai;
        bool IsEyja=>Identity==OperatorIdentity.Eyjafjalla;
        bool IsWeedy=>Identity==OperatorIdentity.Weedy;
        bool IsNewOperator=>Identity==OperatorIdentity.Blaze||Identity==OperatorIdentity.Schwarz||Identity==OperatorIdentity.Ceobe;
        float deployed,lastStandLock;int blazePulse;bool blazeDetonated;
        public int BlazeCuts {get;private set;}public int BlazeBursts {get;private set;}public bool LastStandUsed {get;private set;}
        public bool StatusResistance=>Identity==OperatorIdentity.Blaze&&deployed>=15;
        public float StatusDuration(float duration)=>duration*(StatusResistance?.5f:1);
        float BlazeRamp=>Skills[2].Active?OperatorRules.BlazeRamp(8-Mathf.Clamp(Mathf.Floor(Skills[2].Def.duration-Skills[2].Remaining)-1,0,8),8):0;
        float NewAttackStat {
            get {
                float bonus=Identity==OperatorIdentity.Ceobe?.08f:0;
                if(Identity==OperatorIdentity.Blaze)bonus+=(Skills[1].Active?Skills[1].Def.Value("atk"):0)+BlazeRamp;
                else if(Identity==OperatorIdentity.Schwarz)bonus+=Skills[2].Active?Skills[2].Def.Value("atk"):Skills[1].Active?Skills[1].Def.Value("atk"):0;
                else if(Skills[2].Active)bonus+=Skills[2].Def.Value("atk");
                return Def.attack*(1+bonus)*(1+RunAttack);
            }
        }
        float NewDefense=>Def.defense*(1+(Identity==OperatorIdentity.Blaze?(Skills[1].Active?Skills[1].Def.Value("def"):0)+BlazeRamp:0));
        DamageKind NewKind=>Identity==OperatorIdentity.Ceobe&&!Skills[2].Active?DamageKind.Arts:DamageKind.Physical;
        float NewRange=>Identity==OperatorIdentity.Blaze?(Skills[1].Active?4.2f:2.2f):Identity==OperatorIdentity.Schwarz?(Skills[2].Active?8:6):Skills[2].Active?10:7;
        void UpdateNewOperator(float dt,bool wasBlazeSkill) {
            if(!IsNewOperator)return;
            deployed+=dt;lastStandLock=Mathf.Max(0,lastStandLock-dt);
            if(wasBlazeSkill) {
                float elapsed=Skills[2].Def.duration-Skills[2].Remaining;
                while(blazePulse<Mathf.Min(8,Mathf.FloorToInt(elapsed))) {
                    blazePulse++;BlazeCuts++;
                    foreach(var e in Game.I.Targets(transform.position,Facing,2.2f,1.8f,false))e.Hit(AttackStat,DamageKind.Physical);
                    Effects.I.BlazeCut(transform.position,Facing,true,false);
                }
                if(elapsed>=9&&!blazeDetonated) {
                    blazeDetonated=true;BlazeBursts++;
                    Hp=Mathf.Max(1,Hp-MaxHp*Skills[2].Def.Value("hp_ratio",.25f));ResolveBlazeSurvival();
                    float final=Def.attack*(1+(Skills[1].Active?Skills[1].Def.Value("atk"):0)+.8f)*(1+RunAttack)*Skills[2].Def.Value("damage_by_atk_scale",4);
                    foreach(var e in Game.I.Targets(transform.position,Facing,4.2f,3,false))e.Hit(final,DamageKind.Physical);
                    Effects.I.BlazeCut(transform.position,Facing,true,true);Game.I.Shake(.18f);
                }
            }
        }

        void ResolveBlazeSurvival() {
            if(Identity!=OperatorIdentity.Blaze)return;
            if(!LastStandUsed&&Hp<=MaxHp*.25f) {
                LastStandUsed=true;Hp=Mathf.Min(MaxHp,Hp+MaxHp*.5f);lastStandLock=6;
                Effects.I.Ripple(transform.position,World.Gold,3,.7f);Game.I.Toast("紧急除颤 · 生命回复，6秒内不低于50%");
            }
            if(lastStandLock>0)Hp=Mathf.Max(Hp,MaxHp*.5f);
        }
        void ActivateNew(int index) {
            if(index==0)return; // All three S1 slots modify the next valid basic attack.
            if(Identity!=OperatorIdentity.Blaze&&((index==1&&Skills[2].Active)||(index==2&&Skills[1].Active)))return;
            var s=Skills[index];if(!s.Use(Identity==OperatorIdentity.Blaze&&index==1))return;
            Game.I.Toast(s.Def.name+" / 已发动");GetComponent<OperatorVoice>().Play("skill",true);
            if(Identity==OperatorIdentity.Blaze&&index==2){blazePulse=0;blazeDetonated=false;}
            Effects.I.Cast(transform.position,(int)Identity,index);
            string animation=Identity==OperatorIdentity.Blaze?(index==1?"Skill_1_Begin":"Skill_2_Begin"):Identity==OperatorIdentity.Schwarz?"Skill_Begin":index==1?"Skill_2_Begin":"Skill_3";
            Model.Play(animation,false,true);attackPose=.45f;
        }
        string NewIdleAnimation=>Identity==OperatorIdentity.Blaze?(Skills[2].Active?"Skill_2_Loop":Skills[1].Active?"Skill_1_Idle":"Idle"):Identity==OperatorIdentity.Schwarz&&(Skills[1].Active||Skills[2].Active)?"Skill_Idle":Identity==OperatorIdentity.Ceobe&&Skills[1].Active?"Skill_2_Idle":"Idle";
        void AttackNew() {
            bool blaze=Identity==OperatorIdentity.Blaze,schwarz=Identity==OperatorIdentity.Schwarz;
            if(blaze&&Skills[2].Active){AttackTimer=.1f;return;}
            var targets=Game.I.Targets(transform.position,Facing,Range,schwarz&&Skills[2].Active?.55f:1.9f,false);
            if(Identity==OperatorIdentity.Ceobe&&Skills[1].Active)targets.Sort((a,b)=>b.EffectiveDefense.CompareTo(a.EffectiveDefense));
            if(Identity==OperatorIdentity.Ceobe&&Skills[2].Active)targets.Sort((a,b)=>a.EffectiveDefense.CompareTo(b.EffectiveDefense));
            bool empowered=Skills[0].Ready&&targets.Count>0;if(empowered)Skills[0].Use();
            float atk=AttackStat*(empowered?Skills[0].Def.Value("atk_scale",1):1);
            AttackTimer=blaze?Def.interval:schwarz?OperatorRules.SchwarzInterval(Def.interval,Skills[2].Active):OperatorRules.CeobeInterval(Def.interval,Skills[1].Active);
            attackPose=.35f;Model.Play(blaze&&Skills[1].Active?"Skill_1":schwarz?(Skills[1].Active||Skills[2].Active?"Skill_Loop":"Attack_Loop"):Skills[2].Active?"Skill_3":Skills[1].Active?"Skill_2_Loop":empowered?"Skill_1":"Attack",false,true);
            if(targets.Count>0)GetComponent<OperatorVoice>().Play("attack");
            if(blaze) {
                Effects.I.BlazeCut(transform.position,Facing,Skills[1].Active||Skills[2].Active,empowered);
                for(int i=0;i<Mathf.Min(3,targets.Count);i++)targets[i].Hit(atk,DamageKind.Physical);
                foreach(var b in FindObjectsOfType<ExplosiveBarrel>()) {
                    Vector2 delta=b.transform.position-transform.position;
                    if(delta.x*Facing>=0&&Mathf.Abs(delta.x)<Range&&Mathf.Abs(delta.y)<1.6f)b.Detonate();
                }
            } else {
                bool critical=schwarz&&OperatorRules.SchwarzCritical(empowered,Skills[1].Active,Skills[2].Active,Random.value);
                if(critical)atk*=1.6f;
                var target=targets.Count>0?targets[0]:null;
                Vector2 dir=schwarz&&Skills[2].Active||!target?Vector2.right*Facing:((Vector2)target.transform.position-(Vector2)transform.position).normalized;
                int tier=Skills[2].Active?3:Skills[1].Active?2:empowered?1:0;
                var shot=Projectile.Spawn((Vector2)transform.position+dir*.5f,dir,schwarz?40:17,atk,Kind,true,Range,0,0,0,false,0,(schwarz?50:60)+tier);
                shot.Targeted=Identity==OperatorIdentity.Ceobe&&target;shot.Target=target;
                shot.ArmorBreak=critical?5:0;shot.Bind=Identity==OperatorIdentity.Ceobe&&empowered?Skills[0].Def.Value("duration",3):0;
                shot.Silence=Identity==OperatorIdentity.Ceobe&&Skills[2].Active?Skills[2].Def.Value("attack@silence",5):0;shot.CeobeTalent=Identity==OperatorIdentity.Ceobe;
            }
            for(int i=0;i<Skills.Length;i++)if(i!=0||!empowered)Skills[i].Attack();
        }
    }
}
