using System;
using System.Collections.Generic;

namespace Rhodes {
    // Hand-authored traversal rooms with seeded variants and optional loops.
    // No Unity dependency: geometry and encounter invariants are checked offline.
    public static class RunGenerator {
        public static LevelLayout Generate(int seed) {
            var r=new Random(unchecked(seed*1664525+1013904223));
            var ps=new List<PlatformDef>();var ls=new List<LadderDef>();var rooms=new List<RoomDef>();
            var cs=new List<LandmarkDef>();var ms=new List<LandmarkDef>();var es=new List<SpawnDef>();var bs=new List<LandmarkDef>();
            Action<string,float,float,float,float,bool,int> slab=(id,l,h,w,d,drop,style)=>ps.Add(new PlatformDef{id=id,x=l+w/2,y=h,width=w,depth=d,drop=drop,climb=!drop,style=style});
            Action<float,float,int,bool,int> enemy=(x,y,room,optional,role)=>{
                // Ranged enemies occupy perches; heavy enemies have telegraphing space.
                int[] pool=role==3?new[]{0}:role==1?new[]{1,2}:role==2?(room==0?new[]{0,5}:new[]{3,4,6}):new[]{0,0,5,room==2?6:0};
                int kind=pool[r.Next(pool.Length)];es.Add(new SpawnDef{x=x,y=y+.95f,enemy=kind,room=room,optional=optional});
                if(kind==3||kind==4||kind==6)bs.Add(new LandmarkDef{x=x-1.6f,y=y+.65f});
            };
            string[] names={"垂直维护井","沉降检修井","双面设备塔","错层管线廊","双塔联络桥","折返储备井","悬空检修厅","阶梯集散舱"};
            string[] hints={"沿抓握边攀升；下层检修道绕至出口","高台越墙与底部检修道在东侧汇合","设备塔补给 / 底部检修道；蹬墙后保留二段跳","高低检修台连续转接；落到底部可从两端返回","双塔之间跳桥；桥下中路通往东侧落脚台","交错货架平台折返攀升；两侧墙面均可借力","夹层穿行或登顶越墙；单向廊可随时向下切线","连跳集散台与中桥交汇；上下路线自由切换"};
            var order=new List<int>();for(int i=0;i<names.Length;i++)order.Add(i);
            for(int i=order.Count-1;i>0;i--){int j=r.Next(i+1),v=order[i];order[i]=order[j];order[j]=v;}
            for(int biome=0;biome<3;biome++) {
                float start=biome==0?-4:biome==1?42:86,end=biome==0?42:biome==1?86:139;
                float l=start+10,u=end-7,w=u-l,m=(l+u)/2;
                int type=order[biome];string id=biome+"/";
                float shift=(float)r.NextDouble()*1.2f-.6f,high=8+(float)r.NextDouble()*1.4f;
                slab(id+"安全入口",start,0,12,2.5f,false,biome);
                slab(id+"出口接战台",u,0,7,7.5f,false,biome);
                slab(id+"下层回流道",l,-7.5f,w,3.5f,false,biome);
                slab(id+"实体顶板",l,22,w,22-(type==2?15.5f:13.2f),false,biome);
                rooms.Add(new RoomDef{name=names[type],type=type,biome=biome,left=l,right=u,bottom=-7.5f,top=type==2?11:high});
                ms.Add(new LandmarkDef{x=start+6,y=0,label=new[]{"维护舱区","能源管线区","装卸控制区"}[biome],subtitle="贴墙 + W 攀爬 · 空格蹬墙 · 落地前可缓存跳跃"});
                ms.Add(new LandmarkDef{x=m,y=high,label=names[type],subtitle=hints[type]});
                // Stepped returns let a fallen player rejoin without using the ladder.
                slab(id+"回流踏步",u-5,-5,2.5f,.35f,true,biome);
                slab(id+"归岸踏步",u-3,-2.5f,2.5f,.35f,true,biome);
                if(type==0) {
                    slab(id+"下层越墙坎",l+2.8f,-4,1.8f,3.5f,false,biome);
                    slab(id+"断拱攀墙柱",l+7+shift,high,2.3f,high+3.8f,false,biome);
                    slab(id+"西侧起跳台",l+1,2.5f,3,.4f,true,biome);
                    slab(id+"断拱高廊",l+9.3f+shift,high,w-18.3f-shift,.45f,true,biome);
                    slab(id+"东侧断拱",u-6,high-1.5f,3,1.2f,false,biome);
                    slab(id+"下落接战台",u-9,2.5f,5,.4f,true,biome);
                    enemy(l+5.5f,-7.5f,biome,true,0);enemy(m+2,-7.5f,biome,true,2);
                    enemy(m,high,biome,true,1);enemy(u-6,2.5f,biome,true,0);
                    cs.Add(new LandmarkDef{x=u-4.5f,y=high-.75f,label="维护补给"});
                } else if(type==1) {
                    slab(id+"沉降西墙",l+3,4,2,8,false,biome);
                    slab(id+"中层穿行廊",l+5,4,w-14,.4f,true,biome);
                    slab(id+"中央井壁",m+1,high,2.4f,high+3.8f,false,biome);
                    slab(id+"上层绕行台",m+3.4f,high,u-m-6.4f,.4f,true,biome);
                    slab(id+"池底矮墙",m-4,-3.5f,2,4,false,biome);
                    slab(id+"落差接战台",u-8,1.5f,4,.4f,true,biome);
                    enemy(l+5,-7.5f,biome,true,0);enemy(m+3,-7.5f,biome,true,2);
                    enemy(m-3,4,biome,true,1);enemy(u-5,high,biome,true,1);
                    cs.Add(new LandmarkDef{x=u-4.2f,y=high+.75f,label="检修补给"});
                } else if(type==2) {
                    slab(id+"塔底越墙坎",l+7,-4,2.4f,3.5f,false,biome);
                    slab(id+"悬钟双面塔",m-3+shift,11,6,14.8f,false,biome);
                    slab(id+"西塔脚",l+2,2.5f,4,.35f,true,biome);
                    slab(id+"西塔腰",m-7+shift,6,4,.35f,true,biome);
                    slab(id+"东塔腰",m+3+shift,6,4,.35f,true,biome);
                    slab(id+"东塔脚",u-6,2.5f,3,.35f,true,biome);
                    enemy(m,11,biome,true,1);enemy(l+5,-7.5f,biome,true,0);enemy(m+4,-7.5f,biome,true,2);
                    cs.Add(new LandmarkDef{x=m+1+shift,y=11.75f,label="设备塔补给"});
                } else if(type==3) {
                    slab(id+"池底越墙坎",l+8,-4,2,3.5f,false,biome);
                    slab(id+"西渡水台",l+3,3,3,7,false,biome);
                    slab(id+"渡水中台",m-2,6,4,9.8f,false,biome);
                    slab(id+"东渡水台",u-7,high,3,high+3.8f,false,biome);
                    slab(id+"西侧连廊",l+6,3,w/2-8,.35f,true,biome);
                    slab(id+"东侧连廊",m+2,6,u-m-9,.35f,true,biome);
                    enemy(l+4.5f,3,biome,true,biome==0?3:1);enemy(u-5.5f,high,biome,true,1);
                    enemy(l+2,-7.5f,biome,true,0);enemy(m+4,-7.5f,biome,true,2);
                    cs.Add(new LandmarkDef{x=m,y=6.75f,label="管线补给"});
                } else if(type==4) {
                    // Separate towers frame a jump bridge and a continuous middle bypass.
                    slab(id+"西桥塔",l+6,high,2.4f,high+3.8f,false,biome);
                    slab(id+"东桥塔",u-8,high-1,2.4f,high+2.8f,false,biome);
                    slab(id+"桥西引台",l+2.4f,2.5f,3,.35f,true,biome);
                    slab(id+"桥下穿行廊",l+8.4f,2.5f,w-16.4f,.35f,true,biome);
                    slab(id+"断桥西翼",l+8.4f,high,w/2-10.4f,.35f,true,biome);
                    slab(id+"断桥东翼",m+1.5f,high-1,u-m-9.5f,.35f,true,biome);
                    slab(id+"东桥缓降台",u-5.5f,3,3,.35f,true,biome);
                    enemy(l+7.2f,high,biome,true,1);enemy(m,2.5f,biome,true,0);
                    enemy(m+3,-7.5f,biome,true,2);
                    cs.Add(new LandmarkDef{x=u-6.8f,y=high-.25f,label="桥塔补给"});
                } else if(type==5) {
                    // A wide shaft with staggered shelves: each jump changes direction.
                    slab(id+"书井西壁",l+5,high,2,high+3.8f,false,biome);
                    slab(id+"书井东壁",u-6,high,2,high+3.8f,false,biome);
                    slab(id+"底层书架",l+7,-2,5,.35f,true,biome);
                    slab(id+"东向书架",m+1,.5f,u-m-7,.35f,true,biome);
                    slab(id+"西向书架",l+7,3,Math.Max(4,m-l-7),.35f,true,biome);
                    slab(id+"高层书架",m+1,5.5f,u-m-7,.35f,true,biome);
                    slab(id+"井顶跨廊",l+7,high,w-13,.35f,true,biome);
                    enemy(l+9,3,biome,true,0);enemy(u-7,5.5f,biome,true,1);
                    enemy(m,-7.5f,biome,true,2);
                    cs.Add(new LandmarkDef{x=m,y=high+.75f,label="储备井顶补给"});
                } else if(type==6) {
                    // A suspended solid gallery makes a distinct underpass and roof route.
                    slab(id+"悬廊西墩",l+6,high,2.5f,high+3.8f,false,biome);
                    slab(id+"悬廊实体夹层",l+10,5,w-18,1.3f,false,biome);
                    slab(id+"夹层下廊",l+8.5f,-.5f,w-14,.35f,true,biome);
                    slab(id+"悬廊东墩",u-6.5f,high,2,high+3.8f,false,biome);
                    slab(id+"西侧登廊台",l+2.5f,2.5f,3,.35f,true,biome);
                    slab(id+"东侧登廊台",u-4.5f,2.5f,2,.35f,true,biome);
                    slab(id+"顶层悬桥",l+8.5f,high,w-15,.35f,true,biome);
                    enemy(m,5,biome,true,1);enemy(m+2,-.5f,biome,true,0);
                    enemy(m,-7.5f,biome,true,2);
                    cs.Add(new LandmarkDef{x=m+2,y=high+.75f,label="悬廊顶补给"});
                } else {
                    // Ascending terraces feed a central wall; a low bridge gives a shortcut.
                    slab(id+"阶庭一层",l+5,1,2,4.8f,false,biome);
                    slab(id+"阶庭二层",l+8,3.5f,3,7.3f,false,biome);
                    slab(id+"阶庭主壁",m+1,high,3,high+3.8f,false,biome);
                    slab(id+"阶庭空中接力",l+11,6,Math.Max(2,m-l-10),.35f,true,biome);
                    slab(id+"庭院低桥",l+6,-1.5f,w-12,.35f,true,biome);
                    slab(id+"东庭回落台",m+4,high-2,u-m-9,.35f,true,biome);
                    slab(id+"东庭缓降台",u-5,3,2.5f,.35f,true,biome);
                    enemy(l+9.5f,3.5f,biome,true,biome==0?3:1);
                    enemy(u-6,high-2,biome,true,1);enemy(m,-7.5f,biome,true,2);
                    cs.Add(new LandmarkDef{x=m+2.5f,y=high+.75f,label="集散高台补给"});
                }
                cs[cs.Count-1].boon=true;cs[cs.Count-1].label+=" · 探索刻印";
                if(type>=4) {
                    // Return to either junction rather than retracing the whole bottom lane.
                    slab(id+"西岸回流台",l+3,-5,2.5f,.35f,true,biome);
                    slab(id+"西岸归途台",l+2.5f,-2.5f,2.5f,.35f,true,biome);
                }
                // One return ladder per room; the upper route has no required ladder.
                ls.Add(new LadderDef{x=u-1.2f,bottom=-7.5f,top=0});
                slab(id+"梯口单向岸",u-2.5f,0,2.5f,.35f,true,biome);
                if(biome>0)enemy(start+9,0,biome,false,0);
                else enemy(u+4.5f,0,biome,false,1);
                enemy(u+2.5f,0,biome,false,biome==0?0:2);
                if(biome>0)enemy(u+5,0,biome,false,1);
                cs.Add(new LandmarkDef{x=l+1.5f,y=-6.75f,label="暗道应急补给"});
            }
            es.Add(new SpawnDef{x=136,y=1.05f,enemy=r.Next(2)==0?6:4,room=2,champion=true});
            bs.Add(new LandmarkDef{x=133.8f,y=.65f});bs.Add(new LandmarkDef{x=134.6f,y=.65f});
            slab("连续封闭地基",-5,-11,145,2,false,1);
            slab("西侧岩壁",-5,21,1,34,false,0);slab("东侧岩壁",139,21,1,34,false,2);
            slab("回廊穹顶",-5,22,145,1,false,2);
            foreach(var p in ps)if(p.id=="连续封闭地基"||p.id=="回廊穹顶"||p.id.EndsWith("岩壁")||p.id.EndsWith("实体顶板"))p.climb=false;
            return new LevelLayout{seed=seed,platforms=ps.ToArray(),ladders=ls.ToArray(),caches=cs.ToArray(),landmarks=ms.ToArray(),spawns=es.ToArray(),barrels=bs.ToArray(),rooms=rooms.ToArray()};
        }
    }
}
