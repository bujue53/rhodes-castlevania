using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Rhodes;
using Spine;

public static class OfflineTests {
    sealed class TextureLoader : Spine.TextureLoader {
        public void Load(AtlasPage page,string path) {page.rendererObject=path;}
        public void Unload(object texture){}
    }
    static int passed;
    static readonly JsonSerializerOptions Json=new JsonSerializerOptions{IncludeFields=true,WriteIndented=true};
    static void Check(bool condition,string name) {if(!condition)throw new Exception("FAIL "+name);Console.WriteLine("PASS "+name);passed++;}
    static void Eq(float expected,float actual,string name)=>Check(Math.Abs(expected-actual)<.001f,name);
    static void Main() {
        Directory.CreateDirectory("QA");
        OperatorRulesTests.Run();
        var log=new StringWriter();var original=Console.Out;Console.SetOut(new MultiWriter(original,log));
        try {
            Eq(613,CombatRules.Damage(713,100,0,DamageKind.Physical),"physical subtraction");
            Eq(0,CombatRules.Damage(540,800,0,DamageKind.Physical),"physical zero floor");
            Eq(322.5f,CombatRules.Damage(645,800,50,DamageKind.Arts),"arts percent normalization");
            Eq(645,CombatRules.Damage(645,800,50,DamageKind.True),"true damage bypass");
            Eq(645,CombatRules.Damage(645,800,50,DamageKind.Elemental),"elemental treated as true damage");
            Eq(180,CombatRules.Damage(200,397,10,DamageKind.Arts),"incoming arts");
            Eq(0,CombatRules.Damage(200,397,10,DamageKind.Physical),"incoming physical armor");
            var catalog=JsonSerializer.Deserialize<Catalog>(File.ReadAllText("Assets/Resources/Data/catalog.json"),Json);
            Check(catalog.operators.Length==7&&catalog.enemies.Length==7,"catalog roster");
            foreach(var op in catalog.operators) {
                Check(op.talents.Length==2&&op.skills.Length==3,op.id+" two talents and three skills");
                foreach(var skill in op.skills) {
                    var clock=new SkillClock(skill);float initial=clock.Sp;
                    clock.Tick(1);Eq(skill.attackRecovery?initial:Math.Min(skill.cost*Math.Max(1,skill.charges),initial+1),clock.Sp,op.id+" "+skill.name+" recharge mode");
                    if(skill.attackRecovery){clock.Attack();Eq(initial+1,clock.Sp,"attack adds one SP");}
                    clock.Gain(9999);Eq(skill.cost*Math.Max(1,skill.charges),clock.Sp,"SP cap");
                    Check(clock.Use(),"ready skill consumes charge");
                    Eq(skill.cost*(Math.Max(1,skill.charges)-1),clock.Sp,"one charge consumed");
                    if(skill.duration>0) {float sp=clock.Sp;clock.Tick(skill.duration*.5f);Check(clock.Active,"duration persists");Eq(sp,clock.Sp,"active skill does not recharge");clock.Tick(skill.duration);Check(!clock.Active,"duration expires");}
                }
            }
            var permanent=new SkillClock(catalog.operators[3].skills[1]);permanent.Gain(70);permanent.Use(true);permanent.Tick(99999);Check(permanent.Active,"Weedy permanent S2");
            var bonus=new SkillClock(catalog.operators[2].skills[2],10);Eq(65,bonus.Sp,"Eyja initial SP talent");
            foreach(var directory in Directory.GetDirectories("Assets/Resources/Models"))ValidateModel(directory);
            RunGenerationTests.Run(Json);
            Console.WriteLine("ALL PASSED: "+passed+" checks. Unity runtime acceptance is separate.");
        } catch(Exception e) {Console.WriteLine(e.ToString());Environment.ExitCode=1;}
        File.WriteAllText("QA/offline-results.txt",log.ToString());
    }
    static void ValidateModel(string root) {
        var atlas=new Atlas(new StringReader(File.ReadAllText(root+"/model.atlas.txt")),root,new TextureLoader());
        foreach(var page in atlas.Pages)Check(File.Exists((string)page.rendererObject),"atlas page exists "+Path.GetFileName((string)page.rendererObject));
        var bytes=File.ReadAllBytes(root+"/model.skel.bytes");var loader=new AtlasAttachmentLoader(atlas);
        var data=bytes[0]==123?new SkeletonJson(loader).ReadSkeletonData(new StringReader(System.Text.Encoding.UTF8.GetString(bytes))):new SkeletonBinary(loader).ReadSkeletonData(new MemoryStream(bytes));
        Check(data.Animations.Count>0,Path.GetFileName(root)+" animations parse Spine "+data.Version);
        var skeleton=new Skeleton(data);var state=new AnimationState(new AnimationStateData(data));
        if(data.DefaultSkin==null&&data.Skins.Count>0)skeleton.SetSkin(data.Skins.Items[0]);
        skeleton.SetToSetupPose();skeleton.UpdateWorldTransform();
        Console.WriteLine("SKINS "+Path.GetFileName(root)+": "+string.Join(", ",data.Skins.Select(s=>s.Name+"="+s.Attachments.Count)));
        foreach(var animation in data.Animations) {
            skeleton.SetToSetupPose();state.SetAnimation(0,animation.Name,true);
            for(int step=0;step<3;step++) {
                state.Update(animation.Duration/3);state.Apply(skeleton);skeleton.UpdateWorldTransform();
                float x,y,w,h;float[] scratch=null;skeleton.GetBounds(out x,out y,out w,out h,ref scratch);
                Check(!float.IsNaN(w)&&!float.IsInfinity(w)&&!float.IsNaN(h),Path.GetFileName(root)+" / "+animation.Name+" pose "+step);
            }
        }
        skeleton.SetToSetupPose();
        var idle=data.Animations.FirstOrDefault(a=>a.Name.IndexOf("idle",StringComparison.OrdinalIgnoreCase)>=0)??data.Animations.Items[0];
        state.SetAnimation(0,idle.Name,true);state.Update(.3f);state.Apply(skeleton);skeleton.UpdateWorldTransform();
        var meshes=new List<object>();
        foreach(var slot in skeleton.DrawOrder) {
            float[] vertices,uv;int[] triangles;AtlasRegion region;float[] color;
            if(slot.Attachment is RegionAttachment r) {
                vertices=new float[8];r.ComputeWorldVertices(slot.Bone,vertices,0,2);uv=r.UVs;triangles=new[]{0,1,2,2,3,0};region=(AtlasRegion)r.RendererObject;color=new[]{r.R*slot.R,r.G*slot.G,r.B*slot.B,r.A*slot.A};
            } else if(slot.Attachment is MeshAttachment m) {
                vertices=new float[m.WorldVerticesLength];m.ComputeWorldVertices(slot,0,vertices.Length,vertices,0,2);uv=m.UVs;triangles=m.Triangles;region=(AtlasRegion)m.RendererObject;color=new[]{m.R*slot.R,m.G*slot.G,m.B*slot.B,m.A*slot.A};
            } else continue;
            meshes.Add(new {vertices,uv,triangles,texture=region.page.rendererObject,color});
        }
        Check(meshes.Count>0,Path.GetFileName(root)+" idle pose has visible attachments");
        File.WriteAllText("QA/"+Path.GetFileName(root)+"-pose.json",JsonSerializer.Serialize(meshes,Json));
        Console.WriteLine("ANIMATIONS "+Path.GetFileName(root)+": "+string.Join(", ",data.Animations.Select(a=>a.Name)));
    }
    sealed class MultiWriter : TextWriter {
        readonly TextWriter a,b;public MultiWriter(TextWriter a,TextWriter b){this.a=a;this.b=b;}
        public override System.Text.Encoding Encoding=>System.Text.Encoding.UTF8;
        public override void WriteLine(string value){a.WriteLine(value);b.WriteLine(value);}
    }
}
