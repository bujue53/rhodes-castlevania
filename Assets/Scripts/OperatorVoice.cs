using UnityEngine;

namespace Rhodes {
    public sealed class OperatorVoice : MonoBehaviour {
        AudioSource source;string id;float nextCombat;
        public string LastEvent {get;private set;}
        public AudioClip LastClip {get;private set;}
        static float volume=.8f;
        public static float Volume {get=>volume;set=>volume=Mathf.Clamp01(value);}
        public void Setup(string key){id=key;source=gameObject.AddComponent<AudioSource>();source.spatialBlend=0;source.ignoreListenerPause=true;}
        public void Play(string eventName,bool priority=false) {
            if(!source||!gameObject.activeInHierarchy)return;
            bool combat=eventName=="attack";
            if(combat&&(Time.unscaledTime<nextCombat||source.isPlaying))return;
            if(!priority&&source.isPlaying&&!combat&&eventName=="deploy")return;
            int index=eventName=="deploy"?Random.Range(23,25):eventName=="win"?30:eventName=="lose"?32:Random.Range(25,29);
            var clip=Resources.Load<AudioClip>("Voices/"+id+"/CN_"+index.ToString("000"));
            if(!clip){Debug.LogError("Missing Japanese voice: "+id+"/"+index);return;}
            source.Stop();source.volume=Volume;source.clip=clip;source.Play();LastEvent=eventName;LastClip=clip;
            nextCombat=Time.unscaledTime+Mathf.Max(9,clip.length+3);
        }
        void Update(){if(source)source.volume=Volume;}
    }
}
