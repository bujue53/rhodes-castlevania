using UnityEngine;

namespace Rhodes {
    [RequireComponent(typeof(Camera))]
    public sealed class Atmosphere : MonoBehaviour {
        Material material;
        void OnRenderImage(RenderTexture source,RenderTexture target) {
            if(!material)material=new Material(Resources.Load<Shader>("Shaders/Atmosphere"));
            Graphics.Blit(source,target,material);
        }
        void OnDestroy(){if(material)Destroy(material);}
    }
}
