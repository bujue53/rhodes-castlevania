using System;
using System.Collections.Generic;

namespace Rhodes {
    public sealed class RelicDef {
        public string name,description;
        public RelicDef(string n,string d){name=n;description=d;}
    }
    public static class RunRelics {
        public static readonly RelicDef[] All={
            new RelicDef("锋锐刻印","本局攻击力 +15%。可重复叠加。"),
            new RelicDef("坚韧刻印","本局最大生命 +20%，并恢复等量生命。"),
            new RelicDef("回响刻印","自然技力回复速度 +25%。攻击回复仍按普攻次数。"),
            new RelicDef("疾行刻印","闪避冷却缩短 0.12 秒，最低 0.29 秒。"),
            new RelicDef("汲取刻印","每次击败敌人，回复最大生命的 3%。"),
            new RelicDef("急救刻印","立即补满血瓶；本局血瓶回复额外 +20% 最大生命。")
        };
        public static int[] Roll(int seed,int room) {
            var r=new Random(unchecked(seed+room*7919));var pool=new List<int>();for(int i=0;i<All.Length;i++)pool.Add(i);
            var result=new int[3];for(int i=0;i<3;i++){int n=r.Next(pool.Count);result[i]=pool[n];pool.RemoveAt(n);}return result;
        }
    }
}
