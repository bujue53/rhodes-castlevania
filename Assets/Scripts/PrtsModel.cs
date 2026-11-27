using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using Spine;

namespace Rhodes {
    // A small Unity mesh bridge for the unmodified upstream Spine C# runtime.
    // Draw order, weighted meshes, slot tint, clipping and multiple atlas pages
    // are preserved from the models linked by the PRTS model viewers.
    public sealed class PrtsModel : MonoBehaviour {
        sealed class Loader : TextureLoader {
            readonly string root;
            public Loader(string root) { this.root=root; }
            public void Load(AtlasPage page, string path) {
                var tex=Resources.Load<Texture2D>(root+"/"+Path.GetFileNameWithoutExtension(path));
                if (!tex) throw new Exception("Missing PRTS atlas: "+path);
                page.rendererObject=tex; page.width=tex.width;page.height=tex.height;
            }
            public void Unload(object texture) { }
        }
        static readonly Dictionary<string,SkeletonData> Cache=new Dictionary<string,SkeletonData>();
        static readonly Dictionary<Texture2D,Material> Materials=new Dictionary<Texture2D,Material>();
        public Skeleton Skeleton { get; private set; }
        public Spine.AnimationState State { get; private set; }
        public Color Tint=Color.white;
        public float Facing=1;
        public string Id;
        Mesh mesh; MeshRenderer meshRenderer;
        readonly List<Vector3> verts=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<List<int>> triangles=new List<List<int>>();
        readonly List<Material> mats=new List<Material>();
        readonly SkeletonClipping clipper=new SkeletonClipping();
        float[] world=new float[2048];
        static readonly int[] Quad={0,1,2,2,3,0};
        string current;

        public static SkeletonData Load(string id) {
            if (Cache.TryGetValue(id,out var data)) return data;
            string root="Models/"+id;
            var atlas=new Atlas(new StringReader(Resources.Load<TextAsset>(root+"/model.atlas").text),"",new Loader(root));
            var bytes=Resources.Load<TextAsset>(root+"/model.skel").bytes;
            var loader=new AtlasAttachmentLoader(atlas);
            if (bytes[0]==123) data=new SkeletonJson(loader).ReadSkeletonData(new StringReader(System.Text.Encoding.UTF8.GetString(bytes)));
            else data=new SkeletonBinary(loader).ReadSkeletonData(new MemoryStream(bytes));
            Cache.Add(id,data); return data;
        }
        public void Setup(string id, float height=2.3f, int order=10) {
            Id=id; var data=Load(id); Skeleton=new Skeleton(data);
            if(data.DefaultSkin==null&&data.Skins.Count>0)Skeleton.SetSkin(data.Skins.Items[0]);
            Skeleton.SetToSetupPose(); Skeleton.UpdateWorldTransform();
            State=new Spine.AnimationState(new AnimationStateData(data){DefaultMix=.12f});
            // Use body height rather than weapon trails when normalizing tall models.
            float x,y,w,h; float[] buf=null; Skeleton.GetBounds(out x,out y,out w,out h,ref buf);
            float scale=height/Mathf.Max(120,Mathf.Min(h,350));
            transform.localScale=Vector3.one*scale;
            mesh=new Mesh {name="PRTS animated mesh"};mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            meshRenderer=gameObject.AddComponent<MeshRenderer>(); meshRenderer.sortingOrder=order;
            Play("Idle",true); Render();
        }
        public bool Has(string name) => Skeleton.Data.FindAnimation(name)!=null;
        public string Resolve(string requested) {
            if (Has(requested)) return requested;
            if (Has(requested+"_Loop")) return requested+"_Loop";
            foreach (var anim in Skeleton.Data.Animations)
                if (anim.Name.IndexOf(requested,StringComparison.OrdinalIgnoreCase)>=0) return anim.Name;
            if (Has("Idle")) return "Idle";
            if (Has("Default")) return "Default";
            return Skeleton.Data.Animations.Count>0 ? Skeleton.Data.Animations.Items[0].Name : null;
        }
        public void Play(string name,bool loop=true,bool force=false) {
            if (State==null) return;
            var resolved=Resolve(name);
            if (resolved==null||(!force&&current==resolved)) return;
            current=resolved;State.SetAnimation(0,resolved,loop);
            if (!loop) { var idle=Resolve("Idle"); if(idle!=null) State.AddAnimation(0,idle,true,0); current=null; }
        }
        void LateUpdate() {
            if (State==null) return;
            State.Update(Time.deltaTime); State.Apply(Skeleton);Skeleton.ScaleX=Facing;
            Skeleton.UpdateWorldTransform(); Render();
        }
        void Render() {
            verts.Clear();uv.Clear();colors.Clear();mats.Clear();triangles.Clear();clipper.ClipEnd();
            foreach(var slot in Skeleton.DrawOrder) {
                if (!slot.Bone.Active) continue;
                var attachment=slot.Attachment;
                if(attachment is ClippingAttachment clipping) { clipper.ClipStart(slot,clipping);continue; }
                float[] texuv; int[] tris; int len; AtlasRegion region; Color tint;
                if(attachment is RegionAttachment r) {
                    r.ComputeWorldVertices(slot.Bone,world,0,2);len=8;texuv=r.UVs;tris=Quad;region=(AtlasRegion)r.RendererObject;
                    tint=new Color(r.R,r.G,r.B,r.A);
                } else if(attachment is MeshAttachment m) {
                    len=m.WorldVerticesLength;if(world.Length<len)world=new float[len];
                    m.ComputeWorldVertices(slot,0,len,world,0,2);texuv=m.UVs;tris=m.Triangles;region=(AtlasRegion)m.RendererObject;
                    tint=new Color(m.R,m.G,m.B,m.A);
                } else { clipper.ClipEnd(slot);continue; }
                tint*=new Color(slot.R,slot.G,slot.B,slot.A)*Tint;
                var texture=(Texture2D)region.page.rendererObject;
                if(!Materials.TryGetValue(texture,out var mat)) { mat=new Material(Shader.Find("Rhodes/SpineStraight")){mainTexture=texture};Materials.Add(texture,mat); }
                float[] xy=world;int triCount=tris.Length;
                if(clipper.IsClipping) {
                    clipper.ClipTriangles(world,len,tris,tris.Length,texuv);
                    xy=clipper.ClippedVertices.Items;len=clipper.ClippedVertices.Count;
                    texuv=clipper.ClippedUVs.Items;tris=clipper.ClippedTriangles.Items;triCount=clipper.ClippedTriangles.Count;
                }
                if (len>0) {
                    int sub=mats.Count-1;
                    if(sub<0||mats[sub]!=mat) { mats.Add(mat);triangles.Add(new List<int>());sub++; }
                    int start=verts.Count;
                    for(int i=0;i<len;i+=2) { verts.Add(new Vector3(xy[i],xy[i+1],0));uv.Add(new Vector2(texuv[i],1-texuv[i+1]));colors.Add(tint); }
                    for(int i=0;i<triCount;i++) triangles[sub].Add(start+tris[i]);
                }
                clipper.ClipEnd(slot);
            }
            clipper.ClipEnd();mesh.Clear();mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.subMeshCount=mats.Count;
            for(int i=0;i<mats.Count;i++)mesh.SetTriangles(triangles[i],i);
            meshRenderer.sharedMaterials=mats.ToArray();mesh.RecalculateBounds();
        }
        void OnDestroy() { if(mesh)Destroy(mesh); }
    }
}
