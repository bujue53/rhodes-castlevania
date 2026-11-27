using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using Rhodes;

public static class RunGenerationTests {
    static bool Span(PlatformDef p,float x,float margin=0)=>Math.Abs(p.x-x)<=p.width/2-margin+.002f;
    static bool Clear(LevelLayout a,float x,float feet)=>!a.platforms.Any(p=>!p.drop&&p.x+p.width/2>x-.31f+.01f&&p.x-p.width/2<x+.31f-.01f&&p.y>feet+.02f&&p.y-p.depth<feet+1.7f-.02f);
    static void Require(bool value,int seed,string what){if(!value)throw new Exception("Seed "+seed+": "+what);}
    public static void Run(JsonSerializerOptions json) {
        int tests=0;var maps=new HashSet<string>();var mobs=new HashSet<string>();var allKinds=new HashSet<int>();var types=new HashSet<int>();
        using var catalog=JsonDocument.Parse(File.ReadAllText("Assets/Resources/Data/catalog.json"));
        var ranged=catalog.RootElement.GetProperty("enemies").EnumerateArray().Select((e,i)=>new{index=i,isRanged=e.GetProperty("ranged").GetBoolean()}).Where(e=>e.isRanged).Select(e=>e.index).ToHashSet();
        for(int seed=-500;seed<500;seed++) {
            var a=RunGenerator.Generate(seed);var b=RunGenerator.Generate(seed);
            Require(JsonSerializer.Serialize(a,json)==JsonSerializer.Serialize(b,json),seed,"deterministic geometry and encounters");tests++;
            maps.Add(JsonSerializer.Serialize(a.platforms,json));mobs.Add(JsonSerializer.Serialize(a.spawns,json));
            Require(a.platforms.Select(p=>p.id).Distinct().Count()==a.platforms.Length,seed,"unique surfaces");tests++;
            Require(!a.spawns.Any(e=>e.room==0&&Math.Abs(e.x-4)<(ranged.Contains(e.enemy)?9:2)&&Math.Abs(e.y-.95f)<(ranged.Contains(e.enemy)?4.1f:1.8f)),seed,"spawn outside starting attack range");tests++;
            foreach(var p in a.platforms){Require(p.width>0&&p.depth>0&&p.y<=22&&p.y-p.depth>=-13,seed,"positive bounded geometry "+p.id);tests++;}
            Require(a.rooms.Select(room=>room.type).Distinct().Count()==3,seed,"no repeated room families in a run");tests++;
            foreach(var room in a.rooms) {
                if(room.type>=4) {
                    Require(a.platforms.Count(p=>p.drop&&p.x>room.left&&p.x<room.right&&p.y>=-2&&p.y<=6)>=3,seed,"new rooms have intermediate route choices");tests++;
                    Require(a.platforms.Any(p=>p.id==room.biome+"/西岸归途台"),seed,"new rooms have west return route");tests++;
                    // Full standing capsule clearance along the two west jump steps and up to the entry.
                    for(float feet=-7.5f;feet<=0;feet+=.2f) {
                        Require(Clear(a,room.left+2.85f,feet),seed,"west return jump shaft clear");tests++;
                    }
                }
                types.Add(room.type);
                Require(room.top-room.bottom>=15.5f,seed,"room has substantial vertical extent");tests++;
                Require(a.platforms.Any(p=>p.climb&&p.depth>=7&&p.x>room.left&&p.x<room.right&&p.y>=6),seed,"upper route has a climbable wall");tests++;
                // Sample the real lower corridor at standing height, including the low obstacle in the well.
                // Its only solid obstruction has climbable sides and a clear landing; the exit has 2.5-unit steps.
                for(float x=room.left+.4f;x<room.right-.4f;x+=.2f) {
                    float floor=-7.5f;
                    var obstruction=a.platforms.Where(p=>!p.drop&&p.y<=-3.4f&&p.y>-7.5f&&Span(p,x)).OrderByDescending(p=>p.y).FirstOrDefault();
                    if(obstruction!=null){floor=obstruction.y;Require(obstruction.climb,seed,"lower obstacle climbable");tests++;}
                    if(!Clear(a,x,floor)) {
                        // A sample immediately next to an obstacle belongs to its wall contact region.
                        Require(a.platforms.Any(p=>p.climb&&p.y<=-3.4f&&p.y>floor&&Math.Abs(Math.Abs(x-p.x)-p.width/2)<.32f),seed,"standing lower corridor blocked x="+x);
                    }
                    tests++;
                }
                Require(a.caches.Count(c=>c.x>room.left&&c.x<room.right&&c.y>5&&c.boon)==1,seed,"upper exploration has one attack reward");tests++;
                Require(a.caches.Count(c=>c.x>room.left&&c.x<room.right&&c.y<0)>=1,seed,"lower route has recovery reward");tests++;
            }
            foreach(var l in a.ladders) {
                Require(a.platforms.Any(p=>Span(p,l.x,.35f)&&Math.Abs(p.y-l.bottom)<.02f),seed,"ladder lower landing");
                Require(a.platforms.Any(p=>p.drop&&Span(p,l.x,.35f)&&Math.Abs(p.y-l.top)<.02f),seed,"ladder upper landing");
                Require(!a.platforms.Any(p=>!p.drop&&Span(p,l.x,-.35f)&&p.y>l.bottom+.05f&&p.y-p.depth<l.top-.05f),seed,"ladder clear shaft");tests+=3;
            }
            foreach(var e in a.spawns) {
                allKinds.Add(e.enemy);float feet=e.y-(e.champion?1.05f:.95f);
                Require(a.platforms.Any(p=>Span(p,e.x,.4f)&&Math.Abs(p.y-feet)<.02f),seed,"enemy supported at "+e.x+","+e.y);
                Require(Clear(a,e.x,feet),seed,"enemy standing clearance");tests+=2;
            }
            foreach(var c in a.caches){Require(a.platforms.Any(p=>Span(p,c.x,.35f)&&Math.Abs(p.y-(c.y-.75f))<.02f)&&Clear(a,c.x,c.y-.75f),seed,"reward standing clearance");tests++;}
            var foundation=a.platforms.Single(p=>p.id=="连续封闭地基");
            Require(foundation.x-foundation.width/2<=-5&&foundation.x+foundation.width/2>=140&&foundation.y==-11,seed,"enclosed continuous foundation");tests++;
            Require(a.platforms.Where(p=>p.id.EndsWith("岩壁")||p.id=="回廊穹顶").All(p=>!p.climb),seed,"outer seals not climbable");tests++;
            for(int room=0;room<3;room++) {Require(a.spawns.Count(e=>e.room==room&&!e.optional)>=2,seed,"guards at shared junctions");tests++;}
            int[] choices=RunRelics.Roll(seed,0);Require(choices.Distinct().Count()==3,seed,"unique rewards");tests++;
        }
        Require(maps.Count>950&&mobs.Count>950,0,"seed variety");Require(allKinds.Count==7&&types.Count==8,0,"all eight rooms and seven species");tests+=2;
        foreach(int seed in new[]{int.MinValue,int.MaxValue})Require(RunGenerator.Generate(seed).spawns.Length>10,seed,"extreme seed");tests+=2;
        File.WriteAllText("QA/generated-seed-314159.json",JsonSerializer.Serialize(RunGenerator.Generate(314159),json));
        for(int type=4;type<8;type++) {
            for(int seed=0;seed<1000;seed++) {
                var preview=RunGenerator.Generate(seed);
                if(preview.rooms[0].type!=type)continue;
                File.WriteAllText("QA/generated-room-"+type+".json",JsonSerializer.Serialize(preview,json));break;
            }
        }
        string report=$"PASS: {tests} assertions across 1,000 seeds. {maps.Count} distinct layouts; {mobs.Count} encounter sets. Eight room types, seven enemies, lower corridor clearance/climbable obstacles, upper/lower rewards, supported clear spawns, ladder shafts, solid enclosure, deterministic replay, shared-junction guards and rewards verified. Traversal physics are checked separately in the Windows player.";
        File.WriteAllText("QA/generation-results.txt",report);Console.WriteLine(report);
    }
}
