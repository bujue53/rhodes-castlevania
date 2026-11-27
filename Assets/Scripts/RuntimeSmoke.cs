using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Rhodes {
    // Opt-in executable acceptance run. Normal launches never simulate input.
    public sealed class RuntimeSmoke : MonoBehaviour {
        int errors;
        void OnEnable(){Application.logMessageReceived+=Log;}
        void OnDisable(){Application.logMessageReceived-=Log;}
        void Log(string message,string trace,LogType type){if(type==LogType.Exception||type==LogType.Error)errors++;}
        void Check(bool condition,string name){if(!condition)Debug.LogError("SMOKE_FAIL "+name);else Debug.Log("SMOKE_PASS "+name);}
        IEnumerator Start() {
            bool capture=Array.IndexOf(Environment.GetCommandLineArgs(),"--skip-capture")<0;
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../QA"));Directory.CreateDirectory(folder);
            yield return new WaitForSecondsRealtime(2);
            if(capture)ScreenCapture.CaptureScreenshot(Path.Combine(folder,"01-selection.png"));
            yield return new WaitForSecondsRealtime(.5f);
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--traversal-only")>=0) {
                yield return TraversalAcceptance(capture,folder);
                File.WriteAllText(Path.Combine(folder,"traversal-result.txt"),errors==0?"PASS: wall and room traversal acceptance.":"FAIL: "+errors+" errors.");
                Application.Quit(errors==0?0:1);yield break;
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--art-review")>=0) {
                yield return PresentationAcceptance(folder);
                File.WriteAllText(Path.Combine(folder,"art-review-result.txt"),errors==0?"PASS: presentation captures completed without errors.":"FAIL: "+errors+" errors.");
                Application.Quit(errors==0?0:1);yield break;
            }
            var g=Game.I;g.Selected=0;g.StartFixture();var p=g.Player;p.TestControl=true;
            yield return new WaitForSeconds(.5f);
            p.Invulnerable=0;float originalHp=p.Hp;p.TakeDamage(500,DamageKind.Physical);
            Check(Mathf.Abs(p.Hp-(originalHp-103))<.1f,"incoming physical defense");
            p.Invulnerable=0;originalHp=p.Hp;p.TakeDamage(200,DamageKind.Arts);
            Check(Mathf.Abs(p.Hp-(originalHp-180))<.1f,"incoming arts resistance");
            originalHp=p.Hp;p.TakeDamage(1000,DamageKind.True);Check(Mathf.Abs(p.Hp-originalHp)<.1f,"invulnerability rejects damage");
            p.Hp=p.MaxHp*.2f;p.TestDrink=true;
            yield return new WaitForSeconds(.3f);Check(Mathf.Abs(p.Hp-p.MaxHp*.2f)<1,"flask healing has windup");
            yield return new WaitForSeconds(.5f);Check(Mathf.Abs(p.Hp-p.MaxHp*.8f)<1&&p.Flasks==2,"flask restores sixty percent and consumes charge");
            p.TestDrink=true;yield return new WaitForSeconds(.2f);p.Invulnerable=0;p.TakeDamage(100,DamageKind.True);originalHp=p.Hp;
            yield return new WaitForSeconds(.6f);Check(Mathf.Abs(p.Hp-originalHp)<1,"incoming hit interrupts flask");p.Restore();
            Check(p.Grounded,"floor collision");float start=p.transform.position.x;
            p.TestX=1;yield return new WaitForSeconds(.45f);p.TestX=0;
            Check(p.transform.position.x>start+1,"horizontal movement");
            p.TestJump=true;p.TestJumpHeld=true;yield return new WaitForSeconds(.18f);Check(p.transform.position.y>1.8f,"jump impulse");p.TestJumpHeld=false;
            yield return new WaitForSeconds(.85f);
            p.TestDodge=true;yield return new WaitForSeconds(.05f);Check(p.Invulnerable>0,"dodge invulnerability");
            yield return new WaitForSeconds(.45f);
            p.TestCrouch=true;yield return new WaitForSeconds(.15f);Check(p.Crouching&&p.Collider.size.y<1,"crouch collider");p.TestCrouch=false;
            yield return Place(p,new Vector2(20,6.55f));
            Check(p.Grounded,"one-way platform landing");p.TestDrop=true;yield return new WaitForSeconds(.65f);Check(p.transform.position.y<3,"drop through marked platform");
            yield return Place(p,new Vector2(19.3f,.95f));p.TestY=1;
            yield return new WaitForSeconds(.3f);Check(p.Climbing&&p.transform.position.y>2,"W ladder climb");
            Check(Mathf.Abs(p.Body.position.x-20)<.05f,"ladder snaps from forgiving entry radius");
            p.TestX=1;yield return new WaitForSeconds(.15f);Check(p.Climbing,"diagonal climb retains ladder");
            p.TestX=0;p.TestY=0;
            // Wait for the release to reach Update before measuring a stationary ladder hold.
            yield return null;yield return new WaitForFixedUpdate();float beforeStop=p.Body.position.y;yield return new WaitForSeconds(.15f);
            Check(p.Climbing&&Mathf.Abs(p.Body.position.y-beforeStop)<.08f,"ladder release holds position");
            p.TestY=1;p.TestX=1;p.TestJumpHeld=true;p.TestJump=true;
            yield return new WaitForSeconds(.1f);Check(!p.Climbing&&p.Body.velocity.y>7,"jump from ladder has upward impulse");
            Check(p.AirJumps==1,"ladder jump preserves air jump");
            p.TestJumpHeld=false;yield return Place(p,new Vector2(20,.95f));p.TestY=1;
            yield return new WaitForSeconds(1.1f);Check(!p.Climbing&&p.Grounded&&Mathf.Abs(p.Body.position.y-6.45f)<.15f,"ladder top exits onto platform automatically");
            yield return new WaitForSeconds(.25f);Check(!p.Climbing,"holding up at ladder top does not regrab");
            p.TestY=-1;yield return new WaitForSeconds(.3f);Check(p.Climbing&&p.Body.position.y<5.7f,"down from top passes one-way platform");
            yield return new WaitForSeconds(.9f);Check(!p.Climbing&&p.Grounded&&p.Body.position.y<1.1f,"ladder bottom exits onto floor");
            for(int i=1;i<g.World.Ladders.Count;i++) {
                var l=g.World.Ladders[i];yield return Place(p,new Vector2(l.x,l.y+.95f));p.TestY=1;
                yield return new WaitForSeconds((l.z-l.y)/PlayerController.ClimbSpeed+.5f);
                Check(!p.Climbing&&p.Grounded&&Mathf.Abs(p.Body.position.y-(l.z+.85f))<.18f,"ladder "+i+" reaches upper landing");
                p.TestY=-1;yield return new WaitForSeconds((l.z-l.y)/PlayerController.ClimbSpeed+.5f);
                Check(!p.Climbing&&p.Grounded&&Mathf.Abs(p.Body.position.y-(l.y+.85f))<.18f,"ladder "+i+" reaches lower landing");
            }
            yield return Place(p,new Vector2(20,.95f));p.TestY=1;yield return new WaitForSeconds(.2f);p.TestY=0;p.TestX=1;
            yield return new WaitForSeconds(.1f);Check(!p.Climbing&&p.Body.velocity.x>4,"sideways dismount retains momentum");
            yield return Place(p,new Vector2(20,.95f));p.TestY=1;yield return new WaitForSeconds(.2f);p.TestDodge=true;
            yield return new WaitForSeconds(.06f);Check(!p.Climbing&&p.Invulnerable>0,"dodge cancels ladder immediately");
            yield return new WaitForSeconds(.4f);yield return Place(p,new Vector2(18,.95f));
            p.TestJumpHeld=true;p.TestJump=true;yield return new WaitForSeconds(.22f);float firstHeight=p.Body.position.y;
            p.TestJump=true;yield return new WaitForSeconds(.08f);Check(p.AirJumps==0&&p.Body.velocity.y>8&&p.Body.position.y>firstHeight,"double jump adds responsive air impulse");
            p.TestJumpHeld=false;yield return Place(p,new Vector2(18,.95f));p.TestJump=true;
            yield return new WaitForSeconds(.3f);float shortJump=p.Body.position.y;
            yield return Place(p,new Vector2(18,.95f));p.TestJump=true;p.TestJumpHeld=true;
            yield return new WaitForSeconds(.3f);Check(p.Body.position.y>shortJump+.35f,"holding jump produces a higher arc");
            p.TestJumpHeld=false;yield return Place(p,new Vector2(18,1.7f));
            p.Body.position=new Vector2(18,1.7f);p.Body.velocity=new Vector2(0,-8);p.TestJump=true;p.TestJumpHeld=true;
            yield return new WaitForSeconds(.18f);Check(p.Body.velocity.y>3,"jump input buffers before landing");
            p.TestJumpHeld=false;yield return Place(p,new Vector2(23.2f,6.48f));
            p.Body.position=new Vector2(23.85f,6.48f);p.Body.velocity=new Vector2(5,0);yield return new WaitForFixedUpdate();p.TestJump=true;p.TestJumpHeld=true;
            yield return new WaitForSeconds(.08f);Check(p.Body.velocity.y>5&&p.AirJumps==1,"coyote jump uses ground jump after leaving edge");p.TestJumpHeld=false;
            yield return Place(p,new Vector2(77,.95f));p.TestX=1;
            yield return new WaitForSeconds(.65f);Check(p.transform.position.x<78.6f,"low tunnel blocks standing player");
            p.TestCrouch=true;yield return new WaitForSeconds(1.1f);p.TestX=0;
            Check(p.transform.position.x>81.8f,"crouching traverses low tunnel");p.TestCrouch=false;
            yield return Place(p,new Vector2(23,-3.05f));p.Hp=p.MaxHp*.5f;p.Flasks=1;
            // The fixture arrived directly on the supply, so recreate a fresh one.
            SupplyCache.Create(new LandmarkDef{x=23,y=-3.25f,label="test supply"},p.transform.parent);
            yield return new WaitForSeconds(.15f);Check(p.Hp>=p.MaxHp*.79f&&p.Flasks==2,"optional branch supply rewards exploration");
            yield return Place(p,new Vector2(18,.95f));p.Facing=1;
            g.Enemies[0].Body.position=new Vector2(21,.95f);g.Enemies[0].Body.velocity=Vector2.zero;
            yield return new WaitForSeconds(.5f);
            float hp=g.Enemies[0].Hp;p.Attack();yield return new WaitForSeconds(.3f);Check(g.Enemies[0].Hp<hp,"melee hit");
            p.Skills[2].Gain(999);p.UseSkill(2);Check(p.Skills[2].Active,"manual S3 activation");
            if(capture){p.Invulnerable=0;ScreenCapture.CaptureScreenshot(Path.Combine(folder,"02-combat.png"));}yield return new WaitForSeconds(.5f);
            g.SetMode(GameMode.Codex);yield return new WaitForSecondsRealtime(.2f);if(capture)ScreenCapture.CaptureScreenshot(Path.Combine(folder,"03-codex.png"));yield return new WaitForSecondsRealtime(.4f);
            g.SetMode(GameMode.Playing);
            if(capture) {
                g.SetMode(GameMode.Map);yield return new WaitForSecondsRealtime(.15f);ScreenCapture.CaptureScreenshot(Path.Combine(folder,"04-route-map.png"));yield return new WaitForSecondsRealtime(.3f);g.SetMode(GameMode.Playing);
                yield return Place(p,new Vector2(60,-2.05f));yield return new WaitForSeconds(.6f);p.Invulnerable=0;ScreenCapture.CaptureScreenshot(Path.Combine(folder,"05-reservoir.png"));yield return new WaitForSeconds(.25f);
                yield return Place(p,new Vector2(126,.95f));yield return new WaitForSeconds(.6f);p.Invulnerable=0;ScreenCapture.CaptureScreenshot(Path.Combine(folder,"06-belfry.png"));yield return new WaitForSeconds(.25f);
            }
            foreach(var e in g.Enemies)if(e&&!e.Dead&&e.Room==0&&e.BlocksExit)e.Hit(e.Hp,DamageKind.True);
            yield return new WaitForSeconds(.1f);Check(!g.World.Gates[0].activeSelf&&g.Alive(0)>0,"optional enemies do not force clearing side routes");
            for(int i=1;i<4;i++) {
                g.Selected=i;g.StartFixture();p=g.Player;p.TestControl=true;
                yield return new WaitForSeconds(.5f);
                if(i==1){p.Skills[2].Gain(999);yield return null;Check(p.Skills[2].Active,"Exusiai auto S3");}
                if(i==2){p.Skills[0].Gain(999);yield return null;Check(p.Skills[0].Active,"Eyjafjalla passive S1");}
                if(i==3){p.Skills[1].Gain(999);yield return null;Check(p.Skills[1].Permanent,"Weedy infinite auto S2");p.DeployCannon();Check(FindObjectOfType<WaterCannon>()!=null,"Weedy summon");}
                p.Body.position=new Vector2(18,.95f);p.Facing=1;g.Enemies[0].Body.position=new Vector2(21,.95f);yield return new WaitForSeconds(.2f);
                float before=g.Enemies[0].Hp;p.Attack();yield return new WaitForSeconds(.5f);Check(g.Enemies[0].Hp<before,"projectile hit class "+i);
            }
            g.Selected=2;g.StartFixture();p=g.Player;p.TestControl=true;
            yield return new WaitForSeconds(.4f);
            foreach(var e in g.Enemies)if(e)e.Hit(e.Hp,DamageKind.True);
            yield return new WaitForSeconds(.2f);Check(!g.World.Gates[0].activeSelf&&!g.World.Gates[1].activeSelf,"clear opens gates");
            p.Body.position=new Vector2(134,.95f);yield return new WaitForSecondsRealtime(.2f);Check(g.Mode==GameMode.Victory,"exit victory");
            g.StartFixture();p=g.Player;p.Invulnerable=0;p.TakeDamage(p.MaxHp*2,DamageKind.True);Check(g.Mode==GameMode.Dead,"death state");
            g.StartFixture();Check(g.Player.Hp>0&&g.Mode==GameMode.Playing,"restart loop");
            yield return NewRosterAcceptance(capture,folder);
            yield return GeneratedAcceptance(capture,folder);
            yield return ArmorAcceptance(capture,folder);
            yield return TraversalAcceptance(capture,folder);
            if(capture)yield return PresentationAcceptance(folder);
            g.Selection();yield return new WaitForSeconds(.2f);
            File.WriteAllText(Path.Combine(folder,"runtime-result.txt"),errors==0?"PASS: runtime acceptance completed without errors.":"FAIL: "+errors+" errors. See runtime log.");
            Debug.Log("RHODES_SMOKE_DONE errors="+errors);
            Application.Quit(errors==0?0:1);
        }
        IEnumerator NewRosterAcceptance(bool capture,string folder) {
            var g=Game.I;Check(g.Data.operators.Length==7&&g.Portraits.Length==7,"seven selectable operators have portraits");
            for(int index=4;index<7;index++) {
                g.Selected=index;g.StartFixture();var p=g.Player;p.TestControl=true;p.Invulnerable=999;
                foreach(var e in g.Enemies){e.Stun=999;e.Hp=100000;}
                yield return new WaitForSeconds(.2f);p.Body.position=new Vector2(18,.95f);p.Body.velocity=Vector2.zero;p.Facing=1;
                var target=g.Enemies[0];target.Def=JsonUtility.FromJson<EnemyDef>(JsonUtility.ToJson(target.Def));target.Def.defense=1000;
                target.Body.position=new Vector2(20,.95f);target.Body.velocity=Vector2.zero;target.Revealed=true;
                foreach(var e in g.Enemies)if(e!=target)e.Body.position=new Vector2(70,.95f);
                yield return new WaitForSeconds(.15f);
                Check(p.Identity==(OperatorIdentity)index,"independent operator identity "+p.Def.name);
                Check(Mathf.Abs(p.MaxHp-p.Def.hp)<.01f,"new operator does not inherit Exusiai HP talent "+index);
                if(index==4) {
                    target.Def.defense=0;float hp=target.Hp;p.Skills[0].Gain(2);p.Attack();
                    Check(target.Hp<hp-2000&&p.Skills[0].Uses==1,"Blaze S1 is 290 percent physical saw attack");
                    for(int n=1;n<=3;n++){g.Enemies[n].Body.position=new Vector2(18.7f+n*.4f,.95f);g.Enemies[n].Hp=100000;}
                    target.Body.position=new Vector2(20.15f,.95f);hp=target.Hp;yield return new WaitForFixedUpdate();p.Attack();
                    int struck=target.Hp<hp?1:0;for(int n=1;n<=3;n++)if(g.Enemies[n].Hp<100000)struck++;
                    Check(struck==3,"Blaze basic saw attack hits exactly three of four targets");
                    for(int n=1;n<=3;n++)g.Enemies[n].Body.position=new Vector2(70,.95f);
                    p.Skills[1].Gain(999);yield return null;yield return null;
                    Check(p.Skills[1].Permanent&&Mathf.Abs(p.Defense-p.Def.defense*1.35f)<.1f,"Blaze S2 permanent defense and attack stance");
                    p.Skills[2].Gain(999);p.UseSkill(2);float start=p.Hp;
                    yield return new WaitForSeconds(9.3f);
                    Check(p.BlazeCuts==8&&p.BlazeBursts==1,"Blaze S3 eight automatic cuts and one ninth-second burst");
                    Check(Mathf.Abs(p.Hp-(start-p.MaxHp*.25f))<.1f,"Blaze burst pays maximum HP cost before survival floor");
                    p.Invulnerable=0;p.TakeDamage(p.MaxHp*2,DamageKind.True);
                    Check(p.Living&&p.LastStandUsed&&p.Hp>=p.MaxHp*.5f,"Blaze fatal hit triggers once-only emergency defibrillator");
                    p.Invulnerable=0;p.TakeDamage(p.MaxHp,DamageKind.True);
                    Check(p.Hp>=p.MaxHp*.5f,"Blaze last stand enforces six-second HP floor");
                    p.Invulnerable=999;yield return new WaitForSeconds(6.1f);
                    Check(p.StatusResistance&&Mathf.Abs(p.StatusDuration(10)-5)<.01f,"Blaze gains status duration resistance after fifteen seconds");
                    p.Invulnerable=0;p.TakeDamage(p.MaxHp*2,DamageKind.True);
                    Check(!p.Living&&p.LastStandUsed,"Blaze emergency rescue cannot repeat after HP floor expires");
                } else if(index==5) {
                    Check(Mathf.Abs(p.AttackStat-840)<.1f,"Schwarz team attack talent needs another sniper");
                    p.Skills[2].Gain(999);p.UseSkill(2);yield return null;float hp=target.Hp;p.Attack();yield return new WaitForSeconds(.14f);
                    Check(target.ArmorBreak>4.5f&&Mathf.Abs(target.EffectiveDefense-800)<.1f,"Schwarz guaranteed S3 hit applies timed armor break");
                    Check(Mathf.Abs(hp-target.Hp-(840*2.8f*1.6f-800))<1,"Schwarz damage uses own attack bonus and triggering hit armor break");
                    Check(Mathf.Abs(p.AttackTimer-1.86f)<.15f,"Schwarz heavy shot interval is two seconds");
                    Check(!p.Skills[2].Def.automatic,"Schwarz S3 remains manual");
                } else {
                    Check(Mathf.Abs(p.AttackStat-667*1.08f)<.1f,"Ceobe isolation talent increases attack");
                    p.Skills[0].Gain(6);float hp=target.Hp;p.Attack();yield return new WaitForSeconds(.2f);
                    Check(target.Bind>2.5f,"Ceobe S1 applies three-second root");
                    Check(Mathf.Abs(hp-target.Hp-(667*1.08f*2.1f+400))<1,"Ceobe main arts plus target defense talent damage");
                    target.Stun=0;float rootX=target.Body.position.x;yield return new WaitForSeconds(.2f);
                    Check(target.Stun==0&&Mathf.Abs(target.Body.position.x-rootX)<.05f,"Ceobe root alone stops movement without stun");target.Stun=999;
                    p.Skills[1].Gain(999);p.UseSkill(1);yield return null;p.Attack();
                    Check(p.AttackTimer<.5f&&p.Skills[0].Uses==1,"Ceobe S2 has independent rapid interval and charged S1");
                    yield return new WaitForSeconds(.25f);
                    p.Skills[1].Remaining=0;p.Skills[2].Gain(999);p.UseSkill(2);yield return null;hp=target.Hp;p.Attack();yield return new WaitForSeconds(.2f);
                    Check(p.Kind==DamageKind.Physical&&target.Silence>4.5f,"Ceobe S3 switches to physical and applies silence");
                    Check(Mathf.Abs(hp-target.Hp-(667*3.18f-1000+400))<1,"Ceobe S3 retains separate arts talent damage");
                    var other=g.Enemies[1];other.Def=JsonUtility.FromJson<EnemyDef>(JsonUtility.ToJson(other.Def));other.Def.defense=0;other.Body.position=new Vector2(19.2f,.95f);other.Hp=100000;
                    target.Body.position=new Vector2(21,.95f);target.Body.velocity=Vector2.zero;yield return new WaitForSeconds(.1f);
                    p.Skills[2].Remaining=0;p.Skills[1].Sp=p.Skills[1].Def.cost;p.UseSkill(1);p.Skills[0].Sp=0;
                    hp=target.Hp;float otherHp=other.Hp;p.Attack();yield return new WaitForSeconds(.3f);
                    Check(target.Hp<hp&&Mathf.Abs(other.Hp-otherHp)<.1f,"Ceobe S2 reaches high defense target behind nearer enemy");
                    target.Def.defense=0;other.Def.defense=1000;
                    p.Skills[1].Remaining=0;p.Skills[2].Sp=p.Skills[2].Def.cost;p.UseSkill(2);p.Skills[0].Sp=0;
                    hp=target.Hp;otherHp=other.Hp;p.Attack();yield return new WaitForSeconds(.3f);
                    Check(target.Hp<hp&&Mathf.Abs(other.Hp-otherHp)<.1f,"Ceobe S3 reaches low defense target behind nearer enemy");
                    otherHp=other.Hp;p.Attack();target.Hit(target.Hp,DamageKind.True);yield return new WaitForSeconds(.3f);
                    Check(Mathf.Abs(other.Hp-otherHp)<.1f,"Ceobe locked projectile expires when its target dies");
                }
                if(capture){g.SetMode(GameMode.Codex);yield return new WaitForSecondsRealtime(.15f);ScreenCapture.CaptureScreenshot(Path.Combine(folder,"24-v7-codex-"+index+".png"));yield return new WaitForSecondsRealtime(.2f);g.SetMode(GameMode.Playing);}
                g.StartFixture();Check(!g.Player.LastStandUsed&&g.Player.BlazeCuts==0,"new operator temporary state resets "+index);
            }
            if(capture) {
                g.Selected=4;g.StartSeed(314159);var p=g.Player;p.TestControl=true;p.Invulnerable=999;
                foreach(var e in g.Enemies)e.Stun=999;
                foreach(float x in new[]{12f,62f,111f}) {
                    p.Body.position=new Vector2(x,1);p.Body.velocity=Vector2.zero;
                    g.Cam.transform.position=new Vector3(x,3,-10);yield return new WaitForSeconds(.3f);
                    p.Invulnerable=0;g.MessageTime=0;yield return null;ScreenCapture.CaptureScreenshot(Path.Combine(folder,"25-v7-zone-"+x+".png"));yield return new WaitForSecondsRealtime(.2f);
                }
                g.Selected=6;g.Selection();yield return new WaitForSecondsRealtime(.15f);ScreenCapture.CaptureScreenshot(Path.Combine(folder,"26-v7-roster-page2.png"));yield return new WaitForSecondsRealtime(.2f);
            }
        }
        IEnumerator GeneratedAcceptance(bool capture,string folder) {
            var g=Game.I;g.Selected=0;g.StartSeed(314159);var p=g.Player;p.TestControl=true;p.Invulnerable=99;
            yield return new WaitForSeconds(.5f);
            Check(g.World.Layout.spawns!=null&&g.Enemies.Count==g.World.Layout.spawns.Length,"generated run instantiates encounter plan");
            bool safeEntry=true;foreach(var e in g.Enemies)if(e.Room==0&&Mathf.Abs(e.transform.position.x-4)<(e.Def.ranged?9:2)&&Mathf.Abs(e.transform.position.y-.95f)<(e.Def.ranged?4:1.8f))safeEntry=false;
            Check(safeEntry,"starting point has space before the first attack");
            foreach(var e in g.Enemies)e.Stun=999;
            var voice=p.GetComponent<OperatorVoice>();Check(voice.LastEvent=="deploy"&&voice.LastClip&&voice.LastClip.length>.1f,"Japanese deployment voice loaded and played");
            foreach(var op in g.Data.operators) {
                bool valid=true;
                foreach(int index in new[]{19,23,24,25,26,27,28,30,32}) {
                    var clip=Resources.Load<AudioClip>("Voices/"+op.id+"/CN_"+index.ToString("000"));
                    if(!clip||clip.length<.1f){valid=false;continue;}
                    var samples=new float[clip.samples*clip.channels];bool decoded=clip.GetData(samples,0);float peak=0;
                    foreach(float sample in samples)peak=Mathf.Max(peak,Mathf.Abs(sample));valid&=decoded&&peak>.001f;
                }
                Check(valid,op.name+" nine Japanese voice clips decode to non-silent audio");
            }
            if(capture) {
                g.SetMode(GameMode.Map);yield return new WaitForSecondsRealtime(.2f);ScreenCapture.CaptureScreenshot(Path.Combine(folder,"07-random-map-a.png"));yield return new WaitForSecondsRealtime(.3f);g.SetMode(GameMode.Playing);
            }
            // Test the generated geometry through the real physics controller, not only a graph.
            for(int i=0;i<g.World.Ladders.Count;i++) {
                var l=g.World.Ladders[i];yield return Place(p,new Vector2(l.x,l.y+.95f));p.TestY=1;
                yield return new WaitForSeconds((l.z-l.y)/PlayerController.ClimbSpeed+.4f);
                Check(!p.Climbing&&p.Grounded&&Mathf.Abs(p.Body.position.y-l.z-.85f)<.18f,"generated ladder "+i+" upper landing");
                p.TestY=-1;yield return new WaitForSeconds((l.z-l.y)/PlayerController.ClimbSpeed+.4f);
                Check(!p.Climbing&&p.Grounded&&Mathf.Abs(p.Body.position.y-l.y-.85f)<.18f,"generated ladder "+i+" lower landing");
            }
            foreach(float x in new[]{-3f,18f,40f,61f,84f,105f,138f}) {
                yield return Place(p,new Vector2(x,11.9f));float hp=p.Hp;yield return new WaitForSeconds(1.15f);
                Check(p.Grounded&&p.Body.position.y>=-10.2f&&Mathf.Abs(p.Hp-hp)<.1f,"fall lands inside enclosed world x="+x);
            }
            yield return Place(p,new Vector2(-3,.95f));p.TestX=-1;yield return new WaitForSeconds(.5f);p.TestX=0;
            Check(p.Body.position.x>=-3.71f,"solid left world wall");
            yield return Place(p,new Vector2(138,.95f));p.TestX=1;yield return new WaitForSeconds(.5f);p.TestX=0;
            Check(p.Body.position.x<=138.71f,"solid right world wall");
            foreach(var e in g.Enemies)if(e&&e.Room==0&&e.BlocksExit)e.Hit(e.Hp,DamageKind.True);
            p.Body.position=new Vector2(40.5f,.95f);p.Body.velocity=Vector2.zero;
            yield return new WaitForSecondsRealtime(.2f);
            Check(g.Mode==GameMode.Reward&&g.RewardChoices.Length==3&&Time.timeScale==0,"room clear offers paused three-choice reward");
            if(capture){ScreenCapture.CaptureScreenshot(Path.Combine(folder,"09-relic-choice.png"));yield return new WaitForSecondsRealtime(.3f);}
            int selected=g.RewardChoices[0];g.ChooseRelic(0);
            Check(g.Mode==GameMode.Playing&&g.Relics.Count==1&&g.Relics[0]==selected&&!g.World.Gates[0].activeSelf,"relic choice applies and unlocks next region");
            float attack=p.AttackStat;p.ApplyRelic(0);Check(p.AttackStat>attack,"attack relic changes combat stat");
            float max=p.MaxHp;p.ApplyRelic(1);Check(p.MaxHp>max,"vitality relic increases health");
            p.ApplyRelic(2);p.Skills[2].Remaining=0;p.Skills[2].Permanent=false;p.Skills[2].Sp=0;
            yield return new WaitForSeconds(.5f);Check(p.Skills[2].Sp>.58f,"SP relic increases natural recovery");
            p.Skills[2].Gain(999);p.UseSkill(2);float duration=p.Skills[2].Remaining;
            yield return new WaitForSeconds(.5f);Check(Mathf.Abs(duration-p.Skills[2].Remaining-.5f)<.08f,"SP relic preserves skill duration");
            p.ApplyRelic(3);Check(p.DodgeDelay<.65f,"agility relic reduces dodge cooldown");
            p.ApplyRelic(4);p.Hp=p.MaxHp*.5f;float before=p.Hp;
            foreach(var e in g.Enemies)if(e&&!e.Dead){e.Hit(e.Hp,DamageKind.True);break;}
            Check(p.Hp>before,"siphon relic heals on enemy defeat");
            p.Flasks=0;p.ApplyRelic(5);Check(p.Flasks==3&&p.FlaskBonus>.19f,"first aid relic restores flasks and boosts healing");
            g.StartSeed(271828);p=g.Player;p.TestControl=true;p.Invulnerable=99;
            Check(g.Relics.Count==0&&p.RunAttack==0&&p.SpRate==1&&p.KillHeal==0,"new run clears all relics");
            if(capture){g.SetMode(GameMode.Map);yield return new WaitForSecondsRealtime(.2f);ScreenCapture.CaptureScreenshot(Path.Combine(folder,"08-random-map-b.png"));yield return new WaitForSecondsRealtime(.3f);g.SetMode(GameMode.Playing);}
            int seed=g.Seed;g.StartRun();Check(g.Seed!=seed,"retry creates a fresh seed");
            // Compare basic and signature skill visuals in the same controlled encounter.
            for(int op=0;op<4;op++) {
                g.Selected=op;g.StartFixture();p=g.Player;p.TestControl=true;p.Invulnerable=99;
                foreach(var e in g.Enemies)e.Stun=999;
                yield return Place(p,new Vector2(18,.95f));p.Facing=1;g.Enemies[0].Body.position=new Vector2(23,.95f);
                p.Skills[0].Sp=0;p.Skills[1].Sp=0;p.Attack();yield return new WaitForSeconds(.04f);
                if(capture){ScreenCapture.CaptureScreenshot(Path.Combine(folder,"10-basic-"+op+".png"));yield return new WaitForSeconds(.18f);}
                p.Skills[2].Gain(999);if(op!=1)p.UseSkill(2);yield return null;
                p.Attack();yield return new WaitForSeconds(.06f);
                Check(p.GetComponent<OperatorVoice>().LastEvent=="skill","signature skill triggers Japanese combat voice class "+op);
                if(op>0){bool styled=false;foreach(var shot in FindObjectsOfType<Projectile>())if(shot.VisualStyle==op*10+3)styled=true;Check(styled,"signature projectile has distinct style class "+op);}
                if(capture){
                    yield return new WaitForSeconds(op==2?.2f:op==3?.1f:0);p.Invulnerable=0;
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder,"11-skill-"+op+".png"));yield return new WaitForSeconds(.25f);
                }
            }
            g.StartSeed(314159);p=g.Player;p.TestControl=true;p.Invulnerable=99;
            for(int room=0;room<2;room++) {
                foreach(var e in g.Enemies)if(e&&!e.Dead&&e.Room==room&&e.BlocksExit)e.Hit(e.Hp,DamageKind.True);
                p.Body.position=new Vector2(g.World.GateX[room]-1,.95f);yield return new WaitForSecondsRealtime(.2f);g.ChooseRelic(0);
            }
            foreach(var e in g.Enemies)if(e&&!e.Dead)e.Hit(e.Hp,DamageKind.True);
            p.Body.position=new Vector2(138,.95f);yield return new WaitForSecondsRealtime(.2f);
            Check(g.Mode==GameMode.Victory&&p.GetComponent<OperatorVoice>().LastEvent=="win","procedural run completes both rewards and plays victory voice");
            g.StartSeed(123);p=g.Player;p.Invulnerable=0;p.TakeDamage(p.MaxHp*2,DamageKind.True);
            Check(g.Mode==GameMode.Dead&&p.GetComponent<OperatorVoice>().LastEvent=="lose","death plays Japanese retreat voice");
            g.StartRun();Check(g.Relics.Count==0&&g.Mode==GameMode.Playing,"death restarts a clean procedural run");
        }
        IEnumerator TraversalAcceptance(bool capture,string folder) {
            var g=Game.I;var tested=new System.Collections.Generic.HashSet<int>();
            for(int probe=0;tested.Count<8&&probe<100;probe++) {
                int seed=probe*104729;
                var layout=RunGenerator.Generate(seed);int type=layout.rooms[0].type;if(!tested.Add(type))continue;
                g.Selected=0;g.StartSeed(seed);var p=g.Player;p.TestControl=true;p.Invulnerable=999;
                foreach(var enemy in g.Enemies)enemy.Stun=999;
                yield return new WaitForSeconds(.15f);
                var room=g.World.Layout.rooms[0];
                // Temporarily remove ladder interaction to prove the lower route doesn't depend on it.
                g.World.Ladders.Clear();
                foreach(var wall in g.World.Layout.platforms) {
                    if(!wall.climb||wall.depth<7||wall.y<3||wall.width>8||wall.x<room.left||wall.x>room.right)continue;
                    foreach(int side in new[]{1,-1}) {
                        p.TestX=0;p.TestY=0;p.Body.position=new Vector2(wall.x-side*(wall.width/2+.33f),Mathf.Max(wall.y-wall.depth+1,-5.7f));p.Body.velocity=Vector2.zero;
                        yield return new WaitForFixedUpdate();p.TestX=side;p.TestY=1;int mantles=p.Mantles;
                        float limit=Time.time+3.5f;
                        while(Time.time<limit&&p.Mantles==mantles)yield return new WaitForFixedUpdate();
                        p.TestX=0;p.TestY=0;yield return new WaitForSeconds(.24f);
                        Check(p.Mantles>mantles&&p.Grounded&&Mathf.Abs(p.Body.position.y-wall.y-.85f)<.15f,"room "+type+" wall side "+side+" climbs and mantles "+wall.id);
                    }
                }
                // Traverse the actual bottom corridor and stepped exit with horizontal/up input only.
                yield return Place(p,new Vector2(room.left+.7f,-6.55f));p.TestX=1;p.TestY=1;
                float deadline=Time.time+9;
                while(Time.time<deadline&&p.Body.position.x<room.right+1)yield return new WaitForFixedUpdate();
                p.TestX=0;p.TestY=0;yield return new WaitForSeconds(.3f);
                Check(p.Body.position.x>room.right+.5f&&p.Grounded&&Mathf.Abs(p.Body.position.y-.85f)<.16f,"room "+type+" lower route returns without ladder or teleport");
                if(capture) {
                    g.SetMode(GameMode.Map);yield return new WaitForSecondsRealtime(.1f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder,"20-v5-map-"+type+".png"));yield return new WaitForSecondsRealtime(.15f);g.SetMode(GameMode.Playing);
                }
                var pillar=System.Array.Find(g.World.Layout.platforms,pf=>pf.climb&&pf.depth>7&&pf.y>=6&&pf.width<8&&pf.x>room.left&&pf.x<room.right);
                p.Body.position=new Vector2(pillar.x-pillar.width/2-.33f,pillar.y-2);p.Body.velocity=Vector2.zero;p.TestX=1;p.TestY=1;
                float half=g.Cam.orthographicSize*g.Cam.aspect;
                g.Cam.transform.position=new Vector3(Mathf.Clamp(p.Body.position.x,half-4,139-half),Mathf.Clamp(p.Body.position.y+1,-3.2f,13.2f),-10);
                yield return new WaitForSeconds(.1f);Check(p.WallAttached,"room "+type+" attaches to wall deliberately");
                if(capture)yield return CaptureArt(folder,"21-v5-climb-"+type+".png");
                // Opposite direction + jump on the same frame must still kick away from the wall.
                p.TestX=-1;p.TestJump=true;p.TestJumpHeld=true;p.TestY=0;yield return new WaitForSeconds(.07f);
                Check(!p.WallAttached&&p.Body.velocity.x< -7&&p.Body.velocity.y>6&&p.AirJumps==1,"room "+type+" wall kick keeps air jump and away momentum");
                p.TestJump=true;yield return new WaitForSeconds(.07f);
                Check(p.AirJumps==0&&p.Body.velocity.y>7,"room "+type+" wall kick chains into double jump");p.TestJumpHeld=false;
                var ceiling=World.Box("验收用低顶",new Vector2(pillar.x-pillar.width/2+.3f,pillar.y+1.5f),new Vector2(2,.3f),Color.clear);
                ceiling.layer=6;ceiling.AddComponent<BoxCollider2D>();
                p.TestX=0;p.TestY=0;p.Body.position=new Vector2(pillar.x-pillar.width/2-.33f,pillar.y-2);p.Body.velocity=Vector2.zero;
                yield return new WaitForSeconds(.25f);int before=p.Mantles;p.TestX=1;p.TestY=1;
                yield return new WaitForSeconds(.65f);
                Check(p.Mantles==before&&p.Body.position.y<pillar.y+1,"room "+type+" mantle respects low ceiling");Destroy(ceiling);
                yield return null;
                // An overhang outside the final landing must block the upward approach too.
                var overhang=World.Box("验收用墙外挑檐",new Vector2(pillar.x-pillar.width/2-.45f,pillar.y+.75f),new Vector2(.7f,.3f),Color.clear);
                overhang.layer=6;overhang.AddComponent<BoxCollider2D>();
                p.TestX=0;p.TestY=0;p.Body.position=new Vector2(pillar.x-pillar.width/2-.33f,pillar.y-2);p.Body.velocity=Vector2.zero;
                yield return new WaitForSeconds(.25f);before=p.Mantles;p.TestX=1;p.TestY=1;
                yield return new WaitForSeconds(.75f);
                Check(p.Mantles==before&&p.Body.position.y<pillar.y,"room "+type+" mantle approach respects exterior overhang");Destroy(overhang);
                p.TestX=0;p.TestY=0;
                SupplyCache reward=null;foreach(var cache in FindObjectsOfType<SupplyCache>())if(cache.Boon&&cache.transform.position.x>room.left&&cache.transform.position.x<room.right)reward=cache;
                // A mantle may already cross the cache: collecting it is valid traversal.
                Check(reward||p.ExplorationMarks==1,"room "+type+" upper exploration reward exists or was collected on route");
                if(reward) {
                    int marks=p.ExplorationMarks;float attack=p.RunAttack;
                    p.Body.position=reward.transform.position+Vector3.up*.1f;p.Body.velocity=Vector2.zero;
                    yield return new WaitForSeconds(.12f);
                    Check(p.ExplorationMarks==marks+1&&Mathf.Abs(p.RunAttack-attack-.05f)<.001f,"room "+type+" exploration reward boosts run attack once");
                    yield return new WaitForSeconds(.1f);Check(p.ExplorationMarks==marks+1,"room "+type+" collected reward cannot repeat");
                }
                else Check(p.ExplorationMarks==1&&Mathf.Abs(p.RunAttack-.05f)<.001f,"room "+type+" reward collected during traversal boosts attack once");
            }
            Check(tested.Count==8,"all eight room families physically tested");
            // Closed gates are full-height non-climbable seals.
            var player=g.Player;yield return Place(player,new Vector2(41.4f,2));player.TestX=1;player.TestY=1;
            yield return new WaitForSeconds(.35f);Check(!player.WallAttached&&player.Body.position.x<42,"wall climb cannot bypass locked gate");
            g.StartFixture();player=g.Player;player.TestControl=true;player.Invulnerable=999;
            Check(player.ExplorationMarks==0&&player.RunAttack==0,"new run clears exploration boosts");
            foreach(var e in g.Enemies)e.Stun=999;
            var target=g.Enemies[0];target.Body.position=new Vector2(5,.95f);float hpBefore=target.Hp;
            float expected=CombatRules.Damage(player.AttackStat*1.1f,target.Def.defense,target.Def.resistance,player.Kind);
            player.TestX=0;player.TestY=0;player.Body.position=new Vector2(2,6);player.Body.velocity=Vector2.zero;
            yield return new WaitForFixedUpdate();player.TestPlunge=true;yield return new WaitForSeconds(.08f);
            Check(player.Plunging&&player.Body.velocity.y< -20,"air down jump starts fast plunge");
            player.TestJump=true;player.TestJumpHeld=true;yield return new WaitForSeconds(.23f);
            Check(!player.Plunging&&player.Body.velocity.y>3,"buffered jump chains immediately after plunge landing");player.TestJumpHeld=false;
            Check(Mathf.Abs(hpBefore-target.Hp-expected)<.1f,"plunge deals one defense-adjusted impact");
            Check(player.Skills[0].Sp==0,"plunge does not give basic-attack SP");
        }
        IEnumerator ArmorAcceptance(bool capture,string folder) {
            var g=Game.I;g.Selected=1;g.StartFixture();var p=g.Player;p.TestControl=true;
            foreach(var enemy in g.Enemies)enemy.Stun=999;
            yield return Place(p,new Vector2(18,.95f));
            var heavy=g.Enemies.Find(e=>e.Def.id=="enemy_1006_shield");heavy.Body.position=new Vector2(23,.95f);heavy.Revealed=true;
            yield return new WaitForSeconds(.1f);
            foreach(int direction in new[]{1,-1}) {
                float hp=heavy.Hp;
                Projectile.Spawn((Vector2)heavy.transform.position-Vector2.right*direction*2,Vector2.right*direction,30,1000,DamageKind.Physical,true,4,0,0,0,false,0,10);
                yield return new WaitForSeconds(.13f);Check(Mathf.Abs(hp-heavy.Hp-200)<.1f,"heavy armor physical subtraction from side "+direction);
                hp=heavy.Hp;Projectile.Spawn((Vector2)heavy.transform.position-Vector2.right*direction*2,Vector2.right*direction,30,400,DamageKind.Arts,true,4,0,0,0,false,0,20);
                yield return new WaitForSeconds(.13f);Check(Mathf.Abs(hp-heavy.Hp-400)<.1f,"heavy armor has no directional arts immunity side "+direction);
                hp=heavy.Hp;Projectile.Spawn((Vector2)heavy.transform.position-Vector2.right*direction*2,Vector2.right*direction,30,540,DamageKind.Physical,true,4,0,0,0,false,0,10);
                yield return new WaitForSeconds(.13f);Check(Mathf.Abs(hp-heavy.Hp)<.1f,"low attack is stopped by defense from either side "+direction);
            }
            Check(Effects.I.Numbers.Exists(n=>n.text.Contains("未破防")),"zero damage explains attack versus defense");
            if(capture)yield return CaptureArt(folder,"19-armor-v4.png");
        }
        IEnumerator PresentationAcceptance(string folder) {
            var g=Game.I;g.Selected=0;g.StartSeed(314159);var p=g.Player;p.TestControl=true;
            foreach(var e in g.Enemies)e.Stun=999;
            Check(Mathf.Abs(g.Cam.orthographicSize-7.8f)<.01f,"wider presentation camera");
            var atlas=Resources.Load<Texture2D>("Art/V4/projectile-atlas");Check(atlas.width==1536&&atlas.height==1024,"projectile atlas preserves original non-power-of-two size");
            atlas=Resources.Load<Texture2D>("Art/V4/props-atlas");Check(atlas.width==1536&&atlas.height==1024,"props atlas preserves original non-power-of-two size");
            Check(DungeonArt.Projectile(20).rect.width==540,"fireball sprite includes complete spherical head");
            int backdrops=0;
            foreach(var wall in g.World.GetComponentsInChildren<SpriteRenderer>())if(wall.name.StartsWith("设施结构远景")||wall.name.StartsWith("设施设备中景")) {
                backdrops++;
                Check(Mathf.Abs(wall.transform.lossyScale.x/wall.transform.lossyScale.y-1)<.0001f,"background "+backdrops+" keeps square source pixels in world space");
            }
            Check(backdrops==6,"all six industrial background layers use native tile scale");
            foreach(var place in new[]{new Vector2(g.World.Layout.caches[0].x,g.World.Layout.caches[0].y+.2f),new Vector2(g.World.Layout.caches[2].x,g.World.Layout.caches[2].y+.2f),new Vector2(g.World.Layout.caches[4].x,g.World.Layout.caches[4].y+.2f)}) {
                yield return Place(p,place);yield return new WaitForSeconds(.65f);
                yield return CaptureArt(folder,"13-world-"+(place.x<42?0:place.x<86?1:2)+".png");
                yield return CaptureArt(folder,"22-background-after-"+(place.x<42?0:place.x<86?1:2)+".png");
            }
            for(int op=1;op<=2;op++) {
                g.Selected=op;g.StartFixture();p=g.Player;p.TestControl=true;
                foreach(var e in g.Enemies)e.Stun=999;
                yield return Place(p,new Vector2(18,.95f));p.Facing=1;g.Enemies[0].Body.position=new Vector2(25,.95f);
                p.Skills[0].Sp=0;p.Skills[0].Remaining=0;p.Skills[1].Sp=0;
                yield return new WaitForSeconds(.6f);p.Attack();yield return new WaitForSeconds(op==1?.075f:.14f);
                yield return CaptureArt(folder,op==1?"14-bullet-v4.png":"15-fireball-v4.png");
                p.Skills[2].Gain(999);if(op==2)p.UseSkill(2);yield return null;
                p.Attack();yield return new WaitForSeconds(op==1?.105f:.14f);
                yield return CaptureArt(folder,op==1?"16-overload-v4.png":"17-volcano-v4.png");
                if(op==2){yield return new WaitForSeconds(.32f);yield return CaptureArt(folder,"18-flame-impact-v4.png");}
            }
        }
        IEnumerator CaptureArt(string folder,string file) {
            var g=Game.I;float clock=Time.timeScale;Time.timeScale=0;
            foreach(var e in g.Enemies)if(e)e.Stun=0;
            if(g.Player)g.Player.Invulnerable=0;
            yield return new WaitForSecondsRealtime(.09f);
            if(g.Player)Debug.Log("V4_CAPTURE "+file+" actor-height="+(g.Player.Model.GetComponent<MeshRenderer>().bounds.size.y/(2*g.Cam.orthographicSize)*100).ToString("0.0")+"% of screen; camera-height="+(2*g.Cam.orthographicSize).ToString("0.0"));
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,file));yield return new WaitForSecondsRealtime(.12f);
            Time.timeScale=clock;foreach(var e in g.Enemies)if(e)e.Stun=999;
        }
        IEnumerator Place(PlayerController p,Vector2 position) {
            p.TestX=1;p.TestY=0;p.TestJump=false;p.TestJumpHeld=false;p.TestCrouch=false;p.Invulnerable=99;
            if(p.Climbing)yield return new WaitForSeconds(.06f);
            p.TestX=0;p.Body.position=position;p.Body.velocity=Vector2.zero;
            yield return new WaitForSeconds(.26f);
        }
    }
}
