using System;

namespace Rhodes {
    [Serializable] public class PlatformDef {
        public string id;public float x,y,width,depth;public bool drop,climb;public int style;
    }
    [Serializable] public class LadderDef { public float x,bottom,top; }
    [Serializable] public class LandmarkDef { public float x,y;public string label,subtitle;public bool boon; }
    [Serializable] public class SpawnDef { public float x,y;public int enemy,room;public bool optional,champion; }
    [Serializable] public class RoomDef { public string name;public int type,biome;public float left,right,bottom,top; }
    [Serializable] public class LevelLayout {
        public PlatformDef[] platforms;public LadderDef[] ladders;public LandmarkDef[] caches,landmarks;
        public SpawnDef[] spawns;public LandmarkDef[] barrels;public int seed;
        public RoomDef[] rooms;
    }
}
