using System.Collections.Generic;
using UnityEngine;

namespace Rhodes {
    public sealed class GameUI : MonoBehaviour {
        Game g;Font font;Texture2D white;
        readonly Dictionary<string,GUIStyle> styles=new Dictionary<string,GUIStyle>();
        static readonly Color Ink=new Color(.035f,.065f,.085f),Paper=new Color(.88f,.93f,.91f),Muted=new Color(.48f,.62f,.64f);
        void Awake(){g=GetComponent<Game>();font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},24);white=Texture2D.whiteTexture;}
        GUIStyle Style(int size,Color color,FontStyle weight=FontStyle.Normal,TextAnchor align=TextAnchor.UpperLeft) {
            string key=size+"/"+color+"/"+weight+"/"+align;
            if(styles.TryGetValue(key,out var style))return style;
            style=new GUIStyle{font=font,fontSize=size,fontStyle=weight,alignment=align,wordWrap=true,richText=false};style.normal.textColor=color;styles[key]=style;return style;
        }
        void Rect(float x,float y,float w,float h,Color c){GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),white);GUI.color=Color.white;}
        void Text(float x,float y,float w,float h,string text,int size=18,Color? color=null,FontStyle weight=FontStyle.Normal,TextAnchor align=TextAnchor.UpperLeft){GUI.Label(new Rect(x,y,w,h),text,Style(size,color??Paper,weight,align));}
        bool Button(float x,float y,float w,float h,string text,bool primary=false) {
            bool hover=new Rect(x,y,w,h).Contains(Event.current.mousePosition);
            Rect(x,y,w,h,primary?(hover?new Color(.62f,1,.86f):World.Teal):hover?new Color(.16f,.27f,.3f):new Color(.08f,.15f,.19f));
            if(!primary)Rect(x,y,w,1,new Color(.27f,.42f,.45f));
            Text(x,y,w,h,text,18,primary?Ink:Paper,FontStyle.Bold,TextAnchor.MiddleCenter);
            return GUI.Button(new Rect(x,y,w,h),GUIContent.none,GUIStyle.none);
        }
        void OnGUI() {
            if(!g)return;
            GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/1600f,Screen.height/900f,1));
            if(g.Mode==GameMode.Selection){Selection();return;}
            if(!g.Player)return;
            WorldLabels();Hud();
            if(g.Mode==GameMode.Codex)Codex();
            else if(g.Mode==GameMode.Map)RouteMap();
            else if(g.Mode==GameMode.Paused)Pause();
            else if(g.Mode==GameMode.Reward)Reward();
            else if(g.Mode==GameMode.Dead||g.Mode==GameMode.Victory)End();
            if(g.MessageTime>0&&g.Mode==GameMode.Playing) {
                Rect(520,134,560,44,new Color(.025f,.065f,.075f,.88f));Rect(520,134,3,44,World.Teal);
                Text(535,134,530,44,g.Message,17,Paper,FontStyle.Normal,TextAnchor.MiddleCenter);
            }
        }
        void Selection() {
            Rect(0,0,1600,900,new Color(.015f,.04f,.055f,.9f));
            Rect(58,54,3,94,World.Teal);
            Text(82,45,700,25,"R H O D E S   /   C A S T L E V A N I A",16,World.Teal);
            Text(78,77,900,72,"终末回廊",52,Paper,FontStyle.Bold);
            Text(82,153,1000,32,"每次出发，回廊重组。随机敌群 · 支路补给 · 区域强化 · 日语作战语音",19,Muted);
            Text(1165,62,365,30,"工业行动  /  0.7",16,Muted,FontStyle.Normal,TextAnchor.UpperRight);
            Text(1065,97,465,60,"精英二 · Lv.90  /  潜能 1\n零信赖 · 无模组 · 技能专三",16,Muted,FontStyle.Normal,TextAnchor.UpperRight);
            string[] latin={"SILVERASH","EXUSIAI","EYJAFJALLA","WEEDY","BLAZE","SCHWARZ","CEOBE"};
            string[] phrases={"远程剑气 / 真银斩多目标","高速连射 / 自动过载","法术爆发 / 熔岩与火山","群体推击 / 液氮与真实创伤","电锯群攻 / 紧急除颤","重弩破甲 / 战术狙击","投掷武器 / 针对高防目标"};
            int page=g.Selected/4;
            if(Button(62,187,106,27,"上一页"))g.Selected=page==0?4:0;
            if(Button(1424,187,106,27,"下一页"))g.Selected=page==0?4:0;
            Text(185,189,1100,25,"干员档案 "+(page+1)+" / 2     数字键 1—7 直接选择",14,Muted);
            for(int slot=0;slot<4;slot++) {
                int i=page*4+slot;if(i>=g.Data.operators.Length)break;
                var op=g.Data.operators[i];ColorUtility.TryParseHtmlString(op.color,out var accent);
                float x=62+slot*374;bool selected=g.Selected==i;
                Rect(x,221,354,453,selected?new Color(.085f,.17f,.2f):new Color(.045f,.1f,.13f));
                Rect(x,221,354,selected?3:1,selected?accent:new Color(.2f,.33f,.36f));
                Rect(x+18,243,36,26,selected?accent:new Color(.14f,.23f,.27f));
                Text(x+18,243,36,26,"0"+(i+1),14,selected?Ink:Muted,FontStyle.Bold,TextAnchor.MiddleCenter);
                Text(x+71,242,260,28,op.job+" / "+op.branch,16,accent);
                GUI.DrawTexture(new Rect(x+36,278,282,227),g.Portraits[i],ScaleMode.ScaleToFit,true);
                Text(x+22,503,305,43,op.name,29,Paper,FontStyle.Bold);
                Text(x+23,549,305,25,latin[i],13,accent);
                Text(x+22,583,315,28,phrases[i],15,Muted);
                Rect(x+22,621,310,1,new Color(.2f,.32f,.35f));
                Text(x+22,636,320,24,"ATK "+op.attack+"    DEF "+op.defense+"    RES "+op.resistance,15,Paper);
                if(GUI.Button(new Rect(x,221,354,453),GUIContent.none,GUIStyle.none))g.Selected=i;
            }
            var selectedOp=g.Data.operators[g.Selected];
            Text(65,702,1140,31,"初始天赋   "+selectedOp.talents[0].name+"  /  "+selectedOp.talents[1].name,17,World.Teal);
            Text(65,743,1100,28,"被动  "+selectedOp.skills[0].name+"     Q  "+selectedOp.skills[1].name+"     E  "+selectedOp.skills[2].name,18,Paper);
            Text(65,791,1100,44,"A / D 移动    贴墙 + W 攀爬    空格 跳跃 / 蹬墙 / 二段跳    Shift 闪避\nJ / 左键 普攻    空中 S + 空格 下砸    Ctrl + S 平台下落    R 血瓶    M 地图",15,Muted);
            if(Button(1240,748,290,66,"开始探索   →",true))g.StartRun();
            Text(1240,827,290,22,"1—7 选择  ·  Enter 出发",14,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
            Rect(62,868,1468,1,new Color(.14f,.25f,.28f));
        }
        void Hud() {
            var p=g.Player;
            Rect(28,25,344,88,new Color(.025f,.06f,.08f,.82f));Rect(28,25,2,88,World.Teal);
            Text(45,37,240,28,p.Def.name,22,Paper,FontStyle.Bold);
            Text(180,42,172,24,p.Def.job+" / "+p.Def.branch,13,Muted,FontStyle.Normal,TextAnchor.UpperRight);
            Rect(45,73,307,7,new Color(.13f,.24f,.26f));Rect(45,73,307*Mathf.Clamp01(p.Hp/p.MaxHp),7,World.Teal);
            Text(45,89,310,19,Mathf.CeilToInt(p.Hp)+" / "+Mathf.CeilToInt(p.MaxHp)+"     DEF "+Mathf.RoundToInt(p.Defense)+"   RES "+p.Def.resistance,12,Muted);
            Text(575,32,450,34,g.Rooms[g.Room],22,Paper,FontStyle.Bold,TextAnchor.UpperCenter);
            Text(575,70,450,30,"主路守卫 "+g.BlockingAlive(g.Room)+"   /   支路可选   ·   "+TimeString(g.Elapsed),14,Muted,FontStyle.Normal,TextAnchor.UpperCenter);
            Text(575,101,450,24,"种子 "+g.Seed+"    ·    区域刻印 "+g.Relics.Count+" / 探索刻印 "+p.ExplorationMarks,12,World.Teal,FontStyle.Normal,TextAnchor.UpperCenter);
            MiniMap();
            if(Button(1464,148,104,30,"暂停 Esc"))g.SetMode(GameMode.Paused);
            Rect(25,800,1050,82,new Color(.018f,.045f,.065f,.82f));
            Text(39,810,150,22,"应急合剂",13,Muted);
            Text(38,837,145,35,"R   "+p.Flasks+" / 3",25,p.Flasks>0?World.Teal:Muted,FontStyle.Bold);
            Text(172,811,130,22,"闪避  Shift",13,Muted);
            Rect(173,841,104,4,new Color(.14f,.23f,.26f));Rect(173,841,104*Mathf.Clamp01(1-p.DodgeCooldown/p.DodgeDelay),4,World.Teal);
            Text(172,855,130,20,p.AirJumps>0?"二段跳 · 可用":"二段跳 · 已用",11,Muted);
            for(int i=0;i<3;i++)SkillCard(310+i*250,804,238,74,p.Skills[i],i);
            Text(1110,810,440,25,"J / 左键  普通攻击",15,Paper);
            Text(1110,840,440,22,p.Def.job=="特种"?"F 蓄水炮    M 地图    Tab 图鉴":"M 路线图    Tab 作战图鉴",13,Muted);
            Text(1110,865,440,20,"贴墙 W 攀爬    空中 S + Space 下砸",12,Muted);
            if(g.Mode==GameMode.Playing) {
                if(g.Relics.Count>0) {
                    string owned="本局刻印   ";foreach(int relic in g.Relics)owned+=RunRelics.All[relic].name+"  ";
                    Text(30,733,1100,25,owned,14,World.Gold);
                }
                for(int i=0;i<2;i++)if(g.World.Gates[i].activeSelf&&g.BlockingAlive(i)==0)Text(490,184,620,30,"主路已肃清 · 前往封锁门选择一项本局强化",16,World.Gold,FontStyle.Normal,TextAnchor.MiddleCenter);
                float nearest=999;foreach(float x in g.World.CheckpointX)nearest=Mathf.Min(nearest,Mathf.Abs(p.transform.position.x-x));
                if(nearest<2)Text(500,697,600,30,"恢复终端 · 每次探索限恢复一次",17,World.Teal,FontStyle.Normal,TextAnchor.MiddleCenter);
                if(p.Climbing)Text(480,697,640,30,"W / S 攀爬    空格 跳离    仅按 A / D 侧跳脱离",16,World.Teal,FontStyle.Normal,TextAnchor.MiddleCenter);
                foreach(var enemy in g.Enemies)if(enemy&&!enemy.Dead&&enemy.Revealed&&enemy.Def.defense>=500&&p.Kind==DamageKind.Physical&&p.AttackStat<=enemy.Def.defense&&Vector2.Distance(p.transform.position,enemy.transform.position)<6) {
                    Text(420,184,760,30,"攻击 "+p.AttackStat.ToString("0")+" ≤ 目标防御 "+enemy.Def.defense+" · 强化攻击、法术或爆桶可突破重甲",14,World.Gold,FontStyle.Normal,TextAnchor.MiddleCenter);break;
                }
            }
        }
        static string TimeString(float seconds)=>((int)seconds/60).ToString("00")+":"+((int)seconds%60).ToString("00");
        void SkillCard(float x,float y,float w,float h,SkillClock s,int index) {
            Color accent=s.Active?World.Gold:s.Ready?World.Teal:Muted;
            Rect(x,y,w,h,new Color(.065f,.12f,.15f));Rect(x,y,2,h,accent);
            string key=index==0?"被动":s.Def.automatic?"自动":index==1?"Q":"E";
            Text(x+12,y+9,52,25,key,14,accent,FontStyle.Bold);
            Text(x+63,y+9,w-73,27,s.Def.name,17,Paper);
            string state=s.Active?(s.Permanent?"持续生效 / ∞":"持续 "+s.Remaining.ToString("0.0")+"s"):Mathf.FloorToInt(s.Sp)+" / "+s.Def.cost+" SP";
            Text(x+12,y+39,w-24,24,state+"  · "+(s.Def.attackRecovery?"攻击回复":"自然回复"),13,accent);
            float ratio=s.Active?(s.Permanent?1:s.Remaining/Mathf.Max(.01f,s.Def.duration)):Mathf.Clamp01(s.Sp/s.Def.cost);
            Rect(x+12,y+h-12,w-24,3,new Color(.15f,.24f,.27f));Rect(x+12,y+h-12,(w-24)*ratio,3,accent);
        }
        void MiniMap() {
            Rect(1250,25,318,114,new Color(.025f,.06f,.08f,.94f));
            Text(1265,32,285,23,"失落教区    /    M 展开路线图",12,Muted);
            DrawRoute(new Rect(1265,63,285,58),false);
        }
        void DrawRoute(Rect area,bool labels) {
            float sx=area.width/144f,top=g.Fixture?10:14,bottom=g.Fixture?-8:-12,sy=area.height/(top-bottom);
            foreach(var p in g.World.Layout.platforms) {
                if(p.y>top||p.depth>20)continue;
                float x=area.x+(p.x-p.width*.5f+4)*sx,y=area.y+(top-p.y)*sy;
                if(!p.drop)Rect(x,y,p.width*sx,Mathf.Min(p.depth,p.y-bottom)*sy,new Color(.12f,.21f,.24f));
                Rect(x,y,p.width*sx,labels?4:2,p.drop?World.Teal*.65f:new Color(.48f,.56f,.57f));
                if(p.climb&&p.depth>4&&p.width<8)foreach(float side in new[]{-.5f,.5f})Rect(area.x+(p.x+p.width*side+4)*sx,y,labels?2:1,p.depth*sy,World.Teal*.6f);
            }
            foreach(var l in g.World.Layout.ladders)Rect(area.x+(l.x+4)*sx,area.y+(top-l.top)*sy,labels?2:1,(l.top-l.bottom)*sy,new Color(.65f,.47f,.26f));
            foreach(float x in g.World.GateX) {
                int index=x<60?0:1;
                if(g.World.Gates[index].activeSelf)Rect(area.x+(x+4)*sx,area.y,labels?4:2,area.height,World.Gold);
            }
            foreach(var c in FindObjectsOfType<SupplyCache>()) {
                Vector3 p=c.transform.position;Rect(area.x+(p.x+4)*sx-2,area.y+(top-p.y)*sy-4,4,4,World.Gold);
            }
            foreach(float x in g.World.CheckpointX)Rect(area.x+(x+4)*sx-2,area.y+top*sy-5,4,5,World.Teal);
            Vector3 player=g.Player.transform.position;
            Rect(area.x+(player.x+4)*sx-2,area.y+(top-player.y)*sy-4,labels?7:4,labels?10:7,Paper);
            if(labels)foreach(var mark in g.World.Layout.landmarks) {
                float x=area.x+(mark.x+4)*sx;
                Text(x-70,area.y+(top-mark.y)*sy-25,200,28,mark.label,15,World.Teal);
            }
        }
        void RouteMap() {
            Rect(0,0,1600,900,new Color(.015f,.035f,.05f,.98f));
            Text(70,60,1200,55,"移动设施 / 探索路线",34,Paper,FontStyle.Bold);
            Text(70,125,1460,40,"种子 "+g.Seed+" · 清除主路守卫，在封锁门选择强化；支路补给可自由取舍。",19,Muted);
            DrawRoute(new Rect(80,230,1440,480),true);
            Text(80,755,1200,45,"青色竖线 可攀墙面  ·  青色横线 单向平台  ·  铜色 返回梯  ·  金色 补给 / 封锁  ·  白色 你的位置",16,Muted);
            if(Button(1280,815,240,48,"返回探索  M",true))g.SetMode(GameMode.Playing);
        }
        Vector2 ScreenPoint(Vector3 world){var p=g.Cam.WorldToScreenPoint(world);return new Vector2(p.x/Screen.width*1600,(1-p.y/Screen.height)*900);}
        void WorldLabels() {
            foreach(var e in g.Enemies) {
                if(!e||e.Dead||!e.Revealed)continue;
                var pos=ScreenPoint(e.transform.position+Vector3.up*(e.Def.name=="重装防御组长"?2.8f:1.8f));
                if(pos.x< -70||pos.x>1670||pos.y>740||pos.y<130)continue;
                if(e.Tell>0){Text(pos.x-50,pos.y-34,100,28,"!",26,World.Gold,FontStyle.Bold,TextAnchor.MiddleCenter);}
                Rect(pos.x-40,pos.y,80,4,new Color(.05f,.09f,.1f));Rect(pos.x-40,pos.y,80*e.Hp/e.Def.hp,4,e.Def.arts?new Color(1,.5f,.4f):new Color(.86f,.58f,.39f));
                Text(pos.x-80,pos.y+8,160,26,e.Def.name+(e.Bind>0?" · 束缚":e.Silence>0?" · 沉默":e.ArmorBreak>0?" · 破甲":e.BlocksExit?" · 守卫":""),13,Paper,FontStyle.Normal,TextAnchor.UpperCenter);
                if(e.Def.defense>=500)Text(pos.x-100,pos.y+29,200,22,"DEF "+e.Def.defense+"  ·  RES "+e.Def.resistance+"%",11,Muted,FontStyle.Normal,TextAnchor.UpperCenter);
            }
            foreach(var m in g.World.Layout.landmarks) {
                if(Mathf.Abs(g.Player.transform.position.x-m.x)>5||Mathf.Abs(g.Player.transform.position.y-m.y)>4)continue;
                var pos=ScreenPoint(new Vector3(m.x,m.y+1,0));
                if(pos.y<190||pos.y>640)continue;
                Text(pos.x-160,pos.y,320,26,m.label,18,World.Gold,FontStyle.Normal,TextAnchor.UpperCenter);
                Text(pos.x-250,pos.y+29,500,26,m.subtitle,13,Muted,FontStyle.Normal,TextAnchor.UpperCenter);
            }
            if(!Effects.I)return;
            foreach(var n in Effects.I.Numbers){var pos=ScreenPoint(n.pos);var c=n.color;c.a=Mathf.Min(1,n.life*3);Text(pos.x-n.width*.5f,pos.y,n.width,38,n.text,n.size,c,FontStyle.Bold,TextAnchor.MiddleCenter);}
        }
        void Pause() {
            Rect(0,0,1600,900,new Color(.01f,.025f,.04f,.84f));
            Text(520,195,560,60,"探索已暂停",40,Paper,FontStyle.Bold,TextAnchor.MiddleCenter);
            Text(465,270,670,230,"A / D 移动    贴墙 + W 攀爬 / 自动翻沿\nSpace 跳跃 / 二段跳；贴墙 Space 蹬墙\n空中 S + Space 下砸；落地可立即接跳跃 / 攻击\nW / S 攀梯，Space 跳离；A / D 脱离梯子\nShift 闪避    Ctrl 蹲下    Ctrl + S 平台下落\nJ / 左键 攻击    Q / E 技能    R 血瓶    F 蓄水炮",18,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
            Text(540,475,230,30,"日语作战语音",17,Paper);OperatorVoice.Volume=GUI.HorizontalSlider(new Rect(780,482,220,20),OperatorVoice.Volume,0,1);
            if(Button(600,520,400,54,"继续探索",true))g.SetMode(GameMode.Playing);
            if(Button(600,593,400,54,"查看图鉴"))g.SetMode(GameMode.Codex);
            if(Button(600,666,400,54,"返回干员选择"))g.Selection();
        }
        void Reward() {
            Rect(0,0,1600,900,new Color(.01f,.03f,.045f,.94f));
            Text(200,175,1200,70,"区域肃清 / 选择本局刻印",38,Paper,FontStyle.Bold,TextAnchor.MiddleCenter);
            Text(200,258,1200,48,"选择一项强化后解除封锁。刻印可叠加，死亡后清空。",19,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
            for(int i=0;i<3;i++) {
                var relic=RunRelics.All[g.RewardChoices[i]];float x=220+i*400;
                Rect(x,355,360,280,new Color(.065f,.14f,.17f));Rect(x,355,360,3,World.Gold);
                Text(x+28,391,304,48,relic.name,27,World.Gold,FontStyle.Bold);
                Text(x+28,459,304,100,relic.description,19,Paper);
                if(Button(x+28,558,304,50,(i+1)+"   获得刻印",true)){g.ChooseRelic(i);return;}
            }
            Text(300,684,1000,32,"1 / 2 / 3 或点击选择   ·   探索已暂停",17,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
        }
        void End() {
            bool win=g.Mode==GameMode.Victory;
            Rect(0,0,1600,900,new Color(.01f,.025f,.04f,.87f));
            Text(400,220,800,35,win?"E X P L O R A T I O N   C O M P L E T E":"S I G N A L   L O S T",16,win?World.Teal:World.Gold,FontStyle.Normal,TextAnchor.MiddleCenter);
            Text(400,284,800,80,win?"回廊尽头，仍有黎明。":"倒下的，只是这一次。",43,Paper,FontStyle.Bold,TextAnchor.MiddleCenter);
            Text(400,402,800,75,g.Player.Def.name+"    /    击败 "+g.Kills+" 名敌人    /    "+TimeString(g.Elapsed)+"\n种子 "+g.Seed+"  ·  本局刻印 "+g.Relics.Count+" 项",22,Muted,FontStyle.Normal,TextAnchor.MiddleCenter);
            if(Button(600,520,400,60,"再次探索",true))g.StartRun();
            if(Button(600,605,400,54,"重新选择干员"))g.Selection();
        }
        static readonly string[][] SkillDescriptions={
            new[]{"充满 2 攻击技力后，下次普攻为 290% 攻击力。","5 SP 切换姿态：防御 +100%，每秒回复 6% 生命；再次 Q 解除。","75 / 90 SP；持续 30 秒。攻击 +200%、防御 -70%，同时斩击 6 目标。"},
            new[]{"4 攻击 SP 后，下一次攻击为 3 连射，每发 145%。","25 / 35 SP；手动，持续 15 秒。每次普攻 4 连射，每发 125%。","20 / 30 SP；自动，持续 15 秒。5 连射，每发 110%，间隔 -0.11 秒。"},
            new[]{"25 / 35 SP；作为被动自动开启 25 秒：攻速 +60；第二次起攻击 +60%。","5 SP 自动强化下次攻击：370% 法伤，周围一半伤害，法抗 -25% 持续 6 秒；3 次充能。","55 / 80 SP；手动，持续 15 秒。攻击 +130%，间隔 -1.1 秒，最多 6 目标。"},
            new[]{"5 SP 自动强化下次攻击：150% 物伤、推力 2，眩晕 1.2 秒。","0 / 70 SP；自动，永久。攻击 +200%，间隔 +220%，远程群攻与推击。","20 / 33 SP；手动，瞬发 350% 群体法伤、推力 3，8 秒移动创伤 1200 真伤/格。"},
            new[]{"2 SP 攻击回复，自动强化下次攻击至290%；最多同时攻击3目标。","70 SP 自然回复，自动永久：攻击+100%、防御+35%、范围扩大。","25 / 35 SP；手动10秒，自动持续切割，攻防逐渐提高，收尾400%物伤并扣除生命。"},
            new[]{"3 SP 攻击回复，下次攻击220%，破甲触发率80%。","20 / 30 SP；手动40秒，攻击+130%，破甲触发率50%。","12 / 25 SP；手动25秒，攻击+180%，间隔+0.4秒，前方直线8单位，必定触发破甲。"},
            new[]{"6 SP 自然回复，3充能；下次攻击210%，束缚3秒；未阻挡目标按近者优先。","25 / 40 SP；手动40秒，攻击间隔乘0.33，优先防御最高目标。","55 / 80 SP；手动60秒，攻击+210%，物理攻击、范围扩大，优先防御最低目标，沉默5秒。"}
        };
        void Codex() {
            Rect(0,0,1600,900,new Color(.015f,.04f,.055f,.98f));
            var p=g.Player;
            Text(60,42,1000,48,"作战档案 / "+p.Def.name,32,Paper,FontStyle.Bold);
            Text(60,99,1350,30,"精二 90 · 潜能 1 · 零信赖 · 无模组 · 专三   |   基础 ATK "+p.Def.attack+" / DEF "+p.Def.defense+" / RES "+p.Def.resistance+"%   |   战斗 ATK "+p.AttackStat.ToString("0"),17,World.Teal);
            for(int i=0;i<2;i++){Text(60,155+i*65,280,30,p.Def.talents[i].name,20,Paper,FontStyle.Bold);Text(350,156+i*65,1180,48,p.Def.talents[i].description,17,Muted);}
            int selected=System.Array.IndexOf(g.Data.operators,p.Def);
            for(int i=0;i<3;i++) {
                Text(60,304+i*67,280,30,(i==0?"被动 / ":i==1?"Q / ":"E / ")+p.Def.skills[i].name,19,World.Teal);
                Text(350,306+i*67,1180,48,SkillDescriptions[selected][i],17,Paper);
            }
            Rect(60,516,1480,1,new Color(.19f,.32f,.36f));
            Text(60,540,220,25,"敌人档案",17,World.Teal);Text(288,540,135,25,"HP",17,World.Teal);
            Text(432,540,135,25,"ATK",17,World.Teal);Text(581,540,135,25,"DEF",17,World.Teal);
            Text(732,540,135,25,"RES",17,World.Teal);Text(878,540,660,25,"伤害 / 攻击方式",17,World.Teal);
            for(int i=0;i<g.Data.enemies.Length;i++) {
                var e=g.Data.enemies[i];float y=581+i*28;
                Text(60,y,220,25,e.name,16,Paper);Text(288,y,135,25,e.hp.ToString(),16,Muted);Text(432,y,135,25,e.attack.ToString(),16,Muted);Text(581,y,135,25,e.defense.ToString(),16,Muted);Text(732,y,135,25,e.resistance+"%",16,Muted);Text(878,y,660,25,(e.arts?"法术":"物理")+" / "+(e.ranged?"远程弹道":"近战挥击")+(e.invisible?" · 隐匿":""),16,Muted);
            }
            Text(60,806,1160,56,"物理 = max(0, 攻击 − 防御)     法术 = 攻击 × (1 − 法抗/100)     真实 / 元素 = 攻击\n一格 = 2 世界单位；S1 被动自动运转，三个技能独立充能。黑缺少另一名狙击时队伍攻击增益不生效；煌常驻强化可与三技能叠加。",14,Muted);
            if(Button(1300,817,240,44,"返回探索  Tab",true))g.SetMode(GameMode.Playing);
        }
    }
}
