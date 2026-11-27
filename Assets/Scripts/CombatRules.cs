using System;

namespace Rhodes {
    public enum DamageKind { Physical, Arts, True, Elemental }

    public static class CombatRules {
        // Wiki RES is expressed as 0..100; gameplay calculations use fractions.
        // User formula: no Arknights 5% minimum damage rule.
        public static float Damage(float attack, float defense, float resistance, DamageKind kind) {
            if (kind == DamageKind.True || kind == DamageKind.Elemental) return Math.Max(0, attack);
            if (kind == DamageKind.Arts) return Math.Max(0, attack * (1 - Math.Max(0, Math.Min(100, resistance)) / 100f));
            return Math.Max(0, attack - defense);
        }
    }

    [Serializable] public class Blackboard { public string key; public float value; }
    [Serializable] public class TalentDef { public string name, description; public Blackboard[] values; }
    [Serializable] public class SkillDef {
        public string name; public float cost, initial, duration; public bool attackRecovery, automatic; public int charges;
        public Blackboard[] values;
        public float Value(string key, float fallback = 0) {
            foreach (var v in values) if (v.key == key) return v.value;
            return fallback;
        }
    }
    [Serializable] public class OperatorDef {
        public string id, name, job, branch, color, source;
        public float hp, attack, defense, resistance, interval;
        public TalentDef[] talents; public SkillDef[] skills;
    }
    [Serializable] public class EnemyDef {
        public string id, name, source;
        public float hp, attack, defense, resistance, interval, speed, weight;
        public bool ranged, arts, invisible;
    }
    [Serializable] public class Catalog { public OperatorDef[] operators; public EnemyDef[] enemies; }

    // Independent slots are a deliberate action-game adaptation. A slot cannot
    // recharge during its own duration; other slots continue normally.
    public sealed class SkillClock {
        public readonly SkillDef Def;
        public float Sp, Remaining;
        public int Uses;
        public bool Permanent;
        public bool Active => Permanent || Remaining > 0;
        public bool Ready => !Active && Sp >= Def.cost;
        public SkillClock(SkillDef def, float bonus = 0) {
            Def = def; Sp = Math.Min(def.cost * Math.Max(1,def.charges), def.initial + bonus);
        }
        public void Tick(float dt) {
            if (Active) { Remaining = Math.Max(0, Remaining-dt); return; }
            if (!Def.attackRecovery) Gain(dt);
        }
        public void Gain(float amount) {
            if (!Active) Sp = Math.Min(Def.cost * Math.Max(1,Def.charges), Sp + amount);
        }
        public void Attack() { if (Def.attackRecovery) Gain(1); }
        public bool Use(bool permanent = false) {
            if (!Ready) return false;
            Sp -= Def.cost; Uses++; Remaining = Def.duration; Permanent = permanent; return true;
        }
    }
}
